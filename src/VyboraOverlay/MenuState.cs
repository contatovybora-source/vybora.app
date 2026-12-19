using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace VyboraOverlay
{
    internal enum ConfirmMode { None, ResetTab, ResetAll, Restart, ApplyExit }

    internal class MenuState
    {
        public Config Cfg;
        public OptionCatalog Catalog;
        public IniFile SettingsIni;
        public int TabIndex = 0;
        public int[] RowByTab;
        public int SelectedRow = 0; // absolute index in tab flat rows (points to an option/action row, not heading)
        public bool Choosing = false;
        public int ChoosingIndex = 0;
        public ConfirmMode Confirm = ConfirmMode.None;
        public bool PadMode = false;
        public bool PendingRestart = false;
        public string Note = "";
        public Action<string> ActionRequested;
        public Action<string> NoteChanged;
        private readonly List<List<RowDef>> _flat = new List<List<RowDef>>();

        public MenuState(Config cfg, OptionCatalog catalog)
        {
            Cfg = cfg; Catalog = catalog;
            SettingsIni = new IniFile(cfg.SettingsPath);
            RowByTab = new int[catalog.Tabs.Count];
            for (int i = 0; i < catalog.Tabs.Count; i++)
            {
                List<RowDef> f = catalog.Tabs[i].Flat();
                _flat.Add(f);
                RowByTab[i] = FirstSelectable(f, 0);
            }
            SelectedRow = RowByTab[TabIndex];
        }

        public TabDef CurrentTab { get { return Catalog.Tabs[TabIndex]; } }
        public List<RowDef> CurrentRows { get { return _flat[TabIndex]; } }

        public void ReloadFromDisk()
        {
            SettingsIni = new IniFile(Cfg.SettingsPath);
            Cfg.LoadOverlay();
            Cfg.LoadLauncherOverrides();
            SelectedRow = RowByTab[TabIndex];
            if (SelectedRow < 0 || SelectedRow >= CurrentRows.Count || CurrentRows[SelectedRow].IsHeading)
                SelectedRow = FirstSelectable(CurrentRows, 0);
            SetNote("Arquivos recarregados do disco.");
        }

        private static int FirstSelectable(List<RowDef> rows, int start)
        {
            for (int i = Math.Max(0, start); i < rows.Count; i++)
                if (!rows[i].IsHeading) return i;
            return 0;
        }

        private static int NextSelectable(List<RowDef> rows, int from, int dir)
        {
            int i = from + dir;
            while (i >= 0 && i < rows.Count)
            {
                if (!rows[i].IsHeading) return i;
                i += dir;
            }
            return from;
        }

        public void SetNote(string note)
        {
            Note = note ?? "";
            if (NoteChanged != null) NoteChanged(Note);
        }

        public void SetPad(bool pad) { PadMode = pad; }

        public void MoveTab(int dir)
        {
            if (Confirm != ConfirmMode.None) return;
            Choosing = false;
            int n = Catalog.Tabs.Count;
            TabIndex = (TabIndex + dir + n) % n;
            SelectedRow = RowByTab[TabIndex];
            if (SelectedRow < 0 || SelectedRow >= CurrentRows.Count || CurrentRows[SelectedRow].IsHeading)
                SelectedRow = FirstSelectable(CurrentRows, 0);
            RowByTab[TabIndex] = SelectedRow;
            Note = "";
        }

        public void MoveSelection(int dir)
        {
            if (Confirm != ConfirmMode.None)
            {
                // Confirm dialog: left/right or up/down toggles yes/no? We use Enter=yes, Esc=no.
                return;
            }
            List<RowDef> rows = CurrentRows;
            if (Choosing)
            {
                RowDef r = rows[SelectedRow];
                if (r.Option != null && r.Option.Choices.Count > 0)
                {
                    int n = r.Option.Choices.Count;
                    ChoosingIndex = (ChoosingIndex + dir + n) % n;
                }
                return;
            }
            int next = NextSelectable(rows, SelectedRow, dir);
            if (next != SelectedRow)
            {
                SelectedRow = next;
                RowByTab[TabIndex] = SelectedRow;
                Note = "";
            }
        }

        public string GetRaw(OptionDef o)
        {
            if (o.Store == OptionStore.Settings) return SettingsIni.Get(o.Key, o.DefaultValue);
            if (o.Store == OptionStore.Overlay) return GetOverlayRaw(o.Key);
            if (o.Store == OptionStore.Launcher) return Cfg.GetLauncher(o.Key);
            return "";
        }

        private string GetOverlayRaw(string key)
        {
            switch (key)
            {
                case "panel_start": return Cfg.PanelStart;
                case "panel_corner": return Cfg.PanelCorner;
                case "panel_scale": return Cfg.PanelScale.ToString(CultureInfo.InvariantCulture);
                case "panel_opacity": return Cfg.PanelOpacity.ToString(CultureInfo.InvariantCulture);
                case "panel_small_detail": return Cfg.PanelSmallDetail ? "on" : "off";
                case "gpu_temp": return Cfg.GpuTemp ? "on" : "off";
                case "menu_see": return Cfg.MenuSee.ToString(CultureInfo.InvariantCulture);
                default: return "";
            }
        }

        private void SetOverlayRaw(string key, string value)
        {
            int iv;
            switch (key)
            {
                case "panel_start": Cfg.PanelStart = value; break;
                case "panel_corner": Cfg.PanelCorner = value; break;
                case "panel_scale": if (int.TryParse(value, out iv)) Cfg.PanelScale = iv; break;
                case "panel_opacity": if (int.TryParse(value, out iv)) Cfg.PanelOpacity = iv; break;
                case "panel_small_detail": Cfg.PanelSmallDetail = (value == "on"); break;
                case "gpu_temp": Cfg.GpuTemp = (value == "on"); break;
                case "menu_see": if (int.TryParse(value, out iv)) Cfg.MenuSee = iv; break;
            }
            Cfg.SaveOverlay();
        }

        public string GetDisplay(OptionDef o)
        {
            string raw = GetRaw(o);
            foreach (ChoiceItem c in o.Choices) if (c.Value.Equals(raw, StringComparison.OrdinalIgnoreCase)) return c.Text;
            return raw;
        }

        public int IndexOfChoice(OptionDef o)
        {
            string raw = GetRaw(o);
            for (int i = 0; i < o.Choices.Count; i++) if (o.Choices[i].Value.Equals(raw, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        public void SetOption(OptionDef o, string value)
        {
            if (o.Store == OptionStore.Settings)
            {
                SettingsIni.SetInSection(o.Key, value, o.Section);
                SettingsIni.Save();
                PendingRestart = true;
            }
            else if (o.Store == OptionStore.Overlay)
            {
                SetOverlayRaw(o.Key, value);
                if (ActionRequested != null) ActionRequested("overlay-changed");
            }
            else if (o.Store == OptionStore.Launcher)
            {
                Cfg.SetLauncher(o.Key, value);
                PendingRestart = true;
            }
        }

        public void CycleValue(OptionDef o, int dir)
        {
            if (o.Choices.Count == 0) return;
            int idx = IndexOfChoice(o);
            if (idx < 0) idx = 0; else idx = (idx + dir + o.Choices.Count) % o.Choices.Count;
            SetOption(o, o.Choices[idx].Value);
        }

        public void ConfirmSelection()
        {
            if (Confirm != ConfirmMode.None)
            {
                ConfirmMode mode = Confirm;
                Confirm = ConfirmMode.None;
                if (mode == ConfirmMode.Restart || mode == ConfirmMode.ApplyExit)
                {
                    if (ActionRequested != null) ActionRequested("restart-confirmed");
                }
                else if (mode == ConfirmMode.ResetTab)
                {
                    ResetCurrentTab();
                    SetNote("Padrões desta aba restaurados.");
                }
                else if (mode == ConfirmMode.ResetAll)
                {
                    ResetAll();
                    SetNote("Todos os padrões foram restaurados.");
                }
                return;
            }
            RowDef r = CurrentRows[SelectedRow];
            if (r.IsAction)
            {
                if (r.ActionId == "restart") { Confirm = ConfirmMode.Restart; return; }
                if (r.ActionId == "close" && PendingRestart) { Confirm = ConfirmMode.ApplyExit; return; }
                if (ActionRequested != null) ActionRequested(r.ActionId);
                return;
            }
            OptionDef o = r.Option;
            if (o == null) return;
            if (o.IsSwitch)
            {
                bool on = GetRaw(o).Equals("on", StringComparison.OrdinalIgnoreCase);
                SetOption(o, on ? "off" : "on");
                return;
            }
            if (o.Choices.Count == 0) return;
            if (Choosing)
            {
                if (ChoosingIndex >= 0 && ChoosingIndex < o.Choices.Count)
                {
                    SetOption(o, o.Choices[ChoosingIndex].Value);
                    Choosing = false;
                }
            }
            else
            {
                int idx = IndexOfChoice(o);
                if (idx < 0) idx = 0;
                ChoosingIndex = idx;
                Choosing = true;
            }
        }

        public void Back()
        {
            if (Confirm != ConfirmMode.None)
            {
                bool applyExit = Confirm == ConfirmMode.ApplyExit;
                Confirm = ConfirmMode.None;
                if (applyExit && ActionRequested != null) ActionRequested("close");
                return;
            }
            if (Choosing) { Choosing = false; return; }
            if (PendingRestart)
            {
                Confirm = ConfirmMode.ApplyExit;
                return;
            }
            if (ActionRequested != null) ActionRequested("close");
        }

        public void RequestResetTab()
        {
            if (Choosing) { Choosing = false; return; }
            Confirm = ConfirmMode.ResetTab;
        }

        public void RequestResetAll()
        {
            if (Choosing) { Choosing = false; return; }
            Confirm = ConfirmMode.ResetAll;
        }

        public void ResetCurrentTab()
        {
            bool restart = false;
            foreach (OptionDef o in CurrentTab.Options())
            {
                SetOptionSilent(o, o.DefaultValue);
                if (o.Store != OptionStore.Overlay) restart = true;
            }
            if (restart) PendingRestart = true;
            if (ActionRequested != null) ActionRequested("overlay-changed");
        }

        public void ResetAll()
        {
            bool restart = false;
            foreach (TabDef t in Catalog.Tabs)
            {
                foreach (OptionDef o in t.Options())
                {
                    SetOptionSilent(o, o.DefaultValue);
                    if (o.Store != OptionStore.Overlay) restart = true;
                }
            }
            if (restart) PendingRestart = true;
            if (ActionRequested != null) ActionRequested("overlay-changed");
        }

        private void SetOptionSilent(OptionDef o, string value)
        {
            if (o.Store == OptionStore.Settings)
            {
                SettingsIni.SetInSection(o.Key, value, o.Section);
            }
            else if (o.Store == OptionStore.Overlay)
            {
                SetOverlayRaw(o.Key, value);
            }
            else if (o.Store == OptionStore.Launcher)
            {
                Cfg.SetLauncher(o.Key, value);
            }
        }

        public void OnChangedTabScrolled() { }

        public int OptionPosition()
        {
            List<RowDef> rows = CurrentRows;
            int pos = 0, count = 0;
            for (int i = 0; i < rows.Count; i++)
            {
                if (rows[i].IsHeading) continue;
                count++;
                if (i == SelectedRow) pos = count;
            }
            return count > 0 ? pos : 0;
        }

        public int OptionCount()
        {
            int count = 0;
            foreach (RowDef r in CurrentRows) if (!r.IsHeading) count++;
            return count;
        }
    }
}
