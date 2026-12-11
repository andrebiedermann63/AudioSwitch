using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>Hilfen für kleine Fenster.</summary>
    public static class FormUtil
    {
        /// <summary>
        /// Mindestbreite, damit der Fenstertitel nicht abgeschnitten wird: Titeltext + Programmsymbol + Schliessen-Knopf + Rand.
        /// </summary>
        public static void FitTitle(Form f)
        {
            try
            {
                int text = TextRenderer.MeasureText(f.Text, SystemFonts.CaptionFont).Width;
                int w = text + SystemInformation.SmallIconSize.Width + SystemInformation.CaptionButtonSize.Width * 2 + 48;
                f.MinimumSize = new Size(Math.Max(f.MinimumSize.Width, w), f.MinimumSize.Height);
            }
            catch { }
        }
    }

    /// <summary>Info-Fenster: Name, Version, Lizenz, GitHub-Link und die wichtigsten Pfade.</summary>
    public class AboutForm : Form
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int PrivateExtractIcons(string file, int index, int cx, int cy, IntPtr[] icons, int[] ids, int count, int flags);

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        public AboutForm(Settings s, Action checkForUpdates)
        {
            Text = Lang.T("AboutTitle", "Über AudioSwitch");
            Font = s.DialogFont();
            float scale = Math.Max(1f, Font.Height / 16f);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            AutoScaleMode = AutoScaleMode.None;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding((int)(16 * scale));
            ShowInTaskbar = true;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            TableLayoutPanel t = new TableLayoutPanel();
            t.ColumnCount = 2;
            t.AutoSize = true;
            t.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Controls.Add(t);

            // Programm-Symbol gross
            int iconSize = (int)(64 * scale);
            PictureBox pic = new PictureBox();
            pic.Size = new Size(iconSize, iconSize);
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.Margin = new Padding(0, 0, (int)(16 * scale), 0);
            pic.Image = LoadExeIcon(iconSize);
            t.Controls.Add(pic, 0, 0);
            t.SetRowSpan(pic, 4);

            Label name = new Label();
            name.Text = "AudioSwitch";
            name.AutoSize = true;
            name.Font = new Font(Font.FontFamily, Font.Size * 1.8f, FontStyle.Bold);
            t.Controls.Add(name, 1, 0);

            Label ver = new Label();
            ver.Text = Lang.F("AboutVersion", "Version {0}", AppInfo.Version);
            ver.AutoSize = true;
            ver.ForeColor = SystemColors.GrayText;
            t.Controls.Add(ver, 1, 1);

            Label desc = new Label();
            desc.Text = Lang.T("AboutDesc", "Wechselt das Audio-Ausgabegerät per Tastenkombination, mit eigenem Equalizer pro Gerät (über Equalizer APO).");
            desc.AutoSize = true;
            desc.MaximumSize = new Size((int)(420 * scale), 0);
            desc.Margin = new Padding(3, (int)(8 * scale), 3, (int)(8 * scale));
            t.Controls.Add(desc, 1, 2);

            Label lic = new Label();
            lic.Text = Lang.F("AboutLicense", "Frei für die private und andere nicht-kommerzielle Nutzung ({0}).", AppInfo.License);
            lic.AutoSize = true;
            lic.MaximumSize = new Size((int)(420 * scale), 0);
            t.Controls.Add(lic, 1, 3);

            string apo = EqApo.ConfigDir(s) ?? Lang.T("ApoNotFoundShort", "nicht gefunden");
            Label paths = new Label();
            paths.Text = Lang.F("AboutPaths", "Programm: {0}\nEinstellungen: {1}\nLog-Datei: {2}\nEqualizer APO: {3}",
                Application.ExecutablePath, s.IniPathResolved, Log.FilePath, apo);
            paths.AutoSize = true;
            paths.MaximumSize = new Size((int)(560 * scale), 0);
            paths.ForeColor = SystemColors.GrayText;
            paths.Margin = new Padding(3, (int)(12 * scale), 3, 3);
            t.Controls.Add(paths, 0, 4);
            t.SetColumnSpan(paths, 2);

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.WrapContents = true; // bei grosser Schrift umbrechen statt abschneiden
            buttons.MaximumSize = new Size((int)(560 * scale), 0);
            buttons.Margin = new Padding(0, (int)(14 * scale), 0, 0);
            Button gh = new Button();
            gh.Text = Lang.T("AboutGitHub", "GitHub-Seite öffnen");
            gh.AutoSize = true;
            gh.Click += delegate { Open(AppInfo.GitHubUrl); };
            Button upd = new Button();
            upd.Text = Lang.T("MenuUpdate", "Nach neuer Version suchen…");
            upd.AutoSize = true;
            upd.Click += delegate { if (checkForUpdates != null) checkForUpdates(); };
            Button log = new Button();
            log.Text = Lang.T("MenuLog", "Log-Datei öffnen");
            log.AutoSize = true;
            log.Click += delegate
            {
                try { Process.Start("notepad.exe", "\"" + Log.FilePath + "\""); }
                catch (Exception ex) { Log.Error("Log öffnen", ex); }
            };
            Button close = new Button();
            close.Text = Lang.T("Close", "Schliessen");
            close.AutoSize = true;
            close.DialogResult = DialogResult.OK;
            buttons.Controls.Add(gh);
            buttons.Controls.Add(upd);
            buttons.Controls.Add(log);
            buttons.Controls.Add(close);
            t.Controls.Add(buttons, 0, 5);
            t.SetColumnSpan(buttons, 2);
            AcceptButton = close;
            CancelButton = close;
            FormUtil.FitTitle(this);
        }

        private static void Open(string url)
        {
            try { Process.Start(url); }
            catch (Exception ex) { Log.Error("Link öffnen: " + url, ex); }
        }

        /// <summary>Programm-Symbol in der gewünschten Grösse aus der EXE (scharf, nicht hochgerechnet).</summary>
        private static Image LoadExeIcon(int size)
        {
            try
            {
                IntPtr[] h = new IntPtr[1];
                int[] id = new int[1];
                if (PrivateExtractIcons(Application.ExecutablePath, 0, size, size, h, id, 1, 0) > 0 && h[0] != IntPtr.Zero)
                {
                    try
                    {
                        using (Icon ic = Icon.FromHandle(h[0])) return ic.ToBitmap();
                    }
                    finally { DestroyIcon(h[0]); }
                }
            }
            catch { }
            try { return Icon.ExtractAssociatedIcon(Application.ExecutablePath).ToBitmap(); }
            catch { return null; }
        }
    }
}
