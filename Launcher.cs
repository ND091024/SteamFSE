using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace SteamFSE
{
    internal static class Program
    {
        private const string MutexName = "SteamFSE.Home.Mutex.v2";
        private const string ActivateEventName = "SteamFSE.Home.Activate.v2";

        [STAThread]
        private static void Main()
        {
            bool createdNew = false;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    try
                    {
                        using (EventWaitHandle existingEvent = EventWaitHandle.OpenExisting(ActivateEventName))
                            existingEvent.Set();
                    }
                    catch { }
                    return;
                }

                using (EventWaitHandle activateEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName))
                {
                    Application app = new Application();
                    app.ShutdownMode = ShutdownMode.OnExplicitShutdown;
                    app.Run(new SteamHomeWindow(activateEvent));
                }
            }
        }
    }

    internal sealed class SteamHomeWindow : Window
    {
        private const int InitialHandshakeDelayMs = 650;
        private const int SteamReadyTimeoutMs = 45000;
        private const int RelaunchDelayMs = 2500;
        private const int FadeOutMs = 320;

        private readonly EventWaitHandle activateEvent;
        private readonly Thread activateThread;
        private readonly DispatcherTimer watchdogTimer;

        private readonly Grid rootGrid;
        private readonly MediaElement media;
        private readonly Image fallbackImage;
        private readonly TextBlock statusText;

        private volatile bool shuttingDown;
        private bool launchInProgress;
        private bool mediaAvailable;
        private DateTime lastLaunchAttemptUtc = DateTime.MinValue;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);
        [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);
        [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
        private const int SW_RESTORE = 9;

        public SteamHomeWindow(EventWaitHandle activationEvent)
        {
            activateEvent = activationEvent;

            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ShowInTaskbar = false;
            Topmost = true;
            Background = Brushes.Black;
            AllowsTransparency = false;

            rootGrid = new Grid { Background = Brushes.Black };
            Content = rootGrid;

            fallbackImage = new Image
            {
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                Visibility = Visibility.Collapsed
            };
            rootGrid.Children.Add(fallbackImage);

            media = new MediaElement
            {
                LoadedBehavior = MediaState.Manual,
                UnloadedBehavior = MediaState.Manual,
                Stretch = Stretch.Uniform,
                HorizontalAlignment = HorizontalAlignment.Stretch,
                VerticalAlignment = VerticalAlignment.Stretch,
                Volume = 1.0,
                ScrubbingEnabled = true
            };
            media.MediaOpened += MediaOpened;
            media.MediaEnded += MediaEnded;
            media.MediaFailed += MediaFailed;
            rootGrid.Children.Add(media);

            statusText = new TextBlock
            {
                Text = "",
                Foreground = new SolidColorBrush(Color.FromArgb(180, 220, 220, 220)),
                FontFamily = new FontFamily("Segoe UI"),
                FontSize = 18,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Bottom,
                Margin = new Thickness(24, 24, 24, 42),
                TextAlignment = TextAlignment.Center
            };
            rootGrid.Children.Add(statusText);

            Loaded += OnLoaded;
            Closing += OnClosing;

            activateThread = new Thread(ActivationLoop)
            {
                IsBackground = true,
                Name = "SteamFSE-Activation"
            };

            watchdogTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(2)
            };
            watchdogTimer.Tick += WatchdogTick;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            PrepareSplash();
            activateThread.Start();
            watchdogTimer.Start();

            ThreadPool.QueueUserWorkItem(_ =>
            {
                Thread.Sleep(InitialHandshakeDelayMs);
                RequestSteamGamepadUi();
            });
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            shuttingDown = true;
            try { activateEvent.Set(); } catch { }
            try { watchdogTimer.Stop(); } catch { }
            try { media.Stop(); } catch { }
        }

        private void PrepareSplash()
        {
            Opacity = 1.0;
            statusText.Text = "";

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string videoPath = Path.Combine(baseDir, "Splash.mp4");
            string imagePath = Path.Combine(baseDir, "Splash.png");

            if (File.Exists(imagePath))
            {
                try
                {
                    fallbackImage.Source = new BitmapImage(new Uri(imagePath, UriKind.Absolute));
                }
                catch { }
            }

            if (File.Exists(videoPath))
            {
                try
                {
                    media.Source = new Uri(videoPath, UriKind.Absolute);
                    media.Position = TimeSpan.Zero;
                    media.Visibility = Visibility.Visible;
                    fallbackImage.Visibility = Visibility.Collapsed;
                    media.Play();
                    return;
                }
                catch { }
            }

            mediaAvailable = false;
            media.Visibility = Visibility.Collapsed;
            fallbackImage.Visibility = Visibility.Visible;
        }

        private void MediaOpened(object sender, RoutedEventArgs e)
        {
            mediaAvailable = true;
            fallbackImage.Visibility = Visibility.Collapsed;
            media.Visibility = Visibility.Visible;
            media.Play();
        }

        private void MediaEnded(object sender, RoutedEventArgs e)
        {
            if (shuttingDown) return;
            try
            {
                media.Position = TimeSpan.Zero;
                media.Play();
            }
            catch { }
        }

        private void MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            mediaAvailable = false;
            media.Visibility = Visibility.Collapsed;
            fallbackImage.Visibility = Visibility.Visible;
        }

        private void ActivationLoop()
        {
            while (!shuttingDown)
            {
                try
                {
                    activateEvent.WaitOne();
                    if (shuttingDown) return;

                    Dispatcher.BeginInvoke(new Action(() =>
                    {
                        ShowSplash();
                    }));

                    ThreadPool.QueueUserWorkItem(_ => RequestSteamGamepadUi());
                }
                catch
                {
                    Thread.Sleep(250);
                }
            }
        }

        private void WatchdogTick(object sender, EventArgs e)
        {
            if (launchInProgress) return;

            if (!IsSteamRunning() &&
                (DateTime.UtcNow - lastLaunchAttemptUtc).TotalMilliseconds >= RelaunchDelayMs)
            {
                ShowSplash();
                ThreadPool.QueueUserWorkItem(_ => RequestSteamGamepadUi());
            }
        }

        private void ShowSplash()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(ShowSplash));
                return;
            }

            Opacity = 1.0;
            Topmost = true;
            statusText.Text = "";
            Show();
            WindowState = WindowState.Maximized;
            Activate();

            if (mediaAvailable)
            {
                try
                {
                    media.Position = TimeSpan.Zero;
                    media.Play();
                }
                catch { }
            }
            else
            {
                PrepareSplash();
            }
        }

        private void HideSplashWithFade()
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(HideSplashWithFade));
                return;
            }

            DoubleAnimation fade = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromMilliseconds(FadeOutMs),
                FillBehavior = FillBehavior.Stop
            };

            fade.Completed += (s, e) =>
            {
                try { media.Pause(); } catch { }
                Opacity = 1.0;
                Topmost = false;
                Hide();
            };

            BeginAnimation(Window.OpacityProperty, fade);
        }

        private void RequestSteamGamepadUi()
        {
            lock (this)
            {
                if (launchInProgress) return;
                launchInProgress = true;
            }

            try
            {
                lastLaunchAttemptUtc = DateTime.UtcNow;

                string steamExe = FindSteamExe();
                if (String.IsNullOrEmpty(steamExe) || !File.Exists(steamExe))
                {
                    ShowError("Steam을 찾을 수 없습니다. Steam 설치/로그인을 확인하세요.");
                    return;
                }

                if (IsSteamRunning())
                    StartShellUri("steam://open/gamepadui");
                else
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = steamExe,
                        Arguments = "-gamepadui",
                        WorkingDirectory = Path.GetDirectoryName(steamExe),
                        UseShellExecute = true
                    });

                DateTime deadline = DateTime.UtcNow.AddMilliseconds(SteamReadyTimeoutMs);

                while (DateTime.UtcNow < deadline && !shuttingDown)
                {
                    IntPtr steamWindow = FindBestSteamWindow();
                    if (steamWindow != IntPtr.Zero)
                    {
                        BringWindowForward(steamWindow);
                        HideSplashWithFade();
                        return;
                    }

                    Thread.Sleep(160);
                }

                if (IsSteamRunning())
                    HideSplashWithFade();
                else
                    ShowError("Steam 실행에 실패했습니다. Win+F11로 데스크톱에서 Steam 상태를 확인하세요.");
            }
            catch (Exception ex)
            {
                ShowError("SteamFSE 오류: " + ex.Message);
            }
            finally
            {
                lock (this) launchInProgress = false;
            }
        }

        private void StartShellUri(string uri)
        {
            try
            {
                Process.Start(new ProcessStartInfo { FileName = uri, UseShellExecute = true });
            }
            catch
            {
                string steamExe = FindSteamExe();
                if (!String.IsNullOrEmpty(steamExe) && File.Exists(steamExe))
                {
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = steamExe,
                        Arguments = "-gamepadui",
                        WorkingDirectory = Path.GetDirectoryName(steamExe),
                        UseShellExecute = true
                    });
                }
            }
        }

        private void BringWindowForward(IntPtr hWnd)
        {
            try
            {
                if (IsIconic(hWnd)) ShowWindow(hWnd, SW_RESTORE);
                SetForegroundWindow(hWnd);
            }
            catch { }
        }

        private IntPtr FindBestSteamWindow()
        {
            IntPtr best = IntPtr.Zero;
            long bestArea = 0;

            double sw = SystemParameters.PrimaryScreenWidth;
            double sh = SystemParameters.PrimaryScreenHeight;
            long minArea = (long)(sw * sh * 0.35);

            EnumWindows((hWnd, lParam) =>
            {
                try
                {
                    if (!IsWindowVisible(hWnd)) return true;

                    uint pid;
                    GetWindowThreadProcessId(hWnd, out pid);
                    if (pid == 0) return true;

                    Process p = Process.GetProcessById((int)pid);
                    string name = p.ProcessName.ToLowerInvariant();
                    if (name != "steam" && name != "steamwebhelper") return true;

                    RECT r;
                    if (!GetWindowRect(hWnd, out r)) return true;

                    long width = Math.Max(0, r.Right - r.Left);
                    long height = Math.Max(0, r.Bottom - r.Top);
                    long area = width * height;

                    if (area >= minArea && area > bestArea)
                    {
                        bestArea = area;
                        best = hWnd;
                    }
                }
                catch { }
                return true;
            }, IntPtr.Zero);

            return best;
        }

        private bool IsSteamRunning()
        {
            try { return Process.GetProcessesByName("steam").Length > 0; }
            catch { return false; }
        }

        private string FindSteamExe()
        {
            string value;

            value = ReadRegistryString(Registry.CurrentUser, @"Software\Valve\Steam", "SteamExe");
            value = NormalizeSteamExe(value);
            if (!String.IsNullOrEmpty(value)) return value;

            value = ReadRegistryString(Registry.CurrentUser, @"Software\Valve\Steam", "SteamPath");
            value = CombineSteamPath(value);
            if (!String.IsNullOrEmpty(value)) return value;

            value = ReadRegistryString(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Valve\Steam", "InstallPath");
            value = CombineSteamPath(value);
            if (!String.IsNullOrEmpty(value)) return value;

            value = ReadRegistryString(Registry.LocalMachine, @"SOFTWARE\Valve\Steam", "InstallPath");
            value = CombineSteamPath(value);
            if (!String.IsNullOrEmpty(value)) return value;

            string[] defaults = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam", "steam.exe"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Steam", "steam.exe")
            };

            foreach (string candidate in defaults)
                if (File.Exists(candidate)) return candidate;

            return null;
        }

        private string ReadRegistryString(RegistryKey root, string subKey, string valueName)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(subKey))
                {
                    if (key == null) return null;
                    object value = key.GetValue(valueName);
                    return value == null ? null : Convert.ToString(value);
                }
            }
            catch { return null; }
        }

        private string NormalizeSteamExe(string value)
        {
            if (String.IsNullOrEmpty(value)) return null;
            value = value.Replace('/', '\\').Trim().Trim('"');
            return File.Exists(value) ? value : null;
        }

        private string CombineSteamPath(string value)
        {
            if (String.IsNullOrEmpty(value)) return null;
            value = value.Replace('/', '\\').Trim().Trim('"');
            string candidate = Path.Combine(value, "steam.exe");
            return File.Exists(candidate) ? candidate : null;
        }

        private void ShowError(string message)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(() => ShowError(message)));
                return;
            }

            ShowSplash();
            statusText.Text = message;
            statusText.Foreground = new SolidColorBrush(Color.FromRgb(240, 190, 190));
        }
    }
}
