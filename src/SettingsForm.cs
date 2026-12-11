using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>
    /// Einstellungsfenster. Jede Änderung wirkt sofort und wird gespeichert (kurz verzögert, damit beim Tippen nicht
    /// jeder Buchstabe einzeln gespeichert wird). Das Fenster ist in der Grösse veränderbar und merkt sich Position
    /// und Grösse. Wechselt es auf einen Bildschirm mit anderer Skalierung, wird es dort neu aufgebaut.
    /// </summary>
    public class SettingsForm : Form
    {
        private readonly Settings cur;
        private readonly ISettingsHost host;
        private readonly List<AudioDevice> devices;
        private readonly TableLayoutPanel grid;
        private readonly Panel scroller;
        private readonly float scale;
        private readonly Timer applyTimer;
        private readonly string builtLanguage;
        private readonly int builtFontSize;
        private readonly float builtDialogScale;
        private NumericUpDown numScale;
        private CheckBox chkUpdateStart;
        private bool loading = true;
        private bool reopening;
        private bool inSizeMove;
        private bool dpiChangePending;

        private ComboBox cboLang, cboDevice, cboSymbol, cboLeftClick, cboIconSize, cboIconStyle;
        private Button btnColor, btnColorDefault;
        private PictureBox picPreview;
        private bool apoHintShown;
        private NumericUpDown numFont;
        private ListBox lstProfiles;
        private TextBox txtName, txtEqFile, txtApoDir, txtIni;
        private HotkeyBox hkBox, hkNext;
        private CheckBox chkUseEq, chkManageApo, chkComm, chkPopup, chkAutostart, chkWarnMuted;
        private TextBox txtBackup;
        private Label lblApoStatus, lblStatus;
        private Button btnEdit;
        private readonly List<Control> detailControls = new List<Control>();

        private class Item
        {
            public string Value, Text;
            public Item(string value, string text) { Value = value; Text = text; }
            public override string ToString() { return Text; }
        }

        public SettingsForm(Settings s, ISettingsHost host, int selectedIndex)
        {
            this.host = host;
            cur = s.Clone();
            builtLanguage = cur.Language;
            builtFontSize = cur.FontSize;
            builtDialogScale = cur.DialogScale;
            try { devices = AudioDevices.GetActive(); }
            catch (Exception ex)
            {
                Log.Error("Geräteliste lesen", ex);
                devices = new List<AudioDevice>();
            }

            // Bildschirm, auf dem das Fenster erscheinen wird, und dessen Skalierung
            Rectangle saved = new Rectangle(cur.WinX, cur.WinY, cur.WinWidth, cur.WinHeight);
            Screen screen = cur.WinWidth > 0 && IsVisibleOnAnyScreen(saved) ? Screen.FromRectangle(saved) : Screen.FromPoint(Cursor.Position);
            float dpiFactor = Dpi.MonitorFactor(screen);

            Text = Lang.F("SettingsTitle", "AudioSwitch – Einstellungen (Version {0})", AppInfo.Version);
            Font baseFont = cur.DialogFont();
            Font = new Font(baseFont.FontFamily, baseFont.SizeInPoints * dpiFactor);
            scale = Math.Max(1f, Font.Height / 16f);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = true;
            KeyPreview = false;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            applyTimer = new Timer();
            applyTimer.Interval = 500;
            applyTimer.Tick += delegate { applyTimer.Stop(); ApplyNow(); };

            // Unten: Statuszeile und "Schliessen"
            TableLayoutPanel bottom = new TableLayoutPanel();
            bottom.ColumnCount = 2;
            bottom.RowCount = 1;
            bottom.Dock = DockStyle.Bottom;
            bottom.AutoSize = true;
            bottom.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            bottom.Padding = new Padding(Px(10), Px(6), Px(10), Px(10));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            bottom.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            lblStatus = new Label();
            lblStatus.AutoSize = true;
            lblStatus.Anchor = AnchorStyles.Left;
            lblStatus.ForeColor = SystemColors.GrayText;
            lblStatus.Text = Lang.T("StatusLive", "Änderungen wirken sofort und werden automatisch gespeichert.");
            bottom.Controls.Add(lblStatus, 0, 0);
            Button close = new Button();
            close.Text = Lang.T("Close", "Schliessen");
            close.AutoSize = true;
            close.Anchor = AnchorStyles.Right;
            close.Click += delegate { Close(); };
            bottom.Controls.Add(close, 1, 0);
            CancelButton = close;

            scroller = new Panel();
            scroller.Dock = DockStyle.Fill;
            scroller.AutoScroll = true;
            scroller.Padding = new Padding(Px(14), Px(14), Px(14), 0);

            grid = new TableLayoutPanel();
            grid.ColumnCount = 3;
            grid.AutoSize = true;
            grid.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            grid.Location = new Point(Px(14), Px(14));
            for (int i = 0; i < 3; i++) grid.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            scroller.Controls.Add(grid);

            Controls.Add(scroller);
            Controls.Add(bottom);

            // Beim ersten Mal alle angeschlossenen Geräte vorschlagen
            if (cur.Profiles.Count == 0)
            {
                foreach (AudioDevice d in devices) cur.Profiles.Add(NewProfile(d));
            }

            BuildDevices();
            BuildTrayIcon();
            BuildApo();
            BuildBehavior();
            BuildLanguage();
            BuildIni();
            BuildBackup();

            RefreshList();
            if (cur.Profiles.Count > 0) lstProfiles.SelectedIndex = Math.Max(0, Math.Min(selectedIndex, cur.Profiles.Count - 1));
            loading = false;
            LoadDetails();

            // Grösse und Position
            Size pref = grid.GetPreferredSize(Size.Empty);
            int bottomH = bottom.GetPreferredSize(Size.Empty).Height;
            // Breite mit Reserve: Innenabstand links und rechts, senkrechter Rollbalken und etwas Luft,
            // damit nie ein waagrechter Rollbalken nötig ist
            Size client = new Size(pref.Width + Px(28) + SystemInformation.VerticalScrollBarWidth + Px(24), pref.Height + Px(14) + bottomH);
            Size outer = SizeFromClientSize(client);
            Rectangle work = screen.WorkingArea;
            MinimumSize = new Size(Math.Min(outer.Width, work.Width) / 2, Math.Min(outer.Height, work.Height) / 3);
            if (cur.WinWidth > 0 && cur.WinHeight > 0 && IsVisibleOnAnyScreen(saved))
            {
                // Gemerkte Grösse, aber nie schmaler als der Inhalt (sonst erscheint ein waagrechter Rollbalken)
                int w = Math.Max(saved.Width, Math.Min(outer.Width, work.Width));
                Bounds = new Rectangle(Math.Min(saved.X, work.Right - w), saved.Y, w, saved.Height);
            }
            else
            {
                Size sz = new Size(Math.Min(outer.Width, work.Width), Math.Min(outer.Height, work.Height));
                Location = new Point(work.Left + (work.Width - sz.Width) / 2, work.Top + (work.Height - sz.Height) / 2);
                Size = sz;
            }

            // Tastenkombinationen nur abmelden, solange man im Eingabefeld ist
            hkBox.Enter += delegate { host.SuspendHotkeys(true); };
            hkBox.Leave += delegate { host.SuspendHotkeys(false); };
            hkNext.Enter += delegate { host.SuspendHotkeys(true); };
            hkNext.Leave += delegate { host.SuspendHotkeys(false); };
            Activated += delegate { if (hkBox.Focused || hkNext.Focused) host.SuspendHotkeys(true); };
            Deactivate += delegate { host.SuspendHotkeys(false); };

            // Vorschau des schlichten Symbols folgt dem Windows-Farbmodus
            Microsoft.Win32.UserPreferenceChangedEventHandler themeChanged = delegate { if (!IsDisposed) UpdateColorPreview(); };
            Microsoft.Win32.SystemEvents.UserPreferenceChanged += themeChanged;
            FormClosed += delegate { Microsoft.Win32.SystemEvents.UserPreferenceChanged -= themeChanged; };

            ResizeEnd += delegate
            {
                RememberBounds();
                ScheduleApply();
                if (dpiChangePending) ReopenForDpi();
            };
            FormClosing += delegate
            {
                if (reopening) return;
                RememberBounds();
                applyTimer.Stop();
                ApplyNow();
            };
        }

        // ---------- Aufbau ----------

        private void BuildDevices()
        {
            Header(Lang.T("SecDevices", "Geräte und Tastenkombinationen"));
            NewRow();
            grid.Controls.Add(RowLabel(Lang.T("DeviceList", "Liste")), 0, grid.RowCount - 1);
            lstProfiles = new ListBox();
            lstProfiles.Width = Px(340);
            lstProfiles.Height = Px(130);
            lstProfiles.IntegralHeight = false;
            lstProfiles.SelectedIndexChanged += delegate { LoadDetails(); };
            grid.Controls.Add(lstProfiles, 1, grid.RowCount - 1);
            FlowLayoutPanel listButtons = new FlowLayoutPanel();
            listButtons.FlowDirection = FlowDirection.TopDown;
            listButtons.AutoSize = true;
            listButtons.WrapContents = false;
            listButtons.Margin = new Padding(0);
            listButtons.Controls.Add(SmallButton(Lang.T("Add", "Neu"), delegate { AddProfile(); }));
            listButtons.Controls.Add(SmallButton(Lang.T("Remove", "Entfernen"), delegate { RemoveProfile(); }));
            listButtons.Controls.Add(SmallButton("▲", delegate { MoveProfile(-1); }));
            listButtons.Controls.Add(SmallButton("▼", delegate { MoveProfile(1); }));
            grid.Controls.Add(listButtons, 2, grid.RowCount - 1);

            txtName = AddText(Lang.T("Name", "Name"), "");
            txtName.TextChanged += delegate { StoreDetails(); };
            detailControls.Add(txtName);

            cboDevice = AddCombo(Lang.T("Device", "Gerät"), 340);
            cboDevice.DropDownWidth = Px(500);
            cboDevice.SelectedIndexChanged += delegate { DeviceChanged(); };
            detailControls.Add(cboDevice);

            cboSymbol = AddCombo(Lang.T("Symbol", "Symbol"), 220);
            foreach (string sym in IconFactory.Symbols) cboSymbol.Items.Add(new Item(sym, IconFactory.SymbolText(sym)));
            cboSymbol.SelectedIndexChanged += delegate { StoreDetails(); };
            detailControls.Add(cboSymbol);

            // Farbe der Kachel + Vorschau des Tray-Symbols
            NewRow();
            grid.Controls.Add(RowLabel(Lang.T("TileColor", "Farbe (nur beim Stil Kachel)")), 0, grid.RowCount - 1);
            // Eigene Zeile mit Luft nach oben und unten, alle Teile senkrecht zentriert (Vorschau ist höher als die Felder)
            TableLayoutPanel colorRow = new TableLayoutPanel();
            colorRow.AutoSize = true;
            colorRow.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            colorRow.ColumnCount = 3;
            colorRow.RowCount = 1;
            colorRow.Anchor = AnchorStyles.Left;
            colorRow.Margin = new Padding(0, Px(6), 0, Px(6));
            for (int i = 0; i < 3; i++) colorRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            colorRow.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            btnColor = new Button();
            btnColor.Size = new Size(Px(60), Px(28));
            btnColor.FlatStyle = FlatStyle.Flat;
            btnColor.Anchor = AnchorStyles.Left;
            btnColor.Margin = new Padding(3, 0, Px(16), 0);
            btnColor.Click += delegate { ChooseColor(); };
            colorRow.Controls.Add(btnColor, 0, 0);
            Label prevLabel = new Label();
            prevLabel.Text = Lang.T("Preview", "Vorschau:");
            prevLabel.AutoSize = true;
            prevLabel.Anchor = AnchorStyles.Left;
            prevLabel.Margin = new Padding(0, 0, Px(6), 0);
            prevLabel.ForeColor = SystemColors.GrayText;
            colorRow.Controls.Add(prevLabel, 1, 0);
            picPreview = new PictureBox();
            picPreview.Size = new Size(Px(36), Px(36));
            picPreview.SizeMode = PictureBoxSizeMode.CenterImage;
            picPreview.Anchor = AnchorStyles.Left;
            picPreview.Margin = new Padding(0);
            colorRow.Controls.Add(picPreview, 2, 0);
            grid.Controls.Add(colorRow, 1, grid.RowCount - 1);
            btnColorDefault = SmallButton(Lang.T("Default", "Standard"), delegate
            {
                Profile p = Current;
                if (p == null) return;
                p.Color = "";
                UpdateColorPreview();
                ScheduleApply();
            });
            btnColorDefault.Anchor = AnchorStyles.Left;
            grid.Controls.Add(btnColorDefault, 2, grid.RowCount - 1);

            NewRow();
            grid.Controls.Add(RowLabel(Lang.T("Hotkey", "Tastenkombination")), 0, grid.RowCount - 1);
            hkBox = new HotkeyBox();
            hkBox.Width = Px(340);
            hkBox.Anchor = AnchorStyles.Left;
            hkBox.HotkeyChanged += delegate { StoreDetails(); };
            grid.Controls.Add(hkBox, 1, grid.RowCount - 1);
            grid.Controls.Add(SmallButton(Lang.T("Clear", "Löschen"), delegate { hkBox.Value = new Hotkey(); StoreDetails(); }), 2, grid.RowCount - 1);
            detailControls.Add(hkBox);

            chkUseEq = AddCheck(Lang.T("UseEq", "Eigenen Equalizer verwenden"), true);
            chkUseEq.CheckedChanged += delegate { StoreDetails(); };
            detailControls.Add(chkUseEq);

            txtEqFile = AddText(Lang.T("EqFile", "EQ-Datei"), "");
            txtEqFile.TextChanged += delegate { StoreDetails(); };
            txtEqFile.Leave += delegate
            {
                Profile p = Current;
                if (p != null && p.UseEq && txtEqFile.Text.Trim().Length == 0)
                {
                    p.EqFile = p.EqFileEffective;
                    loading = true;
                    txtEqFile.Text = p.EqFile;
                    loading = false;
                    ScheduleApply();
                }
            };
            btnEdit = SmallButton(Lang.T("EditEq", "Bearbeiten…"), delegate { EditCurrentEq(); });
            grid.Controls.Add(btnEdit, 2, grid.RowCount - 1);
            detailControls.Add(txtEqFile);
            AddHint(Lang.T("HintDevices", "Tastenkombination: ins Feld klicken und die Tasten drücken (Rücktaste löscht). Am besten mit Strg+Alt oder Win.\nEQ-Datei: leer = automatisch (AudioSwitch\\<Name>.txt im config-Ordner von Equalizer APO). Die Datei wird angelegt, wenn sie fehlt, und nie überschrieben."));
        }

        /// <summary>Stil und Grösse des Tray-Symbols – direkt nach der Geräteliste, wo auch die Farben stehen.</summary>
        private void BuildTrayIcon()
        {
            Header(Lang.T("SecTrayIcon", "Tray-Symbol"));
            cboIconStyle = AddCombo(Lang.T("IconStyle", "Symbolstil"), 220);
            cboIconStyle.Items.Add(new Item("schlicht", Lang.T("IconStylePlain", "Schlicht (nur Zeichen)")));
            cboIconStyle.Items.Add(new Item("kachel", Lang.T("IconStyleTile", "Kachel (Zeichen auf Farbe)")));
            cboIconStyle.SelectedIndex = cur.TileStyle ? 1 : 0;
            cboIconStyle.SelectedIndexChanged += delegate
            {
                Item it = cboIconStyle.SelectedItem as Item;
                if (!loading && it != null) { cur.IconStyle = it.Value; UpdateColorPreview(); ScheduleApply(); }
            };
            cboIconSize = AddCombo(Lang.T("TrayIconSize", "Symbolgrösse in der Taskleiste"), 220);
            int[] sizes = { 0, 24, 32, 48, 64 };
            foreach (int sz in sizes)
            {
                Item it = new Item(sz.ToString(), sz == 0 ? Lang.T("IconSizeAuto", "Automatisch (Windows-Standard)") : sz + " " + Lang.T("Pixel", "Pixel"));
                cboIconSize.Items.Add(it);
                if (sz == cur.TrayIconSize) cboIconSize.SelectedItem = it;
            }
            if (cboIconSize.SelectedIndex < 0)
            {
                Item own = new Item(cur.TrayIconSize.ToString(), cur.TrayIconSize + " " + Lang.T("Pixel", "Pixel"));
                cboIconSize.Items.Add(own);
                cboIconSize.SelectedItem = own;
            }
            cboIconSize.SelectedIndexChanged += delegate
            {
                Item it = cboIconSize.SelectedItem as Item;
                if (!loading && it != null) { cur.TrayIconSize = int.Parse(it.Value); ScheduleApply(); }
            };
            AddHint(Lang.T("HintIconSize", "Grösser lohnt sich, wenn die Tray-Symbole mit einem Zusatzprogramm wie Windhawk vergrössert werden: Dann bleibt das Symbol von AudioSwitch scharf. Ab 32 Pixel wird es etwas kräftiger gezeichnet.\nKachel: weisses Zeichen auf farbiger Fläche, die Farbe stellst du pro Gerät oben unter «Farbe» ein. So erkennst du das aktive Gerät schon an der Farbe."));
        }

        private void BuildApo()
        {
            Header(Lang.T("SecApo", "Equalizer APO"));
            chkManageApo = AddCheck(Lang.T("ManageApo", "Gerätezuordnung in die config.txt schreiben"), cur.ManageApo);
            chkManageApo.CheckedChanged += delegate { if (!loading) { cur.ManageApo = chkManageApo.Checked; ScheduleApply(); } };
            txtApoDir = AddText(Lang.T("ApoDir", "config-Ordner"), cur.ApoConfigDir);
            FlowLayoutPanel apoButtons = new FlowLayoutPanel();
            apoButtons.AutoSize = true;
            apoButtons.WrapContents = false;
            apoButtons.Margin = new Padding(0);
            apoButtons.Controls.Add(SmallButton("...", delegate { BrowseApoDir(); }));
            apoButtons.Controls.Add(SmallButton(Lang.T("Auto", "Automatisch"), delegate { txtApoDir.Text = ""; }));
            grid.Controls.Add(apoButtons, 2, grid.RowCount - 1);
            txtApoDir.TextChanged += delegate
            {
                UpdateApoStatus();
                if (!loading) { cur.ApoConfigDir = txtApoDir.Text.Trim(); ScheduleApply(); }
            };
            NewRow();
            lblApoStatus = new Label();
            lblApoStatus.AutoSize = true;
            lblApoStatus.MaximumSize = new Size(Px(420), 0);
            lblApoStatus.Margin = new Padding(3, 2, 3, 2);
            grid.Controls.Add(lblApoStatus, 1, grid.RowCount - 1);
            grid.Controls.Add(SmallButton(Lang.T("DeviceSelector", "Geräte auswählen…"), delegate { OpenDeviceSelector(); }), 2, grid.RowCount - 1);
            UpdateApoStatus();
            AddHint(Lang.T("HintApo", "Equalizer APO muss bei jedem Gerät installiert sein, das einen Equalizer bekommt: \"Geräte auswählen…\" öffnet dafür den Device Selector. Danach ist ein Neustart nötig.\nconfig-Ordner leer = automatisch suchen."));
        }

        private void BuildBehavior()
        {
            Header(Lang.T("SecBehavior", "Verhalten"));
            cboLeftClick = AddCombo(Lang.T("LeftClick", "Linksklick auf das Symbol"), 260);
            cboLeftClick.Items.Add(new Item("next", Lang.T("LeftClickNext", "Zum nächsten Gerät wechseln")));
            cboLeftClick.Items.Add(new Item("menu", Lang.T("LeftClickMenu", "Menü öffnen")));
            cboLeftClick.SelectedIndex = cur.LeftClick == "menu" ? 1 : 0;
            cboLeftClick.SelectedIndexChanged += delegate
            {
                Item lc = cboLeftClick.SelectedItem as Item;
                if (!loading && lc != null) { cur.LeftClick = lc.Value; ScheduleApply(); }
            };
            NewRow();
            grid.Controls.Add(RowLabel(Lang.T("NextHotkey", "Taste «Nächstes Gerät»")), 0, grid.RowCount - 1);
            hkNext = new HotkeyBox();
            hkNext.Width = Px(340);
            hkNext.Anchor = AnchorStyles.Left;
            hkNext.Value = Hotkey.Parse(cur.NextHotkey);
            hkNext.HotkeyChanged += delegate { if (!loading) { cur.NextHotkey = hkNext.Value.ToIni(); ScheduleApply(); } };
            grid.Controls.Add(hkNext, 1, grid.RowCount - 1);
            grid.Controls.Add(SmallButton(Lang.T("Clear", "Löschen"), delegate { hkNext.Value = new Hotkey(); cur.NextHotkey = ""; ScheduleApply(); }), 2, grid.RowCount - 1);
            chkComm = AddCheck(Lang.T("SetComm", "Auch als Kommunikationsgerät setzen (Teams, Zoom, Discord …)"), cur.SetCommunications);
            chkComm.CheckedChanged += delegate { if (!loading) { cur.SetCommunications = chkComm.Checked; ScheduleApply(); } };
            chkPopup = AddCheck(Lang.T("ShowPopup", "Kurze Meldung beim Umschalten"), cur.ShowPopup);
            chkPopup.CheckedChanged += delegate { if (!loading) { cur.ShowPopup = chkPopup.Checked; ScheduleApply(); } };
            chkWarnMuted = AddCheck(Lang.T("WarnMuted", "Warnen, wenn ein Programm auf dem aktiven Gerät stumm ist oder auf 0 steht"), cur.WarnMuted);
            chkWarnMuted.CheckedChanged += delegate { if (!loading) { cur.WarnMuted = chkWarnMuted.Checked; ScheduleApply(); } };
            chkAutostart = AddCheck(Lang.T("MenuAutostart", "Mit Windows starten (Autostart)"), Autostart.IsEnabled);
            chkAutostart.CheckedChanged += delegate { if (!loading) SetAutostart(chkAutostart.Checked); };
            chkUpdateStart = AddCheck(Lang.T("UpdateOnStart", "Beim Start auf neue Version prüfen (GitHub)"), cur.UpdateOnStart);
            chkUpdateStart.CheckedChanged += delegate { if (!loading) { cur.UpdateOnStart = chkUpdateStart.Checked; ScheduleApply(); } };
            grid.SetColumnSpan(chkUpdateStart, 1);
            grid.Controls.Add(SmallButtonLeft(Lang.T("UpdateNow", "Jetzt prüfen"), delegate { host.CheckForUpdates(); }), 2, grid.RowCount - 1);
            AddHint(Lang.T("HintBehavior", "Die Taste «Nächstes Gerät» schaltet der Reihe nach durch die angeschlossenen Geräte der Liste, wie ein Linksklick auf das Symbol.\nWindows merkt sich die Lautstärke jedes Programms pro Gerät. Steht ein Programm auf einem Gerät auf 0, bleibt es dort stumm, auch wenn alles andere tönt."));
        }

        private void BuildBackup()
        {
            Header(Lang.T("SecBackup", "Sicherung"));
            txtBackup = AddText(Lang.T("BackupDir", "Sicherungsordner"), cur.BackupDir);
            txtBackup.TextChanged += delegate { if (!loading) { cur.BackupDir = txtBackup.Text.Trim(); ScheduleApply(); } };
            FlowLayoutPanel bb = new FlowLayoutPanel();
            bb.AutoSize = true;
            bb.WrapContents = false;
            bb.Margin = new Padding(0);
            bb.Controls.Add(SmallButton("...", delegate { BrowseBackupDir(); }));
            bb.Controls.Add(SmallButton(Lang.T("Default", "Standard"), delegate { txtBackup.Text = "Backups"; }));
            grid.Controls.Add(bb, 2, grid.RowCount - 1);
            NewRow();
            FlowLayoutPanel actions = new FlowLayoutPanel();
            actions.AutoSize = true;
            actions.WrapContents = false;
            actions.Margin = new Padding(0);
            actions.Controls.Add(SmallButton(Lang.T("BackupNow", "Jetzt sichern"), delegate
            {
                applyTimer.Stop();
                ApplyNow();
                host.BackupNow();
            }));
            actions.Controls.Add(SmallButton(Lang.T("RestoreMenu", "Wiederherstellen…"), delegate
            {
                applyTimer.Stop();
                ApplyNow();
                host.RestoreBackup();
            }));
            grid.Controls.Add(actions, 1, grid.RowCount - 1);
            AddHint(Lang.T("HintBackup", "Eine Sicherung enthält die Einstellungen und die EQ-Dateien aller Geräte, je Sicherung ein Ordner AudioSwitch_JJJJMMTTa. Vor dem Wiederherstellen wird der jetzige Stand automatisch gesichert.\nStandard = Ordner «Backups» neben der EXE; auch %Variablen% möglich."));
        }

        private void BrowseBackupDir()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                try
                {
                    string c = Backup.ResolveDir(cur);
                    if (Directory.Exists(c)) d.SelectedPath = c;
                }
                catch { }
                if (d.ShowDialog(this) == DialogResult.OK) txtBackup.Text = d.SelectedPath;
            }
        }

        private void BuildLanguage()
        {
            Header(Lang.T("SecLanguage", "Sprache und Darstellung"));
            cboLang = AddCombo(Lang.T("Language", "Sprache"), 220);
            List<KeyValuePair<string, string>> langs = Lang.Available();
            if (langs.Count == 0) langs.Add(new KeyValuePair<string, string>("deutsch", "Deutsch"));
            foreach (KeyValuePair<string, string> l in langs)
            {
                Item it = new Item(l.Key, l.Value);
                cboLang.Items.Add(it);
                if (string.Equals(l.Key, cur.Language, StringComparison.OrdinalIgnoreCase)) cboLang.SelectedItem = it;
            }
            if (cboLang.SelectedIndex < 0) cboLang.SelectedIndex = 0;
            cboLang.SelectedIndexChanged += delegate
            {
                Item lang = cboLang.SelectedItem as Item;
                if (!loading && lang != null) { cur.Language = lang.Value; ScheduleApply(); }
            };
            numFont = AddNumber(Lang.T("FontSize", "Schriftgrösse"), 0, 40, cur.FontSize, Lang.T("FontSizeUnit", "pt (0 = Windows-Standard)"));
            numFont.ValueChanged += delegate { if (!loading) { cur.FontSize = (int)numFont.Value; ScheduleApply(); } };
            numScale = AddNumber(Lang.T("DialogScale", "Grösse der Dialogfenster"), 1, 3, 1, Lang.T("DialogScaleUnit", "Faktor (1.5 = 150 %)"));
            numScale.DecimalPlaces = 1;
            numScale.Increment = 0.1m;
            numScale.Value = Math.Max(1m, Math.Min(3m, (decimal)Math.Round(cur.DialogScale, 1)));
            numScale.ValueChanged += delegate { if (!loading) { cur.DialogScale = (float)numScale.Value; ScheduleApply(); } };
            AddHint(Lang.T("HintLanguage", "Weitere Sprachen: eine eigene .ini-Datei in den Ordner \"Languages\" im App-Ordner legen.\nDie Fenstergrösse lässt sich am Rand ziehen; AudioSwitch merkt sie sich."));
        }

        private void BuildIni()
        {
            Header(Lang.T("SecIni", "Einstellungsdatei"));
            txtIni = AddText(Lang.T("IniFile", "INI-Datei"), cur.IniPathEntered);
            txtIni.Leave += delegate { CommitIniPath(); };
            txtIni.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; CommitIniPath(); }
            };
            FlowLayoutPanel iniButtons = new FlowLayoutPanel();
            iniButtons.AutoSize = true;
            iniButtons.WrapContents = false;
            iniButtons.Margin = new Padding(0);
            iniButtons.Controls.Add(SmallButton("...", delegate { BrowseIni(); }));
            iniButtons.Controls.Add(SmallButton(Lang.T("Default", "Standard"), delegate { txtIni.Text = "AudioSwitch.ini"; CommitIniPath(); }));
            grid.Controls.Add(iniButtons, 2, grid.RowCount - 1);
            AddHint(Lang.T("HintIni", "Standard = AudioSwitch.ini neben der EXE. Bei einem anderen Ort steht neben der EXE nur der Verweis. Wirkt beim Verlassen des Felds oder mit Enter.\nAuch %Variablen% möglich, z.B. %APPDATA%\\AudioSwitch\\AudioSwitch.ini\nDie Geräte-IDs gelten nur auf diesem PC."));
        }

        // ---------- Geräteliste ----------

        private Profile NewProfile(AudioDevice d)
        {
            Profile p = new Profile();
            if (d != null)
            {
                p.DeviceId = d.Id;
                p.DeviceName = d.FriendlyName;
                p.Name = UniqueName(d.Description, d.FriendlyName);
                p.Symbol = IconFactory.Guess(d.FriendlyName);
            }
            else
            {
                p.Name = Lang.T("NewDevice", "Neues Gerät");
            }
            // Dateinamen gleich festhalten, damit ein späteres Umbenennen die EQ-Datei nicht wechselt
            p.EqFile = p.EqFileEffective;
            return p;
        }

        private string UniqueName(string shortName, string longName)
        {
            foreach (Profile p in cur.Profiles)
                if (string.Equals(p.Name, shortName, StringComparison.CurrentCultureIgnoreCase)) return longName;
            foreach (AudioDevice d in devices)
                if (d.FriendlyName != longName && string.Equals(d.Description, shortName, StringComparison.CurrentCultureIgnoreCase)) return longName;
            return shortName;
        }

        private string ListText(Profile p)
        {
            string hk = Hotkey.Parse(p.Hotkey).ToDisplay();
            string t = p.Name.Length > 0 ? p.Name : "?";
            if (hk.Length > 0) t += "   [" + hk + "]";
            if (!string.IsNullOrEmpty(p.DeviceId) && devices.Find(delegate(AudioDevice d) { return d.Id == p.DeviceId; }) == null)
                t += "   " + Lang.T("NotConnected", "(nicht angeschlossen)");
            return t;
        }

        private void RefreshList()
        {
            bool was = loading;
            loading = true;
            int sel = lstProfiles.SelectedIndex;
            lstProfiles.BeginUpdate();
            lstProfiles.Items.Clear();
            foreach (Profile p in cur.Profiles) lstProfiles.Items.Add(ListText(p));
            lstProfiles.EndUpdate();
            if (sel >= cur.Profiles.Count) sel = cur.Profiles.Count - 1;
            lstProfiles.SelectedIndex = sel;
            loading = was;
        }

        private void AddProfile()
        {
            // Erstes angeschlossenes Gerät, das noch nicht in der Liste ist
            AudioDevice free = devices.Find(delegate(AudioDevice d)
            {
                return cur.Profiles.Find(delegate(Profile p) { return p.DeviceId == d.Id; }) == null;
            });
            cur.Profiles.Add(NewProfile(free));
            RefreshList();
            lstProfiles.SelectedIndex = cur.Profiles.Count - 1;
            txtName.Focus();
            txtName.SelectAll();
            ScheduleApply();
        }

        private void RemoveProfile()
        {
            int i = lstProfiles.SelectedIndex;
            if (i < 0) return;
            cur.Profiles.RemoveAt(i);
            RefreshList();
            if (cur.Profiles.Count > 0) lstProfiles.SelectedIndex = Math.Min(i, cur.Profiles.Count - 1);
            LoadDetails();
            ScheduleApply();
        }

        private void MoveProfile(int dir)
        {
            int i = lstProfiles.SelectedIndex;
            int j = i + dir;
            if (i < 0 || j < 0 || j >= cur.Profiles.Count) return;
            Profile p = cur.Profiles[i];
            cur.Profiles[i] = cur.Profiles[j];
            cur.Profiles[j] = p;
            RefreshList();
            lstProfiles.SelectedIndex = j;
            ScheduleApply();
        }

        private Profile Current
        {
            get
            {
                int i = lstProfiles.SelectedIndex;
                return i >= 0 && i < cur.Profiles.Count ? cur.Profiles[i] : null;
            }
        }

        /// <summary>Felder mit dem gewählten Eintrag füllen.</summary>
        private void LoadDetails()
        {
            if (loading) return;
            loading = true;
            try
            {
                Profile p = Current;
                foreach (Control c in detailControls) c.Enabled = p != null;
                btnEdit.Enabled = p != null;
                if (p == null)
                {
                    txtName.Text = "";
                    cboDevice.Items.Clear();
                    hkBox.Value = new Hotkey();
                    txtEqFile.Text = "";
                    return;
                }
                txtName.Text = p.Name;

                cboDevice.Items.Clear();
                Item selected = null;
                foreach (AudioDevice d in devices)
                {
                    Item it = new Item(d.Id, d.FriendlyName);
                    cboDevice.Items.Add(it);
                    if (d.Id == p.DeviceId) selected = it;
                }
                if (selected == null && !string.IsNullOrEmpty(p.DeviceId))
                {
                    selected = new Item(p.DeviceId, (p.DeviceName.Length > 0 ? p.DeviceName : p.DeviceId) + "  " + Lang.T("NotConnected", "(nicht angeschlossen)"));
                    cboDevice.Items.Add(selected);
                }
                cboDevice.SelectedItem = selected;

                int symIdx = Array.FindIndex(IconFactory.Symbols,
                    delegate(string x) { return string.Equals(x, p.Symbol, StringComparison.OrdinalIgnoreCase); });
                cboSymbol.SelectedIndex = symIdx >= 0 ? symIdx : IconFactory.Symbols.Length - 1;
                hkBox.Value = Hotkey.Parse(p.Hotkey);
                chkUseEq.Checked = p.UseEq;
                txtEqFile.Text = p.EqFile;
                txtEqFile.Enabled = p.UseEq;
                btnEdit.Enabled = p.UseEq;
            }
            finally
            {
                loading = false;
                UpdateColorPreview();
            }
        }

        /// <summary>Geänderte Felder in den gewählten Eintrag übernehmen.</summary>
        private void StoreDetails()
        {
            if (loading) return;
            Profile p = Current;
            if (p == null) return;
            p.Name = txtName.Text.Trim();
            Item sym = cboSymbol.SelectedItem as Item;
            if (sym != null) p.Symbol = sym.Value;
            p.Hotkey = hkBox.Value.ToIni();
            p.UseEq = chkUseEq.Checked;
            p.EqFile = txtEqFile.Text.Trim();
            txtEqFile.Enabled = p.UseEq;
            btnEdit.Enabled = p.UseEq;
            UpdateColorPreview();
            loading = true;
            int idx = lstProfiles.SelectedIndex;
            lstProfiles.Items[idx] = ListText(p);
            if (lstProfiles.SelectedIndex != idx) lstProfiles.SelectedIndex = idx;
            loading = false;
            ScheduleApply();
        }

        private void DeviceChanged()
        {
            if (loading) return;
            Profile p = Current;
            Item it = cboDevice.SelectedItem as Item;
            if (p == null || it == null) return;
            AudioDevice d = devices.Find(delegate(AudioDevice x) { return x.Id == it.Value; });
            if (d == null) return;
            bool nameWasAuto = p.Name.Length == 0 || p.Name == Lang.T("NewDevice", "Neues Gerät")
                               || p.Name == p.DeviceName || devices.Exists(delegate(AudioDevice x) { return x.Description == p.Name || x.FriendlyName == p.Name; });
            p.DeviceId = d.Id;
            p.DeviceName = d.FriendlyName;
            if (nameWasAuto)
            {
                loading = true;
                txtName.Text = UniqueName(d.Description, d.FriendlyName);
                cboSymbol.SelectedIndex = Array.IndexOf(IconFactory.Symbols, IconFactory.Guess(d.FriendlyName));
                loading = false;
            }
            StoreDetails();
        }

        // ---------- Farbe und Vorschau ----------

        private void ChooseColor()
        {
            Profile p = Current;
            if (p == null) return;
            using (ColorDialog d = new ColorDialog())
            {
                d.Color = IconFactory.TileColor(p.Color, p.Symbol);
                d.FullOpen = true;
                if (d.ShowDialog(this) != DialogResult.OK) return;
                p.Color = IconFactory.ToHex(d.Color);
            }
            UpdateColorPreview();
            ScheduleApply();
        }

        /// <summary>Farbknopf und Vorschau an den gewählten Eintrag und den Symbolstil anpassen.</summary>
        private void UpdateColorPreview()
        {
            if (btnColor == null || picPreview == null) return;
            Profile p = Current;
            if (p == null)
            {
                btnColor.BackColor = SystemColors.Control;
                btnColor.Enabled = false;
                btnColorDefault.Enabled = false;
                SetPreview(null);
                return;
            }
            Color c = IconFactory.TileColor(p.Color, p.Symbol);
            // Die Farbe wirkt nur beim Stil "Kachel": sonst ausgegraut
            bool tile = cur.TileStyle;
            btnColor.Enabled = tile;
            btnColorDefault.Enabled = tile;
            btnColor.BackColor = tile ? c : SystemColors.Control;
            btnColor.FlatAppearance.BorderColor = SystemColors.ControlDark;
            int size = picPreview.Width;
            Bitmap bmp = IconFactory.Render(p.Symbol, size, true, size >= 32, cur.TileStyle, c);
            // Bei schlichtem Stil hängt die Zeichenfarbe von der Taskleiste ab: Vorschau auf einem passenden Hintergrund
            picPreview.BackColor = cur.TileStyle ? SystemColors.Control : (IsLightColor(bmp) ? Color.FromArgb(32, 32, 32) : Color.FromArgb(240, 240, 240));
            SetPreview(bmp);
        }

        private void SetPreview(Image img)
        {
            Image old = picPreview.Image;
            picPreview.Image = img;
            if (old != null) old.Dispose();
        }

        /// <summary>True, wenn das (nicht durchsichtige) Zeichen im Bild hell ist.</summary>
        private static bool IsLightColor(Bitmap bmp)
        {
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (c.A > 200) return c.GetBrightness() > 0.5f;
                }
            return true;
        }

        // ---------- Übernehmen und speichern ----------

        private void ScheduleApply()
        {
            if (loading) return;
            applyTimer.Stop();
            applyTimer.Start();
        }

        /// <summary>Prüft die Einträge. Probleme werden angezeigt, aber nichts wird blockiert.</summary>
        private List<string> Check()
        {
            List<string> problems = new List<string>();
            for (int i = 0; i < cur.Profiles.Count; i++)
            {
                Profile p = cur.Profiles[i];
                if (p.Name.Length == 0 || p.DeviceId.Length == 0)
                    problems.Add(Lang.T("NeedNameDevice", "Jeder Eintrag braucht einen Namen und ein Gerät."));
                for (int j = 0; j < i; j++)
                {
                    Profile q = cur.Profiles[j];
                    if (p.DeviceId.Length > 0 && string.Equals(q.DeviceId, p.DeviceId, StringComparison.OrdinalIgnoreCase))
                        problems.Add(Lang.F("DuplicateDevice", "\"{0}\" und \"{1}\" benutzen dasselbe Gerät. Nur der erste Eintrag bekommt den Equalizer.", q.Name, p.Name));
                    if (Hotkey.Parse(p.Hotkey).SameAs(Hotkey.Parse(q.Hotkey)))
                        problems.Add(Lang.F("DuplicateHotkey", "\"{0}\" und \"{1}\" haben dieselbe Tastenkombination.", q.Name, p.Name));
                }
            }
            Hotkey next = Hotkey.Parse(cur.NextHotkey);
            foreach (Profile p in cur.Profiles)
                if (next.SameAs(Hotkey.Parse(p.Hotkey)))
                    problems.Add(Lang.F("DuplicateHotkey", "\"{0}\" und \"{1}\" haben dieselbe Tastenkombination.", Lang.T("MenuNext", "Nächstes Gerät"), p.Name));
            // Doppelte Meldungen nur einmal
            List<string> unique = new List<string>();
            foreach (string s in problems) if (!unique.Contains(s)) unique.Add(s);
            return unique;
        }

        private void ApplyNow()
        {
            Log.CurrentOp = "Einstellungen übernehmen";
            try
            {
                // Leere EQ-Dateinamen festhalten (ausser man tippt gerade darin)
                foreach (Profile p in cur.Profiles)
                    if (p.UseEq && string.IsNullOrWhiteSpace(p.EqFile) && !(p == Current && txtEqFile.Focused))
                        p.EqFile = p.EqFileEffective;

                List<string> problems = Check();
                List<string> taken = host.ApplySettings(cur);
                if (taken.Count > 0)
                    problems.Add(Lang.T("HotkeyTaken", "Diese Kombination benutzt schon ein anderes Programm:") + " " + string.Join(", ", taken.ToArray()));

                try
                {
                    cur.Save();
                }
                catch (Exception ex)
                {
                    Log.Error("INI speichern", ex);
                    problems.Add(Lang.T("SaveFailed", "Einstellungen konnten nicht gespeichert werden:") + " " + ex.Message + " " +
                        Lang.T("SaveFailedHint", "Tipp: Liegt die EXE in einem geschützten Ordner, einen anderen INI-Speicherort wählen."));
                }

                List<string> hints = new List<string>();
                bool apoFound = EqApo.ConfigDir(cur) != null;
                if (cur.ManageApo && !apoFound)
                {
                    // Ohne Equalizer APO funktioniert das Umschalten trotzdem: nur einmal darauf hinweisen
                    if (!apoHintShown)
                    {
                        hints.Add(Lang.T("ApoMissingHint", "Equalizer APO ist nicht installiert: Das Umschalten funktioniert, die Equalizer bleiben aber ohne Wirkung. Ohne Equalizer arbeiten: unter «Equalizer APO» das Häkchen «Gerätezuordnung in die config.txt schreiben» entfernen."));
                        apoHintShown = true;
                        Log.Info("Equalizer APO nicht gefunden – config.txt wird nicht geschrieben");
                    }
                }
                else if (cur.ManageApo)
                {
                    try
                    {
                        EqApo.WriteConfig(cur);
                    }
                    catch (Exception ex)
                    {
                        Log.Error("config.txt von Equalizer APO schreiben", ex);
                        problems.Add(Lang.T("ApoWriteFailed", "Die config.txt von Equalizer APO konnte nicht geschrieben werden:") + " " + ex.Message + " " +
                            Lang.T("ApoWriteHint", "Tipp: Ist der config-Ordner schreibgeschützt, AudioSwitch einmal als Administrator starten."));
                    }
                }

                ShowStatus(problems, hints);

                if (!reopening && (cur.Language != builtLanguage || cur.FontSize != builtFontSize || Math.Abs(cur.DialogScale - builtDialogScale) > 0.001f) && !IsDisposed)
                {
                    int sel = Math.Max(0, lstProfiles.SelectedIndex);
                    BeginInvoke(new MethodInvoker(delegate { host.ReopenSettings(sel); }));
                }
            }
            finally { Log.CurrentOp = ""; }
        }

        private void ShowStatus(List<string> problems)
        {
            ShowStatus(problems, null);
        }

        private void ShowStatus(List<string> problems, List<string> hints)
        {
            if (IsDisposed) return;
            lblStatus.MaximumSize = new Size(Math.Max(Px(200), ClientSize.Width - Px(140)), 0);
            if (problems.Count == 0 && hints != null && hints.Count > 0)
            {
                lblStatus.ForeColor = SystemColors.ControlText;
                lblStatus.Text = "ℹ " + string.Join("\nℹ ", hints.ToArray());
            }
            else if (problems.Count == 0)
            {
                lblStatus.ForeColor = SystemColors.GrayText;
                lblStatus.Text = "✔ " + Lang.F("StatusSaved", "Übernommen und gespeichert ({0})", DateTime.Now.ToString("HH:mm:ss"));
            }
            else
            {
                lblStatus.ForeColor = Color.FromArgb(190, 30, 30);
                lblStatus.Text = "⚠ " + string.Join("\n⚠ ", problems.ToArray());
            }
        }

        private void CommitIniPath()
        {
            string v = string.IsNullOrWhiteSpace(txtIni.Text) ? "AudioSwitch.ini" : txtIni.Text.Trim();
            if (v == cur.IniPathEntered) return;
            cur.IniPathEntered = v;
            Log.Info("INI-Speicherort geändert: " + cur.IniPathResolved);
            applyTimer.Stop();
            ApplyNow();
        }

        private void SetAutostart(bool on)
        {
            try
            {
                Autostart.Set(on);
                Log.Info("Autostart " + (on ? "ein" : "aus"));
            }
            catch (Exception ex)
            {
                Log.Error("Autostart setzen", ex);
                ShowStatus(new List<string>(new string[] { Lang.T("AutostartFailed", "Autostart konnte nicht gesetzt werden:") + " " + ex.Message }));
            }
            UpdateAutostart();
        }

        /// <summary>Häkchen an den tatsächlichen Zustand anpassen (auch wenn im Menü umgeschaltet wurde).</summary>
        public void UpdateAutostart()
        {
            bool was = loading;
            loading = true;
            chkAutostart.Checked = Autostart.IsEnabled;
            loading = was;
        }

        // ---------- Fenster ----------

        private void RememberBounds()
        {
            if (WindowState != FormWindowState.Normal) return;
            cur.WinX = Bounds.X;
            cur.WinY = Bounds.Y;
            cur.WinWidth = Bounds.Width;
            cur.WinHeight = Bounds.Height;
        }

        private static bool IsVisibleOnAnyScreen(Rectangle r)
        {
            if (r.Width <= 0 || r.Height <= 0) return false;
            foreach (Screen s in Screen.AllScreens)
            {
                Rectangle inter = Rectangle.Intersect(s.WorkingArea, r);
                if (inter.Width >= 100 && inter.Height >= 50) return true;
            }
            return false;
        }

        /// <summary>Vom Tray-Programm aufgerufen: schliessen, ohne nochmals zu speichern.</summary>
        public void CloseForReopen()
        {
            RememberBounds();
            applyTimer.Stop();
            reopening = true; // vor ApplyNow, sonst würde ApplyNow gleich nochmals neu aufbauen lassen
            ApplyNow();
            Close();
        }

        /// <summary>Vom Tray-Programm aufgerufen (Wiederherstellen): schliessen, ohne die Werte im Fenster zu speichern.</summary>
        public void CloseWithoutSaving()
        {
            applyTimer.Stop();
            reopening = true;
            Close();
        }

        private void ReopenForDpi()
        {
            dpiChangePending = false;
            RememberBounds();
            int sel = Math.Max(0, lstProfiles.SelectedIndex);
            Log.Debug("Bildschirm mit anderer Skalierung: Fenster wird neu aufgebaut");
            BeginInvoke(new MethodInvoker(delegate { host.ReopenSettings(sel); }));
        }

        protected override void WndProc(ref Message m)
        {
            const int WM_DPICHANGED = 0x02E0;
            const int WM_ENTERSIZEMOVE = 0x0231;
            const int WM_EXITSIZEMOVE = 0x0232;
            if (m.Msg == WM_ENTERSIZEMOVE) inSizeMove = true;
            else if (m.Msg == WM_EXITSIZEMOVE) inSizeMove = false;
            else if (m.Msg == WM_DPICHANGED)
            {
                // Während des Verschiebens erst beim Loslassen neu aufbauen (ResizeEnd), sonst sofort
                if (inSizeMove) dpiChangePending = true;
                else if (!reopening) ReopenForDpi();
                m.Result = IntPtr.Zero;
                return;
            }
            base.WndProc(ref m);
        }

        // ---------- Equalizer APO ----------

        private void UpdateApoStatus()
        {
            Settings tmp = cur.Clone();
            tmp.ApoConfigDir = txtApoDir.Text.Trim();
            string dir = EqApo.ConfigDir(tmp);
            if (dir != null)
            {
                lblApoStatus.Text = "✔ " + dir;
                lblApoStatus.ForeColor = Color.FromArgb(0, 120, 40);
            }
            else
            {
                lblApoStatus.Text = "✖ " + Lang.T("ApoNotFoundHint", "Equalizer APO nicht gefunden. Installieren von sourceforge.net/projects/equalizerapo");
                lblApoStatus.ForeColor = Color.FromArgb(190, 30, 30);
            }
        }

        private void EditCurrentEq()
        {
            Profile p = Current;
            if (p == null) return;
            string dir = EqApo.ConfigDir(cur);
            if (dir == null)
            {
                MessageBox.Show(this, Lang.T("ApoNotFound", "Der config-Ordner von Equalizer APO wurde nicht gefunden."), "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            try
            {
                if (string.IsNullOrWhiteSpace(p.EqFile))
                {
                    p.EqFile = p.EqFileEffective;
                    loading = true;
                    txtEqFile.Text = p.EqFile;
                    loading = false;
                }
                EqApo.EnsureEqFile(dir, p);
                EqApo.OpenEditor(EqApo.EqPath(dir, p));
                ScheduleApply();
            }
            catch (Exception ex)
            {
                Log.Error("EQ-Datei öffnen", ex);
                MessageBox.Show(this, Lang.T("OpenFailed", "Konnte nicht geöffnet werden:") + "\n" + ex.Message + "\n\n" +
                    Lang.T("ApoWriteHint", "Tipp: Ist der config-Ordner schreibgeschützt, AudioSwitch einmal als Administrator starten."),
                    "AudioSwitch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void OpenDeviceSelector()
        {
            try
            {
                if (!EqApo.OpenDeviceSelector())
                    MessageBox.Show(this, Lang.T("ApoMissing", "Equalizer APO ist nicht installiert."), "AudioSwitch",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Log.Error("Device Selector öffnen", ex);
                MessageBox.Show(this, Lang.T("OpenFailed", "Konnte nicht geöffnet werden:") + "\n" + ex.Message, "AudioSwitch",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void BrowseApoDir()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                string c = EqApo.ConfigDir(cur);
                if (c != null) d.SelectedPath = c;
                if (d.ShowDialog(this) == DialogResult.OK) txtApoDir.Text = d.SelectedPath;
            }
        }

        private void BrowseIni()
        {
            using (SaveFileDialog d = new SaveFileDialog())
            {
                d.Filter = Lang.T("FilterIni", "INI-Datei") + "|*.ini";
                d.FileName = "AudioSwitch.ini";
                d.OverwritePrompt = false;
                try { d.InitialDirectory = Path.GetDirectoryName(Settings.ResolvePath(txtIni.Text)); } catch { }
                if (d.ShowDialog(this) == DialogResult.OK)
                {
                    txtIni.Text = d.FileName;
                    CommitIniPath();
                }
            }
        }

        // ---------- Layout-Helfer ----------

        private int Px(int n)
        {
            return (int)Math.Round(n * scale);
        }

        private void NewRow()
        {
            grid.RowCount++;
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        }

        private void Header(string text)
        {
            NewRow();
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Font = new Font(Font.FontFamily, Font.Size * 1.15f, FontStyle.Bold);
            l.Margin = new Padding(0, grid.RowCount == 1 ? 0 : Px(14), 0, Px(4));
            grid.Controls.Add(l, 0, grid.RowCount - 1);
            grid.SetColumnSpan(l, 3);
        }

        private Label RowLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.Anchor = AnchorStyles.Left;
            l.Margin = new Padding(0, Px(4), Px(24), Px(4));
            return l;
        }

        private TextBox AddText(string label, string value)
        {
            NewRow();
            grid.Controls.Add(RowLabel(label), 0, grid.RowCount - 1);
            TextBox t = new TextBox();
            t.Text = value ?? "";
            t.Width = Px(340);
            t.Anchor = AnchorStyles.Left;
            grid.Controls.Add(t, 1, grid.RowCount - 1);
            return t;
        }

        private ComboBox AddCombo(string label, int width)
        {
            NewRow();
            grid.Controls.Add(RowLabel(label), 0, grid.RowCount - 1);
            ComboBox c = new ComboBox();
            c.DropDownStyle = ComboBoxStyle.DropDownList;
            c.Width = Px(width);
            c.Anchor = AnchorStyles.Left;
            grid.Controls.Add(c, 1, grid.RowCount - 1);
            return c;
        }

        private NumericUpDown AddNumber(string label, int min, int max, int value, string unit)
        {
            NewRow();
            grid.Controls.Add(RowLabel(label), 0, grid.RowCount - 1);
            FlowLayoutPanel p = new FlowLayoutPanel();
            p.AutoSize = true;
            p.WrapContents = false;
            p.Margin = new Padding(0);
            NumericUpDown n = new NumericUpDown();
            n.Minimum = min;
            n.Maximum = max;
            n.Value = Math.Max(min, Math.Min(max, value));
            n.Width = Px(80);
            p.Controls.Add(n);
            if (unit != null)
            {
                Label u = new Label();
                u.Text = unit;
                u.AutoSize = true;
                u.ForeColor = SystemColors.GrayText;
                u.Margin = new Padding(Px(6), Px(6), 0, 0);
                p.Controls.Add(u);
            }
            grid.Controls.Add(p, 1, grid.RowCount - 1);
            return n;
        }

        private CheckBox AddCheck(string label, bool value)
        {
            NewRow();
            CheckBox c = new CheckBox();
            c.Text = label;
            c.AutoSize = true;
            c.Checked = value;
            c.Anchor = AnchorStyles.Left;
            c.Margin = new Padding(3, 3, 3, 3);
            grid.Controls.Add(c, 1, grid.RowCount - 1);
            grid.SetColumnSpan(c, 2);
            return c;
        }

        private void AddHint(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.MaximumSize = new Size(Px(520), 0);
            l.ForeColor = SystemColors.GrayText;
            // eingerückt unter den Feldern (Feldspalte), mit Abstand nach oben und unten
            l.Margin = new Padding(3, Px(2), 3, Px(10));
            AddFull(l, 1);
        }

        private void AddFull(Control c, int column)
        {
            NewRow();
            grid.Controls.Add(c, column, grid.RowCount - 1);
            grid.SetColumnSpan(c, 3 - column);
        }

        private Button SmallButtonLeft(string text, EventHandler click)
        {
            Button b = SmallButton(text, click);
            b.Anchor = AnchorStyles.Left;
            return b;
        }

        private Button SmallButton(string text, EventHandler click)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            b.MinimumSize = new Size(Px(32), 0);
            b.Margin = new Padding(Px(4), 1, 0, 1);
            b.Click += click;
            return b;
        }
    }

    /// <summary>Skalierung pro Bildschirm (das Programm ist "Per Monitor V2" DPI-bewusst, siehe app.manifest).</summary>
    public static class Dpi
    {
        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(POINT pt, int flags);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        /// <summary>Verhältnis der Skalierung dieses Bildschirms zur Skalierung, mit der Windows-Schriften berechnet werden.</summary>
        public static float MonitorFactor(Screen screen)
        {
            try
            {
                POINT pt = new POINT();
                pt.X = screen.Bounds.Left + screen.Bounds.Width / 2;
                pt.Y = screen.Bounds.Top + screen.Bounds.Height / 2;
                IntPtr mon = MonitorFromPoint(pt, 2 /* MONITOR_DEFAULTTONEAREST */);
                uint dx, dy;
                if (GetDpiForMonitor(mon, 0 /* MDT_EFFECTIVE_DPI */, out dx, out dy) != 0 || dx == 0) return 1f;
                float sys;
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) sys = g.DpiX;
                if (sys <= 0) return 1f;
                return dx / sys;
            }
            catch { return 1f; }
        }
    }
}
