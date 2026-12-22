using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace DynamicIsland
{
    public static class Program
    {
        static string lastLog;
        static readonly object logLock = new object();
        static DateTime offlineLogged;
        const long MaxLog = 512 * 1024;

        [STAThread]
        public static void Main()
        {
            using var mutex = new Mutex(true, "DynamicIsland-Einzelinstanz" + Environment.GetEnvironmentVariable("INSEL_INSTANZ"), out bool created);
            // nach einem Selbst-Update startet die neue Version, während die alte sich noch beendet: kurz warten
            if (!created && Array.IndexOf(Environment.GetCommandLineArgs(), "--nach-update") > 0)
            {
                try { created = mutex.WaitOne(TimeSpan.FromSeconds(20)); }
                catch (AbandonedMutexException) { created = true; }
            }
            AppUpdate.CleanupOld(Array.IndexOf(Environment.GetCommandLineArgs(), "--nach-update") > 0);
            if (!created)
            {
                MessageBox.Show("Dynamic Island läuft schon (oben in der Bildschirmmitte).", "Dynamic Island");
                return;
            }

            var app = new Application { ShutdownMode = ShutdownMode.OnMainWindowClose };
            app.DispatcherUnhandledException += (s, e) => { Log(e.Exception); e.Handled = true; };
            AppDomain.CurrentDomain.UnhandledException += (s, e) => Log(e.ExceptionObject as Exception);
            TaskScheduler.UnobservedTaskException += (s, e) => { Log(e.Exception); e.SetObserved(); };
            app.Run(new IslandWindow());
        }

        public static string DataDir =>
            Environment.GetEnvironmentVariable("INSEL_DATEN") is string d && d.Length > 0 ? d :
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "DynamicIsland");

        public static void Log(Exception ex)
        {
            if (ex == null) return;
            try
            {
                lock (logLock)
                {
                    string msg;
                    if (IsOffline(ex))
                    {
                        // kein Internet ist kein Programmfehler: höchstens eine kurze Zeile pro Stunde
                        if ((DateTime.Now - offlineLogged).TotalMinutes < 60) return;
                        offlineLogged = DateTime.Now;
                        msg = "Keine Verbindung: " + ex.GetBaseException().Message;
                    }
                    else
                    {
                        msg = ex.ToString();
                        if (msg == lastLog) return;
                        lastLog = msg;
                    }
                    Directory.CreateDirectory(DataDir);
                    var file = Path.Combine(DataDir, "fehler.log");
                    if (File.Exists(file) && new FileInfo(file).Length > MaxLog) File.Move(file, Path.Combine(DataDir, "fehler.alt.log"), true);   // eine ältere Hälfte bleibt
                    File.AppendAllText(file, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {msg}{Environment.NewLine}{Environment.NewLine}");
                }
            }
            catch { }
        }

        /// <summary>Dienst nicht erreichbar oder Zeit abgelaufen (statt einer Antwort mit Fehlernummer).</summary>
        public static bool IsOffline(Exception ex) => ex switch
        {
            AggregateException a => a.InnerExceptions.Count > 0 && System.Linq.Enumerable.All(a.InnerExceptions, IsOffline),
            System.Net.Http.HttpRequestException h => h.StatusCode == null,
            TaskCanceledException t => t.InnerException is TimeoutException,
            System.Net.WebException or System.Net.Sockets.SocketException => true,
            _ => false
        };
    }
}
