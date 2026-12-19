using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace VyboraOverlay
{
    internal class PoolValue
    {
        public string Name;
        public int Mb;
        public PoolValue(string n, int m) { Name = n; Mb = m; }
    }

    internal class TelemetrySnapshot
    {
        public double Fps;
        public double FrameMs;
        public double Low1Fps;
        public double Low01Fps;
        public double LongestMs;
        public bool Counted;
        public double[] Graph = new double[0];
        public double GraphMedian;
        public bool FramesAvailable;
        public int FgMultiplier = 1;
        public string FgName = "";
        public int CardMb = -1;
        public int TargetMb = -1;
        public int BudgetMb = -1;
        public int Level = -1;
        public int Pipelines = -1;
        public List<PoolValue> Pools = new List<PoolValue>();
        public bool HasCardData;
        public int RamLayerMb = -1;
        public double GpuTemp = double.NaN;
        public double GpuHotspot = double.NaN;
        public double GpuUse = double.NaN;
        public double GpuClock = double.NaN;
        public bool GpuAvailable;
        public double RamGb;
        public double CpuPct;
        public double PcCpuPct;
        public double VramDedicatedGb = double.NaN;
    }

    internal class FrameStatsTracker
    {
        private readonly string _path;
        private long _offset = 0;
        private string _leftover = "";
        private readonly List<double> _frames = new List<double>();
        private DateTime _lastWriteUtc = DateTime.MinValue;
        private DateTime _lastFileWriteSeen = DateTime.MinValue;
        private const double MAX_STORE_MS = 90000.0;

        public FrameStatsTracker(string path) { _path = path; }

        public void Reset()
        {
            _offset = 0; _leftover = ""; _frames.Clear(); _lastFileWriteSeen = DateTime.MinValue;
        }

        public void Pull()
        {
            if (string.IsNullOrEmpty(_path) || !File.Exists(_path)) return;
            try
            {
                DateTime wt = File.GetLastWriteTimeUtc(_path);
                if (wt != _lastFileWriteSeen) { _lastFileWriteSeen = wt; _lastWriteUtc = DateTime.UtcNow; }
                FileInfo fi = new FileInfo(_path);
                long len = fi.Length;
                if (len < _offset) Reset();
                if (len == _offset) return;
                int read = (int)Math.Min(len - _offset, 8 * 1024 * 1024);
                byte[] buf = new byte[read];
                using (FileStream fs = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    fs.Seek(_offset, SeekOrigin.Begin);
                    int got = fs.Read(buf, 0, read);
                    _offset += got;
                    if (got < read) Array.Resize(ref buf, got);
                }
                string text = Encoding.ASCII.GetString(buf);
                text = _leftover + text;
                string[] parts = text.Split('\n');
                _leftover = parts[parts.Length - 1];
                if (_leftover.Length > 64) _leftover = "";
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    string s = parts[i].Trim();
                    if (s.Length == 0) continue;
                    long us;
                    if (!long.TryParse(s, out us)) continue;
                    double ms = us / 1000.0;
                    if (ms <= 0.01) ms = 0.01;
                    if (ms > 10000.0) ms = 10000.0;
                    _frames.Add(ms);
                }
                Prune();
            }
            catch { }
        }

        private void Prune()
        {
            if (_frames.Count < 100) return;
            double sum = 0;
            int cut = 0;
            for (int i = _frames.Count - 1; i >= 0; i--)
            {
                sum += _frames[i];
                if (sum > MAX_STORE_MS) { cut = i; break; }
            }
            if (cut > 0 && cut < _frames.Count - 100) _frames.RemoveRange(0, cut);
        }

        public void Compute(TelemetrySnapshot s)
        {
            s.FramesAvailable = _frames.Count > 0 && _lastWriteUtc != DateTime.MinValue;
            if (_frames.Count == 0) { s.Fps = 0; s.FrameMs = 0; s.Counted = false; return; }
            // Last ~1 second rate
            double sum = 0; int n = 0;
            for (int i = _frames.Count - 1; i >= 0 && sum < 1000.0; i--) { sum += _frames[i]; n++; }
            if (n > 0 && sum > 0) { s.Fps = n * 1000.0 / sum; s.FrameMs = sum / n; }
            // Last minute sample set
            double pruneSum = 0;
            List<double> minute = new List<double>();
            for (int i = _frames.Count - 1; i >= 0; i--)
            {
                minute.Add(_frames[i]);
                pruneSum += _frames[i];
                if (pruneSum >= 60000.0) break;
            }
            minute.Sort();
            int total = minute.Count;
            s.LongestMs = total > 0 ? minute[total - 1] : 0;
            s.Counted = total >= 10;
            if (total > 0)
            {
                int k1 = Math.Max(1, (int)Math.Floor(total * 0.01));
                int k01 = Math.Max(1, (int)Math.Floor(total * 0.001));
                double sum1 = 0; for (int i = total - k1; i < total; i++) sum1 += minute[i];
                double sum01 = 0; for (int i = total - k01; i < total; i++) sum01 += minute[i];
                double m1 = sum1 / k1, m01 = sum01 / k01;
                s.Low1Fps = m1 > 0 ? 1000.0 / m1 : 0;
                s.Low01Fps = m01 > 0 ? 1000.0 / m01 : 0;
            }
            // Graph: last 120 frames oldest first
            int gCount = Math.Min(120, _frames.Count);
            s.Graph = new double[gCount];
            for (int i = 0; i < gCount; i++) s.Graph[i] = _frames[_frames.Count - gCount + i];
            double[] sorted = (double[])s.Graph.Clone();
            Array.Sort(sorted);
            s.GraphMedian = sorted.Length > 0 ? sorted[sorted.Length / 2] : 0;
            // stale detection: if the file hasn't been touched for 4s, keep last values (paused?)
        }
    }

    internal class Pre3LogTracker
    {
        private readonly string _path;
        private long _offset = 0;
        private string _leftover = "";
        private readonly Regex _cardRe = new Regex(@"card memory summary.*?ram_mb=(\d+).*?pools=(.+?)\s+free_in_layer_heaps_mb=(\d+)\s+card_mb=(\d+)\s+budget_mb=(\d+)\s+target_mb=(\d+).*?\blevel=(\d+)\s+pipelines=(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
        private readonly Regex _poolRe = new Regex(@"([A-Za-z][A-Za-z0-9_]*)\s+(\d+)", RegexOptions.Compiled);
        private readonly Regex _xefgRe = new Regex(@"XeSS frame generation: its swap chain presents version=""([^""]+)"" asked=(\d+) most=(\d+) multiplier=(\d+)", RegexOptions.Compiled);

        public int CardMb = -1, TargetMb = -1, BudgetMb = -1, Level = -1, Pipelines = -1;
        public int RamMb = -1;
        public List<PoolValue> Pools = new List<PoolValue>();
        public bool HasCardData = false;
        public int FgMultiplier = 0;
        public string FgName = "";
        public DateTime LastCardUtc = DateTime.MinValue;

        public Pre3LogTracker(string path) { _path = path; }

        public void Reset()
        {
            _offset = 0; _leftover = ""; HasCardData = false; Pools.Clear();
            CardMb = TargetMb = BudgetMb = Level = Pipelines = RamMb = -1;
        }

        public void Pull()
        {
            if (string.IsNullOrEmpty(_path) || !File.Exists(_path)) return;
            try
            {
                long len = new FileInfo(_path).Length;
                if (len < _offset) Reset();
                if (len == _offset) return;
                // if the file got huge, only read the tail
                long start = _offset;
                bool tailOnly = false;
                if (len - start > 2 * 1024 * 1024) { start = len - 512 * 1024; tailOnly = true; }
                int read = (int)Math.Min(len - start, 2 * 1024 * 1024);
                byte[] buf = new byte[read];
                using (FileStream fs = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                {
                    fs.Seek(start, SeekOrigin.Begin);
                    int got = fs.Read(buf, 0, read);
                    _offset = start + got;
                    if (got < read) Array.Resize(ref buf, got);
                }
                string text = Encoding.UTF8.GetString(buf);
                if (tailOnly) text = "\n" + text;
                text = _leftover + text;
                text = Regex.Replace(text, "\\x1b\\[[0-9;]*m", "");
                string[] parts = text.Split('\n');
                _leftover = parts[parts.Length - 1];
                if (_leftover.Length > 4000) _leftover = "";
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    string line = parts[i];
                    if (line.IndexOf("card memory summary", StringComparison.Ordinal) >= 0)
                    {
                        Match m = _cardRe.Match(line);
                        if (m.Success)
                        {
                            Pools.Clear();
                            foreach (Match pm in _poolRe.Matches(m.Groups[2].Value))
                            {
                                string name = pm.Groups[1].Value;
                                int val;
                                if (int.TryParse(pm.Groups[2].Value, out val)) Pools.Add(new PoolValue(name, val));
                            }
                            int.TryParse(m.Groups[1].Value, out RamMb);
                            int.TryParse(m.Groups[4].Value, out CardMb);
                            int.TryParse(m.Groups[5].Value, out BudgetMb);
                            int.TryParse(m.Groups[6].Value, out TargetMb);
                            int.TryParse(m.Groups[7].Value, out Level);
                            int.TryParse(m.Groups[8].Value, out Pipelines);
                            HasCardData = true;
                            LastCardUtc = DateTime.UtcNow;
                        }
                    }
                    else if (line.IndexOf("XeSS frame generation: its swap chain presents", StringComparison.Ordinal) >= 0)
                    {
                        Match m = _xefgRe.Match(line);
                        if (m.Success)
                        {
                            int mult;
                            if (int.TryParse(m.Groups[4].Value, out mult) && mult > 0) { FgMultiplier = mult; FgName = "XeSS"; }
                        }
                    }
                    else if (line.IndexOf("FSR frame generation", StringComparison.Ordinal) >= 0 && line.IndexOf("Frame generation by FSR", StringComparison.Ordinal) < 0)
                    {
                        if (FgMultiplier == 0) { FgMultiplier = 2; FgName = "FSR"; }
                    }
                }
            }
            catch { }
        }
    }

    internal class AdlSensor
    {
        private const string Dll = "atiadlxx.dll";
        private delegate IntPtr MallocCallback(int size);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Main_Control_Create(MallocCallback cb, int enumConnected, out IntPtr ctx);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Main_Control_Destroy(IntPtr ctx);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Adapter_NumberOfAdapters_Get(IntPtr ctx, out int num);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_Overdrive_Caps(IntPtr ctx, int idx, out int sup, out int en, out int ver);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_OverdriveN_Temperature_Get(IntPtr ctx, int idx, int type, out int temp);
        [DllImport(Dll, CallingConvention = CallingConvention.Cdecl)]
        private static extern int ADL2_New_QueryPMLogData_Get(IntPtr ctx, int idx, IntPtr output);

        private static MallocCallback _cb = Marshal.AllocHGlobal;
        private IntPtr _ctx = IntPtr.Zero;
        private int _adapter = -1;
        private IntPtr _pmlog = IntPtr.Zero;
        private bool _initTried = false;
        private bool _ok = false;
        public bool Available { get { return _ok; } }
        public double TempEdge = double.NaN, TempHotspot = double.NaN, GpuUse = double.NaN, GfxClock = double.NaN, BoardPower = double.NaN;

        private void Init()
        {
            if (_initTried) return;
            _initTried = true;
            try
            {
                IntPtr ctx;
                int r = ADL2_Main_Control_Create(_cb, 1, out ctx);
                if (r != 0 || ctx == IntPtr.Zero) return;
                _ctx = ctx;
                _pmlog = Marshal.AllocHGlobal(16384);
                int num;
                if (ADL2_Adapter_NumberOfAdapters_Get(_ctx, out num) != 0 || num <= 0) num = 16;
                int best = -1; int bestScore = -1;
                for (int i = 0; i < Math.Min(num + 4, 40); i++)
                {
                    int sup, en, ver;
                    if (ADL2_Overdrive_Caps(_ctx, i, out sup, out en, out ver) != 0 || sup == 0 || ver < 7) continue;
                    ZeroPmlog();
                    int rp = ADL2_New_QueryPMLogData_Get(_ctx, i, _pmlog);
                    if (rp != 0) continue;
                    int clk = Sensor(1);
                    int edge = Sensor(8);
                    int score = (edge >= 15 && edge <= 115 ? 1000 : 0) + Math.Max(0, clk);
                    if (score > bestScore) { bestScore = score; best = i; }
                }
                if (best >= 0)
                {
                    _adapter = best;
                    _ok = true;
                }
            }
            catch { _ok = false; }
        }

        private void ZeroPmlog()
        {
            if (_pmlog == IntPtr.Zero) return;
            for (int i = 0; i < 16384; i += 4) Marshal.WriteInt32(_pmlog, i, 0);
        }

        private int Sensor(int index)
        {
            if (_pmlog == IntPtr.Zero) return 0;
            int sup = Marshal.ReadInt32(_pmlog, 4 + index * 8);
            if (sup == 0) return 0;
            return Marshal.ReadInt32(_pmlog, 4 + index * 8 + 4);
        }

        public void Poll()
        {
            if (!_initTried) Init();
            if (!_ok) return;
            try
            {
                ZeroPmlog();
                if (ADL2_New_QueryPMLogData_Get(_ctx, _adapter, _pmlog) != 0) { _ok = false; return; }
                int edge = Sensor(8);
                int hot = Sensor(27);
                int use = Sensor(19);
                int clk = Sensor(1);
                int pwr = Sensor(73);
                TempEdge = edge > 0 && edge < 130 ? edge : double.NaN;
                TempHotspot = hot > 0 && hot < 130 ? hot : double.NaN;
                GpuUse = use >= 0 && use <= 100 ? use : double.NaN;
                GfxClock = clk > 0 ? clk : double.NaN;
                BoardPower = pwr > 0 ? pwr : double.NaN;
                if (double.IsNaN(TempEdge))
                {
                    int temp;
                    if (ADL2_OverdriveN_Temperature_Get(_ctx, _adapter, 1, out temp) == 0 && temp > 0)
                        TempEdge = temp > 1000 ? temp / 1000.0 : temp;
                }
            }
            catch { }
        }
    }

    internal class Telemetry
    {
        private readonly Config _cfg;
        private readonly FrameStatsTracker _frames;
        private readonly Pre3LogTracker _log;
        private readonly AdlSensor _adl = new AdlSensor();
        private Process _proc;
        private DateTime _lastProcCpuUtc = DateTime.MinValue;
        private TimeSpan _lastProcCpu = TimeSpan.Zero;
        private ulong _lastIdle, _lastKernel, _lastUser;
        private DateTime _lastSysCpuUtc = DateTime.MinValue;
        private double _procCpu, _pcCpu;
        private double _ramGb;
        private int _fgMultiplier = 0;
        private DateTime _lastSettingsRead = DateTime.MinValue;
        private TelemetrySnapshot _snap = new TelemetrySnapshot();

        [StructLayout(LayoutKind.Sequential)]
        private struct FILETIME { public uint dwLowDateTime; public uint dwHighDateTime; }
        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetSystemTimes(out FILETIME idle, out FILETIME kernel, out FILETIME user);
        [DllImport("kernel32.dll")]
        private static extern bool GetProcessTimes(IntPtr hProcess, out FILETIME creation, out FILETIME exit, out FILETIME kernel, out FILETIME user);

        public Telemetry(Config cfg)
        {
            _cfg = cfg;
            _frames = new FrameStatsTracker(cfg.FrametimesPath);
            _log = new Pre3LogTracker(cfg.Pre3LogPath);
        }

        public TelemetrySnapshot Snapshot { get { return _snap; } }

        public void ResetForNewGame()
        {
            _frames.Reset();
            _log.Reset();
            _proc = null;
            _lastProcCpuUtc = DateTime.MinValue;
            _fgMultiplier = 0;
            _lastSettingsRead = DateTime.MinValue;
        }

        public void Update(int gamePid)
        {
            TelemetrySnapshot s = new TelemetrySnapshot();
            _frames.Pull();
            _frames.Compute(s);
            _log.Pull();
            s.HasCardData = _log.HasCardData;
            s.CardMb = _log.CardMb; s.TargetMb = _log.TargetMb; s.BudgetMb = _log.BudgetMb;
            s.RamLayerMb = _log.RamMb;
            s.Level = _log.Level; s.Pipelines = _log.Pipelines;
            s.Pools = new List<PoolValue>(_log.Pools);
            if (DateTime.UtcNow - _lastSettingsRead > TimeSpan.FromSeconds(2))
            {
                _lastSettingsRead = DateTime.UtcNow;
                try
                {
                    IniFile ini = new IniFile(_cfg.SettingsPath);
                    string fg = ini.Get("frame_generation", "off").Trim().ToLowerInvariant();
                    int m = 1;
                    if (fg.StartsWith("2x")) m = 2; else if (fg.StartsWith("3x")) m = 3; else if (fg.StartsWith("4x")) m = 4; else if (fg.StartsWith("5x")) m = 5; else if (fg.StartsWith("6x")) m = 6;
                    _fgMultiplier = m;
                }
                catch { _fgMultiplier = 1; }
            }
            if (_log.FgMultiplier > 1) { s.FgMultiplier = _log.FgMultiplier; s.FgName = _log.FgName; }
            else { s.FgMultiplier = _fgMultiplier; s.FgName = _fgMultiplier > 1 ? "FG" : ""; }
            if (s.FgMultiplier <= 0) s.FgMultiplier = 1;

            _adl.Poll();
            s.GpuAvailable = _adl.Available;
            s.GpuTemp = _adl.TempEdge;
            s.GpuHotspot = _adl.TempHotspot;
            s.GpuUse = _adl.GpuUse;
            s.GpuClock = _adl.GfxClock;
            UpdateProcessStats(gamePid, s);
            _snap = s;
        }

        private void UpdateProcessStats(int gamePid, TelemetrySnapshot s)
        {
            try
            {
                if (gamePid > 0)
                {
                    if (_proc == null || _proc.Id != gamePid || _proc.HasExited)
                    {
                        try { _proc = Process.GetProcessById(gamePid); } catch { _proc = null; }
                        _lastProcCpuUtc = DateTime.MinValue;
                        _lastProcCpu = TimeSpan.Zero;
                    }
                }
                if (_proc != null)
                {
                    try
                    {
                        _ramGb = _proc.PrivateMemorySize64 / 1073741824.0;
                        DateTime now = DateTime.UtcNow;
                        TimeSpan cpu = _proc.TotalProcessorTime;
                        if (_lastProcCpuUtc != DateTime.MinValue)
                        {
                            double dt = (now - _lastProcCpuUtc).TotalSeconds;
                            if (dt > 0.05)
                            {
                                double pcpu = (cpu - _lastProcCpu).TotalSeconds / dt * 100.0 / Math.Max(1, Environment.ProcessorCount);
                                if (pcpu < 0) pcpu = 0; if (pcpu > 100) pcpu = 100;
                                _procCpu = _procCpu == 0 ? pcpu : _procCpu * 0.5 + pcpu * 0.5;
                            }
                        }
                        _lastProcCpuUtc = now;
                        _lastProcCpu = cpu;
                    }
                    catch { }
                }
            }
            catch { }
            try
            {
                FILETIME idle, kernel, user;
                if (GetSystemTimes(out idle, out kernel, out user))
                {
                    ulong i = ((ulong)idle.dwHighDateTime << 32) | idle.dwLowDateTime;
                    ulong k = ((ulong)kernel.dwHighDateTime << 32) | kernel.dwLowDateTime;
                    ulong u = ((ulong)user.dwHighDateTime << 32) | user.dwLowDateTime;
                    if (_lastSysCpuUtc != DateTime.MinValue)
                    {
                        ulong di = i - _lastIdle, dk = k - _lastKernel, du = u - _lastUser;
                        ulong total = dk + du;
                        if (total > 0)
                        {
                            double pct = (double)(total - di) / total * 100.0;
                            if (pct < 0) pct = 0; if (pct > 100) pct = 100;
                            _pcCpu = _pcCpu == 0 ? pct : _pcCpu * 0.5 + pct * 0.5;
                        }
                    }
                    _lastIdle = i; _lastKernel = k; _lastUser = u;
                    _lastSysCpuUtc = DateTime.UtcNow;
                }
            }
            catch { }
            s.RamGb = _log.RamMb > 0 ? _log.RamMb / 1024.0 : _ramGb;
            s.CpuPct = _procCpu;
            s.PcCpuPct = _pcCpu;
            try
            {
                // Dedicated VRAM from PDH-like WMI is expensive; rely on Pre3 log card summary, plus optional fallback.
            }
            catch { }
        }
    }
}
