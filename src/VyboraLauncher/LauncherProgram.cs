using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

namespace VyboraLauncher
{
    internal static class LTheme
    {
        public static readonly Color Ink = Color.FromArgb(7, 6, 13);
        public static readonly Color Ink2 = Color.FromArgb(11, 7, 22);
        public static readonly Color PanelBg = Color.FromArgb(10, 7, 22);
        public static readonly Color PanelBg2 = Color.FromArgb(16, 11, 30);
        public static readonly Color Linha = Color.FromArgb(36, 26, 58);
        public static readonly Color LinhaForte = Color.FromArgb(58, 42, 92);
        public static readonly Color Texto = Color.FromArgb(246, 241, 255);
        public static readonly Color Muted = Color.FromArgb(169, 156, 201);
        public static readonly Color Roxo = Color.FromArgb(168, 85, 247);
        public static readonly Color Rosa = Color.FromArgb(255, 45, 120);
        public static readonly Color Ciano = Color.FromArgb(34, 211, 238);
        public static readonly Color Lima = Color.FromArgb(201, 242, 78);
        public static readonly Color InkText = Color.FromArgb(20, 10, 36);
        public static readonly Color Ok = Color.FromArgb(134, 239, 172);
        public static readonly Color Erro = Color.FromArgb(255, 110, 130);

        private static readonly Dictionary<string, Font> FontCache = new Dictionary<string, Font>();

        public static Font Make(string family, float sizePt, FontStyle style)
        {
            string key = family + "|" + sizePt.ToString("0.##", CultureInfo.InvariantCulture) + "|" + (int)style;
            Font f;
            if (FontCache.TryGetValue(key, out f)) return f;
            try
            {
                f = new Font(family, sizePt, style, GraphicsUnit.Point);
            }
            catch
            {
                try { f = new Font("Segoe UI", sizePt, style, GraphicsUnit.Point); }
                catch { f = SystemFonts.DefaultFont; }
            }
            FontCache[key] = f;
            return f;
        }

        public static Font Title(float pt) { return Make("Bahnschrift SemiBold Condensed", pt, FontStyle.Regular); }
        public static Font Ui(float pt, bool bold) { return Make("Segoe UI", pt, bold ? FontStyle.Bold : FontStyle.Regular); }
        public static Font Mono(float pt, bool bold) { return Make("Consolas", pt, bold ? FontStyle.Bold : FontStyle.Regular); }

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

        public static void OutlineRound(Graphics g, float x, float y, float w, float h, float r, float t, Color c)
        {
            using (GraphicsPath p = RoundRect(x, y, w, h, r))
            using (Pen pen = new Pen(c, t)) g.DrawPath(pen, p);
        }

        public static void DrawTextCenter(Graphics g, string text, Font f, Color c, RectangleF r)
        {
            using (StringFormat sf = new StringFormat())
            using (SolidBrush b = new SolidBrush(c))
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, f, b, r, sf);
            }
        }

        public static void DrawTextRight(Graphics g, string text, Font f, Color c, RectangleF r)
        {
            using (StringFormat sf = new StringFormat())
            using (SolidBrush b = new SolidBrush(c))
            {
                sf.Alignment = StringAlignment.Far;
                sf.LineAlignment = StringAlignment.Center;
                sf.FormatFlags = StringFormatFlags.NoWrap;
                g.DrawString(text, f, b, r, sf);
            }
        }
    }

    internal class VyboraButton : Control
    {
        public enum BtnStyle { Primary, Secondary, Ghost }
        public BtnStyle Style = BtnStyle.Secondary;
        private bool _hover = false;
        private bool _down = false;

        public VyboraButton()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            bool wasDown = _down;
            _down = false; Invalidate();
            if (wasDown && e.Button == MouseButtons.Left && ClientRectangle.Contains(e.Location))
            {
                OnClick(EventArgs.Empty);
            }
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space) { OnClick(EventArgs.Empty); e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            RectangleF r = new RectangleF(1f, 1f, Width - 2f, Height - 2f);
            Color text = LTheme.Texto;
            if (Style == BtnStyle.Primary)
            {
                if (!Enabled)
                {
                    LTheme.FillRound(g, r.X, r.Y, r.Width, r.Height, 10f, Color.FromArgb(48, 38, 72));
                    text = Color.FromArgb(130, 118, 160);
                }
                else
                {
                    Color a = _down ? Color.FromArgb(232, 43, 115) : (_hover ? Color.FromArgb(255, 78, 145) : LTheme.Rosa);
                    Color b = _down ? Color.FromArgb(146, 70, 230) : (_hover ? Color.FromArgb(186, 114, 255) : LTheme.Roxo);
                    using (GraphicsPath path = LTheme.RoundRect(r.X, r.Y, r.Width, r.Height, 10f))
                    using (LinearGradientBrush br = new LinearGradientBrush(new RectangleF(0, 0, Width, Height), a, b, 0f))
                        g.FillPath(br, path);
                    LTheme.OutlineRound(g, r.X, r.Y, r.Width, r.Height, 10f, 1f, Color.FromArgb(180, Color.White));
                    text = Color.White;
                }
            }
            else if (Style == BtnStyle.Ghost)
            {
                if (_hover) LTheme.FillRound(g, r.X, r.Y, r.Width, r.Height, 8f, Color.FromArgb(30, 168, 85, 247));
                text = _hover ? LTheme.Rosa : LTheme.Ciano;
                if (!Enabled) text = Color.FromArgb(120, 108, 150);
            }
            else
            {
                if (!Enabled)
                {
                    LTheme.FillRound(g, r.X, r.Y, r.Width, r.Height, 9f, Color.FromArgb(16, 12, 28));
                    LTheme.OutlineRound(g, r.X, r.Y, r.Width, r.Height, 9f, 1f, Color.FromArgb(36, 28, 52));
                    text = Color.FromArgb(110, 100, 140);
                }
                else
                {
                    Color fill = _down ? Color.FromArgb(28, 18, 54) : (_hover ? Color.FromArgb(26, 17, 50) : LTheme.PanelBg2);
                    LTheme.FillRound(g, r.X, r.Y, r.Width, r.Height, 9f, fill);
                    Color border = _hover || Focused ? LTheme.Roxo : LTheme.LinhaForte;
                    LTheme.OutlineRound(g, r.X, r.Y, r.Width, r.Height, 9f, 1f, border);
                    text = LTheme.Texto;
                }
            }
            LTheme.DrawTextCenter(g, Text, Font, text, r);
        }
    }

    internal class PathBox : Panel
    {
        public readonly TextBox Box;
        public bool Invalid = false;
        public event EventHandler TextChanged2;

        public PathBox()
        {
            BackColor = LTheme.Ink2;
            DoubleBuffered = true;
            Height = 38;
            Box = new TextBox();
            Box.BorderStyle = BorderStyle.None;
            Box.BackColor = LTheme.PanelBg;
            Box.ForeColor = LTheme.Texto;
            Box.Font = LTheme.Ui(9.5f, false);
            Box.AutoSize = false;
            Box.Height = 22;
            Controls.Add(Box);
            Box.TextChanged += delegate { Invalidate(); if (TextChanged2 != null) TextChanged2(this, EventArgs.Empty); };
            Box.Enter += delegate { Invalidate(); };
            Box.Leave += delegate { Invalidate(); };
            Resize += delegate { LayoutBox(); };
            LayoutBox();
        }

        private void LayoutBox()
        {
            Box.SetBounds(13, Math.Max(0, (Height - Box.PreferredHeight) / 2), Math.Max(20, Width - 26), Box.PreferredHeight);
        }

        public new string Text
        {
            get { return Box.Text; }
            set { Box.Text = value ?? ""; }
        }

        public bool ReadOnly { get { return Box.ReadOnly; } set { Box.ReadOnly = value; } }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            using (SolidBrush b = new SolidBrush(BackColor)) e.Graphics.FillRectangle(b, ClientRectangle);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            Color fill = Box.ReadOnly ? Color.FromArgb(8, 6, 16) : LTheme.PanelBg;
            LTheme.FillRound(g, r.X, r.Y, r.Width, r.Height, 8f, fill);
            Color border = Invalid ? LTheme.Erro : (Box.Focused ? LTheme.Roxo : LTheme.LinhaForte);
            LTheme.OutlineRound(g, r.X, r.Y, r.Width, r.Height, 8f, Box.Focused ? 1.4f : 1f, border);
        }
    }

    internal class LogView : Control
    {
        private struct LogItem { public string Text; public Color Color; }
        private readonly List<LogItem> _lines = new List<LogItem>();

        public LogView()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Color.FromArgb(7, 6, 13);
            Font = LTheme.Mono(8.5f, false);
        }

        public void AddLine(string text, Color color)
        {
            LogItem it = new LogItem();
            it.Text = text ?? "";
            it.Color = color;
            _lines.Add(it);
            if (_lines.Count > 400) _lines.RemoveRange(0, _lines.Count - 400);
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            float lh = Font.GetHeight(g) + 1.5f;
            int fit = Math.Max(1, (int)((Height - 6f) / lh));
            int start = Math.Max(0, _lines.Count - fit);
            float y = 3f;
            for (int i = start; i < _lines.Count; i++)
            {
                using (SolidBrush b = new SolidBrush(_lines[i].Color))
                    g.DrawString(_lines[i].Text, Font, b, 2f, y);
                y += lh;
            }
        }
    }

    internal class IniDocument
    {
        private readonly string _path;
        private readonly List<string> _lines = new List<string>();
        private string _newline = "\n";

        private IniDocument(string path) { _path = path; }

        public static IniDocument Load(string path)
        {
            IniDocument doc = new IniDocument(path);
            if (File.Exists(path))
            {
                try
                {
                    string text = File.ReadAllText(path, Encoding.UTF8);
                    if (text.IndexOf("\r\n", StringComparison.Ordinal) >= 0) doc._newline = "\r\n";
                    string[] raw = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                    int n = raw.Length;
                    if (n > 0 && raw[n - 1].Length == 0) n--;
                    for (int i = 0; i < n; i++)
                    {
                        string l = raw[i];
                        if (i == 0 && l.Length > 0 && l[0] == '\uFEFF') l = l.Substring(1);
                        doc._lines.Add(l);
                    }
                }
                catch { }
            }
            return doc;
        }

        public string Get(string section, string key, string fallback)
        {
            string target = (section ?? "").Trim().ToLowerInvariant();
            string cur = "";
            string found = null;
            for (int i = 0; i < _lines.Count; i++)
            {
                string t = _lines[i].Trim();
                string sec;
                if (TrySection(t, out sec)) { cur = sec; continue; }
                if (cur != target) continue;
                string k, v;
                if (TryEntry(t, out k, out v) && k.Equals(key, StringComparison.OrdinalIgnoreCase)) found = v;
            }
            return found ?? fallback;
        }

        public void Set(string section, string key, string value)
        {
            string target = (section ?? "").Trim().ToLowerInvariant();
            string line = key + " = " + value;
            int start = -1;
            int end = _lines.Count;
            if (target.Length == 0)
            {
                for (int i = 0; i < _lines.Count; i++)
                {
                    string sec;
                    if (TrySection(_lines[i].Trim(), out sec)) { end = i; break; }
                }
            }
            else
            {
                for (int i = 0; i < _lines.Count; i++)
                {
                    string sec;
                    if (TrySection(_lines[i].Trim(), out sec) && sec == target) { start = i; break; }
                }
                if (start < 0)
                {
                    if (_lines.Count > 0 && _lines[_lines.Count - 1].Trim().Length > 0) _lines.Add("");
                    _lines.Add("[" + section + "]");
                    _lines.Add(line);
                    return;
                }
                end = _lines.Count;
                for (int i = start + 1; i < _lines.Count; i++)
                {
                    string sec;
                    if (TrySection(_lines[i].Trim(), out sec)) { end = i; break; }
                }
            }
            int lastKey = -1;
            for (int i = start + 1; i < end; i++)
            {
                string k, v;
                if (TryEntry(_lines[i].Trim(), out k, out v))
                {
                    if (k.Equals(key, StringComparison.OrdinalIgnoreCase)) { _lines[i] = line; return; }
                    lastKey = i;
                }
            }
            if (lastKey >= 0) _lines.Insert(lastKey + 1, line);
            else if (start >= 0) _lines.Insert(start + 1, line);
            else _lines.Insert(0, line);
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            File.WriteAllText(_path, string.Join(_newline, _lines.ToArray()) + _newline, new UTF8Encoding(false));
        }

        private static bool TrySection(string t, out string name)
        {
            name = null;
            if (t.Length >= 2 && t[0] == '[' && t[t.Length - 1] == ']')
            {
                name = t.Substring(1, t.Length - 2).Trim().ToLowerInvariant();
                return true;
            }
            return false;
        }

        private static bool TryEntry(string t, out string key, out string value)
        {
            key = null; value = null;
            if (t.Length == 0 || t.StartsWith(";") || t.StartsWith("#") || t.StartsWith("[")) return false;
            int eq = t.IndexOf('=');
            if (eq <= 0) return false;
            key = t.Substring(0, eq).Trim();
            value = t.Substring(eq + 1).Trim();
            return key.Length > 0;
        }
    }

    internal class ComboItem
    {
        public string Text;
        public string Value;
        public ComboItem(string text, string value) { Text = text; Value = value; }
        public override string ToString() { return Text ?? Value ?? ""; }
    }

    internal class DarkCombo : Control
    {
        public readonly List<ComboItem> Items = new List<ComboItem>();
        private int _selectedIndex = -1;
        private bool _hover = false;
        private Form _popup;
        private ListBox _list;
        private int _closedTick = 0;
        public event EventHandler SelectedIndexChanged;

        public DarkCombo()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            BackColor = LTheme.PanelBg;
            ForeColor = LTheme.Texto;
            Font = LTheme.Ui(9f, false);
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(270, 30);
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                int v = value;
                if (v < -1) v = -1;
                if (v >= Items.Count) v = Items.Count - 1;
                if (_selectedIndex == v) return;
                _selectedIndex = v;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public ComboItem SelectedItem
        {
            get { return _selectedIndex >= 0 && _selectedIndex < Items.Count ? Items[_selectedIndex] : null; }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled) ClosePopup(false);
            Invalidate();
            base.OnEnabledChanged(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                if (Environment.TickCount - _closedTick >= 180)
                {
                    if (_popup != null) ClosePopup(false);
                    else OpenPopup();
                }
            }
            base.OnMouseDown(e);
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            if (Enabled && Items.Count > 0)
            {
                int cur = _selectedIndex < 0 ? 0 : _selectedIndex;
                int next = e.Delta > 0 ? cur - 1 : cur + 1;
                if (next < 0) next = 0;
                if (next >= Items.Count) next = Items.Count - 1;
                SelectedIndex = next;
                return;
            }
            base.OnMouseWheel(e);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled)
            {
                if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter || (e.Alt && e.KeyCode == Keys.Down))
                {
                    OpenPopup();
                    e.Handled = true;
                    return;
                }
                if (e.KeyCode == Keys.Up || e.KeyCode == Keys.Down)
                {
                    if (Items.Count > 0)
                    {
                        int cur = _selectedIndex < 0 ? (e.KeyCode == Keys.Down ? -1 : Items.Count) : _selectedIndex;
                        int next = cur + (e.KeyCode == Keys.Down ? 1 : -1);
                        if (next < 0) next = 0;
                        if (next >= Items.Count) next = Items.Count - 1;
                        SelectedIndex = next;
                    }
                    e.Handled = true;
                    return;
                }
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (SolidBrush bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            LTheme.FillRound(g, r.X, r.Y, r.Width, r.Height, 8f, Enabled ? LTheme.PanelBg : Color.FromArgb(12, 9, 22));
            Color border = !Enabled ? Color.FromArgb(36, 28, 52)
                : (Focused || _popup != null || _hover) ? LTheme.Roxo : LTheme.LinhaForte;
            LTheme.OutlineRound(g, r.X, r.Y, r.Width, r.Height, 8f, Focused ? 1.4f : 1f, border);
            ComboItem it = SelectedItem;
            string text = it != null ? (it.Text ?? it.Value ?? "") : "";
            Rectangle tr = new Rectangle(10, 0, Math.Max(0, Width - 34), Height);
            TextRenderer.DrawText(g, text, Font, tr, Enabled ? LTheme.Texto : Color.FromArgb(110, 100, 140),
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            using (Pen pen = new Pen(Enabled ? LTheme.Muted : Color.FromArgb(82, 72, 112), 1.6f))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                float cx = Width - 16f;
                float cy = Height / 2f - 1f;
                g.DrawLines(pen, new PointF[] {
                    new PointF(cx - 4f, cy - 2f),
                    new PointF(cx, cy + 2.5f),
                    new PointF(cx + 4f, cy - 2f)
                });
            }
        }

        private void OpenPopup()
        {
            if (!Enabled || Items.Count == 0 || _popup != null) return;
            int itemH = 26;
            Form f = new Form();
            f.AutoScaleMode = AutoScaleMode.None;
            f.FormBorderStyle = FormBorderStyle.None;
            f.ShowInTaskbar = false;
            f.StartPosition = FormStartPosition.Manual;
            f.BackColor = LTheme.Roxo;
            f.Padding = new Padding(1);
            f.ClientSize = new Size(Width, Math.Min(320, Items.Count * itemH + 2));

            ListBox lb = new ListBox();
            lb.BorderStyle = BorderStyle.None;
            lb.DrawMode = DrawMode.OwnerDrawFixed;
            lb.ItemHeight = itemH;
            lb.IntegralHeight = false;
            lb.BackColor = Color.FromArgb(16, 11, 30);
            lb.ForeColor = LTheme.Texto;
            lb.Font = Font;
            lb.Dock = DockStyle.Fill;
            for (int i = 0; i < Items.Count; i++) lb.Items.Add(Items[i]);
            lb.SelectedIndex = _selectedIndex >= 0 && _selectedIndex < Items.Count ? _selectedIndex : 0;
            lb.DrawItem += delegate(object s, DrawItemEventArgs de)
            {
                if (de.Index < 0 || de.Index >= Items.Count) return;
                bool sel = (de.State & DrawItemState.Selected) == DrawItemState.Selected;
                Color bg = sel ? Color.FromArgb(86, 52, 146) : Color.FromArgb(16, 11, 30);
                using (SolidBrush b = new SolidBrush(bg)) de.Graphics.FillRectangle(b, de.Bounds);
                string text = Items[de.Index].Text ?? Items[de.Index].Value ?? "";
                Rectangle rr = new Rectangle(de.Bounds.X + 10, de.Bounds.Y, Math.Max(0, de.Bounds.Width - 16), de.Bounds.Height);
                TextRenderer.DrawText(de.Graphics, text, Font, rr, sel ? Color.White : LTheme.Texto,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            };
            lb.Click += delegate
            {
                int idx = lb.SelectedIndex;
                if (idx >= 0 && idx < Items.Count) SelectedIndex = idx;
                ClosePopup(true);
            };
            lb.KeyDown += delegate(object s, KeyEventArgs ke)
            {
                if (ke.KeyCode == Keys.Enter)
                {
                    int idx = lb.SelectedIndex;
                    if (idx >= 0 && idx < Items.Count) SelectedIndex = idx;
                    ClosePopup(true);
                    ke.Handled = true;
                }
                else if (ke.KeyCode == Keys.Escape)
                {
                    ClosePopup(true);
                    ke.Handled = true;
                }
            };
            f.Shown += delegate { try { lb.Focus(); } catch { } };
            f.Deactivate += delegate { if (ReferenceEquals(_popup, f)) ClosePopup(false); };
            f.FormClosed += delegate { if (ReferenceEquals(_popup, f)) { _popup = null; _list = null; Invalidate(); } };
            _popup = f;
            _list = lb;
            f.Controls.Add(lb);

            Point below = PointToScreen(new Point(0, Height));
            Point above = PointToScreen(new Point(0, 0));
            Rectangle wa;
            try { wa = Screen.FromControl(this).WorkingArea; }
            catch { wa = new Rectangle(0, 0, 1920, 1080); }
            int x = below.X;
            int y = below.Y;
            if (y + f.Height > wa.Bottom && above.Y - f.Height >= wa.Top) y = above.Y - f.Height;
            if (y < wa.Top) y = wa.Top;
            if (x + f.Width > wa.Right) x = wa.Right - f.Width;
            if (x < wa.Left) x = wa.Left;
            f.Location = new Point(x, y);
            Form owner = FindForm();
            if (owner != null) f.Show(owner); else f.Show();
            Invalidate();
        }

        private void ClosePopup(bool refocus)
        {
            Form f = _popup;
            _popup = null;
            _list = null;
            _closedTick = Environment.TickCount;
            if (f != null)
            {
                try { f.Close(); } catch { }
                try { f.Dispose(); } catch { }
            }
            Invalidate();
            if (refocus && Enabled && IsHandleCreated) { try { Focus(); } catch { } }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) ClosePopup(false);
            base.Dispose(disposing);
        }
    }

    internal class VyboraSwitch : Control
    {
        private bool _checked = false;
        private bool _hover = false;
        public event EventHandler CheckedChanged;

        public VyboraSwitch()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
            TabStop = true;
            Size = new Size(200, 32);
            Font = LTheme.Ui(8.5f, true);
        }

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && Enabled)
            {
                Focus();
                bool want = e.X < Width / 2;
                Checked = want;
            }
            base.OnMouseDown(e);
        }
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)) { Checked = !Checked; e.Handled = true; }
            base.OnKeyDown(e);
        }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            RectangleF r = new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f);
            LTheme.FillRound(g, r.X, r.Y, r.Width, r.Height, 9f, Color.FromArgb(16, 12, 28));
            LTheme.OutlineRound(g, r.X, r.Y, r.Width, r.Height, 9f, 1f, Focused ? LTheme.Roxo : LTheme.LinhaForte);
            float half = (r.Width - 4f) / 2f;
            RectangleF lr = new RectangleF(r.X + 2f, r.Y + 2f, half, r.Height - 4f);
            RectangleF rr = new RectangleF(r.X + 2f + half, r.Y + 2f, half, r.Height - 4f);
            if (!Enabled)
            {
                LTheme.DrawTextCenter(g, "ATIVAR", Font, Color.FromArgb(110, 100, 140), lr);
                LTheme.DrawTextCenter(g, "DESATIVAR", Font, Color.FromArgb(110, 100, 140), rr);
                return;
            }
            if (_checked)
            {
                using (GraphicsPath p = LTheme.RoundRect(lr.X, lr.Y, lr.Width, lr.Height, 7f))
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(lr.X, lr.Y, Math.Max(1f, lr.Width), Math.Max(1f, lr.Height)), LTheme.Rosa, LTheme.Roxo, 0f))
                    g.FillPath(b, p);
                LTheme.DrawTextCenter(g, "ATIVAR", Font, Color.White, lr);
                LTheme.DrawTextCenter(g, "DESATIVAR", Font, LTheme.Muted, rr);
            }
            else
            {
                using (GraphicsPath p = LTheme.RoundRect(rr.X, rr.Y, rr.Width, rr.Height, 7f))
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(rr.X, rr.Y, Math.Max(1f, rr.Width), Math.Max(1f, rr.Height)), Color.FromArgb(70, 58, 100), Color.FromArgb(48, 38, 78), 0f))
                    g.FillPath(b, p);
                LTheme.DrawTextCenter(g, "ATIVAR", Font, LTheme.Muted, lr);
                LTheme.DrawTextCenter(g, "DESATIVAR", Font, LTheme.Texto, rr);
            }
            if (_hover) LTheme.OutlineRound(g, r.X, r.Y, r.Width, r.Height, 9f, 1f, LTheme.Roxo);
        }
    }

    internal class LauncherConfig
    {
        public string BaseDir = "";
        public string RepoRoot = "";
        public string OverlayExe = "";
        public string HookDll = "";
        public string LogoPath = "";
        public string SetupPath = "";
        public string Pre3Root = "";
        public string GameDir = "";
        public string TitleExe = "";
        public string CacheDir = "";
        public string ResultsDir = "";
        public string Profile = "";

        public LauncherConfig()
        {
            BaseDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            if (Directory.Exists(Path.Combine(BaseDir, "dist")) || File.Exists(Path.Combine(BaseDir, "assets", "vybora-logo.png")))
            {
                RepoRoot = BaseDir;
                OverlayExe = Path.Combine(BaseDir, "dist", "VyboraOverlay.exe");
                HookDll = Path.Combine(BaseDir, "dist", "VyboraHook.dll");
            }
            else
            {
                try { RepoRoot = Directory.GetParent(BaseDir).FullName; } catch { RepoRoot = BaseDir; }
                OverlayExe = Path.Combine(BaseDir, "VyboraOverlay.exe");
                HookDll = Path.Combine(BaseDir, "VyboraHook.dll");
            }
            LogoPath = Path.Combine(RepoRoot, "assets", "vybora-logo.png");
            SetupPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Vybora", "vybora-setup.ini");
        }

        public string ProfileDir
        {
            get
            {
                string dataDir = Path.Combine(Pre3Root, "data");
                string prof = Profile;
                if (string.IsNullOrEmpty(prof)) prof = "7952987A";
                return Path.Combine(dataDir, prof);
            }
        }

        public static string StripQuotes(string s)
        {
            if (s == null) return "";
            return s.Trim().Trim('"').Trim();
        }

        public static Dictionary<string, string> ReadIniAll(string path)
        {
            Dictionary<string, string> d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(path)) return d;
            try
            {
                foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
                {
                    string l = raw.Trim();
                    if (l.Length == 0 || l.StartsWith(";") || l.StartsWith("#") || l.StartsWith("[")) continue;
                    int eq = l.IndexOf('=');
                    if (eq <= 0) continue;
                    string k = l.Substring(0, eq).Trim();
                    string v = l.Substring(eq + 1);
                    d[k] = v.Trim();
                }
            }
            catch { }
            return d;
        }

        public static string ReadIniKey(string path, string key)
        {
            Dictionary<string, string> d = ReadIniAll(path);
            string v;
            if (d.TryGetValue(key, out v)) return v;
            return null;
        }

        public static string ResolvePre3Root(string p)
        {
            p = StripQuotes(p);
            if (p.Length == 0) return null;
            if (!File.Exists(p) && !Directory.Exists(p)) return null;
            if (File.Exists(p))
            {
                string name = Path.GetFileName(p);
                if (name.Equals("vodka.exe", StringComparison.OrdinalIgnoreCase))
                {
                    string core = Path.GetDirectoryName(p);
                    if (Path.GetFileName(core).Equals("core", StringComparison.OrdinalIgnoreCase))
                    {
                        string root = Path.GetDirectoryName(core);
                        if (File.Exists(Path.Combine(core, "vodka.exe"))) return root;
                    }
                }
                return null;
            }
            string full = Path.GetFullPath(p);
            if (File.Exists(Path.Combine(full, "core", "vodka.exe"))) return full;
            if (Path.GetFileName(full).Equals("core", StringComparison.OrdinalIgnoreCase) && File.Exists(Path.Combine(full, "vodka.exe")))
                return Path.GetDirectoryName(full);
            return null;
        }

        public static string FindTitleExe(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
            string p = Path.Combine(dir, "game_scarlett_master.exe");
            if (File.Exists(p)) return Path.GetFullPath(p);
            try
            {
                string[] exes = Directory.GetFiles(dir, "*.exe");
                for (int i = 0; i < exes.Length; i++)
                {
                    string n = Path.GetFileName(exes[i]).ToLowerInvariant();
                    if (n.IndexOf("scarlett") >= 0 || n.IndexOf("gta") >= 0) return Path.GetFullPath(exes[i]);
                }
            }
            catch { }
            return null;
        }

        public static string ResolveTitlePath(string p)
        {
            p = StripQuotes(p);
            if (p.Length == 0) return null;
            if (!File.Exists(p) && !Directory.Exists(p)) return null;
            if (Directory.Exists(p)) return FindTitleExe(Path.GetFullPath(p));
            string full = Path.GetFullPath(p);
            if (!full.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return null;
            string name = Path.GetFileName(full).ToLowerInvariant();
            if (name.StartsWith("vodka")) return null;
            return full;
        }

        public void LoadSetup()
        {
            Dictionary<string, string> d = ReadIniAll(SetupPath);
            if (d.Count == 0)
            {
                string legacyOld = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VyboraPre3", "vybora-setup.ini");
                if (File.Exists(legacyOld)) d = ReadIniAll(legacyOld);
            }
            if (d.Count == 0)
            {
                string legacy = Path.Combine(RepoRoot, "vybora-setup.ini");
                if (File.Exists(legacy)) d = ReadIniAll(legacy);
            }
            string v;
            if (d.TryGetValue("Pre3Root", out v)) Pre3Root = ResolvePre3Root(v) ?? "";
            if (d.TryGetValue("GameDir", out v)) GameDir = v;
            if (d.TryGetValue("TitleExe", out v)) TitleExe = ResolveTitlePath(v) ?? "";
            if (d.TryGetValue("CacheDir", out v)) CacheDir = v;
            if (d.TryGetValue("ResultsDir", out v)) ResultsDir = v;
            if (d.TryGetValue("Profile", out v)) Profile = v;
            if (TitleExe.Length > 0) GameDir = Path.GetDirectoryName(TitleExe);
            if (Pre3Root.Length == 0)
            {
                string env = Environment.GetEnvironmentVariable("VYBORA_PRE3_ROOT");
                if (!string.IsNullOrEmpty(env)) Pre3Root = ResolvePre3Root(env) ?? "";
            }
            if (Pre3Root.Length == 0) Pre3Root = AutoDetectPre3Root();
            if (GameDir.Length == 0)
            {
                string envG = Environment.GetEnvironmentVariable("VYBORA_GAME_DIR");
                if (!string.IsNullOrEmpty(envG))
                {
                    string t = ResolveTitlePath(envG);
                    if (t != null) { TitleExe = t; GameDir = Path.GetDirectoryName(t); }
                }
            }
            if (TitleExe.Length == 0 && GameDir.Length > 0)
            {
                string t = ResolveTitlePath(GameDir);
                if (t != null) TitleExe = t;
            }
            if (ResultsDir.Length == 0) ResultsDir = Path.Combine(RepoRoot, "results");
        }

        private string AutoDetectPre3Root()
        {
            try
            {
                string parent = Directory.GetParent(RepoRoot) != null ? Directory.GetParent(RepoRoot).FullName : RepoRoot;
                string exact = Path.Combine(parent, "Vybora");
                string r = ResolvePre3Root(exact);
                if (r != null) return r;
                string[] dirs = Directory.GetDirectories(parent);
                for (int i = 0; i < dirs.Length; i++)
                {
                    string n = Path.GetFileName(dirs[i]).ToLowerInvariant();
                    if (n.IndexOf("pre3") >= 0 && File.Exists(Path.Combine(dirs[i], "core", "vodka.exe"))) return dirs[i];
                }
            }
            catch { }
            string cwd = Directory.GetCurrentDirectory();
            string rc = ResolvePre3Root(cwd);
            if (rc != null) return rc;
            return "";
        }

        public string DetectProfile()
        {
            if (!string.IsNullOrEmpty(Profile)) return Profile;
            try
            {
                string dataDir = Path.Combine(Pre3Root, "data");
                if (Directory.Exists(Path.Combine(dataDir, "7952987A"))) return "7952987A";
                if (Directory.Exists(dataDir))
                {
                    string[] dirs = Directory.GetDirectories(dataDir);
                    for (int i = 0; i < dirs.Length; i++)
                        if (File.Exists(Path.Combine(dirs[i], "settings.ini"))) return Path.GetFileName(dirs[i]);
                    if (dirs.Length > 0) return Path.GetFileName(dirs[0]);
                }
            }
            catch { }
            return "7952987A";
        }

        public void SaveSetup()
        {
            try
            {
                string dir = Path.GetDirectoryName(SetupPath);
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                List<string> lines = new List<string>();
                lines.Add("; Vybora - caminhos desta instalacao (gerado pelo launcher)");
                lines.Add("Pre3Root=" + Pre3Root);
                lines.Add("GameDir=" + GameDir);
                lines.Add("TitleExe=" + TitleExe);
                lines.Add("CacheDir=" + CacheDir);
                lines.Add("ResultsDir=" + ResultsDir);
                lines.Add("Profile=" + Profile);
                File.WriteAllLines(SetupPath, lines.ToArray(), new UTF8Encoding(false));
            }
            catch { }
        }
    }

    internal class LauncherForm : Form
    {
        private readonly LauncherConfig _cfg = new LauncherConfig();
        private Image _logo = null;

        private Panel _header;
        private Panel _body;
        private Panel _footer;
        private PathBox _gameBox;
        private PathBox _pre3Box;
        private PathBox _cacheBox;
        private VyboraButton _browseGame;
        private VyboraButton _browsePre3;
        private VyboraButton _browseCache;
        private VyboraButton _playBtn;
        private VyboraButton _logsBtn;
        private VyboraButton _advBtn;
        private Label _gameStatus;
        private Label _pre3Status;
        private Label _hintLabel;
        private Label _footHint;
        private Panel _advPanel;
        private LogView _logBox;

        private Panel _qualityPanel;
        private VyboraButton _manualBtn;
        private Label _presetStatus;
        private readonly Dictionary<string, VyboraButton> _presetBtns = new Dictionary<string, VyboraButton>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, DarkCombo> _qualityCombos = new Dictionary<string, DarkCombo>(StringComparer.OrdinalIgnoreCase);
        private readonly List<DarkCombo> _qualityComboList = new List<DarkCombo>();
        private Panel _manualPanel;
        private bool _manualOpen = false;
        private Panel _upscalePanel;
        private VyboraSwitch _upscaleSwitch;
        private Label _upscaleHint;
        private Panel _renderPanel;
        private DarkCombo _upscalerCombo;
        private DarkCombo _scalerModeCombo;
        private DarkCombo _sharpeningCombo;
        private Panel _displayPanel;
        private DarkCombo _resolutionCombo;
        private DarkCombo _displayModeCombo;
        private ToolTip _tip;

        private bool _loading = false;
        private bool _dirty = false;
        private string _loadedProfileDir = "";
        private string _launchEnvNote = "";

        private sealed class QualityDef
        {
            public readonly string Section;
            public readonly string Key;
            public readonly string Label;
            public readonly ComboItem[] Choices;
            public readonly string[] PresetValues;

            public QualityDef(string section, string key, string label, ComboItem[] choices, string[] presetValues)
            {
                Section = section;
                Key = key;
                Label = label;
                Choices = choices;
                PresetValues = presetValues;
            }
        }

        // id, rotulo, resumo dos valores do preset
        private static readonly string[][] Presets = new string[][]
        {
            new string[] { "baixo", "BAIXO", "textura 2 níveis abaixo · qualidade baixa · desenho 50% · densidades 50%" },
            new string[] { "medio", "MÉDIO", "textura 1 nível abaixo · qualidade média · desenho 70% · densidades 75%" },
            new string[] { "alto", "ALTO", "textura full · qualidade alta · desenho 100% · densidades 100%" },
            new string[] { "full", "FULL", "textura full · qualidade ultra · desenho 125% · densidades 125%" }
        };

        private static readonly string[] QualityLevels = new string[] { "low", "medium", "high", "ultra" };
        private static readonly string[] DrawPresetValues = new string[] { "50%", "70%", "100%", "125%" };
        private static readonly string[] DensityPresetValues = new string[] { "50%", "75%", "100%", "125%" };
        private static readonly string[] GrassPresetValues = new string[] { "0.5", "1", "1.5", "2" };
        private static readonly string[] TextureDetailPresetValues = new string[] { "2 levels down", "1 level down", "full", "full" };

        private static ComboItem[] LevelChoices()
        {
            return new ComboItem[] {
                new ComboItem("Padrão (default)", "default"),
                new ComboItem("Baixo", "low"),
                new ComboItem("Médio", "medium"),
                new ComboItem("Alto", "high"),
                new ComboItem("Ultra", "ultra")
            };
        }

        private static ComboItem[] PercentChoices(string[] values)
        {
            List<ComboItem> l = new List<ComboItem>();
            l.Add(new ComboItem("Padrão (default)", "default"));
            for (int i = 0; i < values.Length; i++) l.Add(new ComboItem(values[i], values[i]));
            return l.ToArray();
        }

        private static ComboItem[] GrassChoices()
        {
            return new ComboItem[] {
                new ComboItem("Padrão (default)", "default"),
                new ComboItem("0,25x", "0.25"),
                new ComboItem("0,5x", "0.5"),
                new ComboItem("0,75x", "0.75"),
                new ComboItem("1x", "1"),
                new ComboItem("1,5x", "1.5"),
                new ComboItem("2x", "2"),
                new ComboItem("4x", "4")
            };
        }

        private static readonly QualityDef[] QualityDefs = new QualityDef[]
        {
            new QualityDef("picture", "texture_detail", "Detalhe da textura",
                new ComboItem[] {
                    new ComboItem("Padrão (default)", "default"),
                    new ComboItem("Full", "full"),
                    new ComboItem("1 nível abaixo", "1 level down"),
                    new ComboItem("2 níveis abaixo", "2 levels down")
                }, TextureDetailPresetValues),
            new QualityDef("untested", "texture_streaming_quality", "Streaming de textura", LevelChoices(), QualityLevels),
            new QualityDef("untested", "subsurface_scatter_quality", "SSS (pele)", LevelChoices(), QualityLevels),
            new QualityDef("untested", "hair_simulation_quality", "Cabelo", LevelChoices(), QualityLevels),
            new QualityDef("untested", "fur_display_quality", "Pelagem", LevelChoices(), QualityLevels),
            new QualityDef("untested", "directional_shadow_quality", "Sombras do sol", LevelChoices(), QualityLevels),
            new QualityDef("untested", "local_shadow_quality", "Sombras locais", LevelChoices(), QualityLevels),
            new QualityDef("untested", "lighting_quality", "Iluminação", LevelChoices(), QualityLevels),
            new QualityDef("untested", "global_illumination_quality", "Iluminação global", LevelChoices(), QualityLevels),
            new QualityDef("untested", "reflection_quality", "Reflexos", LevelChoices(), QualityLevels),
            new QualityDef("untested", "mirror_quality", "Espelhos", LevelChoices(), QualityLevels),
            new QualityDef("untested", "volumetrics_quality", "Volumétricos", LevelChoices(), QualityLevels),
            new QualityDef("untested", "water_quality", "Água", LevelChoices(), QualityLevels),
            new QualityDef("untested", "particle_quality", "Partículas", LevelChoices(), QualityLevels),
            new QualityDef("untested", "tree_quality", "Vegetação", LevelChoices(), QualityLevels),
            new QualityDef("untested", "pom_quality", "Parallax (POM)", LevelChoices(), QualityLevels),
            new QualityDef("picture", "draw_scale", "Distância de desenho",
                PercentChoices(new string[] { "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%", "125%", "150%" }),
                DrawPresetValues),
            new QualityDef("untested", "grass_lod", "Grama (distância)", GrassChoices(), GrassPresetValues),
            new QualityDef("picture", "crowd_density", "Pedestres (densidade)",
                PercentChoices(new string[] { "0%", "10%", "25%", "40%", "50%", "65%", "75%", "85%", "100%", "125%", "150%" }),
                DensityPresetValues),
            new QualityDef("picture", "traffic_density", "Trânsito (densidade)",
                PercentChoices(new string[] { "0%", "10%", "25%", "40%", "50%", "65%", "75%", "85%", "100%", "125%", "150%" }),
                DensityPresetValues)
        };

        private volatile bool _running = false;
        private volatile bool _stopRequested = false;
        private Process _gameProc = null;
        private Process _overlayProc = null;
        private readonly object _procLock = new object();

        public LauncherForm()
        {
            Text = "Vybora";
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(920, 620);
            BackColor = LTheme.Ink;
            ForeColor = LTheme.Texto;
            Font = LTheme.Ui(9f, false);
            DoubleBuffered = true;
            try
            {
                if (File.Exists(_cfg.LogoPath))
                {
                    using (Bitmap tmp = new Bitmap(_cfg.LogoPath))
                    {
                        _logo = new Bitmap(tmp);
                    }
                }
            }
            catch { _logo = null; }

            _cfg.LoadSetup();
            _cfg.Profile = _cfg.DetectProfile();
            BuildUi();
            LoadFields();
            RefreshValidation();
            Log("Vybora 1.0.6");
            Log("Overlay: " + _cfg.OverlayExe);
            if (!File.Exists(_cfg.OverlayExe)) Log("Overlay não encontrado em dist\\VyboraOverlay.exe.", true);
            if (!File.Exists(_cfg.HookDll)) Log("Hook VyboraHook.dll não encontrado em dist\\.", true);
        }

        private void BuildUi()
        {
            _header = new Panel();
            _header.Dock = DockStyle.Top;
            _header.Height = 104;
            _header.Paint += HeaderPaint;
            Controls.Add(_header);

            _footer = new Panel();
            _footer.Dock = DockStyle.Bottom;
            _footer.Height = 140;
            _footer.Paint += FooterPaint;
            Controls.Add(_footer);

            _body = new Panel();
            _body.Dock = DockStyle.Fill;
            _body.BackColor = LTheme.Ink2;
            _body.AutoScroll = true;
            _body.Paint += BodyPaint;
            Controls.Add(_body);
            _body.BringToFront();

            Label titleLog = new Label();
            titleLog.Text = "REGISTRO";
            titleLog.ForeColor = LTheme.Muted;
            titleLog.Font = LTheme.Ui(8f, true);
            titleLog.AutoSize = true;
            titleLog.Location = new Point(14, 8);
            titleLog.BackColor = Color.FromArgb(7, 6, 13);
            _footer.Controls.Add(titleLog);

            _logBox = new LogView();
            _logBox.Location = new Point(14, 27);
            _logBox.Size = new Size(892, 104);
            _logBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            _footer.Controls.Add(_logBox);

            // ---- Body controls (fixed 920 width) ----
            Label sec1 = MakeSection("PASTA DO JOGO (GTA VI)", 30, 14);
            _body.Controls.Add(sec1);
            Label l1 = MakeFieldLabel("Pasta do GTA VI", 30, 42);
            _body.Controls.Add(l1);

            _gameBox = new PathBox();
            _gameBox.Location = new Point(188, 38);
            _gameBox.Size = new Size(552, 38);
            _gameBox.TextChanged2 += delegate { RefreshValidation(); };
            _body.Controls.Add(_gameBox);

            _browseGame = new VyboraButton();
            _browseGame.Text = "PROCURAR";
            _browseGame.Style = VyboraButton.BtnStyle.Secondary;
            _browseGame.Font = LTheme.Ui(8.5f, true);
            _browseGame.Location = new Point(750, 38);
            _browseGame.Size = new Size(140, 38);
            _browseGame.Click += delegate { BrowseGame(); };
            _body.Controls.Add(_browseGame);

            _gameStatus = new Label();
            _gameStatus.AutoSize = false;
            _gameStatus.Location = new Point(188, 80);
            _gameStatus.Size = new Size(702, 20);
            _gameStatus.Font = LTheme.Ui(8.5f, false);
            _gameStatus.BackColor = Color.Transparent;
            _gameStatus.ForeColor = LTheme.Muted;
            _body.Controls.Add(_gameStatus);

            Label sec2 = MakeSection("INSTALAÇÃO VYBORA", 30, 112);
            _body.Controls.Add(sec2);
            Label l2 = MakeFieldLabel("Pasta do Vybora", 30, 140);
            _body.Controls.Add(l2);

            _pre3Box = new PathBox();
            _pre3Box.Location = new Point(188, 136);
            _pre3Box.Size = new Size(552, 38);
            _pre3Box.TextChanged2 += delegate { RefreshValidation(); };
            _body.Controls.Add(_pre3Box);

            _browsePre3 = new VyboraButton();
            _browsePre3.Text = "PROCURAR";
            _browsePre3.Style = VyboraButton.BtnStyle.Secondary;
            _browsePre3.Font = LTheme.Ui(8.5f, true);
            _browsePre3.Location = new Point(750, 136);
            _browsePre3.Size = new Size(140, 38);
            _browsePre3.Click += delegate { BrowsePre3(); };
            _body.Controls.Add(_browsePre3);

            _pre3Status = new Label();
            _pre3Status.AutoSize = false;
            _pre3Status.Location = new Point(188, 178);
            _pre3Status.Size = new Size(702, 20);
            _pre3Status.Font = LTheme.Ui(8.5f, false);
            _pre3Status.BackColor = Color.Transparent;
            _pre3Status.ForeColor = LTheme.Muted;
            _body.Controls.Add(_pre3Status);

            _advBtn = new VyboraButton();
            _advBtn.Text = "AVANÇADO +";
            _advBtn.Style = VyboraButton.BtnStyle.Ghost;
            _advBtn.Font = LTheme.Ui(8.5f, true);
            _advBtn.Location = new Point(28, 204);
            _advBtn.Size = new Size(146, 30);
            _advBtn.Click += delegate { ToggleAdvanced(); };
            _body.Controls.Add(_advBtn);

            _hintLabel = new Label();
            _hintLabel.AutoSize = false;
            _hintLabel.Location = new Point(188, 207);
            _hintLabel.Size = new Size(700, 24);
            _hintLabel.Font = LTheme.Ui(8.3f, false);
            _hintLabel.ForeColor = LTheme.Muted;
            _hintLabel.BackColor = Color.Transparent;
            _hintLabel.Text = "O opcional (cache) fica em AVANÇADO. O hook Vybora é instalado automaticamente em core\\mods.";
            _body.Controls.Add(_hintLabel);

            _advPanel = new Panel();
            _advPanel.Location = new Point(30, 238);
            _advPanel.Size = new Size(860, 58);
            _advPanel.BackColor = Color.Transparent;
            _advPanel.Visible = false;
            Label lc = MakeFieldLabel("Cache (opcional)", 0, 8);
            _advPanel.Controls.Add(lc);
            _cacheBox = new PathBox();
            _cacheBox.Location = new Point(158, 4);
            _cacheBox.Size = new Size(580, 34);
            _advPanel.Controls.Add(_cacheBox);
            _browseCache = new VyboraButton();
            _browseCache.Text = "PROCURAR";
            _browseCache.Style = VyboraButton.BtnStyle.Secondary;
            _browseCache.Font = LTheme.Ui(8f, true);
            _browseCache.Location = new Point(750, 4);
            _browseCache.Size = new Size(110, 34);
            _browseCache.Click += delegate { BrowseCache(); };
            _advPanel.Controls.Add(_browseCache);
            Label hl = new Label();
            hl.AutoSize = false;
            hl.Location = new Point(158, 39);
            hl.Size = new Size(700, 18);
            hl.Font = LTheme.Ui(8f, false);
            hl.ForeColor = LTheme.Muted;
            hl.BackColor = Color.Transparent;
            hl.Text = "Vazio = <pasta do Vybora>\\cache. Logs e resultados ficam em <projeto>\\results.";
            _advPanel.Controls.Add(hl);
            _body.Controls.Add(_advPanel);

            // ---- Presets de qualidade ----
            _tip = new ToolTip();
            _tip.AutoPopDelay = 8000;
            _tip.InitialDelay = 250;
            _tip.ReshowDelay = 100;
            _qualityPanel = new Panel();
            _qualityPanel.Size = new Size(860, 94);
            _qualityPanel.BackColor = Color.Transparent;
            _body.Controls.Add(_qualityPanel);

            Label secQual = MakeSection("PRESETS DE QUALIDADE", 0, 0);
            _qualityPanel.Controls.Add(secQual);

            int[] presetX = new int[] { 0, 172, 344, 516, 688 };
            for (int i = 0; i < Presets.Length; i++)
            {
                string pid = Presets[i][0];
                VyboraButton pb = new VyboraButton();
                pb.Text = Presets[i][1];
                pb.Style = VyboraButton.BtnStyle.Secondary;
                pb.Font = LTheme.Ui(10f, true);
                pb.Location = new Point(presetX[i], 24);
                pb.Size = new Size(166, 40);
                pb.Click += delegate { if (!_loading) ApplyPreset(pid); };
                _qualityPanel.Controls.Add(pb);
                _presetBtns[pid] = pb;
                _tip.SetToolTip(pb, PresetTooltip(i));
            }

            _manualBtn = new VyboraButton();
            _manualBtn.Text = "MANUAL ▼";
            _manualBtn.Style = VyboraButton.BtnStyle.Secondary;
            _manualBtn.Font = LTheme.Ui(10f, true);
            _manualBtn.Location = new Point(presetX[4], 24);
            _manualBtn.Size = new Size(166, 40);
            _manualBtn.Click += delegate { if (!_loading) ToggleManual(); };
            _qualityPanel.Controls.Add(_manualBtn);
            _tip.SetToolTip(_manualBtn, "Ajuste manual: combine qualquer valor por opção (baixo, médio, alto, ultra, padrão). Salva em settings.ini ao selecionar.");

            _presetStatus = new Label();
            _presetStatus.AutoSize = false;
            _presetStatus.Location = new Point(0, 72);
            _presetStatus.Size = new Size(860, 20);
            _presetStatus.Font = LTheme.Ui(8.5f, false);
            _presetStatus.ForeColor = LTheme.Muted;
            _presetStatus.BackColor = Color.Transparent;
            _qualityPanel.Controls.Add(_presetStatus);

            // ---- Ajuste manual (combinação livre, por opção) ----
            _manualPanel = new Panel();
            _manualPanel.Size = new Size(860, 258);
            _manualPanel.BackColor = Color.Transparent;
            _manualPanel.Visible = false;
            _body.Controls.Add(_manualPanel);

            Label secManual = MakeSection("AJUSTE MANUAL — ESCOLHA CADA OPÇÃO (SALVO AO SELECIONAR)", 0, 0);
            _manualPanel.Controls.Add(secManual);

            for (int i = 0; i < QualityDefs.Length; i++)
            {
                QualityDef def = QualityDefs[i];
                int col = i % 4;
                int row = i / 4;
                int x = col * 217;
                int y = 22 + row * 46;
                Label ql = MakeSmallLabel(def.Label, x, y, 207);
                ql.Font = LTheme.Ui(8f, true);
                ql.Height = 15;
                _manualPanel.Controls.Add(ql);
                DarkCombo qc = new DarkCombo();
                qc.Location = new Point(x, y + 15);
                qc.Size = new Size(207, 28);
                for (int c = 0; c < def.Choices.Length; c++)
                    qc.Items.Add(new ComboItem(def.Choices[c].Text, def.Choices[c].Value));
                QualityDef capturedDef = def;
                DarkCombo capturedCombo = qc;
                qc.SelectedIndexChanged += delegate { if (!_loading) OnQualityChanged(capturedDef, capturedCombo); };
                _manualPanel.Controls.Add(qc);
                _qualityCombos[def.Key] = qc;
                _qualityComboList.Add(qc);
                _tip.SetToolTip(qc, def.Label + " (" + def.Key + ")");
            }

            // ---- Upscale + RENDER + EXIBIÇÃO ----
            _upscalePanel = new Panel();
            _upscalePanel.Size = new Size(860, 58);
            _upscalePanel.BackColor = Color.Transparent;
            _body.Controls.Add(_upscalePanel);

            Label secUp = MakeSection("UPSCALE", 0, 0);
            _upscalePanel.Controls.Add(secUp);

            _upscaleSwitch = new VyboraSwitch();
            _upscaleSwitch.Location = new Point(0, 22);
            _upscaleSwitch.Size = new Size(200, 32);
            _upscaleSwitch.CheckedChanged += delegate { if (!_loading) OnUpscaleToggled(); };
            _upscalePanel.Controls.Add(_upscaleSwitch);

            _upscaleHint = new Label();
            _upscaleHint.AutoSize = false;
            _upscaleHint.Location = new Point(214, 22);
            _upscaleHint.Size = new Size(646, 34);
            _upscaleHint.Font = LTheme.Ui(8.3f, false);
            _upscaleHint.ForeColor = LTheme.Muted;
            _upscaleHint.BackColor = Color.Transparent;
            _upscalePanel.Controls.Add(_upscaleHint);

            _renderPanel = new Panel();
            _renderPanel.Size = new Size(860, 72);
            _renderPanel.BackColor = Color.Transparent;
            _body.Controls.Add(_renderPanel);

            Label secRender = MakeSection("RENDER", 0, 0);
            _renderPanel.Controls.Add(secRender);

            Label lr1 = MakeSmallLabel("Upscaler", 0, 20, 270);
            _renderPanel.Controls.Add(lr1);
            _upscalerCombo = CreateCombo(0, 38, 270, new ComboItem[] {
                new ComboItem("FSR (recomendado)", "fsr"),
                new ComboItem("XeSS", "xess"),
                new ComboItem("DLSS", "dlss")
            });
            _renderPanel.Controls.Add(_upscalerCombo);

            Label lr2 = MakeSmallLabel("Qualidade do upscaler", 292, 20, 270);
            _renderPanel.Controls.Add(lr2);
            _scalerModeCombo = CreateCombo(292, 38, 270, new ComboItem[] {
                new ComboItem("Nativo (1,00)", "native"),
                new ComboItem("Ultra qualidade (0,77)", "ultra quality"),
                new ComboItem("Qualidade (0,67)", "quality"),
                new ComboItem("Balanceado (0,58)", "balanced"),
                new ComboItem("Desempenho (0,50)", "performance"),
                new ComboItem("Ultra desempenho (0,33)", "ultra performance")
            });
            _renderPanel.Controls.Add(_scalerModeCombo);

            Label lr3 = MakeSmallLabel("Nitidez do upscaler", 584, 20, 276);
            _renderPanel.Controls.Add(lr3);
            _sharpeningCombo = CreateCombo(584, 38, 276, SharpeningItems());
            _renderPanel.Controls.Add(_sharpeningCombo);

            _displayPanel = new Panel();
            _displayPanel.Size = new Size(860, 72);
            _displayPanel.BackColor = Color.Transparent;
            _body.Controls.Add(_displayPanel);

            Label secDisp = MakeSection("EXIBIÇÃO", 0, 0);
            _displayPanel.Controls.Add(secDisp);

            Label ld1 = MakeSmallLabel("Resolução", 0, 20, 270);
            _displayPanel.Controls.Add(ld1);
            _resolutionCombo = CreateCombo(0, 38, 270, ResolutionItems());
            _displayPanel.Controls.Add(_resolutionCombo);

            Label ld2 = MakeSmallLabel("Modo de exibição", 292, 20, 270);
            _displayPanel.Controls.Add(ld2);
            _displayModeCombo = CreateCombo(292, 38, 270, new ComboItem[] {
                new ComboItem("Padrão do título (default)", "default"),
                new ComboItem("Sem bordas (recomendado)", "borderless"),
                new ComboItem("Janela padrão", "windowed")
            });
            _displayPanel.Controls.Add(_displayModeCombo);

            Label dispHint = new Label();
            dispHint.AutoSize = false;
            dispHint.Location = new Point(584, 40);
            dispHint.Size = new Size(276, 32);
            dispHint.Font = LTheme.Ui(8.3f, false);
            dispHint.ForeColor = LTheme.Muted;
            dispHint.BackColor = Color.Transparent;
            dispHint.Text = "Salvo ao selecionar.\r\nResolução aplicada ao reiniciar o jogo.";
            _displayPanel.Controls.Add(dispHint);

            _playBtn = new VyboraButton();
            _playBtn.Text = "JOGAR";
            _playBtn.Style = VyboraButton.BtnStyle.Primary;
            _playBtn.Font = LTheme.Ui(12.5f, true);
            _playBtn.Location = new Point(660, 306);
            _playBtn.Size = new Size(230, 46);
            _playBtn.Click += delegate { OnPlay(); };
            _body.Controls.Add(_playBtn);

            _logsBtn = new VyboraButton();
            _logsBtn.Text = "PASTA DE LOGS";
            _logsBtn.Style = VyboraButton.BtnStyle.Secondary;
            _logsBtn.Font = LTheme.Ui(8.5f, true);
            _logsBtn.Location = new Point(520, 306);
            _logsBtn.Size = new Size(128, 46);
            _logsBtn.Click += delegate { OpenLogsFolder(); };
            _body.Controls.Add(_logsBtn);

            _footHint = new Label();
            _footHint.AutoSize = false;
            _footHint.Location = new Point(30, 306);
            _footHint.Size = new Size(475, 48);
            _footHint.Font = LTheme.Ui(8.5f, false);
            _footHint.ForeColor = LTheme.Muted;
            _footHint.BackColor = Color.Transparent;
            _footHint.Text = "Aponte a pasta do GTA VI e clique em JOGAR.\r\nO jogo abre com o overlay Vybora: F9 painel de desempenho, F10 menu de configurações.";
            _body.Controls.Add(_footHint);
        }

        private static ComboItem[] SharpeningItems()
        {
            List<ComboItem> l = new List<ComboItem>();
            l.Add(new ComboItem("Desligado (off)", "off"));
            string[] vals = new string[] { "0.1", "0.2", "0.3", "0.4", "0.5", "0.6", "0.7", "0.8", "0.9", "1" };
            for (int i = 0; i < vals.Length; i++) l.Add(new ComboItem(vals[i], vals[i]));
            return l.ToArray();
        }

        private static ComboItem[] ResolutionItems()
        {
            string[] vals = new string[] {
                "1920x1080", "1280x720", "1664x936", "1280x800", "1680x1050", "1920x1200",
                "2560x1440", "2560x1600", "3440x1440", "2560x1080", "3840x2160", "3840x2400",
                "3840x1600", "5120x1440"
            };
            List<ComboItem> l = new List<ComboItem>();
            for (int i = 0; i < vals.Length; i++)
                l.Add(new ComboItem(vals[i] + (i == 0 ? " (16:9)" : ""), vals[i]));
            return l.ToArray();
        }

        private static string PresetTooltip(int presetIndex)
        {
            string[] p = Presets[presetIndex];
            string level = presetIndex == 0 ? "baixo (low)" : presetIndex == 1 ? "médio (medium)" : presetIndex == 2 ? "alto (high)" : "ultra (ultra)";
            return "Preset " + p[1] + ": " + p[2] + ". Aplica 20 opções (textura, streaming, SSS, cabelo, pelagem, sombras, iluminação, " +
                "GI, reflexos, espelhos, volumétricos, água, partículas, vegetação, POM, LOD/desenho, grama e densidades) com qualidade geral " +
                level + " e salva em settings.ini ao clicar.";
        }

        private Label MakeSmallLabel(string text, int x, int y, int w)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.Text = text;
            l.Font = LTheme.Ui(8.3f, false);
            l.ForeColor = LTheme.Muted;
            l.BackColor = Color.Transparent;
            l.Location = new Point(x, y);
            l.Size = new Size(w, 17);
            return l;
        }

        private DarkCombo CreateCombo(int x, int y, int w, ComboItem[] items)
        {
            DarkCombo c = new DarkCombo();
            c.Location = new Point(x, y);
            c.Size = new Size(w, 30);
            for (int i = 0; i < items.Length; i++) c.Items.Add(items[i]);
            c.SelectedIndexChanged += delegate { if (!_loading) OnComboChanged(c); };
            return c;
        }

        private Label MakeSection(string text, int x, int y)
        {
            Label l = new Label();
            l.AutoSize = true;
            l.Text = text;
            l.ForeColor = LTheme.Ciano;
            l.Font = LTheme.Ui(8.5f, true);
            l.Location = new Point(x, y);
            l.BackColor = Color.Transparent;
            return l;
        }

        private Label MakeFieldLabel(string text, int x, int y)
        {
            Label l = new Label();
            l.AutoSize = false;
            l.Text = text;
            l.ForeColor = LTheme.Texto;
            l.Font = LTheme.Ui(9.5f, false);
            l.Location = new Point(x, y);
            l.Size = new Size(155, 24);
            l.BackColor = Color.Transparent;
            return l;
        }

        private void BodyPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (SolidBrush b = new SolidBrush(LTheme.Ink2)) g.FillRectangle(b, _body.ClientRectangle);
            using (SolidBrush glow = new SolidBrush(Color.FromArgb(18, 168, 85, 247)))
                g.FillEllipse(glow, _body.Width - 340, -150, 520, 360);
        }

        private void HeaderPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            int w = _header.Width, h = _header.Height;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using (LinearGradientBrush bg = new LinearGradientBrush(new Rectangle(0, 0, w, h), Color.FromArgb(11, 7, 22), Color.FromArgb(44, 19, 78), 0f))
                g.FillRectangle(bg, 0, 0, w, h);
            using (SolidBrush gl1 = new SolidBrush(Color.FromArgb(55, 168, 85, 247))) g.FillEllipse(gl1, w - 330, -170, 440, 340);
            using (SolidBrush gl2 = new SolidBrush(Color.FromArgb(40, 255, 45, 120))) g.FillEllipse(gl2, w - 560, 10, 240, 220);
            using (Pen grid = new Pen(Color.FromArgb(16, 246, 241, 255), 1f))
            {
                for (int x = 0; x < w; x += 76) g.DrawLine(grid, x, 0, x, h);
                for (int y = 0; y < h; y += 76) g.DrawLine(grid, 0, y, w, y);
            }
            // logo
            RectangleF logoR = new RectangleF(26, 20, 64, 64);
            if (_logo != null)
            {
                LTheme.FillRound(g, logoR.X - 4, logoR.Y - 4, logoR.Width + 8, logoR.Height + 8, 14f, Color.FromArgb(210, 11, 7, 22));
                float ar = (float)_logo.Width / Math.Max(1, _logo.Height);
                float dw = logoR.Width, dh = logoR.Width / ar;
                if (dh > logoR.Height) { dh = logoR.Height; dw = logoR.Height * ar; }
                float dx = logoR.X + (logoR.Width - dw) / 2f, dy = logoR.Y + (logoR.Height - dh) / 2f;
                g.DrawImage(_logo, new RectangleF(dx, dy, dw, dh));
            }
            else
            {
                using (GraphicsPath p = LTheme.RoundRect(logoR.X, logoR.Y, logoR.Width, logoR.Height, 14f))
                using (LinearGradientBrush b = new LinearGradientBrush(new RectangleF(logoR.X, logoR.Y, logoR.Width, logoR.Height), LTheme.Roxo, LTheme.Rosa, 45f))
                    g.FillPath(b, p);
                LTheme.DrawTextCenter(g, "V", LTheme.Title(34f), Color.White, logoR);
            }
            // title
            Font fTitle = LTheme.Title(32f);
            using (SolidBrush b = new SolidBrush(LTheme.Texto)) g.DrawString("Vybora", fTitle, b, 102f, 18f);
            float tw = g.MeasureString("Vybora", fTitle).Width;
            RectangleF pill = new RectangleF(102f + tw + 6f, 33f, 86f, 22f);
            using (GraphicsPath pp = LTheme.RoundRect(pill.X, pill.Y, pill.Width, pill.Height, 6f))
            using (LinearGradientBrush pb = new LinearGradientBrush(pill, LTheme.Rosa, Color.FromArgb(255, 92, 155), 0f))
                g.FillPath(pb, pp);
            LTheme.DrawTextCenter(g, "LAUNCHER", LTheme.Ui(7.6f, true), Color.White, pill);
            using (SolidBrush b = new SolidBrush(LTheme.Muted))
                g.DrawString("Launcher portátil  ·  F9 / F10", LTheme.Ui(9.5f, false), b, 104f, 64f);

            // right pills
            RectangleF rp = new RectangleF(w - 252f, 26f, 222f, 30f);
            LTheme.FillRound(g, rp.X, rp.Y, rp.Width, rp.Height, 15f, Color.FromArgb(170, 15, 10, 32));
            LTheme.OutlineRound(g, rp.X, rp.Y, rp.Width, rp.Height, 15f, 1f, Color.FromArgb(140, LTheme.Roxo));
            LTheme.DrawTextCenter(g, "F9 painel  ·  F10 menu", LTheme.Ui(8.8f, true), LTheme.Ciano, rp);
            LTheme.DrawTextRight(g, "sem instalação · só apontar as pastas", LTheme.Ui(8f, false), LTheme.Muted, new RectangleF(w - 320f, 62f, 290f, 24f));

            using (LinearGradientBrush line = new LinearGradientBrush(new Rectangle(0, h - 2, w, 2), LTheme.Roxo, LTheme.Rosa, 0f))
                g.FillRectangle(line, 0, h - 2, w, 2);
        }

        private void FooterPaint(object sender, PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            using (SolidBrush b = new SolidBrush(Color.FromArgb(7, 6, 13))) g.FillRectangle(b, _footer.ClientRectangle);
            using (LinearGradientBrush line = new LinearGradientBrush(new Rectangle(0, 0, _footer.Width, 1), Color.FromArgb(60, 168, 85, 247), Color.FromArgb(60, 255, 45, 120), 0f))
                g.FillRectangle(line, 0, 0, _footer.Width, 1);
        }

        private void LoadFields()
        {
            _pre3Box.Text = _cfg.Pre3Root ?? "";
            _gameBox.Text = _cfg.GameDir ?? "";
            _cacheBox.Text = _cfg.CacheDir ?? "";
        }

        private void RefreshValidation()
        {
            string pre3 = LauncherConfig.ResolvePre3Root(_pre3Box.Text);
            bool pre3Ok = pre3 != null;
            _pre3Box.Invalid = _pre3Box.Text.Trim().Length > 0 && !pre3Ok;
            if (pre3Ok)
            {
                _pre3Status.Text = "core\\vodka.exe encontrado";
                _pre3Status.ForeColor = LTheme.Ok;
            }
            else
            {
                _pre3Status.Text = _pre3Box.Text.Trim().Length == 0 ? "Informe a pasta do Vybora (contém core\\vodka.exe)." : "core\\vodka.exe não encontrado nesta pasta.";
                _pre3Status.ForeColor = _pre3Box.Text.Trim().Length == 0 ? LTheme.Muted : LTheme.Erro;
            }
            string title = LauncherConfig.ResolveTitlePath(_gameBox.Text);
            bool gameOk = title != null;
            _gameBox.Invalid = _gameBox.Text.Trim().Length > 0 && !gameOk;
            if (gameOk)
            {
                _gameStatus.Text = "Executável encontrado: " + Path.GetFileName(title);
                _gameStatus.ForeColor = LTheme.Ok;
            }
            else
            {
                _gameStatus.Text = _gameBox.Text.Trim().Length == 0 ? "Informe a pasta do GTA VI (contém game_scarlett_master.exe)." : "game_scarlett_master.exe não encontrado nesta pasta.";
                _gameStatus.ForeColor = _gameBox.Text.Trim().Length == 0 ? LTheme.Muted : LTheme.Erro;
            }
            bool filesOk = File.Exists(_cfg.OverlayExe);
            _playBtn.Enabled = !_running && pre3Ok && gameOk && filesOk;
            if (!filesOk)
            {
                _hintLabel.Text = "Overlay não encontrado em dist\\VyboraOverlay.exe. Rode scripts\\build.ps1 ou extraia o pacote completo.";
                _hintLabel.ForeColor = LTheme.Erro;
            }
            else
            {
                _hintLabel.Text = "O hook Vybora é instalado automaticamente em core\\mods. O opcional (cache) fica em AVANÇADO.";
                _hintLabel.ForeColor = LTheme.Muted;
            }
            UpdatePlayButton();
            SetConfigControlsEnabled(pre3Ok && !_running);
            if (pre3Ok && !_loading)
            {
                string profDir = ResolveProfileDir();
                if (!string.IsNullOrEmpty(profDir) && !string.Equals(profDir, _loadedProfileDir, StringComparison.OrdinalIgnoreCase))
                    LoadConfigUi();
            }
        }

        private void BrowseGame()
        {
            string chosen = BrowseFolder("Selecione a pasta do GTA VI (onde está game_scarlett_master.exe)", LauncherConfig.ResolveTitlePath(_gameBox.Text));
            if (chosen != null)
            {
                _gameBox.Text = chosen;
                string t = LauncherConfig.ResolveTitlePath(chosen);
                if (t == null)
                    MessageBox.Show(this, "Não encontrei game_scarlett_master.exe nessa pasta.\r\nEscolha a pasta que contém o executável do jogo ou cole o caminho completo do .exe no campo.", "Vybora", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BrowsePre3()
        {
            string chosen = BrowseFolder("Selecione a pasta do Vybora (onde está core\\vodka.exe)", LauncherConfig.ResolvePre3Root(_pre3Box.Text));
            if (chosen != null)
            {
                _pre3Box.Text = chosen;
                string r = LauncherConfig.ResolvePre3Root(chosen);
                if (r == null)
                    MessageBox.Show(this, "Não encontrei core\\vodka.exe nessa pasta.\r\nEscolha a pasta do Vybora (a que contém a subpasta core).", "Vybora", MessageBoxButtons.OK, MessageBoxIcon.Information);
                else if (_cacheBox.Text.Trim().Length == 0)
                {
                    // deixa vazio = cache padrao
                }
            }
        }

        private void BrowseCache()
        {
            string start = LauncherConfig.StripQuotes(_cacheBox.Text);
            if (!Directory.Exists(start))
            {
                string pre3 = LauncherConfig.ResolvePre3Root(_pre3Box.Text);
                if (pre3 != null) start = pre3;
            }
            string chosen = BrowseFolder("Selecione a pasta de cache (opcional)", Directory.Exists(start) ? start : null);
            if (chosen != null) _cacheBox.Text = chosen;
        }

        private string BrowseFolder(string description, string initial)
        {
            using (FolderBrowserDialog dlg = new FolderBrowserDialog())
            {
                dlg.Description = description;
                dlg.ShowNewFolderButton = true;
                if (!string.IsNullOrEmpty(initial) && Directory.Exists(initial)) dlg.SelectedPath = initial;
                if (dlg.ShowDialog(this) == DialogResult.OK) return dlg.SelectedPath;
            }
            return null;
        }

        private void ToggleAdvanced()
        {
            _advPanel.Visible = !_advPanel.Visible;
            _advBtn.Text = _advPanel.Visible ? "AVANÇADO -" : "AVANÇADO +";
            LayoutPanels();
        }

        private void UpdatePlayButton()
        {
            if (_playBtn == null) return;
            if (_running) { _playBtn.Text = "JOGO EM EXECUÇÃO"; return; }
            _playBtn.Text = _dirty ? "APLICAR E JOGAR" : "JOGAR";
        }

        private void SetConfigControlsEnabled(bool enabled)
        {
            if (_upscaleSwitch != null) _upscaleSwitch.Enabled = enabled;
            if (_manualBtn != null) _manualBtn.Enabled = enabled;
            try
            {
                foreach (KeyValuePair<string, VyboraButton> kv in _presetBtns) kv.Value.Enabled = enabled;
            }
            catch { }
            for (int i = 0; i < _qualityComboList.Count; i++) if (_qualityComboList[i] != null) _qualityComboList[i].Enabled = enabled;
            DarkCombo[] combos = new DarkCombo[] { _upscalerCombo, _scalerModeCombo, _sharpeningCombo, _resolutionCombo, _displayModeCombo };
            for (int i = 0; i < combos.Length; i++) if (combos[i] != null) combos[i].Enabled = enabled;
            if (_upscaleHint != null)
            {
                if (!enabled) _upscaleHint.Text = _running
                    ? "Jogo em execução: feche o jogo para alterar presets e upscale."
                    : "Configure a pasta do Vybora (com core\\vodka.exe) para usar presets e upscale.";
                else UpdateUpscaleHint();
            }
        }

        private void UpdateUpscaleHint()
        {
            if (_upscaleHint == null || _upscaleSwitch == null) return;
            Color color = LTheme.Muted;
            if (_upscaleSwitch.Checked)
            {
                string sel = CurrentComboValue(_upscalerCombo, "fsr");
                if (IsUpscalerAvailable(sel))
                {
                    _upscaleHint.Text = "Ativado: RENDER e EXIBIÇÃO abertos abaixo. Upscaler = " + sel + " salvo em settings.ini.";
                }
                else
                {
                    string fb = FirstAvailableUpscaler();
                    if (fb != null)
                    {
                        _upscaleHint.Text = "Ativado: " + sel + " indisponível (" + UpscalerUnavailableReason(sel) + "); o jogo usará " + fb + " automaticamente. Selecione " + fb + " para corrigir settings.ini.";
                        color = LTheme.Ok;
                    }
                    else
                    {
                        _upscaleHint.Text = "Ativado: " + sel + " indisponível (" + UpscalerUnavailableReason(sel) + ") e sem FSR em core\\fsr; o jogo usará o upscaler próprio do título.";
                        color = LTheme.Erro;
                    }
                }
            }
            else
            {
                _upscaleHint.Text = "Desativado: upscaler = off salvo em settings.ini. RENDER oculto; EXIBIÇÃO (resolução e modo) continua aberta abaixo.";
            }
            _upscaleHint.ForeColor = color;
        }

        private static string CurrentComboValue(DarkCombo combo, string fallback)
        {
            ComboItem it = combo != null ? combo.SelectedItem as ComboItem : null;
            return it != null ? it.Value : fallback;
        }

        private string ResolveCurrentPre3Root()
        {
            string pre = null;
            try { pre = LauncherConfig.ResolvePre3Root(_pre3Box != null ? _pre3Box.Text : null); } catch { }
            if (string.IsNullOrEmpty(pre)) pre = _cfg.Pre3Root;
            return pre;
        }

        private string ResolveCurrentLauncherIni()
        {
            string pre = ResolveCurrentPre3Root();
            if (string.IsNullOrEmpty(pre)) return null;
            string prof = _cfg.Profile;
            if (string.IsNullOrEmpty(prof)) prof = "7952987A";
            return Path.Combine(pre, "data", prof, "vybora-launcher.ini");
        }

        private static bool FileExistsSafe(string path)
        {
            try { return !string.IsNullOrEmpty(path) && File.Exists(path); }
            catch { return false; }
        }

        private static string ReadIniOverrideSafe(string launcherIni, string key)
        {
            if (string.IsNullOrEmpty(launcherIni)) return null;
            try { return LauncherConfig.ReadIniKey(launcherIni, key); }
            catch { return null; }
        }

        private static bool IsFsrUpscalerAvailableIn(string coreDir)
        {
            if (string.IsNullOrEmpty(coreDir)) return false;
            string dir = Path.Combine(coreDir, "fsr");
            return FileExistsSafe(Path.Combine(dir, "amd_fidelityfx_loader_dx12.dll"))
                && FileExistsSafe(Path.Combine(dir, "amd_fidelityfx_upscaler_dx12.dll"));
        }

        private static bool IsFsrFrameGenAvailableIn(string coreDir)
        {
            if (string.IsNullOrEmpty(coreDir)) return false;
            string dir = Path.Combine(coreDir, "fsr");
            return FileExistsSafe(Path.Combine(dir, "amd_fidelityfx_loader_dx12.dll"))
                && FileExistsSafe(Path.Combine(dir, "amd_fidelityfx_framegeneration_dx12.dll"));
        }

        private static bool HasNgxCoreIn(string coreDir)
        {
            if (string.IsNullOrEmpty(coreDir)) return false;
            return FileExistsSafe(Path.Combine(coreDir, "_nvngx.dll"))
                || FileExistsSafe(Path.Combine(coreDir, "nvngx.dll"));
        }

        private static bool IsUpscalerAvailableIn(string id, string pre3Root, string launcherIni)
        {
            if (string.IsNullOrEmpty(pre3Root)) return false;
            string coreDir = Path.Combine(pre3Root, "core");
            string v = (id ?? "").Trim().ToLowerInvariant();
            if (v == "off") return true;
            if (v == "fsr") return IsFsrUpscalerAvailableIn(coreDir);
            if (v == "xess")
            {
                string env = ReadIniOverrideSafe(launcherIni, "LARP_XESS_PATH");
                try
                {
                    string procEnv = Environment.GetEnvironmentVariable("LARP_XESS_PATH");
                    if (!string.IsNullOrEmpty(procEnv)) env = procEnv;
                }
                catch { }
                if (!string.IsNullOrEmpty(env) &&
                    FileExistsSafe(Path.Combine(LauncherConfig.StripQuotes(env), "libxess.dll")))
                    return true;
                return FileExistsSafe(Path.Combine(coreDir, "xess", "libxess.dll"))
                    || FileExistsSafe(Path.Combine(coreDir, "libxess.dll"));
            }
            if (v == "dlss") return HasNgxCoreIn(coreDir);
            return false;
        }

        private static bool IsXessFrameGenAvailableIn(string coreDir)
        {
            if (string.IsNullOrEmpty(coreDir)) return false;
            string dir = Path.Combine(coreDir, "xess");
            return FileExistsSafe(Path.Combine(dir, "libxess_fg.dll"))
                && FileExistsSafe(Path.Combine(dir, "libxell.dll"));
        }

        private static string FirstAvailableUpscalerIn(string pre3Root, string launcherIni)
        {
            string[] order = new string[] { "fsr", "xess", "dlss" };
            for (int i = 0; i < order.Length; i++)
                if (IsUpscalerAvailableIn(order[i], pre3Root, launcherIni)) return order[i];
            return null;
        }

        private static string UpscalerUnavailableReason(string id)
        {
            string v = (id ?? "").Trim().ToLowerInvariant();
            if (v == "xess") return "sem libxess.dll em core\\xess";
            if (v == "dlss") return "sem NGX _nvngx.dll";
            if (v == "fsr") return "sem DLLs em core\\fsr";
            return "não disponível";
        }

        private bool IsUpscalerAvailable(string id)
        {
            return IsUpscalerAvailableIn(id, ResolveCurrentPre3Root(), ResolveCurrentLauncherIni());
        }

        private string FirstAvailableUpscaler()
        {
            return FirstAvailableUpscalerIn(ResolveCurrentPre3Root(), ResolveCurrentLauncherIni());
        }

        private void ToggleManual()
        {
            _manualOpen = !_manualOpen;
            UpdateManualButton();
            LayoutPanels();
            try { _body.AutoScrollPosition = new Point(0, 0); } catch { }
        }

        private void UpdateManualButton()
        {
            if (_manualBtn == null) return;
            _manualBtn.Text = _manualOpen ? "MANUAL ▲" : "MANUAL ▼";
            _manualBtn.Invalidate();
        }

        private void LayoutPanels()
        {
            if (_body == null || _qualityPanel == null) return;
            int qy = _advPanel.Visible ? 304 : 242;
            _qualityPanel.Location = new Point(30, qy);
            int nextY = _qualityPanel.Bottom + 8;
            if (_manualPanel != null)
            {
                _manualPanel.Visible = _manualOpen;
                if (_manualOpen)
                {
                    _manualPanel.Location = new Point(30, nextY);
                    nextY = _manualPanel.Bottom + 8;
                }
            }
            _upscalePanel.Location = new Point(30, nextY);
            bool up = _upscaleSwitch.Checked;
            _renderPanel.Visible = up;
            _renderPanel.Location = new Point(30, _upscalePanel.Bottom + 4);
            int dispY = up ? _renderPanel.Bottom + 4 : _upscalePanel.Bottom + 4;
            _displayPanel.Visible = true;
            _displayPanel.Location = new Point(30, dispY);
            int bottom = _displayPanel.Bottom;
            int rowY = bottom + 14;
            _playBtn.Location = new Point(660, rowY);
            _logsBtn.Location = new Point(520, rowY);
            _footHint.Location = new Point(30, rowY);
            int bodyH = rowY + 46 + 14;

            Rectangle wa = new Rectangle(0, 0, 1920, 1080);
            try { wa = Screen.FromControl(this).WorkingArea; } catch { }
            int wantH = 104 + bodyH + 140;
            int chrome = 39;
            try { chrome = Math.Max(0, Height - ClientSize.Height); } catch { }
            int maxClient = wa.Height > 200 ? wa.Height - chrome - 8 : 0;
            if (maxClient > 0 && wantH > maxClient) wantH = maxClient;
            if (wantH < 520) wantH = 520;

            try { _body.AutoScrollMinSize = new Size(0, bodyH); } catch { }
            if (ClientSize.Width != 920 || ClientSize.Height != wantH)
            {
                SuspendLayout();
                ClientSize = new Size(920, wantH);
                ResumeLayout(false);
            }
            if (Visible)
            {
                try
                {
                    if (Width > wa.Width) Width = wa.Width;
                    if (Height > wa.Height) Height = wa.Height;
                    if (Bottom > wa.Bottom) Top = Math.Max(wa.Top, wa.Bottom - Height);
                    if (Top < wa.Top) Top = wa.Top;
                    if (Left < wa.Left) Left = wa.Left;
                    if (Right > wa.Right) Left = Math.Max(wa.Left, wa.Right - Width);
                }
                catch { }
            }
            _body.Invalidate();
        }

        private string ResolveProfileDir()
        {
            string pre = LauncherConfig.ResolvePre3Root(_pre3Box != null ? _pre3Box.Text : _cfg.Pre3Root);
            if (string.IsNullOrEmpty(pre)) pre = _cfg.Pre3Root;
            if (string.IsNullOrEmpty(pre) || !Directory.Exists(pre)) return null;
            string dataDir = Path.Combine(pre, "data");
            string prof = _cfg.Profile;
            if (string.IsNullOrEmpty(prof) || !Directory.Exists(Path.Combine(dataDir, prof)))
                prof = DetectProfileUnder(dataDir);
            return Path.Combine(dataDir, prof);
        }

        private static string DetectProfileUnder(string dataDir)
        {
            try
            {
                if (Directory.Exists(Path.Combine(dataDir, "7952987A"))) return "7952987A";
                if (Directory.Exists(dataDir))
                {
                    string[] dirs = Directory.GetDirectories(dataDir);
                    for (int i = 0; i < dirs.Length; i++)
                        if (File.Exists(Path.Combine(dirs[i], "settings.ini"))) return Path.GetFileName(dirs[i]);
                    if (dirs.Length > 0) return Path.GetFileName(dirs[0]);
                }
            }
            catch { }
            return "7952987A";
        }

        private static void SelectChoice(DarkCombo combo, string value)
        {
            string v = (value ?? "").Trim();
            if (v.Length == 0) v = "default";
            for (int i = 0; i < combo.Items.Count; i++)
            {
                ComboItem it = combo.Items[i] as ComboItem;
                if (it != null && SameVal(it.Value, v)) { combo.SelectedIndex = i; return; }
            }
            ComboItem custom = new ComboItem(v, v);
            combo.Items.Add(custom);
            combo.SelectedIndex = combo.Items.Count - 1;
        }

        private static bool SameVal(string a, string b)
        {
            string x = (a ?? "").Trim();
            string y = (b ?? "").Trim();
            if (x.Equals(y, StringComparison.OrdinalIgnoreCase)) return true;
            double dx, dy;
            if (double.TryParse(x, NumberStyles.Float, CultureInfo.InvariantCulture, out dx) &&
                double.TryParse(y, NumberStyles.Float, CultureInfo.InvariantCulture, out dy))
                return dx == dy;
            return false;
        }

        private static bool SetIfDiff(IniDocument sd, string section, string key, string value, out string previous)
        {
            previous = sd.Get(section, key, "").Trim();
            sd.Set(section, key, value);
            return !SameVal(previous, value);
        }

        private void RefreshPresetStatus()
        {
            int active = -1;
            for (int p = 0; p < Presets.Length; p++)
            {
                bool match = true;
                for (int i = 0; i < QualityDefs.Length; i++)
                {
                    DarkCombo qc;
                    if (!_qualityCombos.TryGetValue(QualityDefs[i].Key, out qc)) { match = false; break; }
                    ComboItem it = qc.SelectedItem as ComboItem;
                    string cur = it != null ? it.Value : "";
                    if (!SameVal(cur, QualityDefs[i].PresetValues[p])) { match = false; break; }
                }
                if (match) { active = p; break; }
            }
            foreach (KeyValuePair<string, VyboraButton> kv in _presetBtns)
            {
                bool act = active >= 0 && kv.Key.Equals(Presets[active][0], StringComparison.OrdinalIgnoreCase);
                kv.Value.Style = act ? VyboraButton.BtnStyle.Primary : VyboraButton.BtnStyle.Secondary;
                kv.Value.Invalidate();
            }
            if (_manualBtn != null)
            {
                _manualBtn.Style = active < 0 ? VyboraButton.BtnStyle.Primary : VyboraButton.BtnStyle.Secondary;
                UpdateManualButton();
            }
            if (active >= 0)
            {
                _presetStatus.Text = "Ativo: " + Presets[active][1] + " — " + Presets[active][2] + " · settings.ini";
                _presetStatus.ForeColor = LTheme.Ok;
            }
            else
            {
                _presetStatus.Text = "Personalizado — combinação própria salva em settings.ini. Abra MANUAL para ajustar.";
                _presetStatus.ForeColor = LTheme.Muted;
            }
        }

        private void LoadConfigUi()
        {
            string profileDir = ResolveProfileDir();
            if (string.IsNullOrEmpty(profileDir) || !Directory.Exists(profileDir)) return;
            string setIni = Path.Combine(profileDir, "settings.ini");
            string launchIni = Path.Combine(profileDir, "vybora-launcher.ini");
            IniDocument sd = IniDocument.Load(setIni);
            IniDocument ld = IniDocument.Load(launchIni);
            bool newProfile = !string.Equals(_loadedProfileDir, profileDir, StringComparison.OrdinalIgnoreCase);
            _loadedProfileDir = profileDir;
            _cfg.Profile = Path.GetFileName(profileDir.TrimEnd('\\'));

            string upscaler = sd.Get("picture", "upscaler", "fsr").Trim();
            string upMode = sd.Get("picture", "upscaler_mode", "balanced").Trim();
            string sharp = sd.Get("picture", "upscaler_sharpening", "off").Trim();
            string dispMode = sd.Get("picture", "display_mode", "default").Trim();
            bool upOn = upscaler.Length > 0 && !upscaler.Equals("off", StringComparison.OrdinalIgnoreCase);
            string res = ld.Get("", "Resolution", "").Trim();
            if (res.Length == 0 || res.Equals("default", StringComparison.OrdinalIgnoreCase))
            {
                res = sd.Get("picture", "resolution", "1920x1080").Trim();
                if (!IsResolution(res)) res = "1920x1080";
            }
            _loading = true;
            try
            {
                SelectChoice(_upscalerCombo, upOn ? upscaler : "fsr");
                SelectChoice(_scalerModeCombo, upMode.Length > 0 ? upMode : "balanced");
                SelectChoice(_sharpeningCombo, sharp.Length > 0 ? sharp : "off");
                SelectChoice(_resolutionCombo, res);
                SelectChoice(_displayModeCombo, dispMode.Length > 0 ? dispMode : "default");
                _upscaleSwitch.Checked = upOn;
                for (int i = 0; i < QualityDefs.Length; i++)
                {
                    QualityDef def = QualityDefs[i];
                    string qv = sd.Get(def.Section, def.Key, "default").Trim();
                    if (qv.Length == 0) qv = "default";
                    DarkCombo qc;
                    if (_qualityCombos.TryGetValue(def.Key, out qc)) SelectChoice(qc, qv);
                }
            }
            finally { _loading = false; }
            if (upOn && newProfile)
            {
                string req = upscaler.ToLowerInvariant();
                string pre = ResolveCurrentPre3Root();
                if (!IsUpscalerAvailableIn(req, pre, launchIni))
                {
                    string fb = FirstAvailableUpscalerIn(pre, launchIni);
                    if (fb != null)
                        Log("Aviso: settings.ini pede upscaler = " + req + " (" + UpscalerUnavailableReason(req) + "); ao jogar será usado " + fb + " automaticamente. settings.ini não foi alterado.", true);
                    else
                        Log("Aviso: settings.ini pede upscaler = " + req + " (" + UpscalerUnavailableReason(req) + ") e sem FSR em core\\fsr; o jogo usará o upscaler próprio do título.", true);
                }
            }
            UpdateUpscaleHint();
            LayoutPanels();
            RefreshPresetStatus();
        }

        private void ApplyPreset(string id)
        {
            int presetIndex = -1;
            for (int i = 0; i < Presets.Length; i++)
                if (Presets[i][0].Equals(id, StringComparison.OrdinalIgnoreCase)) { presetIndex = i; break; }
            if (presetIndex < 0) return;
            string profileDir = ResolveProfileDir();
            if (string.IsNullOrEmpty(profileDir)) return;
            string setIni = Path.Combine(profileDir, "settings.ini");
            try
            {
                IniDocument sd = IniDocument.Load(setIni);
                bool changed = false;
                int changedCount = 0;
                string prev;
                for (int i = 0; i < QualityDefs.Length; i++)
                {
                    QualityDef def = QualityDefs[i];
                    if (SetIfDiff(sd, def.Section, def.Key, def.PresetValues[presetIndex], out prev))
                    {
                        changed = true;
                        changedCount++;
                    }
                }
                sd.Save();
                _loadedProfileDir = profileDir;
                _loading = true;
                try
                {
                    for (int i = 0; i < QualityDefs.Length; i++)
                    {
                        DarkCombo qc;
                        if (_qualityCombos.TryGetValue(QualityDefs[i].Key, out qc))
                            SelectChoice(qc, QualityDefs[i].PresetValues[presetIndex]);
                    }
                }
                finally { _loading = false; }
                RefreshPresetStatus();
                Log("Preset " + Presets[presetIndex][1] + " salvo em settings.ini (" + QualityDefs.Length + " opções" +
                    (changed ? ", " + changedCount + " alterada(s)" : ", já estava igual") + ").", false);
                _dirty = _dirty || changed;
                UpdatePlayButton();
            }
            catch (Exception ex) { Log("Erro ao salvar preset: " + ex.Message, true); }
        }

        private void OnQualityChanged(QualityDef def, DarkCombo combo)
        {
            if (_loading || def == null || combo == null) return;
            if (string.IsNullOrEmpty(_loadedProfileDir) || !Directory.Exists(_loadedProfileDir)) return;
            ComboItem it = combo.SelectedItem as ComboItem;
            if (it == null) return;
            string val = (it.Value ?? "").Trim();
            if (val.Length == 0) val = "default";
            string setIni = Path.Combine(_loadedProfileDir, "settings.ini");
            try
            {
                IniDocument sd = IniDocument.Load(setIni);
                string prev = sd.Get(def.Section, def.Key, "default").Trim();
                bool changed = !SameVal(prev, val);
                if (changed)
                {
                    sd.Set(def.Section, def.Key, val);
                    sd.Save();
                }
                RefreshPresetStatus();
                if (changed)
                {
                    Log(def.Key + " = " + val + " salvo em settings.ini.", false);
                    _dirty = true;
                    UpdatePlayButton();
                }
            }
            catch (Exception ex) { Log("Erro ao salvar opção: " + ex.Message, true); }
        }

        private void OnUpscaleToggled()
        {
            if (string.IsNullOrEmpty(_loadedProfileDir) || !Directory.Exists(_loadedProfileDir))
            {
                Log("Pasta de configuração do Vybora não encontrada.", true);
                return;
            }
            string setIni = Path.Combine(_loadedProfileDir, "settings.ini");
            string launchIni = Path.Combine(_loadedProfileDir, "vybora-launcher.ini");
            bool on = _upscaleSwitch.Checked;
            try
            {
                IniDocument sd = IniDocument.Load(setIni);
                if (on)
                {
                    string pre = ResolveCurrentPre3Root();
                    string cur = sd.Get("picture", "upscaler", "fsr").Trim().ToLowerInvariant();
                    bool fixedFallback = false;
                    if (cur.Length == 0 || cur.Equals("off", StringComparison.OrdinalIgnoreCase))
                    {
                        cur = FirstAvailableUpscalerIn(pre, launchIni) ?? "fsr";
                        sd.Set("picture", "upscaler", cur);
                    }
                    else if (!IsUpscalerAvailableIn(cur, pre, launchIni))
                    {
                        string fb = FirstAvailableUpscalerIn(pre, launchIni);
                        if (fb != null)
                        {
                            Log("Aviso: upscaler " + cur + " indisponível (" + UpscalerUnavailableReason(cur) + "); trocado para " + fb + " ao ativar.", true);
                            cur = fb;
                            sd.Set("picture", "upscaler", cur);
                            fixedFallback = true;
                        }
                        else
                        {
                            Log("Aviso: upscaler " + cur + " indisponível (" + UpscalerUnavailableReason(cur) + ") e sem FSR em core\\fsr; o jogo usará o upscaler próprio do título.", true);
                        }
                    }
                    string mode = sd.Get("picture", "upscaler_mode", "").Trim();
                    if (mode.Length == 0) { mode = "balanced"; sd.Set("picture", "upscaler_mode", mode); }
                    string sharp = sd.Get("picture", "upscaler_sharpening", "").Trim();
                    if (sharp.Length == 0) { sharp = "off"; sd.Set("picture", "upscaler_sharpening", sharp); }
                    sd.Save();
                    _loading = true;
                    try
                    {
                        SelectChoice(_upscalerCombo, cur);
                        SelectChoice(_scalerModeCombo, mode);
                        SelectChoice(_sharpeningCombo, sharp);
                    }
                    finally { _loading = false; }
                    Log("Upscale ATIVADO — RENDER aberto abaixo; EXIBIÇÃO (resolução e modo) sempre visível. upscaler = " + cur +
                        (fixedFallback ? " (fallback salvo em settings.ini)." : " salvo em settings.ini."), false);
                }
                else
                {
                    sd.Set("picture", "upscaler", "off");
                    sd.Save();
                    Log("Upscale DESATIVADO — upscaler = off salvo em settings.ini. RENDER oculto; EXIBIÇÃO (resolução e modo) continua disponível abaixo.", false);
                }
            }
            catch (Exception ex)
            {
                Log("Erro ao salvar upscale: " + ex.Message, true);
                return;
            }
            _renderPanel.Visible = on;
            _displayPanel.Visible = true;
            UpdateUpscaleHint();
            LayoutPanels();
            _dirty = true;
            UpdatePlayButton();
        }

        private void OnComboChanged(DarkCombo combo)
        {
            if (_loading) return;
            ComboItem it = combo.SelectedItem as ComboItem;
            if (it == null || string.IsNullOrEmpty(_loadedProfileDir) || !Directory.Exists(_loadedProfileDir)) return;
            string setIni = Path.Combine(_loadedProfileDir, "settings.ini");
            string launchIni = Path.Combine(_loadedProfileDir, "vybora-launcher.ini");
            try
            {
                if (combo == _resolutionCombo)
                {
                    if (!IsResolution(it.Value)) return;
                    IniDocument ld = IniDocument.Load(launchIni);
                    ld.Set("", "Resolution", it.Value);
                    ld.Save();
                    Log("Resolução salva em vybora-launcher.ini: Resolution = " + it.Value + " (aplicada ao iniciar/reiniciar o jogo).", false);
                }
                else
                {
                    string key;
                    if (combo == _upscalerCombo) key = "upscaler";
                    else if (combo == _scalerModeCombo) key = "upscaler_mode";
                    else if (combo == _sharpeningCombo) key = "upscaler_sharpening";
                    else if (combo == _displayModeCombo) key = "display_mode";
                    else return;
                    IniDocument sd = IniDocument.Load(setIni);
                    if (combo == _upscalerCombo && _upscaleSwitch.Checked)
                    {
                        string sel = (it.Value ?? "").Trim().ToLowerInvariant();
                        string pre = ResolveCurrentPre3Root();
                        if (!IsUpscalerAvailableIn(sel, pre, launchIni))
                        {
                            string fb = FirstAvailableUpscalerIn(pre, launchIni);
                            if (fb != null)
                            {
                                sd.Set("picture", "upscaler", fb);
                                sd.Save();
                                _loading = true;
                                try { SelectChoice(_upscalerCombo, fb); }
                                finally { _loading = false; }
                                Log("Aviso: upscaler " + sel + " indisponível (" + UpscalerUnavailableReason(sel) + "); usando " + fb + " e salvando em settings.ini.", true);
                                UpdateUpscaleHint();
                                _dirty = true;
                                UpdatePlayButton();
                                return;
                            }
                            string prev = sd.Get("picture", "upscaler", "fsr").Trim();
                            _loading = true;
                            try { SelectChoice(_upscalerCombo, prev.Length > 0 ? prev : "fsr"); }
                            finally { _loading = false; }
                            Log("Upscaler " + sel + " indisponível (" + UpscalerUnavailableReason(sel) + ") e sem fallback FSR; seleção revertida para " + prev + ".", true);
                            UpdateUpscaleHint();
                            return;
                        }
                        sd.Set("picture", key, sel);
                        sd.Save();
                        Log(key + " = " + sel + " salvo em settings.ini.", false);
                    }
                    else
                    {
                        sd.Set("picture", key, it.Value);
                        sd.Save();
                        Log(key + " = " + it.Value + " salvo em settings.ini.", false);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Erro ao salvar opção: " + ex.Message, true);
                return;
            }
            UpdateUpscaleHint();
            _dirty = true;
            UpdatePlayButton();
        }

        private void OnPlay()
        {
            if (_running) return;
            string pre3 = LauncherConfig.ResolvePre3Root(_pre3Box.Text);
            string title = LauncherConfig.ResolveTitlePath(_gameBox.Text);
            if (pre3 == null || title == null)
            {
                RefreshValidation();
                Log("Corrija as pastas destacadas antes de jogar.", true);
                return;
            }
            if (!File.Exists(_cfg.OverlayExe))
            {
                Log("Overlay não encontrado: " + _cfg.OverlayExe, true);
                return;
            }
            _cfg.Pre3Root = pre3;
            _cfg.TitleExe = title;
            _cfg.GameDir = Path.GetDirectoryName(title);
            string cache = LauncherConfig.StripQuotes(_cacheBox.Text);
            try
            {
                _cfg.CacheDir = cache.Length > 0 ? Path.GetFullPath(cache) : Path.Combine(pre3, "cache");
            }
            catch
            {
                _cfg.CacheDir = Path.Combine(pre3, "cache");
            }
            _cfg.ResultsDir = Path.Combine(_cfg.RepoRoot, "results");
            _cfg.Profile = _cfg.DetectProfile();
            try { Directory.CreateDirectory(_cfg.CacheDir); } catch { }
            try { Directory.CreateDirectory(_cfg.ResultsDir); } catch { }
            try { Directory.CreateDirectory(_cfg.ProfileDir); } catch { }
            _cfg.SaveSetup();

            string hookMsg;
            if (!InstallHook(out hookMsg))
            {
                Log(hookMsg, true);
                RefreshValidation();
                return;
            }
            Log(hookMsg, false);
            Log("Iniciando Vybora: " + Path.GetFileName(title));

            _stopRequested = false;
            _dirty = false;
            _running = true;
            SetUiRunning(true);
            Thread t = new Thread(RunLaunchLoop);
            t.IsBackground = true;
            t.Name = "VyboraLaunchLoop";
            t.Start();
        }

        private bool InstallHook(out string message)
        {
            message = "";
            string src = _cfg.HookDll;
            if (!File.Exists(src))
            {
                message = "Hook não encontrado em " + src;
                return false;
            }
            string mods = Path.Combine(_cfg.Pre3Root, "core", "mods");
            string dst = Path.Combine(mods, "VyboraHook.dll");
            try
            {
                if (File.Exists(dst) && FilesEqual(src, dst))
                {
                    TryRemoveLegacyHook(mods);
                    message = "Hook Vybora já está atualizado em core\\mods.";
                    return true;
                }
                Directory.CreateDirectory(mods);
                File.Copy(src, dst, true);
                TryRemoveLegacyHook(mods);
                message = "Hook Vybora instalado em core\\mods.";
                return true;
            }
            catch (Exception ex)
            {
                message = "Não foi possível instalar o hook em " + dst + ": " + ex.Message;
                return false;
            }
        }

        private static void TryRemoveLegacyHook(string mods)
        {
            try
            {
                string old = Path.Combine(mods, "VyboraPre3Hook.dll");
                if (File.Exists(old)) File.Delete(old);
            }
            catch { }
        }

        private static bool FilesEqual(string a, string b)
        {
            try
            {
                byte[] ba = File.ReadAllBytes(a);
                byte[] bb = File.ReadAllBytes(b);
                if (ba.Length != bb.Length) return false;
                for (int i = 0; i < ba.Length; i++) if (ba[i] != bb[i]) return false;
                return true;
            }
            catch { return false; }
        }

        private void SetUiRunning(bool running)
        {
            _gameBox.ReadOnly = running;
            _pre3Box.ReadOnly = running;
            _cacheBox.ReadOnly = running;
            _browseGame.Enabled = !running;
            _browsePre3.Enabled = !running;
            _browseCache.Enabled = !running;
            _advBtn.Enabled = !running;
            _playBtn.Text = running ? "JOGO EM EXECUÇÃO" : "JOGAR";
            _playBtn.Enabled = false;
            if (running) SetConfigControlsEnabled(false);
            if (!running) RefreshValidation();
        }

        private void Log(string msg)
        {
            Log(msg, false);
        }

        private void Log(string msg, bool error)
        {
            try
            {
                string line = DateTime.Now.ToString("HH:mm:ss") + "  " + msg + "\r\n";
                if (InvokeRequired)
                {
                    try { BeginInvoke((Action)delegate { AppendLogLine(line, error); }); } catch { }
                }
                else AppendLogLine(line, error);
            }
            catch { }
        }

        private void AppendLogLine(string line, bool error)
        {
            if (IsDisposed || _logBox == null || _logBox.IsDisposed) return;
            _logBox.AddLine(line.TrimEnd('\r', '\n'), error ? LTheme.Erro : Color.FromArgb(201, 192, 224));
        }

        private void OpenLogsFolder()
        {
            try
            {
                string dir = _cfg.ResultsDir;
                if (string.IsNullOrEmpty(dir)) dir = Path.Combine(_cfg.RepoRoot, "results");
                Directory.CreateDirectory(dir);
                Process.Start("explorer.exe", "\"" + dir + "\"");
            }
            catch (Exception ex) { Log("Não foi possível abrir a pasta: " + ex.Message, true); }
        }

        private static bool IsResolution(string s)
        {
            return !string.IsNullOrEmpty(s) && Regex.IsMatch(s, "^\\d+x\\d+$");
        }

        private static string QuoteArg(string s)
        {
            return "\"" + s + "\"";
        }

        private void AppendLaunchNote(string note)
        {
            if (string.IsNullOrEmpty(note)) return;
            if (_launchEnvNote.Length > 0) _launchEnvNote += "\n";
            _launchEnvNote += note;
        }

        private static ProcessStartInfo MakePsi(string exe, string args, string workDir, Dictionary<string, string> env, bool redirect)
        {
            ProcessStartInfo psi = new ProcessStartInfo(exe);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.WorkingDirectory = workDir;
            psi.Arguments = args ?? "";
            if (redirect)
            {
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
            }
            List<string> remove = new List<string>();
            foreach (object ko in psi.EnvironmentVariables.Keys)
            {
                string k = ko as string;
                if (k == null) continue;
                if (k.StartsWith("LARP_", StringComparison.OrdinalIgnoreCase) || k.StartsWith("VYBORA_", StringComparison.OrdinalIgnoreCase))
                    remove.Add(k);
            }
            for (int i = 0; i < remove.Count; i++) psi.EnvironmentVariables.Remove(remove[i]);
            foreach (KeyValuePair<string, string> kv in env) psi.EnvironmentVariables[kv.Key] = kv.Value;
            return psi;
        }

        private Dictionary<string, string> BuildEnv(bool setupOnly, out string streamBudget)
        {
            Dictionary<string, string> env = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            string coreDir = Path.Combine(_cfg.Pre3Root, "core");
            string dataDir = Path.Combine(_cfg.Pre3Root, "data");
            string profileDir = _cfg.ProfileDir;
            string setIni = Path.Combine(profileDir, "settings.ini");
            string launcherIni = Path.Combine(profileDir, "vybora-launcher.ini");
            string logPath = Path.Combine(_cfg.ResultsDir, "rdna-pre3-pre3.log");
            string ftPath = Path.Combine(_cfg.ResultsDir, "pre3-frametimes.log");
            string flagPath = Path.Combine(profileDir, "vybora-restart.flag");
            streamBudget = "3000";

            env["LARP_CACHE_DIR"] = _cfg.CacheDir;
            env["LARP_DATA_DIR"] = dataDir;
            env["LARP_SHADER_REPLACE"] = Path.Combine(coreDir, "shader-replace");
            env["LARP_FSR_PATH"] = Path.Combine(coreDir, "fsr");
            env["LARP_FSR_VERSION"] = "4";
            env["LARP_NO_MODS"] = "0";
            env["LARP_RT"] = "hardware";
            env["LARP_HDR"] = "off";
            env["LARP_OVERLAY_THEME"] = "preset=ember;bg=#07060d;bg-elevated=#0b0716;surface=#100b1e;surface-hover=#1c1338;border=#2a1d44;border-strong=#a855f7;fg=#f6f1ff;fg-muted=#a99cc9;fg-subtle=#7c6d9e;accent=#ff2d78;ok=#86efac;warn=#fbbf24;danger=#ff6e82";
            env["LARP_LAZY_PIPELINES"] = "1";
            env["LARP_ALIAS_OVERLAP_LIMIT"] = "1";
            env["LARP_ALIAS_WRITTEN_APART"] = "1";
            env["LARP_SUBRENDER_WORKERS"] = "6";
            env["LARP_SEND_AS_PREPARED"] = "1";
            env["LARP_SEND_AS_PREPARED_MIN_WEIGHT"] = "512";
            env["LARP_SEND_AS_PREPARED_PARTS"] = "3";
            try
            {
                string pre3Parent = Directory.GetParent(_cfg.Pre3Root) != null ? Directory.GetParent(_cfg.Pre3Root).FullName : _cfg.Pre3Root;
                string prof = Path.Combine(Path.Combine(pre3Parent, "bench-clone"), "profiles-aggressive.txt");
                if (File.Exists(prof)) env["LARP_SHADER_PROFILES"] = "@" + prof;
            }
            catch { }
            env["LARP_RT_FAST_TRACE"] = "0";
            env["LARP_ALIAS_DIRECT"] = "1";
            env["LARP_PLACE_MOVE"] = "0";
            env["LARP_ASYNC_COMPUTE"] = "0";
            env["LARP_DEFER_LISTS"] = "1";
            env["LARP_THIN_EARLY_PRIORITY"] = "1";
            env["LARP_THIN_THREADS"] = "6";
            env["LARP_RT_HOLD_FRAMES"] = "10";
            env["LARP_RT_HOLD_REARM_FRAMES"] = "5";
            env["LARP_RESIDENCY_ALIAS_POOL"] = "0";
            env["LARP_ANTILAG"] = "1";
            env["LARP_VRAM_RECOVER"] = "0";
            env["LARP_SMOOTHER"] = "1";
            env["LARP_PAUSE_EASE_MS"] = "1500";
            env["LARP_BORDERLESS_STRETCH"] = "1";
            env["LARP_POOL_LIMIT"] = "1";
            env["LARP_PRESSURE_PAST_BUDGET"] = "0";
            env["LARP_STREAM_SHRINK"] = "0";
            env["LARP_AUTO_TEXTURES"] = "0";
            env["LARP_DETAIL_GOVERNOR"] = "0";
            env["LARP_KEPT_MIPS_MB"] = "0";
            env["LARP_MEM_LOG"] = "1";
            env["LARP_PRELOAD_NO_DEPTH"] = "all";
            env["LARP_DSTORAGE_WORKERS"] = "4";
            env["LARP_VRAM_RESERVE_PCT"] = "85";
            env["LARP_INFLATE_CACHE_MB"] = "2048";
            env["LARP_ARENA_KEEP"] = "0";
            env["LARP_IN_WORLD_PIPELINE_WORKERS"] = "4";
            env["LARP_EVEN_PACING"] = "0";
            env["LARP_FRAME_RATE"] = "60";
            // O layer pausa o FSR Frame Generation quando a câmera passa de 10 m/s (~36 km/h, veículos):
            // é o que derrubava a fluidez com a tela em movimento. 0 = nunca pausar (fgspeed.rs).
            env["LARP_FG_PAUSE_SPEED"] = "0";
            env["LARP_DLSS_PATH"] = Path.Combine(_cfg.Pre3Root, "bin", "dlss");
            env["LARP_DLSS_PRESET"] = "K";
            env["LARP_DS_TRIGGERS"] = "1";
            env["LARP_PROMPTS"] = "auto";
            env["LARP_SDL_PATH"] = coreDir;

            _launchEnvNote = "";
            IniDocument envSd = IniDocument.Load(setIni);
            // Upscaler efetivo desta execucao: settings.ini x disponibilidade real no core.
            string reqUp = envSd.Get("picture", "upscaler", "").Trim().ToLowerInvariant();
            if (reqUp.Length == 0 || reqUp.Equals("off", StringComparison.OrdinalIgnoreCase))
            {
                env["LARP_UPSCALER"] = "off";
            }
            else if (IsUpscalerAvailableIn(reqUp, _cfg.Pre3Root, launcherIni))
            {
                env["LARP_UPSCALER"] = reqUp;
            }
            else
            {
                string fb = FirstAvailableUpscalerIn(_cfg.Pre3Root, launcherIni);
                if (fb != null)
                {
                    env["LARP_UPSCALER"] = fb;
                    AppendLaunchNote("Upscaler: settings.ini pede " + reqUp + " (" + UpscalerUnavailableReason(reqUp) +
                        "); usando " + fb + " nesta execução (settings.ini não alterado).");
                }
                else
                {
                    AppendLaunchNote("Upscaler: settings.ini pede " + reqUp + " (" + UpscalerUnavailableReason(reqUp) +
                        ") e não há FSR em core\\fsr; será usado o upscaler próprio do título.");
                }
            }
            // Frame generation: preserva a escolha do settings.ini. Com frame_generator = xess e os arquivos
            // do XeSS FG presentes (libxess_fg.dll + libxell.dll em core\xess), mantém XeSS FG — o recomendado
            // em AMD (evita o rastro/borrão do FSR FG em movimento). Só cai para FSR FG se o gerador pedido
            // estiver indisponível. LARP_FG_PAUSE_SPEED=0 evita a pausa do FSR FG acima de 10 m/s (~36 km/h).
            string fgRaw = envSd.Get("picture", "frame_generation", "").Trim().ToLowerInvariant();
            bool fgValid = fgRaw == "off" || fgRaw == "2x" || fgRaw == "3x" || fgRaw == "4x";
            bool fgOn = fgRaw == "2x" || fgRaw == "3x" || fgRaw == "4x";
            if (fgValid) env["LARP_FRAME_GENERATION"] = fgRaw;
            if (fgOn)
            {
                string gen = envSd.Get("picture", "frame_generator", "").Trim().ToLowerInvariant();
                bool xessFgOk = IsXessFrameGenAvailableIn(coreDir);
                bool fsrFgOk = IsFsrFrameGenAvailableIn(coreDir);
                if (gen == "xess")
                {
                    if (xessFgOk)
                    {
                        env["LARP_FRAME_GENERATOR"] = "xess";
                    }
                    else if (fsrFgOk)
                    {
                        env["LARP_FRAME_GENERATOR"] = "fsr";
                        AppendLaunchNote("Fluidez: settings.ini pede frame_generator = xess, mas faltam libxess_fg.dll/libxell.dll em core\\xess; usando FSR FG (LARP_FRAME_GENERATOR=fsr) e LARP_FG_PAUSE_SPEED=0 para o FG não pausar em movimento (settings.ini não alterado).");
                    }
                    else
                    {
                        AppendLaunchNote("Fluidez: settings.ini pede frame_generator = xess, mas faltam libxess_fg.dll/libxell.dll em core\\xess e FSR FG em core\\fsr; o layer usará o gerador que conseguir.");
                    }
                }
                else if (gen == "fsr")
                {
                    if (fsrFgOk)
                    {
                        env["LARP_FRAME_GENERATOR"] = "fsr";
                    }
                    else if (xessFgOk)
                    {
                        env["LARP_FRAME_GENERATOR"] = "xess";
                        AppendLaunchNote("Fluidez: settings.ini pede frame_generator = fsr, mas faltam DLLs em core\\fsr; usando XeSS FG (LARP_FRAME_GENERATOR=xess; settings.ini não alterado).");
                    }
                }
                else if (gen == "dlss")
                {
                    if (HasNgxCoreIn(coreDir))
                    {
                        env["LARP_FRAME_GENERATOR"] = "dlss";
                    }
                    else if (xessFgOk)
                    {
                        env["LARP_FRAME_GENERATOR"] = "xess";
                        AppendLaunchNote("Fluidez: settings.ini pede frame_generator = dlss (sem NGX _nvngx.dll); usando XeSS FG (LARP_FRAME_GENERATOR=xess) e LARP_FG_PAUSE_SPEED=0 (settings.ini não alterado).");
                    }
                    else if (fsrFgOk)
                    {
                        env["LARP_FRAME_GENERATOR"] = "fsr";
                        AppendLaunchNote("Fluidez: settings.ini pede frame_generator = dlss (sem NGX _nvngx.dll); usando FSR FG (LARP_FRAME_GENERATOR=fsr) e LARP_FG_PAUSE_SPEED=0 (settings.ini não alterado).");
                    }
                }
                // gen vazio/default: não fixa gerador; o layer escolhe o padrão (Auto = XeSS FG em AMD com os arquivos presentes).
            }

            string res = "1920x1080";
            string rs = LauncherConfig.ReadIniKey(setIni, "resolution");
            if (IsResolution(rs)) res = rs;
            Dictionary<string, string> lov = LauncherConfig.ReadIniAll(launcherIni);
            foreach (KeyValuePair<string, string> kv in lov)
            {
                if (kv.Key.Equals("StreamBudget", StringComparison.OrdinalIgnoreCase)) streamBudget = kv.Value;
                else if (kv.Key.Equals("Resolution", StringComparison.OrdinalIgnoreCase)) { if (IsResolution(kv.Value)) res = kv.Value; }
                else if (kv.Key.StartsWith("LARP_", StringComparison.Ordinal))
                {
                    bool ok = true;
                    for (int i = 5; i < kv.Key.Length; i++)
                    {
                        char c = kv.Key[i];
                        if (!((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_')) { ok = false; break; }
                    }
                    if (ok) env[kv.Key] = kv.Value;
                }
            }
            env["LARP_RESOLUTION"] = res;
            env["STIVENLVDK_RESOLUTION"] = res;
            env["LARP_PERF_OVERLAY"] = "0";
            env["LARP_PERF_POSITION"] = "right";
            env["LARP_FRAMETIMES"] = ftPath;

            env["VYBORA_DATA_DIR"] = profileDir;
            env["VYBORA_SETTINGS"] = setIni;
            env["VYBORA_CONFIG"] = Path.Combine(profileDir, "vybora-overlay.ini");
            env["VYBORA_LAUNCHER_CONFIG"] = launcherIni;
            env["VYBORA_FRAMETIMES"] = ftPath;
            env["VYBORA_PRE3_LOG"] = logPath + ".err";
            env["VYBORA_PRE3_DIR"] = _cfg.Pre3Root;
            env["VYBORA_LAUNCHER_SCRIPT"] = Application.ExecutablePath;
            env["VYBORA_RESTART_FLAG"] = flagPath;
            return env;
        }

        private void RunLaunchLoop()
        {
            try
            {
                string logPath = Path.Combine(_cfg.ResultsDir, "rdna-pre3-pre3.log");
                string errPath = logPath + ".err";
                string ftPath = Path.Combine(_cfg.ResultsDir, "pre3-frametimes.log");
                string flagPath = Path.Combine(_cfg.ProfileDir, "vybora-restart.flag");
                string coreDir = Path.Combine(_cfg.Pre3Root, "core");
                string coreExe = Path.Combine(coreDir, "vodka.exe");

                while (true)
                {
                    if (_stopRequested) break;
                    try { if (File.Exists(flagPath)) File.Delete(flagPath); } catch { }
                    TryDelete(logPath); TryDelete(errPath); TryDelete(ftPath);

                    string budget;
                    Dictionary<string, string> env = BuildEnv(false, out budget);
                    if (!string.IsNullOrEmpty(_launchEnvNote))
                    {
                        string[] notes = _launchEnvNote.Split('\n');
                        for (int i = 0; i < notes.Length; i++)
                            if (notes[i].Trim().Length > 0) Log(notes[i], false);
                    }

                    KillProcessesByName("VyboraOverlay");
                    Process overlay = null;
                    if (File.Exists(_cfg.OverlayExe))
                    {
                        try
                        {
                            ProcessStartInfo opsi = MakePsi(_cfg.OverlayExe, "", Path.GetDirectoryName(_cfg.OverlayExe), env, false);
                            overlay = Process.Start(opsi);
                            lock (_procLock) { _overlayProc = overlay; }
                        }
                        catch (Exception ex) { Log("Erro ao iniciar o overlay: " + ex.Message, true); }
                        Thread.Sleep(350);
                    }

                    if (!File.Exists(coreExe))
                    {
                        Log("vodka.exe não encontrado em " + coreDir, true);
                        if (overlay != null) { try { if (!overlay.HasExited) overlay.Kill(); } catch { } }
                        break;
                    }

                    string args = "run " + QuoteArg(_cfg.TitleExe) + " --execute --console series-s --stream-budget " + budget + " -- -skipToIIS";
                    Process game;
                    try
                    {
                        ProcessStartInfo gpsi = MakePsi(coreExe, args, coreDir, env, true);
                        game = Process.Start(gpsi);
                    }
                    catch (Exception ex)
                    {
                        Log("Erro ao iniciar o Vybora: " + ex.Message, true);
                        if (overlay != null) { try { if (!overlay.HasExited) overlay.Kill(); } catch { } }
                        break;
                    }
                    lock (_procLock) { _gameProc = game; }
                    Thread tout = new Thread(delegate() { PumpStream(game.StandardOutput, logPath); });
                    tout.IsBackground = true; tout.Start();
                    Thread terr = new Thread(delegate() { PumpStream(game.StandardError, errPath); });
                    terr.IsBackground = true; terr.Start();
                    try
                    {
                        string pidDir = Path.Combine(Path.GetTempPath(), "Vybora");
                        Directory.CreateDirectory(pidDir);
                        File.WriteAllText(Path.Combine(pidDir, "rdna-pre3-pid.txt"), game.Id.ToString());
                    }
                    catch { }
                    Log("Jogo iniciado (PID " + game.Id + "). Bom jogo!", false);

                    game.WaitForExit();
                    int code = 0;
                    try { code = game.ExitCode; } catch { }
                    lock (_procLock) { _gameProc = null; }
                    try { game.Dispose(); } catch { }
                    Thread.Sleep(500);
                    if (overlay != null)
                    {
                        try { if (!overlay.HasExited) overlay.Kill(); } catch { }
                        try { overlay.Dispose(); } catch { }
                        lock (_procLock) { _overlayProc = null; }
                    }
                    if (_stopRequested) break;
                    if (File.Exists(flagPath))
                    {
                        Log("Reiniciando o jogo para aplicar as mudanças...", false);
                        try { File.Delete(flagPath); } catch { }
                        KillProcessesByName("VyboraOverlay");
                        KillProcessesByName("vodka");
                        Thread.Sleep(900);
                        continue;
                    }
                    Log("Jogo encerrado (código " + code + ").", false);
                    break;
                }
            }
            catch (Exception ex)
            {
                Log("Erro no launcher: " + ex.Message, true);
            }
            finally
            {
                _running = false;
                try
                {
                    BeginInvoke((Action)delegate { SetUiRunning(false); RefreshValidation(); });
                }
                catch { }
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static void PumpStream(StreamReader reader, string path)
        {
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
                using (StreamWriter sw = new StreamWriter(fs, new UTF8Encoding(false)))
                {
                    char[] buf = new char[8192];
                    int n;
                    while ((n = reader.Read(buf, 0, buf.Length)) > 0)
                    {
                        sw.Write(buf, 0, n);
                        sw.Flush();
                    }
                }
            }
            catch { }
        }

        private static void KillProcessesByName(string name)
        {
            try
            {
                Process[] ps = Process.GetProcessesByName(name);
                for (int i = 0; i < ps.Length; i++)
                {
                    try { if (!ps[i].HasExited) ps[i].Kill(); } catch { }
                    try { ps[i].Dispose(); } catch { }
                }
            }
            catch { }
        }

        private void KillCurrentProcesses()
        {
            lock (_procLock)
            {
                if (_gameProc != null) { try { if (!_gameProc.HasExited) _gameProc.Kill(); } catch { } }
                if (_overlayProc != null) { try { if (!_overlayProc.HasExited) _overlayProc.Kill(); } catch { } }
            }
            KillProcessesByName("VyboraOverlay");
            KillProcessesByName("vodka");
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int value, int size);

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            try
            {
                int on = 1;
                DwmSetWindowAttribute(Handle, 20, ref on, 4);
                DwmSetWindowAttribute(Handle, 19, ref on, 4);
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_running)
            {
                DialogResult r = MessageBox.Show(this,
                    "O jogo está em execução.\r\nFechar o launcher e encerrar o jogo agora?",
                    "Vybora", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (r != DialogResult.Yes) { e.Cancel = true; return; }
                _stopRequested = true;
                KillCurrentProcesses();
            }
            base.OnFormClosing(e);
        }
    }

    internal static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try { SetProcessDPIAware(); } catch { }
            string previewPath = null;
            if (args != null && args.Length >= 2 && args[0] == "--preview") previewPath = args[1];
            if (!string.IsNullOrEmpty(previewPath))
            {
                try
                {
                    using (LauncherForm f = new LauncherForm())
                    {
                        f.StartPosition = FormStartPosition.Manual;
                        f.Location = new Point(-4000, -4000);
                        f.ShowInTaskbar = false;
                        f.Show();
                        Application.DoEvents();
                        using (Bitmap bmp = new Bitmap(f.Width, f.Height))
                        {
                            f.DrawToBitmap(bmp, new Rectangle(0, 0, f.Width, f.Height));
                            bmp.Save(previewPath, System.Drawing.Imaging.ImageFormat.Png);
                        }
                        f.Close();
                    }
                }
                catch (Exception ex)
                {
                    File.WriteAllText(previewPath + ".err.txt", ex.ToString());
                }
                return;
            }
            Application.Run(new LauncherForm());
        }
    }
}
