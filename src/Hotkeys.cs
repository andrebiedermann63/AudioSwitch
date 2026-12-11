using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AudioSwitch
{
    /// <summary>
    /// Eine Tastenkombination. In der INI steht sie sprachneutral, z.B. "Ctrl+Alt+K" oder "Win+Shift+F9".
    /// </summary>
    public class Hotkey
    {
        public bool Ctrl, Alt, Shift, Win;
        public Keys Key = Keys.None;

        public bool IsEmpty { get { return Key == Keys.None; } }

        public static Hotkey Parse(string text)
        {
            Hotkey h = new Hotkey();
            if (string.IsNullOrWhiteSpace(text)) return h;
            foreach (string raw in text.Split('+'))
            {
                string p = raw.Trim();
                if (p.Length == 0) continue;
                string low = p.ToLowerInvariant();
                if (low == "ctrl" || low == "strg" || low == "control") h.Ctrl = true;
                else if (low == "alt") h.Alt = true;
                else if (low == "shift" || low == "umschalt") h.Shift = true;
                else if (low == "win") h.Win = true;
                else
                {
                    Keys k;
                    if (Enum.TryParse<Keys>(p, true, out k)) h.Key = k;
                }
            }
            return h;
        }

        /// <summary>Sprachneutrale Form für die INI.</summary>
        public string ToIni()
        {
            if (IsEmpty) return "";
            List<string> parts = new List<string>();
            if (Ctrl) parts.Add("Ctrl");
            if (Alt) parts.Add("Alt");
            if (Shift) parts.Add("Shift");
            if (Win) parts.Add("Win");
            parts.Add(Key.ToString());
            return string.Join("+", parts.ToArray());
        }

        /// <summary>Anzeige im Fenster und im Menü, z.B. "Strg+Alt+K".</summary>
        public string ToDisplay()
        {
            if (IsEmpty) return "";
            List<string> parts = new List<string>();
            if (Ctrl) parts.Add(Lang.T("KeyCtrl", "Strg"));
            if (Alt) parts.Add("Alt");
            if (Shift) parts.Add(Lang.T("KeyShift", "Umschalt"));
            if (Win) parts.Add("Win");
            parts.Add(KeyName(Key));
            return string.Join("+", parts.ToArray());
        }

        public static string KeyName(Keys k)
        {
            if (k >= Keys.D0 && k <= Keys.D9) return ((char)('0' + (k - Keys.D0))).ToString();
            if (k >= Keys.NumPad0 && k <= Keys.NumPad9) return "Num " + (k - Keys.NumPad0);
            switch (k)
            {
                case Keys.Multiply: return "Num *";
                case Keys.Add: return "Num +";
                case Keys.Subtract: return "Num -";
                case Keys.Divide: return "Num /";
                case Keys.Decimal: return "Num ,";
                case Keys.PageUp: return Lang.T("KeyPageUp", "Bild↑");
                case Keys.PageDown: return Lang.T("KeyPageDown", "Bild↓");
                case Keys.Insert: return Lang.T("KeyInsert", "Einfg");
                case Keys.Delete: return Lang.T("KeyDelete", "Entf");
                case Keys.Home: return Lang.T("KeyHome", "Pos1");
                case Keys.End: return Lang.T("KeyEnd", "Ende");
                case Keys.Space: return Lang.T("KeySpace", "Leertaste");
                case Keys.Up: return "↑";
                case Keys.Down: return "↓";
                case Keys.Left: return "←";
                case Keys.Right: return "→";
            }
            return k.ToString();
        }

        public int Modifiers
        {
            get
            {
                int m = 0;
                if (Alt) m |= 0x1;
                if (Ctrl) m |= 0x2;
                if (Shift) m |= 0x4;
                if (Win) m |= 0x8;
                return m;
            }
        }

        public bool SameAs(Hotkey o)
        {
            return o != null && !IsEmpty && Key == o.Key && Modifiers == o.Modifiers;
        }
    }

    /// <summary>Registriert systemweite Tastenkombinationen (RegisterHotKey) und meldet, wenn eine gedrückt wird.</summary>
    public class HotkeyManager : NativeWindow, IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const int MOD_NOREPEAT = 0x4000;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly List<int> ids = new List<int>();

        /// <summary>Wird mit der Nummer aufgerufen, die bei Register angegeben wurde.</summary>
        public event Action<int> Pressed;

        public HotkeyManager()
        {
            CreateHandle(new CreateParams());
        }

        /// <summary>False, wenn die Kombination schon von einem anderen Programm belegt ist.</summary>
        public bool Register(int id, Hotkey h)
        {
            if (h == null || h.IsEmpty) return true;
            if (!RegisterHotKey(Handle, id + 1, h.Modifiers | MOD_NOREPEAT, (int)h.Key)) return false;
            ids.Add(id + 1);
            return true;
        }

        public void UnregisterAll()
        {
            foreach (int id in ids) UnregisterHotKey(Handle, id);
            ids.Clear();
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                Action<int> p = Pressed;
                if (p != null) p(m.WParam.ToInt32() - 1);
                return;
            }
            base.WndProc(ref m);
        }

        public void Dispose()
        {
            UnregisterAll();
            DestroyHandle();
        }
    }

    /// <summary>
    /// Eingabefeld, das eine Tastenkombination aufnimmt: einfach die gewünschten Tasten drücken.
    /// Rücktaste oder Entf ohne Zusatztaste löscht die Kombination.
    /// </summary>
    public class HotkeyBox : TextBox
    {
        private Hotkey current = new Hotkey();
        // Win-Taste selbst mitzählen (kein Abfragen des Tastaturzustands: das sieht für Virenscanner nach Keylogger aus)
        private bool winHeld;

        public event EventHandler HotkeyChanged;

        public HotkeyBox()
        {
            ShortcutsEnabled = false;
            ReadOnly = true;
            BackColor = System.Drawing.SystemColors.Window;
            Cursor = Cursors.Hand;
        }

        public Hotkey Value
        {
            get { return current; }
            set
            {
                current = value ?? new Hotkey();
                ShowValue();
            }
        }

        private void ShowValue()
        {
            Text = current.IsEmpty ? Lang.T("HotkeyNone", "(keine – hier klicken und Tasten drücken)") : current.ToDisplay();
        }

        protected override bool IsInputKey(Keys keyData)
        {
            return true; // auch Pfeiltasten, Enter usw. selbst behandeln
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Tastendrücke nicht an das Fenster weitergeben (ausser Tab, Esc und Enter ohne Zusatztaste), solange das Feld den Fokus hat
            Keys key = keyData & Keys.KeyCode;
            if ((key == Keys.Tab || key == Keys.Escape || key == Keys.Enter) && (keyData & Keys.Modifiers) == Keys.None)
                return base.ProcessCmdKey(ref msg, keyData);
            OnKeyDown(new KeyEventArgs(keyData));
            return true;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            e.Handled = true;
            e.SuppressKeyPress = true;
            Keys key = e.KeyCode;
            if (key == Keys.LWin || key == Keys.RWin) winHeld = true;
            bool win = winHeld;

            if (key == Keys.ControlKey || key == Keys.Menu || key == Keys.ShiftKey || key == Keys.LWin || key == Keys.RWin)
            {
                // nur Zusatztasten gedrückt: Zwischenstand anzeigen
                string partial = "";
                if (e.Control) partial += Lang.T("KeyCtrl", "Strg") + "+";
                if (e.Alt) partial += "Alt+";
                if (e.Shift) partial += Lang.T("KeyShift", "Umschalt") + "+";
                if (win) partial += "Win+";
                Text = partial + "…";
                return;
            }

            if ((key == Keys.Back || key == Keys.Delete) && !e.Control && !e.Alt && !e.Shift && !win)
            {
                current = new Hotkey();
                ShowValue();
                if (HotkeyChanged != null) HotkeyChanged(this, EventArgs.Empty);
                return;
            }

            Hotkey h = new Hotkey();
            h.Ctrl = e.Control;
            h.Alt = e.Alt;
            h.Shift = e.Shift;
            h.Win = win;
            h.Key = key;
            current = h;
            ShowValue();
            if (HotkeyChanged != null) HotkeyChanged(this, EventArgs.Empty);
        }

        protected override void OnKeyUp(KeyEventArgs e)
        {
            e.Handled = true;
            if (e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin) winHeld = false;
            ShowValue();
        }

        protected override void OnKeyPress(KeyPressEventArgs e)
        {
            e.Handled = true;
        }

        protected override void OnLostFocus(EventArgs e)
        {
            base.OnLostFocus(e);
            winHeld = false;
            ShowValue();
        }
    }
}
