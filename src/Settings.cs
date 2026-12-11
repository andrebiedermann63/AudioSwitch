using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>Ein Eintrag in der Geräteliste: welches Gerät, welche Taste, welcher Equalizer.</summary>
    public class Profile
    {
        public string Name = "";
        public string DeviceId = "";
        /// <summary>Gemerkter Gerätename, damit er auch angezeigt werden kann, wenn das Gerät gerade fehlt.</summary>
        public string DeviceName = "";
        public string Hotkey = "";
        /// <summary>Kopfhoerer, Lautsprecher, Headset, Monitor oder Allgemein.</summary>
        public string Symbol = "Allgemein";
        public bool UseEq = true;
        /// <summary>EQ-Datei relativ zum config-Ordner von Equalizer APO (oder voller Pfad). Leer = automatisch aus dem Namen.</summary>
        public string EqFile = "";
        /// <summary>Farbe der Kachel ("#RRGGBB"), leer = Standardfarbe des Symbols.</summary>
        public string Color = "";

        public Profile Clone()
        {
            return (Profile)MemberwiseClone();
        }

        /// <summary>EQ-Datei, wie sie benutzt wird (bei leerem Feld aus dem Namen gebildet).</summary>
        public string EqFileEffective
        {
            get
            {
                if (!string.IsNullOrWhiteSpace(EqFile)) return EqFile.Trim();
                // Nur einfache Zeichen im Dateinamen (Umlaute umschreiben), damit Equalizer APO die Datei sicher findet
                string n = Name.Trim().Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue")
                    .Replace("Ä", "Ae").Replace("Ö", "Oe").Replace("Ü", "Ue").Replace("ß", "ss");
                System.Text.StringBuilder sb = new System.Text.StringBuilder();
                foreach (char c in n)
                    sb.Append((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '-' || c == '_' || c == ' ' ? c : '_');
                n = sb.ToString().Trim();
                if (n.Length == 0) n = "Geraet";
                return "AudioSwitch\\" + n + ".txt";
            }
        }
    }

    /// <summary>Alle Einstellungen von AudioSwitch.</summary>
    public class Settings
    {
        public List<Profile> Profiles = new List<Profile>();
        /// <summary>Beim Umschalten auch das Kommunikationsgerät (Teams, Zoom, Discord …) setzen.</summary>
        public bool SetCommunications = true;
        /// <summary>Kurze Windows-Meldung beim Umschalten.</summary>
        public bool ShowPopup = true;
        /// <summary>Linksklick auf das Symbol: "next" = nächstes Gerät, "menu" = Menü öffnen.</summary>
        public string LeftClick = "next";
        /// <summary>Tastenkombination "Nächstes Gerät" (wie Linksklick auf das Symbol). Leer = keine.</summary>
        public string NextHotkey = "";
        /// <summary>Warnen, wenn ein laufendes Programm auf dem aktiven Gerät stumm ist oder auf 0 steht.</summary>
        public bool WarnMuted = true;
        /// <summary>Ordner für Sicherungen (darf %Variablen% oder relativ zur EXE sein).</summary>
        public string BackupDir = "Backups";
        /// <summary>Die Gerätezuordnung in die config.txt von Equalizer APO schreiben.</summary>
        public bool ManageApo = true;
        /// <summary>config-Ordner von Equalizer APO. Leer = automatisch suchen.</summary>
        public string ApoConfigDir = "";
        public string Language = "deutsch";
        /// <summary>Schriftgrösse für Einstellungsfenster und Menü in pt, 0 = Windows-Standard.</summary>
        public int FontSize = 0;
        /// <summary>Grösse des Tray-Symbols in Pixel, 0 = Windows-Standard. Grösser lohnt sich, wenn die Tray-Symbole
        /// z.B. mit Windhawk vergrössert werden: dann bleibt das Symbol scharf.</summary>
        public int TrayIconSize = 0;
        /// <summary>Vergrösserung aller Dialogfenster (Schrift, Abstände, Knöpfe): 1.0 = normal, 1.5 = 150 %.</summary>
        public float DialogScale = 1.0f;
        /// <summary>Beim Start still auf eine neue Version prüfen (Standard aus).</summary>
        public bool UpdateOnStart = false;
        /// <summary>Zuletzt gemeldete neue Version (damit jede nur einmal gemeldet wird).</summary>
        public string UpdateLastNotified = "";
        /// <summary>Stil des Tray-Symbols: "schlicht" (nur Zeichen) oder "kachel" (Zeichen auf farbiger Fläche).</summary>
        public string IconStyle = "schlicht";

        public bool TileStyle { get { return string.Equals(IconStyle, "kachel", StringComparison.OrdinalIgnoreCase); } }
        /// <summary>Ausführliche Einträge in der Log-Datei (nur von Hand in der INI: Debug=1).</summary>
        public bool Debug = false;
        /// <summary>Position und Grösse des Einstellungsfensters (0 = noch nie geöffnet bzw. automatisch).</summary>
        public int WinX = 0, WinY = 0, WinWidth = 0, WinHeight = 0;

        /// <summary>INI-Pfad so wie eingegeben (darf %Umgebungsvariablen% oder relativ zur EXE sein).</summary>
        public string IniPathEntered = "AudioSwitch.ini";

        public static string ExeDir
        {
            get { return Path.GetDirectoryName(Application.ExecutablePath); }
        }

        /// <summary>Die INI direkt neben der EXE. Enthält entweder alle Einstellungen oder nur den Verweis auf den Speicherort.</summary>
        public static string LocalIniPath
        {
            get { return Path.Combine(ExeDir, "AudioSwitch.ini"); }
        }

        public static string ResolvePath(string entered)
        {
            if (string.IsNullOrWhiteSpace(entered)) return LocalIniPath;
            string p = Environment.ExpandEnvironmentVariables(entered.Trim().Trim('"'));
            if (!Path.IsPathRooted(p)) p = Path.Combine(ExeDir, p);
            return Path.GetFullPath(p);
        }

        public static bool SamePath(string a, string b)
        {
            return string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'),
                StringComparison.OrdinalIgnoreCase);
        }

        public string IniPathResolved
        {
            get { return ResolvePath(IniPathEntered); }
        }

        /// <summary>"1.5" oder "1,5" → 1.5; ausserhalb 1.0–3.0 wird begrenzt, Unlesbares = 1.0.</summary>
        public static float ParseScale(string text)
        {
            float f;
            string t = (text ?? "").Trim().Replace(',', '.');
            if (!float.TryParse(t, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out f)) f = 1.0f;
            return Math.Max(1.0f, Math.Min(3.0f, f));
        }

        /// <summary>Schrift für Dialogfenster: Schriftgrösse × Dialoggrösse.</summary>
        public System.Drawing.Font DialogFont()
        {
            System.Drawing.Font f = UiFont();
            if (Math.Abs(DialogScale - 1.0f) < 0.01f) return f;
            return new System.Drawing.Font(f.FontFamily, f.SizeInPoints * DialogScale);
        }

        /// <summary>Schrift für Fenster und Menü gemäss Einstellung.</summary>
        public System.Drawing.Font UiFont()
        {
            System.Drawing.Font baseFont = System.Drawing.SystemFonts.MessageBoxFont;
            if (FontSize <= 0) return baseFont;
            return new System.Drawing.Font(baseFont.FontFamily, FontSize);
        }

        public Settings Clone()
        {
            Settings s = (Settings)MemberwiseClone();
            s.Profiles = new List<Profile>();
            foreach (Profile p in Profiles) s.Profiles.Add(p.Clone());
            return s;
        }

        public static Settings Load()
        {
            Settings s = new Settings();
            IniFile local = IniFile.Load(LocalIniPath);
            string entered = local.Get("Speicherort", "Pfad", "");
            if (entered.Length > 0 && !SamePath(ResolvePath(entered), LocalIniPath))
                s.IniPathEntered = entered;
            else
                s.IniPathEntered = "AudioSwitch.ini";

            IniFile ini = SamePath(s.IniPathResolved, LocalIniPath) ? local : IniFile.Load(s.IniPathResolved);
            ReadValues(ini, s);
            return s;
        }

        /// <summary>Liest eine INI-Datei (z.B. aus einer Sicherung). Der Speicherort der Einstellungen wird nicht verändert.</summary>
        public static Settings LoadFromFile(string path, string iniPathEntered)
        {
            Settings s = new Settings();
            s.IniPathEntered = iniPathEntered;
            ReadValues(IniFile.Load(path), s);
            return s;
        }

        private static void ReadValues(IniFile ini, Settings s)
        {

            s.Language = ini.Get("Allgemein", "Sprache", s.Language);
            s.FontSize = Math.Max(0, Math.Min(40, ini.GetInt("Allgemein", "Schriftgroesse", s.FontSize)));
            s.Debug = ini.GetBool("Allgemein", "Debug", s.Debug);
            s.TrayIconSize = Math.Max(0, Math.Min(256, ini.GetInt("Allgemein", "Symbolgroesse", s.TrayIconSize)));
            s.IconStyle = ini.Get("Allgemein", "Symbolstil", s.IconStyle);
            s.DialogScale = ParseScale(ini.Get("Allgemein", "Dialoggroesse", "1.0"));
            s.UpdateOnStart = ini.GetBool("Update", "BeimStart", s.UpdateOnStart);
            s.UpdateLastNotified = ini.Get("Update", "ZuletztGemeldet", "");
            s.WinX = ini.GetInt("Fenster", "X", 0);
            s.WinY = ini.GetInt("Fenster", "Y", 0);
            s.WinWidth = Math.Max(0, ini.GetInt("Fenster", "Breite", 0));
            s.WinHeight = Math.Max(0, ini.GetInt("Fenster", "Hoehe", 0));
            s.SetCommunications = ini.GetBool("Verhalten", "AuchKommunikation", s.SetCommunications);
            s.ShowPopup = ini.GetBool("Verhalten", "Meldung", s.ShowPopup);
            s.LeftClick = ini.Get("Verhalten", "Linksklick", s.LeftClick);
            s.NextHotkey = ini.Get("Verhalten", "TasteNaechstes", s.NextHotkey);
            s.WarnMuted = ini.GetBool("Verhalten", "WarnungStumm", s.WarnMuted);
            s.BackupDir = ini.Get("Sicherung", "Ordner", s.BackupDir);
            s.ManageApo = ini.GetBool("EqualizerAPO", "Verwalten", s.ManageApo);
            s.ApoConfigDir = ini.Get("EqualizerAPO", "ConfigOrdner", s.ApoConfigDir);

            int count = Math.Max(0, Math.Min(50, ini.GetInt("Geraete", "Anzahl", 0)));
            for (int i = 1; i <= count; i++)
            {
                string sec = "Geraet" + i;
                Profile p = new Profile();
                p.Name = ini.Get(sec, "Name", "");
                p.DeviceId = ini.Get(sec, "GeraeteId", "");
                p.DeviceName = ini.Get(sec, "GeraeteName", "");
                p.Hotkey = ini.Get(sec, "Taste", "");
                p.Symbol = ini.Get(sec, "Symbol", p.Symbol);
                p.UseEq = ini.GetBool(sec, "Equalizer", p.UseEq);
                p.EqFile = ini.Get(sec, "EqDatei", "");
                p.Color = ini.Get(sec, "Farbe", "");
                if (p.Name.Length > 0 || p.DeviceId.Length > 0) s.Profiles.Add(p);
            }
        }

        public void Save()
        {
            string target = IniPathResolved;
            IniFile ini = new IniFile();
            ini.Set("Allgemein", "Sprache", Language);
            ini.Set("Allgemein", "Schriftgroesse", FontSize.ToString());
            ini.Set("Allgemein", "Debug", Debug ? "1" : "0");
            ini.Set("Allgemein", "Symbolgroesse", TrayIconSize.ToString());
            ini.Set("Allgemein", "Symbolstil", IconStyle);
            ini.Set("Allgemein", "Dialoggroesse", DialogScale.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture));
            ini.Set("Update", "BeimStart", UpdateOnStart ? "1" : "0");
            ini.Set("Update", "ZuletztGemeldet", UpdateLastNotified);
            ini.Set("Fenster", "X", WinX.ToString());
            ini.Set("Fenster", "Y", WinY.ToString());
            ini.Set("Fenster", "Breite", WinWidth.ToString());
            ini.Set("Fenster", "Hoehe", WinHeight.ToString());
            ini.Set("Verhalten", "AuchKommunikation", SetCommunications ? "1" : "0");
            ini.Set("Verhalten", "Meldung", ShowPopup ? "1" : "0");
            ini.Set("Verhalten", "Linksklick", LeftClick);
            ini.Set("Verhalten", "TasteNaechstes", NextHotkey);
            ini.Set("Verhalten", "WarnungStumm", WarnMuted ? "1" : "0");
            ini.Set("Sicherung", "Ordner", BackupDir);
            ini.Set("EqualizerAPO", "Verwalten", ManageApo ? "1" : "0");
            ini.Set("EqualizerAPO", "ConfigOrdner", ApoConfigDir);
            ini.Set("Geraete", "Anzahl", Profiles.Count.ToString());
            for (int i = 0; i < Profiles.Count; i++)
            {
                Profile p = Profiles[i];
                string sec = "Geraet" + (i + 1);
                ini.Set(sec, "Name", p.Name);
                ini.Set(sec, "GeraeteId", p.DeviceId);
                ini.Set(sec, "GeraeteName", p.DeviceName);
                ini.Set(sec, "Taste", p.Hotkey);
                ini.Set(sec, "Symbol", p.Symbol);
                ini.Set(sec, "Equalizer", p.UseEq ? "1" : "0");
                ini.Set(sec, "EqDatei", p.EqFile);
                ini.Set(sec, "Farbe", p.Color);
            }
            ini.Save(target, Lang.T("IniHeader", "AudioSwitch-Einstellungen. Am besten über das Einstellungsfenster ändern.\nTaste: z.B. Ctrl+Alt+K, Win+Shift+F9. GeraeteId ist die Windows-ID des Ausgabegeräts.\nDebug=1: ausführliche Einträge in AudioSwitch.log."));

            if (!SamePath(target, LocalIniPath))
            {
                IniFile loc = new IniFile();
                loc.Set("Speicherort", "Pfad", IniPathEntered);
                loc.Save(LocalIniPath, Lang.T("IniRefHeader", "Verweis auf die eigentliche Einstellungsdatei von AudioSwitch."));
            }
        }
    }
}
