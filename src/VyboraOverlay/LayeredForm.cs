using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VyboraOverlay
{
    internal class LayeredForm : Form
    {
        protected readonly bool ClickThrough;
        private IntPtr _memDc = IntPtr.Zero;
        private IntPtr _dib = IntPtr.Zero;
        private IntPtr _oldBmp = IntPtr.Zero;
        private IntPtr _bits = IntPtr.Zero;
        private int _dibW = 0, _dibH = 0;
        private bool _shownNative = false;
        private IntPtr _ownerHwnd = IntPtr.Zero;
        private Rectangle _targetRect = Rectangle.Empty;
        private bool _targetValid = false;
        private int _lastW = 0, _lastH = 0;

        public LayeredForm(bool clickThrough)
        {
            ClickThrough = clickThrough;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            AutoScaleMode = AutoScaleMode.None;
            TopMost = false;
            Location = new Point(0, 0);
            Size = new Size(1, 1);
            SetStyle(ControlStyles.UserPaint, false);
            SetStyle(ControlStyles.Opaque, true);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= Native.WS_EX_LAYERED | Native.WS_EX_TOOLWINDOW;
                if (ClickThrough) cp.ExStyle |= Native.WS_EX_TRANSPARENT | Native.WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override bool ShowWithoutActivation
        {
            get { return ClickThrough; }
        }

        // Owned by the game window: stays above the game, follows it across
        // monitors, minimizes/hides with it, and never floats over other apps.
        public void AttachToGame(IntPtr gameHwnd)
        {
            if (gameHwnd == IntPtr.Zero) return;
            if (!IsHandleCreated) CreateHandle();
            if (_ownerHwnd == gameHwnd) return;
            _ownerHwnd = gameHwnd;
            Native.SetWindowLongPtr(Handle, Native.GWLP_HWNDPARENT, gameHwnd);
            Native.SetWindowPos(Handle, IntPtr.Zero, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_FRAMECHANGED);
            // Re-attach if the handle was recreated by WinForms.
            if (IsHandleCreated) Native.SetWindowLongPtr(Handle, Native.GWLP_HWNDPARENT, gameHwnd);
        }

        public IntPtr OwnerGameHwnd { get { return _ownerHwnd; } }

        public void SetGameTarget(IntPtr owner, Rectangle rect, bool visible)
        {
            AttachToGame(owner);
            bool valid = visible && rect.Width >= 64 && rect.Height >= 64;
            bool wasValid = _targetValid;
            _targetRect = rect;
            _targetValid = valid;
            if (!valid)
            {
                if (_shownNative) HideNative();
                return;
            }
            if (_shownNative && _lastW > 0 && _lastH > 0)
            {
                Native.SetWindowPos(Handle, IntPtr.Zero, rect.X, rect.Y, _lastW, _lastH,
                    Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
            }
            if (!wasValid)
            {
                // Geometry came back (restored from minimize / monitor switch).
            }
        }

        public Rectangle TargetRect { get { return _targetRect; } }
        public bool TargetValid { get { return _targetValid; } }
        public bool IsShownNative { get { return _shownNative; } }

        public void ShowOwnedNoActivate()
        {
            if (_targetValid && _targetRect.Width >= 64 && _targetRect.Height >= 64)
            {
                if (!IsHandleCreated) CreateHandle();
                if (_ownerHwnd != IntPtr.Zero)
                {
                    Native.SetWindowLongPtr(Handle, Native.GWLP_HWNDPARENT, _ownerHwnd);
                }
                int w = _lastW > 0 ? _lastW : _targetRect.Width;
                int h = _lastH > 0 ? _lastH : _targetRect.Height;
                Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
                Native.SetWindowPos(Handle, IntPtr.Zero, _targetRect.X, _targetRect.Y, w, h,
                    Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                _shownNative = true;
            }
        }

        public void ShowOwnedActivated()
        {
            if (_targetValid && _targetRect.Width >= 64 && _targetRect.Height >= 64)
            {
                if (!IsHandleCreated) CreateHandle();
                if (_ownerHwnd != IntPtr.Zero)
                {
                    Native.SetWindowLongPtr(Handle, Native.GWLP_HWNDPARENT, _ownerHwnd);
                }
                base.Show();
                int w = _lastW > 0 ? _lastW : _targetRect.Width;
                int h = _lastH > 0 ? _lastH : _targetRect.Height;
                Native.SetWindowPos(Handle, IntPtr.Zero, _targetRect.X, _targetRect.Y, w, h,
                    Native.SWP_NOZORDER | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW);
                _shownNative = true;
            }
        }

        public void HideNative()
        {
            if (IsHandleCreated) Native.ShowWindow(Handle, Native.SW_HIDE);
            _shownNative = false;
        }

        private void EnsureDib(int w, int h)
        {
            if (_dib != IntPtr.Zero && _dibW == w && _dibH == h) return;
            FreeDib();
            IntPtr screenDc = Native.GetDC(IntPtr.Zero);
            try
            {
                _memDc = Native.CreateCompatibleDC(screenDc);
                Native.BITMAPINFO bi = new Native.BITMAPINFO();
                bi.bmiHeader.biSize = Marshal.SizeOf(typeof(Native.BITMAPINFOHEADER));
                bi.bmiHeader.biWidth = w;
                bi.bmiHeader.biHeight = -h; // top-down
                bi.bmiHeader.biPlanes = 1;
                bi.bmiHeader.biBitCount = 32;
                bi.bmiHeader.biCompression = 0;
                bi.bmiHeader.biSizeImage = w * h * 4;
                _dib = Native.CreateDIBSection(_memDc, ref bi, 0, out _bits, IntPtr.Zero, 0);
                if (_dib == IntPtr.Zero) throw new Exception("CreateDIBSection failed");
                _oldBmp = Native.SelectObject(_memDc, _dib);
                _dibW = w; _dibH = h;
            }
            finally { Native.ReleaseDC(IntPtr.Zero, screenDc); }
        }

        private void FreeDib()
        {
            if (_memDc != IntPtr.Zero)
            {
                if (_oldBmp != IntPtr.Zero) Native.SelectObject(_memDc, _oldBmp);
                if (_dib != IntPtr.Zero) Native.DeleteObject(_dib);
                Native.DeleteDC(_memDc);
            }
            _memDc = IntPtr.Zero; _dib = IntPtr.Zero; _oldBmp = IntPtr.Zero; _bits = IntPtr.Zero;
            _dibW = 0; _dibH = 0;
        }

        protected override void Dispose(bool disposing)
        {
            FreeDib();
            base.Dispose(disposing);
        }

        public void Present(Bitmap bmp)
        {
            if (bmp == null) return;
            if (!IsHandleCreated) CreateHandle();
            int w = bmp.Width, h = bmp.Height;
            int px = _targetValid ? _targetRect.X : 0;
            int py = _targetValid ? _targetRect.Y : 0;
            if (IsHandleCreated)
            {
                Native.SetWindowPos(Handle, IntPtr.Zero, px, py, w, h,
                    Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
            }
            EnsureDib(w, h);
            BitmapData data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            try
            {
                int rowBytes = w * 4;
                for (int y = 0; y < h; y++)
                {
                    IntPtr src = new IntPtr(data.Scan0.ToInt64() + (long)y * data.Stride);
                    IntPtr dst = new IntPtr(_bits.ToInt64() + (long)y * rowBytes);
                    Native.CopyMemory(dst, src, (uint)rowBytes);
                }
            }
            finally { bmp.UnlockBits(data); }

            Native.POINT dstPt = new Native.POINT();
            dstPt.X = px; dstPt.Y = py;
            Native.SIZE size = new Native.SIZE();
            size.Width = w; size.Height = h;
            Native.POINT srcPt = new Native.POINT();
            Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION();
            blend.BlendOp = Native.AC_SRC_OVER;
            blend.BlendFlags = 0;
            blend.SourceConstantAlpha = 255;
            blend.AlphaFormat = Native.AC_SRC_ALPHA;
            Native.UpdateLayeredWindow(Handle, IntPtr.Zero, ref dstPt, ref size, _memDc, ref srcPt, 0, ref blend, Native.ULW_ALPHA);
            _lastW = w; _lastH = h;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Layered window painted via UpdateLayeredWindow only.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
        }
    }
}
