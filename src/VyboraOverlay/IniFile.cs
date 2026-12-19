using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace VyboraOverlay
{
    internal class IniFile
    {
        private readonly string _path;
        private List<string> _lines = new List<string>();
        public bool Exists { get { return File.Exists(_path); } }

        public IniFile(string path)
        {
            _path = path;
            Load();
        }

        public void Load()
        {
            _lines = new List<string>();
            if (!File.Exists(_path)) return;
            string text;
            using (FileStream fs = new FileStream(_path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (StreamReader sr = new StreamReader(fs, Encoding.UTF8, true))
            {
                text = sr.ReadToEnd();
            }
            if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
            _lines.AddRange(text.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'));
            if (_lines.Count > 0 && _lines[_lines.Count - 1] == "") _lines.RemoveAt(_lines.Count - 1);
        }

        public string Get(string key, string fallback)
        {
            string section = CurrentSection(0, _lines.Count);
            string found = null;
            for (int i = 0; i < _lines.Count; i++)
            {
                string t = _lines[i].Trim();
                if (t.StartsWith("[") && t.EndsWith("]")) { section = t.Substring(1, t.Length - 2).Trim().ToLowerInvariant(); continue; }
                string k, v;
                if (Entry(t, out k, out v) && k.Equals(key, StringComparison.OrdinalIgnoreCase)) found = v;
            }
            return found ?? fallback;
        }

        public string GetInSection(string sectionWanted, string key, string fallback)
        {
            string section = "";
            string found = null;
            for (int i = 0; i < _lines.Count; i++)
            {
                string t = _lines[i].Trim();
                if (t.StartsWith("[") && t.EndsWith("]")) { section = t.Substring(1, t.Length - 2).Trim().ToLowerInvariant(); continue; }
                string k, v;
                if (section == sectionWanted.ToLowerInvariant() && Entry(t, out k, out v) && k.Equals(key, StringComparison.OrdinalIgnoreCase)) found = v;
            }
            return found ?? fallback;
        }

        private static string CurrentSection(int start, int end)
        {
            return "";
        }

        private static bool Entry(string t, out string key, out string value)
        {
            key = null; value = null;
            if (t.Length == 0 || t.StartsWith(";") || t.StartsWith("#") || t.StartsWith("[")) return false;
            int eq = t.IndexOf('=');
            if (eq <= 0) return false;
            key = t.Substring(0, eq).Trim();
            string v = t.Substring(eq + 1);
            int c = v.IndexOf(';'); if (c >= 0) v = v.Substring(0, c);
            c = v.IndexOf('#'); if (c >= 0) v = v.Substring(0, c);
            value = v.Trim();
            return key.Length > 0;
        }

        public void Set(string key, string value, string section)
        {
            SetInSection(key, value, section);
        }

        public void SetInSection(string key, string value, string sectionWanted)
        {
            string line = key + " = " + value;
            string section = "";
            int lastMatch = -1;
            for (int i = 0; i < _lines.Count; i++)
            {
                string t = _lines[i].Trim();
                if (t.StartsWith("[") && t.EndsWith("]")) { section = t.Substring(1, t.Length - 2).Trim().ToLowerInvariant(); continue; }
                string k, v;
                if (Entry(t, out k, out v) && k.Equals(key, StringComparison.OrdinalIgnoreCase)) lastMatch = i;
            }
            if (lastMatch >= 0) { _lines[lastMatch] = line; return; }
            string header = "[" + sectionWanted + "]";
            int start = -1;
            for (int i = 0; i < _lines.Count; i++)
            {
                if (_lines[i].Trim().Equals(header, StringComparison.OrdinalIgnoreCase)) { start = i; break; }
            }
            if (start < 0)
            {
                if (_lines.Count > 0 && _lines[_lines.Count - 1].Trim().Length > 0) _lines.Add("");
                _lines.Add(header);
                _lines.Add(line);
                return;
            }
            int end = _lines.Count;
            for (int i = start + 1; i < _lines.Count; i++)
            {
                if (_lines[i].Trim().StartsWith("[")) { end = i; break; }
            }
            int after = start;
            for (int i = start + 1; i < end; i++)
            {
                string t = _lines[i].Trim();
                string k, v;
                if (Entry(t, out k, out v)) after = i;
            }
            _lines.Insert(after + 1, line);
        }

        public void Save()
        {
            string dir = Path.GetDirectoryName(_path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            string text = string.Join("\n", _lines.ToArray()) + "\n";
            File.WriteAllText(_path, text, new UTF8Encoding(false));
        }
    }

    internal class Config
    {
        public string DataDir;
        public string SettingsPath;
        public string OverlayConfigPath;
        public string LauncherConfigPath;
        public string FrametimesPath;
        public string Pre3LogPath;
        public string RestartFlagPath;
        public string Pre3Dir;
        public string LauncherScriptPath;
        public string ExeDir;

        public int MenuSee = 15;
        public string PanelStart = "off"; // off, medium, small
        public string PanelCorner = "top-left";
        public int PanelScale = 100;
        public int PanelOpacity = 65; // percent
        public bool PanelSmallDetail = true;
        public bool GpuTemp = true;

        public Dictionary<string, string> LauncherDefaults = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        public Dictionary<string, string> LauncherOverrides = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private IniFile _overlayIni;
        private IniFile _launcherIni;

        public static Config Load(string[] args)
        {
            Config c = new Config();
            c.ExeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
            Dictionary<string, string> argMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i].StartsWith("--") && i + 1 < args.Length && !args[i + 1].StartsWith("--")) { argMap[args[i].Substring(2)] = args[i + 1]; i++; }
            }

            string data = argMap.ContainsKey("data") ? argMap["data"] : Environment.GetEnvironmentVariable("VYBORA_DATA_DIR");
            if (string.IsNullOrEmpty(data)) data = c.AutoDetectDataDir();
            c.DataDir = data;
            c.SettingsPath = argMap.ContainsKey("settings") ? argMap["settings"] : Path.Combine(data, "settings.ini");
            c.OverlayConfigPath = argMap.ContainsKey("config") ? argMap["config"] : Path.Combine(data, "vybora-overlay.ini");
            c.LauncherConfigPath = argMap.ContainsKey("launcher-config") ? argMap["launcher-config"] : Path.Combine(data, "vybora-launcher.ini");
            c.FrametimesPath = argMap.ContainsKey("frametimes") ? argMap["frametimes"] : Environment.GetEnvironmentVariable("VYBORA_FRAMETIMES");
            c.Pre3LogPath = argMap.ContainsKey("log") ? argMap["log"] : Environment.GetEnvironmentVariable("VYBORA_PRE3_LOG");
            c.Pre3Dir = argMap.ContainsKey("pre3") ? argMap["pre3"] : Environment.GetEnvironmentVariable("VYBORA_PRE3_DIR");
            c.LauncherScriptPath = argMap.ContainsKey("launcher-script") ? argMap["launcher-script"] : Environment.GetEnvironmentVariable("VYBORA_LAUNCHER_SCRIPT");
            c.RestartFlagPath = argMap.ContainsKey("restart-flag") ? argMap["restart-flag"] : Path.Combine(data, "vybora-restart.flag");

            if (string.IsNullOrEmpty(c.FrametimesPath)) c.FrametimesPath = Path.Combine(data, "frametimes.log");
            if (string.IsNullOrEmpty(c.Pre3LogPath)) c.Pre3LogPath = Path.Combine(data, "pre3.log.err");
            if (string.IsNullOrEmpty(c.Pre3Dir)) c.Pre3Dir = c.AutoDetectPre3Dir();
            if (string.IsNullOrEmpty(c.LauncherScriptPath) && !string.IsNullOrEmpty(c.Pre3Dir))
                c.LauncherScriptPath = Path.Combine(Path.GetDirectoryName(c.Pre3Dir), "automacao", "run-rdna-pre3.ps1");

            c.LauncherDefaults["StreamBudget"] = "3000";
            c.LauncherDefaults["LARP_ALIAS_OVERLAP_LIMIT"] = "1";
            c.LauncherDefaults["LARP_ALIAS_DIRECT"] = "1";
            c.LauncherDefaults["Resolution"] = "1920x1080";
            c.LauncherDefaults["LARP_RT"] = "hardware";
            c.LoadOverlay();
            c.LoadLauncherOverrides();
            return c;
        }

        private string AutoDetectDataDir()
        {
            // repo/dist/VyboraOverlay.exe -> ../../Vybora/data/7952987A
            try
            {
                string root = Path.GetFullPath(Path.Combine(ExeDir, "..", ".."));
                string cand = Path.Combine(root, "Vybora", "data", "7952987A");
                if (Directory.Exists(cand)) return cand;
                string parent = Path.GetFullPath(Path.Combine(ExeDir, ".."));
                cand = Path.Combine(parent, "Vybora", "data", "7952987A");
                if (Directory.Exists(cand)) return cand;
            }
            catch { }
            string app = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Vybora", "data", "7952987A");
            Directory.CreateDirectory(app);
            return app;
        }

        private string AutoDetectPre3Dir()
        {
            try
            {
                string root = Path.GetFullPath(Path.Combine(ExeDir, "..", ".."));
                string cand = Path.Combine(root, "Vybora");
                if (Directory.Exists(cand)) return cand;
                cand = Path.Combine(Path.GetFullPath(Path.Combine(ExeDir, "..")), "Vybora");
                if (Directory.Exists(cand)) return cand;
            }
            catch { }
            return "";
        }

        public void LoadOverlay()
        {
            _overlayIni = new IniFile(OverlayConfigPath);
            MenuSee = ParseInt(_overlayIni.Get("menu_see", "15"), 15, 0, 45);
            PanelStart = _overlayIni.Get("panel_start", "off").ToLowerInvariant();
            if (PanelStart != "off" && PanelStart != "medium" && PanelStart != "small") PanelStart = "off";
            PanelCorner = _overlayIni.Get("panel_corner", "top-left").ToLowerInvariant();
            if (PanelCorner != "top-left" && PanelCorner != "top-right" && PanelCorner != "bottom-left" && PanelCorner != "bottom-right") PanelCorner = "top-left";
            PanelScale = ParseInt(_overlayIni.Get("panel_scale", "100"), 100, 75, 150);
            PanelOpacity = ParseInt(_overlayIni.Get("panel_opacity", "65"), 65, 20, 100);
            PanelSmallDetail = !IsOff(_overlayIni.Get("panel_small_detail", "on"));
            GpuTemp = !IsOff(_overlayIni.Get("gpu_temp", "on"));
        }

        public void SaveOverlay()
        {
            if (_overlayIni == null) _overlayIni = new IniFile(OverlayConfigPath);
            _overlayIni.SetInSection("menu_see", MenuSee.ToString(), "menu");
            _overlayIni.SetInSection("panel_start", PanelStart, "panel");
            _overlayIni.SetInSection("panel_corner", PanelCorner, "panel");
            _overlayIni.SetInSection("panel_scale", PanelScale.ToString(), "panel");
            _overlayIni.SetInSection("panel_opacity", PanelOpacity.ToString(), "panel");
            _overlayIni.SetInSection("panel_small_detail", PanelSmallDetail ? "on" : "off", "panel");
            _overlayIni.SetInSection("gpu_temp", GpuTemp ? "on" : "off", "panel");
            _overlayIni.Save();
        }

        public void LoadLauncherOverrides()
        {
            LauncherOverrides.Clear();
            _launcherIni = new IniFile(LauncherConfigPath);
            if (!_launcherIni.Exists) return;
            string txt = File.Exists(LauncherConfigPath) ? File.ReadAllText(LauncherConfigPath) : "";
            foreach (string l in txt.Replace("\r\n", "\n").Replace("\r", "\n").Split('\n'))
            {
                string t = l.Trim();
                if (t.Length == 0 || t.StartsWith(";") || t.StartsWith("#") || t.StartsWith("[")) continue;
                int eq = t.IndexOf('=');
                if (eq <= 0) continue;
                string k = t.Substring(0, eq).Trim();
                string v = t.Substring(eq + 1).Trim();
                LauncherOverrides[k] = v;
            }
        }

        public string GetLauncher(string key)
        {
            string v;
            if (LauncherOverrides.TryGetValue(key, out v)) return v;
            if (key.Equals("Resolution", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    IniFile s = new IniFile(SettingsPath);
                    string r = s.Get("resolution", "").Trim();
                    if (!string.IsNullOrEmpty(r) && !r.Equals("default", StringComparison.OrdinalIgnoreCase)) return r;
                }
                catch { }
            }
            if (LauncherDefaults.TryGetValue(key, out v)) return v;
            return "";
        }

        public void SetLauncher(string key, string value)
        {
            LauncherOverrides[key] = value;
            string def;
            if (!key.Equals("Resolution", StringComparison.OrdinalIgnoreCase) &&
                LauncherDefaults.TryGetValue(key, out def) && def == value) LauncherOverrides.Remove(key);
            SaveLauncher();
        }

        public void SaveLauncher()
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("; Vybora - overrides do launcher (lido por automacao\\run-rdna-pre3.ps1)");
            sb.AppendLine("; Chaves: StreamBudget e variaveis LARP_* aplicadas depois dos padroes.");
            List<string> keys = new List<string>(LauncherOverrides.Keys);
            keys.Sort(StringComparer.OrdinalIgnoreCase);
            foreach (string k in keys) sb.AppendLine(k + "=" + LauncherOverrides[k]);
            File.WriteAllText(LauncherConfigPath, sb.ToString(), new UTF8Encoding(false));
        }

        public static int ParseInt(string s, int def, int min, int max)
        {
            int v;
            if (!int.TryParse(s, out v)) v = def;
            if (v < min) v = min; if (v > max) v = max;
            return v;
        }

        public static bool IsOff(string s)
        {
            if (s == null) return false;
            string v = s.Trim().ToLowerInvariant();
            return v == "0" || v == "off" || v == "false" || v == "no" || v == "desligado";
        }
    }
}
