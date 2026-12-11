using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace AudioSwitch
{
    static class Program
    {
        /// <summary>Signal, mit dem ein zweiter Start die laufende Instanz bittet, die Einstellungen zu zeigen.</summary>
        public const string ShowSettingsEventName = "Local\\AudioSwitch_ShowSettings";

        [DllImport("user32.dll")]
        static extern bool AllowSetForegroundWindow(int processId);

        [STAThread]
        static void Main()
        {
            Settings settings = Settings.Load();
            Log.DebugEnabled = settings.Debug;
            Lang.SyncDefaults();
            Lang.Load(settings.Language);

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\AudioSwitch_SingleInstance", out createdNew))
            {
                if (!createdNew)
                {
                    // Läuft schon: dort die Einstellungen öffnen lassen und selbst beenden
                    try
                    {
                        AllowSetForegroundWindow(-1); // ASFW_ANY: die laufende Instanz darf ihr Fenster nach vorne holen
                        using (EventWaitHandle ev = EventWaitHandle.OpenExisting(ShowSettingsEventName))
                            ev.Set();
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Zweiter Start: laufende Instanz nicht erreichbar", ex);
                    }
                    return;
                }

                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                Application.ThreadException += delegate(object sender, ThreadExceptionEventArgs e)
                {
                    Log.Error("Unerwarteter Fehler", e.Exception);
                };
                AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
                {
                    Log.Error("Unerwarteter Fehler (Programmende)", e.ExceptionObject as Exception);
                };

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                SynchronizationContext.SetSynchronizationContext(new WindowsFormsSynchronizationContext());
                Log.Info("Start, Version " + AppInfo.Version);
                Log.StartWatchdog();
                Application.Run(new TrayApp(settings));
                Log.Info("Ende");
            }
        }
    }
}
