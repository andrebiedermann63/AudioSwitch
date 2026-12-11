using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>Ergebnis einer Update-Prüfung.</summary>
    public class UpdateResult
    {
        /// <summary>True, wenn GitHub geantwortet hat.</summary>
        public bool Ok;
        /// <summary>Neueste veröffentlichte Version (Zahl aus dem Tag "vNN"), 0 wenn unbekannt.</summary>
        public int Latest;
        public string Tag = "";
        public string Notes = "";
        public string Url = "";
        public string Error = "";

        public bool IsNewer
        {
            get { return Ok && Latest > UpdateCheck.CurrentVersion; }
        }
    }

    /// <summary>
    /// Fragt über die GitHub-API die neueste Veröffentlichung ab (Tag im Format vNN) und vergleicht sie mit der eigenen
    /// Version. Lädt nie etwas herunter; es wird höchstens die Release-Seite im Browser geöffnet.
    /// </summary>
    public static class UpdateCheck
    {
        private const int TimeoutMs = 10000;

        public static int CurrentVersion
        {
            get
            {
                int v;
                return int.TryParse(AppInfo.Version, out v) ? v : 0;
            }
        }

        public static string ApiUrl
        {
            get
            {
                // https://github.com/<Besitzer>/<Repo> → https://api.github.com/repos/<Besitzer>/<Repo>/releases/latest
                string path = AppInfo.GitHubUrl.Replace("https://github.com/", "").Trim('/');
                return "https://api.github.com/repos/" + path + "/releases/latest";
            }
        }

        public static string ReleasesUrl
        {
            get { return AppInfo.GitHubUrl.TrimEnd('/') + "/releases"; }
        }

        /// <summary>Prüft im Hintergrund und ruft "done" danach auf dem UI-Thread auf.</summary>
        public static void CheckAsync(SynchronizationContext ui, Action<UpdateResult> done)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                UpdateResult r = Check();
                if (ui != null) ui.Post(delegate { done(r); }, null);
                else done(r);
            });
        }

        /// <summary>Prüfung (blockiert bis zu 10 s – nur im Hintergrund aufrufen).</summary>
        public static UpdateResult Check()
        {
            UpdateResult r = new UpdateResult();
            try
            {
                // GitHub verlangt TLS 1.2; ältere .NET-Voreinstellungen haben es nicht immer eingeschaltet
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(ApiUrl);
                req.UserAgent = "AudioSwitch/" + AppInfo.Version;
                req.Accept = "application/vnd.github+json";
                req.Timeout = TimeoutMs;
                req.ReadWriteTimeout = TimeoutMs;
                string json;
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8))
                    json = sr.ReadToEnd();

                Dictionary<string, object> d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                r.Tag = Str(d, "tag_name");
                r.Notes = Str(d, "body");
                r.Url = Str(d, "html_url");
                if (r.Url.Length == 0) r.Url = ReleasesUrl;
                string digits = r.Tag.TrimStart('v', 'V').Trim();
                int v;
                if (!int.TryParse(digits, out v)) throw new FormatException("Unbekanntes Tag-Format: " + r.Tag);
                r.Latest = v;
                r.Ok = true;
                Log.Debug("Update-Prüfung: neueste Version " + v + ", eigene " + CurrentVersion);
            }
            catch (WebException ex)
            {
                HttpWebResponse resp = ex.Response as HttpWebResponse;
                r.Error = resp != null ? ((int)resp.StatusCode + " " + resp.StatusDescription) : ex.Message;
                Log.Warn("Update-Prüfung: GitHub nicht erreichbar (" + r.Error + ")");
            }
            catch (Exception ex)
            {
                r.Error = ex.Message;
                Log.Error("Update-Prüfung", ex);
            }
            return r;
        }

        private static string Str(Dictionary<string, object> d, string key)
        {
            object o;
            return d != null && d.TryGetValue(key, out o) && o != null ? o.ToString() : "";
        }

        public static void OpenPage(string url)
        {
            try { Process.Start(string.IsNullOrEmpty(url) ? ReleasesUrl : url); }
            catch (Exception ex) { Log.Error("Release-Seite öffnen", ex); }
        }
    }

    /// <summary>Kleines Fenster mit dem Ergebnis der Update-Prüfung.</summary>
    public class UpdateForm : Form
    {
        public UpdateForm(UpdateResult r, Font font)
        {
            Text = Lang.T("UpdateTitle", "AudioSwitch – Nach neuer Version suchen");
            Font = font;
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

            FlowLayoutPanel main = new FlowLayoutPanel();
            main.FlowDirection = FlowDirection.TopDown;
            main.AutoSize = true;
            main.WrapContents = false;
            Controls.Add(main);

            Label head = new Label();
            head.AutoSize = true;
            head.MaximumSize = new Size((int)(480 * scale), 0);
            head.Font = new Font(Font.FontFamily, Font.Size * 1.15f, FontStyle.Bold);
            head.Margin = new Padding(0, 0, 0, (int)(8 * scale));
            main.Controls.Add(head);

            Label info = new Label();
            info.AutoSize = true;
            info.MaximumSize = new Size((int)(480 * scale), 0);
            info.Margin = new Padding(0, 0, 0, (int)(8 * scale));
            main.Controls.Add(info);

            if (!r.Ok)
            {
                head.Text = Lang.T("UpdateUnreachable", "GitHub ist nicht erreichbar");
                info.Text = Lang.F("UpdateUnreachableText", "Die neueste Version konnte nicht abgefragt werden ({0}). Prüfe die Internetverbindung oder schau später nochmals nach.", r.Error);
            }
            else if (r.IsNewer)
            {
                head.Text = Lang.F("UpdateAvailable", "Version {0} ist verfügbar", r.Latest.ToString("00"));
                info.Text = Lang.F("UpdateAvailableText", "Du hast Version {0}. Lade die neue Version auf der Release-Seite herunter und entpacke sie über den bisherigen Ordner; deine Einstellungen bleiben erhalten.", AppInfo.Version);
                if (r.Notes.Trim().Length > 0)
                {
                    TextBox notes = new TextBox();
                    notes.Multiline = true;
                    notes.ReadOnly = true;
                    notes.ScrollBars = ScrollBars.Vertical;
                    notes.Text = r.Notes.Replace("\r\n", "\n").Replace("\n", "\r\n");
                    notes.Size = new Size((int)(480 * scale), (int)(180 * scale));
                    notes.Margin = new Padding(0, 0, 0, (int)(8 * scale));
                    main.Controls.Add(notes);
                }
            }
            else
            {
                head.Text = Lang.T("UpdateNewest", "Du hast die neueste Version");
                info.Text = Lang.F("UpdateNewestText", "AudioSwitch {0} ist aktuell.", AppInfo.Version);
            }

            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.AutoSize = true;
            buttons.WrapContents = false;
            buttons.Margin = new Padding(0, (int)(6 * scale), 0, 0);
            if (r.IsNewer)
            {
                Button page = new Button();
                page.Text = Lang.T("UpdateOpenPage", "Download-Seite öffnen");
                page.AutoSize = true;
                string url = r.Url;
                page.Click += delegate { UpdateCheck.OpenPage(url); Close(); };
                buttons.Controls.Add(page);
                AcceptButton = page;
            }
            Button close = new Button();
            close.Text = Lang.T("Close", "Schliessen");
            close.AutoSize = true;
            close.DialogResult = DialogResult.OK;
            buttons.Controls.Add(close);
            main.Controls.Add(buttons);
            CancelButton = close;
            if (AcceptButton == null) AcceptButton = close;
            FormUtil.FitTitle(this);
        }
    }
}
