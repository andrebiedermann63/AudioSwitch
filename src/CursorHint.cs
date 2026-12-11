using System;
using System.Drawing;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>
    /// Kurzer Hinweis beim Mauszeiger (z.B. «Kopfhörer» nach dem Umschalten). Verschwindet nach etwa 1,5 s von selbst,
    /// nimmt keinen Fokus und erscheint nicht in der Taskleiste.
    /// </summary>
    public class CursorHint : Form
    {
        private const int WS_EX_TOPMOST = 0x00000008;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        private static CursorHint current;
        private readonly Timer timer;

        /// <summary>Zeigt den Hinweis beim Mauszeiger; ein noch sichtbarer Hinweis wird ersetzt.</summary>
        public static void Popup(string text, Font font)
        {
            try
            {
                if (current != null && !current.IsDisposed) current.Close();
                current = new CursorHint(text, font);
                current.Show();
            }
            catch (Exception ex)
            {
                Log.Debug("Hinweis beim Mauszeiger: " + ex.Message);
            }
        }

        private CursorHint(string text, Font font)
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            BackColor = SystemColors.Info;
            Font = font;
            float scale = Math.Max(1f, Font.Height / 16f);
            Padding = new Padding((int)(10 * scale), (int)(6 * scale), (int)(10 * scale), (int)(6 * scale));

            Label l = new Label();
            l.Text = text;
            l.AutoSize = true;
            l.ForeColor = SystemColors.InfoText;
            l.Margin = new Padding(0);
            Controls.Add(l);

            // Position: rechts unterhalb des Mauszeigers, innerhalb des Bildschirms
            Size sz = GetPreferredSize(Size.Empty);
            Point p = Cursor.Position;
            Rectangle work = Screen.FromPoint(p).WorkingArea;
            int x = p.X + (int)(16 * scale);
            int y = p.Y + (int)(20 * scale);
            if (x + sz.Width > work.Right) x = p.X - sz.Width - (int)(8 * scale);
            if (y + sz.Height > work.Bottom) y = p.Y - sz.Height - (int)(8 * scale);
            Location = new Point(Math.Max(work.Left, x), Math.Max(work.Top, y));

            timer = new Timer();
            timer.Interval = 1500;
            timer.Tick += delegate { timer.Stop(); Close(); };
            timer.Start();
        }

        protected override bool ShowWithoutActivation
        {
            get { return true; }
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOPMOST | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            using (Pen p = new Pen(SystemColors.ControlDark))
                e.Graphics.DrawRectangle(p, 0, 0, Width - 1, Height - 1);
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            timer.Stop();
            timer.Dispose();
            if (current == this) current = null;
            base.OnFormClosed(e);
        }
    }
}
