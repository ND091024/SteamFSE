using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Media;
using System.Runtime.InteropServices;
using System.Runtime;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace SteamFSE
{
    internal static class BootSplashProgram
    {
        [STAThread]
        private static void Main()
        {
            try
            {
                Application app = new Application();
                app.ShutdownMode = ShutdownMode.OnMainWindowClose;

                WpfFrameSplashWindow window =
                    new WpfFrameSplashWindow();

                app.Run(window);
            }
            catch (Exception ex)
            {
                BootLog.Write("WPF FramePlayer fatal exception: " + ex);
            }
            finally
            {
                BootstrapVisibility.RestoreRecorded(BootLog.Write);
                BootLog.Write("WPF FramePlayer process exit.");
            }
        }
    }

    internal static class BootLog
    {
        private static readonly string LogPath =
            Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "SteamFSE",
                "SteamFSE_BootSplash.log");

        public static void Write(string text)
        {
            try
            {
                Directory.CreateDirectory(
                    Path.GetDirectoryName(LogPath));

                File.AppendAllText(
                    LogPath,
                    "[" +
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") +
                    "] " +
                    text +
                    Environment.NewLine);
            }
            catch
            {
            }
        }
    }

    internal sealed class WpfFrameSplashWindow :
        Window
    {
        private const int MaxFrameCount = 75;
        private const double Fps = 24000.0 / 1001.0;
        private readonly int frameCount;
        private readonly double loopDurationSeconds;
        private bool useAnimationDelay;

        private const int StartingSteamDelayMs = 10000;
        private const int DotAnimationIntervalMs = 400;
        private const int ZOrderGuardIntervalMs = 250;
        private const int ZOrderInitialGuardIntervalMs = 15;
        private const int ZOrderInitialGuardDurationMs = 10000;
        private const int SteamGuardTimerIntervalMs = 15;
        private const int SteamGuardRelaxedTimerIntervalMs = 100;

        private const uint EVENT_SYSTEM_FOREGROUND = 0x0003;
        private const uint EVENT_OBJECT_SHOW = 0x8002;
        private const uint EVENT_OBJECT_REORDER = 0x8004;
        private const uint WINEVENT_OUTOFCONTEXT = 0x0000;
        private const uint WINEVENT_SKIPOWNPROCESS = 0x0002;

        // Logging thresholds only. They do NOT drive playback.
        private const double RenderGapLogMs = 58.0;
        private const int FrameJumpLogThreshold = 2;

        private static readonly IntPtr HWND_TOPMOST =
            new IntPtr(-1);

        private static readonly IntPtr HWND_BOTTOM =
            new IntPtr(1);

        private static readonly IntPtr HWND_NOTOPMOST =
            new IntPtr(-2);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;

        private readonly Grid rootGrid;
        private readonly Image frameImage;
        private readonly StackPanel statusPanel;
        private readonly TextBlock statusBaseText;
        private readonly TextBlock statusDotsText;

        private readonly Stopwatch playbackClock;
        private readonly Stopwatch renderGapClock;
        private readonly DispatcherTimer controlTimer;

        // REV10: fixed-size, fully decoded resident frame buffer.
        // Playback reads are lock-free and perform no file I/O.
        private readonly BitmapSource[] frameBuffer;
        private readonly Thread preloadThread;

        private readonly string framesDirectory;
        private readonly string audioPath;
        private readonly SoundPlayer audioPlayer;

        private EventWaitHandle readyEvent;
        private EventWaitHandle stopEvent;
        private EventWaitHandle steamStartedEvent;
        private EventWaitHandle coverReadyEvent;
        private EventWaitHandle animationReadyEvent;

        private volatile bool closing;
        private volatile bool preloadCompleted;

        private int currentFrameIndex = -1;
        private int lastCycle = 0;
        private bool firstLoopCompleted;
        private bool steamStartPhase;
        private DateTime steamStartedUtc;
        private DateTime lastZOrderUtc;
        private int lastDotCount;
        private bool steamGuardRelaxed;
        private IntPtr hwnd;

        private WinEventDelegate steamWinEventDelegate;
        private IntPtr steamShowHook;
        private IntPtr steamForegroundHook;
        private IntPtr steamReorderHook;
        private readonly HashSet<IntPtr> loggedDemotedWindows =
            new HashSet<IntPtr>();

        private long renderCallbackCount;
        private long frameJumpCount;
        private long cacheMissCount;
        private long renderGapCount;
        private double maxRenderGapMs;
        private int maxFrameJump;
        private DateTime preloadStartedUtc;
        private DateTime preloadCompletedUtc;
        private GCLatencyMode previousGcLatencyMode =
            GCLatencyMode.Interactive;
        private bool playbackPriorityRaised;

        private delegate void WinEventDelegate(
            IntPtr hWinEventHook,
            uint eventType,
            IntPtr hWnd,
            int idObject,
            int idChild,
            uint dwEventThread,
            uint dwmsEventTime);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetWindowPos(
            IntPtr hWnd,
            IntPtr hWndInsertAfter,
            int X,
            int Y,
            int cx,
            int cy,
            uint uFlags);

        [DllImport("user32.dll")]
        private static extern IntPtr SetWinEventHook(
            uint eventMin,
            uint eventMax,
            IntPtr hmodWinEventProc,
            WinEventDelegate lpfnWinEventProc,
            uint idProcess,
            uint idThread,
            uint dwFlags);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWinEvent(
            IntPtr hWinEventHook);

        private delegate bool EnumWindowsProc(
            IntPtr hWnd,
            IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool EnumWindows(
            EnumWindowsProc lpEnumFunc,
            IntPtr lParam);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool IsWindowVisible(
            IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(
            IntPtr hWnd,
            out uint lpdwProcessId);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetWindowRect(
            IntPtr hWnd,
            out RECT lpRect);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetWindowText(
            IntPtr hWnd,
            StringBuilder lpString,
            int nMaxCount);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(
            IntPtr hWnd,
            StringBuilder lpClassName,
            int nMaxCount);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool SetForegroundWindow(
            IntPtr hWnd);

        [DllImport("user32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool ShowWindow(
            IntPtr hWnd,
            int nCmdShow);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int dwAttribute,
            ref int pvAttribute,
            int cbAttribute);

        [DllImport("dwmapi.dll")]
        private static extern int DwmFlush();

        private const int SW_HIDE = 0;
        private const int DWMWA_TRANSITIONS_FORCEDISABLED = 3;

        public WpfFrameSplashWindow()
        {
            framesDirectory =
                Path.Combine(
                    AppDomain.CurrentDomain.BaseDirectory,
                    "Frames");

            audioPath = Path.Combine(framesDirectory, "SplashAudio.wav");
            frameCount = ReadFrameCount(framesDirectory);
            useAnimationDelay = frameCount > 0;
            loopDurationSeconds = frameCount / Fps;

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.PrimaryScreenWidth;
            Height = SystemParameters.PrimaryScreenHeight;
            Topmost = true;
            ShowInTaskbar = false;
            Background = Brushes.Black;

            rootGrid = new Grid();
            rootGrid.Background = Brushes.Black;

            frameImage = new Image();
            frameImage.Stretch = Stretch.Uniform;
            frameImage.HorizontalAlignment = HorizontalAlignment.Stretch;
            frameImage.VerticalAlignment = VerticalAlignment.Stretch;

            RenderOptions.SetBitmapScalingMode(
                frameImage,
                BitmapScalingMode.LowQuality);

            rootGrid.Children.Add(frameImage);

            statusPanel = new StackPanel();
            statusPanel.Orientation = Orientation.Horizontal;
            statusPanel.HorizontalAlignment = HorizontalAlignment.Center;
            statusPanel.VerticalAlignment = VerticalAlignment.Bottom;
            statusPanel.Margin = new Thickness(0, 0, 0, 80);
            statusPanel.Visibility = Visibility.Collapsed;
            statusPanel.IsHitTestVisible = false;

            FontFamily statusFont;
            try
            {
                statusFont = new FontFamily("Segoe UI Variable Text");
            }
            catch
            {
                statusFont = new FontFamily("Segoe UI");
            }

            Brush statusBrush =
                new SolidColorBrush(
                    Color.FromRgb(200, 200, 200));

            statusBaseText = new TextBlock();
            statusBaseText.Text = AppLang.StartText;
            statusBaseText.FontFamily = statusFont;
            statusBaseText.FontSize = 18.0;
            statusBaseText.FontWeight = FontWeights.Normal;
            statusBaseText.Foreground = statusBrush;

            statusDotsText = new TextBlock();
            statusDotsText.Text = ".";
            statusDotsText.FontFamily = statusFont;
            statusDotsText.FontSize = 18.0;
            statusDotsText.FontWeight = FontWeights.Normal;
            statusDotsText.Foreground = statusBrush;
            statusDotsText.Width = 28.0;
            statusDotsText.TextAlignment = TextAlignment.Left;

            statusPanel.Children.Add(statusBaseText);
            statusPanel.Children.Add(statusDotsText);
            Panel.SetZIndex(statusPanel, 10);
            rootGrid.Children.Add(statusPanel);

            Content = rootGrid;

            playbackClock = new Stopwatch();
            renderGapClock = new Stopwatch();

            frameBuffer =
                new BitmapSource[
                    frameCount];

            preloadThread =
                new Thread(PreloadThreadMain);

            preloadThread.IsBackground = true;
            preloadThread.Name = "SteamFSE-WPF-FullPrebuffer";
            preloadThread.Priority = ThreadPriority.AboveNormal;

            audioPlayer = new SoundPlayer();

            controlTimer =
                new DispatcherTimer(
                    DispatcherPriority.Background);

            controlTimer.Interval =
                TimeSpan.FromMilliseconds(SteamGuardTimerIntervalMs);

            controlTimer.Tick +=
                ControlTimerTick;

            SourceInitialized +=
                SourceInitializedHandler;

            // The first presented cover, not the end of a video loop, gates Steam.
            ContentRendered += delegate
            {
                if (!closing && (frameCount == 0 || currentFrameIndex >= 0))
                {
                    SignalReady();
                    BootLog.Write("BootTiming first cover rendered; Steam may start.");
                }
            };

            Loaded +=
                LoadedHandler;

            Closed +=
                ClosedHandler;

            // Local window input only; no global keyboard/controller hooks.
            // Explicit escape remains available if Steam cannot finish startup.
            PreviewKeyDown += delegate(object sender, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == System.Windows.Input.Key.Escape)
                {
                    e.Handled = true;
                    CloseSplash();
                }
            };
        }

        private void SourceInitializedHandler(
            object sender,
            EventArgs e)
        {
            hwnd =
                new WindowInteropHelper(this)
                .Handle;

            // REV12: this window is a visual cover, not an app window.
            // Disable DWM transition animations so closing it cannot leave
            // a one-frame border/shrink line during the Steam handoff.
            try
            {
                int disableTransitions = 1;

                DwmSetWindowAttribute(
                    hwnd,
                    DWMWA_TRANSITIONS_FORCEDISABLED,
                    ref disableTransitions,
                    sizeof(int));
            }
            catch
            {
            }
        }

        private void LoadedHandler(
            object sender,
            RoutedEventArgs e)
        {
            OpenNamedEvents();

            try
            {
                Activate();
                Topmost = true;

                if (hwnd != IntPtr.Zero)
                    SetForegroundWindow(hwnd);

                BootLog.Write(
                    "Initial WPF FramePlayer foreground handoff requested.");
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "Initial foreground handoff exception: " +
                    ex.Message);
            }

            // Start the Steam-state timer in both text-only and animation modes.
            controlTimer.Start();
            if (frameCount == 0)
            {
                statusPanel.Visibility = Visibility.Visible;
                BootLog.Write("No custom animation; using text-only startup.");
                return;
            }

            // Frame 0 is decoded synchronously so the login transition is
            // immediately covered. Playback itself waits for a complete
            // in-memory prebuffer of all frames.
            BitmapSource first =
                LoadFrame(0);

            if (first != null)
            {
                frameBuffer[0] = first;
                frameImage.Source = first;
                currentFrameIndex = 0;
            }

            PrepareAudio();

            preloadStartedUtc =
                DateTime.UtcNow;

            preloadThread.Start();

            BootLog.Write(
                "WPF FramePlayer window ready; full prebuffer started. " +
                "frames=" +
                frameCount.ToString() +
                ", fps=" +
                Fps.ToString("F6") +
                ", duration=" +
                loopDurationSeconds.ToString("F3") +
                "s");
        }

        private void OpenNamedEvents()
        {
            try
            {
                readyEvent =
                    EventWaitHandle.OpenExisting(
                        "SteamFSE.BootSplash.Ready.v025");
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "Ready event open failed: " +
                    ex.Message);
            }

            try
            {
                stopEvent =
                    EventWaitHandle.OpenExisting(
                        "SteamFSE.BootSplash.Stop.v025");
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "Stop event open failed: " +
                    ex.Message);
            }

            try
            {
                steamStartedEvent =
                    EventWaitHandle.OpenExisting(
                        "SteamFSE.BootSplash.SteamStarted.v025");
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "Steam-start event open failed: " +
                    ex.Message);
            }

            try
            {
                coverReadyEvent =
                    EventWaitHandle.OpenExisting(
                        "SteamFSE.BootSplash.CoverReady.v025");
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "Cover-ready event open failed: " +
                    ex.Message);
            }

            try
            {
                animationReadyEvent = EventWaitHandle.OpenExisting(
                    "SteamFSE.BootSplash.AnimationReady.v025");
            }
            catch (Exception ex)
            {
                BootLog.Write("Animation-ready event open failed: " + ex.Message);
            }
        }

        private void CompositionRendering(
            object sender,
            EventArgs e)
        {
            if (closing)
                return;

            // Also observe Stop on render ticks after the guard timer relaxes.
            if (stopEvent != null && stopEvent.WaitOne(0))
            {
                CloseSplash();
                return;
            }
            renderCallbackCount++;

            double gapMs =
                renderGapClock.Elapsed.TotalMilliseconds;

            renderGapClock.Restart();

            if (gapMs >= RenderGapLogMs &&
                renderCallbackCount > 2)
            {
                renderGapCount++;

                if (gapMs > maxRenderGapMs)
                    maxRenderGapMs = gapMs;
            }

            double elapsed =
                playbackClock.Elapsed.TotalSeconds;

            int cycle =
                (int)Math.Floor(
                    elapsed /
                    loopDurationSeconds);

            if (cycle > lastCycle)
            {
                lastCycle = cycle;

                if (!firstLoopCompleted)
                {
                    firstLoopCompleted = true;

                    RestorePlaybackScheduling();

                    BootLog.Write(
                        "first playback cycle completed. " +
                        "renderCallbacks=" +
                        renderCallbackCount.ToString() +
                        ", renderGaps=" +
                        renderGapCount.ToString() +
                        ", maxGapMs=" +
                        maxRenderGapMs.ToString("F1") +
                        ", frameJumps=" +
                        frameJumpCount.ToString() +
                        ", maxJump=" +
                        maxFrameJump.ToString() +
                        ", cacheMisses=" +
                        cacheMissCount.ToString());
                }

                // PCM is already looping continuously; do not stop/restart
                // the audio device or touch the image at a loop boundary.
            }

            double phase =
                elapsed -
                (cycle * loopDurationSeconds);

            int targetIndex =
                (int)Math.Floor(
                    phase * Fps);

            if (targetIndex < 0)
                targetIndex = 0;

            if (targetIndex >= frameCount)
                targetIndex =
                    frameCount - 1;

            if (targetIndex ==
                currentFrameIndex)
                return;

            int previous =
                currentFrameIndex;

            if (previous >= 0)
            {
                int jump =
                    targetIndex - previous;

                if (jump < 0)
                    jump += frameCount;

                if (jump >=
                    FrameJumpLogThreshold)
                {
                    frameJumpCount++;

                    if (jump > maxFrameJump)
                        maxFrameJump = jump;
                }
            }

            BitmapSource bitmap =
                frameBuffer[
                    targetIndex];

            if (bitmap == null)
            {
                // Playback is not allowed to perform disk I/O/JPEG decoding.
                cacheMissCount++;
                return;
            }

            frameImage.Source = bitmap;
            currentFrameIndex =
                targetIndex;
        }

        private void ControlTimerTick(
            object sender,
            EventArgs e)
        {
            if (closing)
                return;

            if (stopEvent != null)
            {
                try
                {
                    if (stopEvent.WaitOne(0))
                    {
                        CloseSplash();
                        return;
                    }
                }
                catch
                {
                }
            }

            UpdateSteamStartPhase();

            if (steamStartPhase)
            {
                double steamElapsedMs =
                    (DateTime.UtcNow -
                     steamStartedUtc)
                    .TotalMilliseconds;

                if (!steamGuardRelaxed &&
                    steamElapsedMs >=
                        ZOrderInitialGuardDurationMs)
                {
                    steamGuardRelaxed = true;

                    controlTimer.Interval =
                        TimeSpan.FromMilliseconds(
                            SteamGuardRelaxedTimerIntervalMs);

                    BootLog.Write(
                        "REV12 Steam cover guard relaxed after initial 10 seconds.");
                }

                // Keep the known BootstrapUpdateUIClass hidden for the
                // entire period in which BootSplash remains the visual cover.
                SuppressSteamBootstrapWindows();

                UpdateTopMostGuard();
                UpdateStartingSteamStatus();
            }
        }


        private static int ReadFrameCount(string folder)
        {
            try
            {
                int count;
                if (Int32.TryParse(File.ReadAllText(Path.Combine(folder, "count.txt")).Trim(), out count) &&
                    count >= 2 && count <= MaxFrameCount)
                    return count;
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return 0;
        }

        private BitmapSource LoadFrame(
            int index)
        {
            try
            {
                string path =
                    Path.Combine(
                        framesDirectory,
                        "frame_" +
                        (index + 1)
                        .ToString("D4") +
                        ".jpg");

                if (!File.Exists(path))
                    return null;

                BitmapImage image =
                    new BitmapImage();

                image.BeginInit();
                image.CacheOption =
                    BitmapCacheOption.OnLoad;
                image.CreateOptions =
                    BitmapCreateOptions.PreservePixelFormat;
                image.UriSource =
                    new Uri(
                        path,
                        UriKind.Absolute);
                image.EndInit();
                image.Freeze();

                return image;
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "WPF frame decode failed index=" +
                    index.ToString() +
                    ": " +
                    ex.Message);

                return null;
            }
        }

        private void PreloadThreadMain()
        {
            int loadedCount = 0;

            try
            {
                for (int index = 0;
                     index < frameCount &&
                     !closing;
                     index++)
                {
                    if (frameBuffer[index] !=
                        null)
                    {
                        loadedCount++;
                        continue;
                    }

                    BitmapSource bitmap =
                        LoadFrame(index);

                    if (bitmap != null)
                    {
                        frameBuffer[index] =
                            bitmap;

                        loadedCount++;
                    }
                }
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "REV10 full-prebuffer exception: " +
                    ex.Message);
            }

            preloadCompletedUtc =
                DateTime.UtcNow;

            preloadCompleted =
                loadedCount ==
                frameCount;

            double preloadMs =
                (preloadCompletedUtc -
                 preloadStartedUtc)
                .TotalMilliseconds;

            BootLog.Write(
                "REV10 full prebuffer completed. loaded=" +
                loadedCount.ToString() +
                "/" +
                frameCount.ToString() +
                ", elapsed=" +
                preloadMs.ToString("F1") +
                "ms");

            if (closing)
                return;

            try
            {
                Dispatcher.BeginInvoke(
                    DispatcherPriority.Render,
                    new Action(
                        delegate
                        {
                            BeginPlaybackAfterPrebuffer();
                        }));
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "REV10 playback dispatch failed: " +
                    ex.Message);
            }
        }

        private void BeginPlaybackAfterPrebuffer()
        {
            if (closing)
                return;

            if (!preloadCompleted)
            {
                BootLog.Write("Custom animation prebuffer incomplete; using text-only startup.");
                frameImage.Source = null;
                useAnimationDelay = false;
                SignalReady();
                UpdateStartingSteamStatus();
                return;
            }

            if (stopEvent != null && stopEvent.WaitOne(0))
            {
                CloseSplash();
                return;
            }
            RaisePlaybackScheduling();

            renderCallbackCount = 0;
            frameJumpCount = 0;
            cacheMissCount = 0;
            renderGapCount = 0;
            maxRenderGapMs = 0.0;
            maxFrameJump = 0;
            currentFrameIndex = 0;
            lastCycle = 0;

            frameImage.Source =
                frameBuffer[0];

            StartLoopingAudio();

            CompositionTarget.Rendering +=
                CompositionRendering;

            playbackClock.Restart();
            renderGapClock.Restart();

            if (!steamStartPhase || (DateTime.UtcNow - steamStartedUtc).TotalMilliseconds < StartingSteamDelayMs)
                statusPanel.Visibility = Visibility.Collapsed;
            try { if (animationReadyEvent != null) animationReadyEvent.Set(); }
            catch (Exception ex) { BootLog.Write("Animation-ready signal failed: " + ex.Message); }
            BootLog.Write("Custom animation is looping from the fully resident frame buffer.");
        }

        private void RaisePlaybackScheduling()
        {
            if (playbackPriorityRaised)
                return;

            playbackPriorityRaised = true;

            try
            {
                Process.GetCurrentProcess()
                    .PriorityClass =
                    ProcessPriorityClass.AboveNormal;
            }
            catch
            {
            }

            try
            {
                Thread.CurrentThread.Priority =
                    ThreadPriority.AboveNormal;
            }
            catch
            {
            }

            try
            {
                previousGcLatencyMode =
                    GCSettings.LatencyMode;

                if (!GCSettings.IsServerGC)
                {
                    GCSettings.LatencyMode =
                        GCLatencyMode.SustainedLowLatency;
                }
            }
            catch
            {
            }
        }

        private void RestorePlaybackScheduling()
        {
            if (!playbackPriorityRaised)
                return;

            playbackPriorityRaised = false;

            try
            {
                Process.GetCurrentProcess()
                    .PriorityClass =
                    ProcessPriorityClass.Normal;
            }
            catch
            {
            }

            try
            {
                Thread.CurrentThread.Priority =
                    ThreadPriority.Normal;
            }
            catch
            {
            }

            try
            {
                GCSettings.LatencyMode =
                    previousGcLatencyMode;
            }
            catch
            {
            }
        }

        private static int Mod(
            int value,
            int mod)
        {
            int result = value % mod;

            return result < 0
                ? result + mod
                : result;
        }

        private void PrepareAudio()
        {
            if (!File.Exists(audioPath))
                return;

            try
            {
                audioPlayer.SoundLocation =
                    audioPath;

                audioPlayer.Load();
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "WPF audio load failed: " +
                    ex.Message);
            }
        }

        private void StartLoopingAudio()
        {
            try
            {
                if (!File.Exists(audioPath))
                    return;

                audioPlayer.PlayLooping();
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "WPF audio looping failed: " +
                    ex.Message);
            }
        }

        private void StopAudio()
        {
            try
            {
                audioPlayer.Stop();
            }
            catch
            {
            }
        }

        private void SignalReady()
        {
            if (readyEvent == null)
                return;

            try
            {
                readyEvent.Set();
            }
            catch
            {
            }
        }

        private void ArmSteamWindowEventGuard()
        {
            if (steamWinEventDelegate != null)
                return;

            try
            {
                steamWinEventDelegate =
                    new WinEventDelegate(
                        SteamWindowWinEventProc);

                uint flags =
                    WINEVENT_OUTOFCONTEXT |
                    WINEVENT_SKIPOWNPROCESS;

                steamShowHook =
                    SetWinEventHook(
                        EVENT_OBJECT_SHOW,
                        EVENT_OBJECT_SHOW,
                        IntPtr.Zero,
                        steamWinEventDelegate,
                        0,
                        0,
                        flags);

                steamForegroundHook =
                    SetWinEventHook(
                        EVENT_SYSTEM_FOREGROUND,
                        EVENT_SYSTEM_FOREGROUND,
                        IntPtr.Zero,
                        steamWinEventDelegate,
                        0,
                        0,
                        flags);

                // SHOW and foreground changes are sufficient for the exact updater.
                // REORDER is intentionally not subscribed: previous demotions could trigger it again.
                steamReorderHook = IntPtr.Zero;

                BootLog.Write(
                    "exact BootstrapUpdateUIClass guard armed. showHook=0x" +
                    steamShowHook.ToInt64().ToString("X") + ", foregroundHook=0x" +
                    steamForegroundHook.ToInt64().ToString("X"));
            }
            catch (Exception ex)
            {
                BootLog.Write(
                    "WinEvent guard arm failed: " +
                    ex.Message);
            }
        }

        private void DisarmSteamWindowEventGuard()
        {
            try
            {
                if (steamShowHook !=
                    IntPtr.Zero)
                {
                    UnhookWinEvent(
                        steamShowHook);

                    steamShowHook =
                        IntPtr.Zero;
                }
            }
            catch
            {
            }

            try
            {
                if (steamForegroundHook !=
                    IntPtr.Zero)
                {
                    UnhookWinEvent(
                        steamForegroundHook);

                    steamForegroundHook =
                        IntPtr.Zero;
                }
            }
            catch
            {
            }

            try
            {
                if (steamReorderHook !=
                    IntPtr.Zero)
                {
                    UnhookWinEvent(
                        steamReorderHook);

                    steamReorderHook =
                        IntPtr.Zero;
                }
            }
            catch
            {
            }

            steamWinEventDelegate = null;
        }

        private bool handlingBootstrapEvent;
        private DateTime lastBootstrapSweepUtc;

        private void SteamWindowWinEventProc(
            IntPtr hWinEventHook, uint eventType, IntPtr targetHwnd,
            int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
        {
            if (closing || !steamStartPhase || handlingBootstrapEvent || targetHwnd == IntPtr.Zero)
                return;
            if (eventType == EVENT_OBJECT_SHOW && (idObject != 0 || idChild != 0))
                return;
            if (!BootstrapVisibility.Matches(targetHwnd)) return;
            handlingBootstrapEvent = true;
            try
            {
                // Out-of-context notification is asynchronous, not a before-paint veto.
                uint ageMs = unchecked((uint)Environment.TickCount - dwmsEventTime);
                ForceSplashTopMostNative();
                BootstrapVisibility.RequestHide(targetHwnd,
                    "event=" + eventType.ToString("X") + " ageMs=" + ageMs,
                    BootLog.Write);
            }
            finally { handlingBootstrapEvent = false; }
        }

        private void SuppressSteamBootstrapWindows()
        {
            if (closing || !steamStartPhase) return;
            // A cheap exact-class sweep backs up SHOW/FOREGROUND notifications.
            // No unrelated steamwebhelper windows are reordered or hidden.
            if ((DateTime.UtcNow - lastBootstrapSweepUtc).TotalMilliseconds < 100) return;
            lastBootstrapSweepUtc = DateTime.UtcNow;
            try
            {
                EnumWindows(delegate(IntPtr targetHwnd, IntPtr unused)
                {
                    if (targetHwnd != hwnd)
                        BootstrapVisibility.RequestHide(targetHwnd, "sweep", BootLog.Write);
                    return true;
                }, IntPtr.Zero);
                BootstrapVisibility.Verify(BootLog.Write);
            }
            catch (Exception ex) { BootLog.Write("bootstrap sweep exception: " + ex.Message); }
        }

        private void ForceSplashTopMostNative()
        {
            try
            {
                if (hwnd ==
                    IntPtr.Zero)
                    return;

                SetWindowPos(
                    hwnd,
                    HWND_TOPMOST,
                    0,
                    0,
                    0,
                    0,
                    SWP_NOMOVE |
                    SWP_NOSIZE |
                    SWP_NOACTIVATE |
                    SWP_SHOWWINDOW);

                lastZOrderUtc =
                    DateTime.UtcNow;
            }
            catch
            {
            }
        }

        private string DescribeWindow(
            IntPtr targetHwnd)
        {
            try
            {
                StringBuilder title =
                    new StringBuilder(256);

                StringBuilder cls =
                    new StringBuilder(128);

                GetWindowText(
                    targetHwnd,
                    title,
                    title.Capacity);

                GetClassName(
                    targetHwnd,
                    cls,
                    cls.Capacity);

                RECT r;

                GetWindowRect(
                    targetHwnd,
                    out r);

                return
                    "hwnd=0x" +
                    targetHwnd
                    .ToInt64()
                    .ToString("X") +
                    ", class=" +
                    cls.ToString() +
                    ", title=" +
                    title.ToString() +
                    ", rect=" +
                    r.Left.ToString() +
                    "," +
                    r.Top.ToString() +
                    "-" +
                    r.Right.ToString() +
                    "," +
                    r.Bottom.ToString();
            }
            catch
            {
                return
                    "hwnd=0x" +
                    targetHwnd
                    .ToInt64()
                    .ToString("X");
            }
        }

        private void UpdateSteamStartPhase()
        {
            if (steamStartPhase ||
                steamStartedEvent == null)
                return;

            try
            {
                if (steamStartedEvent.WaitOne(0))
                {
                    steamStartPhase = true;
                    steamStartedUtc =
                        DateTime.UtcNow;

                    lastZOrderUtc =
                        DateTime.MinValue;
                    steamGuardRelaxed = false;

                    // Guard the cover during concurrent Steam startup and playback.
                    controlTimer.Interval =
                        TimeSpan.FromMilliseconds(
                            SteamGuardTimerIntervalMs);

                    // REV15: arm exact updater window notifications before Launcher is
                    // allowed to create any Steam bootstrap/updater windows.
                    ArmSteamWindowEventGuard();

                    // Demote any Steam bootstrap window that may already
                    // exist before this handshake.
                    SuppressSteamBootstrapWindows();

                    // Force the cover to the top before Launcher is allowed
                    // to create Steam/updater windows.
                    UpdateTopMostGuard(
                        true);

                    bool acknowledged = false;

                    if (coverReadyEvent != null)
                    {
                        try
                        {
                            coverReadyEvent.Set();
                            acknowledged = true;
                        }
                        catch
                        {
                        }
                    }

                    BootLog.Write(
                        "Steam-start phase received; WPF Z-order guard armed. " +
                        "coverReady=" +
                        acknowledged.ToString());
                }
            }
            catch
            {
            }
        }

        private void UpdateTopMostGuard()
        {
            UpdateTopMostGuard(
                false);
        }

        private void UpdateTopMostGuard(
            bool force)
        {
            int intervalMs =
                ZOrderGuardIntervalMs;

            if (steamStartPhase &&
                steamStartedUtc !=
                    DateTime.MinValue)
            {
                double steamElapsedMs =
                    (DateTime.UtcNow -
                     steamStartedUtc)
                    .TotalMilliseconds;

                if (steamElapsedMs <
                    ZOrderInitialGuardDurationMs)
                {
                    intervalMs =
                        ZOrderInitialGuardIntervalMs;
                }
            }

            if (!force &&
                (DateTime.UtcNow -
                 lastZOrderUtc)
                .TotalMilliseconds <
                intervalMs)
                return;

            lastZOrderUtc =
                DateTime.UtcNow;

            try
            {
                if (hwnd != IntPtr.Zero)
                {
                    SetWindowPos(
                        hwnd,
                        HWND_TOPMOST,
                        0,
                        0,
                        0,
                        0,
                        SWP_NOMOVE |
                        SWP_NOSIZE |
                        SWP_NOACTIVATE |
                        SWP_SHOWWINDOW);
                }
            }
            catch
            {
            }
        }

        private void UpdateStartingSteamStatus()
        {
            if (!steamStartPhase ||
                steamStartedUtc ==
                    DateTime.MinValue)
                return;

            double elapsedMs =
                (DateTime.UtcNow -
                 steamStartedUtc)
                .TotalMilliseconds;

            int delayMs = useAnimationDelay ? StartingSteamDelayMs : 0;
            if (elapsedMs < delayMs)
                return;

            if (statusPanel.Visibility !=
                Visibility.Visible)
            {
                statusPanel.Visibility =
                    Visibility.Visible;

                BootLog.Write(
                    "Starting Steam status shown; delayMs=" + delayMs.ToString());
            }

            int dotCount =
                ((int)(
                    (elapsedMs -
                     delayMs) /
                    DotAnimationIntervalMs)
                 % 3) + 1;

            if (dotCount !=
                lastDotCount)
            {
                lastDotCount =
                    dotCount;

                statusDotsText.Text =
                    new string(
                        '.',
                        dotCount);
            }
        }

        private void CloseSplash()
        {
            if (closing)
                return;

            closing = true;

            BootLog.Write("BootTiming cover closing; playbackMs=" +
                playbackClock.ElapsedMilliseconds + " completedLoops=" + lastCycle +
                " frame=" + currentFrameIndex);

            DisarmSteamWindowEventGuard();
            BootstrapVisibility.RestoreRecorded(BootLog.Write);

            // Remove the cover from DWM instantly before WPF Close() runs.
            // With transitions disabled and Steam already stable/foreground
            // underneath, there is no visible WPF close-border frame.
            try
            {
                if (hwnd != IntPtr.Zero)
                {
                    ShowWindow(
                        hwnd,
                        SW_HIDE);

                    try { DwmFlush(); } catch { }
                }
            }
            catch
            {
            }

            try
            {
                CompositionTarget.Rendering -=
                    CompositionRendering;
            }
            catch
            {
            }

            try
            {
                controlTimer.Stop();
            }
            catch
            {
            }

            RestorePlaybackScheduling();
            StopAudio();

            Close();
        }

        private void ClosedHandler(
            object sender,
            EventArgs e)
        {
            closing = true;

            // An explicit close (Escape/Alt+F4) also releases Launcher from
            // its indefinite readiness wait. Normal handoff already set Stop.
            try { if (stopEvent != null) stopEvent.Set(); } catch { }
            DisarmSteamWindowEventGuard();
            BootstrapVisibility.RestoreRecorded(BootLog.Write);

            try
            {
                CompositionTarget.Rendering -=
                    CompositionRendering;
            }
            catch
            {
            }

            try
            {
                controlTimer.Stop();
            }
            catch
            {
            }

            RestorePlaybackScheduling();
            StopAudio();

            try
            {
                if (preloadThread.IsAlive)
                    preloadThread.Join(700);
            }
            catch
            {
            }

            for (int i = 0;
                 i < frameBuffer.Length;
                 i++)
            {
                frameBuffer[i] = null;
            }
            try { audioPlayer.Dispose(); } catch { }

            try
            {
                if (readyEvent != null)
                    readyEvent.Dispose();
            }
            catch { }

            try
            {
                if (stopEvent != null)
                    stopEvent.Dispose();
            }
            catch { }

            try
            {
                if (steamStartedEvent != null)
                    steamStartedEvent.Dispose();
            }
            catch { }

            try
            {
                if (coverReadyEvent != null)
                    coverReadyEvent.Dispose();
            }
            catch { }

            try { if (animationReadyEvent != null) animationReadyEvent.Dispose(); }
            catch { }

            BootLog.Write(
                "WPF FramePlayer resources released. " +
                "renderCallbacks=" +
                renderCallbackCount.ToString() +
                ", frameJumps=" +
                frameJumpCount.ToString() +
                ", cacheMisses=" +
                cacheMissCount.ToString());
        }
    }
}

internal static class AppLang
{
    internal static readonly string[] Names = new string[] {"Auto · Windows", "한국어", "English", "日本語", "简体中文", "Español", "Português (BR)", "Deutsch", "Français"};
    static readonly string[] Codes = new string[] {"ko", "en", "ja", "zh", "es", "pt", "de", "fr"};
    static string FileName { get { return System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "SteamFSE.Language.txt"); } }
    internal static readonly int Saved = Load();
    static int Load() {
        try { return 1 + System.Array.IndexOf(Codes,System.IO.File.ReadAllText(FileName).Trim()); }
        catch { return 0; }
    }
    internal static int Resolve(int selected, string culture) {
        int i = selected > 0 && selected <= Codes.Length ? selected-1 : System.Array.IndexOf(Codes,culture);
        return i < 0 ? 1 : i;
    }
    internal static int Index = Resolve(Saved,System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
    internal static string Save(int selected) {
        System.IO.File.WriteAllText(FileName, selected == 0 ? "auto" : Codes[selected-1]);
        return (new string[] {"앱을 완전히 종료한 뒤 다시 실행하면 적용됩니다.", "Exit the app fully and reopen it to apply.", "アプリを完全に終了して再起動してください。", "请完全退出应用后重新打开。", "Cierre la aplicación por completo y vuelva a abrirla.", "Feche o aplicativo completamente e abra-o novamente.", "App vollständig beenden und neu öffnen.", "Quittez complètement l’application et relancez-la."})[Resolve(selected,System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)];
    }
    internal static readonly string StartText = (new string[] {"Steam 시작 중", "Starting Steam", "Steam を起動中", "正在启动 Steam", "Iniciando Steam", "Iniciando Steam", "Steam wird gestartet", "Démarrage de Steam"})[Index];
}
