using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace VyboraOverlay
{
    internal class OverlayContext : ApplicationContext
    {
        private readonly Config _cfg;
        private readonly OptionCatalog _catalog;
        private readonly Telemetry _telemetry;
        private readonly MenuForm _menu;
        private readonly PerfForm _perf;
        private readonly EventWaitHandle _alive;
        private readonly EventWaitHandle _menuLock;
        private readonly Control _invoker;
        private readonly System.Windows.Forms.Timer _timer;
        private Native.HookProc _hookProc;
        private Native.HookProc _mouseHookProc;
        private IntPtr _hook = IntPtr.Zero;
        private IntPtr _mouseHook = IntPtr.Zero;
        private bool _hF9Down = false, _hF10Down = false;
        private bool _swallowF9 = false, _swallowF10 = false;
        private bool _menuOpen = false;
        private string _perfMode = "off";
        private int _gamePid = 0;
        private IntPtr _gameHwnd = IntPtr.Zero;
        private Rectangle _gameRect = Rectangle.Empty;
        private bool _gameVisible = false;
        private bool _gameSeen = false;
        private DateTime _startedUtc = DateTime.UtcNow;
        private DateTime _gameGoneSince = DateTime.MinValue;
        private DateTime _lastProcCheck = DateTime.MinValue;
        private DateTime _lastTelemetry = DateTime.MinValue;
        private DateTime _lastPerfRender = DateTime.MinValue;
        private bool _stopped = false;
        private string _logPath;
        private readonly object _writeLock = new object();

        public OverlayContext(Config cfg)
        {
            _cfg = cfg;
            _catalog = new OptionCatalog();
            _telemetry = new Telemetry(cfg);
            _perf = new PerfForm();
            _menu = new MenuForm(cfg, _catalog);
            _menu.ActionHandler = OnMenuAction;
            _menu.OnCloseRequested = OnMenuClosedByItself;
            _logPath = Path.Combine(cfg.DataDir, "vybora-overlay.log");
            try { _alive = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\VyboraOverlayAlive"); }
            catch { _alive = null; }
            try { _menuLock = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\VyboraMenuOpen"); }
            catch { _menuLock = null; }
            _invoker = new Control();
            _invoker.CreateControl();
            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 50;
            _timer.Tick += OnTick;
            _timer.Start();
            InstallHooks();
            Log("overlay iniciado; data=" + cfg.DataDir + " log=" + cfg.Pre3LogPath + " ft=" + cfg.FrametimesPath);
        }

        private void Log(string msg)
        {
            try
            {
                lock (_writeLock)
                {
                    File.AppendAllText(_logPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff") + " " + msg + "\r\n", Encoding.UTF8);
                }
            }
            catch { }
        }

        private void InstallHooks()
        {
            IntPtr mod = Native.GetModuleHandle(null);
            _hookProc = new Native.HookProc(HookCallback);
            _hook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, _hookProc, mod, 0);
            _mouseHookProc = new Native.HookProc(MouseHookCallback);
            _mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, _mouseHookProc, mod, 0);
            Log("hooks instalados: teclado=" + _hook + " mouse=" + _mouseHook);
        }

        private bool CtrlOrAlt()
        {
            bool ctrl = (Native.GetAsyncKeyState(Native.VK_CONTROL) & 0x8000) != 0;
            bool alt = (Native.GetAsyncKeyState(Native.VK_MENU) & 0x8000) != 0;
            return ctrl || alt;
        }

        private uint PidOf(IntPtr h)
        {
            uint pid;
            Native.GetWindowThreadProcessId(h, out pid);
            return pid;
        }

        private bool IsGameForeground(IntPtr fg)
        {
            if (_gameHwnd == IntPtr.Zero || _gamePid == 0) return false;
            if (fg == _gameHwnd) return true;
            uint pid = PidOf(fg);
            return pid != 0 && (int)pid == _gamePid;
        }

        private bool IsMenuForeground(IntPtr fg)
        {
            if (!_menuOpen) return false;
            if (_menu.IsShownNative && fg == _menu.Handle) return true;
            uint pid = PidOf(fg);
            return pid != 0 && (int)pid == (int)Native.CurrentProcessId && fg == _menu.Handle;
        }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0)
                {
                    Native.KBDLLHOOKSTRUCT k = (Native.KBDLLHOOKSTRUCT)Marshal.PtrToStructure(lParam, typeof(Native.KBDLLHOOKSTRUCT));
                    int vk = (int)k.vkCode;
                    bool isDown = wParam == (IntPtr)Native.WM_KEYDOWN || wParam == (IntPtr)Native.WM_SYSKEYDOWN;
                    bool isUp = wParam == (IntPtr)Native.WM_KEYUP || wParam == (IntPtr)Native.WM_SYSKEYUP;
                    IntPtr fg = Native.GetForegroundWindow();
                    bool gameFg = IsGameForeground(fg);
                    bool menuFg = IsMenuForeground(fg);

                    if (_menuOpen)
                    {
                        // All keyboard input belongs to the F10 menu while it is open.
                        if (vk == Native.VK_F9)
                        {
                            if (isDown) _hF9Down = true;
                            if (isUp) _hF9Down = false;
                            if (gameFg || menuFg) return (IntPtr)1;
                            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
                        }
                        if (vk == Native.VK_F10)
                        {
                            if (isUp)
                            {
                                _hF10Down = false;
                                if (gameFg || menuFg) return (IntPtr)1;
                                return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
                            }
                            if (isDown && (gameFg || menuFg))
                            {
                                if (!_hF10Down)
                                {
                                    _hF10Down = true;
                                    bool shift = (Native.GetAsyncKeyState(Native.VK_SHIFT) & 0x8000) != 0;
                                    Post(delegate { if (_menuOpen && _menu.State != null) _menu.HandleRawKey(Native.VK_F10, shift); });
                                }
                                return (IntPtr)1;
                            }
                            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
                        }
                        if (gameFg && !menuFg)
                        {
                            // The menu lost focus to the game: route navigation keys to the menu
                            // and swallow every key so the game never sees it.
                            if (isDown && _menu.IsMenuKey(vk))
                            {
                                bool shift = (Native.GetAsyncKeyState(Native.VK_SHIFT) & 0x8000) != 0;
                                int rvk = vk;
                                Post(delegate { if (_menuOpen && _menu.State != null) _menu.HandleRawKey(rvk, shift); });
                            }
                            return (IntPtr)1;
                        }
                        if (menuFg)
                        {
                            // Menu form receives the key normally via its message pump.
                            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
                        }
                        // Neither game nor menu is foreground (user alt-tabbed): leave input alone.
                        return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
                    }

                    if ((vk == Native.VK_F9 || vk == Native.VK_F10) && !CtrlOrAlt())
                    {
                        if (vk == Native.VK_F10)
                        {
                            if (isDown)
                            {
                                if (!_hF10Down)
                                {
                                    _hF10Down = true;
                                    if (gameFg)
                                    {
                                        _swallowF10 = true;
                                        Post(delegate { ToggleMenu(); });
                                    }
                                }
                            }
                            else if (isUp)
                            {
                                _hF10Down = false;
                                if (_swallowF10) { _swallowF10 = false; return (IntPtr)1; }
                            }
                            if (_swallowF10) return (IntPtr)1;
                        }
                        else if (vk == Native.VK_F9)
                        {
                            if (isDown)
                            {
                                if (!_hF9Down)
                                {
                                    _hF9Down = true;
                                    if (gameFg)
                                    {
                                        _swallowF9 = true;
                                        Post(delegate { TogglePerf(); });
                                    }
                                }
                            }
                            else if (isUp)
                            {
                                _hF9Down = false;
                                if (_swallowF9) { _swallowF9 = false; return (IntPtr)1; }
                            }
                            if (_swallowF9) return (IntPtr)1;
                        }
                    }
                }
            }
            catch { }
            return Native.CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private IntPtr MouseHookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            try
            {
                if (nCode >= 0 && _menuOpen)
                {
                    IntPtr fg = Native.GetForegroundWindow();
                    bool gameFg = IsGameForeground(fg);
                    bool menuFg = IsMenuForeground(fg);
                    if (gameFg && !menuFg)
                    {
                        // Don't let clicks go to the game while the F10 menu owns input.
                        return (IntPtr)1;
                    }
                }
            }
            catch { }
            return Native.CallNextHookEx(_mouseHook, nCode, wParam, lParam);
        }

        private void Post(Action action)
        {
            try
            {
                if (_invoker != null && _invoker.IsHandleCreated) _invoker.BeginInvoke(action);
                else action();
            }
            catch { }
        }

        private void SetMenuLock(bool open)
        {
            try
            {
                if (_menuLock == null) return;
                if (open) _menuLock.Set(); else _menuLock.Reset();
            }
            catch { }
        }

        private void OnMenuAction(string action)
        {
            if (action == "close") { OnMenuClosedByItself(); return; }
            if (action == "overlay-changed")
            {
                _cfg.LoadOverlay();
                if (_perfMode != "off" && !_menuOpen && _gameVisible) RenderPerfNow();
                return;
            }
            if (action == "openfolder")
            {
                try { Process.Start("explorer.exe", "\"" + _cfg.DataDir + "\""); } catch { }
                return;
            }
            if (action == "reload")
            {
                _cfg.LoadOverlay();
                _cfg.LoadLauncherOverrides();
                _menu.State.ReloadFromDisk();
                _menu.RenderAndPresent();
                return;
            }
            if (action == "about") return;
            if (action == "restart-confirmed")
            {
                DoRestart();
                return;
            }
        }

        private void OnMenuClosedByItself()
        {
            if (!_menuOpen) return;
            _menuOpen = false;
            SetMenuLock(false);
            try
            {
                if (_gameHwnd != IntPtr.Zero) Native.SetForegroundWindow(_gameHwnd);
            }
            catch { }
            _cfg.LoadOverlay();
            if (_perfMode != "off" && _gameVisible)
            {
                RenderPerfNow();
            }
        }

        private void DoRestart()
        {
            try
            {
                File.WriteAllText(_cfg.RestartFlagPath, "1", new UTF8Encoding(false));
                Log("restart flag criado");
            }
            catch (Exception ex) { Log("erro restart flag: " + ex.Message); }
            int pid = _gamePid;
            Thread t = new Thread(delegate()
            {
                try
                {
                    if (pid > 0)
                    {
                        Process p = Process.GetProcessById(pid);
                        try { p.CloseMainWindow(); } catch { }
                        for (int i = 0; i < 20; i++)
                        {
                            Thread.Sleep(100);
                            if (p.HasExited) return;
                        }
                        try { p.Kill(); } catch { }
                    }
                }
                catch { }
            });
            t.IsBackground = true;
            t.Start();
            CloseMenuInternal(false);
        }

        private void ToggleMenu()
        {
            if (_menuOpen)
            {
                // F10 behaves like Esc/Back inside the menu (asks to apply & restart if pending).
                if (_menu.State != null) _menu.HandleRawKey(Native.VK_F10, false);
                return;
            }
            if (_gamePid == 0 || !_gameVisible) return;
            _cfg.LoadOverlay();
            SetMenuLock(true);
            _menuOpen = true;
            _perf.HidePanel();
            _menu.OpenMenu();
            Log("menu F10 aberto");
        }

        private void CloseMenuInternal(bool restorePerf)
        {
            if (!_menuOpen) return;
            _menu.CloseMenu();
            _menuOpen = false;
            SetMenuLock(false);
            try { if (_gameHwnd != IntPtr.Zero) Native.SetForegroundWindow(_gameHwnd); } catch { }
            if (restorePerf && _perfMode != "off" && _gameVisible) RenderPerfNow();
        }

        private void TogglePerf()
        {
            if (_menuOpen) return;
            if (_gamePid == 0 || !_gameVisible) return;
            if (_perfMode == "off") _perfMode = "medium";
            else if (_perfMode == "medium") _perfMode = "small";
            else _perfMode = "off";
            if (_perfMode == "off")
            {
                _perf.HidePanel();
            }
            else
            {
                RenderPerfNow();
            }
            Log("painel F9 -> " + _perfMode);
        }

        private void RenderPerfNow()
        {
            if (!_gameVisible || _gameRect.Width < 64 || _gameRect.Height < 64) { _perf.HidePanel(); return; }
            _cfg.LoadOverlay();
            _telemetry.Update(_gamePid);
            _perf.Render(_cfg, _telemetry.Snapshot, _perfMode, _gameRect);
            _lastPerfRender = DateTime.UtcNow;
        }

        private void UpdateGameTarget()
        {
            if (_gamePid == 0 || _gameHwnd == IntPtr.Zero)
            {
                _gameVisible = false;
                return;
            }
            bool visible = Native.IsWindowVisible(_gameHwnd) && !Native.IsIconic(_gameHwnd);
            Native.RECT cr;
            Native.POINT origin = new Native.POINT();
            origin.X = 0; origin.Y = 0;
            if (visible && Native.GetClientRect(_gameHwnd, out cr))
            {
                int w = cr.Right - cr.Left;
                int h = cr.Bottom - cr.Top;
                if (w >= 64 && h >= 64 && Native.ClientToScreen(_gameHwnd, ref origin))
                {
                    _gameRect = new Rectangle(origin.X, origin.Y, w, h);
                }
                else visible = false;
            }
            else visible = false;
            _gameVisible = visible;
            _perf.SetGameTarget(_gameHwnd, _gameRect, visible);
            _menu.SetGameTarget(_gameHwnd, _gameRect, visible);
            if (!visible)
            {
                _perf.HidePanel();
                if (_menuOpen) _menu.HideForGame();
            }
        }

        private void FindGame()
        {
            int oldPid = _gamePid;
            int foundPid = 0;
            IntPtr foundHwnd = IntPtr.Zero;
            string[] names = new string[] { "vodka", "vodka-znver5", "vodka-rdna" };
            foreach (string nm in names)
            {
                Process[] ps;
                try { ps = Process.GetProcessesByName(nm); } catch { continue; }
                foreach (Process p in ps)
                {
                    try
                    {
                        if (p.Id == Process.GetCurrentProcess().Id) continue;
                        IntPtr h = FindWindowForPid(p.Id);
                        if (h == IntPtr.Zero)
                        {
                            IntPtr mh = p.MainWindowHandle;
                            if (mh != IntPtr.Zero && (Native.IsWindowVisible(mh) || Native.IsIconic(mh))) h = mh;
                        }
                        if (h != IntPtr.Zero)
                        {
                            foundPid = p.Id; foundHwnd = h; break;
                        }
                    }
                    catch { }
                }
                if (foundPid != 0) break;
            }
            if (foundPid == 0 && oldPid != 0 && _gameHwnd != IntPtr.Zero)
            {
                // Minimized windows may drop out of the enumeration: as long as the
                // process and its window still exist, keep tracking it (hidden meanwhile).
                bool oldAlive = false;
                try
                {
                    Process op = Process.GetProcessById(oldPid);
                    oldAlive = !op.HasExited;
                }
                catch { }
                if (oldAlive && Native.IsWindow(_gameHwnd)) return;
            }
            if (foundPid != 0)
            {
                if (foundPid != oldPid)
                {
                    if (_menuOpen) CloseMenuInternal(false);
                    _gamePid = foundPid;
                    _gameHwnd = foundHwnd;
                    _gameSeen = true;
                    _gameGoneSince = DateTime.MinValue;
                    _gameRect = Rectangle.Empty;
                    _gameVisible = false;
                    _telemetry.ResetForNewGame();
                    _cfg.LoadOverlay();
                    _perfMode = _cfg.PanelStart;
                    _lastTelemetry = DateTime.MinValue;
                    UpdateGameTarget();
                    Log("jogo encontrado pid=" + foundPid + " hwnd=0x" + foundHwnd.ToInt64().ToString("X") + " panel_start=" + _perfMode + " rect=" + _gameRect.Width + "x" + _gameRect.Height + "@" + _gameRect.X + "," + _gameRect.Y + " visible=" + _gameVisible);
                    if (_perfMode != "off" && _gameVisible) RenderPerfNow();
                }
                else if (foundHwnd != _gameHwnd)
                {
                    _gameHwnd = foundHwnd;
                    UpdateGameTarget();
                }
            }
            else
            {
                if (_gamePid != 0)
                {
                    if (_menuOpen) CloseMenuInternal(false);
                    _gamePid = 0; _gameHwnd = IntPtr.Zero; _gameVisible = false;
                    _perf.HidePanel();
                }
                if (_gameSeen)
                {
                    if (_gameGoneSince == DateTime.MinValue) _gameGoneSince = DateTime.UtcNow;
                }
            }
        }

        private static IntPtr FindWindowForPid(int pid)
        {
            IntPtr best = IntPtr.Zero;
            long bestArea = 0;
            IntPtr gameClassHwnd = IntPtr.Zero;
            Native.EnumWindowsProc cb = delegate(IntPtr h, IntPtr l)
            {
                uint wpid;
                Native.GetWindowThreadProcessId(h, out wpid);
                if ((int)wpid != pid) return true;
                bool iconic = Native.IsIconic(h);
                if (!Native.IsWindowVisible(h) && !iconic) return true;
                StringBuilder sb = new StringBuilder(64);
                Native.GetClassName(h, sb, 64);
                Native.RECT r;
                Native.GetWindowRect(h, out r);
                long w = r.Right - r.Left, hh = r.Bottom - r.Top;
                long area = w * hh;
                if (sb.ToString() == "sgaWindowClass" && (area > 1000 || iconic))
                {
                    gameClassHwnd = h;
                    return false;
                }
                if ((area > 1000 || iconic) && area > bestArea)
                {
                    bestArea = area; best = h;
                }
                return true;
            };
            Native.EnumWindows(cb, IntPtr.Zero);
            GC.KeepAlive(cb);
            return gameClassHwnd != IntPtr.Zero ? gameClassHwnd : best;
        }

        private void OnTick(object sender, EventArgs e)
        {
            if (_stopped) return;
            DateTime now = DateTime.UtcNow;
            if ((now - _lastProcCheck).TotalMilliseconds >= 500)
            {
                _lastProcCheck = now;
                FindGame();
            }
            if (_gamePid == 0)
            {
                if (_gameSeen && _gameGoneSince != DateTime.MinValue && (now - _gameGoneSince).TotalSeconds > 1.0)
                {
                    Log("jogo fechado; overlay saindo");
                    ExitApp();
                    return;
                }
                if (!_gameSeen && (now - _startedUtc).TotalSeconds > 240)
                {
                    Log("timeout esperando o jogo; saindo");
                    ExitApp();
                    return;
                }
                return;
            }
            Rectangle oldRect = _gameRect;
            bool oldVisible = _gameVisible;
            UpdateGameTarget();
            bool geomChanged = oldVisible != _gameVisible || oldRect.Width != _gameRect.Width || oldRect.Height != _gameRect.Height || oldRect.X != _gameRect.X || oldRect.Y != _gameRect.Y;
            bool sizeChanged = oldRect.Width != _gameRect.Width || oldRect.Height != _gameRect.Height;
            if (!_gameVisible)
            {
                if (_menuOpen) _menu.HideForGame();
                _perf.HidePanel();
                return;
            }
            if (_menuOpen)
            {
                if (sizeChanged) _menu.RenderAndPresent();
                if (_menu.IsShownNative)
                {
                    IntPtr fg = Native.GetForegroundWindow();
                    if (fg != _menu.Handle && IsGameForeground(fg))
                    {
                        // The game somehow took focus back: return focus to the F10 menu.
                        _menu.EnsureForeground();
                    }
                }
                else
                {
                    _menu.RenderAndPresent();
                }
                _menu.PollGamepad();
                return;
            }
            if (sizeChanged && _perfMode != "off") RenderPerfNow();
            if ((now - _lastTelemetry).TotalMilliseconds >= 350)
            {
                _lastTelemetry = now;
                _telemetry.Update(_gamePid);
                if (_perfMode != "off" && (now - _lastPerfRender).TotalMilliseconds >= 350)
                {
                    _perf.Render(_cfg, _telemetry.Snapshot, _perfMode, _gameRect);
                    _lastPerfRender = now;
                }
            }
        }

        private void ExitApp()
        {
            if (_stopped) return;
            _stopped = true;
            try { _timer.Stop(); } catch { }
            try { SetMenuLock(false); } catch { }
            try { if (_hook != IntPtr.Zero) Native.UnhookWindowsHookEx(_hook); } catch { }
            try { if (_mouseHook != IntPtr.Zero) Native.UnhookWindowsHookEx(_mouseHook); } catch { }
            _hook = IntPtr.Zero; _mouseHook = IntPtr.Zero;
            try { if (_menuOpen) _menu.CloseMenu(); } catch { }
            try { _perf.HidePanel(); } catch { }
            try { _menu.AllowClose(); _menu.Close(); _menu.Dispose(); } catch { }
            try { _perf.Dispose(); } catch { }
            try { if (_menuLock != null) _menuLock.Close(); } catch { }
            try { if (_alive != null) _alive.Close(); } catch { }
            try { if (_invoker != null) _invoker.Dispose(); } catch { }
            ExitThread();
        }

        public void ShutdownFromProgram()
        {
            ExitApp();
        }
    }
}
