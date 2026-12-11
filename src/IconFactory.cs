using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using Microsoft.Win32;

namespace AudioSwitch
{
    /// <summary>
    /// Zeichnet das Tray-Symbol aus der Windows-Symbolschrift (Segoe Fluent Icons bzw. Segoe MDL2 Assets).
    /// Stil "schlicht": Zeichen weiss auf dunkler, schwarz auf heller Taskleiste. Stil "Kachel": weisses Zeichen
    /// auf einer farbigen, abgerundeten Fläche (Farbe pro Gerät).
    /// </summary>
    public static class IconFactory
    {
        public static readonly string[] Symbols = { "Kopfhoerer", "Lautsprecher", "Headset", "Monitor", "Allgemein" };

        [DllImport("user32.dll")]
        private static extern bool DestroyIcon(IntPtr handle);

        private static string fontName;

        private static string FontName
        {
            get
            {
                if (fontName != null) return fontName;
                fontName = "";
                using (InstalledFontCollection fonts = new InstalledFontCollection())
                {
                    foreach (string wanted in new string[] { "Segoe Fluent Icons", "Segoe MDL2 Assets" })
                        foreach (FontFamily f in fonts.Families)
                            if (f.Name == wanted) { fontName = wanted; return fontName; }
                }
                return fontName;
            }
        }

        public static string Glyph(string symbol)
        {
            switch ((symbol ?? "").ToLowerInvariant())
            {
                case "kopfhoerer": return "\uE7F6";
                case "lautsprecher": return "\uE7F5";
                case "headset": return "\uE95B";
                case "monitor": return "\uE7F4";
                default: return "\uE767";
            }
        }

        public static string SymbolText(string symbol)
        {
            switch ((symbol ?? "").ToLowerInvariant())
            {
                case "kopfhoerer": return Lang.T("SymHeadphones", "Kopfhörer");
                case "lautsprecher": return Lang.T("SymSpeakers", "Lautsprecher");
                case "headset": return Lang.T("SymHeadset", "Headset");
                case "monitor": return Lang.T("SymMonitor", "Monitor / TV");
                default: return Lang.T("SymGeneral", "Allgemein");
            }
        }

        /// <summary>Errät das passende Symbol aus dem Gerätenamen.</summary>
        public static string Guess(string deviceName)
        {
            string n = (deviceName ?? "").ToLowerInvariant();
            if (n.Contains("headset") || n.Contains("hands-free") || n.Contains("freisprech")) return "Headset";
            if (n.Contains("kopfh") || n.Contains("headphone") || n.Contains("earphone") || n.Contains("airpods") || n.Contains("buds")) return "Kopfhoerer";
            if (n.Contains("hdmi") || n.Contains("monitor") || n.Contains("display") || n.Contains("tv") || n.Contains("nvidia")) return "Monitor";
            if (n.Contains("lautspr") || n.Contains("speaker") || n.Contains("realtek")) return "Lautsprecher";
            return "Allgemein";
        }

        private static bool LightTaskbar()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey("Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize"))
                {
                    if (k != null)
                    {
                        object v = k.GetValue("SystemUsesLightTheme");
                        if (v is int) return (int)v == 1;
                    }
                }
            }
            catch { }
            return false;
        }

        /// <summary>Standardfarbe der Kachel je Symbol.</summary>
        public static Color DefaultColor(string symbol)
        {
            switch ((symbol ?? "").ToLowerInvariant())
            {
                case "kopfhoerer": return Color.FromArgb(0x25, 0x63, 0xEB);   // blau
                case "lautsprecher": return Color.FromArgb(0x16, 0xA3, 0x4A); // grün
                case "headset": return Color.FromArgb(0x7C, 0x3A, 0xED);      // violett
                case "monitor": return Color.FromArgb(0xEA, 0x58, 0x0C);      // orange
                default: return Color.FromArgb(0x4B, 0x55, 0x63);             // grau
            }
        }

        /// <summary>Farbe aus der INI ("#RRGGBB"); leer oder ungültig = Standardfarbe des Symbols.</summary>
        public static Color TileColor(string hex, string symbol)
        {
            if (!string.IsNullOrEmpty(hex))
            {
                string h = hex.Trim().TrimStart('#');
                int v;
                if (h.Length == 6 && int.TryParse(h, System.Globalization.NumberStyles.HexNumber, null, out v))
                    return Color.FromArgb((v >> 16) & 0xFF, (v >> 8) & 0xFF, v & 0xFF);
            }
            return DefaultColor(symbol);
        }

        public static string ToHex(Color c)
        {
            return "#" + c.R.ToString("X2") + c.G.ToString("X2") + c.B.ToString("X2");
        }

        /// <summary>
        /// Zeichnet das Symbol. Das Zeichen wird vermessen und so gross gezeichnet, dass es die Fläche möglichst
        /// ausfüllt (schlicht: fast ganz, Kachel: rund zwei Drittel der Kachel).
        /// tile = farbige, abgerundete Kachel mit weissem Zeichen; sonst Zeichen allein (weiss/schwarz je nach Taskleiste).
        /// known = false: halb durchsichtig (Gerät steht nicht in der Liste).
        /// bold: Umriss zusätzlich nachziehen, damit dünne Linien bei grossen Symbolen nicht blass wirken.
        /// </summary>
        public static Bitmap Render(string symbol, int size, bool known, bool bold, bool tile, Color tileColor)
        {
            Color glyphColor = tile ? Color.White : (LightTaskbar() ? Color.Black : Color.White);
            int alpha = known ? 255 : 140;
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                if (tile)
                {
                    Color bg = known ? tileColor : Color.FromArgb(0x6B, 0x72, 0x80);
                    using (GraphicsPath r = RoundedRect(new RectangleF(0.5f, 0.5f, size - 1f, size - 1f), size * 0.22f))
                    using (Brush bb = new SolidBrush(Color.FromArgb(alpha, bg)))
                        g.FillPath(bb, r);
                }

                using (GraphicsPath p = GlyphPath(symbol))
                {
                    RectangleF bounds = p.GetBounds();
                    if (bounds.Width > 0 && bounds.Height > 0)
                    {
                        float box = size * (tile ? 0.64f : 0.94f);
                        float scale = box / Math.Max(bounds.Width, bounds.Height);
                        using (Matrix m = new Matrix())
                        {
                            m.Translate(-(bounds.X + bounds.Width / 2f), -(bounds.Y + bounds.Height / 2f), MatrixOrder.Append);
                            m.Scale(scale, scale, MatrixOrder.Append);
                            m.Translate(size / 2f, size / 2f, MatrixOrder.Append);
                            p.Transform(m);
                        }
                        using (Brush b = new SolidBrush(Color.FromArgb(tile ? 255 : alpha, glyphColor)))
                            g.FillPath(b, p);
                        if (bold)
                        {
                            using (Pen pen = new Pen(Color.FromArgb(tile ? 255 : alpha, glyphColor), Math.Max(1f, size / 36f)))
                            {
                                pen.LineJoin = LineJoin.Round;
                                g.DrawPath(pen, p);
                            }
                        }
                    }
                }
            }
            return bmp;
        }

        /// <summary>Umriss des Zeichens (Symbolschrift, sonst Anfangsbuchstabe), noch nicht skaliert.</summary>
        private static GraphicsPath GlyphPath(string symbol)
        {
            GraphicsPath p = new GraphicsPath();
            try
            {
                if (FontName.Length > 0)
                {
                    using (FontFamily ff = new FontFamily(FontName))
                        p.AddString(Glyph(symbol), ff, (int)FontStyle.Regular, 100f, new PointF(0, 0), StringFormat.GenericTypographic);
                }
                if (p.PointCount == 0)
                {
                    using (FontFamily ff = new FontFamily("Segoe UI"))
                        p.AddString(SymbolText(symbol).Substring(0, 1), ff, (int)FontStyle.Bold, 100f, new PointF(0, 0), StringFormat.GenericTypographic);
                }
            }
            catch { }
            return p;
        }

        private static GraphicsPath RoundedRect(RectangleF r, float radius)
        {
            float d = radius * 2f;
            GraphicsPath p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>
        /// Tray-Symbol. size = 0: Windows-Standardgrösse. Ab 32 Pixel wird das Zeichen kräftiger gezeichnet.
        /// Der Aufrufer muss das Icon mit Dispose freigeben.
        /// </summary>
        public static Icon Create(string symbol, bool known, int size, bool tile, Color tileColor)
        {
            if (size <= 0) size = Math.Max(16, SystemInformation.SmallIconSize.Width);
            using (Bitmap bmp = Render(symbol, size, known, size >= 32, tile, tileColor))
            {
                IntPtr h = bmp.GetHicon();
                try
                {
                    using (Icon tmp = Icon.FromHandle(h))
                        return (Icon)tmp.Clone();
                }
                finally { DestroyIcon(h); }
            }
        }
    }
}
