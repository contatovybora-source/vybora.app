using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace VyboraOverlay
{
    internal class RowHit { public int Index; public RectangleF Rect; }
    internal class TabHit { public int Index; public RectangleF Rect; }

    internal class MenuRenderer
    {
        public readonly List<RowHit> RowHits = new List<RowHit>();
        public readonly List<TabHit> TabHits = new List<TabHit>();

        private readonly OptionCatalog _catalog;

        public MenuRenderer(OptionCatalog catalog) { _catalog = catalog; }

        private struct Geo
        {
            public float k, ox, oy;
            public float X(float v) { return ox + v * k; }
            public float Y(float v) { return oy + v * k; }
            public float S(float v) { return v * k; }
            public float Px(float v) { return Math.Max(8f, v * k); }
        }

        public Bitmap Render(MenuState st, int w, int h)
        {
            RowHits.Clear(); TabHits.Clear();
            Bitmap bmp = Theme.NewCanvas(w, h);
            float k = Math.Min(w / 1920f, h / 1080f);
            Geo geo = new Geo(); geo.k = k; geo.ox = (w - 1920f * k) / 2f; geo.oy = (h - 1080f * k) / 2f;

            // Background: Vybora gradient + subtle brand glows and grid
            int alpha = (int)Math.Round(255.0 * (1.0 - st.Cfg.MenuSee / 100.0));
            Theme.FillBilinear(bmp, Theme.BgTL, Theme.BgTR, Theme.BgBL, Theme.BgBR, alpha);
            using (Graphics bg = Theme.NewGraphics(bmp))
            {
                // Vybora purple/cyan glows (subtle, alpha composite)
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(-w * 0.15f, -h * 0.35f, w * 0.9f, h * 0.95f);
                    using (PathGradientBrush pb = new PathGradientBrush(gp))
                    {
                        pb.CenterColor = Color.FromArgb(42, Theme.Roxo);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, Theme.Roxo) };
                        bg.FillPath(pb, gp);
                    }
                }
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(w * 0.45f, h * 0.35f, w * 0.8f, h * 0.95f);
                    using (PathGradientBrush pb = new PathGradientBrush(gp))
                    {
                        pb.CenterColor = Color.FromArgb(30, Theme.Rosa);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, Theme.Rosa) };
                        bg.FillPath(pb, gp);
                    }
                }
                using (GraphicsPath gp = new GraphicsPath())
                {
                    gp.AddEllipse(w * 0.30f, -h * 0.5f, w * 0.6f, h * 0.7f);
                    using (PathGradientBrush pb = new PathGradientBrush(gp))
                    {
                        pb.CenterColor = Color.FromArgb(18, Theme.Ciano);
                        pb.SurroundColors = new Color[] { Color.FromArgb(0, Theme.Ciano) };
                        bg.FillPath(pb, gp);
                    }
                }
                // subtle brand grid
                using (Pen grid = new Pen(Color.FromArgb(alpha * 11 / 255, Theme.Roxo), Math.Max(1f, geo.S(1f))))
                {
                    for (float gx = 0; gx < w; gx += geo.S(76f)) bg.DrawLine(grid, gx, 0, gx, h);
                    for (float gy = 0; gy < h; gy += geo.S(76f)) bg.DrawLine(grid, 0, gy, w, gy);
                }
            }

            using (Graphics g = Theme.NewGraphics(bmp))
            {
                DrawMenu(g, st, geo, w, h);
            }
            return bmp;
        }

        private void DrawMenu(Graphics g, MenuState st, Geo geo, int w, int h)
        {
            float lineT = Math.Max(1f, geo.S(1.5f));
            Font tabFont = Theme.Title(geo.Px(27f));
            Font titleFont = Theme.Title(geo.Px(37f));
            Font headingFont = Theme.Head(geo.Px(35f));
            Font labelFont = Theme.Body(geo.Px(24f));
            Font helpFont = Theme.Body(geo.Px(25f));
            Font helpStrong = Theme.BodyBold(geo.Px(25f));

            // Title + PRE3 badge
            string title = "CONFIGURAÇÕES DO VYBORA";
            Theme.Text(g, geo.X(33f), geo.Y(45f), title, titleFont, Theme.Texto);
            float tw = Theme.TextWidth(g, title, titleFont);
            float bx = geo.X(33f) + tw + geo.S(16f);
            float bh = geo.S(27f);
            Theme.FillRoundGradient(g, bx, geo.Y(45f) - bh / 2f, geo.S(76f), bh, geo.S(6f), Theme.Roxo, Theme.Rosa);
            Theme.Text(g, bx + geo.S(10f), geo.Y(45f), "V1.0.6", Theme.Head(geo.Px(19f)), Color.White);

            // Tabs strip
            TabDef tab = st.CurrentTab;
            List<TabDef> tabs = _catalog.Tabs;
            float ty0 = geo.Y(77f), ty1 = geo.Y(112f), tmid = (ty0 + ty1) / 2f;
            string keyL = st.PadMode ? "LB" : "Q";
            string keyR = st.PadMode ? "RB" : "E";
            float room0 = geo.X(76f), room1 = geo.X(985f);
            float padX = geo.S(15f), gap = geo.S(6f), slant = geo.S(6f), fade = geo.S(56f);
            float[] widths = new float[tabs.Count];
            for (int i = 0; i < tabs.Count; i++) widths[i] = Theme.TextWidth(g, tabs[i].Name, tabFont) + 2f * padX;
            float[] starts = new float[tabs.Count];
            float x = 0f;
            for (int i = 0; i < tabs.Count; i++) { starts[i] = x; x += widths[i] + gap; }
            float rowLen = x - gap;
            float room = room1 - room0;
            float shownEnd = starts[st.TabIndex] + widths[st.TabIndex] + (st.TabIndex + 1 < tabs.Count ? fade : 0f);
            float shift = Math.Max(0f, Math.Min(shownEnd - room, Math.Max(0f, rowLen - room)));
            Region oldClip = g.Clip;
            g.SetClip(new RectangleF(room0 - 1f, ty0 - 2f, room + 2f, (ty1 - ty0) + 4f));
            for (int i = 0; i < tabs.Count; i++)
            {
                float x0 = room0 + starts[i] - shift;
                float x1 = x0 + widths[i];
                if (x1 <= room0 - slant || x0 >= room1 + slant)
                {
                    // still record hit rect offscreen? no
                    continue;
                }
                bool active = i == st.TabIndex;
                PointF[] poly = new PointF[]
                {
                    new PointF(x0, ty0), new PointF(x1, ty0),
                    new PointF(x1 - slant, ty1), new PointF(x0 - slant, ty1)
                };
                int fa = active ? 255 : 42;
                using (SolidBrush b = new SolidBrush(Color.FromArgb(fa, 255, 255, 255))) g.FillPolygon(b, poly);
                string name = tabs[i].Name;
                float nw = Theme.TextWidth(g, name, tabFont);
                Theme.Text(g, x0 + (widths[i] - nw) / 2f, tmid, name, tabFont, active ? Theme.InkText : Theme.Texto);
                TabHit th = new TabHit(); th.Index = i; th.Rect = new RectangleF(x0 - slant, ty0, widths[i] + slant, ty1 - ty0);
                TabHits.Add(th);
            }
            g.Clip = oldClip;

            // LB/RB (or Q/E) boxes at tab strip ends
            float rightKey = Math.Min(room0 + Math.Min(rowLen, room) + geo.S(35f), room1 + geo.S(35f));
            DrawKeyBox(g, geo, keyL, geo.X(48f), tmid, true, Theme.InkText, Theme.Texto);
            DrawKeyBox(g, geo, keyR, rightKey, tmid, true, Theme.InkText, Theme.Texto);

            // Rows layout
            List<RowDef> rows = st.CurrentRows;
            float top = geo.Y(171f), bottom = geo.Y(850f);
            float[] ys = new float[rows.Count];
            float y = 171f;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].IsHeading && i > 0) y += 30f;
                ys[i] = y;
                y += 68f;
            }
            float contentEnd = y;
            float scroll = 0f;
            if (st.SelectedRow >= 0 && st.SelectedRow < rows.Count)
            {
                int at = st.SelectedRow;
                float end = ys[at] + 68f;
                int first = (at > 0 && rows[at - 1].IsHeading) ? at - 1 : at;
                if (end > 850f) scroll = end - 850f;
                if (ys[first] - scroll < 171f) scroll = ys[first] - 171f;
            }
            scroll = Math.Max(0f, Math.Min(scroll, Math.Max(0f, contentEnd - 850f)));
            float lx0 = geo.X(33f), lx1 = geo.X(970f), arrowRight = geo.X(925f);
            int countTotal = 0, countHere = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                RowDef r = rows[i];
                float y0 = ys[i] - scroll, y1 = y0 + 68f;
                bool picked = i == st.SelectedRow;
                if (r.IsHeading)
                {
                    if (y0 < 171f - 0.5f || y1 > 850f + 0.5f) continue;
                    // don't leave a heading alone at the bottom without its first row
                    if (i + 1 < rows.Count && ys[i + 1] + 68f - scroll > 850f + 0.5f) continue;
                    Theme.Text(g, geo.X(lx0), geo.Y(y0 + 35f), r.Heading, headingFont, Theme.Texto);
                    continue;
                }
                countTotal++;
                if (picked) countHere = countTotal;
                if (y0 < 171f - 0.5f || y1 > 850f + 0.5f) continue;
                float mid = geo.Y((y0 + y1) / 2f);
                if (picked)
                {
                    Theme.FillGradient(g, lx0, geo.Y(y0 + 2f), lx1 - lx0, geo.S(64f), Color.FromArgb(246, 241, 255), Color.FromArgb(222, 166, 255));
                }
                else
                {
                    using (Pen pen = new Pen(Color.FromArgb(46, 255, 255, 255), lineT))
                        g.DrawLine(pen, lx0, geo.Y(y1) - lineT / 2f, geo.X(950f), geo.Y(y1) - lineT / 2f);
                }
                Color ink = picked ? Theme.InkText : Theme.Texto;
                if (r.IsAction) ink = picked ? Theme.InkText : Theme.Lima;
                if (r.IsAction)
                {
                    string label = Theme.Fit(g, r.ActionLabel, labelFont, geo.S(700f));
                    Theme.Text(g, geo.X(lx0 + 16f), mid, label, labelFont, ink);
                    if (!picked) Theme.Chevron(g, geo.X(arrowRight), mid, geo.S(17f), true, Theme.Ciano);
                    else Theme.Chevron(g, geo.X(arrowRight), mid, geo.S(17f), true, Theme.InkText);
                }
                else
                {
                    OptionDef o = r.Option;
                    string label = Theme.Fit(g, o.Label, labelFont, geo.S(520f));
                    Theme.Text(g, geo.X(lx0 + 16f), mid, label, labelFont, ink);
                    float labelEnd = geo.X(lx0 + 16f) + Theme.TextWidth(g, label, labelFont);
                    Color ctrlInk = picked ? Theme.InkText : Theme.Texto;
                    if (o.IsSwitch)
                    {
                        bool on = st.GetRaw(o).Equals("on", StringComparison.OrdinalIgnoreCase);
                        float sx = geo.X(875f), sw = geo.S(61f), sh = geo.S(28f);
                        Color track = on ? Theme.Rosa : (picked ? Color.FromArgb(170, 150, 190) : Color.FromArgb(95, 82, 120));
                        Theme.Capsule(g, sx, mid - sh / 2f, sw, sh, track);
                        float knobR = sh / 2f - geo.S(3f);
                        float cx = on ? sx + sw - sh / 2f : sx + sh / 2f;
                        Theme.Disc(g, cx, mid, knobR, Color.FromArgb(246, 241, 255));
                        Theme.TextRight(g, geo.X(855f), mid, on ? "Ativado" : "Desativado", labelFont, ctrlInk);
                    }
                    else
                    {
                        float leftArrow = geo.X(925f - 36f);
                        float rightArrow = geo.X(925f);
                        int idx = st.IndexOfChoice(o);
                        float end = geo.X(855f);
                        if (o.Choices.Count > 1 && idx >= 0)
                        {
                            string count = (idx + 1) + "  /  " + o.Choices.Count;
                            Theme.TextRight(g, end, mid, count, labelFont, ctrlInk);
                            end -= Theme.TextWidth(g, count, labelFont) + geo.S(26f);
                        }
                        float roomText = Math.Max(geo.S(200f), end - labelEnd - geo.S(40f));
                        string shown = Theme.Fit(g, st.GetDisplay(o), labelFont, roomText);
                        Theme.TextRight(g, end, mid, shown, labelFont, ctrlInk);
                        if (o.Choices.Count > 1)
                        {
                            float ch = geo.S(17f);
                            Theme.Chevron(g, leftArrow, mid, ch, false, ctrlInk);
                            Theme.Chevron(g, rightArrow, mid, ch, true, ctrlInk);
                        }
                    }
                }
                RowHit rh = new RowHit(); rh.Index = i; rh.Rect = new RectangleF(lx0, geo.Y(y0), lx1 - lx0, geo.S(68f));
                RowHits.Add(rh);
            }

            // Counter
            if (countHere > 0)
            {
                Font cf = Theme.Body(geo.Px(23f));
                Theme.Text(g, geo.X(lx0), geo.Y(879f), countHere.ToString(), cf, Theme.Texto);
                Theme.Text(g, geo.X(lx0) + Theme.TextWidth(g, countHere.ToString(), cf), geo.Y(879f), "  /  " + countTotal, cf, Theme.Muted);
            }

            // Scrollbar
            float total = contentEnd - 171f;
            if (total > 850f - 171f + 0.5f)
            {
                float bx0 = geo.X(978f), bx1 = geo.X(985f);
                float shown = (850f - 171f) / total;
                float t0 = 171f + (850f - 171f) * (scroll / total);
                float t1 = Math.Min(850f, t0 + (850f - 171f) * shown);
                using (SolidBrush b = new SolidBrush(Color.FromArgb(80, 255, 255, 255)))
                    g.FillRectangle(b, bx0, geo.Y(t0), bx1 - bx0, geo.S(t1 - t0));
            }

            // Help panel
            RowDef sel = (st.SelectedRow >= 0 && st.SelectedRow < rows.Count) ? rows[st.SelectedRow] : null;
            float hx0 = geo.X(1182f), hx1 = geo.X(1869f);
            float hy = 171f;
            string helpTitle = "";
            string helpText = "";
            OptionDef selOpt = null;
            if (sel != null)
            {
                if (sel.IsHeading) { helpTitle = sel.Heading; helpText = ""; }
                else if (sel.IsAction) { helpTitle = sel.ActionLabel; helpText = sel.ActionDescription; }
                else if (sel.Option != null) { selOpt = sel.Option; helpTitle = sel.Option.Label; helpText = sel.Option.Description; }
            }
            Theme.Text(g, hx0, geo.Y(hy + 35f), helpTitle, headingFont, Theme.Texto);
            Theme.FillGradient(g, hx0, geo.Y(hy + 63f), hx1 - hx0, lineT, Theme.Roxo, Theme.Rosa);
            hy += 109f;
            float step = 39f;
            foreach (string line in Theme.Wrap(g, helpText, helpFont, hx1 - hx0))
            {
                Theme.Text(g, hx0, geo.Y(hy), line, helpFont, Theme.Texto);
                hy += step;
            }
            DrawHelpList(g, st, selOpt, geo, hx0, hx1, ref hy, helpFont, helpStrong);

            // Pending / note
            string note = st.Note;
            Color noteColor = Theme.Ciano;
            if (string.IsNullOrEmpty(note) && st.PendingRestart)
            {
                note = "Alterações salvas — Esc ou F10 pergunta se quer aplicar e reiniciar agora.";
                noteColor = Theme.Rosa;
            }

            // Footer
            float footMid = geo.Y(1036f);
            Font footFont = Theme.Head(geo.Px(30f));
            if (st.Confirm != ConfirmMode.None)
            {
                DrawConfirm(g, st, geo, w, h, headingFont, helpFont, footFont);
                return;
            }
            float right = geo.X(1884f);
            right = FootButton(g, geo, right, footMid, "VOLTAR", 'B', st.PadMode, footFont);
            right -= geo.S(36f);
            right = FootButton(g, geo, right, footMid, "SELECIONAR", 'A', st.PadMode, footFont);
            right -= geo.S(36f);
            right = FootButton(g, geo, right, footMid, "TROCAR ABA", 'T', st.PadMode, footFont);
            right -= geo.S(36f);
            right = FootButton(g, geo, right, footMid, "RESTAURAR PADRÃO", 'X', st.PadMode, footFont);
            right -= geo.S(36f);
            right = FootButton(g, geo, right, footMid, "REDEFINIR TUDO", 'Y', st.PadMode, footFont);
            right -= geo.S(36f);
            if (!string.IsNullOrEmpty(note))
            {
                Font nf = Theme.Body(geo.Px(24f));
                string shown = Theme.Fit(g, note, nf, Math.Max(geo.S(100f), right - geo.X(33f)));
                Theme.Text(g, geo.X(33f), footMid, shown, nf, noteColor);
            }
        }

        private void DrawHelpList(Graphics g, MenuState st, OptionDef o, Geo geo, float hx0, float hx1, ref float hy, Font helpFont, Font helpStrong)
        {
            if (o == null || o.Choices.Count <= 1) return;
            hy += 18f;
            Theme.Text(g, hx0, geo.Y(hy), "Opções", helpStrong, Theme.Texto);
            hy += 40f;
            string raw = st.GetRaw(o);
            for (int n = 0; n < o.Choices.Count; n++)
            {
                if (hy > 960f) break;
                bool current = o.Choices[n].Value.Equals(raw, StringComparison.OrdinalIgnoreCase);
                bool highlighted = current;
                if (st.Choosing && st.ChoosingIndex == n)
                {
                    highlighted = true;
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(64, 255, 255, 255)))
                        g.FillRectangle(b, hx0, geo.Y(hy - 19f), hx1 - hx0, geo.S(38f));
                    Theme.FillGradient(g, hx0, geo.Y(hy - 19f), geo.S(6f), geo.S(38f), Theme.Rosa, Theme.Roxo);
                }
                Theme.Text(g, hx0 + geo.S(26f), geo.Y(hy), o.Choices[n].Text, (highlighted || current) ? helpStrong : helpFont, current ? Color.FromArgb(246, 241, 255) : Theme.Texto);
                hy += 38f;
            }
        }

        private void DrawConfirm(Graphics g, MenuState st, Geo geo, int w, int h, Font headingFont, Font helpFont, Font footFont)
        {
            using (SolidBrush shade = new SolidBrush(Color.FromArgb(236, 11, 7, 22)))
                g.FillRectangle(shade, 0, 0, w, h);
            string title, text;
            if (st.Confirm == ConfirmMode.ResetTab)
            {
                title = "RESTAURAR PADRÃO?";
                text = "As configurações desta aba voltam ao padrão do Vybora. As outras abas não mudam.";
            }
            else if (st.Confirm == ConfirmMode.ResetAll)
            {
                title = "REDEFINIR TUDO?";
                text = "Todas as configurações do Vybora voltam ao padrão. Isso inclui resolução, upscaler e memória.";
            }
            else if (st.Confirm == ConfirmMode.ApplyExit)
            {
                title = "APLICAR ALTERAÇÕES?";
                text = "Algumas opções só valem depois de reiniciar. Fechar o jogo e abrir agora para aplicar? Progresso não salvo será perdido. Enter = reiniciar agora; Esc = fechar sem reiniciar (as opções ficam salvas para a próxima abertura).";
            }
            else
            {
                title = "REINICIAR O JOGO?";
                text = "Fecha o jogo e o abre de novo na hora, para aplicar as mudanças. Progresso não salvo será perdido.";
            }
            Font big = Theme.Head(geo.Px(72f));
            float yy = 380f;
            foreach (string line in Theme.Wrap(g, title, big, geo.S(1050f)))
            {
                Theme.Text(g, geo.X(300f), geo.Y(yy), line, big, Theme.Texto);
                yy += 82f;
            }
            float ly = yy - 82f + 48f;
            Theme.FillGradient(g, geo.X(300f), geo.Y(ly), geo.S(760f), Math.Max(2f, geo.S(3f)), Theme.Roxo, Theme.Rosa);
            float ty = ly + 44f;
            foreach (string line in Theme.Wrap(g, text, helpFont, geo.S(1150f)))
            {
                Theme.Text(g, geo.X(300f), geo.Y(ty), line, helpFont, Theme.Texto);
                ty += 39f;
            }
            float footMid = geo.Y(1036f);
            float right = geo.X(1884f);
            right = FootButton(g, geo, right, footMid, "Não", 'B', st.PadMode, footFont);
            right -= geo.S(36f);
            FootButton(g, geo, right, footMid, "Sim", 'A', st.PadMode, footFont);
        }

        private void DrawKeyBox(Graphics g, Geo geo, string key, float cx, float mid, bool filled, Color ink, Color bg)
        {
            Font kf = Theme.Head(geo.Px(19f));
            float kw = Theme.TextWidth(g, key, kf);
            float bw = Math.Max(geo.S(30f), kw + geo.S(12f));
            float bh = geo.S(22f);
            using (SolidBrush b = new SolidBrush(bg)) g.FillRectangle(b, cx - bw / 2f, mid - bh / 2f, bw, bh);
            Theme.Text(g, cx - kw / 2f, mid, key, kf, ink);
        }

        private float FootButton(Graphics g, Geo geo, float right, float mid, string word, char key, bool pad, Font footFont)
        {
            float r = geo.S(17f);
            float gap = geo.S(14f);
            Font keyFont = Theme.Head(geo.Px(19f));
            float keyW;
            if (key == 'T')
            {
                string k = pad ? "LB / RB" : "Q / E";
                float kw = Theme.TextWidth(g, k, keyFont);
                keyW = kw + geo.S(22f);
                using (Pen pen = new Pen(Theme.Texto, Math.Max(1f, geo.S(2f)))) g.DrawRectangle(pen, right - keyW, mid - r, keyW, 2f * r);
                Theme.Text(g, right - keyW + geo.S(11f), mid, k, keyFont, Theme.Texto);
            }
            else if (pad)
            {
                float cx = right - r;
                Theme.Ring(g, cx, mid, r - geo.S(1f), geo.S(2.2f), Theme.Texto);
                string kk = key.ToString();
                Font kf = Theme.Head(geo.Px(22f));
                float kw = Theme.TextWidth(g, kk, kf);
                Theme.Text(g, cx - kw / 2f, mid, kk, kf, Theme.Texto);
                keyW = 2f * r;
            }
            else
            {
                string txt;
                if (key == 'A') txt = "ENTER"; else if (key == 'B') txt = "ESC"; else if (key == 'X') txt = "F"; else if (key == 'Y') txt = "R"; else txt = key.ToString();
                float kw = Theme.TextWidth(g, txt, keyFont);
                keyW = kw + geo.S(22f);
                using (Pen pen = new Pen(Theme.Texto, Math.Max(1f, geo.S(2f)))) g.DrawRectangle(pen, right - keyW, mid - r, keyW, 2f * r);
                Theme.Text(g, right - keyW + geo.S(11f), mid, txt, keyFont, Theme.Texto);
            }
            float ww = Theme.TextWidth(g, word, footFont);
            float x = right - keyW - gap - ww;
            Theme.Text(g, x, mid, word, footFont, Theme.Texto);
            return x;
        }
    }

    internal static class ThemeWrapExt
    {
        public static List<string> WrapText(Graphics g, string text, Font f, float room)
        {
            return Theme.Wrap(g, text, f, room);
        }
    }
}
