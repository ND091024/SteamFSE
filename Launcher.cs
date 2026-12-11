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

        private const int SplashReadyWaitMs = 7000;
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
                Log("SteamFSE v0.2.5 PUBLIC process started.");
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
                    Process bootProcess = StartBootSplash();

                    if (bootProcess != null)
                    {
                        bool ready = false;

                        try
                        {
                            ready = bootReady.WaitOne(SplashReadyWaitMs);
                        }
                        catch
                        {
                        }

                        Log(
                            "BootSplash first-loop gate completed. ready=" +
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
                        HeadlessShellLoop(activateEvent);
                        return;
                    }

                    // REV11 cover handshake:
                    // Do not launch Steam until BootSplash has received the
                    // Steam-start phase and has reasserted HWND_TOPMOST.
                    // This closes the short race where Steam's updater window
                    // could appear before the 200 ms WPF control timer noticed
                    // the SteamStarted event.
                    bool coverReady = false;

                    try
                    {
                        bootCoverReady.Reset();
                        bootSteamStarted.Set();

                        if (bootProcess != null)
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

                    if (SteamController.IsSteamRunning())
                    {
                        Log("INITIAL_WINDOW_POLICY not applied: Steam already running.");
                        SteamController.RequestGamepadUi();
                    }
                    else
                    {
                        // Limit the initial hidden-window request to the cold
                        // startup path and only when BootSplash acknowledged
                        // that its visible cover is ready. Warm Home actions
                        // and crash relaunches retain their previous behavior.
                        bool coverAlive = false;
                        try
                        {
                            coverAlive = coverReady && bootProcess != null &&
                                !bootProcess.HasExited && !bootStop.WaitOne(0);
                        }
                        catch { }
                        SteamController.LaunchSteamGamepad(coverAlive);
                    }

                    // With a running animation, keep animating until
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
                        Thread.Sleep(180);

                        if (!bootStop.WaitOne(0) &&
                            SteamController.IsFullscreenSteamWindow(steamWindow))
                            break;

                        Log("Steam candidate changed; keeping startup cover and revalidating.");
                        steamWindow = IntPtr.Zero;
                    }

                    if (steamWindow == IntPtr.Zero)
                        Log("readiness cancelled or cover unavailable; releasing cover for recovery.");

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
                        SteamController.OpenGamepadUiAndFocus(
                            3000);
                    }

                    Log("Entered headless shell persistence loop.");
                    HeadlessShellLoop(activateEvent);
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

            IntPtr candidate =
                IntPtr.Zero;

            DateTime stableSinceUtc =
                DateTime.MinValue;

            int stableSamples = 0;

            while ((startupClock.ElapsedMilliseconds < NoAnimationReadyTimeoutMs ||
                    (requiredCover != null && bootAnimationReady.WaitOne(0))) &&
                   !bootStop.WaitOne(0) &&
                   (requiredCover == null || IsBootSplashAlive(requiredCover)))
            {
                IntPtr hWnd =
                    SteamController
                    .FindFullscreenSteamWindow();

                if (hWnd == IntPtr.Zero)
                {
                    candidate =
                        IntPtr.Zero;

                    stableSinceUtc =
                        DateTime.MinValue;

                    stableSamples = 0;

                    Thread.Sleep(80);
                    continue;
                }

                if (hWnd != candidate)
                {
                    candidate = hWnd;
                    stableSinceUtc =
                        DateTime.UtcNow;
                    stableSamples = 1;

                    // Make the Big Picture candidate foreground underneath
                    // the still-visible topmost splash.
                    SteamController
                        .BringWindowForward(
                            candidate);

                    Log(
                        "Near-fullscreen Steam candidate detected; stability check started.");
                }
                else
                {
                    stableSamples++;
                }

                double stableMs =
                    (DateTime.UtcNow -
                     stableSinceUtc)
                    .TotalMilliseconds;

                if (stableSamples >= 7 &&
                    stableMs >= 550 &&
                    SteamController
                        .IsFullscreenSteamWindow(
                            candidate))
                {
                    SteamController
                        .BringWindowForward(
                            candidate);

                    try { DwmFlush(); } catch { }

                    Log(
                        "Steam Big Picture fullscreen window stable for handoff. samples=" +
                        stableSamples.ToString() +
                        ", stableMs=" +
                        stableMs.ToString("F0"));

                    return candidate;
                }

                Thread.Sleep(80);
            }

            Log(
                "Stable fullscreen Steam window wait ended (recovery, cover exit, or no-cover timeout).");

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

        private static void HeadlessShellLoop(
            EventWaitHandle activateEvent)
        {
            DateTime lastRestartAttemptUtc =
                DateTime.MinValue;

            while (true)
            {
                try
                {
                    if (activateEvent.WaitOne(1000))
                    {
                        Log("Secondary FSE activation received.");
                        SteamController.OpenGamepadUiAndFocus(3000);
                        continue;
                    }

                    if (!SteamController.IsSteamRunning() &&
                        (DateTime.UtcNow -
                         lastRestartAttemptUtc).TotalSeconds >= 3)
                    {
                        lastRestartAttemptUtc = DateTime.UtcNow;

                        Log(
                            "Steam process not found; relaunching headlessly.");

                        SteamController.LaunchSteamGamepad();
                        SteamController.WaitForSteamAndFocus(15000);
                    }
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

        public static bool IsSteamRunning()
        {
            try
            {
                return
                    Process.GetProcessesByName("steam").Length > 0;
            }
            catch
            {
                return false;
            }
        }

        public static void LaunchSteamGamepad()
        {
            // Existing Home activation / relaunch path: no initial hiding.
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

        public static void RequestGamepadUi()
        {
            try
            {
                ProcessStartInfo psi =
                    new ProcessStartInfo();

                psi.FileName =
                    "steam://open/gamepadui";
                psi.UseShellExecute = true;

                Process.Start(psi);

                Program.Log(
                    "steam://open/gamepadui requested.");
            }
            catch (Exception ex)
            {
                Program.Log(
                    "Gamepad URI request failed: " +
                    ex.Message);

                LaunchSteamGamepad();
            }
        }

        public static void OpenGamepadUiAndFocus(
            int timeoutMs)
        {
            if (IsSteamRunning())
                RequestGamepadUi();
            else
                LaunchSteamGamepad();

            WaitForSteamAndFocus(timeoutMs);
        }

        public static void WaitForSteamAndFocus(
            int timeoutMs)
        {
            DateTime deadline =
                DateTime.UtcNow.AddMilliseconds(timeoutMs);

            while (DateTime.UtcNow < deadline)
            {
                IntPtr hWnd =
                    FindBestSteamWindow();

                if (hWnd != IntPtr.Zero)
                {
                    BringWindowForward(hWnd);

                    Program.Log(
                        "Steam window foreground requested.");

                    return;
                }

                Thread.Sleep(100);
            }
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

        public static IntPtr FindFullscreenSteamWindow()
        {
            IntPtr best =
                IntPtr.Zero;

            long bestScore =
                0;

            int screenWidth =
                GetSystemMetrics(
                    SM_CXSCREEN);

            int screenHeight =
                GetSystemMetrics(
                    SM_CYSCREEN);

            if (screenWidth <= 0 ||
                screenHeight <= 0)
                return IntPtr.Zero;

            long screenArea =
                (long)screenWidth *
                (long)screenHeight;

            int toleranceX =
                Math.Max(
                    32,
                    screenWidth / 20);

            int toleranceY =
                Math.Max(
                    24,
                    screenHeight / 20);

            EnumWindowsProc callback =
                delegate(
                    IntPtr hWnd,
                    IntPtr lParam)
            {
                try
                {
                    if (!IsWindowVisible(
                        hWnd))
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
                        p.ProcessName
                         .ToLowerInvariant();

                    if (name !=
                            "steamwebhelper" &&
                        name !=
                            "steam")
                        return true;

                    RECT r;

                    if (!GetWindowRect(
                            hWnd,
                            out r))
                        return true;

                    long width =
                        Math.Max(
                            0,
                            r.Right -
                            r.Left);

                    long height =
                        Math.Max(
                            0,
                            r.Bottom -
                            r.Top);

                    long area =
                        width *
                        height;

                    bool coversWidth =
                        width >=
                        (long)(
                            screenWidth *
                            0.90);

                    bool coversHeight =
                        height >=
                        (long)(
                            screenHeight *
                            0.90);

                    bool coversArea =
                        area >=
                        (long)(
                            screenArea *
                            0.82);

                    bool coversEdges =
                        r.Left <= toleranceX &&
                        r.Top <= toleranceY &&
                        r.Right >=
                            screenWidth -
                            toleranceX &&
                        r.Bottom >=
                            screenHeight -
                            toleranceY;

                    if (!coversWidth ||
                        !coversHeight ||
                        !coversArea ||
                        !coversEdges)
                        return true;

                    // Big Picture is normally hosted by steamwebhelper.
                    // Prefer it when both a transitional steam.exe window
                    // and the real UI happen to be near-fullscreen.
                    long score =
                        area;

                    if (name ==
                        "steamwebhelper")
                    {
                        score +=
                            screenArea;
                    }

                    if (score >
                        bestScore)
                    {
                        bestScore =
                            score;

                        best =
                            hWnd;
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

        public static bool IsFullscreenSteamWindow(
            IntPtr hWnd)
        {
            if (hWnd ==
                IntPtr.Zero)
                return false;

            try
            {
                if (!IsWindowVisible(
                        hWnd))
                    return false;

                uint pid;

                GetWindowThreadProcessId(
                    hWnd,
                    out pid);

                if (pid == 0)
                    return false;

                Process p =
                    Process.GetProcessById(
                        (int)pid);

                string name =
                    p.ProcessName
                     .ToLowerInvariant();

                if (name !=
                        "steamwebhelper" &&
                    name !=
                        "steam")
                    return false;

                RECT r;

                if (!GetWindowRect(
                        hWnd,
                        out r))
                    return false;

                int screenWidth =
                    GetSystemMetrics(
                        SM_CXSCREEN);

                int screenHeight =
                    GetSystemMetrics(
                        SM_CYSCREEN);

                long width =
                    Math.Max(
                        0,
                        r.Right -
                        r.Left);

                long height =
                    Math.Max(
                        0,
                        r.Bottom -
                        r.Top);

                long area =
                    width *
                    height;

                long screenArea =
                    (long)screenWidth *
                    (long)screenHeight;

                int toleranceX =
                    Math.Max(
                        32,
                        screenWidth / 20);

                int toleranceY =
                    Math.Max(
                        24,
                        screenHeight / 20);

                return
                    width >=
                        (long)(
                            screenWidth *
                            0.90) &&
                    height >=
                        (long)(
                            screenHeight *
                            0.90) &&
                    area >=
                        (long)(
                            screenArea *
                            0.82) &&
                    r.Left <=
                        toleranceX &&
                    r.Top <=
                        toleranceY &&
                    r.Right >=
                        screenWidth -
                        toleranceX &&
                    r.Bottom >=
                        screenHeight -
                        toleranceY;
            }
            catch
            {
                return false;
            }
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
