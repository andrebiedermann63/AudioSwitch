using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>
    /// Sicherungen: je Sicherung ein Ordner AudioSwitch_JJJJMMTTa (Buchstabe für mehrere am selben Tag) mit
    ///   AudioSwitch.ini        – die Einstellungen
    ///   EQ\...                 – die EQ-Dateien der Geräte (relativ zum config-Ordner von Equalizer APO)
    ///   EQ\_absolut\...        – EQ-Dateien, die mit vollem Pfad eingetragen sind
    /// </summary>
    public static class Backup
    {
        public const string Prefix = "AudioSwitch_";

        /// <summary>Sicherungsordner gemäss Einstellung (%Variablen% und relativ zur EXE erlaubt).</summary>
        public static string ResolveDir(Settings s)
        {
            string entered = string.IsNullOrWhiteSpace(s.BackupDir) ? "Backups" : s.BackupDir.Trim().Trim('"');
            string p = Environment.ExpandEnvironmentVariables(entered);
            if (!Path.IsPathRooted(p)) p = Path.Combine(Settings.ExeDir, p);
            return Path.GetFullPath(p);
        }

        /// <summary>Erstellt eine neue Sicherung und gibt ihren Ordner zurück. Die Einstellungen müssen schon gespeichert sein.</summary>
        public static string Create(Settings s)
        {
            string root = ResolveDir(s);
            Directory.CreateDirectory(root);
            string day = Prefix + DateTime.Now.ToString("yyyyMMdd");
            string folder = null;
            for (char c = 'a'; c <= 'z'; c++)
            {
                string f = Path.Combine(root, day + c);
                if (!Directory.Exists(f)) { folder = f; break; }
            }
            for (int n = 1; folder == null; n++)
            {
                string f = Path.Combine(root, day + "z" + n);
                if (!Directory.Exists(f)) folder = f;
            }
            Directory.CreateDirectory(folder);

            // Einstellungen
            string ini = s.IniPathResolved;
            if (!File.Exists(ini)) s.Save();
            File.Copy(ini, Path.Combine(folder, "AudioSwitch.ini"), true);

            // EQ-Dateien
            string apo = EqApo.ConfigDir(s);
            int eqCount = 0;
            if (apo != null)
            {
                foreach (Profile p in s.Profiles)
                {
                    if (!p.UseEq) continue;
                    string src = EqApo.EqPath(apo, p);
                    if (!File.Exists(src)) continue;
                    string dest = Path.Combine(folder, StoredEqPath(p));
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    File.Copy(src, dest, true);
                    eqCount++;
                }
            }
            Log.Info("Sicherung erstellt: " + folder + " (INI + " + eqCount + " EQ-Datei(en))");
            return folder;
        }

        /// <summary>Wo die EQ-Datei eines Geräts innerhalb der Sicherung liegt.</summary>
        private static string StoredEqPath(Profile p)
        {
            string f = Environment.ExpandEnvironmentVariables(p.EqFileEffective);
            if (Path.IsPathRooted(f)) return Path.Combine("EQ", Path.Combine("_absolut", Path.GetFileName(f)));
            return Path.Combine("EQ", f.TrimStart('\\', '/'));
        }

        /// <summary>Alle Sicherungen, neueste zuerst.</summary>
        public static List<string> List(Settings s)
        {
            List<string> list = new List<string>();
            string root = ResolveDir(s);
            if (!Directory.Exists(root)) return list;
            foreach (string d in Directory.GetDirectories(root, Prefix + "*"))
                if (File.Exists(Path.Combine(d, "AudioSwitch.ini"))) list.Add(d);
            list.Sort(delegate(string a, string b)
            {
                return string.Compare(Path.GetFileName(b), Path.GetFileName(a), StringComparison.OrdinalIgnoreCase);
            });
            return list;
        }

        /// <summary>
        /// Liest die Einstellungen aus der Sicherung und kopiert ihre EQ-Dateien zurück.
        /// Speicherort der INI und Sicherungsordner bleiben wie bisher. Probleme beim Kopieren landen in "problems".
        /// </summary>
        public static Settings Restore(Settings current, string folder, List<string> problems)
        {
            Settings r = Settings.LoadFromFile(Path.Combine(folder, "AudioSwitch.ini"), current.IniPathEntered);
            r.BackupDir = current.BackupDir;
            string apo = EqApo.ConfigDir(r);
            int eqCount = 0;
            foreach (Profile p in r.Profiles)
            {
                if (!p.UseEq) continue;
                string src = Path.Combine(folder, StoredEqPath(p));
                if (!File.Exists(src)) continue;
                if (apo == null)
                {
                    problems.Add(Lang.T("ApoNotFound", "Der config-Ordner von Equalizer APO wurde nicht gefunden."));
                    break;
                }
                try
                {
                    string dest = EqApo.EqPath(apo, p);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    File.Copy(src, dest, true);
                    eqCount++;
                }
                catch (Exception ex)
                {
                    Log.Error("EQ-Datei wiederherstellen: " + p.Name, ex);
                    problems.Add(p.Name + ": " + ex.Message);
                }
            }
            Log.Info("Sicherung wiederhergestellt: " + folder + " (INI + " + eqCount + " EQ-Datei(en))");
            return r;
        }

        /// <summary>Anzeigename einer Sicherung, z.B. "02.12.2026 (a)".</summary>
        public static string DisplayName(string folder)
        {
            string n = Path.GetFileName(folder);
            if (n.Length >= Prefix.Length + 8)
            {
                string d = n.Substring(Prefix.Length, 8);
                string rest = n.Substring(Prefix.Length + 8);
                DateTime dt;
                if (DateTime.TryParseExact(d, "yyyyMMdd", null, System.Globalization.DateTimeStyles.None, out dt))
                {
                    string time = "";
                    try { time = Directory.GetCreationTime(folder).ToString("HH:mm"); } catch { }
                    return dt.ToString("dd.MM.yyyy") + (rest.Length > 0 ? " (" + rest + ")" : "") + (time.Length > 0 ? "   " + time : "") + "   –   " + n;
                }
            }
            return n;
        }
    }

    /// <summary>Kleines Fenster zur Auswahl der Sicherung, die wiederhergestellt werden soll.</summary>
    public class RestoreForm : Form
    {
        private readonly ListBox list;
        private readonly List<string> folders;

        public string SelectedFolder
        {
            get { return list.SelectedIndex >= 0 ? folders[list.SelectedIndex] : null; }
        }

        public RestoreForm(List<string> folders, Font font, string root)
        {
            this.folders = folders;
            Text = Lang.T("RestoreTitle", "AudioSwitch – Sicherung wiederherstellen");
            Font = font;
            float scale = Math.Max(1f, Font.Height / 16f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding((int)(14 * scale));
            ShowInTaskbar = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            FlowLayoutPanel main = new FlowLayoutPanel();
            main.FlowDirection = FlowDirection.TopDown;
            main.AutoSize = true;
            main.WrapContents = false;
            Controls.Add(main);

            Label l = new Label();
            l.AutoSize = true;
            l.MaximumSize = new Size((int)(520 * scale), 0);
            l.Text = Lang.F("RestoreIntro", "Welche Sicherung soll zurückgeholt werden? Die aktuellen Einstellungen werden vorher automatisch gesichert.\nOrdner: {0}", root);
            main.Controls.Add(l);

            list = new ListBox();
            list.Width = (int)(520 * scale);
            list.Height = (int)(200 * scale);
            list.IntegralHeight = false;
            foreach (string f in folders) list.Items.Add(Backup.DisplayName(f));
            if (list.Items.Count > 0) list.SelectedIndex = 0;
            list.DoubleClick += delegate { if (list.SelectedIndex >= 0) { DialogResult = DialogResult.OK; Close(); } };
            main.Controls.Add(list);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.WrapContents = false;
            buttons.Margin = new Padding(0, (int)(10 * scale), 0, 0);
            Button ok = new Button();
            ok.Text = Lang.T("RestoreButton", "Wiederherstellen");
            ok.AutoSize = true;
            ok.DialogResult = DialogResult.OK;
            Button open = new Button();
            open.Text = Lang.T("OpenFolder", "Ordner öffnen");
            open.AutoSize = true;
            open.Click += delegate
            {
                try { System.Diagnostics.Process.Start("explorer.exe", "\"" + root + "\""); } catch { }
            };
            Button cancel = new Button();
            cancel.Text = Lang.T("Cancel", "Abbrechen");
            cancel.AutoSize = true;
            cancel.DialogResult = DialogResult.Cancel;
            buttons.Controls.Add(ok);
            buttons.Controls.Add(open);
            buttons.Controls.Add(cancel);
            main.Controls.Add(buttons);
            AcceptButton = ok;
            CancelButton = cancel;
            FormUtil.FitTitle(this);
        }
    }
}
