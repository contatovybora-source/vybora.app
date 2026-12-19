using System;
using System.Collections.Generic;

namespace VyboraOverlay
{
    internal enum OptionStore { Settings, Overlay, Launcher }

    internal class ChoiceItem
    {
        public string Text;
        public string Value;
        public ChoiceItem(string text, string value) { Text = text; Value = value; }
        public ChoiceItem(string value) { Text = value; Value = value; }
    }

    internal class OptionDef
    {
        public string Key;
        public OptionStore Store;
        public string Section;
        public string Label;
        public string Description;
        public bool IsSwitch;
        public List<ChoiceItem> Choices = new List<ChoiceItem>();
        public string DefaultValue = "default";
        public bool NeedsRestart = true;
    }

    internal class RowDef
    {
        public bool IsHeading;
        public string Heading;
        public OptionDef Option;
        public string ActionId;
        public string ActionLabel;
        public string ActionDescription;
        public bool IsAction { get { return ActionId != null; } }
    }

    internal class SectionDef
    {
        public string Title;
        public List<RowDef> Rows = new List<RowDef>();
    }

    internal class TabDef
    {
        public string Name;
        public List<SectionDef> Sections = new List<SectionDef>();
        public List<RowDef> Flat()
        {
            List<RowDef> list = new List<RowDef>();
            foreach (SectionDef sec in Sections)
            {
                RowDef h = new RowDef();
                h.IsHeading = true;
                h.Heading = sec.Title;
                list.Add(h);
                list.AddRange(sec.Rows);
            }
            return list;
        }
        public List<OptionDef> Options()
        {
            List<OptionDef> o = new List<OptionDef>();
            foreach (RowDef r in Flat()) if (!r.IsHeading && !r.IsAction && r.Option != null) o.Add(r.Option);
            return o;
        }
    }

    internal class OptionCatalog
    {
        public readonly List<TabDef> Tabs = new List<TabDef>();
        public readonly Dictionary<string, OptionDef> ByKey = new Dictionary<string, OptionDef>(StringComparer.OrdinalIgnoreCase);
        private TabDef _tab;
        private SectionDef _sec;

        private void Tab(string name) { _tab = new TabDef(); _tab.Name = name; Tabs.Add(_tab); _sec = null; }
        private void H(string title) { _sec = new SectionDef(); _sec.Title = title; _tab.Sections.Add(_sec); }
        private OptionDef AddOpt(OptionDef o) { RowDef r = new RowDef(); r.Option = o; _sec.Rows.Add(r); ByKey[o.Key] = o; return o; }
        private static List<ChoiceItem> L(params string[] v) { List<ChoiceItem> l = new List<ChoiceItem>(); foreach (string s in v) l.Add(new ChoiceItem(s)); return l; }
        private static List<ChoiceItem> M(params string[] pairs) { List<ChoiceItem> l = new List<ChoiceItem>(); for (int i = 0; i + 1 < pairs.Length; i += 2) l.Add(new ChoiceItem(pairs[i], pairs[i + 1])); return l; }
        private static readonly string[] Qual = new string[] { "default", "low", "medium", "high", "ultra" };
        private static readonly string[] BoolDef = new string[] { "default", "off", "on" };
        private static readonly string[] Density = new string[] { "default", "0%", "10%", "25%", "40%", "50%", "65%", "75%", "85%", "100%", "125%", "150%" };
        private static readonly string[] Dist25 = new string[] { "default", "0.25", "0.5", "0.75", "1", "1.5", "2", "4" };

        private OptionDef Settings(string key, string section, string label, string desc, List<ChoiceItem> choices, string defVal)
        {
            OptionDef o = new OptionDef();
            o.Key = key; o.Store = OptionStore.Settings; o.Section = section; o.Label = label; o.Description = desc; o.Choices = choices;
            o.DefaultValue = defVal ?? "default";
            if (choices.Count == 2 && choices[0].Value == "off" && choices[1].Value == "on") o.IsSwitch = true;
            return AddOpt(o);
        }
        private OptionDef Q(string key, string section, string label, string desc, string defVal)
        {
            return Settings(key, section, label, desc, L(Qual), defVal);
        }
        private OptionDef B(string key, string section, string label, string desc, string defVal)
        {
            return Settings(key, section, label, desc, L(BoolDef), defVal);
        }
        private OptionDef SettingsList(string key, string section, string label, string desc, string[] vals, string defVal)
        {
            return Settings(key, section, label, desc, L(vals), defVal);
        }
        private OptionDef Overlay(string key, string label, string desc, List<ChoiceItem> choices, string defVal, bool isSwitch)
        {
            OptionDef o = new OptionDef();
            o.Key = key; o.Store = OptionStore.Overlay; o.Section = "panel"; o.Label = label; o.Description = desc; o.Choices = choices; o.DefaultValue = defVal; o.IsSwitch = isSwitch; o.NeedsRestart = false;
            return AddOpt(o);
        }
        private OptionDef Launcher(string key, string label, string desc, List<ChoiceItem> choices, string defVal)
        {
            OptionDef o = new OptionDef();
            o.Key = key; o.Store = OptionStore.Launcher; o.Section = "launcher"; o.Label = label; o.Description = desc; o.Choices = choices; o.DefaultValue = defVal;
            return AddOpt(o);
        }
        private void Action(string id, string label, string desc)
        {
            RowDef r = new RowDef(); r.ActionId = id; r.ActionLabel = label; r.ActionDescription = desc; _sec.Rows.Add(r);
        }

        public OptionCatalog()
        {
            BuildTela(); BuildControles(); BuildHud(); BuildMemoria(); BuildUpscaling(); BuildQuadros();
            BuildQualidade(); BuildSombras(); BuildTexturas(); BuildAgua(); BuildSistema();
        }

        private void BuildTela()
        {
            Tab("TELA");
            H("SAÍDA");
            Launcher("Resolution", "Resolução", "Tamanho de saída renderizado pelo jogo (LARP_RESOLUTION do launcher, aplicado ao reiniciar).", L("5120x1440", "3840x1600", "3440x1440", "2560x1080", "3840x2400", "3840x2160", "2560x1600", "2560x1440", "1920x1200", "1920x1080", "1680x1050", "1664x936", "1280x800", "1280x720"), "1920x1080");
            SettingsList("display_mode", "picture", "Modo de exibição", "Janela sem bordas (recomendado, Alt+Tab instantâneo) ou janela padrão com moldura. Alt+Enter alterna durante o jogo.", new string[] { "default", "borderless", "windowed" }, "borderless");
            SettingsList("frame_rate", "picture", "Limite de quadros", "Limite de quadros por segundo do jogo: padrão do título ou 20 a 60 em passos de 5.", new string[] { "default", "20", "25", "30", "35", "40", "45", "50", "55", "60" }, "60");
            SettingsList("sync_interval", "picture", "Sincronização vertical", "Intervalo de sincronização do display (1 a 4). Só define a taxa quando o limite de quadros é 0.", new string[] { "default", "1", "2", "3", "4" }, "default");
            H("IMAGEM");
            SettingsList("gamma", "picture", "Gamma", "Gamma da imagem: 2,4 no padrão do título (15). Valores válidos de 0 a 30.", new string[] { "default", "10", "12", "14", "15", "16", "18", "20", "22", "24", "26", "28", "30" }, "default");
            SettingsList("draw_scale", "picture", "Escala de distância", "Escala distância de objetos e grama; abaixo de 100% aumenta o corte de objetos pequenos para reduzir draw calls.", new string[] { "default", "20%", "30%", "40%", "50%", "60%", "70%", "80%", "90%", "100%", "125%", "150%" }, "100%");
            H("MUNDO");
            SettingsList("crowd_density", "picture", "Densidade de pedestres", "Escala a quantidade de pedestres e cenários vivos (0% a 150%).", Density, "85%");
            SettingsList("traffic_density", "picture", "Densidade de tráfego", "Escala a quantidade de veículos circulando e estacionados (0% a 150%).", Density, "85%");
        }

        private void BuildControles()
        {
            Tab("CONTROLES");
            H("CÂMERA");
            B("first_person", "picture", "Primeira pessoa", "Visão pelos olhos do personagem, a pé e dirigindo (quando o título permite).", "default");
            H("EFEITOS DE TELA");
            B("depth_of_field", "picture", "Profundidade de campo", "Experimental: desliga o desfoque de profundidade; tudo fica em foco.", "default");
            B("vignette", "picture", "Vinheta", "Escurecimento dos cantos da tela. Desligado deixa a imagem mais limpa.", "off");
            B("aim_vignette", "picture", "Vinheta ao mirar/correr", "Experimental: desliga a vinheta escura ao mirar ou correr rápido e mantém a exposição estável.", "off");
            B("dark_edges", "picture", "Bordas escuras da tela", "Experimental: desliga o escurecimento das bordas superior, inferior e laterais.", "default");
            B("heat_haze", "picture", "Distorção de calor", "Experimental: desliga a ondulação de calor mantendo céu e atmosfera intactos.", "default");
        }

        private void BuildHud()
        {
            Tab("HUD E ESTATÍSTICAS");
            H("PAINEL F9 · VYBORA");
            Overlay("panel_start", "Painel ao iniciar", "Qual painel de desempenho aparece ao abrir o jogo. F9 alterna: médio (completo) → pequeno → desligado.", M("Desligado", "off", "Médio (completo)", "medium", "Pequeno (barra)", "small"), "off", false);
            Overlay("panel_corner", "Canto do painel", "Canto da tela do jogo onde o painel médio fica ancorado. A barra pequena aparece sempre no topo central.", M("Superior esquerdo", "top-left", "Superior direito", "top-right", "Inferior esquerdo", "bottom-left", "Inferior direito", "bottom-right"), "top-left", false);
            Overlay("panel_scale", "Tamanho dos painéis", "Escala do painel médio e da barra pequena (75% a 150%).", L("75", "100", "125", "150"), "75", false);
            Overlay("panel_opacity", "Opacidade do painel", "Quão sólido é o fundo escuro atrás do painel F9 (20% a 100%).", L("20", "40", "50", "60", "65", "70", "80", "90", "100"), "65", false);
            Overlay("panel_small_detail", "Detalhes na barra pequena", "Mostra tempo de quadro e 1% low depois da taxa de quadros na barra pequena (F9).", L("on", "off"), "on", true);
            Overlay("gpu_temp", "Temperatura da GPU (F9)", "Mostra a temperatura real do GPU (edge/hotspot via AMD ADL) no painel F9.", L("on", "off"), "on", true);
            H("MENU F10");
            Overlay("menu_see", "Transparência do fundo", "Quanto do jogo aparece atrás do menu F10 (0% opaco até 40% transparente). Texto e controles ficam sólidos.", L("0", "10", "15", "20", "25", "30", "40"), "15", false);
        }

        private void BuildMemoria()
        {
            Tab("MEMÓRIA");
            H("ORÇAMENTO DE VÍDEO");
            Launcher("StreamBudget", "Orçamento de streaming", "MB reservados para texturas e geometria streamadas (--stream-budget). Menores economizam VRAM; o padrão do Vybora é 3000.", L("2000", "2500", "3000", "3500", "3977"), "3000");
            Launcher("LARP_ALIAS_OVERLAP_LIMIT", "Correção de bordas na água", "1 = limite de sobreposição do AliasPool (corrige contornos coloridos perto da água, usa +~870 MB de VRAM). 0 = libera VRAM/desempenho, mas os contornos podem voltar.", M("0 (desligado)", "0", "1 (ligado)", "1"), "1");
            Launcher("LARP_ALIAS_DIRECT", "Cópias diretas do alias", "1 = usa CopyResource direto nas cópias de alias (menos overhead de cópia).", M("0 (desligado)", "0", "1 (ligado)", "1"), "1");
            H("DETALHE DE TEXTURAS");
            Settings("texture_detail", "picture", "Detalhe de texturas", "Texturas streamadas 1 ou 2 níveis mais grosseiras, em todas as distâncias. Cada nível libera cerca de 3/4 da memória das texturas mais próximas.", L("default", "full", "1 level down", "2 levels down"), "full");
            Q("texture_streaming_quality", "untested", "Qualidade do streaming de texturas", "Qualidade do streaming de texturas do título.", "default");
            SettingsList("max_tex_upgrades_per_frame", "untested", "Upgrades de textura por quadro", "Quantos upgrades de detalhe o streamer faz por quadro, no máximo (1 a 40).", new string[] { "default", "1", "2", "5", "10", "20", "40" }, "20");
        }

        private void BuildUpscaling()
        {
            Tab("UPSCALING");
            H("ESCALADOR");
            SettingsList("upscaler", "picture", "Upscaler", "O que amplia a imagem: FSR (recomendado na Radeon), DLSS (NVIDIA), XeSS ou o escalador do próprio título (off).", new string[] { "default", "off", "dlss", "fsr", "xess" }, "fsr");
            SettingsList("upscaler_mode", "picture", "Qualidade do upscaler", "Resolução de renderização enquanto o upscaler está ativo: de Nativa (1,0) até Ultra Performance (0,333).", new string[] { "default", "native", "ultra quality", "quality", "balanced", "performance", "ultra performance" }, "balanced");
            SettingsList("upscaler_sharpening", "picture", "Nitidez do upscaler", "Intensidade do sharpening do FSR (RCAS/CAS), de off a 1,0.", new string[] { "default", "off", "0.1", "0.2", "0.3", "0.4", "0.5", "0.6", "0.7", "0.8", "0.9", "1" }, "0.2");
            SettingsList("scaling_mode", "picture", "Escala de render do título", "Tamanho de render do próprio título como fração da saída (quando o upscaler do layer está desligado).", new string[] { "default", "1/1", "1/2", "2/3", "3/4", "4/5", "5/6", "7/8", "9/10", "11/12", "14/15", "29/30" }, "default");
            SettingsList("taa", "picture", "TAA (anti-aliasing temporal)", "TAA do título: 0 desliga, 1 é o padrão do título, 2 é o mais forte. Automático desliga com FSR/XeSS ativo.", new string[] { "default", "0", "1", "2" }, "default");
        }

        private void BuildQuadros()
        {
            Tab("QUADROS");
            H("GERAÇÃO DE QUADROS");
            SettingsList("frame_generation", "picture", "Geração de quadros", "Pictures geradas entre os quadros do título: off, 2x, 3x ou 4x.", new string[] { "default", "off", "2x", "3x", "4x" }, "2x");
            SettingsList("frame_generator", "picture", "Gerador de quadros", "Tecnologia que cria os quadros intermediários: XeSS (Intel XeLL), FSR (AMD) ou DLSS (NVIDIA).", new string[] { "default", "xess", "fsr", "dlss" }, "xess");
            B("anti_lag", "picture", "AMD Anti-Lag 2", "Inicia o tick do jogo o mais tarde possível no driver Radeon (Adrenalin 24+), reduzindo latência de entrada.", "default");
            H("DESFOQUE DE MOVIMENTO");
            B("motion_blur", "picture", "Motion blur", "Desfoque de movimento do título. Recomendado deixar desligado.", "off");
            SettingsList("motion_blur_limit", "picture", "Limite do motion blur", "Comprimento máximo do desfoque de movimento (padrão do título é 16).", new string[] { "default", "4", "8", "12", "16", "24", "32" }, "default");
            SettingsList("motion_blur_scale", "picture", "Intensidade do motion blur", "Multiplicador do comprimento do motion blur (padrão do título é 1).", new string[] { "default", "0.25", "0.5", "0.75", "1", "1.5", "2" }, "0.25");
        }

        private void BuildQualidade()
        {
            Tab("QUALIDADE");
            H("ILUMINAÇÃO E EFEITOS");
            Q("global_illumination_quality", "untested", "Iluminação global", "Qualidade da iluminação global do título.", "default");
            Q("lighting_quality", "untested", "Qualidade da iluminação", "Qualidade geral da iluminação.", "default");
            Q("reflection_quality", "untested", "Reflexos", "Qualidade dos reflexos.", "default");
            Q("mirror_quality", "untested", "Espelhos", "Qualidade dos reflexos em espelhos.", "low");
            Q("particle_quality", "untested", "Partículas", "Qualidade das partículas.", "low");
            Q("volumetrics_quality", "untested", "Volumétricos", "Qualidade dos efeitos volumétricos (névoa, feixes de luz).", "default");
            Q("volumetrics_lighting_quality", "untested", "Luz volumétrica", "Qualidade da iluminação dos efeitos volumétricos.", "default");
            Q("subsurface_scatter_quality", "untested", "Subsurface scattering", "Qualidade do SSS (pele, materiais translúcidos).", "high");
            Q("alpha_transmission", "untested", "Transmissão alpha", "Luz atravessando superfícies finas (folhas, tecido).", "default");
            Q("tessellation", "untested", "Tesselação", "Nível de tesselação do título.", "default");
            Q("pom_quality", "untested", "Parallax occlusion", "Qualidade do parallax occlusion mapping.", "low");
            Q("decal_quality", "untested", "Decalques", "Qualidade dos decalques.", "low");
            Q("deepsurface_quality", "untested", "Superfícies profundas", "Qualidade de superfícies que deformam (neve, lama, areia).", "low");
            Q("tree_quality", "untested", "Árvores", "Qualidade das árvores.", "default");
            B("tree_tessellation_enabled", "untested", "Tesselação de árvores", "Tesselação das árvores.", "off");
            Q("imposter_quality", "untested", "Imposters", "Qualidade dos imposters (objetos distantes simplificados).", "medium");
            Q("timecycle_quality", "untested", "Ciclo de tempo", "Qualidade dos efeitos de hora do dia.", "default");
            B("map_msaa", "untested", "Multisampling do mapa", "Multisampling do mapa.", "default");
            B("vrs_enabled", "untested", "Variable-rate shading", "Shading de taxa variável.", "default");
            B("async_compute_enabled", "untested", "Compute assíncrono", "Permite ao título usar a fila de compute assíncrona.", "on");
            B("damage_models_enabled", "untested", "Modelos de dano", "Modelos de dano de veículos e objetos.", "default");
            B("transfer_queues_enabled", "untested", "Filas de transferência", "Permite ao título usar as filas de transferência.", "default");
            SettingsList("ssro_sample_count", "untested", "Amostras SSRO", "Amostras de reflexo e oclusão em espaço de tela (1, 2, 4 ou 8).", new string[] { "default", "1", "2", "4", "8" }, "2");
        }

        private void BuildSombras()
        {
            Tab("SOMBRAS");
            H("SOMBRAS DO SOL");
            Q("directional_shadow_quality", "untested", "Sombras do sol", "Qualidade das sombras projetadas pelo sol.", "default");
            Q("local_shadow_quality", "untested", "Sombras locais", "Qualidade das sombras de luzes locais.", "low");
            SettingsList("directional_screen_space_shadow_quality", "untested", "Sombras em tela (sol)", "Qualidade das sombras de tela do sol (0 a 3).", new string[] { "default", "0", "1", "2", "3" }, "0");
            SettingsList("world_height_shadow_quality", "untested", "Sombras por height-map", "Qualidade das sombras do terreno por height-map (0 a 3).", new string[] { "default", "0", "1", "2", "3" }, "default");
            Q("shadow_soft_shadows", "untested", "Sombras suaves", "Qualidade das sombras suaves.", "default");
            B("shadow_long_shadows", "untested", "Sombras longas", "Sombras longas projetadas por objetos.", "default");
            B("shadow_particle_shadows", "untested", "Sombras de partículas", "Sombras projetadas por partículas.", "off");
            Q("shadow_grass_shadows", "untested", "Sombras da grama", "Qualidade das sombras da grama.", "default");
            Q("shadow_alpha_shadow_quality", "untested", "Sombras translúcidas", "Qualidade das sombras de superfícies translúcidas.", "default");
            B("shadow_alpha_tinted_shadows", "untested", "Sombras translúcidas tintadas", "Sombras tintadas de superfícies translúcidas.", "default");
            H("RAY TRACING");
            Launcher("LARP_RT", "Ray tracing (RT)", "Desliga o ray tracing do host (LARP_RT=off): alivia a GPU e remove os efeitos RT. Ligado usa hardware. Aplicado ao reiniciar.", M("Desligado", "off", "Ligado (hardware)", "hardware"), "hardware");
            Q("rt_directional_shadows", "untested", "Sombras RT do sol", "Sombras do sol traçadas por raio.", "low");
            Q("rt_local_shadows", "untested", "Sombras RT locais", "Sombras de luzes locais traçadas por raio.", "low");
            B("rt_dynamic_shadows", "untested", "Sombras RT dinâmicas", "Sombras traçadas por raio de objetos em movimento.", "default");
            B("rt_lod_light_shadows", "untested", "Sombras RT de luzes distantes", "Sombras traçadas por raio de luzes distantes.", "off");
            Q("bvh_quality", "untested", "Qualidade da BVH", "Qualidade das estruturas de ray tracing.", "low");
        }

        private void BuildTexturas()
        {
            Tab("TEXTURAS");
            H("QUALIDADE E DISTÂNCIA");
            SettingsList("decoration_resolution_shift", "untested", "Shift de texturas de decoração", "Resolução das texturas de decoração como potência de dois (0 a 3).", new string[] { "default", "0", "1", "2", "3" }, "default");
            SettingsList("lod_scale", "untested", "Distância de detalhe de objetos", "Escala da distância de detalhe de objetos (LOD).", Dist25, "1.5");
            SettingsList("grass_lod", "untested", "Distância da grama", "Escala da distância de detalhe da grama.", Dist25, "1");
            SettingsList("small_cull_threshold", "untested", "Corte de objetos pequenos", "Tamanho abaixo do qual objetos pequenos não são desenhados.", new string[] { "default", "0", "0.5", "1", "2", "4" }, "1");
            SettingsList("tex_lod_scale_global", "untested", "Distância de textura (todas)", "Escala da distância de detalhe de todas as texturas.", Dist25, "default");
            SettingsList("tex_lod_scale_mat_high", "untested", "Materiais de alto detalhe", "Escala da distância de texturas de materiais de alto detalhe.", new string[] { "default", "0.0625", "0.125", "0.1875", "0.25", "0.375", "0.5", "1" }, "default");
            SettingsList("tex_lod_scale_mat_med", "untested", "Materiais de médio detalhe", "Escala da distância de texturas de materiais de médio detalhe.", new string[] { "default", "0.125", "0.25", "0.375", "0.5", "0.75", "1", "2" }, "default");
            SettingsList("tex_lod_scale_mat_low", "untested", "Materiais de baixo detalhe", "Escala da distância de texturas de materiais de baixo detalhe.", Dist25, "default");
            SettingsList("tex_lod_scale_buildings", "untested", "Construções", "Escala da distância de texturas de construções.", Dist25, "default");
            SettingsList("tex_lod_scale_objects", "untested", "Objetos", "Escala da distância de texturas de objetos.", Dist25, "default");
            SettingsList("tex_lod_scale_hd", "untested", "Modelos HD", "Escala da distância de texturas de modelos de alto detalhe.", Dist25, "default");
            SettingsList("tex_lod_scale_orphan_hd", "untested", "Modelos HD sem pai", "Escala da distância de texturas de modelos de alto detalhe sem pai.", Dist25, "default");
            SettingsList("tex_lod_scale_lod", "untested", "Modelos distantes", "Escala da distância de texturas de modelos distantes.", new string[] { "default", "0.5", "1", "1.5", "2", "3", "4", "8" }, "default");
            SettingsList("tex_lod_scale_slod1", "untested", "Far 1", "Escala da distância de texturas de modelos far 1.", new string[] { "default", "1", "2", "3", "4", "6", "8", "16" }, "default");
            SettingsList("tex_lod_scale_slod2", "untested", "Far 2", "Escala da distância de texturas de modelos far 2.", new string[] { "default", "2", "4", "6", "8", "12", "16", "32" }, "default");
            SettingsList("tex_lod_scale_slod3", "untested", "Far 3", "Escala da distância de texturas de modelos far 3.", new string[] { "default", "4", "8", "12", "16", "24", "32", "64" }, "default");
            SettingsList("tex_lod_scale_slod4", "untested", "Far 4", "Escala da distância de texturas de modelos far 4.", new string[] { "default", "8", "16", "24", "32", "48", "64", "128" }, "default");
            H("LIMITES POR CATEGORIA");
            Q("ped_max_texture_quality", "untested", "Limite de textura de pessoas", "Maior qualidade de textura de pessoas.", "default");
            Q("ped_prop_max_texture_quality", "untested", "Props de pessoas", "Maior qualidade de textura de props de pessoas.", "default");
            Q("vehicle_max_texture_quality", "untested", "Veículos", "Maior qualidade de textura de veículos.", "default");
            Q("weapon_max_texture_quality", "untested", "Armas", "Maior qualidade de textura de armas.", "default");
            Q("fur_display_quality", "untested", "Pelagem", "Qualidade da pelagem.", "low");
            Q("hair_gpu_memory_budget", "untested", "Orçamento de memória do cabelo", "Memória de cabelo na placa.", "default");
            Q("hair_simulation_quality", "untested", "Simulação de cabelo", "Qualidade da simulação de cabelo.", "high");
            SettingsList("vehicle_lod_bias", "untested", "Bias de detalhe de veículos", "Bias de detalhe dos veículos.", new string[] { "default", "-1", "-0.5", "0", "0.5", "1" }, "default");
            SettingsList("vehicle_hd_count", "untested", "Veículos em alto detalhe", "Quantos veículos em alto detalhe ao mesmo tempo (0 a 8).", new string[] { "default", "0", "1", "2", "3", "4", "6", "8" }, "default");
            SettingsList("lens_flares_screen_res_div_exponent", "untested", "Resolução dos lens flares", "Deslocamento de resolução dos lens flares (0 a 4).", new string[] { "default", "0", "1", "2", "3", "4" }, "2");
        }

        private void BuildAgua()
        {
            Tab("ÁGUA");
            H("QUALIDADE DA ÁGUA");
            Q("water_quality", "untested", "Qualidade da água", "Qualidade geral da água.", "default");
            Q("water_lighting_quality", "untested", "Iluminação da água", "Qualidade da iluminação da água.", "default");
            Q("water_simulation_quality", "untested", "Simulação da água", "Qualidade da simulação da água.", "default");
            Q("water_surface_wave_sim_quality", "untested", "Simulação de ondas", "Qualidade da simulação de ondas da superfície.", "default");
            Q("water_tessellation_quality", "untested", "Tesselação da água", "Tesselação da água.", "default");
            H("REFLEXOS E VOLUMÉTRICOS");
            B("water_reflection_ssr", "untested", "Reflexo em tela (SSR) na água", "Reflexos em espaço de tela sobre a água.", "default");
            SettingsList("water_reflection_res_x", "untested", "Largura do reflexo", "Largura da textura de reflexo da água.", new string[] { "default", "256", "512", "1024", "2048" }, "default");
            SettingsList("water_reflection_res_y", "untested", "Altura do reflexo", "Altura da textura de reflexo da água.", new string[] { "default", "128", "256", "512", "1024" }, "default");
            B("volumetrics_raymarch_resolution_unclamped", "untested", "Volumétricos em resolução total", "Ray marching dos volumétricos em resolução não limitada.", "default");
        }

        private void BuildSistema()
        {
            Tab("SISTEMA");
            H("APLICAR");
            Action("restart", "Aplicar alterações e reiniciar jogo", "Fecha o jogo e reabre agora pelo launcher do Vybora para aplicar tudo. Progresso não salvo será perdido.");
            Action("close", "Salvar e fechar o menu", "As alterações já são salvas a cada mudança nos arquivos do Vybora. Fecha o menu e volta ao jogo.");
            H("CONFIGURAÇÕES");
            Action("openfolder", "Abrir pasta de configurações", "Abre no Explorador a pasta data\\7952987A do Vybora (settings.ini, vybora-overlay.ini, vybora-launcher.ini).");
            Action("reload", "Recarregar arquivos do disco", "Relê settings.ini, vybora-overlay.ini e vybora-launcher.ini do disco, descartando o que estiver em memória.");
            H("SOBRE");
            Action("about", "Vybora Overlay 1.0.6", "Interface F9/F10 no estilo LarpCity para vodka-rdna 1.4.2-pre.3, com cores Vybora, telemetria real (LARP_FRAMETIMES, log do layer, ADL) e temperatura da GPU. Overlay owned pelo jogo; F10 isola teclado/mouse/gamepad; somente opções efetivas do Vybora são exibidas e aplicadas no reinício.");
        }
    }
}
