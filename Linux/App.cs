using System;
using System.IO;
using System.Linq;
using System.Threading;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;

namespace DynamicIsland
{
    public static class Program
    {
        static readonly object logLock = new object();
        static Mutex single;
        public static bool Demo;
        /// <summary>Demo: diesen Hinweis nach dem Start zeigen (--demo-alert=notification|bluetooth|volume|brightness|reminder|rain|update|focus).</summary>
        public static string DemoAlert;

        [STAThread]
        public static int Main(string[] args)
        {
            Demo = args.Any(a => a == "--demo" || a.StartsWith("--demo-alert="));
            DemoAlert = args.FirstOrDefault(a => a.StartsWith("--demo-alert="))?.Substring(13);
#if MACOS
            MacMisc.FixPath();
            single = new Mutex(true, "DieGeileInsel.Mac." + Environment.UserName + Environment.GetEnvironmentVariable("INSEL_INSTANZ"), out bool first);
#else
            single = new Mutex(true, "DieGeileInsel.Linux." + Environment.UserName + Environment.GetEnvironmentVariable("INSEL_INSTANZ"), out bool first);
#endif
            if (!first) { Console.WriteLine("Die Geile Insel läuft bereits."); return 0; }
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log(e.ExceptionObject as Exception);
            try
            {
                return BuildAvaloniaApp().StartWithClassicDesktopLifetime(args, ShutdownMode.OnExplicitShutdown);
            }
            catch (Exception ex) { Log(ex); Console.Error.WriteLine(ex); return 1; }
        }

        public static AppBuilder BuildAvaloniaApp() =>
            AppBuilder.Configure<App>()
                .UsePlatformDetect()
                .WithInterFont()
#if MACOS
                .With(new MacOSPlatformOptions { ShowInDock = false, DisableDefaultApplicationMenuItems = true })
#else
                .With(new X11PlatformOptions { EnableMultiTouch = true })
#endif
                .LogToTrace();

        /// <summary>Datenordner: $XDG_CONFIG_HOME/die-geile-insel (Standard ~/.config/die-geile-insel), macOS: ~/Library/Application Support/die-geile-insel.</summary>
        public static string DataDir
        {
            get
            {
#if MACOS
                string own = Environment.GetEnvironmentVariable("INSEL_DATEN");
                if (!string.IsNullOrWhiteSpace(own)) return own;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Library", "Application Support", "die-geile-insel");
#endif
                string cfg = Environment.GetEnvironmentVariable("XDG_CONFIG_HOME");
                if (string.IsNullOrWhiteSpace(cfg)) cfg = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config");
                return Path.Combine(cfg, "die-geile-insel");
            }
        }

        /// <summary>Dienst nicht erreichbar oder Zeit abgelaufen (statt einer Antwort mit Fehlernummer).</summary>
        public static bool IsOffline(Exception ex) => ex switch
        {
            AggregateException a => a.InnerExceptions.Count > 0 && System.Linq.Enumerable.All(a.InnerExceptions, IsOffline),
            System.Net.Http.HttpRequestException h => h.StatusCode == null,
            System.Threading.Tasks.TaskCanceledException t => t.InnerException is TimeoutException,
            System.Net.WebException or System.Net.Sockets.SocketException => true,
            _ => false
        };

        public static void Log(Exception ex)
        {
            if (ex == null) return;
            try
            {
                lock (logLock)
                {
                    Directory.CreateDirectory(DataDir);
                    string f = Path.Combine(DataDir, "protokoll.txt");
                    if (File.Exists(f) && new FileInfo(f).Length > 512 * 1024) File.Delete(f);
                    File.AppendAllText(f, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {ex.GetType().Name}: {ex.Message}\n{ex.StackTrace}\n\n");
                }
            }
            catch { }
        }
    }

    public sealed class App : Application
    {
        IslandWindow island;

        public override void Initialize()
        {
            Styles.Add(new FluentTheme());
            // WPF-Verhalten: Eingabefelder ohne Mindestgröße des Fluent-Designs (sonst wachsen die Seiten)
            Styles.Add(new Avalonia.Styling.Style(x => Avalonia.Styling.Selectors.OfType<TextBox>(x))
            {
                Setters = { new Avalonia.Styling.Setter(Avalonia.Layout.Layoutable.MinHeightProperty, 0.0),
                            new Avalonia.Styling.Setter(Avalonia.Layout.Layoutable.MinWidthProperty, 0.0) }
            });
            RequestedThemeVariant = ThemeVariant.Dark;
            Name = "Die Geile Insel";
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                Wpf.Init();
                island = new IslandWindow();
                desktop.MainWindow = island;
                island.Show();
                SetupTray();
                // Fehlersuche: INSEL_DUMP=1 → liegt „baum.jetzt“ im Datenordner, wird der Element-Baum nach „baum.txt“ geschrieben
                if (Environment.GetEnvironmentVariable("INSEL_DUMP") == "1")
                    AppDomain.CurrentDomain.FirstChanceException += (s, e) =>
                    {
                        if (e.Exception is System.Net.HttpListenerException || e.Exception is OperationCanceledException) return;
                        try { System.IO.File.AppendAllText(System.IO.Path.Combine(Program.DataDir, "ausnahmen.txt"), DateTime.Now.ToString("HH:mm:ss ") + e.Exception.GetType().Name + ": " + e.Exception.Message + "\n" + new System.Diagnostics.StackTrace(1, false).ToString().Split('\n').Take(8).Aggregate("", (a, b) => a + b + "\n")); } catch { }
                    };
                if (Environment.GetEnvironmentVariable("INSEL_DUMP") == "1")
                    Avalonia.Threading.DispatcherTimer.Run(() =>
                    {
                        var trigger = System.IO.Path.Combine(Program.DataDir, "baum.jetzt");
                        if (!System.IO.File.Exists(trigger)) return true;
                        try { System.IO.File.Delete(trigger); } catch { }
                        var sb = new System.Text.StringBuilder("Baum:\n");
                        void Walk(Avalonia.Visual v, int d)
                        {
                            if (d > 40) return;
                            sb.Append(new string(' ', d * 2)).Append(v.GetType().Name).Append(' ')
                              .Append($"{v.Bounds.X:0},{v.Bounds.Y:0} {v.Bounds.Width:0}x{v.Bounds.Height:0} op={v.Opacity:0.##} vis={v.IsVisible}")
                              .Append(v.RenderTransform != null ? " rt=" + v.RenderTransform.Value : "").Append('\n');
                            foreach (var c in Avalonia.VisualTree.VisualExtensions.GetVisualChildren(v)) Walk(c, d + 1);
                        }
                        Walk(island, 0);
                        System.IO.File.WriteAllText(System.IO.Path.Combine(Program.DataDir, "baum.txt"), sb.ToString());
                        return true;
                    }, TimeSpan.FromSeconds(1));
            }
            base.OnFrameworkInitializationCompleted();
        }

        void SetupTray()
        {
            try
            {
                var menu = new NativeMenu();
                var open = new NativeMenuItem("Insel öffnen");
                open.Click += (s, e) => island.OpenDashboard();
                var settings = new NativeMenuItem("Einstellungen");
                settings.Click += (s, e) => island.OpenSetup();
                var quit = new NativeMenuItem("Beenden");
                quit.Click += (s, e) => Quit();
                menu.Items.Add(open);
                menu.Items.Add(settings);
                menu.Items.Add(new NativeMenuItemSeparator());
                menu.Items.Add(quit);
                var tray = new TrayIcon { Icon = new WindowIcon(TrayBitmap()), ToolTipText = "Die Geile Insel", Menu = menu };
                tray.Clicked += (s, e) => island.OpenDashboard();
                TrayIcon.SetIcons(this, new TrayIcons { tray });
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        /// <summary>Kleines Symbol: schwarze Pille auf hellem Kreis.</summary>
        static Bitmap TrayBitmap()
        {
            var rtb = new RenderTargetBitmap(new PixelSize(64, 64));
            using (var dc = rtb.CreateDrawingContext())
            {
                dc.DrawEllipse(new SolidColorBrush(Color.FromRgb(0xF2, 0xF2, 0xF7)), null, new Point(32, 32), 30, 30);
                dc.DrawRectangle(Brushes.Black, null, new RoundedRect(new Rect(12, 24, 40, 16), 8));
            }
            return rtb;
        }

        public static void Quit()
        {
            if (Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime d) d.Shutdown();
        }
    }
}
