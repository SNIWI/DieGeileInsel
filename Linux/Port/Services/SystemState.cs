using System;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;

namespace DynamicIsland
{
    /// <summary>
    /// Leerlaufzeit und App im Vordergrund – für Ruhe-Player und App-Profile.
    /// macOS: ioreg (HIDIdleTime) und lsappinfo, beides ohne Zusatzrechte.
    /// Linux: nur unter X11 (XScreenSaver-Erweiterung, xprop). Unter reinem Wayland liefert beides nichts.
    /// Abfragen laufen im Hintergrund und werden zwischengespeichert, damit der Takt nie wartet.
    /// </summary>
    public static class SystemState
    {
        static double idleLast;
        static string appLast;
        static Task idleTask, appTask;
        static DateTime idleAsked = DateTime.MinValue, appAsked = DateTime.MinValue;

        /// <summary>Sekunden seit der letzten Maus- oder Tastatureingabe (0 = unbekannt).</summary>
        public static double IdleSeconds
        {
            get
            {
#if MACOS
                Refresh(ref idleTask, ref idleAsked, 1.5, async () =>
                {
                    var (ok, o) = await Proc.RunAsync("/usr/sbin/ioreg", "-c", "IOHIDSystem", "-d", "4");
                    if (!ok || o == null) return;
                    var line = o.Split('\n').FirstOrDefault(l => l.Contains("\"HIDIdleTime\""));
                    var num = line?.Split('=').LastOrDefault()?.Trim();
                    if (long.TryParse(num, out var ns)) idleLast = ns / 1e9;
                });
                return idleLast;
#else
                return X11Idle();
#endif
            }
        }

        /// <summary>Name der App vorne (Prozessname bzw. App-Name), null = unbekannt oder die Island selbst.</summary>
        public static string ForegroundApp
        {
            get
            {
                Refresh(ref appTask, ref appAsked, 0.9, async () =>
                {
#if MACOS
                    var (ok, asn) = await Proc.RunAsync("/usr/bin/lsappinfo", "front");
                    asn = asn?.Trim();
                    if (!ok || string.IsNullOrEmpty(asn)) { appLast = null; return; }
                    var (ok2, info) = await Proc.RunAsync("/usr/bin/lsappinfo", "info", "-only", "name", asn);
                    // Ausgabe: "LSDisplayName"="Safari"
                    var name = ok2 ? info?.Split('=').LastOrDefault()?.Trim().Trim('"') : null;
                    appLast = string.IsNullOrEmpty(name) || name == "DieGeileInsel" ? null : name;
#else
                    var (ok, a) = await Proc.RunAsync("xprop", "-root", "_NET_ACTIVE_WINDOW");
                    var id = ok ? a?.Split(' ').LastOrDefault()?.Trim() : null;
                    if (string.IsNullOrEmpty(id) || id == "0x0") { appLast = null; return; }
                    var (ok2, p) = await Proc.RunAsync("xprop", "-id", id, "_NET_WM_PID");
                    var pidText = ok2 ? p?.Split('=').LastOrDefault()?.Trim() : null;
                    if (!int.TryParse(pidText, out var pid) || pid == Environment.ProcessId) { appLast = null; return; }
                    try { using var proc = Process.GetProcessById(pid); appLast = proc.ProcessName; } catch { appLast = null; }
#endif
                });
                return appLast;
            }
        }

        static void Refresh(ref Task task, ref DateTime asked, double seconds, Func<Task> run)
        {
            if (task != null && !task.IsCompleted) return;
            if ((DateTime.Now - asked).TotalSeconds < seconds) return;
            asked = DateTime.Now;
            task = Task.Run(async () => { try { await run(); } catch (Exception ex) { Program.Log(ex); } });
        }

#if !MACOS
        // ---- X11: XScreenSaverQueryInfo liefert die Leerlaufzeit in Millisekunden ----
        [DllImport("libX11.so.6")] static extern IntPtr XOpenDisplay(IntPtr name);
        [DllImport("libX11.so.6")] static extern IntPtr XDefaultRootWindow(IntPtr display);
        [DllImport("libXss.so.1")] static extern IntPtr XScreenSaverAllocInfo();
        [DllImport("libXss.so.1")] static extern int XScreenSaverQueryInfo(IntPtr display, IntPtr drawable, IntPtr info);

        static IntPtr xDisplay, xInfo;
        static bool xFailed;

        static double X11Idle()
        {
            if (xFailed) return 0;
            try
            {
                if (xDisplay == IntPtr.Zero)
                {
                    xDisplay = XOpenDisplay(IntPtr.Zero);
                    if (xDisplay == IntPtr.Zero) { xFailed = true; return 0; }
                    xInfo = XScreenSaverAllocInfo();
                }
                if (XScreenSaverQueryInfo(xDisplay, XDefaultRootWindow(xDisplay), xInfo) == 0) return 0;
                // struct XScreenSaverInfo { Window window; int state; int kind; unsigned long til_or_since; unsigned long idle; … }
                return Marshal.ReadInt64(xInfo, 24) / 1000.0;
            }
            catch (Exception ex) when (ex is DllNotFoundException || ex is EntryPointNotFoundException)
            {
                xFailed = true;   // kein X11 / keine libXss: Ruhe-Player bleibt aus
                return 0;
            }
        }
#endif
    }
}
