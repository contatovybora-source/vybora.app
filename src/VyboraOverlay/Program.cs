using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace VyboraOverlay
{
    internal static class Program
    {
        private static string ArgValue(string[] args, string name)
        {
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i].Equals("--" + name, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
            return null;
        }

        private static bool HasFlag(string[] args, string name)
        {
            foreach (string a in args) if (a.Equals("--" + name, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        [STAThread]
        private static void Main(string[] args)
        {
            Native.EnableDpiAwareness();
            Config cfg = Config.Load(args);

            string previewMenu = ArgValue(args, "preview-menu");
            string previewF9 = ArgValue(args, "preview-f9");
            if (!string.IsNullOrEmpty(previewMenu) || !string.IsNullOrEmpty(previewF9))
            {
                RunPreview(cfg, args, previewMenu, previewF9);
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, "Local\\VyboraOverlayInstance", out createdNew))
            {
                if (!createdNew) return;
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e)
                {
                    try { File.AppendAllText(Path.Combine(cfg.DataDir, "vybora-overlay.log"), DateTime.Now + " ERRO: " + e.Exception + "\r\n"); } catch { }
                };
                OverlayContext ctx = new OverlayContext(cfg);
                Application.Run(ctx);
            }
        }

        private static void RunPreview(Config cfg, string[] args, string previewMenu, string previewF9)
        {
            int w = Screen.PrimaryScreen.Bounds.Width;
            int h = Screen.PrimaryScreen.Bounds.Height;
            int wArg, hArg;
            if (int.TryParse(ArgValue(args, "w"), out wArg) && int.TryParse(ArgValue(args, "h"), out hArg)) { w = wArg; h = hArg; }
            if (!string.IsNullOrEmpty(previewMenu))
            {
                OptionCatalog cat = new OptionCatalog();
                MenuState st = new MenuState(cfg, cat);
                int tab = 0;
                int.TryParse(ArgValue(args, "tab"), out tab);
                if (tab > 0 && tab < cat.Tabs.Count)
                {
                    st.TabIndex = tab;
                    st.SelectedRow = 0;
                    while (st.SelectedRow < st.CurrentRows.Count && st.CurrentRows[st.SelectedRow].IsHeading) st.SelectedRow++;
                }
                int row = -1;
                if (int.TryParse(ArgValue(args, "row"), out row))
                {
                    int count = 0;
                    for (int i = 0; i < st.CurrentRows.Count; i++)
                    {
                        if (st.CurrentRows[i].IsHeading) continue;
                        if (count == row) { st.SelectedRow = i; break; }
                        count++;
                    }
                }
                if (HasFlag(args, "choosing")) st.Choosing = true;
                string confirm = ArgValue(args, "confirm");
                if (confirm == "restart") st.Confirm = ConfirmMode.Restart;
                if (confirm == "tab") st.Confirm = ConfirmMode.ResetTab;
                if (confirm == "all") st.Confirm = ConfirmMode.ResetAll;
                st.PendingRestart = HasFlag(args, "pending");
                MenuRenderer r = new MenuRenderer(cat);
                using (Bitmap bmp = r.Render(st, w, h))
                {
                    SaveComposite(bmp, previewMenu);
                }
                Console.WriteLine("preview menu salvo: " + previewMenu);
                return;
            }
            if (!string.IsNullOrEmpty(previewF9))
            {
                string mode = ArgValue(args, "preview-mode");
                if (string.IsNullOrEmpty(mode)) mode = "medium";
                Telemetry t = new Telemetry(cfg);
                t.Update(0);
                TelemetrySnapshot s = t.Snapshot;
                if (HasFlag(args, "demo"))
                {
                    s.Fps = 24.6; s.FrameMs = 40.6; s.Low1Fps = 18.9; s.Low01Fps = 14.2; s.LongestMs = 118.0; s.Counted = true; s.FramesAvailable = true;
                    s.FgMultiplier = 2; s.FgName = "XeSS";
                    s.Graph = new double[120];
                    Random rnd = new Random(7);
                    for (int i = 0; i < 120; i++)
                    {
                        double baseMs = (i > 95 && i < 106) ? 60 + rnd.Next(0, 45) : 38 + rnd.Next(0, 8);
                        s.Graph[i] = baseMs;
                    }
                    s.GraphMedian = 41.0;
                    s.HasCardData = true; s.CardMb = 7291; s.BudgetMb = 6990; s.TargetMb = 6684; s.Level = 4; s.Pipelines = 7894;
                    s.Pools = new System.Collections.Generic.List<PoolValue>
                    {
                        new PoolValue("AliasPool", 1359), new PoolValue("Streamed", 1159), new PoolValue("Geometry", 864),
                        new PoolValue("Textures", 785), new PoolValue("Copies", 659), new PoolValue("RayTracing", 594),
                        new PoolValue("FedHeap", 174), new PoolValue("Bind", 78), new PoolValue("FrameGen", 6)
                    };
                    s.GpuAvailable = true; s.GpuTemp = 58; s.GpuHotspot = 67; s.GpuUse = 96; s.RamGb = 9.4; s.CpuPct = 31; s.PcCpuPct = 42;
                }
                PerfRenderer pr = new PerfRenderer();
                using (Bitmap bmp = Theme.NewCanvas(w, h))
                {
                    pr.Render(bmp, cfg, s, mode);
                    SaveComposite(bmp, previewF9);
                }
                Console.WriteLine("preview F9 salvo: " + previewF9 + " modo=" + mode + " temp=" + s.GpuTemp);
                return;
            }
        }

        private static void SaveComposite(Bitmap src, string path)
        {
            using (Bitmap dst = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb))
            using (Graphics g = Graphics.FromImage(dst))
            {
                using (System.Drawing.Drawing2D.LinearGradientBrush bg = new System.Drawing.Drawing2D.LinearGradientBrush(
                    new Point(0, 0), new Point(src.Width, src.Height), Color.FromArgb(38, 46, 60), Color.FromArgb(74, 92, 74)))
                    g.FillRectangle(bg, 0, 0, dst.Width, dst.Height);
                g.DrawImageUnscaled(src, 0, 0);
                dst.Save(path, ImageFormat.Png);
            }
        }
    }
}
