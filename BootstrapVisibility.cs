using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace SteamFSE
{
    // Shared by Launcher and BootSplash. Only the exact window class observed
    // in the user's REV14 log is eligible. No keyboard/controller interception.
    internal static class BootstrapVisibility
    {
        internal const string TargetClass = "BootstrapUpdateUIClass";
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const uint SWP_HIDEWINDOW = 0x0080;
        private const uint SWP_ASYNCWINDOWPOS = 0x4000;
        private const uint GA_ROOT = 2;
        private static readonly object Sync = new object();
        private static readonly string Journal = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SteamFSE", "SteamFSE_BootstrapVisibility.tsv");
        private static readonly Dictionary<IntPtr, Entry> Tracked = new Dictionary<IntPtr, Entry>();

        private sealed class Entry
        {
            internal IntPtr Hwnd;
            internal uint Pid;
            internal long StartTicks;
            internal long LastRequestTicks;
            internal int Requests;
            internal bool HiddenObserved;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hwnd, StringBuilder text, int count);
        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
        [DllImport("user32.dll")]
        private static extern IntPtr GetAncestor(IntPtr hwnd, uint flags);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindow(IntPtr hwnd);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(IntPtr hwnd);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(IntPtr hwnd, out RECT rect);
        private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr parameter);
        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);
        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(IntPtr hwnd, IntPtr insertAfter,
            int x, int y, int cx, int cy, uint flags);

        internal static bool Matches(IntPtr hwnd)
        {
            uint pid;
            long ticks;
            return TryIdentity(hwnd, out pid, out ticks);
        }

        private static bool TryIdentity(IntPtr hwnd, out uint pid, out long ticks)
        {
            pid = 0;
            ticks = 0;
            try
            {
                if (hwnd == IntPtr.Zero || !IsWindow(hwnd) || GetAncestor(hwnd, GA_ROOT) != hwnd)
                    return false;
                StringBuilder cls = new StringBuilder(128);
                if (GetClassName(hwnd, cls, cls.Capacity) == 0 ||
                    !String.Equals(cls.ToString(), TargetClass, StringComparison.Ordinal))
                    return false;
                GetWindowThreadProcessId(hwnd, out pid);
                if (pid == 0) return false;
                using (Process p = Process.GetProcessById((int)pid))
                using (Process current = Process.GetCurrentProcess())
                {
                    if (!String.Equals(p.ProcessName, "steam", StringComparison.OrdinalIgnoreCase) ||
                        p.SessionId != current.SessionId) return false;
                    ticks = p.StartTime.ToUniversalTime().Ticks;
                }
                return true;
            }
            catch { return false; }
        }

        internal static void RequestHide(IntPtr hwnd, string reason, Action<string> log)
        {
            uint pid;
            long ticks;
            if (!TryIdentity(hwnd, out pid, out ticks) || !IsWindowVisible(hwnd)) return;
            lock (Sync)
            {
                Entry item;
                if (!Tracked.TryGetValue(hwnd, out item) || item.Pid != pid || item.StartTicks != ticks)
                {
                    item = new Entry { Hwnd = hwnd, Pid = pid, StartTicks = ticks };
                    // Record recovery information BEFORE altering visibility.
                    // If recording fails, leave the updater visible rather than risk losing access.
                    try
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(Journal));
                        File.AppendAllText(Journal,
                            hwnd.ToInt64().ToString("X", CultureInfo.InvariantCulture) + "\t" +
                            pid.ToString(CultureInfo.InvariantCulture) + "\t" +
                            ticks.ToString(CultureInfo.InvariantCulture) + Environment.NewLine);
                    }
                    catch (Exception ex)
                    {
                        log("REV19 HIDE_SKIPPED recovery journal unavailable: " + ex.Message);
                        return;
                    }
                    Tracked[hwnd] = item;
                    RECT r;
                    GetWindowRect(hwnd, out r);
                    log("REV19 TARGET_DETECTED process=steam class=" + TargetClass +
                        " hwnd=0x" + hwnd.ToInt64().ToString("X") + " pid=" + pid +
                        " rect=" + r.Left + "," + r.Top + "-" + r.Right + "," + r.Bottom);
                }
                long now = Stopwatch.GetTimestamp();
                if (item.LastRequestTicks != 0 &&
                    (now - item.LastRequestTicks) * 1000.0 / Stopwatch.Frequency < 100.0) return;
                item.LastRequestTicks = now;
                item.Requests++;
                item.HiddenObserved = false;

                bool queued = SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0,
                    SWP_NOSIZE | SWP_NOMOVE | SWP_NOZORDER | SWP_NOACTIVATE |
                    SWP_HIDEWINDOW | SWP_ASYNCWINDOWPOS);
                int error = queued ? 0 : Marshal.GetLastWin32Error();
                // Success here means the API accepted the request, not that DWM never displayed a frame.
                if (item.Requests <= 4 || item.Requests % 20 == 0 || !queued)
                    log("REV19 HIDE_REQUEST hwnd=0x" + hwnd.ToInt64().ToString("X") +
                        " accepted=" + queued + " win32=" + error + " attempt=" + item.Requests +
                        " reason=" + reason);
            }
        }

        internal static void Verify(Action<string> log)
        {
            lock (Sync)
            {
                foreach (Entry item in Tracked.Values)
                {
                    if (!IsWindow(item.Hwnd)) continue;
                    if (!IsWindowVisible(item.Hwnd) && !item.HiddenObserved)
                    {
                        item.HiddenObserved = true;
                        log("REV19 HIDDEN_OBSERVED hwnd=0x" + item.Hwnd.ToInt64().ToString("X") +
                            " attempts=" + item.Requests);
                    }
                }
            }
        }

        // Explicit recovery only: this does NOT run in the render callback or
        // the normal successful handoff. Match exact class/process/session.
        internal static void RevealKnownUpdater(Action<string> log)
        {
            try
            {
                EnumWindows(delegate(IntPtr hwnd, IntPtr parameter)
                {
                    try
                    {
                        uint pid;
                        long ticks;
                        if (!TryIdentity(hwnd, out pid, out ticks) || IsWindowVisible(hwnd))
                            return true;
                        // Same non-activating restore policy as REV15: show at
                        // the bottom rather than flashing it over Big Picture.
                        bool accepted = SetWindowPos(hwnd, new IntPtr(1), 0, 0, 0, 0,
                            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE |
                            SWP_SHOWWINDOW | SWP_ASYNCWINDOWPOS);
                        int error = accepted ? 0 : Marshal.GetLastWin32Error();
                        log("REV19 INITIAL_HIDE_RECOVERY hwnd=0x" +
                            hwnd.ToInt64().ToString("X") + " pid=" + pid +
                            " accepted=" + accepted + " win32=" + error);
                    }
                    catch (Exception ex)
                    {
                        log("REV19 INITIAL_HIDE_RECOVERY_ERROR " + ex.Message);
                    }
                    return true;
                }, IntPtr.Zero);
            }
            catch (Exception ex)
            {
                log("REV19 INITIAL_HIDE_RECOVERY_ENUM_ERROR " + ex.Message);
            }
        }

        // Can also be called by Launcher after a BootSplash crash/forced exit.
        // Identity validation prevents restoring an unrelated window after HWND/PID reuse.
        internal static void RestoreRecorded(Action<string> log)
        {
            lock (Sync)
            {
                if (!File.Exists(Journal)) return;
                try
                {
                    List<string> retry = new List<string>();
                    HashSet<string> seen = new HashSet<string>(StringComparer.Ordinal);
                    foreach (string line in File.ReadAllLines(Journal))
                    {
                        if (String.IsNullOrWhiteSpace(line) || !seen.Add(line)) continue;
                        string[] fields = line.Split('\t');
                        long rawHwnd, savedTicks;
                        uint savedPid;
                        if (fields.Length != 3 ||
                            !Int64.TryParse(fields[0], NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rawHwnd) ||
                            !UInt32.TryParse(fields[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out savedPid) ||
                            !Int64.TryParse(fields[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out savedTicks)) continue;
                        IntPtr handle = new IntPtr(rawHwnd);
                        uint currentPid;
                        long currentTicks;
                        if (!TryIdentity(handle, out currentPid, out currentTicks) ||
                            savedPid != currentPid || savedTicks != currentTicks) continue;
                        if (IsWindowVisible(handle)) continue;

                        // Show without activation and at the bottom: recover access without
                        // reintroducing an updater flash above an already-ready Big Picture.
                        bool queued = SetWindowPos(handle, new IntPtr(1), 0, 0, 0, 0,
                            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE |
                            SWP_SHOWWINDOW | SWP_ASYNCWINDOWPOS);
                        int error = queued ? 0 : Marshal.GetLastWin32Error();
                        log("REV19 RESTORE_REQUEST hwnd=0x" + rawHwnd.ToString("X") +
                            " accepted=" + queued + " win32=" + error);
                        // Keep the journal until a later pass observes restoration or destruction.
                        retry.Add(line);
                    }
                    if (retry.Count == 0) File.Delete(Journal);
                    else File.WriteAllLines(Journal, retry.ToArray());
                }
                catch (Exception ex) { log("REV19 RESTORE_ERROR " + ex.Message); }
            }
        }
    }
}
