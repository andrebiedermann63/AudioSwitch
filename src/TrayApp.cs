using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AudioSwitch
{
    /// <summary>Was das Einstellungsfenster vom Tray-Programm braucht.</summary>
    public interface ISettingsHost
    {
        /// <summary>Geänderte Einstellungen sofort übernehmen. Gibt die Tastenkombinationen zurück, die belegt sind.</summary>
        List<string> ApplySettings(Settings s);
        /// <summary>Tastenkombinationen vorübergehend abmelden, damit man sie im Eingabefeld drücken kann.</summary>
        void SuspendHotkeys(bool suspend);
        /// <summary>Einstellungsfenster neu aufbauen (nach Wechsel von Sprache, Schrift oder Bildschirm-DPI).</summary>
        void ReopenSettings(int selectedIndex);
        /// <summary>Jetzt eine Sicherung erstellen.</summary>
        void BackupNow();
        /// <summary>Eine Sicherung auswählen und zurückholen.</summary>
        void RestoreBackup();
        /// <summary>Auf GitHub nach einer neuen Version suchen und das Ergebnis zeigen.</summary>
        void CheckForUpdates();
    }

    public class TrayApp : ApplicationContext, ISettingsHost
    {
        private readonly NotifyIcon tray;
        private readonly System.Windows.Forms.Timer pollTimer;
        private readonly System.Windows.Forms.Timer heartbeatTimer;
        private readonly HotkeyManager hotkeys;
        private readonly SynchronizationContext ui;
        private readonly EventWaitHandle showSettingsEvent;
        private RegisteredWaitHandle showSettingsWait;
        private Settings settings;
        private Icon currentIcon;
        private SettingsForm settingsForm;
        private bool hotkeysSuspended;
        private string currentId = null;
        private Action balloonClick;
        private int pollCount;
        /// <summary>Schon gemeldete stumme Programme ("GeräteId|ProzessId"), damit jedes nur einmal gemeldet wird.</summary>
        private readonly HashSet<string> warnedMuted = new HashSet<string>();
        private readonly Dictionary<int, string> appNames = new Dictionary<int, string>();

        /// <summary>Nummer der Tastenkombination "Nächstes Gerät" (die Geräte haben 0, 1, 2 …).</summary>
        private const int NextHotkeyId = 1000;
        private readonly UserPreferenceChangedEventHandler prefChanged;
        private bool updateRunning;

        public TrayApp(Settings s)
        {
            settings = s;
            ui = SynchronizationContext.Current;

            tray = new NotifyIcon();
            tray.MouseClick += delegate(object sender, MouseEventArgs e)
            {
                if (e.Button != MouseButtons.Left) return;
                if (settings.LeftClick == "menu") tray.ContextMenuStrip.Show(Cursor.Position);
                else SwitchNext();
            };
            tray.BalloonTipClicked += delegate
            {
                Action a = balloonClick;
                balloonClick = null;
                if (a != null) a();
            };
            tray.BalloonTipClosed += delegate { balloonClick = null; };
            BuildMenu();
            Refresh(true);
            tray.Visible = true;

            hotkeys = new HotkeyManager();
            hotkeys.Pressed += delegate(int index)
            {
                if (index == NextHotkeyId) SwitchNext();
                else if (index >= 0 && index < settings.Profiles.Count) SwitchTo(settings.Profiles[index]);
            };
            ReportHotkeyProblems(RegisterHotkeys());

            // Standardgerät regelmässig abfragen, damit das Symbol auch stimmt, wenn in Windows umgeschaltet wird
            pollTimer = new System.Windows.Forms.Timer();
            pollTimer.Interval = 1500;
            pollTimer.Tick += delegate
            {
                Refresh(false);
                // alle 3 Sekunden: stumme Programme auf dem aktiven Gerät suchen
                if (++pollCount % 2 == 0) CheckMutedApps();
            };
            pollTimer.Start();

            // Lebenszeichen für die Hänger-Erkennung
            heartbeatTimer = new System.Windows.Forms.Timer();
            heartbeatTimer.Interval = 500;
            heartbeatTimer.Tick += delegate { Log.Heartbeat(); };
            heartbeatTimer.Start();

            // Ein zweiter Start von AudioSwitch öffnet hier die Einstellungen
            showSettingsEvent = new EventWaitHandle(false, EventResetMode.AutoReset, Program.ShowSettingsEventName);
            showSettingsWait = ThreadPool.RegisterWaitForSingleObject(showSettingsEvent, delegate
            {
                if (ui != null) ui.Post(delegate { ShowSettings(); }, null);
            }, null, -1, false);

            // Windows-Farbmodus (hell/dunkel) geändert: schlichtes Symbol sofort neu zeichnen
            prefChanged = delegate(object sender, UserPreferenceChangedEventArgs e)
            {
                if (e.Category == UserPreferenceCategory.General || e.Category == UserPreferenceCategory.Color
                    || e.Category == UserPreferenceCategory.VisualStyle)
                {
                    Log.Debug("Windows-Darstellung geändert: Symbol wird neu gezeichnet");
                    Refresh(true);
                }
            };
            SystemEvents.UserPreferenceChanged += prefChanged;

            // Optional: beim Start still nach einer neuen Version suchen (nach 20 s, damit der Start schnell bleibt)
            if (settings.UpdateOnStart)
            {
                System.Windows.Forms.Timer t = new System.Windows.Forms.Timer();
                t.Interval = 20000;
                t.Tick += delegate
                {
                    t.Stop();
                    t.Dispose();
                    UpdateCheck.CheckAsync(ui, delegate(UpdateResult r) { StartupUpdateResult(r); });
                };
                t.Start();
            }

            if (settings.Profiles.Count == 0) ShowSettings();
        }

        // ---------- Neue Version ----------

        /// <summary>Ergebnis der stillen Prüfung beim Start: nur bei einer neuen Version melden, jede Version nur einmal.</summary>
        private void StartupUpdateResult(UpdateResult r)
        {
            if (!r.IsNewer || r.Latest.ToString() == settings.UpdateLastNotified) return;
            settings.UpdateLastNotified = r.Latest.ToString();
            try { settings.Save(); }
            catch (Exception ex) { Log.Error("INI speichern (Update gemeldet)", ex); }
            Log.Info("Neue Version gemeldet: " + r.Tag);
            BalloonWithClick(10000, Lang.F("UpdateAvailable", "Version {0} ist verfügbar", r.Latest.ToString("00")),
                Lang.T("UpdateBalloonClick", "Klicken zeigt, was neu ist."), ToolTipIcon.Info,
                delegate { ShowUpdateResult(r); });
        }

        public void CheckForUpdates()
        {
            if (updateRunning) return;
            updateRunning = true;
            CursorHint.Popup(Lang.T("UpdateSearching", "Suche nach neuer Version…"), settings.DialogFont());
            UpdateCheck.CheckAsync(ui, delegate(UpdateResult r)
            {
                updateRunning = false;
                ShowUpdateResult(r);
            });
        }

        private void ShowUpdateResult(UpdateResult r)
        {
            using (UpdateForm f = new UpdateForm(r, settings.DialogFont())) f.ShowDialog();
        }

        // ---------- Meldungen ----------

        private void Balloon(int timeout, string title, string text, ToolTipIcon icon)
        {
            BalloonWithClick(timeout, title, text, icon, null);
        }

        /// <summary>Meldung; ein Klick darauf führt "onClick" aus.</summary>
        private void BalloonWithClick(int timeout, string title, string text, ToolTipIcon icon, Action onClick)
        {
            balloonClick = onClick;
            tray.ShowBalloonTip(timeout, title, text, icon);
        }

        // ---------- Stumme Programme ----------

        /// <summary>
        /// Meldet laufende Programme, die auf dem aktiven Gerät stumm geschaltet sind oder auf Lautstärke 0 stehen
        /// (Windows merkt sich die Lautstärke jedes Programms pro Gerät). Jedes Programm wird nur einmal gemeldet,
        /// erst wenn es wieder lauter war und erneut auf 0 geht, kommt die Meldung nochmals.
        /// </summary>
        private void CheckMutedApps()
        {
            if (!settings.WarnMuted || string.IsNullOrEmpty(currentId)) return;
            Log.CurrentOp = "Stumme Programme prüfen";
            try
            {
                List<AppVolume> apps = AudioDevices.GetAppVolumes(currentId);
                HashSet<string> stillMuted = new HashSet<string>();
                foreach (AppVolume a in apps)
                {
                    string key = currentId + "|" + a.ProcessId;
                    bool silent = a.Muted || a.Volume < 0.01f;
                    if (!silent) continue;
                    stillMuted.Add(key);
                    if (warnedMuted.Contains(key)) continue;
                    string app = AppName(a.ProcessId);
                    if (app == null) continue; // Programm läuft nicht mehr
                    warnedMuted.Add(key);
                    int idx = IndexOf(currentId);
                    string dev = idx >= 0 ? settings.Profiles[idx].Name : AudioDevices.GetName(currentId);
                    string text = a.Muted
                        ? Lang.F("MutedWarn", "{0} ist auf «{1}» stumm geschaltet.", app, dev)
                        : Lang.F("ZeroWarn", "{0} steht auf «{1}» auf Lautstärke 0.", app, dev);
                    Log.Info("Warnung: " + app + " (PID " + a.ProcessId + ") auf " + dev + (a.Muted ? " stumm" : " Lautstärke 0"));
                    BalloonWithClick(10000, Lang.T("MutedTitle", "AudioSwitch: Programm ohne Ton"),
                        text + "\n" + Lang.T("MutedClick", "Klicken öffnet den Lautstärkemixer."), ToolTipIcon.Warning,
                        delegate { OpenVolumeMixer(); });
                }
                // Wieder hörbare Programme vergessen, damit ein erneutes Stummschalten wieder gemeldet wird
                warnedMuted.RemoveWhere(delegate(string k) { return k.StartsWith(currentId + "|") && !stillMuted.Contains(k); });
            }
            catch (Exception ex)
            {
                Log.Debug("Stumme Programme prüfen: " + ex.Message);
            }
            finally { Log.CurrentOp = ""; }
        }

        /// <summary>Anzeigename eines Programms (Dateibeschreibung, sonst Prozessname). null, wenn es nicht mehr läuft.</summary>
        private string AppName(int pid)
        {
            string n;
            try
            {
                using (Process p = Process.GetProcessById(pid))
                {
                    if (appNames.TryGetValue(pid, out n)) return n;
                    n = null;
                    try { n = p.MainModule.FileVersionInfo.FileDescription; } catch { }
                    if (string.IsNullOrWhiteSpace(n)) n = p.ProcessName;
                    appNames[pid] = n;
                    return n;
                }
            }
            catch
            {
                appNames.Remove(pid);
                return null;
            }
        }

        private void OpenVolumeMixer()
        {
            try { Process.Start("ms-settings:apps-volume"); }
            catch (Exception ex)
            {
                Log.Error("Lautstärkemixer öffnen", ex);
                try { Process.Start("sndvol.exe"); } catch { }
            }
        }

        // ---------- Umschalten ----------

        private void SwitchTo(Profile p)
        {
            if (p == null) return;
            Log.CurrentOp = "Umschalten auf " + p.Name;
            try
            {
                if (!AudioDevices.IsActive(p.DeviceId))
                {
                    Log.Debug("Nicht angeschlossen: " + p.Name + " (" + p.DeviceId + ")");
                    Balloon(4000, "AudioSwitch",
                        Lang.F("DeviceMissing", "{0} ist nicht angeschlossen oder deaktiviert.", p.Name), ToolTipIcon.Warning);
                    return;
                }
                try
                {
                    AudioDevices.SetDefault(p.DeviceId, settings.SetCommunications);
                    Log.Debug("Umgeschaltet auf " + p.Name + " (" + p.DeviceId + ")");
                }
                catch (Exception ex)
                {
                    Log.Error("Umschalten auf " + p.Name + " fehlgeschlagen", ex);
                    Balloon(5000, "AudioSwitch", Lang.T("SwitchFailed", "Umschalten fehlgeschlagen:") + " " + ex.Message, ToolTipIcon.Error);
                    return;
                }
                Refresh(true);
                if (settings.ShowPopup)
                {
                    // Kurzer Hinweis beim Mauszeiger statt einer Windows-Meldung (landet nicht in der Mitteilungszentrale)
                    string msg = p.UseEq && settings.ManageApo && EqApo.ConfigDir(settings) != null
                        ? Lang.T("BalloonWithEq", "mit eigenem Equalizer")
                        : Lang.T("BalloonWithoutEq", "ohne Equalizer");
                    CursorHint.Popup(p.Name + "  (" + msg + ")", settings.DialogFont());
                }
            }
            finally { Log.CurrentOp = ""; }
        }

        /// <summary>Zum nächsten angeschlossenen Gerät der Liste wechseln.</summary>
        private void SwitchNext()
        {
            List<Profile> list = settings.Profiles;
            if (list.Count == 0) { ShowSettings(); return; }
            int cur = IndexOf(currentId);
            for (int step = 1; step <= list.Count; step++)
            {
                Profile p = list[(Math.Max(cur, -1) + step + list.Count) % list.Count];
                if (AudioDevices.IsActive(p.DeviceId)) { SwitchTo(p); return; }
            }
            Balloon(4000, "AudioSwitch", Lang.T("NoDeviceActive", "Keines der eingerichteten Geräte ist angeschlossen."), ToolTipIcon.Warning);
        }

        private int IndexOf(string deviceId)
        {
            if (string.IsNullOrEmpty(deviceId)) return -1;
            for (int i = 0; i < settings.Profiles.Count; i++)
                if (string.Equals(settings.Profiles[i].DeviceId, deviceId, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        /// <summary>Symbol und Tooltip an das aktuelle Standardgerät anpassen.</summary>
        private void Refresh(bool force)
        {
            string id;
            try { id = AudioDevices.GetDefaultId(); }
            catch (Exception ex)
            {
                Log.Debug("Standardgerät nicht lesbar: " + ex.Message);
                id = "";
            }
            if (!force && id == currentId) return;
            if (id != currentId) Log.Debug("Standardgerät: " + id);
            currentId = id;

            int idx = IndexOf(id);
            Profile p = idx >= 0 ? settings.Profiles[idx] : null;
            string tip;
            if (p != null)
                tip = "AudioSwitch – " + p.Name;
            else if (settings.Profiles.Count == 0)
                tip = Lang.T("TipUnconfigured", "AudioSwitch – noch nicht eingerichtet (Rechtsklick)");
            else
                tip = Lang.T("TipOther", "AudioSwitch – anderes Gerät aktiv");

            Icon old = currentIcon;
            string sym = p != null ? p.Symbol : "Allgemein";
            currentIcon = IconFactory.Create(sym, p != null, settings.TrayIconSize, settings.TileStyle,
                IconFactory.TileColor(p != null ? p.Color : "", sym));
            tray.Icon = currentIcon;
            if (old != null) old.Dispose();
            tray.Text = tip.Length > 63 ? tip.Substring(0, 60) + "..." : tip;
        }

        // ---------- Tastenkombinationen ----------

        /// <summary>Meldet alle Tastenkombinationen an. Gibt zurück, welche belegt sind.</summary>
        private List<string> RegisterHotkeys()
        {
            hotkeys.UnregisterAll();
            List<string> failed = new List<string>();
            if (hotkeysSuspended) return failed;
            for (int i = 0; i < settings.Profiles.Count; i++)
            {
                Hotkey h = Hotkey.Parse(settings.Profiles[i].Hotkey);
                if (h.IsEmpty || string.IsNullOrEmpty(settings.Profiles[i].DeviceId)) continue;
                if (!hotkeys.Register(i, h))
                {
                    failed.Add(h.ToDisplay() + " (" + settings.Profiles[i].Name + ")");
                    Log.Warn("Tastenkombination belegt: " + h.ToIni() + " (" + settings.Profiles[i].Name + ")");
                }
                else Log.Debug("Tastenkombination angemeldet: " + h.ToIni() + " → " + settings.Profiles[i].Name);
            }
            Hotkey next = Hotkey.Parse(settings.NextHotkey);
            if (!next.IsEmpty)
            {
                if (!hotkeys.Register(NextHotkeyId, next))
                {
                    failed.Add(next.ToDisplay() + " (" + Lang.T("MenuNext", "Nächstes Gerät") + ")");
                    Log.Warn("Tastenkombination belegt: " + next.ToIni() + " (Nächstes Gerät)");
                }
                else Log.Debug("Tastenkombination angemeldet: " + next.ToIni() + " → Nächstes Gerät");
            }
            return failed;
        }

        private void ReportHotkeyProblems(List<string> failed)
        {
            if (failed.Count == 0) return;
            Balloon(8000, Lang.T("HotkeyTakenTitle", "AudioSwitch: Tastenkombination belegt"),
                Lang.T("HotkeyTaken", "Diese Kombination benutzt schon ein anderes Programm:") + "\n" + string.Join("\n", failed.ToArray()),
                ToolTipIcon.Warning);
        }

        // ---------- ISettingsHost ----------

        public List<string> ApplySettings(Settings s)
        {
            Settings old = settings;
            settings = s.Clone();
            if (old.Language != settings.Language) Lang.Load(settings.Language);
            Log.DebugEnabled = settings.Debug;
            BuildMenu();
            Refresh(true);
            return RegisterHotkeys();
        }

        public void SuspendHotkeys(bool suspend)
        {
            if (hotkeysSuspended == suspend) return;
            hotkeysSuspended = suspend;
            if (suspend) hotkeys.UnregisterAll();
            else RegisterHotkeys();
        }

        public void ReopenSettings(int selectedIndex)
        {
            SettingsForm old = settingsForm;
            if (old == null) return;
            settingsForm = null;
            old.CloseForReopen();
            OpenSettingsForm(selectedIndex);
        }

        // ---------- Menü ----------

        private void BuildMenu()
        {
            ContextMenuStrip old = tray.ContextMenuStrip;
            ContextMenuStrip menu = new ContextMenuStrip();
            if (settings.FontSize > 0) menu.Font = settings.UiFont();
            Font menuBase = menu.Font;   // Schrift bei 100 % Bildschirm-Vergrösserung des Hauptbildschirms
            Font bold = new Font(menu.Font, FontStyle.Bold);

            List<ToolStripMenuItem> deviceItems = new List<ToolStripMenuItem>();
            foreach (Profile p in settings.Profiles)
            {
                if (string.IsNullOrEmpty(p.DeviceId)) continue;
                Profile prof = p;
                ToolStripMenuItem it = new ToolStripMenuItem(p.Name, null, delegate { SwitchTo(prof); });
                string hk = Hotkey.Parse(p.Hotkey).ToDisplay();
                if (hk.Length > 0) it.ShortcutKeyDisplayString = hk;
                it.Tag = p;
                menu.Items.Add(it);
                deviceItems.Add(it);
            }
            if (deviceItems.Count > 1)
            {
                ToolStripMenuItem next = new ToolStripMenuItem(Lang.T("MenuNext", "Nächstes Gerät"), null, delegate { SwitchNext(); });
                string nk = Hotkey.Parse(settings.NextHotkey).ToDisplay();
                if (nk.Length > 0) next.ShortcutKeyDisplayString = nk;
                menu.Items.Add(next);
            }
            if (deviceItems.Count > 0) menu.Items.Add(new ToolStripSeparator());

            ToolStripMenuItem eq = new ToolStripMenuItem(Lang.T("MenuEditEq", "Equalizer bearbeiten"));
            foreach (Profile p in settings.Profiles)
            {
                if (!p.UseEq || string.IsNullOrEmpty(p.DeviceId)) continue;
                Profile prof = p;
                eq.DropDownItems.Add(new ToolStripMenuItem(p.Name, null, delegate { EditEq(prof); }));
            }
            eq.Visible = settings.ManageApo && eq.DropDownItems.Count > 0;
            menu.Items.Add(eq);
            menu.Items.Add(new ToolStripMenuItem(Lang.T("MenuDeviceSelector", "Equalizer APO: Geräte auswählen…"), null, delegate { OpenDeviceSelector(); }));
            menu.Items.Add(new ToolStripMenuItem(Lang.T("MenuSoundPanel", "Windows-Soundeinstellungen…"), null, delegate { OpenSoundPanel(); }));
            menu.Items.Add(new ToolStripSeparator());
            ToolStripMenuItem settingsItem = new ToolStripMenuItem(Lang.T("MenuSettings", "Einstellungen…"), null, delegate { ShowSettings(); });
            settingsItem.Font = bold;
            menu.Items.Add(settingsItem);
            ToolStripMenuItem auto = new ToolStripMenuItem(Lang.T("MenuAutostart", "Mit Windows starten (Autostart)"));
            auto.Click += delegate { ToggleAutostart(); };
            menu.Items.Add(auto);
            ToolStripMenuItem backup = new ToolStripMenuItem(Lang.T("MenuBackup", "Sicherung"));
            backup.DropDownItems.Add(new ToolStripMenuItem(Lang.T("BackupNow", "Jetzt sichern"), null, delegate { BackupNow(); }));
            backup.DropDownItems.Add(new ToolStripMenuItem(Lang.T("RestoreMenu", "Wiederherstellen…"), null, delegate { RestoreBackup(); }));
            backup.DropDownItems.Add(new ToolStripMenuItem(Lang.T("OpenBackupFolder", "Sicherungsordner öffnen"), null, delegate { OpenBackupFolder(); }));
            menu.Items.Add(backup);
            menu.Items.Add(new ToolStripMenuItem(Lang.T("MenuAppFolder", "App-Ordner öffnen"), null, delegate { OpenAppFolder(); }));
            menu.Items.Add(new ToolStripMenuItem(Lang.T("MenuLog", "Log-Datei öffnen"), null, delegate { OpenLog(); }));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(new ToolStripMenuItem(Lang.T("MenuUpdate", "Nach neuer Version suchen…"), null, delegate { CheckForUpdates(); }));
            menu.Items.Add(new ToolStripMenuItem(Lang.T("MenuAbout", "Über AudioSwitch…"), null, delegate { ShowAbout(); }));
            menu.Items.Add(new ToolStripMenuItem(Lang.T("MenuExit", "Beenden"), null, delegate { ExitApp(); }));

            menu.Opening += delegate
            {
                // Schrift passend zur Vergrösserung des Bildschirms, auf dem das Menü aufgeht
                // (Windows Forms rechnet bei Bildschirmen mit anderer Skalierung sonst mit der des Hauptbildschirms)
                float factor = Dpi.MonitorFactor(Screen.FromPoint(Cursor.Position));
                float size = menuBase.SizeInPoints * factor;
                if (Math.Abs(menu.Font.SizeInPoints - size) > 0.1f)
                {
                    menu.Font = new Font(menuBase.FontFamily, size);
                    bold = new Font(menu.Font, FontStyle.Bold);
                    settingsItem.Font = bold;
                }
                Refresh(false);
                auto.Checked = Autostart.IsEnabled;
                foreach (ToolStripMenuItem it in deviceItems)
                {
                    Profile p = (Profile)it.Tag;
                    bool active = string.Equals(p.DeviceId, currentId, StringComparison.OrdinalIgnoreCase);
                    it.Checked = active;
                    it.Font = active ? bold : menu.Font;
                    it.Enabled = AudioDevices.IsActive(p.DeviceId);
                }
            };
            tray.ContextMenuStrip = menu;
            if (old != null) old.Dispose();
        }

        private void EditEq(Profile p)
        {
            string dir = EqApo.ConfigDir(settings);
            if (dir == null)
            {
                MessageBox.Show(Lang.T("ApoNotFound", "Der config-Ordner von Equalizer APO wurde nicht gefunden."), "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                EqApo.EnsureEqFile(dir, p);
                EqApo.OpenEditor(EqApo.EqPath(dir, p));
            }
            catch (Exception ex)
            {
                Log.Error("EQ-Datei öffnen", ex);
                MessageBox.Show(Lang.T("OpenFailed", "Konnte nicht geöffnet werden:") + "\n" + ex.Message, "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenDeviceSelector()
        {
            try
            {
                if (!EqApo.OpenDeviceSelector())
                    MessageBox.Show(Lang.T("ApoMissing", "Equalizer APO ist nicht installiert."), "AudioSwitch",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log.Error("Device Selector öffnen", ex);
                MessageBox.Show(Lang.T("OpenFailed", "Konnte nicht geöffnet werden:") + "\n" + ex.Message, "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenSoundPanel()
        {
            try { Process.Start("control.exe", "mmsys.cpl,,0"); }
            catch (Exception ex) { Log.Error("Soundeinstellungen öffnen", ex); }
        }

        private void ToggleAutostart()
        {
            try
            {
                Autostart.Set(!Autostart.IsEnabled);
                if (settingsForm != null) settingsForm.UpdateAutostart();
            }
            catch (Exception ex)
            {
                Log.Error("Autostart setzen", ex);
                MessageBox.Show(Lang.T("AutostartFailed", "Autostart konnte nicht gesetzt werden:") + "\n" + ex.Message, "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowAbout()
        {
            using (AboutForm f = new AboutForm(settings, delegate { CheckForUpdates(); })) f.ShowDialog();
        }

        private void OpenAppFolder()
        {
            try { Process.Start("explorer.exe", "\"" + Settings.ExeDir + "\""); }
            catch (Exception ex) { Log.Error("App-Ordner öffnen", ex); }
        }

        private void OpenLog()
        {
            try
            {
                Log.Info("Log-Datei geöffnet");
                Process.Start("notepad.exe", "\"" + Log.FilePath + "\"");
            }
            catch (Exception ex) { Log.Error("Log öffnen", ex); }
        }

        // ---------- Sicherung ----------

        public void BackupNow()
        {
            Log.CurrentOp = "Sicherung erstellen";
            try
            {
                string f = Backup.Create(settings);
                CursorHint.Popup(Lang.F("BackupDoneHint", "Gesichert: {0}", System.IO.Path.GetFileName(f)), settings.DialogFont());
            }
            catch (Exception ex)
            {
                Log.Error("Sicherung erstellen", ex);
                MessageBox.Show(Lang.T("BackupFailed", "Die Sicherung konnte nicht erstellt werden:") + "\n" + ex.Message, "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { Log.CurrentOp = ""; }
        }

        public void RestoreBackup()
        {
            List<string> list;
            try { list = Backup.List(settings); }
            catch (Exception ex)
            {
                Log.Error("Sicherungen auflisten", ex);
                list = new List<string>();
            }
            string root = Backup.ResolveDir(settings);
            if (list.Count == 0)
            {
                MessageBox.Show(Lang.F("NoBackups", "Im Sicherungsordner gibt es noch keine Sicherung:\n{0}", root), "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string folder;
            using (RestoreForm f = new RestoreForm(list, settings.DialogFont(), root))
            {
                if (f.ShowDialog() != DialogResult.OK || f.SelectedFolder == null) return;
                folder = f.SelectedFolder;
            }

            Log.CurrentOp = "Sicherung wiederherstellen";
            try
            {
                // Vorher den jetzigen Stand sichern, damit nichts verloren geht
                try { Backup.Create(settings); }
                catch (Exception ex) { Log.Error("Sicherung vor dem Wiederherstellen", ex); }

                bool reopen = settingsForm != null;
                if (reopen)
                {
                    SettingsForm old = settingsForm;
                    settingsForm = null;
                    old.CloseWithoutSaving();
                }

                List<string> problems = new List<string>();
                Settings restored = Backup.Restore(settings, folder, problems);
                try { restored.Save(); }
                catch (Exception ex)
                {
                    Log.Error("INI speichern nach Wiederherstellen", ex);
                    problems.Add(ex.Message);
                }
                ApplySettings(restored);
                if (restored.ManageApo && EqApo.ConfigDir(restored) != null)
                {
                    try { EqApo.WriteConfig(restored); }
                    catch (Exception ex)
                    {
                        Log.Error("config.txt nach Wiederherstellen", ex);
                        problems.Add(ex.Message);
                    }
                }
                if (problems.Count == 0)
                    CursorHint.Popup(Lang.F("RestoreDoneHint", "Wiederhergestellt: {0}", System.IO.Path.GetFileName(folder)), settings.DialogFont());
                else
                    MessageBox.Show(Lang.T("RestorePartly", "Wiederhergestellt, aber mit Problemen:") + "\n" + string.Join("\n", problems.ToArray()),
                        "AudioSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (reopen) OpenSettingsForm(0);
            }
            catch (Exception ex)
            {
                Log.Error("Sicherung wiederherstellen", ex);
                MessageBox.Show(Lang.T("RestoreFailed", "Die Sicherung konnte nicht wiederhergestellt werden:") + "\n" + ex.Message, "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally { Log.CurrentOp = ""; }
        }

        private void OpenBackupFolder()
        {
            try
            {
                string root = Backup.ResolveDir(settings);
                System.IO.Directory.CreateDirectory(root);
                Process.Start("explorer.exe", "\"" + root + "\"");
            }
            catch (Exception ex) { Log.Error("Sicherungsordner öffnen", ex); }
        }

        // ---------- Einstellungen ----------

        private void ShowSettings()
        {
            if (settingsForm != null)
            {
                if (settingsForm.WindowState == FormWindowState.Minimized) settingsForm.WindowState = FormWindowState.Normal;
                settingsForm.Activate();
                return;
            }
            OpenSettingsForm(0);
        }

        private void OpenSettingsForm(int selectedIndex)
        {
            try
            {
                Log.CurrentOp = "Einstellungsfenster öffnen";
                SettingsForm f = new SettingsForm(settings, this, selectedIndex);
                settingsForm = f;
                f.FormClosed += delegate
                {
                    if (settingsForm == f) settingsForm = null;
                    SuspendHotkeys(false);
                };
                f.Show();
                f.Activate();
            }
            catch (Exception ex)
            {
                Log.Error("Einstellungsfenster öffnen", ex);
                settingsForm = null;
            }
            finally { Log.CurrentOp = ""; }
        }

        private void ExitApp()
        {
            if (settingsForm != null) settingsForm.Close();
            pollTimer.Stop();
            heartbeatTimer.Stop();
            SystemEvents.UserPreferenceChanged -= prefChanged;
            if (showSettingsWait != null) showSettingsWait.Unregister(null);
            showSettingsEvent.Close();
            hotkeys.Dispose();
            tray.Visible = false;
            tray.Dispose();
            ExitThread();
        }
    }
}
