using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using Microsoft.Win32;

namespace AudioSwitch
{
    /// <summary>
    /// Zusammenarbeit mit Equalizer APO.
    /// AudioSwitch schreibt am Ende der config.txt einen eigenen, markierten Block:
    ///
    ///   # >>> AudioSwitch ...
    ///   Device: {guid-kopfhoerer}
    ///   Include: AudioSwitch\Kopfhoerer.txt
    ///   Device: {guid-lautsprecher}
    ///   Include: AudioSwitch\Lautsprecher.txt
    ///   Device: all
    ///   # &lt;&lt;&lt; AudioSwitch
    ///
    /// Alles ausserhalb dieses Blocks bleibt unverändert. Die EQ-Dateien selbst werden nur angelegt,
    /// wenn sie fehlen, und nie überschrieben.
    /// </summary>
    public static class EqApo
    {
        private const string BlockStart = "# >>> AudioSwitch (automatisch geschrieben, bitte nicht von Hand ändern)";
        private const string BlockEnd = "# <<< AudioSwitch";

        /// <summary>Installationsordner von Equalizer APO laut Registry, oder null.</summary>
        public static string InstallDir()
        {
            string v = ReadReg("InstallPath");
            if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return v;
            string pf = Environment.GetEnvironmentVariable("ProgramW6432");
            if (string.IsNullOrEmpty(pf)) pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string guess = Path.Combine(pf, "EqualizerAPO");
            return Directory.Exists(guess) ? guess : null;
        }

        /// <summary>config-Ordner: Einstellung, sonst Registry, sonst Standardort. null, wenn nichts gefunden.</summary>
        public static string ConfigDir(Settings s)
        {
            if (s != null && !string.IsNullOrWhiteSpace(s.ApoConfigDir))
            {
                string own = Environment.ExpandEnvironmentVariables(s.ApoConfigDir.Trim().Trim('"'));
                return Directory.Exists(own) ? own : null;
            }
            string v = ReadReg("ConfigPath");
            if (!string.IsNullOrEmpty(v) && Directory.Exists(v)) return v;
            string inst = InstallDir();
            if (inst != null)
            {
                string c = Path.Combine(inst, "config");
                if (Directory.Exists(c)) return c;
            }
            return null;
        }

        private static string ReadReg(string name)
        {
            foreach (RegistryView view in new RegistryView[] { RegistryView.Registry64, RegistryView.Registry32 })
            {
                try
                {
                    using (RegistryKey hklm = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, view))
                    using (RegistryKey k = hklm.OpenSubKey("SOFTWARE\\EqualizerAPO"))
                    {
                        if (k == null) continue;
                        string v = k.GetValue(name) as string;
                        if (!string.IsNullOrEmpty(v)) return v;
                    }
                }
                catch { }
            }
            return null;
        }

        /// <summary>Voller Pfad einer EQ-Datei (relativ zum config-Ordner oder absolut).</summary>
        public static string EqPath(string configDir, Profile p)
        {
            string f = Environment.ExpandEnvironmentVariables(p.EqFileEffective);
            if (Path.IsPathRooted(f)) return f;
            return Path.Combine(configDir, f);
        }

        /// <summary>Legt die EQ-Datei mit einem neutralen Equalizer an, falls sie fehlt.</summary>
        public static void EnsureEqFile(string configDir, Profile p)
        {
            string path = EqPath(configDir, p);
            if (File.Exists(path)) return;
            string dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("# " + Lang.F("EqTemplateTitle", "Equalizer für: {0}", p.Name));
            sb.AppendLine("# " + Lang.T("EqTemplateNote", "Von AudioSwitch angelegt. Wird nicht überschrieben – einfach im Equalizer-APO-Editor anpassen."));
            sb.AppendLine("Preamp: 0 dB");
            sb.AppendLine("GraphicEQ: 25 0; 40 0; 63 0; 100 0; 160 0; 250 0; 400 0; 630 0; 1000 0; 1600 0; 2500 0; 4000 0; 6300 0; 10000 0; 16000 0");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            Log.Info("EQ-Datei angelegt: " + path);
        }

        /// <summary>
        /// Schreibt den AudioSwitch-Block in die config.txt (oder entfernt ihn, wenn kein Gerät einen EQ hat).
        /// Wirft eine Ausnahme, wenn die Datei nicht geschrieben werden kann.
        /// </summary>
        public static void WriteConfig(Settings s)
        {
            string dir = ConfigDir(s);
            if (dir == null) throw new DirectoryNotFoundException(Lang.T("ApoNotFound", "Der config-Ordner von Equalizer APO wurde nicht gefunden."));

            List<string> block = new List<string>();
            List<string> seen = new List<string>();
            foreach (Profile p in s.Profiles)
            {
                if (!p.UseEq || string.IsNullOrEmpty(p.DeviceId)) continue;
                string key = p.DeviceId.ToLowerInvariant();
                if (seen.Contains(key)) continue; // dasselbe Gerät doppelt: nur der erste Eintrag zählt
                seen.Add(key);
                EnsureEqFile(dir, p);
                string inc = p.EqFileEffective;
                block.Add("# " + p.Name + " – " + p.DeviceName);
                block.Add("Device: " + AudioDevice.ApoGuid(p.DeviceId));
                block.Add("Include: " + inc);
            }

            string config = Path.Combine(dir, "config.txt");
            List<string> lines = new List<string>();
            bool hadBom = true;
            string oldText = null;
            if (File.Exists(config))
            {
                byte[] raw = File.ReadAllBytes(config);
                hadBom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
                oldText = hadBom ? Encoding.UTF8.GetString(raw, 3, raw.Length - 3) : DecodeNoBom(raw);
                lines.AddRange(oldText.Replace("\r\n", "\n").Split('\n'));
            }

            // alten Block entfernen
            List<string> outLines = new List<string>();
            bool inBlock = false;
            foreach (string l in lines)
            {
                if (l.TrimEnd() == BlockStart) { inBlock = true; continue; }
                if (inBlock && l.TrimEnd() == BlockEnd) { inBlock = false; continue; }
                if (!inBlock) outLines.Add(l);
            }
            while (outLines.Count > 0 && outLines[outLines.Count - 1].Trim().Length == 0) outLines.RemoveAt(outLines.Count - 1);

            if (block.Count > 0)
            {
                outLines.Add("");
                outLines.Add(BlockStart);
                outLines.AddRange(block);
                outLines.Add("Device: all");
                outLines.Add(BlockEnd);
            }

            string result = string.Join("\r\n", outLines.ToArray()) + "\r\n";
            // Nur schreiben, wenn sich etwas geändert hat (jedes Schreiben lädt den EQ neu)
            if (oldText != null && oldText.Replace("\r\n", "\n") == result.Replace("\r\n", "\n")) return;
            File.WriteAllText(config, result, new UTF8Encoding(hadBom));
            Log.Info("config.txt von Equalizer APO aktualisiert (" + seen.Count + " Gerät(e)): " + config);
        }

        /// <summary>Ohne BOM: gültiges UTF-8 als UTF-8 lesen, sonst als Windows-ANSI.</summary>
        private static string DecodeNoBom(byte[] raw)
        {
            try
            {
                return new UTF8Encoding(false, true).GetString(raw);
            }
            catch (DecoderFallbackException)
            {
                return Encoding.Default.GetString(raw);
            }
        }

        /// <summary>Öffnet eine EQ-Datei im Editor von Equalizer APO (sonst im Windows-Editor).</summary>
        public static void OpenEditor(string file)
        {
            string inst = InstallDir();
            string editor = inst == null ? null : Path.Combine(inst, "Editor.exe");
            if (editor != null && File.Exists(editor))
            {
                ProcessStartInfo psi = new ProcessStartInfo(editor, "\"" + file + "\"");
                psi.WorkingDirectory = inst;
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            else
            {
                Process.Start("notepad.exe", "\"" + file + "\"");
            }
        }

        /// <summary>Öffnet den Device Selector (früher Configurator) von Equalizer APO. False, wenn nicht gefunden.</summary>
        public static bool OpenDeviceSelector()
        {
            string inst = InstallDir();
            if (inst == null) return false;
            foreach (string name in new string[] { "DeviceSelector.exe", "Configurator.exe" })
            {
                string p = Path.Combine(inst, name);
                if (File.Exists(p))
                {
                    ProcessStartInfo psi = new ProcessStartInfo(p);
                    psi.WorkingDirectory = inst;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    return true;
                }
            }
            return false;
        }
    }
}
