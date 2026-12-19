using System;
using System.Drawing;
using System.Windows.Forms;

namespace VyboraOverlay
{
    internal class PerfForm : LayeredForm
    {
        private readonly PerfRenderer _renderer = new PerfRenderer();
        private Bitmap _bmp;

        public PerfForm() : base(true)
        {
        }

        public void Render(Config cfg, TelemetrySnapshot snapshot, string mode, Rectangle gameRect)
        {
            if (mode == "off" || !TargetValid || gameRect.Width < 64 || gameRect.Height < 64)
            {
                HidePanel();
                return;
            }
            int w = gameRect.Width;
            int h = gameRect.Height;
            if (_bmp == null || _bmp.Width != w || _bmp.Height != h)
            {
                if (_bmp != null) _bmp.Dispose();
                _bmp = Theme.NewCanvas(w, h);
            }
            _renderer.Render(_bmp, cfg, snapshot, mode);
            if (!IsShownNative) ShowOwnedNoActivate();
            Present(_bmp);
        }

        public void HidePanel()
        {
            if (IsShownNative) HideNative();
        }
    }
}
