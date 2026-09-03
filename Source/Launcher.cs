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
using Microsoft.Win32;

namespace SteamFSE
{
    internal static class Program
    {
        private const string MutexName = "SteamFSE.Home.Mutex.v3";
        private const string ActivateEventName = "SteamFSE.Home.Activate.v3";
        private static readonly string RuntimeLog =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                         "SteamFSE", "SteamFSE_Runtime.log");

        [STAThread]
        private static void Main()
        {
            bool createdNew = false;

            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    SignalExistingInstance();
                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(RuntimeLog));
                Log("SteamFSE v0.2.3 process started.");

                using (EventWaitHandle activateEvent =
                    new EventWaitHandle(false, EventResetMode.AutoReset, ActivateEventName))
                {
                    // Cold boot phase:
                    // Show splash only while Steam is being prepared.
                    IntPtr readySteamWindow = IntPtr.Zero;

                    try
                    {
                        Application app = new Application();
                        app.ShutdownMode = ShutdownMode.OnExplicitShutdown;

                        SteamSplashWindow splash = new SteamSplashWindow(delegate(IntPtr hWnd)
                        {
                            readySteamWindow = hWnd;
                        });

                        app.Run(splash);
                    }
                    catch (Exception ex)
                    {
                        Log("Splash phase exception: " + ex);
                    }

                    // IMPORTANT:
                    // At this point the WPF window, MediaElement, dispatcher UI, and media
                    // playback have been completely destroyed. Keep only this lightweight
                    // non-UI shell process alive for FSE persistence.
                    Thread.Sleep(250);

                    if (readySteamWindow != IntPtr.Zero)
                    {
                        SteamController.BringWindowForward(readySteamWindow);
                    }
                    else
                    {
                        SteamController.OpenGamepadUiAndFocus(3000);
                    }

                    Log("Entered headless shell persistence loop.");
                    HeadlessShellLoop(activateEvent);
                }
            }
        }

        private static void SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle existingEvent = EventWaitHandle.OpenExisting(ActivateEventName))
                {
                    existingEvent.Set();
                }
            }
            catch
            {
            }
        }

        private static void HeadlessShellLoop(EventWaitHandle activateEvent)
        {
            DateTime lastRestartAttemptUtc = DateTime.MinValue;

            while (true)
            {
                try
                {
                    // Game Bar / hardware Home activation.
                    if (activateEvent.WaitOne(1000))
                    {
                        Log("Secondary FSE activation received.");
                        SteamController.OpenGamepadUiAndFocus(3000);
                        continue;
                    }

                    // FSE expects its home-shell process to stay alive.
                    // If Steam was fully closed, bring it back without recreating WPF/media.
                    if (!SteamController.IsSteamRunning() &&
                        (DateTime.UtcNow - lastRestartAttemptUtc).TotalSeconds >= 3)
                    {
                        lastRestartAttemptUtc = DateTime.UtcNow;
                        Log("Steam process not found; relaunching headlessly.");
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
                File.AppendAllText(RuntimeLog,
                    "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + "] " + text + Environment.NewLine);
            }
            catch
            {
            }
        }
    }

    internal sealed class SteamSplashWindow : Window
    {
        private const int InitialHandshakeDelayMs = 650;
        private const int SteamReadyTimeoutMs = 45000;
        private const int FadeOutMs = 260;

        private readonly Action<IntPtr> onSteamReady;
        private readonly Grid rootGrid;
        private readonly MediaElement media;
        private readonly Image fallbackImage;
        private readonly TextBlock statusText;

        private volatile bool closing;
        private bool mediaAvailable;

        public SteamSplashWindow(Action<IntPtr> steamReadyCallback)
        {
            onSteamReady = steamReadyCallback;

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
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Program.Log("Splash window loaded.");
            PrepareSplash();

            ThreadPool.QueueUserWorkItem(delegate
            {
                Thread.Sleep(InitialHandshakeDelayMs);
                ColdLaunchWorker();
            });
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            closing = true;
            DestroyMedia();
        }

        private void PrepareSplash()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string videoPath = Path.Combine(baseDir, "Splash.mp4");
            string imagePath = Path.Combine(baseDir, "Splash.png");

            if (File.Exists(imagePath))
            {
                try
                {
                    fallbackImage.Source = new BitmapImage(new Uri(imagePath, UriKind.Absolute));
                }
                catch
                {
                }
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
                    Program.Log("Custom Splash.mp4 playback requested.");
                    return;
                }
                catch (Exception ex)
                {
                    Program.Log("Video setup failed: " + ex.Message);
                }
            }

            mediaAvailable = false;
            media.Visibility = Visibility.Collapsed;
            fallbackImage.Visibility = Visibility.Visible;
            Program.Log("Using static Splash.png.");
        }

        private void MediaOpened(object sender, RoutedEventArgs e)
        {
            mediaAvailable = true;
            fallbackImage.Visibility = Visibility.Collapsed;
            media.Visibility = Visibility.Visible;

            try { media.Play(); } catch { }
            Program.Log("Splash video opened.");
        }

        private void MediaEnded(object sender, RoutedEventArgs e)
        {
            if (closing) return;

            try
            {
                media.Position = TimeSpan.Zero;
                media.Play();
            }
            catch
            {
            }
        }

        private void MediaFailed(object sender, ExceptionRoutedEventArgs e)
        {
            mediaAvailable = false;
            try { media.Stop(); } catch { }

            media.Visibility = Visibility.Collapsed;
            fallbackImage.Visibility = Visibility.Visible;
            Program.Log("Splash video failed; switched to static image.");
        }

        private void ColdLaunchWorker()
        {
            try
            {
                string steamExe = SteamController.FindSteamExe();

                if (String.IsNullOrEmpty(steamExe) || !File.Exists(steamExe))
                {
                    ShowError("Steam을 찾을 수 없습니다. Steam 설치/로그인을 확인하세요.");
                    return;
                }

                if (SteamController.IsSteamRunning())
                {
                    SteamController.RequestGamepadUi();
                }
                else
                {
                    SteamController.LaunchSteamGamepad();
                }

                DateTime deadline = DateTime.UtcNow.AddMilliseconds(SteamReadyTimeoutMs);

                while (DateTime.UtcNow < deadline && !closing)
                {
                    IntPtr steamWindow = SteamController.FindBestSteamWindow();

                    if (steamWindow != IntPtr.Zero)
                    {
                        Program.Log("Steam window detected; destroying splash UI before focus handoff.");

                        Dispatcher.BeginInvoke(new Action(delegate
                        {
                            FadeDestroyAndExit(steamWindow);
                        }));
                        return;
                    }

                    Thread.Sleep(160);
                }

                if (SteamController.IsSteamRunning())
                {
                    Program.Log("Steam running but large window detection timed out; ending splash safely.");
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        FadeDestroyAndExit(IntPtr.Zero);
                    }));
                }
                else
                {
                    ShowError("Steam 실행에 실패했습니다. Win+F11로 데스크톱에서 Steam 상태를 확인하세요.");
                }
            }
            catch (Exception ex)
            {
                ShowError("SteamFSE 오류: " + ex.Message);
                Program.Log("Cold launch exception: " + ex);
            }
        }

        private void FadeDestroyAndExit(IntPtr steamWindow)
        {
            if (closing) return;

            DoubleAnimation fade = new DoubleAnimation
            {
                From = 1.0,
                To = 0.0,
                Duration = TimeSpan.FromMilliseconds(FadeOutMs),
                FillBehavior = FillBehavior.Stop
            };

            fade.Completed += delegate
            {
                try
                {
                    onSteamReady(steamWindow);
                }
                catch
                {
                }

                // Critical v0.2.3 change:
                // do not Hide() and keep WPF/MediaElement alive.
                // Destroy everything before Steam receives foreground/controller focus.
                DestroyMedia();

                closing = true;

                try { Close(); } catch { }

                try
                {
                    if (Application.Current != null)
                        Application.Current.Shutdown();
                }
                catch
                {
                }
            };

            BeginAnimation(Window.OpacityProperty, fade);
        }

        private void DestroyMedia()
        {
            try { media.Stop(); } catch { }
            try { media.Close(); } catch { }

            try
            {
                media.Source = null;
                media.MediaOpened -= MediaOpened;
                media.MediaEnded -= MediaEnded;
                media.MediaFailed -= MediaFailed;
            }
            catch
            {
            }

            try
            {
                fallbackImage.Source = null;
            }
            catch
            {
            }

            Program.Log("Splash media/UI resources released.");
        }

        private void ShowError(string message)
        {
            if (!Dispatcher.CheckAccess())
            {
                Dispatcher.BeginInvoke(new Action(delegate { ShowError(message); }));
                return;
            }

            statusText.Text = message;
            statusText.Foreground = new SolidColorBrush(Color.FromRgb(240, 190, 190));
        }
    }

    internal static class SteamController
    {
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

        public static bool IsSteamRunning()
        {
            try { return Process.GetProcessesByName("steam").Length > 0; }
            catch { return false; }
        }

        public static void LaunchSteamGamepad()
        {
            string steamExe = FindSteamExe();
            if (String.IsNullOrEmpty(steamExe) || !File.Exists(steamExe))
                return;

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = steamExe,
                    Arguments = "-gamepadui",
                    WorkingDirectory = Path.GetDirectoryName(steamExe),
                    UseShellExecute = true
                });

                Program.Log("Steam launched with -gamepadui.");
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
                Process.Start(new ProcessStartInfo
                {
                    FileName = "steam://open/gamepadui",
                    UseShellExecute = true
                });

                Program.Log("steam://open/gamepadui requested.");
            }
            catch (Exception ex)
            {
                Program.Log("Gamepad URI request failed: " + ex.Message);
                LaunchSteamGamepad();
            }
        }

        public static void OpenGamepadUiAndFocus(int timeoutMs)
        {
            if (IsSteamRunning())
                RequestGamepadUi();
            else
                LaunchSteamGamepad();

            WaitForSteamAndFocus(timeoutMs);
        }

        public static void WaitForSteamAndFocus(int timeoutMs)
        {
            DateTime deadline = DateTime.UtcNow.AddMilliseconds(timeoutMs);

            while (DateTime.UtcNow < deadline)
            {
                IntPtr hWnd = FindBestSteamWindow();

                if (hWnd != IntPtr.Zero)
                {
                    BringWindowForward(hWnd);
                    Program.Log("Steam window foreground requested.");
                    return;
                }

                Thread.Sleep(100);
            }
        }

        public static void BringWindowForward(IntPtr hWnd)
        {
            if (hWnd == IntPtr.Zero) return;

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

        public static IntPtr FindBestSteamWindow()
        {
            IntPtr best = IntPtr.Zero;
            long bestArea = 0;

            double sw = SystemParameters.PrimaryScreenWidth;
            double sh = SystemParameters.PrimaryScreenHeight;
            long minArea = (long)(sw * sh * 0.35);

            EnumWindowsProc callback = delegate(IntPtr hWnd, IntPtr lParam)
            {
                try
                {
                    if (!IsWindowVisible(hWnd)) return true;

                    uint pid;
                    GetWindowThreadProcessId(hWnd, out pid);
                    if (pid == 0) return true;

                    Process p = Process.GetProcessById((int)pid);
                    string name = p.ProcessName.ToLowerInvariant();

                    if (name != "steam" && name != "steamwebhelper")
                        return true;

                    RECT r;
                    if (!GetWindowRect(hWnd, out r))
                        return true;

                    long width = Math.Max(0, r.Right - r.Left);
                    long height = Math.Max(0, r.Bottom - r.Top);
                    long area = width * height;

                    if (area >= minArea && area > bestArea)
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

            EnumWindows(callback, IntPtr.Zero);
            return best;
        }

        public static string FindSteamExe()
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

        private static string ReadRegistryString(RegistryKey root, string subKey, string valueName)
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

        private static string NormalizeSteamExe(string value)
        {
            if (String.IsNullOrEmpty(value)) return null;
            value = value.Replace('/', '\\').Trim().Trim('"');
            return File.Exists(value) ? value : null;
        }

        private static string CombineSteamPath(string value)
        {
            if (String.IsNullOrEmpty(value)) return null;
            value = value.Replace('/', '\\').Trim().Trim('"');
            string candidate = Path.Combine(value, "steam.exe");
            return File.Exists(candidate) ? candidate : null;
        }
    }
}
