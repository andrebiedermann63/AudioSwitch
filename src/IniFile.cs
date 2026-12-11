using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>Einfache INI-Datei (UTF-8), Abschnitte und Schlüssel ohne Gross-/Kleinschreibung.</summary>
    public class IniFile
    {
        private readonly Dictionary<string, Dictionary<string, string>> data =
            new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> sectionOrder = new List<string>();

        public static IniFile Load(string path)
        {
            IniFile ini = new IniFile();
            if (!File.Exists(path)) return ini;
            string section = "";
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#")) continue;
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    section = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                ini.Set(section, line.Substring(0, eq).Trim(), line.Substring(eq + 1).Trim());
            }
            return ini;
        }

        public string Get(string section, string key, string def)
        {
            Dictionary<string, string> sec;
            string val;
            if (data.TryGetValue(section, out sec) && sec.TryGetValue(key, out val)) return val;
            return def;
        }

        public int GetInt(string section, string key, int def)
        {
            int v;
            return int.TryParse(Get(section, key, ""), out v) ? v : def;
        }

        public bool GetBool(string section, string key, bool def)
        {
            string v = Get(section, key, "").ToLowerInvariant();
            if (v == "1" || v == "true" || v == "ja" || v == "yes") return true;
            if (v == "0" || v == "false" || v == "nein" || v == "no") return false;
            return def;
        }

        public void Set(string section, string key, string value)
        {
            Dictionary<string, string> sec;
            if (!data.TryGetValue(section, out sec))
            {
                sec = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                data[section] = sec;
                sectionOrder.Add(section);
            }
            sec[key] = value ?? "";
        }

        public bool HasSection(string section)
        {
            return data.ContainsKey(section);
        }

        /// <summary>Schlüssel eines Abschnitts in der Reihenfolge der Datei.</summary>
        public List<string> Keys(string section)
        {
            Dictionary<string, string> sec;
            return data.TryGetValue(section, out sec) ? new List<string>(sec.Keys) : new List<string>();
        }

        public void Save(string path, string headerComment)
        {
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(path, ToText(headerComment), new UTF8Encoding(true));
        }

        /// <summary>Inhalt der Datei als Text (so wie Save ihn schreibt).</summary>
        public string ToText(string headerComment)
        {
            StringBuilder sb = new StringBuilder();
            if (!string.IsNullOrEmpty(headerComment))
            {
                foreach (string l in headerComment.Split('\n')) sb.AppendLine("; " + l.TrimEnd('\r'));
                sb.AppendLine();
            }
            foreach (string s in sectionOrder)
            {
                sb.AppendLine("[" + s + "]");
                foreach (KeyValuePair<string, string> kv in data[s]) sb.AppendLine(kv.Key + "=" + kv.Value);
                sb.AppendLine();
            }
            return sb.ToString();
        }
    }

}
