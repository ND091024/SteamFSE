using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace SteamFSE
{
    internal static class Program
    {
        private const string MutexName = "SteamFSE.Home.Mutex.v025";
        private const string ActivateEventName = "SteamFSE.Home.Activate.v025";

        internal const string BootReadyEventName = "SteamFSE.BootSplash.Ready.v025";
        internal const string BootStopEventName = "SteamFSE.BootSplash.Stop.v025";
        internal const string BootSteamStartedEventName = "SteamFSE.BootSplash.SteamStarted.v025";
        internal const string BootCoverReadyEventName = "SteamFSE.BootSplash.CoverReady.v025";

        internal const string BootAnimationReadyEventName = "SteamFSE.BootSplash.AnimationReady.v025";
        private const int SplashReadyWaitMs = 1500;
        // A functioning animated cover has no automatic readiness deadline.
        // Text-only and no-cover startup use a finite wait.
        private const int NoAnimationReadyTimeoutMs = 45000;
        private const int BootCoverReadyWaitMs = 800;

        private static readonly string RuntimeLog =
            Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SteamFSE",
                "SteamFSE_Runtime.log");

        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        [STAThread]
        private static void Main(string[] args)
        {
            if (args.Length == 1 && args[0] == "--check-launcher")
            {
                Environment.ExitCode = 1;
                try
                {
                    using (Process self = Process.GetCurrentProcess())
                    using (var probe = OpenProcess(0x00100000, false, self.Id))
                    {
                        if (probe.IsInvalid || WaitForSingleObject(probe, 0) != 258) return;
                    }
                    if (!GameExitFocus.CheckIntervals()) return;
                    var gate = new IdleGate();
                    IntPtr w = new IntPtr(7);
                    if (gate.Ready(0,w,IntPtr.Zero) || !gate.Ready(4000,w,IntPtr.Zero) ||
                        gate.Ready(9000,IntPtr.Zero,IntPtr.Zero)) return;
                    if (SteamController.IsPictureCaption("Steam") ||
                        !SteamController.IsPictureCaption("Steam Big Picture")) return;
                    Environment.ExitCode = 0;
                }
                catch { Environment.ExitCode = 2; }
                return;
            }
            if ((args.Length == 1 && args[0] == "--recover-big-picture") ||
                String.Equals(Path.GetFileNameWithoutExtension(System.Reflection.Assembly.GetExecutingAssembly().Location),
                    "Recover-Steam-Big-Picture", StringComparison.OrdinalIgnoreCase))
            {
                // Independent of both the shortcut menu and the resident launcher's event loop.
                using (Mutex gate = new Mutex(false, "SteamFSE.Home.ManualRecovery.v021"))
                {
                    bool acquired;
                    try { acquired = gate.WaitOne(0); }
                    catch (AbandonedMutexException) { acquired = true; }
                    if (!acquired) return;
                    try { new GameExitFocus(IntPtr.Zero).ManualRecovery(); }
                    finally { gate.ReleaseMutex(); }
                }
                return;
            }
            if (args.Length == 1 && String.Equals(args[0], "--show-steam-startup", StringComparison.Ordinal))
            {
                try
                {
                    using (EventWaitHandle stop = EventWaitHandle.OpenExisting(BootStopEventName))
                        stop.Set();
                }
                catch { }
                Thread.Sleep(1000);
                BootstrapVisibility.RestoreRecorded(Log);
                // A window initially hidden by the OS startup hint need not
                // have reached REV15's visible-window journal.
                BootstrapVisibility.RevealKnownUpdater(Log);
                return;
            }
            bool createdNew = false;

            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance();
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(RuntimeLog));
                Log("SteamFSE v0.2.10 PUBLIC process started.");
                BootstrapVisibility.RestoreRecorded(Log);

                using (EventWaitHandle activateEvent =
                    new EventWaitHandle(
                        false,
                        EventResetMode.AutoReset,
                        ActivateEventName))
                using (EventWaitHandle bootReady =
                    new EventWaitHandle(
                        false,
                        EventResetMode.ManualReset,
                        BootReadyEventName))
                using (EventWaitHandle bootStop =
                    new EventWaitHandle(
                        false,
                        EventResetMode.ManualReset,
                        BootStopEventName))
                using (EventWaitHandle bootSteamStarted =
                    new EventWaitHandle(
                        false,
                        EventResetMode.ManualReset,
                        BootSteamStartedEventName))
                using (EventWaitHandle bootCoverReady =
                    new EventWaitHandle(
                        false,
                        EventResetMode.ManualReset,
                        BootCoverReadyEventName))
                using (EventWaitHandle bootAnimationReady =
                    new EventWaitHandle(false, EventResetMode.ManualReset, BootAnimationReadyEventName))
                {
                    Stopwatch bootClock = Stopwatch.StartNew();
                    IntPtr warm = SteamController.FindFullscreenSteamWindow();
                    if (warm != IntPtr.Zero && SteamController.IsNamedPicture(warm) &&
                        SteamController.IsFullscreenSteamWindow(warm))
                    {
                        SteamController.BringWindowForward(warm);
                        Log("BootTiming already in Big Picture; skipping splash.");
                        HeadlessShellLoop(activateEvent, warm);
                        return;
                    }
                    Process bootProcess = StartBootSplash();

                    if (bootProcess != null)
                    {
                        bool ready = false;

                        try
                        {
                            ready = WaitHandle.WaitAny(new WaitHandle[] { bootReady, bootStop },
                                SplashReadyWaitMs) == 0;
                        }
                        catch
                        {
                        }

                        Log(
                            "BootTiming coverMs=" + bootClock.ElapsedMilliseconds + " ready=" +
                            ready.ToString());
                    }
                    else
                    {
                        Log("BootSplash.exe was not started.");
                    }

                    string steamExe = SteamController.FindSteamExe();

                    if (String.IsNullOrEmpty(steamExe) ||
                        !File.Exists(steamExe))
                    {
                        Log("Steam executable was not found.");
                        StopBootSplash(bootProcess, bootStop);
                        HeadlessShellLoop(activateEvent, IntPtr.Zero);
                        return;
                    }

                    // Cover handshake:
                    // Do not launch Steam until BootSplash has received the
                    // Steam-start phase and has reasserted HWND_TOPMOST.
                    // This closes the short race where Steam's updater window
                    // could appear before the WPF control timer noticed
                    // the SteamStarted event.
                    bool coverReady = false;

                    try
                    {
                        bootCoverReady.Reset();
                        bootSteamStarted.Set();

                        if (IsBootSplashAlive(bootProcess) && !bootStop.WaitOne(0))
                        {
                            coverReady =
                                bootCoverReady.WaitOne(
                                    BootCoverReadyWaitMs);
                        }

                        Log(
                            "BootSplash Steam-start phase signaled. coverReady=" +
                            coverReady.ToString());
                    }
                    catch (Exception ex)
                    {
                        Log(
                            "BootSplash cover handshake exception: " +
                            ex.Message);
                    }

                    Log("BootTiming requestMs=" + bootClock.ElapsedMilliseconds);
                    if (SteamController.IsSteamRunning())
                    {
                        Log("INITIAL_WINDOW_POLICY not applied: Steam already running.");
                        SteamController.RequestGamepadUi();
                    }
                    else
                    {
                        // Limit the initial hidden-window request to the cold
                        // startup path and only when BootSplash acknowledged
                        // that its visible cover is ready.
                        bool coverAlive = false;
                        try
                        {
                            coverAlive = coverReady && bootProcess != null &&
                                !bootProcess.HasExited && !bootStop.WaitOne(0);
                        }
                        catch { }
                        SteamController.LaunchSteamGamepad(coverAlive);
                    }

                    // While the splash process is alive, keep animating until
                    // a stable Big Picture window or an explicit recovery request.
                    // If the cover fails or was never available, do not wait forever.
                    Stopwatch noCoverClock = Stopwatch.StartNew();
                    bool hadLiveCover = IsBootSplashAlive(bootProcess);
                    // Text-only startup must never mask Steam's recovery UI indefinitely.
                    // Only a confirmed running animation opts in to the unbounded wait.
                    IntPtr steamWindow = IntPtr.Zero;
                    while (!bootStop.WaitOne(0))
                    {
                        if (hadLiveCover && !IsBootSplashAlive(bootProcess))
                            break;
                        steamWindow = WaitForStableFullscreenSteamWindow(
                            noCoverClock, bootStop, hadLiveCover ? bootProcess : null,
                            bootAnimationReady);
                        if (steamWindow == IntPtr.Zero || bootStop.WaitOne(0))
                        {
                            steamWindow = IntPtr.Zero;
                            break;
                        }

                        SteamController.BringWindowForward(steamWindow);
                        try { DwmFlush(); } catch { }


                        if (!bootStop.WaitOne(0) &&
                            SteamController.IsFullscreenSteamWindow(steamWindow))
                            break;

                        Log("Steam candidate changed; keeping animated cover and revalidating.");
                        steamWindow = IntPtr.Zero;
                    }

                    if (steamWindow == IntPtr.Zero)
                        Log("readiness cancelled or cover unavailable; releasing cover for recovery.");

                    if (steamWindow != IntPtr.Zero)
                    {
                        bootStop.Set();
                        Log("BootTiming handoffMs=" + bootClock.ElapsedMilliseconds +
                            " hwnd=" + steamWindow);
                    }
                    // Only now remove the visual cover.
                    StopBootSplash(
                        bootProcess,
                        bootStop);

                    if (steamWindow == IntPtr.Zero &&
                        SteamController.IsSteamRunning())
                    {
                        // Timeout/error path: never keep an initially hidden
                        // bootstrap prompt inaccessible after the cover exits.
                        BootstrapVisibility.RevealKnownUpdater(Log);
                    }

                    Log("Entered headless shell persistence loop.");
                    HeadlessShellLoop(activateEvent, steamWindow);
                }
            }
        }

        private static Process StartBootSplash()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string exe = Path.Combine(baseDir, "BootSplash.exe");

                if (!File.Exists(exe))
                {
                    Log("BootSplash.exe not found: " + exe);
                    return null;
                }

                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exe;
                psi.WorkingDirectory = baseDir;
                psi.UseShellExecute = true;

                Process p = Process.Start(psi);

                if (p != null)
                    Log("BootSplash.exe started. pid=" + p.Id.ToString());

                return p;
            }
            catch (Exception ex)
            {
                Log("BootSplash start failed: " + ex);
                return null;
            }
        }

        private static void StopBootSplash(
            Process bootProcess,
            EventWaitHandle bootStop)
        {
            try
            {
                bootStop.Set();
            }
            catch
            {
            }

            if (bootProcess == null)
            {
                BootstrapVisibility.RestoreRecorded(Log);
                return;
            }

            try
            {
                if (!bootProcess.HasExited &&
                    !bootProcess.WaitForExit(800))
                {
                    Log("BootSplash did not exit in time; terminating it.");
                    bootProcess.Kill();
                    bootProcess.WaitForExit(400);
                }
            }
            catch (Exception ex)
            {
                Log("BootSplash stop exception: " + ex.Message);
            }
            finally
            {
                try { bootProcess.Dispose(); } catch { }
                BootstrapVisibility.RestoreRecorded(Log);
            }
        }

        private static bool IsBootSplashAlive(Process process)
        {
            try { return process != null && !process.HasExited; }
            catch { return false; }
        }

        private static IntPtr WaitForStableFullscreenSteamWindow(
            Stopwatch startupClock, EventWaitHandle bootStop, Process requiredCover,
            EventWaitHandle bootAnimationReady)
        {
            IntPtr candidate = IntPtr.Zero;
            int samples = 0;
            bool named = false;
            while ((startupClock.ElapsedMilliseconds < NoAnimationReadyTimeoutMs ||
                    (requiredCover != null && bootAnimationReady.WaitOne(0))) &&
                   !bootStop.WaitOne(0) &&
                   (requiredCover == null || IsBootSplashAlive(requiredCover)))
            {
                IntPtr current = SteamController.FindFullscreenSteamWindow();
                bool identified = current != IntPtr.Zero && SteamController.IsNamedPicture(current);
                if (current == IntPtr.Zero || current != candidate || named != identified)
                {
                    candidate = current;
                    named = identified;
                    samples = 0;
                    if (current != IntPtr.Zero)
                        Log("BootTiming candidate afterRequestMs=" + startupClock.ElapsedMilliseconds +
                            " named=" + named + " hwnd=" + current);
                }
                if (current != IntPtr.Zero && ++samples >= (named ? 2 : 4) &&
                    SteamController.IsFullscreenSteamWindow(current))
                    return current;
                bootStop.WaitOne(40);
            }
            return IntPtr.Zero;
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle existingEvent =
                    EventWaitHandle.OpenExisting(ActivateEventName))
                {
                    existingEvent.Set();
                }
            }
            catch
            {
            }
        }

        // Cache only a wait right, never a full-access handle to Steam.
        [DllImport("kernel32.dll")]
        private static extern Microsoft.Win32.SafeHandles.SafeWaitHandle OpenProcess(
            uint access, bool inherit, int pid);
        [DllImport("kernel32.dll")]
        private static extern uint WaitForSingleObject(
            Microsoft.Win32.SafeHandles.SafeWaitHandle handle, uint milliseconds);

        private sealed class SteamWatch
        {
            private Microsoft.Win32.SafeHandles.SafeWaitHandle handle;
            private int pid;
            internal int Poll()
            {
                if (handle != null)
                {
                    if (!handle.IsInvalid && WaitForSingleObject(handle, 0) == 258) return pid;
                    handle.Dispose();
                    handle = null;
                }
                pid = SteamController.SteamPid();
                if (pid != 0) handle = OpenProcess(0x00100000, false, pid);
                return pid;
            }
        }

        // One aggregate per minute on the existing thread. No sampling timer.
        private sealed class Usage
        {
            private readonly Stopwatch timer = Stopwatch.StartNew();
            private long previous, next;
            private double cpu, high;
            private bool initialized;
            internal void Sample(string state)
            {
                long now = timer.ElapsedMilliseconds;
                if (now < next) return;
                next = now + 60000;
                try
                {
                    using (Process self = Process.GetCurrentProcess())
                    {
                        double current = self.TotalProcessorTime.TotalMilliseconds;
                        if (initialized && now > previous)
                        {
                            double pct = Math.Max(0.0, current - cpu) * 100.0 /
                                (now - previous) / Environment.ProcessorCount;
                            high = Math.Max(high, pct);
                            Log(String.Format(System.Globalization.CultureInfo.InvariantCulture,
                                "LauncherStats end={0} seconds={1:F1} CPU={2:F4}% maxIntervalCPU={3:F4}% WS={4:F1}MiB peakWS={5:F1}MiB",
                                state, (now - previous) / 1000.0, pct, high,
                                self.WorkingSet64 / 1048576.0, self.PeakWorkingSet64 / 1048576.0));
                        }
                        cpu = current;
                        previous = now;
                        initialized = true;
                    }
                }
                catch { }
            }
        }

        private static void HeadlessShellLoop(
            EventWaitHandle activateEvent, IntPtr handoffWindow)
        {
            // Only initial startup and the explicit recovery tool may launch Steam.
            // A secondary activation is not proof that the user wants to reopen it.
            GameExitFocus exitFocus = new GameExitFocus(handoffWindow);
            SteamWatch watch = new SteamWatch();
            Usage usage = new Usage();
            usage.Sample("start");
            int lastPid = -1;
            while (true)
            {
                try
                {
                    bool activated = activateEvent.WaitOne(lastPid == 0 ? 5000 : exitFocus.Interval);
                    int pid = watch.Poll();
                    if (pid != lastPid)
                    {
                        if (lastPid != -1) exitFocus = new GameExitFocus(IntPtr.Zero);
                        lastPid = pid;
                        Log(pid == 0 ? "Steam absent. Waiting for user launch." :
                            "Monitoring existing Steam windows. PID=" + pid);
                    }
                    usage.Sample(pid == 0 ? "closed" : exitFocus.State);
                    if (pid == 0) continue;
                    exitFocus.Tick(activated);
                }
                catch (Exception ex)
                {
                    Log("Headless loop exception: " + ex.Message);
                    Thread.Sleep(1000);
                }
            }
        }

        internal static void Log(string text)
        {
            try
            {
                File.AppendAllText(
                    RuntimeLog,
                    "[" +
                    DateTime.Now.ToString(
                        "yyyy-MM-dd HH:mm:ss.fff") +
                    "] " +
                    text +
                    Environment.NewLine);
            }
            catch
            {
            }
        }
    }

    // Steam's running-app values are advisory. Treat unknown values separately
    // from a confirmed idle state, especially while Steam is restarting.
    internal sealed class IdleGate {
        private long first=-1,last=-1,until;
        private int tries;
        private IntPtr window,prior;
        internal void Clear(){first=last=-1;tries=0;}
        internal bool Ready(long now,IntPtr target,IntPtr front){
            if(target==IntPtr.Zero){Clear();return false;}
            if(last<0 || now-last>6000 || window!=target || prior!=front){
                first=now;window=target;prior=front;tries=0;
            }
            last=now;
            return now>=until && now-first>=2400;
        }
        internal void Attempt(long now){
            bool backoff=++tries==2;
            until=now+(backoff?60000:6000);
            if(backoff)tries=0;
        }
    }

    internal sealed class GameExitFocus
    {
        private uint activeApp;
        internal int Interval { get { return activeApp != 0 && idleSamples == 0 && !reportedUnknown ? 2000 : 1000; } }
        internal string State { get { return reportedUnknown ? "unknown" : activeApp != 0 ? "game" : recoveryTick != 0 ? "recovery" : "idle"; } }
        internal static bool CheckIntervals()
        {
            var f = new GameExitFocus(IntPtr.Zero);
            if (f.Interval != 1000) return false;
            f.activeApp = 1;
            if (f.Interval != 2000) return false;
            f.idleSamples = 1;
            return f.Interval == 1000;
        }
        private int idleSamples;
        private int recoveryTick;
        private int focusedSamples;
        private IntPtr lastFocused;
        private IntPtr handoffWindow;
        private uint handoffPid;
        private bool reportedUnknown;
        private string trigger = "GameExit";
        private IntPtr previousTarget;
        private const string SteamKey = @"Software\Valve\Steam";
        private uint lastGame;
        private IntPtr scanForeground;
        private readonly Stopwatch appScan = new Stopwatch();
        private readonly PictureHealth health = new PictureHealth();
        private bool reopened;

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hwnd, IntPtr dc);
        [DllImport("gdi32.dll")]
        private static extern uint GetPixel(IntPtr dc, int x, int y);
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int index);

        private delegate bool EnumProc(IntPtr window, IntPtr data);
        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumProc callback, IntPtr data);
        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr window);
        [DllImport("user32.dll")]
        private static extern bool ShowWindowAsync(IntPtr window, int command);
        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(IntPtr window);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr window, out uint pid);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr window);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, System.Text.StringBuilder title, int length);

        public GameExitFocus(IntPtr window)
        {
            handoffWindow = window;
            if (window != IntPtr.Zero)
                GetWindowThreadProcessId(window, out handoffPid);
        }

        private static uint? ReadDword(string path, string name)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(path))
            {
                object value = key == null ? null : key.GetValue(name);
                if (value is int)
                    return unchecked((uint)(int)value);
                return null;
            }
        }

        // A zero/missing RunningAppID alone cannot identify games on every client.
        // Read Apps only occasionally outside Steam and re-check before a mode reset.
        private static uint OtherRunningApp()
        {
            using (RegistryKey apps = Registry.CurrentUser.OpenSubKey(SteamKey + @"\Apps"))
            {
                if (apps == null) return 0;
                foreach (string name in apps.GetSubKeyNames())
                {
                    uint id;
                    if (!UInt32.TryParse(name, out id) || id == 0) continue;
                    using (RegistryKey key = apps.OpenSubKey(name))
                    {
                        if (key != null && Object.Equals(key.GetValue("Running"), 1)) return id;
                    }
                }
            }
            return 0;
        }

        private static uint? AppState(uint id)
        {
            return ReadDword(SteamKey + @"\Apps\" + id.ToString(
                System.Globalization.CultureInfo.InvariantCulture), "Running");
        }

        private uint? SampleGame()
        {
            try
            {
                uint? root = ReadDword(SteamKey, "RunningAppID");
                if (root.GetValueOrDefault() != 0) return root;
                uint id = activeApp != 0 ? activeApp : lastGame;
                uint? state = id != 0 ? AppState(id) : null;
                if (state == 1) return id;
                if (activeApp == 0 && recoveryTick == 0)
                {
                    IntPtr fg = GetForegroundWindow();
                    uint pid;
                    if (fg != IntPtr.Zero && fg != handoffWindow &&
                        (!appScan.IsRunning || appScan.ElapsedMilliseconds >= 15000 ||
                        (fg != scanForeground && appScan.ElapsedMilliseconds >= 2000)) &&
                        !IsSteamWindow(fg, out pid))
                    {
                        appScan.Restart();
                        scanForeground = fg;
                        uint app = OtherRunningApp();
                        if (app != 0) return app;
                    }
                }
                if (state == 0) return 0;
                return root;
            }
            catch (Exception) { return null; }
        }

        private bool SafeToReset(bool manual)
        {
            try
            {
                uint? root = ReadDword(SteamKey, "RunningAppID");
                uint? state = lastGame != 0 ? AppState(lastGame) : null;
                if (root.GetValueOrDefault() != 0 || state == 1) return false;
                if (!manual && root != 0 && state != 0) return false;
                return OtherRunningApp() == 0;
            }
            catch { return false; }
        }

        // Periodic idle-only recovery shares the existing shell loop. No input
        // synthesis, thread attachment, always-on-top style or mode reset.
        private readonly IdleGate idleGate = new IdleGate();
        private readonly Stopwatch idleClock = Stopwatch.StartNew();
        private long nextCheck, lastTick;
        private int stable;
        private bool verifiedIdleFocus;
        [StructLayout(LayoutKind.Sequential)]
        private struct GuiState {
            internal uint size, flags;
            internal IntPtr active, focus, capture, menu, move, caret;
            internal int left,top,right,bottom;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct Pt {internal int x,y;}
        [DllImport("user32.dll")] private static extern bool GetGUIThreadInfo(uint thread,ref GuiState info);
        [DllImport("user32.dll")] private static extern IntPtr GetAncestor(IntPtr window,uint flags);
        [DllImport("user32.dll")] private static extern IntPtr WindowFromPoint(Pt point);
        [DllImport("user32.dll",CharSet=CharSet.Unicode)]
        private static extern int GetClassName(IntPtr window,System.Text.StringBuilder buffer,int size);
        private static bool CoveredBy(IntPtr target,int x,int y){
            IntPtr view=WindowFromPoint(new Pt{x=x,y=y});
            return view==target || (view!=IntPtr.Zero && GetAncestor(view,2)==target);
        }
        private static bool ForegroundSafe(IntPtr front,IntPtr target){
            if(front==IntPtr.Zero || front==target || !IsWindowVisible(front) || IsIconic(front))return true;
            if(SteamController.Cloaked(front))return true;
            var title=new System.Text.StringBuilder(80);
            GetClassName(front,title,title.Capacity);
            string name=title.ToString();
            return name=="Progman" || name=="WorkerW" || name=="Shell_TrayWnd" || name=="Shell_SecondaryTrayWnd";
        }
        private static bool LostFocus(IntPtr front,IntPtr target){
            if(!ForegroundSafe(front,target))return false;
            if(front==IntPtr.Zero)return true;
            var gui=new GuiState{size=(uint)Marshal.SizeOf(typeof(GuiState))};
            if(!GetGUIThreadInfo(0,ref gui) || gui.menu!=IntPtr.Zero || gui.capture!=IntPtr.Zero ||
               gui.move!=IntPtr.Zero || (gui.flags & 30)!=0)return false;
            return front!=target || gui.active!=target || gui.focus==IntPtr.Zero ||
                   (gui.focus!=target && GetAncestor(gui.focus,2)!=target);
        }
        private static bool PictureVisible(IntPtr target){
            int w=GetSystemMetrics(0),h=GetSystemMetrics(1);
            return w>0 && h>0 && CoveredBy(target,w/2,h/2) &&
                   CoveredBy(target,w/4,h/3) && CoveredBy(target,3*w/4,2*h/3);
        }
        private void PeriodicFocus(){
            long now=idleClock.ElapsedMilliseconds;
            if(now<nextCheck)return;
            if(nextCheck!=0 && now-nextCheck>8000)Program.Log("FocusRecovery Idle: checking after pause.");
            nextCheck=now+1500;
            IntPtr front=GetForegroundWindow();
            // In the common case only inspect the cached foreground window.
            if(front==handoffWindow && front!=IntPtr.Zero && !LostFocus(front,front)){
                if (stable < 2) stable++;
                nextCheck = now + (stable >= 2 ? 5000 : 2500);
                if(verifiedIdleFocus)Program.Log("FocusRecovery Idle: foreground and focus confirmed.");
                verifiedIdleFocus=false; idleGate.Clear();return;
            }
            stable=0;
            if(!ForegroundSafe(front,handoffWindow) && !SteamController.IsFullscreenSteamWindow(front)){
                nextCheck=now+5000;
                idleGate.Clear();return;
            }
            IntPtr target=handoffWindow;
            uint owner;
            if(!IsSteamWindow(target,out owner) || owner!=handoffPid || !SteamController.IsNamedPicture(target) || !SteamController.IsFullscreenSteamWindow(target))
                target=ResolveTarget();
            if(target==IntPtr.Zero) {
                nextCheck=now+5000; idleGate.Clear(); return;
            }
            if(!SteamController.IsFullscreenSteamWindow(target) ||
               !LostFocus(front,target) || !PictureVisible(target)){
                idleGate.Clear();return;
            }
            if(!idleGate.Ready(now,target,front))return;
            // Pay for the full Steam Apps check only immediately before an action.
            if(!SafeToReset(false) || !SteamController.IsNamedPicture(target) || !PictureVisible(target) ||
               !LostFocus(front,target) || !SteamController.IsFullscreenSteamWindow(target) || GetForegroundWindow()!=front){
                idleGate.Clear();return;
            }
            idleGate.Attempt(now);
            bool accepted=SetForegroundWindow(target);
            verifiedIdleFocus=true;
            Program.Log("FocusRecovery Idle: foreground accepted="+accepted+
                        " hwnd="+target+" previous="+front);
        }

        public void Tick(bool activated)
        {
            long now = idleClock.ElapsedMilliseconds;
            if (activated || now - lastTick > 3500) {
                nextCheck=0; stable=0; idleGate.Clear();
            }
            lastTick=now;
            uint? sample = SampleGame();
            if (!sample.HasValue)
            {
                stable=0; nextCheck=0;
                idleGate.Clear();verifiedIdleFocus=false;
                idleSamples = 0;
                recoveryTick = 0;
                if (!reportedUnknown)
                    Program.Log("GameExitFocus: Steam running-app state unavailable.");
                reportedUnknown = true;
                return;
            }
            reportedUnknown = false;
            bool idle=sample.Value==0 && activeApp==0 && recoveryTick==0;
            Observe(sample.Value);
            if(idle && recoveryTick==0)
            {

                PeriodicFocus();
            }
            else {stable=0;nextCheck=0;idleGate.Clear();verifiedIdleFocus=false;}
        }

        private void Observe(uint app)
        {
            if (app != 0)
            {
                if (app != activeApp)
                    Program.Log("GameExitFocus: tracking app " + app);
                activeApp = app;
                idleSamples = 0;
                recoveryTick = 0;
                return;
            }

            if (activeApp != 0)
            {
                if (++idleSamples < 2)
                    return;
                uint other;
                try { other = OtherRunningApp(); } catch { idleSamples = 0; return; }
                if (other != 0) { Observe(other); return; }
                lastGame = activeApp;
                Program.Log("GameExitFocus: exit confirmed for app " + activeApp);
                activeApp = 0;
                idleSamples = 0;
                BeginRecovery("GameExit");
            }

            if (recoveryTick != 0)
                Recover();
        }

        private static bool IsSteamWindow(IntPtr window, out uint pid)
        {
            pid = 0;
            if (window == IntPtr.Zero || !IsWindowVisible(window))
                return false;
            GetWindowThreadProcessId(window, out pid);
            try
            {
                using (Process owner = Process.GetProcessById((int)pid))
                {
                    string name = owner.ProcessName;
                    return String.Equals(name, "steamwebhelper", StringComparison.OrdinalIgnoreCase) ||
                        String.Equals(name, "steam", StringComparison.OrdinalIgnoreCase);
                }
            }
            catch (ArgumentException) { return false; }
            catch (InvalidOperationException) { return false; }
            catch (System.ComponentModel.Win32Exception) { return false; }
        }

        // A former Big Picture handle can now belong to the desktop client.
        internal static int CandidateScore(bool named, bool cached, bool fullscreen)
        {
            return named ? 100 + (fullscreen ? 4 : 0) + (cached ? 1 : 0) : 0;
        }

        private IntPtr ResolveTarget()
        {
            IntPtr best = IntPtr.Zero;
            uint bestPid = 0;
            int bestScore = 0;
            EnumWindows(delegate(IntPtr candidate, IntPtr data)
            {
                uint pid;
                if (!IsSteamWindow(candidate, out pid)) return true;
                System.Text.StringBuilder title = new System.Text.StringBuilder(256);
                GetWindowText(candidate, title, title.Capacity);
                string caption = title.ToString().Trim();
                bool named = SteamController.IsPictureCaption(caption);
                if (SteamController.Cloaked(candidate) || BootstrapVisibility.Matches(candidate)) return true;
                bool cached = candidate == handoffWindow && pid == handoffPid;
                if (!named) return true;
                int score = CandidateScore(named, cached,
                    SteamController.IsFullscreenSteamWindow(candidate));
                if (score > bestScore)
                {
                    best = candidate;
                    bestPid = pid;
                    bestScore = score;
                }
                return true;
            }, IntPtr.Zero);
            if (best != IntPtr.Zero)
            {
                handoffWindow = best;
                handoffPid = bestPid;
            }
            return best;
        }

        private void BeginRecovery(string source)
        {
            idleGate.Clear();verifiedIdleFocus=false;
            trigger = source;
            recoveryTick = 1;
            focusedSamples = 0;
            lastFocused = IntPtr.Zero;
            previousTarget = IntPtr.Zero;
            reopened = false;
            health.Clear();
            Program.Log("FocusRecovery start: " + trigger);
        }

        public void ManualRecovery()
        {
            BeginRecovery("RecoveryTool");
            if (SteamController.IsSteamRunning())
            {
                IntPtr target = ResolveTarget();
                // The standalone helper is also usable when the black window
                // cannot be focused. Do not switch modes during a reported game.
                if (!TryReopen(target, true))
                    SteamController.RequestGamepadUi();
            }
            else SteamController.LaunchSteamGamepad();
            while (recoveryTick != 0)
            {
                Recover();
                if (recoveryTick != 0) Thread.Sleep(750);
            }
        }

        // Probe only the foreground Steam surface during a bounded recovery.
        // Discard each color immediately. No bitmap, file or stream is created.
        private static int Probe(IntPtr window)
        {
            if (!SteamController.IsNamedPicture(window) ||
                !SteamController.IsFullscreenSteamWindow(window) || GetForegroundWindow() != window)
                return -1;
            int w = GetSystemMetrics(0), h = GetSystemMetrics(1);
            if (w <= 0 || h <= 0) return -1;
            IntPtr dc = GetDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return -1;
            try
            {
                // Leave the top performance overlay and edges out of the sample.
                for (int y = 2; y <= 8; y += 2)
                for (int x = 1; x <= 9; x++)
                {
                    uint color = GetPixel(dc, w*x/10, h*y/10);
                    if (color == UInt32.MaxValue) return -1;
                    if (!PictureHealth.Dark(color)) return 1;
                }
                return GetForegroundWindow() == window ? 0 : -1;
            }
            finally { ReleaseDC(IntPtr.Zero, dc); }
        }

        private bool TryReopen(IntPtr window, bool manual)
        {
            int steamPid = SteamController.SteamPid();
            if (steamPid == 0 || reopened || window == IntPtr.Zero ||
                !SteamController.IsNamedPicture(window)) return false;
            using (Mutex mutex = new Mutex(false, "SteamFSE.ModeReset.v022"))
            {
                bool acquired;
                try { acquired = mutex.WaitOne(0); }
                catch (AbandonedMutexException) { acquired = true; }
                if (!acquired) return false;
                try
                {
                    uint owner;
                    if (!SafeToReset(manual) || !IsSteamWindow(window, out owner) ||
                        !SteamController.IsNamedPicture(window) || (!manual && Probe(window) != 0))
                        return false;
                    reopened = true;
                    Program.Log("FocusRecovery mode reset requested: " + trigger + " hwnd=" + window);
                    if (SteamController.SteamPid() != steamPid ||
                        !SteamController.IsNamedPicture(window) ||
                        !SteamController.RequestMode("steam://close/bigpicture")) return false;
                    // Wait for the old Steam view to disappear. Even a delayed or
                    // ignored close must be paired with exactly one open request.
                    try
                    {
                        Stopwatch wait = Stopwatch.StartNew();
                        while (wait.ElapsedMilliseconds < 3000)
                        {
                            Thread.Sleep(120);
                            uint pid;
                            if (!IsSteamWindow(window, out pid) || pid != owner ||
                                !SteamController.IsNamedPicture(window)) break;
                        }
                        Program.Log("FocusRecovery close waitMs=" + wait.ElapsedMilliseconds);
                    }
                    finally
                    {
                        // Only pair our own mode reset inside the original Steam process.
                        if (SteamController.SteamPid() == steamPid)
                            SteamController.RequestMode("steam://open/bigpicture");
                    }
                    handoffWindow = lastFocused = previousTarget = IntPtr.Zero;
                    handoffPid = 0;
                    health.Clear();
                    recoveryTick = 1;
                    focusedSamples = 0;
                    return true;
                }
                finally { mutex.ReleaseMutex(); }
            }
        }

        private void Recover()
        {
            IntPtr window = ResolveTarget();
            IntPtr foreground = GetForegroundWindow();
            if (window != previousTarget || recoveryTick == 1)
            {
                Program.Log("FocusRecovery target: " + trigger + " hwnd=" + window + " foreground=" + foreground);
                previousTarget = window;
            }
            if (window != IntPtr.Zero && foreground == window && !IsIconic(window))
            {
                focusedSamples = (lastFocused == window) ? focusedSamples + 1 : 1;
                lastFocused = window;
                int result = Probe(window);
                bool black = health.Observe(window, result);
                if (result == 0)
                {
                    Program.Log("FocusRecovery dark sample: " + trigger + " count=" + health.Count);
                    if (black && !reopened && TryReopen(window, false)) return;
                }
                else if (result > 0 && focusedSamples >= 2 && health.Visible >= 2)
                {
                    Program.Log("FocusRecovery foreground with visible content: " + trigger + " hwnd=" + window);
                    recoveryTick = 0;
                    return;
                }
            }
            else
            {
                health.Clear();
                focusedSamples = 0;
                lastFocused = IntPtr.Zero;
                if (window != IntPtr.Zero && SteamController.IsNamedPicture(window))
                {
                    if (IsIconic(window)) ShowWindowAsync(window, 9);
                    bool accepted = SetForegroundWindow(window);
                    Program.Log("FocusRecovery attempt: " + trigger + " tick=" + recoveryTick +
                        " target=" + window + " foreground=" + foreground + " accepted=" + accepted);
                }
            }

            if (++recoveryTick > 12)
            {
                Program.Log("FocusRecovery timeout: " + trigger + " target=" + window +
                    " foreground=" + foreground + " reopened=" + reopened);
                recoveryTick = 0;
            }
        }
    }

    internal sealed class PictureHealth
    {
        private IntPtr window;
        internal int Count, Visible;
        internal static bool Dark(uint rgb)
        {
            return (rgb & 255) <= 18 && ((rgb >> 8) & 255) <= 18 && ((rgb >> 16) & 255) <= 18;
        }
        internal void Clear() { Count = Visible = 0; window = IntPtr.Zero; }
        internal bool Observe(IntPtr target, int result)
        {
            if (window != target) Clear();
            window = target;
            Count = result == 0 ? Count + 1 : 0;
            Visible = result > 0 ? Visible + 1 : 0;
            return target != IntPtr.Zero && Count == 6;
        }
    }

    internal static class SteamController
    {
        private delegate bool EnumWindowsProc(
            IntPtr hWnd,
            IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(
            EnumWindowsProc lpEnumFunc,
            IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr hWnd,
            out uint processId);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(
            IntPtr hWnd,
            out RECT rect);

        [DllImport("user32.dll")]
        private static extern bool SetForegroundWindow(
            IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(
            IntPtr hWnd,
            int nCmdShow);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);

        private const int SW_RESTORE = 9;
        private const int SM_CXSCREEN = 0;
        private const int SM_CYSCREEN = 1;

        public static bool IsSteamRunning() { return SteamPid() != 0; }

        internal static int SteamPid()
        {
            try
            {
                Process[] clients = Process.GetProcessesByName("steam");
                try { return clients.Length == 0 ? 0 : clients[0].Id; }
                finally { foreach (Process client in clients) client.Dispose(); }
            }
            catch { return 0; }
        }

        public static void LaunchSteamGamepad()
        {
            // Explicit launch without initial hiding.
            LaunchSteamGamepad(false);
        }

        public static void LaunchSteamGamepad(bool requestInitialHiddenWindow)
        {
            string steamExe = FindSteamExe();

            if (String.IsNullOrEmpty(steamExe) ||
                !File.Exists(steamExe))
                return;

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = steamExe;
                psi.Arguments = "-gamepadui";
                psi.WorkingDirectory = Path.GetDirectoryName(steamExe);

                // Keep ShellExecute on .NET Framework: its implementation maps
                // WindowStyle.Hidden to SHELLEXECUTEINFO.nShow = SW_HIDE.
                // This is an initial show-state request, NOT a command to skip
                // Steam updates, and NOT a guarantee against later ShowWindow
                // calls or a replacement updater process.
                psi.UseShellExecute = true;
                psi.WindowStyle = requestInitialHiddenWindow
                    ? ProcessWindowStyle.Hidden
                    : ProcessWindowStyle.Normal;

                Program.Log("INITIAL_WINDOW_POLICY requested=" +
                    (requestInitialHiddenWindow ? "Hidden" : "Normal") +
                    " shellExecute=True args=-gamepadui");

                using (Process started = Process.Start(psi))
                {
                    Program.Log("Steam launched with -gamepadui. initialWindow=" +
                        psi.WindowStyle.ToString());
                }
            }
            catch (Exception ex)
            {
                Program.Log("Steam launch failed: " + ex.Message);
            }
        }

        internal static bool RequestMode(string uri)
        {
            try
            {
                using (Process request = Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }))
                {
                    Program.Log("FocusRecovery URI requested: " + uri);
                }
                return true;
            }
            catch (Exception ex)
            {
                Program.Log("FocusRecovery URI failed: " + ex.Message);
                return false;
            }
        }

        public static void RequestGamepadUi()
        {
            if (!RequestMode("steam://open/gamepadui")) LaunchSteamGamepad();
        }

        public static void BringWindowForward(
            IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero)
                return;

            try
            {
                if (IsIconic(hWnd))
                    ShowWindow(hWnd, SW_RESTORE);

                SetForegroundWindow(hWnd);
            }
            catch
            {
            }
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(IntPtr window, System.Text.StringBuilder title, int length);
        [DllImport("user32.dll", EntryPoint="GetWindowLongW")]
        private static extern int GetStyle(IntPtr window, int index);
        [DllImport("dwmapi.dll")]
        private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int value, int bytes);

        internal static bool Cloaked(IntPtr window)
        {
            int value;
            return DwmGetWindowAttribute(window, 14, out value, 4) == 0 && value != 0;
        }

        internal static bool IsPictureCaption(string title)
        {
            string name = title.Replace(" ", "").Replace("-", "").Replace("–", "")
                .Replace("\u00a0", "").Replace("빅픽쳐", "빅픽처").ToLowerInvariant();
            if (name.StartsWith("steam", StringComparison.Ordinal)) name = name.Substring(5);
            else if (name.StartsWith("스팀", StringComparison.Ordinal)) name = name.Substring(2);
            if (name.EndsWith("모드", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 2);
            else if (name.EndsWith("mode", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 4);
            return name == "bigpicture" || name == "빅픽처";
        }

        internal static bool IsNamedPicture(IntPtr window)
        {
            System.Text.StringBuilder title = new System.Text.StringBuilder(256);
            GetWindowText(window, title, title.Capacity);
            return IsPictureCaption(title.ToString().Trim());
        }

        // Match the primary panel. Avoid reopening process handles for tiny/hidden windows.
        private static int PictureRank(IntPtr window)
        {
            RECT rect;
            if (window == IntPtr.Zero || !IsWindowVisible(window) || IsIconic(window) ||
                !GetWindowRect(window, out rect)) return 0;
            int w = GetSystemMetrics(SM_CXSCREEN), h = GetSystemMetrics(SM_CYSCREEN);
            if (w <= 0 || h <= 0 || rect.Left > w/20 || rect.Top > h/20 ||
                rect.Right < w-w/20 || rect.Bottom < h-h/20) return 0;
            uint pid;
            GetWindowThreadProcessId(window, out pid);
            if (pid == 0) return 0;
            try
            {
                using (Process p = Process.GetProcessById((int)pid))
                {
                    bool web = String.Equals(p.ProcessName, "steamwebhelper", StringComparison.OrdinalIgnoreCase);
                    if (!web && !String.Equals(p.ProcessName, "steam", StringComparison.OrdinalIgnoreCase)) return 0;
                    if (Cloaked(window) || BootstrapVisibility.Matches(window)) return 0;
                    if (IsNamedPicture(window)) return web ? 4 : 3;
                    // Fallback for localized or blank titles. Require a borderless
                    // panel-filling web surface, not a maximized desktop client.
                    if (!web || (GetStyle(window, -16) & 0x00C00000) == 0x00C00000 ||
                        rect.Left > 2 || rect.Top > 2 || rect.Right < w-2 || rect.Bottom < h-2)
                        return 0;
                    return 1;
                }
            }
            catch { return 0; }
        }

        public static IntPtr FindFullscreenSteamWindow()
        {
            IntPtr best = IntPtr.Zero;
            int rank = 0;
            EnumWindows(delegate(IntPtr window, IntPtr unused)
            {
                int score = PictureRank(window);
                if (score > rank) { best = window; rank = score; }
                return rank < 4;
            }, IntPtr.Zero);
            return best;
        }

        public static bool IsFullscreenSteamWindow(IntPtr window)
        {
            return PictureRank(window) > 0;
        }

        public static IntPtr FindBestSteamWindow()
        {
            IntPtr best = IntPtr.Zero;
            long bestArea = 0;

            long screenArea =
                (long)GetSystemMetrics(SM_CXSCREEN) *
                (long)GetSystemMetrics(SM_CYSCREEN);

            long minArea =
                (long)(screenArea * 0.35);

            EnumWindowsProc callback =
                delegate(IntPtr hWnd, IntPtr lParam)
            {
                try
                {
                    if (!IsWindowVisible(hWnd))
                        return true;

                    uint pid;
                    GetWindowThreadProcessId(
                        hWnd,
                        out pid);

                    if (pid == 0)
                        return true;

                    Process p =
                        Process.GetProcessById(
                            (int)pid);

                    string name =
                        p.ProcessName.ToLowerInvariant();

                    if (name != "steam" &&
                        name != "steamwebhelper")
                        return true;

                    RECT r;

                    if (!GetWindowRect(
                        hWnd,
                        out r))
                        return true;

                    long width =
                        Math.Max(
                            0,
                            r.Right - r.Left);

                    long height =
                        Math.Max(
                            0,
                            r.Bottom - r.Top);

                    long area =
                        width * height;

                    if (area >= minArea &&
                        area > bestArea)
                    {
                        bestArea = area;
                        best = hWnd;
                    }
                }
                catch
                {
                }

                return true;
            };

            EnumWindows(
                callback,
                IntPtr.Zero);

            return best;
        }

        public static string FindSteamExe()
        {
            string value;

            value = ReadRegistryString(
                Registry.CurrentUser,
                @"Software\Valve\Steam",
                "SteamExe");

            value =
                NormalizeSteamExe(value);

            if (!String.IsNullOrEmpty(value))
                return value;

            value = ReadRegistryString(
                Registry.CurrentUser,
                @"Software\Valve\Steam",
                "SteamPath");

            value =
                CombineSteamPath(value);

            if (!String.IsNullOrEmpty(value))
                return value;

            value = ReadRegistryString(
                Registry.LocalMachine,
                @"SOFTWARE\WOW6432Node\Valve\Steam",
                "InstallPath");

            value =
                CombineSteamPath(value);

            if (!String.IsNullOrEmpty(value))
                return value;

            value = ReadRegistryString(
                Registry.LocalMachine,
                @"SOFTWARE\Valve\Steam",
                "InstallPath");

            value =
                CombineSteamPath(value);

            if (!String.IsNullOrEmpty(value))
                return value;

            string[] defaults =
                new string[]
            {
                Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.ProgramFilesX86),
                    "Steam",
                    "steam.exe"),

                Path.Combine(
                    Environment.GetFolderPath(
                        Environment.SpecialFolder.ProgramFiles),
                    "Steam",
                    "steam.exe")
            };

            foreach (string candidate in defaults)
            {
                if (File.Exists(candidate))
                    return candidate;
            }

            return null;
        }

        private static string ReadRegistryString(
            RegistryKey root,
            string subKey,
            string valueName)
        {
            try
            {
                using (RegistryKey key =
                    root.OpenSubKey(subKey))
                {
                    if (key == null)
                        return null;

                    object value =
                        key.GetValue(valueName);

                    return value == null
                        ? null
                        : Convert.ToString(value);
                }
            }
            catch
            {
                return null;
            }
        }

        private static string NormalizeSteamExe(
            string value)
        {
            if (String.IsNullOrEmpty(value))
                return null;

            value =
                value.Replace('/', '\\')
                     .Trim()
                     .Trim('"');

            return File.Exists(value)
                ? value
                : null;
        }

        private static string CombineSteamPath(
            string value)
        {
            if (String.IsNullOrEmpty(value))
                return null;

            value =
                value.Replace('/', '\\')
                     .Trim()
                     .Trim('"');

            string candidate =
                Path.Combine(
                    value,
                    "steam.exe");

            return File.Exists(candidate)
                ? candidate
                : null;
        }
    }
}
