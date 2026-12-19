using System;
using System.Drawing;
using System.Windows.Forms;

namespace VyboraOverlay
{
    internal class MenuForm : LayeredForm
    {
        private readonly Config _cfg;
        private readonly OptionCatalog _catalog;
        private readonly MenuRenderer _renderer;
        public MenuState State;
        private Bitmap _bmp;
        private bool _allowClose = false;
        public Action OnCloseRequested;
        public Action<string> ActionHandler;
        private uint _lastPadButtons = 0;

        public MenuForm(Config cfg, OptionCatalog catalog)
            : base(false)
        {
            _cfg = cfg;
            _catalog = catalog;
            _renderer = new MenuRenderer(catalog);
            KeyPreview = true;
            StartPosition = FormStartPosition.Manual;
        }

        public void OpenMenu()
        {
            _cfg.LoadOverlay();
            State = new MenuState(_cfg, _catalog);
            State.ActionRequested = HandleAction;
            State.NoteChanged = delegate(string note) { RenderAndPresent(); };
            State.TabIndex = 0;
            State.SelectedRow = 0;
            while (State.SelectedRow < State.CurrentRows.Count && State.CurrentRows[State.SelectedRow].IsHeading) State.SelectedRow++;
            RenderAndPresent();
            EnsureForeground();
            _lastPadButtons = 0;
        }

        public void EnsureForeground()
        {
            if (State == null || !TargetValid) return;
            if (!IsShownNative) ShowOwnedActivated();
            IntPtr fg = Native.GetForegroundWindow();
            if (fg == Handle) return;
            uint fgPid;
            uint fgThread = Native.GetWindowThreadProcessId(fg, out fgPid);
            uint myThread = Native.GetCurrentThreadId();
            if (fgThread != 0 && fgThread != myThread) Native.AttachThreadInput(myThread, fgThread, true);
            try
            {
                Native.BringWindowToTop(Handle);
                Native.SetForegroundWindow(Handle);
                Activate();
                Focus();
            }
            finally
            {
                if (fgThread != 0 && fgThread != myThread) Native.AttachThreadInput(myThread, fgThread, false);
            }
        }

        public void CloseMenu()
        {
            MenuState st = State;
            State = null;
            if (st != null) st.Choosing = false;
            HideNative();
            try { base.Hide(); } catch { }
            if (_bmp != null) { _bmp.Dispose(); _bmp = null; }
        }

        public void HideForGame()
        {
            if (State != null) State.Choosing = false;
            HideNative();
            try { base.Hide(); } catch { }
        }

        private void HandleAction(string action)
        {
            if (action == "close") { CloseMenu(); if (OnCloseRequested != null) OnCloseRequested(); return; }
            if (action == "overlay-changed") { RenderAndPresent(); }
            if (ActionHandler != null) ActionHandler(action);
        }

        public void RenderAndPresent()
        {
            if (State == null || !TargetValid) return;
            Rectangle tr = TargetRect;
            int w = tr.Width;
            int h = tr.Height;
            if (w < 64 || h < 64) return;
            Bitmap next = _renderer.Render(State, w, h);
            if (!IsShownNative) ShowOwnedActivated();
            Present(next);
            if (_bmp != null) _bmp.Dispose();
            _bmp = next;
        }

        public void SelectTab(int index)
        {
            if (State == null) return;
            State.TabIndex = ((index % _catalog.Tabs.Count) + _catalog.Tabs.Count) % _catalog.Tabs.Count;
            State.SelectedRow = 0;
            while (State.SelectedRow < State.CurrentRows.Count && State.CurrentRows[State.SelectedRow].IsHeading) State.SelectedRow++;
            State.Choosing = false;
            RenderAndPresent();
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (!IsShownNative || State == null) return base.ProcessCmdKey(ref msg, keyData);
            Keys k = keyData & Keys.KeyCode;
            bool shift = (keyData & Keys.Shift) == Keys.Shift;
            if (HandleRawKey((int)k, shift)) return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }

        public bool HandleRawKey(int vk, bool shift)
        {
            if (!IsShownNative || State == null) return false;
            if (vk == Native.VK_F10) { State.Back(); RenderAndPresent(); return true; }
            if (vk == 0x26) { State.SetPad(false); State.MoveSelection(-1); RenderAndPresent(); return true; }
            if (vk == 0x28) { State.SetPad(false); State.MoveSelection(1); RenderAndPresent(); return true; }
            if (vk == 0x25 || vk == 0x27)
            {
                State.SetPad(false);
                int dir = vk == 0x27 ? 1 : -1;
                if (State.Choosing) State.MoveSelection(dir);
                else if (State.Confirm == ConfirmMode.None)
                {
                    RowDef r = State.CurrentRows[State.SelectedRow];
                    if (r.Option != null) State.CycleValue(r.Option, dir);
                }
                RenderAndPresent();
                return true;
            }
            if (vk == 0x0D || vk == 0x20)
            {
                State.SetPad(false);
                State.ConfirmSelection();
                RenderAndPresent();
                return true;
            }
            if (vk == 0x1B)
            {
                State.SetPad(false);
                State.Back();
                RenderAndPresent();
                return true;
            }
            if (vk == 0x09 || vk == 0x22 || vk == 0x45)
            {
                State.SetPad(false);
                if (State.Confirm == ConfirmMode.None) { State.MoveTab(shift ? -1 : 1); RenderAndPresent(); }
                return true;
            }
            if (vk == 0x21 || vk == 0x51)
            {
                State.SetPad(false);
                if (State.Confirm == ConfirmMode.None) { State.MoveTab(-1); RenderAndPresent(); }
                return true;
            }
            if (vk == 0x46) { State.SetPad(false); State.RequestResetTab(); RenderAndPresent(); return true; }
            if (vk == 0x52) { State.SetPad(false); State.RequestResetAll(); RenderAndPresent(); return true; }
            return false;
        }

        public bool IsMenuKey(int vk)
        {
            if (vk == Native.VK_F10) return true;
            switch (vk)
            {
                case 0x26: case 0x28: case 0x25: case 0x27:
                case 0x0D: case 0x1B: case 0x09: case 0x21: case 0x22:
                case 0x51: case 0x45: case 0x46: case 0x52: case 0x20:
                    return true;
            }
            return false;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (!IsShownNative || State == null) return;
            State.SetPad(false);
            if (State.Confirm != ConfirmMode.None)
            {
                RenderAndPresent();
                return;
            }
            foreach (TabHit th in _renderer.TabHits)
            {
                if (th.Rect.Contains(e.X, e.Y))
                {
                    State.TabIndex = th.Index;
                    State.SelectedRow = 0;
                    while (State.SelectedRow < State.CurrentRows.Count && State.CurrentRows[State.SelectedRow].IsHeading) State.SelectedRow++;
                    State.Choosing = false;
                    RenderAndPresent();
                    return;
                }
            }
            foreach (RowHit rh in _renderer.RowHits)
            {
                if (!rh.Rect.Contains(e.X, e.Y)) continue;
                bool wasSelected = rh.Index == State.SelectedRow;
                State.SelectedRow = rh.Index;
                RowDef r = State.CurrentRows[rh.Index];
                if (r.Option != null && r.Option.Choices.Count > 1)
                {
                    float midX = rh.Rect.Left + rh.Rect.Width * 0.78f;
                    if (e.X >= midX || wasSelected)
                    {
                        State.CycleValue(r.Option, e.X >= midX ? 1 : -1);
                    }
                }
                else if (wasSelected)
                {
                    State.ConfirmSelection();
                }
                RenderAndPresent();
                return;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (!IsShownNative || State == null) return;
            State.MoveSelection(e.Delta > 0 ? -1 : 1);
            RenderAndPresent();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!_allowClose) { e.Cancel = true; CloseMenu(); if (OnCloseRequested != null) OnCloseRequested(); return; }
            base.OnFormClosing(e);
        }

        public void AllowClose()
        {
            _allowClose = true;
        }

        // Gamepad polling (XInput): called by the app context timer while the menu is open.
        public void PollGamepad()
        {
            if (!IsShownNative || State == null) return;
            XInput.XINPUT_STATE st;
            if (!XInput.GetState(0, out st)) return;
            ushort b = st.Gamepad.wButtons;
            short lx = st.Gamepad.sThumbLX, ly = st.Gamepad.sThumbLY;
            if (ly > 18000) b |= XInput.DPAD_UP; else if (ly < -18000) b |= XInput.DPAD_DOWN;
            if (lx < -18000) b |= XInput.DPAD_LEFT; else if (lx > 18000) b |= XInput.DPAD_RIGHT;
            ushort pressed = (ushort)(b & ~_lastPadButtons);
            _lastPadButtons = b;
            if (pressed == 0) return;
            State.SetPad(true);
            bool handled = false;
            if ((pressed & XInput.DPAD_UP) != 0) { State.MoveSelection(-1); handled = true; }
            if ((pressed & XInput.DPAD_DOWN) != 0) { State.MoveSelection(1); handled = true; }
            if ((pressed & XInput.DPAD_LEFT) != 0)
            {
                if (State.Choosing) State.MoveSelection(-1);
                else if (State.Confirm == ConfirmMode.None)
                {
                    RowDef r = State.CurrentRows[State.SelectedRow];
                    if (r.Option != null) State.CycleValue(r.Option, -1);
                }
                handled = true;
            }
            if ((pressed & XInput.DPAD_RIGHT) != 0)
            {
                if (State.Choosing) State.MoveSelection(1);
                else if (State.Confirm == ConfirmMode.None)
                {
                    RowDef r = State.CurrentRows[State.SelectedRow];
                    if (r.Option != null) State.CycleValue(r.Option, 1);
                }
                handled = true;
            }
            if ((pressed & XInput.A) != 0) { State.ConfirmSelection(); handled = true; }
            if ((pressed & XInput.B) != 0) { State.Back(); handled = true; }
            if ((pressed & XInput.X) != 0) { State.RequestResetTab(); handled = true; }
            if ((pressed & XInput.Y) != 0) { State.RequestResetAll(); handled = true; }
            if ((pressed & XInput.LEFT_SHOULDER) != 0) { if (State.Confirm == ConfirmMode.None) State.MoveTab(-1); handled = true; }
            if ((pressed & XInput.RIGHT_SHOULDER) != 0) { if (State.Confirm == ConfirmMode.None) State.MoveTab(1); handled = true; }
            if (handled) RenderAndPresent();
        }
    }
}
