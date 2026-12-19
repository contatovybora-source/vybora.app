using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;

namespace VyboraOverlay
{
    internal class PerfRenderer
    {
        private static readonly Dictionary<string, Color> PoolColors = new Dictionary<string, Color>(StringComparer.OrdinalIgnoreCase)
        {
            { "AliasPool", Color.FromArgb(168, 85, 247) },
            { "Streamed", Color.FromArgb(255, 45, 120) },
            { "Geometry", Color.FromArgb(34, 211, 238) },
            { "Textures", Color.FromArgb(201, 242, 78) },
            { "Copies", Color.FromArgb(250, 180, 60) },
            { "RayTracing", Color.FromArgb(248, 113, 113) },
            { "FedHeap", Color.FromArgb(56, 189, 248) },
            { "Bind", Color.FromArgb(45, 212, 191) },
            { "FrameGen", Color.FromArgb(244, 114, 182) },
            { "Sharpen", Color.FromArgb(134, 239, 172) },
            { "Upload", Color.FromArgb(163, 230, 53) },
            { "ReadBack", Color.FromArgb(214, 178, 138) },
            { "Diagnostics", Color.FromArgb(168, 159, 150) }
        };

        public static Color PoolColor(string name)
        {
            Color c;
            if (PoolColors.TryGetValue(name, out c)) return c;
            return Theme.Muted;
        }

        private static string FmtGb(int mb) { return (mb / 1024.0).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " GB"; }

        private static Color TempColor(double c)
        {
            if (double.IsNaN(c)) return Theme.Muted;
            if (c >= 78) return Theme.Rosa;
            if (c >= 68) return Color.FromArgb(251, 191, 36);
            if (c >= 55) return Theme.Lima;
            return Theme.Ciano;
        }

        private static Color VramColor(TelemetrySnapshot s)
        {
            if (!s.HasCardData) return Theme.Texto;
            if (s.BudgetMb > 0 && s.CardMb > s.BudgetMb) return Theme.Rosa;
            if (s.TargetMb > 0 && s.CardMb > s.TargetMb) return Color.FromArgb(251, 191, 36);
            return Theme.Lima;
        }

        public void Render(Bitmap bmp, Config cfg, TelemetrySnapshot s, string mode)
        {
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAlias;
                g.CompositingQuality = CompositingQuality.HighQuality;
                if (mode == "small") DrawSmall(g, cfg, s, bmp.Width, bmp.Height);
                else DrawMedium(g, cfg, s, bmp.Width, bmp.Height);
            }
        }

        private void DrawSmall(Graphics g, Config cfg, TelemetrySnapshot s, int w, int h)
        {
            float u = (h / 1080f) * (cfg.PanelScale / 100f);
            float fs = 14f * u;
            Font labelFont = Theme.Ui(fs, false);
            Font figFont = Theme.Ui(fs, true);
            float pad = 12f * u;
            float gapGroup = 14f * u;
            float gapSmall = 5f * u;
            bool active = s.FramesAvailable;
            // Com FG ativo, o F9 mostra apenas o resultado final (quadros mostrados),
            // identificado como "fps" — sem exibir separadamente o FPS base e o FG.
            double mult = (active && s.FgMultiplier > 1) ? (double)s.FgMultiplier : 1.0;
            string fpsTxt = active && s.Fps > 0 ? Math.Round(s.Fps * mult).ToString("0") : "--";
            string msTxt = active && s.FrameMs > 0 ? (s.FrameMs / mult).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) : "--";
            string lowTxt = (active && s.Counted && s.Low1Fps > 0) ? Math.Round(s.Low1Fps * mult).ToString("0") : "--";
            string vramTxt = s.HasCardData ? FmtGb(s.CardMb) + "/" + FmtGb(s.BudgetMb) : "--";
            string ramTxt = s.RamGb > 0 ? s.RamGb.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " GB" : "--";

            List<string> texts = new List<string>();
            List<bool> bold = new List<bool>();
            List<Color> colors = new List<Color>();
            List<bool> groupStart = new List<bool>();
            Action<string, bool, Color, bool> add = (t, b, c, grp) => { texts.Add(t); bold.Add(b); colors.Add(c); groupStart.Add(grp); };
            add(fpsTxt, true, Theme.Texto, true);
            add("fps", false, Theme.Muted, false);
            if (cfg.PanelSmallDetail)
            {
                add(msTxt, true, Theme.Texto, true); add("ms", false, Theme.Muted, false);
                add("1%", false, Theme.Muted, true); add(lowTxt, true, Theme.Texto, false);
            }
            if (cfg.GpuTemp)
            {
                add("GPU", false, Theme.Muted, true);
                if (!double.IsNaN(s.GpuUse) && !double.IsNaN(s.GpuTemp))
                {
                    add(Math.Round(s.GpuUse).ToString("0") + "%", true, Theme.Texto, false);
                    add(Math.Round(s.GpuTemp).ToString("0") + "°C", true, TempColor(s.GpuTemp), true);
                }
                else if (!double.IsNaN(s.GpuTemp))
                {
                    add(Math.Round(s.GpuTemp).ToString("0") + "°C", true, TempColor(s.GpuTemp), true);
                }
                else if (!double.IsNaN(s.GpuUse))
                {
                    add(Math.Round(s.GpuUse).ToString("0") + "%", true, Theme.Texto, true);
                }
                else
                {
                    add("--", true, Theme.Muted, true);
                }
            }
            add("VRAM", false, Theme.Muted, true); add(vramTxt, true, VramColor(s), false);
            add("RAM", false, Theme.Muted, true); add(ramTxt, true, Theme.Texto, false);

            List<float> widths = new List<float>();
            float totalW = 0f;
            for (int i = 0; i < texts.Count; i++)
            {
                float tw = Theme.TextWidth(g, texts[i], bold[i] ? figFont : labelFont);
                widths.Add(tw);
                if (i > 0) totalW += groupStart[i] ? gapGroup : gapSmall;
                totalW += tw;
            }
            float boxW = totalW + pad * 2f;
            float boxH = 29f * u;
            float x0 = (w - boxW) / 2f;
            float y0 = 8f * u;
            int alpha = (int)Math.Round(255.0 * (0.55 + 0.45 * Math.Min(1.0, Math.Max(0, cfg.PanelOpacity / 100.0))));
            using (SolidBrush bg = new SolidBrush(Color.FromArgb(alpha, 11, 7, 22))) g.FillPath(bg, Theme.RoundRect(x0, y0, boxW, boxH, 8f * u));
            Theme.OutlineRound(g, x0, y0, boxW, boxH, 8f * u, Math.Max(1f, 1.2f * u), Color.FromArgb(110, Theme.Roxo));
            Theme.FillGradient(g, x0 + 10f * u, y0, boxW - 20f * u, Math.Max(1.5f, 2f * u), Color.FromArgb(190, Theme.Roxo), Color.FromArgb(190, Theme.Rosa));
            float tx = x0 + pad;
            float mid = y0 + boxH / 2f;
            for (int i = 0; i < texts.Count; i++)
            {
                if (i > 0) tx += groupStart[i] ? gapGroup : gapSmall;
                Theme.Text(g, tx, mid, texts[i], bold[i] ? figFont : labelFont, colors[i]);
                tx += widths[i];
            }
        }

        private void DrawMedium(Graphics g, Config cfg, TelemetrySnapshot s, int w, int h)
        {
            float u = (h / 1080f) * (cfg.PanelScale / 100f);
            float pw = 420f * u;
            int alpha = (int)Math.Round(255.0 * (0.55 + 0.45 * Math.Min(1.0, Math.Max(0, cfg.PanelOpacity / 100.0))));
            Color bg = Color.FromArgb(alpha, 11, 7, 22);
            float pad = 16f * u;

            // Pools: top 5 named pools plus "Outros" (rest), max 6 entries in 2 columns = 3 rows
            List<PoolValue> pools = new List<PoolValue>();
            if (s.Pools != null) pools.AddRange(s.Pools);
            pools.Sort((a, b) => b.Mb.CompareTo(a.Mb));
            int totalNamed = 0;
            foreach (PoolValue p in pools) totalNamed += p.Mb;
            List<PoolValue> shownPools = new List<PoolValue>();
            int usedMb = 0;
            int maxNamed = 5;
            foreach (PoolValue p in pools)
            {
                if (shownPools.Count >= maxNamed) break;
                if (p.Mb < 48) break;
                shownPools.Add(p);
                usedMb += p.Mb;
            }
            int rest = totalNamed - usedMb;
            if (rest >= 32) shownPools.Add(new PoolValue("Outros", rest));
            int poolRows = (shownPools.Count + 1) / 2;

            float headerH = 72f * u;
            float graphH = 54f * u;
            float rowH = 22f * u;
            float barH = 8f * u;
            float poolRowH = rowH * 0.80f;
            float footerH = 18f * u;
            bool showGpu = cfg.GpuTemp || !double.IsNaN(s.GpuUse) || !double.IsNaN(s.GpuTemp);
            int rowCount = 3 + (showGpu ? 1 : 0) + 1 + 1; // lows(3) + GPU + CPU/RAM + VRAM

            float hTotal = pad + headerH + graphH + rowCount * rowH + barH + 8f * u;
            if (poolRows > 0) hTotal += poolRows * poolRowH + 4f * u;
            hTotal += footerH + pad;
            float maxH = h - 24f * u;
            if (hTotal > maxH) hTotal = maxH;

            float px, py;
            float margin = 16f * u;
            if (cfg.PanelCorner.EndsWith("right")) px = w - pw - margin; else px = margin;
            if (cfg.PanelCorner.StartsWith("bottom")) py = h - hTotal - margin; else py = margin;
            if (px < 0) px = 0; if (py < 0) py = 0;

            using (GraphicsPath path = Theme.RoundRect(px, py, pw, hTotal, 12f * u))
            using (SolidBrush b = new SolidBrush(bg)) g.FillPath(b, path);
            Theme.OutlineRound(g, px, py, pw, hTotal, 12f * u, Math.Max(1f, 1.3f * u), Color.FromArgb(120, Theme.Roxo));
            Theme.FillGradient(g, px + 14f * u, py, pw - 28f * u, Math.Max(2f, 2.2f * u), Color.FromArgb(230, Theme.Roxo), Color.FromArgb(230, Theme.Rosa));

            float x = px + pad;
            float right = px + pw - pad;
            float curY = py + pad;

            // Header line
            Theme.Text(g, x, curY + 7f * u, "VYBORA", Theme.Ui(11.5f * u, true), Theme.Ciano);
            Theme.TextRight(g, right, curY + 7f * u, "F9  ·  F10", Theme.Ui(10.5f * u, false), Theme.Muted);
            curY += 16f * u;

            // FPS + frame time (com FG ativo: apenas o resultado final como "fps")
            bool active = s.FramesAvailable;
            double mult = (active && s.FgMultiplier > 1) ? (double)s.FgMultiplier : 1.0;
            string fpsTxt = active && s.Fps > 0 ? Math.Round(s.Fps * mult).ToString("0") : "--";
            Font bigFont = Theme.Head(44f * u);
            Font fpsSmall = Theme.Ui(13f * u, false);
            Theme.Text(g, x, curY + 22f * u, fpsTxt, bigFont, Theme.Texto);
            float fw = Theme.TextWidth(g, fpsTxt, bigFont);
            float tx = x + fw + 6f * u;
            Theme.Text(g, tx, curY + 29f * u, "fps", fpsSmall, Theme.Muted);

            Font msFont = Theme.Head(24f * u);
            string msTxt = active && s.FrameMs > 0 ? (s.FrameMs / mult).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms" : "-- ms";
            Theme.TextRight(g, right, curY + 20f * u, msTxt, msFont, Theme.Ciano);
            string lowLine = active ? ("1% " + (s.Counted ? Math.Round(s.Low1Fps * mult).ToString("0") + " fps" : "--")) : "aguardando dados";
            Theme.TextRight(g, right, curY + 39f * u, lowLine, Theme.Ui(10.5f * u, false), Theme.Muted);
            curY += headerH - 14f * u;

            // Frame-time graph
            float gx = x, gy = curY, gw = right - x, gh = graphH - 8f * u;
            Theme.FillRound(g, gx, gy, gw, gh, 5f * u, Color.FromArgb(150, 7, 6, 13));
            if (active && s.Graph != null && s.Graph.Length > 0)
            {
                double longestDisp = s.LongestMs / mult;
                double medianDisp = s.GraphMedian / mult;
                double top = Math.Max(longestDisp, 33.3);
                int n = s.Graph.Length;
                int bars = Math.Min(n, 90);
                float bw = gw / 90f;
                for (int i = 0; i < bars; i++)
                {
                    double ms = s.Graph[n - bars + i] / mult;
                    float frac = (float)Math.Min(1.0, ms / top);
                    if (frac < 0.03f) frac = 0.03f;
                    float bh = gh * frac;
                    Color c = ms > 1.5 * medianDisp ? Theme.Rosa : (ms > 1.15 * medianDisp ? Color.FromArgb(251, 191, 36) : Theme.Roxo);
                    float bx = gx + i * bw;
                    using (SolidBrush b = new SolidBrush(Color.FromArgb(230, c)))
                        g.FillRectangle(b, bx, gy + gh - bh, Math.Max(1f, bw - 1f * u), bh);
                }
                using (Pen p = new Pen(Color.FromArgb(55, Theme.Texto), 1f))
                {
                    float y60 = gy + gh * (float)(1f - Math.Min(1f, (1000.0 / 60.0) / Math.Max(longestDisp, 33.3)));
                    g.DrawLine(p, gx, y60, gx + gw, y60);
                }
            }
            curY += graphH;

            Font rowFont = Theme.Ui(13f * u, false);
            Font rowValFont = Theme.Ui(13f * u, true);
            Action<string, string, Color> DrawRow = (label, value, valueColor) =>
            {
                float mid = curY + rowH / 2f;
                Theme.Text(g, x, mid, label, rowFont, Theme.Muted);
                Theme.TextRight(g, right, mid, value, rowValFont, valueColor);
                curY += rowH;
            };

            DrawRow("1% low", active && s.Counted && s.Low1Fps > 0 ? Math.Round(s.Low1Fps * mult).ToString("0") + " fps" : "--", Theme.Texto);
            DrawRow("0.1% low", active && s.Counted && s.Low01Fps > 0 ? Math.Round(s.Low01Fps * mult).ToString("0") + " fps" : "--", Theme.Texto);
            DrawRow("Quadro mais longo", active && s.LongestMs > 0 ? (s.LongestMs / mult).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " ms" : "--", Theme.Texto);
            if (showGpu)
            {
                string gpuTxt = "";
                Color gpuCol = Theme.Texto;
                if (!double.IsNaN(s.GpuUse)) gpuTxt = Math.Round(s.GpuUse).ToString("0") + "%";
                if (!double.IsNaN(s.GpuUse) && (!double.IsNaN(s.GpuTemp) || cfg.GpuTemp)) gpuTxt += "  ·  ";
                if (cfg.GpuTemp)
                {
                    if (double.IsNaN(s.GpuTemp)) gpuTxt += "—";
                    else gpuTxt += Math.Round(s.GpuTemp).ToString("0") + " °C";
                    gpuCol = TempColor(s.GpuTemp);
                    if (!double.IsNaN(s.GpuHotspot)) gpuTxt += "  (hot " + Math.Round(s.GpuHotspot).ToString("0") + " °C)";
                }
                if (gpuTxt.Length == 0) gpuTxt = "—";
                DrawRow("GPU", gpuTxt, gpuCol);
            }
            string cpuRam = (s.CpuPct > 0 ? Math.Round(s.CpuPct).ToString("0") + "%" : "—") + "  ·  " + (s.RamGb > 0 ? s.RamGb.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " GB" : "—");
            DrawRow("CPU / RAM", cpuRam, Theme.Texto);

            // VRAM row + bar + pools
            string vramTxt = s.HasCardData ? FmtGb(s.CardMb) + " / " + FmtGb(s.BudgetMb) : "aguardando log";
            DrawRow("VRAM (uso / orçamento)", vramTxt, VramColor(s));
            if (s.HasCardData)
            {
                float barW = right - x;
                float totalMb = Math.Max(Math.Max(s.BudgetMb, s.CardMb), Math.Max(totalNamed, 1));
                using (SolidBrush bg2 = new SolidBrush(Color.FromArgb(160, 7, 6, 13))) g.FillPath(bg2, Theme.RoundRect(x, curY, barW, barH, barH / 2f));
                float bx = x;
                foreach (PoolValue p in pools)
                {
                    float bw2 = barW * (p.Mb / totalMb);
                    if (bw2 < 1f) continue;
                    using (SolidBrush b = new SolidBrush(PoolColor(p.Name))) g.FillRectangle(b, bx, curY + 1f * u, Math.Max(1f, bw2 - 0.5f), barH - 2f * u);
                    bx += bw2;
                }
                if (s.BudgetMb > 0)
                {
                    float markX = x + barW * Math.Min(1f, s.BudgetMb / totalMb);
                    using (Pen p = new Pen(Theme.Texto, Math.Max(1f, 1.3f * u))) g.DrawLine(p, markX, curY - 1f * u, markX, curY + barH + 1f * u);
                }
                curY += barH + 8f * u;
                float colW = (right - x - 8f * u) / 2f;
                Font poolFont = Theme.Ui(11.5f * u, false);
                Font poolValFont = Theme.Ui(11.5f * u, true);
                int idx = 0;
                foreach (PoolValue p in shownPools)
                {
                    int col = idx % 2; int row = idx / 2;
                    float rx = x + col * (colW + 8f * u);
                    float ry = curY + row * poolRowH + poolRowH * 0.35f;
                    Theme.Disc(g, rx + 4.5f * u, ry, 3.5f * u, PoolColor(p.Name));
                    Theme.Text(g, rx + 12f * u, ry, p.Name, poolFont, Theme.Texto);
                    Theme.TextRight(g, rx + colW - 2f * u, ry, p.Mb.ToString("0") + " MB", poolValFont, Theme.Texto);
                    idx++;
                }
                curY += poolRows * poolRowH + 4f * u;
            }
            else
            {
                curY += barH + 8f * u;
            }

            string footer = active ? "dados reais · LARP_FRAMETIMES + log + ADL" : "aguardando os primeiros quadros...";
            Theme.Text(g, x, curY + 8f * u, footer, Theme.Ui(9.5f * u, false), Theme.Muted);
            if (s.Pipelines >= 0)
                Theme.TextRight(g, right, curY + 8f * u, "Pipelines " + s.Pipelines.ToString("0"), Theme.Ui(9.5f * u, false), Theme.Muted);
        }
    }
}
