using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace VyboraOverlay
{
    internal static class Theme
    {
        // Vybora brand tokens
        public static readonly Color Ink = Color.FromArgb(7, 6, 13);
        public static readonly Color Ink2 = Color.FromArgb(11, 7, 22);
        public static readonly Color Painel = Color.FromArgb(16, 11, 30);
        public static readonly Color Linha = Color.FromArgb(36, 26, 58);
        public static readonly Color LinhaForte = Color.FromArgb(58, 42, 92);
        public static readonly Color Texto = Color.FromArgb(246, 241, 255);
        public static readonly Color Muted = Color.FromArgb(169, 156, 201);
        public static readonly Color Roxo = Color.FromArgb(168, 85, 247);
        public static readonly Color Rosa = Color.FromArgb(255, 45, 120);
        public static readonly Color Ciano = Color.FromArgb(34, 211, 238);
        public static readonly Color Lima = Color.FromArgb(201, 242, 78);
        public static readonly Color InkText = Color.FromArgb(20, 10, 36);

        // Menu background gradient corners (dark ink with violet/magenta glow, Vybora style)
        public static readonly Color BgTL = Color.FromArgb(9, 7, 20);       // #090714
        public static readonly Color BgTR = Color.FromArgb(52, 22, 92);     // violet glow
        public static readonly Color BgBL = Color.FromArgb(6, 5, 13);       // #06050d
        public static readonly Color BgBR = Color.FromArgb(66, 16, 56);     // magenta shadow

        public const string TitleFace = "Bahnschrift SemiBold Condensed";
        public const string HeadFace = "Bahnschrift SemiBold Condensed";
        public const string BodyFace = "Verdana";
        public const string UiFace = "Segoe UI";

        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();
        private static readonly Dictionary<string, bool> FaceOk = new Dictionary<string, bool>();

        public static Color A(Color c, int alpha)
        {
            return Color.FromArgb(Math.Max(0, Math.Min(255, alpha)), c.R, c.G, c.B);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f; if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        private static bool HasFace(string face)
        {
            bool ok;
            if (FaceOk.TryGetValue(face, out ok)) return ok;
            try
            {
                using (FontFamily ff = new FontFamily(face)) { ok = true; }
            }
            catch { ok = false; }
            FaceOk[face] = ok;
            return ok;
        }

        public static Font Font(string face, float px, FontStyle style)
        {
            string key = face + "|" + px.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + "|" + (int)style;
            Font f;
            if (FontCache.TryGetValue(key, out f)) return f;
            string use = face;
            FontStyle useStyle = style;
            if (!HasFace(use))
            {
                if (face == TitleFace || face == HeadFace)
                {
                    use = HasFace("Bahnschrift") ? "Bahnschrift" : "Segoe UI";
                    useStyle = FontStyle.Bold;
                }
                else if (face == BodyFace)
                {
                    use = "Segoe UI";
                }
                else use = "Segoe UI";
            }
            try
            {
                f = new Font(use, px, useStyle, GraphicsUnit.Pixel);
            }
            catch
            {
                f = new Font("Segoe UI", px, style, GraphicsUnit.Pixel);
            }
            FontCache[key] = f;
            return f;
        }

        public static Font Title(float px) { return Font(TitleFace, px, FontStyle.Regular); }
        public static Font Head(float px) { return Font(HeadFace, px, FontStyle.Regular); }
        public static Font Body(float px) { return Font(BodyFace, px, FontStyle.Regular); }
        public static Font BodyBold(float px) { return Font(BodyFace, px, FontStyle.Bold); }
        public static Font Ui(float px, bool bold) { return Font(UiFace, px, bold ? FontStyle.Bold : FontStyle.Regular); }
        public static Font Mono(float px, bool bold) { return Font("Consolas", px, bold ? FontStyle.Bold : FontStyle.Regular); }

        public static readonly StringFormat FmtLeft = MakeFormat(StringAlignment.Near);
        public static readonly StringFormat FmtRight = MakeFormat(StringAlignment.Far);
        public static readonly StringFormat FmtCenter = MakeFormat(StringAlignment.Center);

        private static StringFormat MakeFormat(StringAlignment align)
        {
            StringFormat sf = (StringFormat)StringFormat.GenericTypographic.Clone();
            sf.Alignment = align;
            sf.LineAlignment = StringAlignment.Near;
            sf.FormatFlags |= StringFormatFlags.NoWrap;
            sf.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            return sf;
        }

        public static Graphics NewGraphics(Bitmap bmp)
        {
            Graphics g = Graphics.FromImage(bmp);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            g.CompositingQuality = CompositingQuality.HighQuality;
            return g;
        }

        public static void FillBilinear(Bitmap bmp, Color tl, Color tr, Color bl, Color br, int alpha)
        {
            int w = bmp.Width, h = bmp.Height;
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int stride = data.Stride;
                byte[] row = new byte[stride];
                double af = alpha / 255.0;
                for (int y = 0; y < h; y++)
                {
                    float ty = h <= 1 ? 0f : (float)y / (h - 1);
                    Color l = Mix(tl, bl, ty);
                    Color r = Mix(tr, br, ty);
                    int p = 0;
                    for (int x = 0; x < w; x++)
                    {
                        // premultiplied BGRA
                        double tx = w <= 1 ? 0f : (double)x / (w - 1);
                        double cr = l.R + (r.R - l.R) * tx;
                        double cg = l.G + (r.G - l.G) * tx;
                        double cb = l.B + (r.B - l.B) * tx;
                        row[p++] = (byte)Math.Round(cb * af);
                        row[p++] = (byte)Math.Round(cg * af);
                        row[p++] = (byte)Math.Round(cr * af);
                        row[p++] = (byte)alpha;
                    }
                    System.Runtime.InteropServices.Marshal.Copy(row, 0, new IntPtr(data.Scan0.ToInt64() + (long)y * stride), stride);
                }
            }
            finally { bmp.UnlockBits(data); }
        }

        public static void FillGradient(Graphics g, float x, float y, float w, float h, Color left, Color right)
        {
            if (w <= 0 || h <= 0) return;
            using (LinearGradientBrush br = new LinearGradientBrush(new PointF(x, y), new PointF(x + w, y), left, right))
            {
                br.WrapMode = WrapMode.TileFlipXY;
                g.FillRectangle(br, x, y, w, h);
            }
        }

        public static void FillGradientV(Graphics g, float x, float y, float w, float h, Color top, Color bottom)
        {
            if (w <= 0 || h <= 0) return;
            using (LinearGradientBrush br = new LinearGradientBrush(new PointF(x, y), new PointF(x, y + h), top, bottom))
            {
                br.WrapMode = WrapMode.TileFlipXY;
                g.FillRectangle(br, x, y, w, h);
            }
        }

        public static GraphicsPath RoundRect(float x, float y, float w, float h, float r)
        {
            GraphicsPath p = new GraphicsPath();
            if (r <= 0.01f) { p.AddRectangle(new RectangleF(x, y, w, h)); return p; }
            r = Math.Min(r, Math.Min(w, h) / 2f);
            float d = r * 2f;
            p.AddArc(x, y, d, d, 180, 90);
            p.AddArc(x + w - d, y, d, d, 270, 90);
            p.AddArc(x + w - d, y + h - d, d, d, 0, 90);
            p.AddArc(x, y + h - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void FillRound(Graphics g, float x, float y, float w, float h, float r, Color c)
        {
            using (GraphicsPath p = RoundRect(x, y, w, h, r))
            using (SolidBrush b = new SolidBrush(c)) g.FillPath(b, p);
        }

        public static void FillRoundGradient(Graphics g, float x, float y, float w, float h, float r, Color left, Color right)
        {
            using (GraphicsPath p = RoundRect(x, y, w, h, r))
            using (LinearGradientBrush b = new LinearGradientBrush(new PointF(x, y), new PointF(x + w, y), left, right))
            {
                b.WrapMode = WrapMode.TileFlipXY;
                g.FillPath(b, p);
            }
        }

        public static void OutlineRound(Graphics g, float x, float y, float w, float h, float r, float thick, Color c)
        {
            using (GraphicsPath p = RoundRect(x, y, w, h, r))
            using (Pen pen = new Pen(c, thick)) g.DrawPath(pen, p);
        }

        public static void Capsule(Graphics g, float x, float y, float w, float h, Color c)
        {
            FillRound(g, x, y, w, h, h / 2f, c);
        }

        public static void Disc(Graphics g, float cx, float cy, float r, Color c)
        {
            using (SolidBrush b = new SolidBrush(c)) g.FillEllipse(b, cx - r, cy - r, r * 2f, r * 2f);
        }

        public static void Ring(Graphics g, float cx, float cy, float r, float t, Color c)
        {
            using (Pen p = new Pen(c, t)) g.DrawEllipse(p, cx - r, cy - r, r * 2f, r * 2f);
        }

        public static void Line(Graphics g, float ax, float ay, float bx, float by, float t, Color c)
        {
            using (Pen p = new Pen(c, t)) { p.StartCap = LineCap.Round; p.EndCap = LineCap.Round; g.DrawLine(p, ax, ay, bx, by); }
        }

        public static void Chevron(Graphics g, float x, float mid, float h, bool right, Color c)
        {
            float w = h * 0.45f * (right ? 1f : -1f);
            float t = Math.Max(h * 0.13f, 1.4f);
            Line(g, x - w / 2f, mid - h / 2f, x + w / 2f, mid, t, c);
            Line(g, x + w / 2f, mid, x - w / 2f, mid + h / 2f, t, c);
        }

        public static float TextWidth(Graphics g, string text, Font f)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            return g.MeasureString(text, f, 100000, FmtLeft).Width;
        }

        public static void Text(Graphics g, float x, float mid, string text, Font f, Color c)
        {
            if (string.IsNullOrEmpty(text)) return;
            float h = f.GetHeight(g);
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(text, f, b, new RectangleF(x, mid - h / 2f, 20000f, h), FmtLeft);
        }

        public static void TextRight(Graphics g, float right, float mid, string text, Font f, Color c)
        {
            if (string.IsNullOrEmpty(text)) return;
            float h = f.GetHeight(g);
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(text, f, b, new RectangleF(right - 20000f, mid - h / 2f, 20000f, h), FmtRight);
        }

        public static void TextBlock(Graphics g, float x, float top, string text, Font f, Color c)
        {
            if (string.IsNullOrEmpty(text)) return;
            float h = f.GetHeight(g);
            using (SolidBrush b = new SolidBrush(c))
                g.DrawString(text, f, b, new RectangleF(x, top, 4000f, h), FmtLeft);
        }

        public static string Fit(Graphics g, string text, Font f, float room)
        {
            if (TextWidth(g, text, f) <= room) return text;
            string cut = text;
            while (cut.Length > 1)
            {
                cut = cut.Substring(0, cut.Length - 1).TrimEnd();
                if (TextWidth(g, cut + "...", f) <= room) return cut + "...";
            }
            return "";
        }

        public static List<string> Wrap(Graphics g, string text, Font f, float room)
        {
            List<string> lines = new List<string>();
            if (string.IsNullOrEmpty(text)) return lines;
            foreach (string paragraph in text.Split('\n'))
            {
                string[] words = paragraph.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string line = "";
                foreach (string w in words)
                {
                    string next = line.Length == 0 ? w : line + " " + w;
                    if (line.Length > 0 && TextWidth(g, next, f) > room)
                    {
                        lines.Add(line);
                        line = w;
                    }
                    else line = next;
                }
                if (line.Length > 0) lines.Add(line);
            }
            return lines;
        }

        public static Bitmap NewCanvas(int w, int h)
        {
            Bitmap b = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b)) g.Clear(Color.Transparent);
            return b;
        }
    }
}
