using System;
using System.IO;
using System.Text;
using System.Threading;

namespace AudioSwitch
{
    /// <summary>
    /// Log-Datei AudioSwitch.log neben der EXE (falls dort nicht beschreibbar: %LOCALAPPDATA%\AudioSwitch).
    /// Fehler und Hänger werden immer geschrieben, ausführliche Einträge nur mit Debug=1 in der INI.
    /// Ab 1 MB wird die Datei in AudioSwitch.old.log umbenannt und neu begonnen.
    /// </summary>
    public static class Log
    {
        private const long MaxSize = 1024 * 1024;
        private const int HangMs = 5000;

        private static readonly object sync = new object();
        private static string path;

        /// <summary>Ausführliche Einträge schreiben (Debug=1 in der INI).</summary>
        public static bool DebugEnabled;

        /// <summary>Was die Oberfläche gerade tut – erscheint bei einem Hänger im Log.</summary>
        public static volatile string CurrentOp = "";

        private static long lastBeat = Environment.TickCount;
        private static Thread watchdog;

        public static string FilePath
        {
            get
            {
                if (path != null) return path;
                string p = Path.Combine(Settings.ExeDir, "AudioSwitch.log");
                try
                {
                    using (FileStream fs = new FileStream(p, FileMode.Append, FileAccess.Write, FileShare.ReadWrite)) { }
                }
                catch
                {
                    string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AudioSwitch");
                    try { Directory.CreateDirectory(dir); } catch { }
                    p = Path.Combine(dir, "AudioSwitch.log");
                }
                path = p;
                return path;
            }
        }

        public static void Error(string what, Exception ex)
        {
            Write("FEHLER", what + (ex != null ? ": " + ex.GetType().Name + ": " + ex.Message + "\r\n" + ex.StackTrace : ""));
        }

        public static void Warn(string text)
        {
            Write("WARNUNG", text);
        }

        public static void Info(string text)
        {
            Write("INFO", text);
        }

        public static void Debug(string text)
        {
            if (DebugEnabled) Write("DEBUG", text);
        }

        private static void Write(string level, string text)
        {
            try
            {
                lock (sync)
                {
                    string p = FilePath;
                    try
                    {
                        FileInfo fi = new FileInfo(p);
                        if (fi.Exists && fi.Length > MaxSize)
                        {
                            string old = Path.Combine(fi.DirectoryName, "AudioSwitch.old.log");
                            if (File.Exists(old)) File.Delete(old);
                            File.Move(p, old);
                        }
                    }
                    catch { }
                    string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + level.PadRight(7) + "  " + text + "\r\n";
                    File.AppendAllText(p, line, Encoding.UTF8);
                }
            }
            catch { }
        }

        // ---------- Hänger-Erkennung ----------

        /// <summary>Wird von der Oberfläche regelmässig aufgerufen (Timer), solange sie reagiert.</summary>
        public static void Heartbeat()
        {
            Interlocked.Exchange(ref lastBeat, Environment.TickCount);
        }

        /// <summary>Startet einen Hintergrund-Thread, der meldet, wenn die Oberfläche länger als 5 s nicht reagiert.</summary>
        public static void StartWatchdog()
        {
            if (watchdog != null) return;
            Heartbeat();
            watchdog = new Thread(WatchdogLoop);
            watchdog.IsBackground = true;
            watchdog.Name = "AudioSwitch-Watchdog";
            watchdog.Start();
        }

        private static void WatchdogLoop()
        {
            bool hanging = false;
            int hangStart = 0;
            string hangOp = "";
            while (true)
            {
                Thread.Sleep(1000);
                int now = Environment.TickCount;
                int since = unchecked(now - (int)Interlocked.Read(ref lastBeat));
                if (!hanging && since > HangMs)
                {
                    hanging = true;
                    hangStart = now - since;
                    hangOp = CurrentOp;
                    Write("HÄNGER", "Oberfläche reagiert seit " + (since / 1000) + " s nicht" +
                        (string.IsNullOrEmpty(hangOp) ? "" : " (Vorgang: " + hangOp + ")"));
                }
                else if (hanging && since < 2000)
                {
                    hanging = false;
                    Write("HÄNGER", "Oberfläche reagiert wieder, nach " + (unchecked(now - hangStart) / 1000) + " s" +
                        (string.IsNullOrEmpty(hangOp) ? "" : " (Vorgang: " + hangOp + ")"));
                }
            }
        }
    }
}
