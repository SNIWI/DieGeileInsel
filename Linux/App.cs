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

namespace DynamicIsland.Linux
{
    public static class Program
    {
        static readonly object logLock = new object();
        static Mutex single;
        public static bool Demo;

        [STAThread]
        public static int Main(string[] args)
        {
            Demo = args.Any(a => a == "--demo");
            single = new Mutex(true, "DieGeileInsel.Linux." + Environment.UserName, out bool first);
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
                .With(new X11PlatformOptions { EnableMultiTouch = true })
                .LogToTrace();

        public static void Log(Exception ex)
        {
            if (ex == null) return;
            try
            {
                lock (logLock)
                {
                    Directory.CreateDirectory(Settings.Dir);
                    string f = Path.Combine(Settings.Dir, "protokoll.txt");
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
            RequestedThemeVariant = ThemeVariant.Dark;
            Name = "Die Geile Insel";
        }

        public override void OnFrameworkInitializationCompleted()
        {
            if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            {
                var settings = Settings.Load();
                settings.Save();
                island = new IslandWindow(settings, Program.Demo);
                desktop.MainWindow = island;
                island.Show();
                SetupTray();
            }
            base.OnFrameworkInitializationCompleted();
        }

        void SetupTray()
        {
            try
            {
                var menu = new NativeMenu();
                var open = new NativeMenuItem("Insel öffnen");
                open.Click += (s, e) => island.ShowPage("home");
                var settings = new NativeMenuItem("Einstellungen");
                settings.Click += (s, e) => SettingsWindow.ShowFor(island);
                var quit = new NativeMenuItem("Beenden");
                quit.Click += (s, e) => Quit();
                menu.Items.Add(open);
                menu.Items.Add(settings);
                menu.Items.Add(new NativeMenuItemSeparator());
                menu.Items.Add(quit);
                var tray = new TrayIcon { Icon = new WindowIcon(TrayBitmap()), ToolTipText = "Die Geile Insel", Menu = menu };
                tray.Clicked += (s, e) => island.ShowPage("home");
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
