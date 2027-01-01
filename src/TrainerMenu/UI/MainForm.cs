using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal enum NavigationGlyph
{
    Overview,
    Inventory,
    Travel,
    Experience,
    Aptitudes,
    Attributes,
    Passives,
    ActiveSkills,
    Minimap,
    Updates,
    Security
}

internal sealed partial class MainForm : TrainerState
{
    private static readonly Color Background = DarkAmber.Canvas;
    private static readonly Color Sidebar = DarkAmber.Rail;
    private static readonly Color Card = DarkAmber.Surface;
    private static readonly Color CardRaised = DarkAmber.Raised;
    private static readonly Color Border = DarkAmber.Outline;
    private static readonly Color Accent = DarkAmber.Gold;
    private static readonly Color AccentSoft = DarkAmber.Selection;
    private static readonly Color TextMain = DarkAmber.Ink;
    private static readonly Color TextMuted = DarkAmber.Muted;
    private static readonly Color Success = Color.FromArgb(91, 220, 174);
    private static readonly Color Warning = Color.FromArgb(255, 190, 105);
    private static readonly (string Group, string LayerId, string Label, Color Color)[] MinimapPoiLayers =
    [
        ("LOCAIS", "dungeon", "Dungeon", Color.FromArgb(184, 157, 255)),
        ("LOCAIS", "fast_travel", "Viagem rápida", Color.FromArgb(105, 186, 255)),
        ("LOCAIS", "sealed_realm", "Santuário selado", Color.FromArgb(186, 145, 255)),
        ("LOCAIS", "syndicate_tower", "Torre do Sindicato", Color.FromArgb(255, 139, 116)),
        ("COLECIONÁVEIS", "chest", "Baú", Color.FromArgb(255, 207, 112)),
        ("COLECIONÁVEIS", "egg", "Ovo", Color.FromArgb(255, 169, 128)),
        ("COLECIONÁVEIS", "pal_effigy", "Efígie de Lifmunk", Color.FromArgb(103, 229, 183)),
        ("COLECIONÁVEIS", "skill_fruit", "Fruta de habilidade", Color.FromArgb(207, 132, 255)),
        ("COLECIONÁVEIS", "mushrooms", "Cogumelo", Color.FromArgb(239, 132, 190)),
        ("COLECIONÁVEIS", "note", "Anotações", DarkAmber.Muted),
        ("INIMIGOS", "alpha_pals", "Pal Alpha", Color.FromArgb(255, 103, 103)),
        ("INIMIGOS", "bounty_targets", "Alvo de recompensa", Color.FromArgb(255, 146, 98)),
        ("NPCs", "merchant", "Mercador", Color.FromArgb(105, 221, 184)),
        ("NPCs", "npc", "NPC", Color.FromArgb(111, 218, 197)),
        ("NPCs", "pal_merchant", "Mercador de Pals", Color.FromArgb(101, 192, 176)),
        ("OUTROS", "crude_oil", "Petróleo bruto", Color.FromArgb(198, 184, 133)),
        ("RECURSOS", "coal", "Carvão", DarkAmber.Muted),
        ("RECURSOS", "ore", "Minério", Color.FromArgb(235, 174, 111)),
        ("RECURSOS", "paldium", "Fragmento de Paldium", Color.FromArgb(105, 193, 255)),
        ("RECURSOS", "pure_quartz", "Quartzo puro", Color.FromArgb(172, 225, 255)),
        ("RECURSOS", "red_berries", "Fruta vermelha", Color.FromArgb(255, 116, 120)),
        ("RECURSOS", "soralite", "Areia estelar", Color.FromArgb(190, 126, 255)),
        ("RECURSOS", "sulfur", "Enxofre", Color.FromArgb(240, 222, 107))
    ];
    private bool _connectionFailed;
    private bool _inventoryEditingAvailable;

    private readonly TrainerSession _session = new();
    private readonly PremiumButton _connectButton = new();
    private readonly Label _connectionTitle = new();
    private readonly Label _connectionDetails = new();
    private readonly Label _statusPill = new();
    private readonly Label _footerStatus = new();
    private readonly FeatureSwitch _staminaSwitch = new("Stamina infinita", "Energia sempre disponível", "01");
    private readonly FeatureSwitch _invulnerabilitySwitch = new("Invulnerabilidade", "Proteção contra dano", "02");
    private readonly FeatureSwitch _speedSwitch = new("Velocidade", "Controle o ritmo de movimento", "03");
    private readonly FeatureSwitch _hungerSwitch = new("Sem fome", "Saciedade no máximo", "04");
    private readonly FeatureSwitch _buildMaterialsSwitch = new("Construção livre", "Zera os custos de construção", "05");
    private readonly FeatureSwitch _captureSwitch = new("Captura 100%", "Qualquer esfera em alvo válido", "06");
    private readonly FeatureSwitch _instantBuildSwitch = new("Construção instantânea", "Conclui ao posicionar", "07");
    private readonly FeatureSwitch _ignoreBuildOverlapSwitch = new("Ignorar sobreposição", "Ignora o bloqueio por sobreposição ao posicionar peças", "23");
    private readonly FeatureSwitch _freeCraftSwitch = new("Fabricação livre", "Receitas sem ingredientes", "08");
    private readonly FeatureSwitch _instantCraftSwitch = new("Fabricação instantânea", "Receita instantânea", "09");
    private readonly FeatureSwitch _revealMapSwitch = new("Revelar mapa", "Oculta a névoa do mapa (M)", "10");
    private readonly FeatureSwitch _locateChestsSwitch = new("ESP de baús", "Direção e distância na tela", "11");
    private readonly FeatureSwitch _ignoreChestKeysSwitch = new("Baús sem chave", "Baús comuns do mundo aberto", "12");
    private readonly FeatureSwitch _locateResourcesSwitch = new("ESP de recursos", "Pontos de coleta no mundo", "19");
    private readonly AmberFilter _resourceEspFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly FeatureSwitch _palEspSwitch = new("Pal ESP", "Visualizar Pals selvagens", "20");
    private readonly FeatureSwitch _luckyPalEspSwitch = new("Lucky Pal ESP", "Indicadores para Pals raros", "21");
    private readonly FeatureSwitch _alphaPalEspSwitch = new("Alpha Pal ESP", "Localizar Pals Alpha", "22");
    private readonly FeatureSwitch _palCareSwitch = new("Pals sem fome", "Equipe com fome e sanidade no máximo", "13");
    private readonly PremiumButton _reviveDownedPalsButton = new();
    private readonly Label _palReviveStatus = new();
    private readonly PremiumButton _recoverPlayerNeedsButton = new();
    private readonly Label _playerNeedsStatus = new();
    private readonly Label _mapStatus = new();
    private readonly Label _captureStatus = new();
    private readonly FeatureSwitch _jumpSwitch = new("Pulo alto", "Aumenta a altura do salto", "17");
    private readonly FeatureSwitch _noWeightLimitSwitch = new("Peso ilimitado", "Sem limite de carga", "18");
    private readonly NumberStepper _speedInput = CreateMovementInput("Multiplicador de velocidade");
    private readonly NumberStepper _jumpInput = CreateMovementInput("Multiplicador da altura do pulo");
    private readonly DesktopTimer _timer = new() { Interval = 250 };
    private readonly DesktopTimer _overlayTimer = new() { Interval = 50 };
    private readonly ChestOverlay _chestOverlay = new();
    private readonly AmberFilter _palSelector = new();
    private readonly PremiumButton _refreshPalsButton = new();
    private readonly PremiumButton _applyWorkButton = new();
    private readonly Label _workEditorStatus = new();
    private readonly List<NumberStepper> _workLevelInputs = [];
    private readonly List<Label> _workCurrentLabels = [];
    private WorkSuitabilityPal? _selectedWorkPal;
    private readonly AmberFilter _attributePalSelector = new();
    private readonly PremiumButton _refreshAttributePalsButton = new();
    private readonly PremiumButton _applyPalAttributesButton = new();
    private readonly Label _palAttributesStatus = new();
    private readonly NumberStepper _palLevelInput = new("Nível do Pal", 1, PalAttributeEditor.MaximumPalLevel) { Enabled = false };
    private readonly NumberStepper _palExperienceInput = new("EXP do Pal", 0, 9223372036854775807M) { Enabled = false };
    private readonly NumberStepper _palHpTalentInput = new("Potencial de HP", 0, 100) { Enabled = false };
    private readonly NumberStepper _palMeleeTalentInput = new("Potencial de ataque corpo a corpo", 0, 100) { Enabled = false };
    private readonly NumberStepper _palShotTalentInput = new("Potencial de ataque à distância", 0, 100) { Enabled = false };
    private readonly NumberStepper _palDefenseTalentInput = new("Potencial de defesa", 0, 100) { Enabled = false };
    private readonly Label _palLevelCurrent = new();
    private readonly Label _palExperienceCurrent = new();
    private readonly Label _palHpTalentCurrent = new();
    private readonly Label _palMeleeTalentCurrent = new();
    private readonly Label _palShotTalentCurrent = new();
    private readonly Label _palDefenseTalentCurrent = new();
    private readonly Label _palStarsCurrent = new();
    private readonly NumberStepper _palStarsInput = new("Estrelas do condensador", 0, PalAttributeEditor.MaximumStars) { Enabled = false };
    private WorkSuitabilityPal? _selectedAttributePal;
    private bool _palAttributeValuesLoaded;
    private readonly NumberStepper _technologyPointsInput = new("pontos de tecnologia", 0, 999999) { Enabled = false };
    private readonly NumberStepper _ancientTechnologyPointsInput = new("pontos de tecnologia antiga", 0, 999999) { Enabled = false };
    private readonly Label _technologyPointsCurrent = new();
    private readonly Label _ancientTechnologyPointsCurrent = new();
    private readonly Label _technologyPointsStatus = new();
    private readonly PremiumButton _readTechnologyPointsButton = new();
    private readonly PremiumButton _applyTechnologyPointsButton = new();
    private bool _technologyPointsLoaded;
    private readonly TextBox _inventoryItemSearch = new();
    private readonly AmberFilter _inventoryItemCategoryFilter = new();
    private readonly List<string> _inventoryCategoryIds = [];
    private readonly ListBox _inventoryItemList = new() { IntegralHeight = false, DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = 32 };
    private readonly RadioButton _inventoryAddOperation = CreateInventoryOperationOption("Adicionar");
    private readonly RadioButton _inventoryRemoveOperation = CreateInventoryOperationOption("Remover");
    private readonly RadioButton _inventorySetTotalOperation = CreateInventoryOperationOption("Definir total");
    private readonly NumberStepper _inventoryItemCountInput = new("Quantidade", 0, 9999, 1) { Enabled = false };
    private readonly PremiumButton _addInventoryItemButton = new();
    private readonly Label _inventoryItemStatus = new();
    private readonly Label _inventoryItemSelected = new();
    private readonly Label _inventoryItemSelectedCategory = new();
    private readonly Label _inventoryItemSelectedId = new();
    private readonly Label _inventoryItemCatalogStatus = new();
    private readonly ListBox _fastTravelSelector = new() { IntegralHeight = false, Enabled = false };
    private readonly PremiumButton _refreshFastTravelButton = new();
    private readonly PremiumButton _travelButton = new();
    private readonly Label _fastTravelStatus = new();
    private readonly MinimapSurface _minimapSurface = new();
    private readonly TextBox _minimapSearch = new() { PlaceholderText = "Buscar ponto, minério ou Pal..." };
    private readonly CheckBox _minimapTravelFilter = new() { Text = "Viagem rápida", Checked = true, AutoSize = true };
    private readonly CheckBox _minimapResourceFilterEnabled = new() { Text = "Recursos e minérios", Checked = true, AutoSize = true };
    private readonly CheckBox _minimapPalFilter = new() { Text = "Pals selvagens", AutoSize = true };
    private readonly AmberFilter _minimapResourceFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly PremiumButton _minimapRefresh = new();
    private readonly PremiumButton _minimapAction = new();
    private readonly PremiumButton _focusPlayer = new();
    private readonly PremiumButton _focusDestination = new();
    private readonly PremiumButton _minimapResetView = new();
    private readonly Label _minimapSelection = new();
    private readonly Label _minimapStatus = new();
    private readonly Dictionary<string, CheckBox> _minimapLayerFilters = new(StringComparer.OrdinalIgnoreCase);
    private FastTravelDestination[] _minimapDestinations = [];
    private ILookup<string, MinimapPoi>? _minimapCatalog;
    private IReadOnlyList<EspMarker>? _lastMinimapMarkers;
    private Vector3? _lastMinimapPlayer;
    private ulong? _lastMinimapWorld;
    private bool _loadingMinimapCatalog;
    private readonly List<MinimapTarget> _minimapStaticTargets = [];
    private bool _travelBusy;
    private bool _closeAfterTravel;
    private readonly FeatureSwitch _experienceMultiplierSwitch = new("Multiplicador de EXP", "Aplica ao personagem e aos Pals da equipe", "14");
    private readonly NumberStepper _experienceMultiplierInput = new("EXP geral", 1, 900000, 2, 0.25M, 2) { Enabled = false };
    private readonly FeatureSwitch _playerExperienceSwitch = new("Somente personagem", "Substitui a taxa geral para o personagem", "15");
    private readonly FeatureSwitch _partyExperienceSwitch = new("Somente Pals da equipe", "Substitui a taxa geral para os Pals da equipe", "16");
    private readonly NumberStepper _playerExperienceInput = new("EXP do personagem", 1, 900000, 2, 0.25M, 2) { Enabled = false };
    private readonly NumberStepper _partyExperienceInput = new("EXP da equipe", 1, 900000, 2, 0.25M, 2) { Enabled = false };
    private readonly CheckBox _maximumExperience = new();
    private readonly CheckBox _maximumPlayerExperience = new();
    private readonly CheckBox _maximumPartyExperience = new();
    private readonly Label _experienceSummary = new();
    private readonly Label _experienceMultiplierStatus = new();
    private Control? _overviewPage;
    private Control? _workEditorPage;
    private Control? _fastTravelPage;
    private Control? _experienceMultiplierPage;
    private Control? _palAttributesPage;
    private Control? _inventoryPage;
    private Control? _minimapPage;
    private PremiumButton? _overviewNavigation;
    private PremiumButton? _workNavigation;
    private PremiumButton? _fastTravelNavigation;
    private PremiumButton? _experienceMultiplierNavigation;
    private PremiumButton? _palAttributeNavigation;
    private PremiumButton? _inventoryNavigation;
    private PremiumButton? _minimapNavigation;

    public MainForm()
    {
        Text = "PalTrainer | Palworld 27405241 | Prévia com recursos limitados";
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(1320, 840);
        MinimumSize = new Size(980, 660);
#if !PAL_WPF
        StartPosition = FormStartPosition.CenterScreen;
#endif
        BackColor = Background;
        ForeColor = TextMain;
        Font = new Font("Segoe UI", 10F);
        DoubleBuffered = true;

        var sidebar = BuildSidebar();
        sidebar.Dock = DockStyle.Left;
        Controls.Add(sidebar);

        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Background, Padding = new Padding(20, 14, 20, 14),
            ColumnCount = 1, RowCount = 2
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var connection = BuildConnectionCard();
        workspace.Controls.Add(connection, 0, 0);
        var content = new Panel { Dock = DockStyle.Fill, BackColor = Background, Margin = Padding.Empty };
        workspace.Controls.Add(content, 0, 1);
        Controls.Add(workspace);
        workspace.BringToFront();

        _overviewPage = BuildOverviewPage();
        _workEditorPage = BuildWorkEditorPage();
        _fastTravelPage = BuildFastTravelPage();
        _experienceMultiplierPage = BuildExperienceMultiplierPage();
        _palAttributesPage = BuildPalAttributesPage();
        _inventoryPage = BuildInventoryPage();
        _palPassivesPage = BuildPalPassivesPage();
        _palActiveSkillsPage = BuildPalActiveSkillsPage();
        _minimapPage = BuildMinimapPage();
        _boxPage = BuildPalboxPage();
        _updatesPage = BuildUpdatesPage();
        _securityPage = BuildSecurityPage();
        content.Controls.AddRange([_updatesPage, _securityPage]);
        Disposed += (_, _) => _updateOperation?.Cancel();
        content.Controls.Add(_boxPage);
        content.Controls.Add(_inventoryPage);
        content.Controls.Add(_palActiveSkillsPage);
        content.Controls.Add(_minimapPage);
        content.Controls.Add(_palPassivesPage);
        content.Controls.Add(_palAttributesPage);
        content.Controls.Add(_experienceMultiplierPage);
        content.Controls.Add(_fastTravelPage);
        content.Controls.Add(_workEditorPage);
        content.Controls.Add(_overviewPage);
        _overviewPage.BringToFront();
        DarkAmber.StyleNativeControls(this);
        ShowPage(0);

        _connectButton.Click += ConnectButton_Click;
        _connectButton.MouseEnter += ConnectButton_MouseEnter;
        _connectButton.MouseLeave += ConnectButton_MouseLeave;
        _refreshPalsButton.Click += (_, _) => RequestPalList();
        _palSelector.SelectedIndexChanged += (_, _) => UpdateWorkEditorSelection(_palSelector.SelectedItem as WorkSuitabilityPal);
        _applyWorkButton.Click += (_, _) => ApplyWorkSuitabilities();
        _refreshAttributePalsButton.Click += (_, _) => RequestAttributePalList();
        _attributePalSelector.SelectedIndexChanged += (_, _) => SelectAttributePal(_attributePalSelector.SelectedItem as WorkSuitabilityPal);
        _applyPalAttributesButton.Click += (_, _) => ApplyPalAttributes();
        _readTechnologyPointsButton.Click += (_, _) => ReadTechnologyPoints();
        _applyTechnologyPointsButton.Click += (_, _) => ApplyTechnologyPoints();
        _addInventoryItemButton.Click += (_, _) => AddInventoryItem();
        _inventoryItemSearch.TextChanged += (_, _) => FilterInventoryItems();
        _inventoryItemList.SelectedIndexChanged += (_, _) => UpdateInventoryItemSelection();
        _refreshFastTravelButton.Click += (_, _) => RefreshFastTravelDestinations();
        _travelButton.Click += (_, _) => TravelToSelectedDestination();
        _minimapRefresh.Click += async (_, _) => await RefreshMinimapDestinations();
        _minimapAction.Click += async (_, _) => await ExecuteMinimapAction();
        _minimapSurface.SelectedTargetChanged += (_, _) => UpdateMinimapSelection();
        _minimapTravelFilter.CheckedChanged += (_, _) => RefreshMinimapFrame();
        _minimapResourceFilterEnabled.CheckedChanged += (_, _) => RefreshMinimapFrame();
        _minimapPalFilter.CheckedChanged += (_, _) => RefreshMinimapFrame();
        _minimapResourceFilter.SelectedIndexChanged += (_, _) => RefreshMinimapFrame();
        _minimapSearch.TextChanged += (_, _) => RefreshMinimapFrame();
        _minimapResetView.Click += (_, _) => _minimapSurface.ResetView();
        _fastTravelSelector.SelectedIndexChanged += (_, _) => UpdateTreeControls();
        _reviveDownedPalsButton.Click += (_, _) => ReviveDownedPals();
        _recoverPlayerNeedsButton.Click += (_, _) => RecoverPlayerNeeds();
        _timer.Tick += (_, _) =>
        {
            var (playerRate, teamRate) = GetExperienceRates();
            _session.Update(_staminaSwitch.Checked, _invulnerabilitySwitch.Checked,
                _speedSwitch.Checked, (float)_speedInput.Value, _hungerSwitch.Checked,
                _buildMaterialsSwitch.Checked, 0, 0, _captureSwitch.Checked,
                _instantBuildSwitch.Checked, _freeCraftSwitch.Checked, _instantCraftSwitch.Checked,
                _revealMapSwitch.Checked, _locateChestsSwitch.Checked, _ignoreChestKeysSwitch.Checked, _palCareSwitch.Checked,
                playerRate, teamRate,
                _jumpSwitch.Checked ? (float)_jumpInput.Value : 1f,
                _noWeightLimitSwitch.Checked, _locateResourcesSwitch.Checked, _palEspSwitch.Checked,
                _luckyPalEspSwitch.Checked, _alphaPalEspSwitch.Checked,
                _resourceEspFilter.SelectedItem as string ?? ResourceEspCatalog.All,
                IsMapPageActive && _minimapResourceFilterEnabled.Checked,
                _minimapResourceFilter.SelectedItem as string ?? ResourceEspCatalog.All,
                IsMapPageActive && _minimapPalFilter.Checked,
                ignoreBuildOverlap: _ignoreBuildOverlapSwitch.Checked);
            RefreshMinimapFrame(force: false);
            RefreshState();
        };
        _overlayTimer.Tick += (_, _) => _chestOverlay.UpdateFrame(_session);
        foreach (var overlaySwitch in new[] { _locateChestsSwitch, _locateResourcesSwitch, _palEspSwitch, _luckyPalEspSwitch, _alphaPalEspSwitch })
            overlaySwitch.ValueChanged += (_, _) => UpdateOverlayState();
        FormClosing += (_, e) =>
        {
            if (!_travelBusy) return;
            e.Cancel = true;
            _closeAfterTravel = true;
        };
        Disposed += (_, _) =>
        {
            _boxKeys.Dispose();
            _overlayTimer.Dispose();
            _timer.Dispose();
            _chestOverlay.Dispose();
            _session.Dispose();
        };
        RefreshState();
        MountPresentation(sidebar, connection, content);
        _timer.Start();
    }

    partial void MountPresentation(Control sidebar, Control connection, Panel content);
    partial void PresentPage(int pageIndex);

#if !PAL_WPF
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        try
        {
            var useDarkMode = 1;
            DwmSetWindowAttribute(Handle, 20, ref useDarkMode, sizeof(int));
        }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }
#endif

    private Control BuildOverviewPage()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(BuildHeader(), 0, 0);
        layout.Controls.Add(BuildFeatureGrid(), 0, 1);
        return layout;
    }

    private Control BuildSidebar()
    {
        var rail = new Panel { Width = 240, BackColor = Sidebar };
        var brandHeader = new Panel { Dock = DockStyle.Top, Height = 94, BackColor = Sidebar };
        var logo = new RoundedPanel { Bounds = new Rectangle(20, 24, 48, 48), FillColor = AccentSoft, Radius = 11 };
        var logoText = MakeLabel("P", 23, FontStyle.Bold | FontStyle.Italic, Accent);
        logoText.Dock = DockStyle.Fill;
        logoText.TextAlign = ContentAlignment.MiddleCenter;
        logo.Controls.Add(logoText);
        brandHeader.Controls.Add(logo);

        var brand = MakeLabel("PalTrainer", 13F, FontStyle.Bold, TextMain);
        brand.SetBounds(80, 20, 150, 28);
        brandHeader.Controls.Add(brand);
        var edition = MakeLabel("PALWORLD  ·  STEAM 27405241", 7F, FontStyle.Regular, TextMuted);
        edition.SetBounds(80, 49, 158, 18);
        brandHeader.Controls.Add(edition);
        AddSeparator(brandHeader, 85);

        var navigation = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Sidebar };
        AddNavigationHeading("SESSÃO", 5);
        _overviewNavigation = CreateNavigationItem("Visão geral", 28, 0, NavigationGlyph.Overview);
        _inventoryNavigation = CreateNavigationItem("Inventário", 72, 6, NavigationGlyph.Inventory);
        _fastTravelNavigation = CreateNavigationItem("Árvore do Mundo", 116, 2, NavigationGlyph.Travel);
        _experienceMultiplierNavigation = CreateNavigationItem("Multiplicador de EXP", 160, 3, NavigationGlyph.Experience);
        _minimapNavigation = CreateNavigationItem("Minimapa", 204, 8, NavigationGlyph.Minimap);
        navigation.Controls.AddRange([_overviewNavigation, _inventoryNavigation,
            _fastTravelNavigation, _experienceMultiplierNavigation, _minimapNavigation]);

        AddNavigationHeading("EQUIPE", 260);
        _workNavigation = CreateNavigationItem("Aptidões dos Pals", 284, 1, NavigationGlyph.Aptitudes);
        _palAttributeNavigation = CreateNavigationItem("Atributos dos Pals", 328, 4, NavigationGlyph.Attributes);
        _palPassivesNavigation = CreateNavigationItem("Passivas dos Pals", 372, 5, NavigationGlyph.Passives);
        _palActiveSkillsNavigation = CreateNavigationItem("Perfis de ataques", 416, 7, NavigationGlyph.ActiveSkills);
        navigation.Controls.AddRange([_workNavigation, _palAttributeNavigation, _palPassivesNavigation, _palActiveSkillsNavigation]);
        _boxNavigation = CreateNavigationItem("Palbox Manager", 460, 9, NavigationGlyph.Inventory);
        navigation.Controls.Add(_boxNavigation);
        AddNavigationHeading("APLICATIVO", 516);
        _updatesNavigation = CreateNavigationItem("Atualizações", 540, 10, NavigationGlyph.Updates);
        _securityNavigation = CreateNavigationItem("Segurança", 584, 11, NavigationGlyph.Security);
        navigation.Controls.AddRange([_updatesNavigation, _securityNavigation]);
        foreach (var item in navigation.Controls.OfType<PremiumButton>()) item.Width = 202;

        var version = MakeLabel($"v{Installed}  ·  Atualizações", 9, FontStyle.Regular, TextMuted);
        _releaseShortcut = version;
        version.Cursor = Cursors.Hand;
        version.AccessibleName = "Abrir central de atualizações";
        version.Click += (_, _) => ShowPage(10);
        version.Dock = DockStyle.Bottom;
        version.Height = 26;
        version.Padding = new Padding(20, 0, 0, 0);
        version.TextAlign = ContentAlignment.MiddleLeft;
        rail.Controls.Add(navigation);
        rail.Controls.Add(version);
        rail.Controls.Add(brandHeader);
        return rail;

        void AddNavigationHeading(string text, int top)
        {
            var heading = MakeLabel(text, 8, FontStyle.Bold, TextMuted);
            heading.SetBounds(22, top, 180, 19);
            navigation.Controls.Add(heading);
        }
    }

#if PAL_WPF
    private bool IsMapPageActive => _pageIndex == 8;
#else
    private bool IsMapPageActive => _minimapPage?.Visible == true;
#endif

    private void ShowPage(int pageIndex)
    {
        if (_overviewPage is null || _workEditorPage is null || _fastTravelPage is null || _experienceMultiplierPage is null || _palAttributesPage is null || _palPassivesPage is null || _palActiveSkillsPage is null || _inventoryPage is null || _minimapPage is null) return;
#if !PAL_WPF
        _overviewPage.Visible = pageIndex == 0;
        _workEditorPage.Visible = pageIndex == 1;
        _fastTravelPage.Visible = pageIndex == 2;
        _experienceMultiplierPage.Visible = pageIndex == 3;
        _palAttributesPage.Visible = pageIndex == 4;
        _palPassivesPage.Visible = pageIndex == 5;
        _inventoryPage.Visible = pageIndex == 6;
        _palActiveSkillsPage.Visible = pageIndex == 7;
        _minimapPage.Visible = pageIndex == 8;
        _boxPage!.Visible = pageIndex == 9;
        _updatesPage.Visible = pageIndex == 10;
        _securityPage.Visible = pageIndex == 11;
        (pageIndex switch { 1 => _workEditorPage, 2 => _fastTravelPage, 3 => _experienceMultiplierPage, 4 => _palAttributesPage, 5 => _palPassivesPage, 6 => _inventoryPage, 7 => _palActiveSkillsPage, 8 => _minimapPage, 9 => _boxPage, 10 => _updatesPage, 11 => _securityPage, _ => _overviewPage }).BringToFront();
        SetNavigationSelected(_overviewNavigation, pageIndex == 0);
        SetNavigationSelected(_workNavigation, pageIndex == 1);
        SetNavigationSelected(_fastTravelNavigation, pageIndex == 2);
        SetNavigationSelected(_experienceMultiplierNavigation, pageIndex == 3);
        SetNavigationSelected(_palAttributeNavigation, pageIndex == 4);
        SetNavigationSelected(_palPassivesNavigation, pageIndex == 5);
        SetNavigationSelected(_inventoryNavigation, pageIndex == 6);
        SetNavigationSelected(_palActiveSkillsNavigation, pageIndex == 7);
        SetNavigationSelected(_minimapNavigation, pageIndex == 8);
        SetNavigationSelected(_boxNavigation, pageIndex == 9);
        SetNavigationSelected(_updatesNavigation, pageIndex == 10);
        SetNavigationSelected(_securityNavigation, pageIndex == 11);
        if (pageIndex is 10 or 11)
        {
            var active = pageIndex == 10 ? _updatesNavigation : _securityNavigation;
            if (active.Parent is ScrollableControl nav) nav.ScrollControlIntoView(active);
        }
#endif
        PresentPage(pageIndex);
        if (pageIndex == 11 && _trustResult == null) InspectComponent();
        if (pageIndex == 7 && _session.IsAttached && _session.RegistryAvailable && _activeSkillPalSelector.Items.Count == 0)
            RefreshActiveSkillPals();
        if (pageIndex == 8)
        {
            _ = _minimapSurface.LoadMapAsync();
            _ = LoadMinimapCatalogAsync();
            RefreshMinimapFrame();
        }
    }

    private string DescribeRate(float value, bool individual)
    {
        if (!individual && !_experienceMultiplierSwitch.Checked) return "1× (padrão)";
        var rate = float.IsPositiveInfinity(value) ? "máximo" : $"{value:N2}×";
        return individual ? $"{rate} (individual)" : $"{rate} (geral)";
    }

    private void ReviveDownedPals()
    {
        if (_travelBusy || !_session.IsAttached || !_session.HasPlayer || !_reviveDownedPalsButton.Enabled)
            return;

        _reviveDownedPalsButton.Enabled = false;
        _palReviveStatus.Visible = true;
        _palReviveStatus.Text = "Verificando os Pals da equipe…";
        _palReviveStatus.ForeColor = TextMuted;
        _timer.Stop();
        try
        {
            var succeeded = _session.ReviveDownedPals();
            _palReviveStatus.Text = _session.PalReviveStatus;
            _palReviveStatus.ForeColor = succeeded ? Success : Warning;
        }
        catch (Exception ex)
        {
            _palReviveStatus.Text = $"Falha ao reviver os Pals: {ex.Message}";
            _palReviveStatus.ForeColor = Warning;
        }
        finally
        {
            _timer.Start();
            RefreshState();
        }
    }

    private void RecoverPlayerNeeds()
    {
        if (_travelBusy || !_session.IsAttached || !_session.HasPlayer || !_recoverPlayerNeedsButton.Enabled)
            return;

        _recoverPlayerNeedsButton.Enabled = false;
        _timer.Stop();
        try
        {
            var succeeded = _session.RecoverPlayerNeeds();
            _playerNeedsStatus.Text = _session.PlayerNeedsStatus;
            _playerNeedsStatus.ForeColor = succeeded ? Success : Warning;
        }
        catch (Exception ex)
        {
            _playerNeedsStatus.Text = $"Falha ao recuperar vida e fome: {ex.Message}";
            _playerNeedsStatus.ForeColor = Warning;
        }
        finally
        {
            _timer.Start();
            RefreshState();
        }
    }

    private static void SetNavigationSelected(PremiumButton? item, bool selected)
    {
        if (item is null) return;
        item.BackColor = selected ? AccentSoft : Sidebar;
        item.ForeColor = selected ? DarkAmber.Highlight : TextMain;
        item.HoverColor = selected ? AccentSoft : CardRaised;
        item.BorderWidth = 0;
        item.BorderColor = selected ? AccentSoft : Sidebar;
        item.AccentIndicator = selected;
    }

    private Control BuildHeader()
    {
        var panel = PageHeading("SESSÃO", "Visão geral", "Ajuste os recursos do personagem, da equipe e do mundo.", 180);
        var status = new RoundedPanel { Size = new Size(168, 40), FillColor = Card, Radius = 20, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        status.Location = new Point(panel.ClientSize.Width - status.Width, 22);
        panel.SizeChanged += (_, _) => status.Left = Math.Max(0, panel.ClientSize.Width - status.Width);
        var dot = new RoundedPanel { Bounds = new Rectangle(15, 15, 9, 9), FillColor = TextMuted, Radius = 5 };
        status.Controls.Add(dot);
        _statusPill.Text = "DESCONECTADO";
        _statusPill.Font = new Font("Segoe UI", 7.5F, FontStyle.Bold);
        _statusPill.ForeColor = TextMuted;
        _statusPill.SetBounds(34, 9, 124, 22);
        _statusPill.TextAlign = ContentAlignment.MiddleLeft;
        status.Controls.Add(_statusPill);
        status.Tag = dot;
        panel.Controls.Add(status);
        return panel;
    }

    private Control BuildConnectionCard()
    {
        var card = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 12, Margin = new Padding(0, 0, 0, 12) };
        var glow = new RoundedPanel { Bounds = new Rectangle(16, 15, 48, 48), FillColor = AccentSoft, Radius = 11 };
        var glyph = MakeLabel("PW", 10, FontStyle.Bold, Accent);
        glyph.Dock = DockStyle.Fill;
        glyph.TextAlign = ContentAlignment.MiddleCenter;
        glow.Controls.Add(glyph);
        card.Controls.Add(glow);

        _connectionTitle.Text = "Palworld não conectado";
        _connectionTitle.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        _connectionTitle.ForeColor = TextMain;
        _connectionTitle.SetBounds(76, 7, 430, 23);
        _connectionTitle.AutoEllipsis = true;
        card.Controls.Add(_connectionTitle);
        _connectionDetails.Text = "Abra o jogo e conecte em uma sessão solo.";
        _connectionDetails.Font = new Font("Segoe UI", 9F);
        _connectionDetails.ForeColor = TextMuted;
        _connectionDetails.SetBounds(76, 31, 530, 20);
        _connectionDetails.AutoEllipsis = true;
        card.Controls.Add(_connectionDetails);
        _footerStatus.Font = new Font("Segoe UI", 8.5F);
        _footerStatus.ForeColor = TextMuted;
        _footerStatus.SetBounds(76, 52, 530, 22);
        _footerStatus.AutoEllipsis = true;
        card.Controls.Add(_footerStatus);

        _connectButton.Text = "Conectar ao jogo";
        _connectButton.Size = new Size(194, 44);
        _connectButton.Location = new Point(card.ClientSize.Width - 218, 18);
        _connectButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _connectButton.BackColor = Accent;
        _connectButton.ForeColor = Background;
        _connectButton.Font = new Font("Segoe UI", 9.2F, FontStyle.Bold);
        _connectButton.Cursor = Cursors.Hand;
        card.Controls.Add(_connectButton);
        var modules = new PremiumButton { Text = "Módulos", Size = new Size(104, 44),
            Location = new Point(_connectButton.Left - 114, 18), Anchor = AnchorStyles.Top | AnchorStyles.Right };
        StyleSecondaryButton(modules);
        modules.Click += (_, _) => ShowModules();
        card.Controls.Add(modules);
        card.SizeChanged += (_, _) =>
        {
            _footerStatus.Width = _connectionDetails.Width = _connectionTitle.Width =
                Math.Max(0, modules.Left - _footerStatus.Left - 10);
        };
        return card;
    }


    private const int FeatureRowPitch = FeatureSwitch.CompactHeight + 1;

    private Control BuildFeatureGrid()
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = Background, AutoScroll = true, Margin = Padding.Empty, Padding = Padding.Empty };
        var cards = new Control[]
        {
            BuildCharacterCard(),
            BuildBaseCard(),
            BuildWorldCard(),
            BuildWorldTimeCard(),
            BuildTeamCard(),
            BuildTechnologyCard(),
            BuildWildPalCard()
        };
        var grid = new Panel { Dock = DockStyle.Top, BackColor = Background };
        host.Controls.Add(grid);
        grid.Controls.AddRange(cards);
        var search = new TextBox { Dock = DockStyle.Top, PlaceholderText = "Buscar recurso…", AccessibleName = "Buscar recurso", BackColor = CardRaised, ForeColor = TextMain, BorderStyle = BorderStyle.FixedSingle };
        var empty = MakeLabel("Nenhum recurso encontrado", 10, FontStyle.Regular, TextMuted);
        empty.Dock = DockStyle.Top;
        var wrapper = new Panel { Dock = DockStyle.Fill, BackColor = Background };
        wrapper.Controls.Add(host);
        var bar = new Panel { Dock = DockStyle.Top, Height = search.PreferredHeight + 10 };
        var clear = new Button { Text = "×", AccessibleName = "Limpar busca", Dock = DockStyle.Right, Width = 34,
            FlatStyle = FlatStyle.Flat, ForeColor = TextMain, BackColor = CardRaised, Visible = false };
        clear.Click += (_, _) => { search.Clear(); search.Focus(); };
        search.Dock = DockStyle.Fill;
        bar.Controls.Add(search);
        bar.Controls.Add(clear);
        wrapper.Controls.Add(bar);
        host.Controls.Add(empty);
        CaptureOverview(search, cards);
#if !PAL_WPF
        var matches = cards;
        search.TextChanged += (_, _) =>
        {
            var query = SearchTerm(search.Text);
            matches = MatchingCards(cards, query);
            clear.Visible = search.Text.Length > 0;
            foreach (var feature in cards.SelectMany(c => c.Controls.OfType<FeatureSwitch>()))
                feature.Highlight(query);
            foreach (var card in cards) card.Visible = matches.Contains(card);
            host.AutoScrollPosition = Point.Empty;
            empty.Visible = matches.Length == 0;
            Arrange(null, EventArgs.Empty);
        };
        empty.Visible = false;
        void Arrange(object? sender, EventArgs args)
        {
            int gap = host.LogicalToDeviceUnits(12);
            int minWidth = host.LogicalToDeviceUnits(330);
            int columns = Math.Clamp((grid.ClientSize.Width + gap) / (minWidth + gap), 1, 2);
            int cardWidth = Math.Max(1, (grid.ClientSize.Width - (columns - 1) * gap) / columns);
            var bottoms = new int[columns];
            for (int index = 0; index < matches.Length; index++)
            {
                var card = matches[index];
                // Keep filtered results in their usual order. In the full grid the generator
                // follows Progression, balancing the taller Character column.
                int column = columns == 2 && matches.Length == cards.Length && card == _wildGenerate.Parent
                    ? 1 : index % columns;
                card.Width = cardWidth;
                if (card == cards[1])
                {
                    int top = card.LogicalToDeviceUnits(66);
                    foreach (var option in card.Controls.OfType<FeatureSwitch>())
                    {
                        option.Top = top;
                        option.Height = option.RequiredHeight();
                        top = option.Bottom + card.LogicalToDeviceUnits(1);
                    }
                }
                int height = card.Controls.Cast<Control>().Max(c => c.Bottom) + card.LogicalToDeviceUnits(16);
                card.SetBounds(column * (cardWidth + gap), bottoms[column], cardWidth, height);
                bottoms[column] += height + gap;
            }
            grid.Height = Math.Max(0, bottoms.Max() - gap);
        }
        foreach (var option in cards[1].Controls.OfType<FeatureSwitch>())
            option.DetailChanged += Arrange;
        grid.SizeChanged += Arrange;
        host.HandleCreated += Arrange;
#endif
        return wrapper;
    }

    private static string SearchTerm(string text)
    {
        var term = text.Trim();
        return term.Equals("fôlego", StringComparison.OrdinalIgnoreCase) || term.Equals("folego", StringComparison.OrdinalIgnoreCase)
            ? "stamina" : term;
    }

    private Control[] MatchingCards(Control[] cards, string query)
    {
        if (query.Length == 0) return cards;
        bool Match(string? value) => System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(value ?? "", query,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
        IEnumerable<Control> Fields(Control card) => card == _wildGenerate.Parent
            ? Descendants(card) : card.Controls.Cast<Control>();
        return cards.Where(card => Fields(card).Any(c =>
            Match(c.Text) || Match(c.AccessibleName) || Match(c.AccessibleDescription))).ToArray();
    }

    partial void CaptureOverview(TextBox search, Control[] cards);

    private Control BuildCharacterCard()
    {
        var card = CreateCategoryCard("Personagem", "Proteção, energia e movimento", "01");
        var features = new[] { _staminaSwitch, _invulnerabilitySwitch, _hungerSwitch, _speedSwitch, _jumpSwitch, _noWeightLimitSwitch };
        for (var i = 0; i < features.Length; i++)
        {
            features[i].ShowDescription = false;
            features[i].SetBounds(18, 66 + i * FeatureRowPitch, 340, FeatureSwitch.CompactHeight);
            card.Controls.Add(features[i]);
        }

        _recoverPlayerNeedsButton.Text = "Recuperar vida e fome";
        _recoverPlayerNeedsButton.SetBounds(18, 66 + features.Length * FeatureRowPitch + 6, 340, 32);
        _recoverPlayerNeedsButton.Enabled = false;
        StyleSecondaryButton(_recoverPlayerNeedsButton);
        card.Controls.Add(_recoverPlayerNeedsButton);

        _playerNeedsStatus.Text = "Disponível para o personagem em mundo solo.";
        _playerNeedsStatus.Font = new Font("Segoe UI", 8F);
        _playerNeedsStatus.ForeColor = TextMuted;
        _playerNeedsStatus.AutoEllipsis = true;
        _playerNeedsStatus.SetBounds(18, _recoverPlayerNeedsButton.Bottom + 4, 380, 20);
        card.SizeChanged += (_, _) => _playerNeedsStatus.Width = Math.Max(180, card.ClientSize.Width - 36);
        card.Controls.Add(_playerNeedsStatus);

        var speedLabel = MakeLabel("Velocidade (×)", 8F, FontStyle.Bold, TextMuted);
        var jumpLabel = MakeLabel("Altura do pulo (×)", 8F, FontStyle.Bold, TextMuted);
        card.Controls.AddRange([speedLabel, jumpLabel, _speedInput, _jumpInput]);
        card.SizeChanged += (_, _) => Arrange();
        Arrange();
        AddNoClipControls(card);
        return card;

        void Arrange()
        {
            int D(int value) => card.LogicalToDeviceUnits(value);
            var width = Math.Max(1, card.ClientSize.Width - 2 * D(18));
            foreach (var feature in features)
                feature.Width = width;

            var column = Math.Max(1, (width - D(12)) / 2);
            var right = D(18) + D(12) + column;
            _recoverPlayerNeedsButton.Width = width;
            speedLabel.SetBounds(D(18), _playerNeedsStatus.Bottom + D(4), column, D(18));
            jumpLabel.SetBounds(right, speedLabel.Top, column, speedLabel.Height);
            _speedInput.SetBounds(D(18), speedLabel.Bottom, column, D(32));
            _jumpInput.SetBounds(right, jumpLabel.Bottom, column, D(32));
        }
    }

    private Control BuildBaseCard()
    {
        var card = CreateCategoryCard("Construção e fabricação", "Ajustes rápidos para sua base", "02");
        var features = new[] { _buildMaterialsSwitch, _instantBuildSwitch, _freeCraftSwitch, _instantCraftSwitch, _ignoreBuildOverlapSwitch };
        for (var i = 0; i < features.Length; i++)
        {
            features[i].ShowDescription = false;
            features[i].SetBounds(18, 66 + i * FeatureRowPitch, 360, FeatureSwitch.CompactHeight);
            card.Controls.Add(features[i]);
        }
        card.SizeChanged += (_, _) => { foreach (var feature in features) feature.Width = Math.Max(200, card.ClientSize.Width - 36); };
        return card;
    }

    private Control BuildWorldCard()
    {
        var card = CreateCategoryCard("Mundo", "Exploração e baús do mundo aberto", "03");
        var features = new[] { _revealMapSwitch, _locateChestsSwitch, _ignoreChestKeysSwitch,
            _locateResourcesSwitch, _palEspSwitch, _luckyPalEspSwitch, _alphaPalEspSwitch };
        for (var i = 0; i < features.Length; i++)
        {
            features[i].ShowDescription = false;
            var top = 66 + i * FeatureRowPitch + (i < 4 ? 0 : 48);
            features[i].SetBounds(18, top, 360, FeatureSwitch.CompactHeight);
            card.Controls.Add(features[i]);
        }
        var resourceFilterPanel = new RoundedPanel
        {
            Bounds = new Rectangle(18, 66 + 4 * FeatureRowPitch + 6, 360, 36),
            FillColor = CardRaised,
            Radius = 8
        };
        var resourceFilterLabel = MakeLabel("RECURSO", 8F, FontStyle.Bold, TextMuted);
        resourceFilterLabel.SetBounds(12, 0, 74, 36);
        resourceFilterLabel.TextAlign = ContentAlignment.MiddleLeft;
        resourceFilterPanel.Controls.Add(resourceFilterLabel);
        _resourceEspFilter.FlatStyle = FlatStyle.Flat;
        _resourceEspFilter.BackColor = DarkAmber.Raised;
        _resourceEspFilter.ForeColor = TextMain;
        _resourceEspFilter.Font = new Font("Segoe UI", 8.5F);
        _resourceEspFilter.Items.AddRange(ResourceEspCatalog.Options.Cast<object>().ToArray());
        _resourceEspFilter.SelectedItem = ResourceEspCatalog.All;
        _resourceEspFilter.SetBounds(88, 2, 260, 32);
        resourceFilterPanel.Controls.Add(_resourceEspFilter);
        card.Controls.Add(resourceFilterPanel);
        SetTabSequence(_revealMapSwitch, _locateChestsSwitch, _ignoreChestKeysSwitch, _locateResourcesSwitch,
            resourceFilterPanel, _palEspSwitch, _luckyPalEspSwitch, _alphaPalEspSwitch);
        card.SizeChanged += (_, _) =>
        {
            var width = Math.Max(200, card.ClientSize.Width - 36);
            foreach (var feature in features)
                feature.Width = width;
            resourceFilterPanel.Width = width;
            _resourceEspFilter.Width = Math.Max(120, width - _resourceEspFilter.Left - 12);
        };
        _mapStatus.Font = new Font("Segoe UI", 8F);
        _mapStatus.ForeColor = TextMuted;
        _mapStatus.AutoEllipsis = true;
        _mapStatus.SetBounds(18, features[^1].Bottom + 4, 380, 28);
        card.SizeChanged += (_, _) => _mapStatus.Width = Math.Max(180, card.ClientSize.Width - 36);
        card.Controls.Add(_mapStatus);
        return card;
    }

    private Control BuildTeamCard()
    {
        var card = CreateCategoryCard("Equipe", "Cuidados e aptidões dos seus Pals", "04");
        _palCareSwitch.SetBounds(18, 68, 360, 44);
        card.SizeChanged += (_, _) => _palCareSwitch.Width = Math.Max(200, card.ClientSize.Width - 36);
        card.Controls.Add(_palCareSwitch);
        _captureSwitch.ShowDescription = false;
        _captureSwitch.SetBounds(18, 118, 360, 39);
        card.SizeChanged += (_, _) => _captureSwitch.Width = Math.Max(200, card.ClientSize.Width - 36);
        card.Controls.Add(_captureSwitch);
        _captureStatus.Font = new Font("Segoe UI", 8F);
        _captureStatus.ForeColor = TextMuted;
        _captureStatus.AutoEllipsis = true;
        _captureStatus.SetBounds(18, 158, 380, 18);
        card.SizeChanged += (_, _) => _captureStatus.Width = Math.Max(180, card.ClientSize.Width - 36);
        card.Controls.Add(_captureStatus);

        var divider = new Panel { Bounds = new Rectangle(18, 183, 380, 1), BackColor = Border };
        card.SizeChanged += (_, _) => divider.Width = Math.Max(180, card.ClientSize.Width - 36);
        card.Controls.Add(divider);

        _reviveDownedPalsButton.Text = "Reviver Pals caídos";
        _reviveDownedPalsButton.SetBounds(18, 195, 360, 36);
        _reviveDownedPalsButton.Enabled = false;
        StylePrimaryButton(_reviveDownedPalsButton);
        card.SizeChanged += (_, _) => _reviveDownedPalsButton.Width = Math.Max(200, card.ClientSize.Width - 36);
        card.Controls.Add(_reviveDownedPalsButton);

        _palReviveStatus.Font = new Font("Segoe UI", 8F);
        _palReviveStatus.ForeColor = TextMuted;
        _palReviveStatus.AutoEllipsis = true;
        _palReviveStatus.SetBounds(18, 233, 380, 18);
        _palReviveStatus.Visible = false;
        card.SizeChanged += (_, _) => _palReviveStatus.Width = Math.Max(180, card.ClientSize.Width - 36);
        card.Controls.Add(_palReviveStatus);
        var openEditor = new PremiumButton { Text = "Abrir editor de aptidões", Size = new Size(360, 34), Location = new Point(18, 256) };
        StyleSecondaryButton(openEditor);
        card.SizeChanged += (_, _) => openEditor.Width = Math.Max(200, card.ClientSize.Width - 36);
        openEditor.Click += (_, _) => ShowPage(1);
        card.Controls.Add(openEditor);
        return card;
    }

    private Control BuildTechnologyCard()
    {
        var card = CreateCategoryCard("Progressão", "Pontos de tecnologia do personagem local", "05");
        var regularTitle = MakeLabel("PONTOS DE TECNOLOGIA", 7.5F, FontStyle.Bold, TextMuted);
        regularTitle.SetBounds(18, 70, 280, 17);
        card.Controls.Add(regularTitle);
        _technologyPointsCurrent.Text = "Atual: —";
        _technologyPointsCurrent.Font = new Font("Segoe UI", 8.5F);
        _technologyPointsCurrent.ForeColor = TextMuted;
        _technologyPointsCurrent.SetBounds(18, 91, 280, 19);
        card.Controls.Add(_technologyPointsCurrent);
        card.SizeChanged += (_, _) =>
        {
            var textWidth = Math.Max(100, card.ClientSize.Width - 150);
            regularTitle.Width = textWidth;
            _technologyPointsCurrent.Width = textWidth;
        };
        _technologyPointsInput.SetBounds(0, 77, 112, 34);
        _technologyPointsInput.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        card.SizeChanged += (_, _) => _technologyPointsInput.Left = Math.Max(0, card.ClientSize.Width - 130);
        card.Controls.Add(_technologyPointsInput);

        var ancientTitle = MakeLabel("PONTOS DE TECNOLOGIA ANTIGA", 7.5F, FontStyle.Bold, TextMuted);
        ancientTitle.SetBounds(18, 124, 300, 17);
        card.Controls.Add(ancientTitle);
        _ancientTechnologyPointsCurrent.Text = "Atual: —";
        _ancientTechnologyPointsCurrent.Font = new Font("Segoe UI", 8.5F);
        _ancientTechnologyPointsCurrent.ForeColor = TextMuted;
        _ancientTechnologyPointsCurrent.SetBounds(18, 145, 280, 19);
        card.Controls.Add(_ancientTechnologyPointsCurrent);
        card.SizeChanged += (_, _) =>
        {
            var textWidth = Math.Max(100, card.ClientSize.Width - 150);
            ancientTitle.Width = textWidth;
            _ancientTechnologyPointsCurrent.Width = textWidth;
        };
        _ancientTechnologyPointsInput.SetBounds(0, 131, 112, 34);
        _ancientTechnologyPointsInput.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        card.SizeChanged += (_, _) => _ancientTechnologyPointsInput.Left = Math.Max(0, card.ClientSize.Width - 130);
        card.Controls.Add(_ancientTechnologyPointsInput);

        _technologyPointsStatus.Text = "Leia os saldos antes de definir os novos valores.";
        _technologyPointsStatus.Font = new Font("Segoe UI", 8F);
        _technologyPointsStatus.ForeColor = TextMuted;
        _technologyPointsStatus.AutoEllipsis = true;
        _technologyPointsStatus.SetBounds(18, 176, 380, 32);
        card.SizeChanged += (_, _) => _technologyPointsStatus.Width = Math.Max(180, card.ClientSize.Width - 36);
        card.Controls.Add(_technologyPointsStatus);

        _readTechnologyPointsButton.Text = "Ler saldos";
        _readTechnologyPointsButton.SetBounds(18, 225, 110, 34);
        StyleSecondaryButton(_readTechnologyPointsButton);
        card.Controls.Add(_readTechnologyPointsButton);
        _applyTechnologyPointsButton.Text = "Aplicar saldos";
        _applyTechnologyPointsButton.SetBounds(0, 225, 128, 34);
        _applyTechnologyPointsButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        StylePrimaryButton(_applyTechnologyPointsButton);
        card.SizeChanged += (_, _) => _applyTechnologyPointsButton.Left = Math.Max(142, card.ClientSize.Width - 146);
        card.Controls.Add(_applyTechnologyPointsButton);
        return card;
    }

    private void ReadTechnologyPoints()
    {
        if (!_session.TryReadTechnologyPoints(out var regular, out var ancient))
        {
            _technologyPointsLoaded = false;
            _technologyPointsStatus.Text = _session.TechnologyPointsStatus;
            _technologyPointsStatus.ForeColor = Warning;
            _technologyPointsInput.Enabled = false;
            _ancientTechnologyPointsInput.Enabled = false;
            _applyTechnologyPointsButton.Enabled = false;
            return;
        }

        _technologyPointsInput.Value = regular;
        _ancientTechnologyPointsInput.Value = ancient;
        _technologyPointsCurrent.Text = $"Atual: {regular:N0}";
        _ancientTechnologyPointsCurrent.Text = $"Atual: {ancient:N0}";
        _technologyPointsLoaded = true;
        _technologyPointsInput.Enabled = true;
        _ancientTechnologyPointsInput.Enabled = true;
        _applyTechnologyPointsButton.Enabled = true;
        _technologyPointsStatus.Text = _session.TechnologyPointsStatus;
        _technologyPointsStatus.ForeColor = Success;
    }

    private void ApplyTechnologyPoints()
    {
        if (!_technologyPointsLoaded)
        {
            _technologyPointsStatus.Text = "Leia os saldos atuais antes de aplicar.";
            _technologyPointsStatus.ForeColor = Warning;
            return;
        }

        var regular = decimal.ToInt32(_technologyPointsInput.Value);
        var ancient = decimal.ToInt32(_ancientTechnologyPointsInput.Value);
        if (!_session.ApplyTechnologyPoints(regular, ancient))
        {
            _technologyPointsStatus.Text = _session.TechnologyPointsStatus;
            _technologyPointsStatus.ForeColor = Warning;
            return;
        }

        _technologyPointsCurrent.Text = $"Atual: {regular:N0}";
        _ancientTechnologyPointsCurrent.Text = $"Atual: {ancient:N0}";
        _technologyPointsStatus.Text = _session.TechnologyPointsStatus;
        _technologyPointsStatus.ForeColor = Success;
    }
    private RoundedPanel NewCard() => new()
    {
        Dock = DockStyle.Fill,
        FillColor = Card,
        Radius = 11,
        Margin = Padding.Empty
    };

    private RoundedPanel BuildIcon(string glyph)
    {
        var icon = new RoundedPanel { FillColor = Card, Radius = 10 };
        if (glyph == "wild-pal")
        {
            icon.Paint += (_, e) => DrawWildIcon(e.Graphics, icon.ClientRectangle, icon.DeviceDpi, Accent, WildIcon.Paw);
            return icon;
        }
        var symbol = glyph switch { "01" => "\uE77B", "02" => "⚒", "03" => "\uE774", "04" => "🐾", "05" => "\uE713", "06" => "\uE706", _ => glyph };
        var text = new Label { Text = symbol, Font = new Font(glyph is "02" or "04" ? "Segoe UI Symbol" : "Segoe MDL2 Assets", 16F), ForeColor = Accent, BackColor = Color.Transparent };
        text.Dock = DockStyle.Fill;
        text.TextAlign = ContentAlignment.MiddleCenter;
        icon.Controls.Add(text);
        return icon;
    }

    private void AddSeparator(Control parent, int top)
    {
        parent.Controls.Add(new Panel { Bounds = new Rectangle(18, top, 196, 1), BackColor = Border });
    }
    private void ConnectButton_Click(object? sender, EventArgs e)
    {
        if (_travelBusy) return;
        if (_session.IsAttached)
        {
            _connectionFailed = false;
            _session.Detach();
            _staminaSwitch.Checked = false;
            _invulnerabilitySwitch.Checked = false;
            _speedSwitch.Checked = false;
            _jumpSwitch.Checked = false;
            _hungerSwitch.Checked = false;
            _palCareSwitch.Checked = false;
            _buildMaterialsSwitch.Checked = false;
        }
        else
        {
            _connectionFailed = !_session.Attach();
        }

        _palReviveStatus.Text = string.Empty;
        _palReviveStatus.Visible = false;
        _palReviveStatus.ForeColor = TextMuted;
        RefreshState();
    }


    private void RefreshBuildControls()
    {
        var ready = _session.IsAttached && _session.RegistryAvailable;
        if (!ready)
        {
            _buildMaterialsSwitch.Checked = false;
            _instantBuildSwitch.Checked = false;
        }

        if (!ready || !_session.HasPlayer)
            _ignoreBuildOverlapSwitch.Checked = false;
        _buildMaterialsSwitch.Enabled = ready;
        _instantBuildSwitch.Enabled = _buildMaterialsSwitch.Enabled;
        _ignoreBuildOverlapSwitch.Enabled = ready && _session.HasPlayer;
    }

    private void RefreshState()
    {
        RefreshPalboxState();
        var attached = _session.IsAttached;
        var enabled = attached && _session.HasPlayer;
        if (_connectButton.BorderWidth != (attached ? 1 : 0)) _connectButton.BorderWidth = attached ? 1 : 0;
        if (_connectButton.BorderColor != Border) _connectButton.BorderColor = Border;
        _connectButton.Text = attached ? "Desconectar" : _connectionFailed ? "Tentar novamente" : "Conectar ao jogo";
        _connectButton.BackColor = attached ? CardRaised : Accent;
        _connectButton.ForeColor = attached ? TextMain : Background;
        _connectButton.Enabled = !_travelBusy;
        _staminaSwitch.Enabled = enabled;
        _invulnerabilitySwitch.Enabled = enabled;
        _speedSwitch.Enabled = enabled;
        _jumpSwitch.Enabled = enabled;
        _noWeightLimitSwitch.Enabled = _session.ProfileAvailable && enabled;
        _speedInput.Enabled = enabled;
        _jumpInput.Enabled = enabled;
        _hungerSwitch.Enabled = _session.RegistryAvailable && enabled;
        _recoverPlayerNeedsButton.Enabled = _session.RegistryAvailable && enabled;
        _palCareSwitch.Enabled = _session.RegistryAvailable && enabled;
        _reviveDownedPalsButton.Enabled = _session.RegistryAvailable && enabled;

        if (!attached)
        {
            if (_lastMinimapWorld is > 0 || _minimapDestinations.Length != 0)
            {
                _minimapDestinations = [];
                _minimapSurface.ClearSelection();
                _lastMinimapWorld = null;
                _lastMinimapMarkers = null;
            }
            _staminaSwitch.Checked = false;
            _invulnerabilitySwitch.Checked = false;
            _speedSwitch.Checked = false;
            _jumpSwitch.Checked = false;
            _noWeightLimitSwitch.Checked = false;
            _hungerSwitch.Checked = false;
            _playerNeedsStatus.Text = "Disponível para o personagem em mundo solo.";
            _playerNeedsStatus.ForeColor = TextMuted;
            _palCareSwitch.Checked = false;
            _buildMaterialsSwitch.Checked = false;
        }

        RefreshBuildControls();
        var canEditInventory = _session.RegistryAvailable && enabled;
        _inventoryItemCountInput.Enabled = canEditInventory;
        _addInventoryItemButton.Enabled = _session.RegistryAvailable && enabled && _inventoryItemList.SelectedItem is PalItem;
        if (!canEditInventory)
        {
            _inventoryItemStatus.Text = !attached
                ? "Conecte ao Palworld em mundo solo para editar o inventário."
                : !enabled ? "Aguardando o personagem local carregar." : "Catálogo disponível. A edição requer uma versão compatível do jogo.";
            _inventoryItemStatus.ForeColor = TextMuted;
        }
        else if (!_inventoryEditingAvailable)
        {
            _inventoryItemStatus.Text = "Escolha um item, uma operação e a quantidade.";
            _inventoryItemStatus.ForeColor = TextMuted;
        }
        _inventoryEditingAvailable = canEditInventory;
        _captureSwitch.Enabled = _session.RegistryAvailable && enabled;
        _freeCraftSwitch.Enabled = _session.RegistryAvailable && enabled;
        _instantCraftSwitch.Enabled = _session.RegistryAvailable && enabled;
        _revealMapSwitch.Enabled = _session.RegistryAvailable && enabled;
        _locateChestsSwitch.Enabled = _session.RegistryAvailable && enabled;
        RefreshClock();
        RefreshNoClipControls();
        RefreshWildPal();
        _ignoreChestKeysSwitch.Enabled = _session.RegistryAvailable && enabled;
        _locateResourcesSwitch.Enabled = _session.RegistryAvailable && enabled;
        _resourceEspFilter.Enabled = _session.RegistryAvailable && enabled;
        _palEspSwitch.Enabled = _session.RegistryAvailable && enabled;
        _luckyPalEspSwitch.Enabled = _session.RegistryAvailable && enabled;
        _alphaPalEspSwitch.Enabled = _session.RegistryAvailable && enabled;
        _experienceMultiplierSwitch.Enabled = _session.RegistryAvailable && enabled;
        _playerExperienceSwitch.Enabled = _session.RegistryAvailable && enabled;
        _partyExperienceSwitch.Enabled = _session.RegistryAvailable && enabled;
        _maximumExperience.Enabled = _experienceMultiplierSwitch.Enabled;
        _maximumPlayerExperience.Enabled = _playerExperienceSwitch.Enabled;
        _maximumPartyExperience.Enabled = _partyExperienceSwitch.Enabled;
        _playerExperienceInput.Enabled = _session.RegistryAvailable && attached && !_maximumPlayerExperience.Checked;
        _partyExperienceInput.Enabled = _session.RegistryAvailable && attached && !_maximumPartyExperience.Checked;
        _experienceMultiplierInput.Enabled = _session.RegistryAvailable && attached && !_maximumExperience.Checked;
        if (!enabled && _passivePal.Items.Count > 0)
        {
            _passivePal.Items.Clear();
            ClearPassiveSnapshot();
            _passiveStatus.Text = "Conecte em um mundo solo e atualize a equipe.";
        }
        UpdatePassiveButtons();
        if (!enabled && _activeSkillPalSelector.Items.Count > 0)
        {
            _activeSkillPalSelector.Items.Clear();
            ClearActiveSkillSnapshot();
            _activeSkillStatus.Text = "Conecte em um mundo solo e atualize a equipe.";
        }
        UpdateAttackConnection();
        if (!enabled)
        {
            _captureSwitch.Checked = false;
            _palReviveStatus.Text = string.Empty;
            _palReviveStatus.Visible = false;
            _palCareSwitch.Checked = false;
            _freeCraftSwitch.Checked = false;
            _instantCraftSwitch.Checked = false;
            _revealMapSwitch.Checked = false;
            _locateChestsSwitch.Checked = false;
            _ignoreChestKeysSwitch.Checked = false;
            _locateResourcesSwitch.Checked = false;
            _palEspSwitch.Checked = false;
            _luckyPalEspSwitch.Checked = false;
            _alphaPalEspSwitch.Checked = false;
            _playerExperienceSwitch.Checked = false;
            _partyExperienceSwitch.Checked = false;
            _experienceMultiplierSwitch.Checked = false;
            _maximumExperience.Checked = false;
            _maximumPlayerExperience.Checked = false;
            _maximumPartyExperience.Checked = false;
            if (_fastTravelSelector.Items.Count > 0)
                _fastTravelSelector.Items.Clear();
            _treeLoaded = false;
            _treeTitle.Text = "Destinos internos";
            _fastTravelStatus.Text = "";
            _fastTravelStatus.ForeColor = TextMuted;
        }
        UpdateTreeControls();
        _mapStatus.Text = string.Join("  ·  ", new[] { _session.ChestKeyStatus, _session.ChestLocatorStatus,
            _session.WorldEspStatus, _session.MapRevealStatus }.Where(status => !string.IsNullOrWhiteSpace(status)));
        _captureStatus.Text = _session.CaptureStatus ?? "Disponível em mundo solo";
        _readTechnologyPointsButton.Enabled = _session.ProfileAvailable && enabled;
        var experienceStatus = attached
            ? _session.ExperienceMultiplierStatus
            : "Conecte ao Palworld em mundo solo para ativar.";
        var experienceColor = experienceStatus.StartsWith("Última EXP ajustada", StringComparison.Ordinal)
            ? Success
            : experienceStatus.Contains("não", StringComparison.OrdinalIgnoreCase) ||
              experienceStatus.Contains("somente", StringComparison.OrdinalIgnoreCase)
                ? Warning
                : TextMuted;
        if (_experienceMultiplierStatus.Text != experienceStatus)
            _experienceMultiplierStatus.Text = experienceStatus;
        if (_experienceMultiplierStatus.ForeColor != experienceColor)
            _experienceMultiplierStatus.ForeColor = experienceColor;

        var summary = "Taxas padrão até conectar ao personagem";
        if (enabled)
        {
            var (playerRate, teamRate) = GetExperienceRates();
            summary = $"Personagem {DescribeRate(playerRate, _playerExperienceSwitch.Checked)}   ·   Equipe {DescribeRate(teamRate, _partyExperienceSwitch.Checked)}";
        }
        if (_experienceSummary.Text != summary)
            _experienceSummary.Text = summary;

        if (!enabled)
        {
            _technologyPointsLoaded = false;
            _technologyPointsInput.Enabled = false;
            _ancientTechnologyPointsInput.Enabled = false;
            _applyTechnologyPointsButton.Enabled = false;
            _technologyPointsStatus.Text = attached
                ? "Aguardando o personagem local carregar."
                : "Conecte ao jogo para ler os saldos.";
            _technologyPointsStatus.ForeColor = TextMuted;
        }
        _statusPill.Text = enabled ? "CONECTADO" : attached ? "AGUARDANDO" : "DESCONECTADO";
        _statusPill.ForeColor = enabled ? Success : attached ? Warning : TextMuted;
        if (_statusPill.Parent?.Tag is RoundedPanel dot)
            dot.FillColor = enabled ? Success : attached ? Warning : TextMuted;

        _connectionTitle.Text = enabled ? "●  Personagem conectado" : attached ? "Aguardando personagem" :
            _connectionFailed ? "Falha ao conectar ao Palworld" : "Palworld desconectado";
        _connectionDetails.Text = enabled ? "Prévia solo 27405241. Energia, invulnerabilidade, velocidade, pulo e saciedade." : attached
            ? "Carregue seu personagem em um mundo solo."
            : "Abra um mundo solo no Palworld e clique no botão ao lado.";
        _buildMaterialsSwitch.SetStatus(_session.BuildMaterialsStatus ?? (_buildMaterialsSwitch.Checked ? "Aplicando…" : null));
        _instantBuildSwitch.SetStatus(_session.InstantBuildStatus ?? (_instantBuildSwitch.Checked ? "Aplicando…" : null));
        _ignoreBuildOverlapSwitch.SetStatus(_session.BuildOverlapStatus ??
            (!_ignoreBuildOverlapSwitch.Enabled ? "Conecte o trainer e carregue um mundo solo." :
                _ignoreBuildOverlapSwitch.Checked ? "Aplicando…" : null));
        _freeCraftSwitch.SetStatus(_session.CraftingStatus);
        _instantCraftSwitch.SetStatus(_session.InstantCraftingStatus);
        var notices = new[] { _session.HungerWarning, _session.BuildOverlapStatus, _session.StaminaStatus, _session.WeightLimitStatus, _session.InstantBuildStatus, _session.BuildMaterialsStatus };
        _footerStatus.Text = enabled && notices.Any(x => x is not null)
            ? string.Join("  ", notices.Where(x => x is not null))
            : !enabled && (attached || _connectionFailed || _session.BuildOverlapStatus is not null || _session.ProcessCheckFailed)
                ? _session.Status : string.Empty;
        _footerStatus.ForeColor = _connectionFailed ? Warning : TextMuted;
        if (enabled && _boxNoticeUntil > Environment.TickCount64 && _footerStatus.Text.Length == 0)
            _footerStatus.Text = _boxStatus.Text;

        _refreshPalsButton.Enabled = _session.RegistryAvailable && enabled;
        if (!enabled && (_selectedWorkPal is not null || _palSelector.Items.Count > 0))
        {
            _palSelector.Items.Clear();
            UpdateWorkEditorSelection(null);
            _workEditorStatus.Text = attached
                ? "Aguardando o personagem local carregar. Atualize a equipe quando estiver no mundo."
                : "Conecte ao Palworld em um mundo solo para carregar a equipe.";
        }
        UpdateWorkApplyButton();
        _workEditorStatus.ForeColor = enabled ? TextMuted : Color.FromArgb(255, 197, 112);
        _refreshAttributePalsButton.Enabled = _session.RegistryAvailable && enabled;
        if (!enabled && (_selectedAttributePal is not null || _attributePalSelector.Items.Count > 0))
        {
            _attributePalSelector.Items.Clear();
            SelectAttributePal(null);
            SetPalAttributesStatus(attached
                ? "Aguardando o personagem local carregar. Atualize a equipe quando estiver no mundo."
                : "Conecte ao Palworld em um mundo solo para carregar a equipe.", Warning);
        }
        UpdatePalAttributesApplyButton();
    }

    private void UpdateOverlayState()
    {
        _overlayTimer.Enabled = _locateChestsSwitch.Checked || _locateResourcesSwitch.Checked ||
            _palEspSwitch.Checked || _luckyPalEspSwitch.Checked || _alphaPalEspSwitch.Checked;
        if (!_overlayTimer.Enabled)
            _chestOverlay.Hide();
    }

    private void RequestPalList()
    {
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _workEditorStatus.Text = "Conecte o trainer ao personagem em um mundo solo antes de atualizar.";
            _workEditorStatus.ForeColor = Warning;
            return;
        }

        var previousAddress = _selectedWorkPal?.Address;
        _refreshPalsButton.Enabled = false;
        try
        {
            if (_session.TryListTeamPals(out var pals))
            {
                var list = pals.ToList();
                var restoreIndex = previousAddress is null ? -1 : list.FindIndex(pal => pal.Address == previousAddress);
                _palSelector.BeginUpdate();
                try
                {
                    _palSelector.Items.Clear();
                    foreach (var pal in list)
                        _palSelector.Items.Add(pal);
                    _palSelector.SelectedIndex = restoreIndex >= 0
                        ? restoreIndex
                        : (_palSelector.Items.Count > 0 ? 0 : -1);
                }
                finally
                {
                    _palSelector.EndUpdate();
                }
                if (_palSelector.SelectedItem is not WorkSuitabilityPal selected)
                    UpdateWorkEditorSelection(null);
                else
                    UpdateWorkEditorSelection(selected);
            }
            else
            {
                _palSelector.Items.Clear();
                UpdateWorkEditorSelection(null);
            }

            _workEditorStatus.Text = _session.WorkSuitabilityStatus;
            _workEditorStatus.ForeColor = _session.WorkSuitabilityStatus.Contains("n\u00e3o", StringComparison.OrdinalIgnoreCase) ||
                                          _session.WorkSuitabilityStatus.Contains("falha", StringComparison.OrdinalIgnoreCase)
                ? Warning
                : TextMuted;
        }
        catch (Exception exception)
        {
            _palSelector.Items.Clear();
            UpdateWorkEditorSelection(null);
            _workEditorStatus.Text = $"Erro ao atualizar a equipe: {exception.Message}";
            _workEditorStatus.ForeColor = Warning;
        }
        finally
        {
            _refreshPalsButton.Enabled = _session.IsAttached && _session.RegistryAvailable;
        }
    }
    private void ConnectButton_MouseLeave(object? sender, EventArgs e) =>
        _connectButton.BackColor = _session.IsAttached ? CardRaised : Accent;

    private void ConnectButton_MouseEnter(object? sender, EventArgs e) =>
        _connectButton.BackColor = _session.IsAttached ? DarkAmber.Hover : DarkAmber.Gold;
}
