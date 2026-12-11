using System;
using System.Collections.Generic;
using System.IO;

namespace AudioSwitch
{
    /// <summary>
    /// Alle angezeigten Texte kommen aus Languages\&lt;sprache&gt;.ini, Abschnitt [Texte].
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

        public static void Load(string name)
        {
            texts = new IniFile();
            if (string.IsNullOrEmpty(name)) return;
            string path = Path.Combine(LanguagesDir, name + ".ini");
            try { if (File.Exists(path)) texts = IniFile.Load(path); }
            catch { }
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
            try
            {
                if (Directory.Exists(LanguagesDir))
                {
                    foreach (string f in Directory.GetFiles(LanguagesDir, "*.ini"))
                    {
                        string id = Path.GetFileNameWithoutExtension(f);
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
