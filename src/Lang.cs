using System;
using System.Collections.Generic;
using System.IO;

namespace AudioSwitch
{
    /// <summary>
    /// Alle angezeigten Texte kommen aus Languages\&lt;sprache&gt;.ini, Abschnitt [Texte].
    /// Die mitgelieferten Texte liegen in Languages\Default\ (werden bei jedem Update ersetzt). Beim Start gleicht
    /// SyncDefaults sie mit Languages\&lt;sprache&gt;.ini ab: neue und geänderte eingebaute Texte kommen an, selbst
    /// angepasste Texte bleiben. Dafür merkt sich die Datei im Abschnitt [Original] den eingebauten Text vom letzten Schreiben.
    /// Fehlt ein Schlüssel, wird der eingebaute deutsche Text verwendet.
    /// In den Texten steht \n für einen Zeilenumbruch, {0} {1} … für eingesetzte Werte.
    /// </summary>
    public static class Lang
    {
        private static IniFile texts = new IniFile();

        public static string LanguagesDir
        {
            get { return Path.Combine(Settings.ExeDir, "Languages"); }
        }

        public static string DefaultsDir
        {
            get { return Path.Combine(LanguagesDir, "Default"); }
        }

        public static void Load(string name)
        {
            texts = new IniFile();
            if (string.IsNullOrEmpty(name)) return;
            string path = Path.Combine(LanguagesDir, name + ".ini");
            if (!File.Exists(path)) path = Path.Combine(DefaultsDir, name + ".ini"); // falls nicht beschreibbar
            try { if (File.Exists(path)) texts = IniFile.Load(path); }
            catch { }
        }

        /// <summary>
        /// Bringt Languages\&lt;sprache&gt;.ini auf den Stand von Languages\Default\&lt;sprache&gt;.ini:
        /// fehlende Texte kommen dazu, geänderte eingebaute Texte werden übernommen, ausser der Text wurde von Hand
        /// angepasst (Text ≠ [Original]). Dateien ohne [Original] (aus älteren Versionen) gelten als nicht angepasst.
        /// Eigene Sprachen ohne Gegenstück in Default bleiben unberührt.
        /// </summary>
        public static void SyncDefaults()
        {
            try
            {
                if (!Directory.Exists(DefaultsDir)) return;
                foreach (string def in Directory.GetFiles(DefaultsDir, "*.ini"))
                {
                    string target = Path.Combine(LanguagesDir, Path.GetFileName(def));
                    try { SyncOne(def, target); }
                    catch (Exception ex) { Log.Error("Sprachdatei abgleichen: " + target, ex); }
                }
            }
            catch (Exception ex) { Log.Error("Sprachdateien abgleichen", ex); }
        }

        private static void SyncOne(string defPath, string target)
        {
            IniFile d = IniFile.Load(defPath);
            IniFile u = IniFile.Load(target);
            bool hasOriginal = u.HasSection("Original");
            IniFile r = new IniFile();
            r.Set("Info", "Name", d.Get("Info", "Name", Path.GetFileNameWithoutExtension(defPath)));
            int kept = 0;
            List<string> keys = d.Keys("Texte");
            foreach (string k in keys)
            {
                string builtIn = d.Get("Texte", k, "");
                string mine = u.Get("Texte", k, null);
                string orig = u.Get("Original", k, null);
                string text = builtIn;
                if (mine != null && hasOriginal && orig != null && mine != orig)
                {
                    text = mine; // von Hand angepasst: behalten
                    kept++;
                }
                r.Set("Texte", k, text);
            }
            foreach (string k in keys) r.Set("Original", k, d.Get("Texte", k, ""));

            // Kopfzeilen der Datei zweisprachig (die Sprachtabelle ist hier ja gerade erst im Aufbau)
            string header = "AudioSwitch – Sprachdatei / language file. Texte unter [Texte] dürfen angepasst werden und bleiben bei Updates erhalten. / Texts under [Texte] may be edited and are kept on updates.\n" +
                            "[Original] = eingebaute Texte zum Vergleich, bitte nicht ändern. / built-in texts for comparison, please do not edit.\n" +
                            "\\n = Zeilenumbruch / line break, {0} {1} = eingesetzte Werte / inserted values.";
            string newText = r.ToText(header);
            string oldText = File.Exists(target) ? File.ReadAllText(target, System.Text.Encoding.UTF8) : null;
            if (oldText != null && oldText.TrimStart('\uFEFF') == newText) return;
            r.Save(target, header);
            Log.Info("Sprachdatei nachgeführt: " + Path.GetFileName(target) + (kept > 0 ? " (" + kept + " eigene Texte behalten)" : ""));
        }

        public static string T(string key, string fallback)
        {
            string v = texts.Get("Texte", key, null);
            if (string.IsNullOrEmpty(v)) return fallback;
            return v.Replace("\\n", "\n");
        }

        public static string F(string key, string fallback, params object[] args)
        {
            string fmt = T(key, fallback);
            try { return string.Format(fmt, args); }
            catch (FormatException) { return string.Format(fallback, args); }
        }

        /// <summary>Verfügbare Sprachen: Dateiname ohne .ini → Anzeigename aus [Info] Name.</summary>
        public static List<KeyValuePair<string, string>> Available()
        {
            List<KeyValuePair<string, string>> list = new List<KeyValuePair<string, string>>();
            List<string> seen = new List<string>();
            try
            {
                List<string> files = new List<string>();
                if (Directory.Exists(LanguagesDir)) files.AddRange(Directory.GetFiles(LanguagesDir, "*.ini"));
                if (Directory.Exists(DefaultsDir)) files.AddRange(Directory.GetFiles(DefaultsDir, "*.ini"));
                {
                    foreach (string f in files)
                    {
                        string id = Path.GetFileNameWithoutExtension(f);
                        if (seen.Contains(id.ToLowerInvariant())) continue;
                        seen.Add(id.ToLowerInvariant());
                        string display = id;
                        try { display = IniFile.Load(f).Get("Info", "Name", id); } catch { }
                        list.Add(new KeyValuePair<string, string>(id, display));
                    }
                }
            }
            catch { }
            list.Sort(delegate(KeyValuePair<string, string> a, KeyValuePair<string, string> b)
            {
                return string.Compare(a.Value, b.Value, StringComparison.CurrentCultureIgnoreCase);
            });
            return list;
        }
    }
}
