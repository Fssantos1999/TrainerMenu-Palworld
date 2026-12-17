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
    Minimap
}

internal sealed partial class MainForm : Form
{
    private static readonly Color Background = Color.FromArgb(12, 15, 22);
    private static readonly Color Sidebar = Color.FromArgb(16, 19, 28);
    private static readonly Color Card = Color.FromArgb(22, 27, 38);
    private static readonly Color CardRaised = Color.FromArgb(31, 37, 51);
    private static readonly Color Border = Color.FromArgb(49, 57, 75);
    private static readonly Color Accent = Color.FromArgb(157, 132, 255);
    private static readonly Color AccentSoft = Color.FromArgb(43, 37, 68);
    private static readonly Color TextMain = Color.FromArgb(246, 247, 252);
    private static readonly Color TextMuted = Color.FromArgb(166, 174, 194);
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
        ("COLECIONÁVEIS", "note", "Anotações", Color.FromArgb(192, 200, 215)),
        ("INIMIGOS", "alpha_pals", "Pal Alpha", Color.FromArgb(255, 103, 103)),
        ("INIMIGOS", "bounty_targets", "Alvo de recompensa", Color.FromArgb(255, 146, 98)),
        ("NPCs", "merchant", "Mercador", Color.FromArgb(105, 221, 184)),
        ("NPCs", "npc", "NPC", Color.FromArgb(111, 218, 197)),
        ("NPCs", "pal_merchant", "Mercador de Pals", Color.FromArgb(101, 192, 176)),
        ("OUTROS", "crude_oil", "Petróleo bruto", Color.FromArgb(198, 184, 133)),
        ("RECURSOS", "coal", "Carvão", Color.FromArgb(161, 172, 190)),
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
    private readonly ComboBox _resourceEspFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList };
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
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 250 };
    private readonly System.Windows.Forms.Timer _overlayTimer = new() { Interval = 50 };
    private readonly ChestOverlay _chestOverlay = new();
    private readonly ComboBox _palSelector = new();
    private readonly PremiumButton _refreshPalsButton = new();
    private readonly PremiumButton _applyWorkButton = new();
    private readonly Label _workEditorStatus = new();
    private readonly List<NumberStepper> _workLevelInputs = [];
    private readonly List<Label> _workCurrentLabels = [];
    private WorkSuitabilityPal? _selectedWorkPal;
    private readonly ComboBox _attributePalSelector = new();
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
    private readonly ComboBox _inventoryItemCategoryFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList };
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
    private readonly MinimapSurface _minimapSurface = new() { Dock = DockStyle.Fill, Margin = new Padding(8) };
    private readonly TextBox _minimapSearch = new() { PlaceholderText = "Buscar ponto, minério ou Pal..." };
    private readonly CheckBox _minimapTravelFilter = new() { Text = "Viagem rápida", Checked = true, AutoSize = true };
    private readonly CheckBox _minimapResourceFilterEnabled = new() { Text = "Recursos e minérios", Checked = true, AutoSize = true };
    private readonly CheckBox _minimapPalFilter = new() { Text = "Pals selvagens", AutoSize = true };
    private readonly ComboBox _minimapResourceFilter = new() { DropDownStyle = ComboBoxStyle.DropDownList };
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
    private ulong _lastMinimapWorld;
    private bool _loadingMinimapCatalog;
    private readonly List<MinimapTarget> _minimapStaticTargets = [];
    private bool _readingMinimap;
    private readonly ListBox _palTravelList = new() { IntegralHeight = false };
    private readonly PremiumButton _refreshPalTravel = new();
    private readonly PremiumButton _teleportToPal = new();
    private readonly Label _palTravelStatus = new();
    private bool _readingPalTravel;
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
        Text = "TrainerMenu | Palworld 27199634 | Prévia com recursos limitados";
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96F, 96F);
        ClientSize = new Size(1320, 840);
        MinimumSize = new Size(980, 660);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Background;
        ForeColor = TextMain;
        Font = new Font("Segoe UI", 10F);
        DoubleBuffered = true;

        var sidebar = BuildSidebar();
        sidebar.Dock = DockStyle.Left;
        Controls.Add(sidebar);

        var workspace = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Background, Padding = new Padding(24, 20, 24, 16),
            ColumnCount = 1, RowCount = 2
        };
        workspace.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        workspace.RowStyles.Add(new RowStyle(SizeType.Absolute, 108));
        workspace.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        workspace.Controls.Add(BuildConnectionCard(), 0, 0);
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
        _refreshPalTravel.Click += (_, _) => RefreshPalTravel();
        _teleportToPal.Click += (_, _) => TeleportToSelectedPal();
        _minimapRefresh.Click += async (_, _) => await RefreshMinimapDestinations();
        _minimapAction.Click += async (_, _) => await ExecuteMinimapAction();
        _minimapSurface.SelectedTargetChanged += (_, _) => UpdateMinimapSelection();
        _minimapTravelFilter.CheckedChanged += (_, _) => RefreshMinimapFrame();
        _minimapResourceFilterEnabled.CheckedChanged += (_, _) => RefreshMinimapFrame();
        _minimapPalFilter.CheckedChanged += (_, _) => RefreshMinimapFrame();
        _minimapResourceFilter.SelectedIndexChanged += (_, _) => RefreshMinimapFrame();
        _minimapSearch.TextChanged += (_, _) => RefreshMinimapFrame();
        _minimapResetView.Click += (_, _) => _minimapSurface.ResetView();
        _palTravelList.SelectedIndexChanged += (_, _) => UpdatePalTravelControls();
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
                _minimapPage?.Visible == true && _minimapResourceFilterEnabled.Checked,
                _minimapResourceFilter.SelectedItem as string ?? ResourceEspCatalog.All,
                _minimapPage?.Visible == true && _minimapPalFilter.Checked,
                ignoreBuildOverlap: _ignoreBuildOverlapSwitch.Checked);
            RefreshMinimapFrame(force: false);
            RefreshState();
        };
        _overlayTimer.Tick += (_, _) => _chestOverlay.UpdateFrame(_session);
        foreach (var overlaySwitch in new[] { _locateChestsSwitch, _locateResourcesSwitch, _palEspSwitch, _luckyPalEspSwitch, _alphaPalEspSwitch })
            overlaySwitch.ValueChanged += (_, _) => UpdateOverlayState();
        FormClosing += (_, e) =>
        {
            if (_readingPalTravel || _readingMinimap)
            {
                e.Cancel = true;
                return;
            }
            _overlayTimer.Stop();
            _timer.Stop();
            _chestOverlay.Dispose();
            _session.Dispose();
        };
        RefreshState();
        _timer.Start();
    }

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

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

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
        var rail = new Panel { Width = 252, BackColor = Sidebar };
        var brandHeader = new Panel { Dock = DockStyle.Top, Height = 94, BackColor = Sidebar };
        var logo = new RoundedPanel { Bounds = new Rectangle(20, 24, 48, 48), FillColor = AccentSoft, Radius = 16 };
        var logoText = MakeLabel("TP", 13, FontStyle.Bold, Accent);
        logoText.Dock = DockStyle.Fill;
        logoText.TextAlign = ContentAlignment.MiddleCenter;
        logo.Controls.Add(logoText);
        brandHeader.Controls.Add(logo);

        var brand = MakeLabel("TRAINERMENU", 10.5F, FontStyle.Bold, TextMain);
        brand.SetBounds(80, 24, 150, 23);
        brandHeader.Controls.Add(brand);
        var edition = MakeLabel("PALWORLD  ·  STEAM 27199634", 7.6F, FontStyle.Bold, Accent);
        edition.SetBounds(81, 49, 148, 18);
        brandHeader.Controls.Add(edition);
        AddSeparator(brandHeader, 85);

        var navigation = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Sidebar };
        AddNavigationHeading("SESSÃO", 5);
        _overviewNavigation = CreateNavigationItem("Visão geral", 28, 0, NavigationGlyph.Overview);
        _inventoryNavigation = CreateNavigationItem("Inventário", 72, 6, NavigationGlyph.Inventory);
        _fastTravelNavigation = CreateNavigationItem("Viagem rápida", 116, 2, NavigationGlyph.Travel);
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

        var version = MakeLabel($"TrainerMenu  ·  {typeof(MainForm).Assembly.GetName().Version?.ToString(3)}", 9, FontStyle.Regular, TextMuted);
        version.Dock = DockStyle.Bottom;
        version.Height = 36;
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

    private PremiumButton CreateNavigationItem(string title, int top, int pageIndex, NavigationGlyph glyph)
    {
        var item = new PremiumButton
        {
            Text = title, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(42, 0, 0, 0),
            Bounds = new Rectangle(14, top, 210, 38), Font = new Font("Segoe UI", 10F),
            TabIndex = top, Glyph = glyph, AccessibleName = title
        };
        item.Click += (_, _) => ShowPage(pageIndex);
        return item;
    }

    private void ShowPage(int pageIndex)
    {
        if (_overviewPage is null || _workEditorPage is null || _fastTravelPage is null || _experienceMultiplierPage is null || _palAttributesPage is null || _palPassivesPage is null || _palActiveSkillsPage is null || _inventoryPage is null || _minimapPage is null) return;
        _overviewPage.Visible = pageIndex == 0;
        _workEditorPage.Visible = pageIndex == 1;
        _fastTravelPage.Visible = pageIndex == 2;
        _experienceMultiplierPage.Visible = pageIndex == 3;
        _palAttributesPage.Visible = pageIndex == 4;
        _palPassivesPage.Visible = pageIndex == 5;
        _inventoryPage.Visible = pageIndex == 6;
        _palActiveSkillsPage.Visible = pageIndex == 7;
        _minimapPage.Visible = pageIndex == 8;
        (pageIndex switch { 1 => _workEditorPage, 2 => _fastTravelPage, 3 => _experienceMultiplierPage, 4 => _palAttributesPage, 5 => _palPassivesPage, 6 => _inventoryPage, 7 => _palActiveSkillsPage, 8 => _minimapPage, _ => _overviewPage }).BringToFront();
        SetNavigationSelected(_overviewNavigation, pageIndex == 0);
        SetNavigationSelected(_workNavigation, pageIndex == 1);
        SetNavigationSelected(_fastTravelNavigation, pageIndex == 2);
        SetNavigationSelected(_experienceMultiplierNavigation, pageIndex == 3);
        SetNavigationSelected(_palAttributeNavigation, pageIndex == 4);
        SetNavigationSelected(_palPassivesNavigation, pageIndex == 5);
        SetNavigationSelected(_inventoryNavigation, pageIndex == 6);
        SetNavigationSelected(_palActiveSkillsNavigation, pageIndex == 7);
        SetNavigationSelected(_minimapNavigation, pageIndex == 8);
        if (pageIndex == 7 && _session.IsAttached && _session.RegistryAvailable && _activeSkillPalSelector.Items.Count == 0)
            RefreshActiveSkillPals();
        if (pageIndex == 8)
        {
            _ = _minimapSurface.LoadMapAsync();
            _ = LoadMinimapCatalogAsync();
            RefreshMinimapFrame();
        }
    }

    private Control BuildInventoryPage()
    {
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 3, BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 512));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        scroll.ClientSizeChanged += (_, _) =>
        {
            var height = Math.Max(512, scroll.ClientSize.Height - 136);
            if (layout.RowStyles[1].Height != height) layout.RowStyles[1].Height = height;
        };

        var heading = PageHeading("INVENTÁRIO", "Inventário", "Ctrl+F para buscar por nome ou ID. Use os filtros para encontrar favoritos e itens recentes.");
        layout.Controls.Add(heading, 0, 0);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var catalogCard = new RoundedPanel
        {
            Dock = DockStyle.Fill, FillColor = Card, Radius = 15,
            Margin = new Padding(0, 0, 12, 0), Padding = Padding.Empty
        };
        var catalogTitle = MakeLabel("CATÁLOGO", 9F, FontStyle.Bold, TextMuted);
        catalogTitle.SetBounds(18, 14, 98, 19);
        catalogCard.Controls.Add(catalogTitle);
        _inventoryItemSearch.SetBounds(18, 40, 420, 32);
        _inventoryItemSearch.BackColor = CardRaised;
        _inventoryItemSearch.ForeColor = TextMain;
        _inventoryItemSearch.BorderStyle = BorderStyle.FixedSingle;
        _inventoryItemSearch.Font = new Font("Segoe UI", 9F);
        _inventoryItemSearch.PlaceholderText = "Buscar item por nome ou ID";
        _inventoryItemSearch.AccessibleName = "Buscar item por nome ou ID";
        _inventoryItemSearch.MaxLength = 128;
        var clearSearch = new PremiumButton { Text = "Limpar filtros" };
        StyleSecondaryButton(clearSearch);
        clearSearch.SetBounds(0, 40, 100, 28);
        clearSearch.AccessibleName = "Limpar a busca do inventário";
        clearSearch.Click += (_, _) =>
        {
            _inventoryItemSearch.Clear();
            _inventoryView.SelectedIndex = 0;
            _rarityFilter.SelectedIndex = 0;
            _inventoryItemCategoryFilter.SelectedIndex = 0;
            _inventoryItemSearch.Focus();
        };
        _inventoryItemSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) _inventoryItemSearch.Clear();
            else if (e.KeyCode == Keys.Down && _inventoryItemList.Items.Count > 0)
            {
                _inventoryItemList.Focus();
                if (_inventoryItemList.SelectedIndex < 0) _inventoryItemList.SelectedIndex = 0;
            }
            else return;
            e.SuppressKeyPress = true;
        };
        catalogCard.SizeChanged += (_, _) =>
        {
            clearSearch.Left = catalogCard.ClientSize.Width - clearSearch.Width - 18;
            _inventoryItemSearch.Width = Math.Max(1, clearSearch.Left - _inventoryItemSearch.Left - 8);
            _inventoryItemCategoryFilter.Width = Math.Max(1, catalogCard.ClientSize.Width - 36);
            _inventoryItemCatalogStatus.Width = Math.Max(1, catalogCard.ClientSize.Width - 132);
            _inventoryItemList.SetBounds(18, 147, Math.Max(1, catalogCard.ClientSize.Width - 36),
                Math.Max(1, catalogCard.ClientSize.Height - 165));
        };
        catalogCard.Controls.Add(_inventoryItemSearch);
        catalogCard.Controls.Add(clearSearch);

        _inventoryItemCategoryFilter.FlatStyle = FlatStyle.Flat;
        _inventoryItemCategoryFilter.BackColor = CardRaised;
        _inventoryItemCategoryFilter.ForeColor = TextMain;
        _inventoryItemCategoryFilter.Font = new Font("Segoe UI", 8.5F);
        _inventoryItemCategoryFilter.AccessibleName = "Filtrar itens por categoria";
        _inventoryItemCategoryFilter.SetBounds(18, 81, 420, 30);
        _inventoryItemCategoryFilter.Items.Add("Todas as categorias");
        _inventoryCategoryIds.Clear();
        foreach (var category in PalItemCatalog.Items.Select(item => item.Category)
                     .Where(category => category != "structure")
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(PalItemCatalog.CategoryLabel, StringComparer.CurrentCultureIgnoreCase))
        {
            _inventoryCategoryIds.Add(category);
            _inventoryItemCategoryFilter.Items.Add(PalItemCatalog.CategoryLabel(category));
        }
        _inventoryItemCategoryFilter.SelectedIndex = 0;
        _inventoryItemCategoryFilter.SelectedIndexChanged += (_, _) => FilterInventoryItems();
        catalogCard.Controls.Add(_inventoryItemCategoryFilter);

        _inventoryItemCatalogStatus.Font = new Font("Segoe UI", 8F);
        _inventoryItemCatalogStatus.ForeColor = TextMuted;
        _inventoryItemCatalogStatus.AutoEllipsis = true;
        _inventoryItemCatalogStatus.TextAlign = ContentAlignment.MiddleRight;
        _inventoryItemCatalogStatus.SetBounds(114, 14, 300, 19);
        catalogCard.Controls.Add(_inventoryItemCatalogStatus);

        _inventoryItemList.SetBounds(18, 147, 420, 330);
        _inventoryItemList.BackColor = CardRaised;
        _inventoryItemList.ForeColor = TextMain;
        _inventoryItemList.AccessibleName = "Resultados da busca de itens";
        _inventoryItemList.BorderStyle = BorderStyle.None;
        _inventoryItemList.Font = new Font("Segoe UI", 9F);
        _inventoryItemList.ItemHeight = 52;
        _inventoryItemList.IntegralHeight = false;
        _inventoryItemList.DrawItem += DrawInventoryItemRow;
        catalogCard.Controls.Add(_inventoryItemList);
        var actionCard = new RoundedPanel
        {
            Dock = DockStyle.Fill, FillColor = Card, Radius = 15,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        var selectedTitle = MakeLabel("ITEM SELECIONADO", 8F, FontStyle.Bold, TextMuted);
        selectedTitle.SetBounds(18, 15, 139, 18);
        actionCard.Controls.Add(selectedTitle);
        _inventoryItemSelected.Text = "Selecione um item";
        _inventoryItemSelected.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _inventoryItemSelected.ForeColor = TextMain;
        _inventoryItemSelected.AutoEllipsis = true;
        _inventoryItemSelected.TextAlign = ContentAlignment.MiddleLeft;
        _inventoryItemSelected.SetBounds(18, 45, 260, 43);
        _inventoryItemSelectedCategory.Text = "—";
        _inventoryItemSelectedCategory.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _inventoryItemSelectedCategory.ForeColor = Accent;
        _inventoryItemSelectedCategory.BackColor = AccentSoft;
        _inventoryItemSelectedCategory.TextAlign = ContentAlignment.MiddleCenter;
        _inventoryItemSelectedCategory.SetBounds(18, 94, 126, 24);
        _inventoryItemSelectedId.Text = "Escolha um item no catálogo";
        _inventoryItemSelectedId.Font = new Font("Segoe UI", 8F);
        _inventoryItemSelectedId.ForeColor = TextMuted;
        _inventoryItemSelectedId.AutoEllipsis = true;
        _inventoryItemSelectedId.SetBounds(18, 124, 260, 20);
        actionCard.Controls.AddRange([_inventoryItemSelected, _inventoryItemSelectedCategory, _inventoryItemSelectedId]);

        var divider = new Panel { Bounds = new Rectangle(18, 151, 260, 1), BackColor = Border };
        actionCard.Controls.Add(divider);
        var operationTitle = MakeLabel("OPERAÇÃO", 8F, FontStyle.Bold, TextMuted);
        operationTitle.SetBounds(18, 165, 260, 16);
        actionCard.Controls.Add(operationTitle);

        _inventoryAddOperation.Checked = true;
        var operations = new RadioButton[] { _inventoryAddOperation, _inventoryRemoveOperation, _inventorySetTotalOperation };
        for (var i = 0; i < operations.Length; i++)
        {
            var option = operations[i];
            option.SetBounds(18, 188 + i * 34, 260, 30);
            option.CheckedChanged += (_, _) => UpdateInventoryItemOperation();
            actionCard.Controls.Add(option);
        }

        var quantityTitle = MakeLabel("QUANTIDADE", 8F, FontStyle.Bold, TextMuted);
        quantityTitle.SetBounds(18, 301, 260, 16);
        actionCard.Controls.Add(quantityTitle);
        _inventoryItemCountInput.SetBounds(18, 322, 260, 40);
        actionCard.Controls.Add(_inventoryItemCountInput);

        UpdateInventoryItemOperation();
        _addInventoryItemButton.SetBounds(18, 403, 260, 40);
        StylePrimaryButton(_addInventoryItemButton);
        actionCard.Controls.Add(_addInventoryItemButton);
        actionCard.SizeChanged += (_, _) =>
        {
            var width = Math.Max(150, actionCard.ClientSize.Width - 36);
            _inventoryItemSelected.Width = width;
            _inventoryItemSelectedCategory.Width = Math.Max(96, width - 108);
            _inventoryItemSelectedId.Width = width;
            divider.Width = width;
            operationTitle.Width = width;
            quantityTitle.Width = width;
            _inventoryItemCountInput.Width = width;
            _addInventoryItemButton.Width = width;
            foreach (var option in operations)
                option.Width = width;
        };

        BuildInventoryExtras(catalogCard, actionCard);
        FilterInventoryItems();
        content.Controls.Add(catalogCard, 0, 0);
        content.Controls.Add(actionCard, 1, 0);
        layout.Controls.Add(content, 0, 1);

        _inventoryItemStatus.Text = "Conecte ao Palworld em um mundo solo para adicionar itens.";
        _inventoryItemStatus.Font = new Font("Segoe UI", 8.5F);
        _inventoryItemStatus.ForeColor = TextMuted;
        _inventoryItemStatus.Dock = DockStyle.Fill;
        _inventoryItemStatus.TextAlign = ContentAlignment.MiddleLeft;
        _inventoryItemStatus.AutoEllipsis = true;
        layout.Controls.Add(_inventoryItemStatus, 0, 2);
        scroll.Controls.Add(layout);
        return scroll;
    }

    private void FilterInventoryItems()
    {
        var query = _inventoryItemSearch.Text.Trim();
        var selectedId = (_inventoryItemList.SelectedItem as PalItem)?.Id;
        var categoryIndex = _inventoryItemCategoryFilter.SelectedIndex;
        var selectedCategory = categoryIndex > 0 && categoryIndex <= _inventoryCategoryIds.Count
            ? _inventoryCategoryIds[categoryIndex - 1]
            : null;
        var matches = PalItemCatalog.Items.Where(item => item.Category != "structure" &&
            (selectedCategory is null || string.Equals(item.Category, selectedCategory, StringComparison.OrdinalIgnoreCase)) &&
            (_inventoryView.SelectedIndex != 1 || _library.Favorites.Contains(item.Id)) &&
            (_inventoryView.SelectedIndex != 2 || _library.Recent.Contains(item.Id)) &&
            (_rarityFilter.SelectedIndex <= 0 || Rarities.GetValueOrDefault(item.Id, 5) == _rarityFilter.SelectedIndex - 1) &&
            InventoryNames.Matches(item, query))
            .OrderBy(item => _inventoryView.SelectedIndex == 2 ? _library.Recent.IndexOf(item.Id) : 0)
            .ThenBy(InventoryNames.Display, InventoryNames.SortOrder).ToArray();

        _inventoryItemList.BeginUpdate();
        try
        {
            _inventoryItemList.Items.Clear();
            _inventoryItemList.Items.AddRange(matches);
            if (selectedId is not null)
            {
                for (var index = 0; index < _inventoryItemList.Items.Count; index++)
                {
                    if (_inventoryItemList.Items[index] is PalItem item && item.Id == selectedId)
                    {
                        _inventoryItemList.SelectedIndex = index;
                        break;
                    }
                }
            }
        }
        finally
        {
            _inventoryItemList.EndUpdate();
        }

        var catalogCount = PalItemCatalog.Items.Count(item => item.Category != "structure");
        _inventoryItemCatalogStatus.Text = matches.Length == 0
            ? _inventoryView.SelectedIndex == 1 && _library.Favorites.Count == 0 ? "Sem favoritos" :
              _inventoryView.SelectedIndex == 2 && _library.Recent.Count == 0 ? "Histórico vazio" : "Sem resultados"
            : $"{matches.Length:N0} de {catalogCount:N0} itens";
        _inventoryItemCatalogStatus.ForeColor = matches.Length == 0 ? Warning : TextMuted;
        _inventoryEmpty.Visible = matches.Length == 0;
        if (matches.Length == 0)
            _inventoryEmpty.Text = _inventoryView.SelectedIndex switch
            {
                1 when _library.Favorites.Count == 0 => "Selecione um item no catálogo e clique em Favoritar.",
                2 when _library.Recent.Count == 0 => "Os últimos itens adicionados aparecerão aqui.",
                _ => "Nenhum item corresponde à busca.\nTente outro nome ou clique em Limpar filtros."
            };
        UpdateInventoryItemSelection();
    }

    private void UpdateInventoryItemSelection()
    {
        _inventoryRarity.Text = _inventoryItemList.SelectedItem is PalItem shown ? RarityNames[Rarities.GetValueOrDefault(shown.Id, 5)] : "";
        _inventoryRarity.ForeColor = _inventoryItemList.SelectedItem is PalItem picked ? RarityColors[Rarities.GetValueOrDefault(picked.Id, 5)] : TextMuted;
        _favoriteItem.Enabled = _inventoryItemList.SelectedItem is PalItem;
        _favoriteItem.Text = _inventoryItemList.SelectedItem is PalItem current && _library.Favorites.Contains(current.Id)
            ? "★ Favorito" : "☆ Favoritar";
        if (_inventoryItemList.SelectedItem is PalItem item)
        {
            _inventoryItemSelected.Text = InventoryNames.Display(item);
            _inventoryItemSelected.ForeColor = TextMain;
            _inventoryItemSelectedCategory.Text = PalItemCatalog.CategoryLabel(item.Category);
            _inventoryItemSelectedId.Text = $"ID  {item.Id}";
        }
        else
        {
            _inventoryItemSelected.Text = "Selecione um item";
            _inventoryItemSelected.ForeColor = TextMain;
            _inventoryItemSelectedCategory.Text = "—";
            _inventoryItemSelectedId.Text = "Escolha um item no catálogo";
        }

        _addInventoryItemButton.Enabled = _session.IsAttached && _session.RegistryAvailable &&
            _inventoryItemList.SelectedItem is PalItem;
    }

    private static RadioButton CreateInventoryOperationOption(string text) =>
        new()
        {
            Text = text,
            Appearance = Appearance.Button,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = CardRaised,
            ForeColor = TextMain,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            AccessibleName = text,
            Size = new Size(110, 33),
            Margin = new Padding(0, 0, 8, 0)
        };

    private void UpdateInventoryItemOperation()
    {
        StyleInventoryOperationOption(_inventoryAddOperation);
        StyleInventoryOperationOption(_inventoryRemoveOperation);
        StyleInventoryOperationOption(_inventorySetTotalOperation);
        _addInventoryItemButton.Text = _inventoryRemoveOperation.Checked ? "Remover item"
            : _inventorySetTotalOperation.Checked ? "Definir total" : "Adicionar item";
        _inventoryItemCountInput.AccessibleName = _inventorySetTotalOperation.Checked
            ? "Quantidade total desejada"
            : "Quantidade da operação";
    }

    private static void StyleInventoryOperationOption(RadioButton option)
    {
        option.BackColor = option.Checked ? AccentSoft : CardRaised;
        option.ForeColor = option.Checked ? TextMain : TextMuted;
        option.FlatAppearance.BorderColor = option.Checked ? Accent : Border;
        option.FlatAppearance.CheckedBackColor = AccentSoft;
        option.FlatAppearance.MouseOverBackColor = option.Checked ? AccentSoft : Card;
        option.FlatAppearance.MouseDownBackColor = AccentSoft;
    }

    private void DrawInventoryItemRow(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0 || e.Index >= list.Items.Count ||
            list.Items[e.Index] is not PalItem item)
            return;

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        using var background = new SolidBrush(selected ? Color.FromArgb(52, 44, 82) : Card);
        e.Graphics.FillRectangle(background, e.Bounds);
        if (selected)
        {
            using var stripe = new SolidBrush(Accent);
            e.Graphics.FillRectangle(stripe, e.Bounds.Left, e.Bounds.Top + 4, 3, e.Bounds.Height - 8);
        }
        const int categoryWidth = 88;
        var rarity = Rarities.GetValueOrDefault(item.Id, 5);
        if (GetInventoryIcon(item.Id) is { } icon)
        {
            e.Graphics.DrawImageUnscaled(icon, e.Bounds.Left + 21 - icon.Width / 2,
                e.Bounds.Top + (e.Bounds.Height - icon.Height) / 2);
        }
        else
        {
            using var glyph = new Font("Segoe UI Symbol", 15);
            TextRenderer.DrawText(e.Graphics, CategoryIcon(item.Category), glyph,
                new Rectangle(e.Bounds.Left + 3, e.Bounds.Top, 36, e.Bounds.Height), RarityColors[rarity],
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        var name = new Rectangle(e.Bounds.Left + 44, e.Bounds.Top + 6,
            Math.Max(60, e.Bounds.Width - categoryWidth - 54), 19);
        var category = new Rectangle(e.Bounds.Right - categoryWidth - 10, e.Bounds.Top + 5,
            categoryWidth, 17);
        var id = new Rectangle(e.Bounds.Left + 44, e.Bounds.Top + 28,
            Math.Max(60, e.Bounds.Width - 58), 16);
        using var nameFont = new Font("Segoe UI", 9F, FontStyle.Bold);
        using var detailFont = new Font("Segoe UI", 8F, FontStyle.Regular);
        const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
            TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
        TextRenderer.DrawText(e.Graphics, (_library.Favorites.Contains(item.Id) ? "★ " : "") + InventoryNames.Display(item), nameFont, name, TextMain, flags);
        TextRenderer.DrawText(e.Graphics, $"{PalItemCatalog.CategoryLabel(item.Category)}  ·  {item.Id}", detailFont, id, TextMuted, flags);
        category.Y = e.Bounds.Top + 14;
        category.Height = 24;
        using var badge = new SolidBrush(Color.FromArgb(25, RarityColors[rarity]));
        e.Graphics.FillRoundedRectangle(badge, category, 9);
        TextRenderer.DrawText(e.Graphics, RarityNames[rarity], detailFont, category, RarityColors[rarity], flags | TextFormatFlags.HorizontalCenter);
        using var separator = new Pen(Color.FromArgb(36, 49, 57, 75));
        e.Graphics.DrawLine(separator, e.Bounds.Left + 10, e.Bounds.Bottom - 1, e.Bounds.Right - 10, e.Bounds.Bottom - 1);
        e.DrawFocusRectangle();
    }

    private void AddInventoryItem()
    {
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _inventoryItemStatus.Text = "Conecte ao Palworld em um mundo solo antes de adicionar itens.";
            _inventoryItemStatus.ForeColor = Warning;
            return;
        }

        if (_inventoryItemList.SelectedItem is not PalItem selectedItem)
        {
            _inventoryItemStatus.Text = "Busque e selecione um item antes de adicionar.";
            _inventoryItemStatus.ForeColor = Warning;
            return;
        }

        var count = decimal.ToInt32(_inventoryItemCountInput.Value);
        var succeeded = _inventoryRemoveOperation.Checked ? _session.RemoveInventoryItem(selectedItem.Id, count)
            : _inventorySetTotalOperation.Checked ? _session.SetInventoryItemTotal(selectedItem.Id, count)
            : _session.AddInventoryItem(selectedItem.Id, count);
        _inventoryItemStatus.Text = _session.InventoryItemStatus;
        _inventoryItemStatus.ForeColor = succeeded ? Success : Warning;
        if (succeeded && _inventoryAddOperation.Checked && count > 0)
        {
            RememberAddition(selectedItem.Id);
            SaveInventoryLibrary();
            if (_inventoryView.SelectedIndex == 2) FilterInventoryItems();
        }
    }

    private static float ExperienceRate(NumberStepper input, CheckBox maximum) =>
        maximum.Checked ? float.PositiveInfinity : (float)input.Value;

    private (float Player, float Team) GetExperienceRates()
    {
        var combinedExp = _experienceMultiplierSwitch.Checked
            ? ExperienceRate(_experienceMultiplierInput, _maximumExperience) : 1f;
        var playerRate = _playerExperienceSwitch.Checked ? ExperienceRate(_playerExperienceInput, _maximumPlayerExperience) : combinedExp;
        var teamRate = _partyExperienceSwitch.Checked ? ExperienceRate(_partyExperienceInput, _maximumPartyExperience) : combinedExp;
        return (playerRate, teamRate);
    }

    private string DescribeRate(float value, bool individual)
    {
        if (!individual && !_experienceMultiplierSwitch.Checked) return "1× (padrão)";
        var rate = float.IsPositiveInfinity(value) ? "máximo" : $"{value:N2}×";
        return individual ? $"{rate} (individual)" : $"{rate} (geral)";
    }

    private Control BuildExperienceMultiplierPage()
    {
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 5, BackColor = Background, Margin = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var heading = PageHeading("PROGRESSÃO", "Multiplicador de EXP", "A taxa individual substitui a taxa geral para o personagem ou a equipe.");
        _experienceSummary.SetBounds(2, 81, 600, 22);
        _experienceSummary.ForeColor = Accent;
        _experienceSummary.TextAlign = ContentAlignment.MiddleLeft;
        _experienceSummary.AutoEllipsis = true;
        heading.SizeChanged += (_, _) => _experienceSummary.Width = Math.Max(1, heading.ClientSize.Width - 4);
        heading.Controls.Add(_experienceSummary);
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        layout.Controls.Add(heading, 0, 0);

        AddRateCard(1, _experienceMultiplierSwitch, _experienceMultiplierInput, _maximumExperience);
        AddRateCard(2, _playerExperienceSwitch, _playerExperienceInput, _maximumPlayerExperience);
        AddRateCard(3, _partyExperienceSwitch, _partyExperienceInput, _maximumPartyExperience);

        _experienceMultiplierStatus.Text = "Conecte ao Palworld em mundo solo para ativar.";
        _experienceMultiplierStatus.Font = new Font("Segoe UI", 8.5F);
        _experienceMultiplierStatus.ForeColor = TextMuted;
        _experienceMultiplierStatus.Dock = DockStyle.Fill;
        _experienceMultiplierStatus.TextAlign = ContentAlignment.MiddleLeft;
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        layout.Controls.Add(_experienceMultiplierStatus, 0, 4);
        scroll.Controls.Add(layout);
        return scroll;

        void AddRateCard(int row, FeatureSwitch toggle, NumberStepper input, CheckBox maximum)
        {
            var card = new RoundedPanel
            {
                Dock = DockStyle.Fill, FillColor = Card, Radius = 16, Margin = new Padding(0, 0, 0, 8)
            };
            toggle.SetBounds(22, 10, 400, 48);
            card.SizeChanged += (_, _) => toggle.Width = Math.Max(1, card.ClientSize.Width - toggle.Left * 2);
            card.Controls.Add(toggle);
            input.SetBounds(22, 64, 190, 34);
            card.Controls.Add(input);
            var suffix = MakeLabel("× EXP", 9, FontStyle.Bold, TextMuted);
            suffix.SetBounds(222, 70, 55, 22);
            card.Controls.Add(suffix);
            maximum.Text = "Máximo por ganho";
            maximum.AccessibleName = $"EXP máxima: {toggle.AccessibleName ?? input.AccessibleName}";
            maximum.SetBounds(282, 64, 155, 34);
            maximum.ForeColor = TextMain;
            maximum.Font = new Font("Segoe UI", 9F);
            maximum.CheckedChanged += (_, _) =>
            {
                if (maximum.Checked && toggle.Enabled)
                    toggle.Checked = true;
                input.Enabled = toggle.Enabled && !maximum.Checked;
            };
            card.Controls.Add(maximum);
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
            layout.Controls.Add(card, 0, row);
        }
    }

    private Control BuildFastTravelPage()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            AutoScroll = true, BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 208));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 208));
        layout.ClientSizeChanged += (_, _) =>
        {
            var height = Math.Max(208, (layout.ClientSize.Height - 88) / 2);
            if (layout.RowStyles[1].Height == height) return;
            layout.RowStyles[1].Height = height;
            layout.RowStyles[2].Height = height;
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var heading = PageHeading("EXPLORAÇÃO", "Viagem rápida", "Atualize a lista e escolha um destino oficial ou um Pal selvagem próximo.");
        layout.Controls.Add(heading, 0, 0);

        layout.Controls.Add(BuildTravelCard("Destinos do mapa", _fastTravelSelector,
            _refreshFastTravelButton, "Atualizar destinos", _travelButton, "Viajar",
            _fastTravelStatus, "Abra o mapa (M) no jogo e atualize os destinos."), 0, 1);
        layout.Controls.Add(BuildTravelCard("Pals selvagens", _palTravelList,
            _refreshPalTravel, "Atualizar Pals", _teleportToPal, "Teleportar",
            _palTravelStatus, "Atualize a lista para ver os Pals selvagens carregados."), 0, 2);
        return layout;
    }

    private Control BuildMinimapPage()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Background,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var heading = PageHeading("EXPLORAÇÃO", "Mapa do mundo", "Ative as camadas, selecione um marcador e confira o destino antes de viajar.");
        layout.Controls.Add(heading, 0, 0);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 264));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var filters = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 16,
            Padding = new Padding(12, 11, 12, 10), Margin = new Padding(0, 0, 10, 0) };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8,
            BackColor = Card, Margin = Padding.Empty, Padding = Padding.Empty };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

        var filtersTitle = MakeLabel("FILTROS DO MAPA", 9, FontStyle.Bold, TextMuted);
        filtersTitle.Dock = DockStyle.Fill;
        panel.Controls.Add(filtersTitle, 0, 0);
        _minimapSearch.AccessibleName = "Buscar ponto, minério ou Pal (Ctrl+F)";
        _minimapSearch.Dock = DockStyle.Fill;
        _minimapSearch.BackColor = CardRaised;
        _minimapSearch.ForeColor = TextMain;
        _minimapSearch.BorderStyle = BorderStyle.FixedSingle;
        _minimapSearch.Font = new Font("Segoe UI", 9F);
        panel.Controls.Add(_minimapSearch, 0, 1);

        var hint = MakeLabel("Camadas do mapa", 8.5F, FontStyle.Bold, TextMain);
        hint.Dock = DockStyle.Fill;
        panel.Controls.Add(hint, 0, 2);

        var layerList = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, BackColor = Card, Margin = Padding.Empty, Padding = new Padding(0, 2, 2, 2)
        };
        layerList.SizeChanged += (_, _) =>
        {
            var width = Math.Max(160, layerList.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6);
            foreach (Control child in layerList.Controls) child.Width = width;
        };
        foreach (var group in MinimapPoiLayers.GroupBy(layer => layer.Group))
        {
            var groupHeader = MakeLabel(group.Key, 8, FontStyle.Bold, Accent);
            groupHeader.Height = 24;
            groupHeader.Margin = new Padding(0, 7, 0, 1);
            layerList.Controls.Add(groupHeader);
            foreach (var layer in group)
            {
                var check = new CheckBox
                {
                    Text = layer.Label, Tag = layer.LayerId, Enabled = false,
                    AutoSize = false, Height = 25, Checked = false,
                    ForeColor = layer.Color, BackColor = Card, Font = new Font("Segoe UI", 8.5F),
                    UseVisualStyleBackColor = false, Margin = new Padding(0, 0, 0, 1), Padding = new Padding(2, 0, 0, 0)
                };
                check.CheckedChanged += (_, _) => RefreshMinimapFrame();
                _minimapLayerFilters[layer.LayerId] = check;
                layerList.Controls.Add(check);
            }
            if (group.Key == "LOCAIS")
            {
                StyleMinimapCheckBox(_minimapTravelFilter);
                _minimapTravelFilter.Text = "Destinos oficiais ativos";
                _minimapTravelFilter.Height = 25;
                _minimapTravelFilter.Margin = new Padding(0, 0, 0, 1);
                layerList.Controls.Add(_minimapTravelFilter);
            }
            else if (group.Key == "RECURSOS")
            {
                var loadedHeader = MakeLabel("NO MUNDO ATUAL", 7.3F, FontStyle.Bold, TextMuted);
                loadedHeader.Height = 20;
                loadedHeader.Margin = new Padding(0, 8, 0, 1);
                layerList.Controls.Add(loadedHeader);
                StyleMinimapCheckBox(_minimapResourceFilterEnabled);
                _minimapResourceFilterEnabled.Text = "Recursos carregados";
                _minimapResourceFilterEnabled.Height = 25;
                _minimapResourceFilterEnabled.Margin = new Padding(0, 0, 0, 1);
                layerList.Controls.Add(_minimapResourceFilterEnabled);
                _minimapResourceFilter.Items.Clear();
                _minimapResourceFilter.Items.AddRange(ResourceEspCatalog.Options);
                _minimapResourceFilter.SelectedIndex = 0;
                StyleMinimapCombo(_minimapResourceFilter);
                _minimapResourceFilter.Height = 30;
                layerList.Controls.Add(_minimapResourceFilter);
            }
            else if (group.Key == "INIMIGOS")
            {
                var palsHeader = MakeLabel("ALVOS CARREGADOS", 7.3F, FontStyle.Bold, TextMuted);
                palsHeader.Height = 20;
                palsHeader.Margin = new Padding(0, 8, 0, 1);
                layerList.Controls.Add(palsHeader);
                StyleMinimapCheckBox(_minimapPalFilter);
                _minimapPalFilter.Text = "Pals selvagens próximos";
                _minimapPalFilter.Height = 25;
                _minimapPalFilter.Margin = new Padding(0, 0, 0, 1);
                layerList.Controls.Add(_minimapPalFilter);
            }
        }
        panel.Controls.Add(layerList, 0, 3);

        _minimapRefresh.Text = "Atualizar destinos do jogo";
        _minimapRefresh.Enabled = false;
        StyleSecondaryButton(_minimapRefresh);
        _minimapRefresh.Dock = DockStyle.Fill;
        panel.Controls.Add(_minimapRefresh, 0, 4);

        _minimapSelection.Text = "Selecione um ponto no mapa.";
        _minimapSelection.ForeColor = TextMain;
        _minimapSelection.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _minimapSelection.Dock = DockStyle.Fill;
        _minimapSelection.AutoEllipsis = true;
        panel.Controls.Add(_minimapSelection, 0, 5);

        _minimapAction.Text = "Selecione um destino";
        _minimapAction.Enabled = false;
        StylePrimaryButton(_minimapAction);
        _minimapAction.Dock = DockStyle.Fill;
        panel.Controls.Add(_minimapAction, 0, 6);
        filters.Controls.Add(panel);

        var mapCard = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 16,
            Padding = new Padding(8), Margin = Padding.Empty };
        var mapLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = Card, Margin = Padding.Empty, Padding = Padding.Empty };
        mapLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        mapLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var mapToolbar = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var mapLabel = MakeLabel("PALPAGOS  ·  MAPA PRINCIPAL", 8.5F, FontStyle.Bold, TextMuted);
        mapLabel.SetBounds(8, 0, 210, 32);
        mapLabel.TextAlign = ContentAlignment.MiddleLeft;
        mapToolbar.Controls.Add(mapLabel);
        _minimapResetView.Text = "Ajustar mapa";
        StyleSecondaryButton(_minimapResetView);
        _minimapResetView.SetBounds(0, 3, 118, 32);
        mapToolbar.Controls.Add(_minimapResetView);
        _focusPlayer.Text = "Meu local";
        _focusDestination.Text = "Ver destino";
        foreach (var button in new[] { _focusPlayer, _focusDestination })
        {
            StyleSecondaryButton(button);
            button.SetBounds(0, 3, 96, 32);
            button.Enabled = false;
            mapToolbar.Controls.Add(button);
        }
        _focusPlayer.Click += (_, _) =>
        {
            if (_lastMinimapPlayer is { } player) _minimapSurface.FocusPosition(player);
        };
        _focusDestination.Click += (_, _) =>
        {
            if (_minimapSurface.SelectedTarget is { } selected) _minimapSurface.FocusPosition(selected.Position);
        };
        mapToolbar.SizeChanged += (_, _) =>
        {
            var width = Math.Min(112, Math.Max(80, (mapToolbar.ClientSize.Width - 16) / 3));
            var right = mapToolbar.ClientSize.Width - 4;
            foreach (var button in new[] { _minimapResetView, _focusDestination, _focusPlayer })
            {
                button.SetBounds(right - width, 3, width, 32);
                right -= width + 4;
            }
            mapLabel.Visible = right >= mapLabel.Right;
        };
        mapLayout.Controls.Add(mapToolbar, 0, 0);
        mapLayout.Controls.Add(_minimapSurface, 0, 1);
        mapCard.Controls.Add(mapLayout);
        content.Controls.Add(filters, 0, 0);
        content.Controls.Add(mapCard, 1, 0);
        layout.Controls.Add(content, 0, 1);

        _minimapStatus.Dock = DockStyle.Fill;
        _minimapStatus.ForeColor = TextMuted;
        _minimapStatus.Font = new Font("Segoe UI", 7.5F);
        _minimapStatus.AutoEllipsis = true;
        _minimapStatus.Text = "Carregando pontos locais…";
        panel.Controls.Add(_minimapStatus, 0, 7);
        return layout;

        static void StyleMinimapCheckBox(CheckBox check)
        {
            check.ForeColor = TextMain;
            check.BackColor = Card;
            check.Font = new Font("Segoe UI", 8.5F);
            check.UseVisualStyleBackColor = false;
            check.AutoSize = false;
            check.AutoEllipsis = true;
        }

        static void StyleMinimapCombo(ComboBox combo)
        {
            combo.BackColor = CardRaised;
            combo.ForeColor = TextMain;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Dock = DockStyle.Fill;
            combo.Margin = new Padding(0, 2, 0, 4);
        }
    }

    private readonly List<Action> _travelListUpdates = [];

    private void RefreshTravelLists()
    {
        foreach (var update in _travelListUpdates) update();
    }

    private Control BuildTravelCard(string title, ListBox items, PremiumButton refresh,
        string refreshText, PremiumButton travel, string travelText, Label status, string hint)
    {
        var card = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15,
            Padding = new Padding(16, 10, 16, 8), Margin = new Padding(0, 0, 0, 12) };
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Card,
            ColumnCount = 2, RowCount = 4, Margin = Padding.Empty };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        var label = MakeLabel(title, 11, FontStyle.Bold, TextMain);
        label.Dock = DockStyle.Fill;
        grid.Controls.Add(label, 0, 0);
        grid.SetColumnSpan(label, 2);

        items.Dock = DockStyle.Fill;
        items.AccessibleName = title;
        items.BackColor = CardRaised;
        items.ForeColor = TextMain;
        items.BorderStyle = BorderStyle.None;
        items.DrawMode = DrawMode.OwnerDrawFixed;
        items.ItemHeight = 36;
        items.DrawItem += DrawTravelRow;
        items.Margin = new Padding(3, 0, 10, 0);
        var listArea = new Panel { Dock = DockStyle.Fill, BackColor = CardRaised, Margin = items.Margin };
        var empty = MakeLabel("", 9, FontStyle.Regular, TextMuted);
        empty.Dock = DockStyle.Fill;
        empty.TextAlign = ContentAlignment.MiddleCenter;
        listArea.Controls.AddRange([empty, items]);
        int lastCount = -1;
        bool lastEnabled = false;
        void UpdateListState()
        {
            var count = items.Items.Count;
            if (lastCount == count && lastEnabled == refresh.Enabled) return;
            lastCount = count;
            lastEnabled = refresh.Enabled;
            items.Visible = count > 0;
            empty.Visible = count == 0;
            label.Text = count == 0 ? title : $"{title}   ·   {count:N0}";
            empty.Text = refresh.Enabled ? $"Use “{refreshText}” para carregar a lista."
                : items == _fastTravelSelector ? "Nenhum destino carregado." : "Nenhum Pal carregado.";
        }
        _travelListUpdates.Add(UpdateListState);
        UpdateListState();
        grid.Controls.Add(listArea, 0, 1);
        grid.SetRowSpan(listArea, 2);

        refresh.Text = refreshText;
        travel.Text = travelText;
        StyleSecondaryButton(refresh);
        StylePrimaryButton(travel);
        foreach (var button in new[] { refresh, travel })
        {
            button.Dock = DockStyle.Top;
            button.Height = 38;
            button.Margin = Padding.Empty;
        }
        grid.Controls.Add(refresh, 1, 1);
        grid.Controls.Add(travel, 1, 2);

        status.Text = hint;
        status.ForeColor = TextMuted;
        status.Font = new Font("Segoe UI", 8.3F);
        status.AutoEllipsis = true;
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.Dock = DockStyle.Fill;
        grid.Controls.Add(status, 0, 3);
        grid.SetColumnSpan(status, 2);
        card.Controls.Add(grid);
        return card;
    }

    private static void DrawTravelRow(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0 || e.Index >= list.Items.Count) return;
        var selected = e.State.HasFlag(DrawItemState.Selected);
        var bounds = e.Bounds;
        using var fill = new SolidBrush(selected ? AccentSoft : CardRaised);
        e.Graphics.FillRectangle(fill, bounds);
        if (selected)
        {
            using var marker = new SolidBrush(Accent);
            e.Graphics.FillRectangle(marker, bounds.Left, bounds.Top + 3, 3, bounds.Height - 6);
        }
        var (name, detail) = list.Items[e.Index] switch
        {
            FastTravelDestination d when d.Id.StartsWith("FTPoint", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(d.Id.AsSpan(7), out var number) => ($"Ponto {number}", d.GuidText[..8]),
            FastTravelDestination d => (d.Id, d.GuidText[..8]),
            PalTravelTarget p => (p.Name, $"Nv. {p.Level}   ·   {p.Distance:N0} m"),
            _ => (list.GetItemText(list.Items[e.Index]) ?? "", "")
        };
        var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        bounds.Inflate(-10, 0);
        var detailWidth = Math.Min(bounds.Width / 2, TextRenderer.MeasureText(detail, list.Font).Width + 18);
        var meta = new Rectangle(bounds.Right - detailWidth, bounds.Y, detailWidth, bounds.Height);
        bounds.Width = Math.Max(0, bounds.Width - detailWidth - 8);
        TextRenderer.DrawText(e.Graphics, name, list.Font, bounds, list.Enabled ? TextMain : TextMuted, flags);
        meta.Inflate(0, -6);
        using var badge = new SolidBrush(Color.FromArgb(28, Accent));
        e.Graphics.FillRoundedRectangle(badge, meta, 9);
        TextRenderer.DrawText(e.Graphics, detail, list.Font, meta, TextMain, flags | TextFormatFlags.HorizontalCenter);
        e.DrawFocusRectangle();
    }
    private void UpdatePalTravelControls()
    {
        var ready = !_readingPalTravel && _connectButton.Enabled && _session.IsAttached && _session.RegistryAvailable;
        _refreshPalTravel.Enabled = ready;
        _palTravelList.Enabled = ready && _palTravelList.Items.Count > 0;
        _teleportToPal.Enabled = ready && _palTravelList.SelectedItem is PalTravelTarget;
        RefreshTravelLists();
    }

    private async void RefreshPalTravel()
    {
        if (_readingPalTravel || !_connectButton.Enabled || !_session.IsAttached || !_session.HasPlayer)
            return;

        _readingPalTravel = true;
        _connectButton.Enabled = false;
        _refreshFastTravelButton.Enabled = false;
        _travelButton.Enabled = false;
        _workNavigation!.Enabled = false;
        _timer.Stop();
        _palTravelStatus.Text = "Procurando Pals selvagens no mundo carregado…";
        _palTravelStatus.ForeColor = TextMuted;
        var selectedInstance = (_palTravelList.SelectedItem as PalTravelTarget)?.Instance;
        UpdatePalTravelControls();
        try
        {
            var targets = await Task.Run(_session.ListPalTravelTargets);
            _palTravelList.BeginUpdate();
            try
            {
                _palTravelList.Items.Clear();
                foreach (var target in targets)
                {
                    var index = _palTravelList.Items.Add(target);
                    if (target.Instance == selectedInstance)
                        _palTravelList.SelectedIndex = index;
                }
            }
            finally
            {
                _palTravelList.EndUpdate();
            }
            _palTravelStatus.Text = _session.PalTravelStatus;
            _palTravelStatus.ForeColor = targets.Count > 0 ? TextMuted : Warning;
        }
        catch (Exception ex)
        {
            _palTravelList.Items.Clear();
            _palTravelStatus.Text = $"Falha ao atualizar a lista: {ex.Message}";
            _palTravelStatus.ForeColor = Warning;
        }
        finally
        {
            _readingPalTravel = false;
            _connectButton.Enabled = true;
            _workNavigation!.Enabled = true;
            _timer.Start();
            RefreshState();
        }
    }

    private void TeleportToSelectedPal()
    {
        if (_readingPalTravel || !_connectButton.Enabled || _palTravelList.SelectedItem is not PalTravelTarget target)
            return;

        var succeeded = _session.TeleportToPal(target);
        _palTravelStatus.Text = _session.PalTravelStatus;
        _palTravelStatus.ForeColor = succeeded ? Success : Warning;
    }

    private void ReviveDownedPals()
    {
        if (!_session.IsAttached || !_session.HasPlayer || !_reviveDownedPalsButton.Enabled)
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
        if (!_session.IsAttached || !_session.HasPlayer || !_recoverPlayerNeedsButton.Enabled)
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
        item.ForeColor = selected ? TextMain : TextMuted;
        item.HoverColor = selected ? AccentSoft : CardRaised;
        item.BorderWidth = 0;
        item.BorderColor = Sidebar;
        item.AccentIndicator = selected;
    }

    private Control BuildPalAttributesPage()
    {
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 4,
            BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 420));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        var heading = PageHeading("EQUIPE", "Atributos dos Pals", "Compare os valores atuais com os novos antes de aplicar as alterações.");
        layout.Controls.Add(heading, 0, 0);

        var picker = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Margin = new Padding(0, 0, 0, 10) };
        var palLabel = MakeLabel("PAL DA EQUIPE", 8, FontStyle.Bold, Accent);
        palLabel.SetBounds(18, 10, 180, 17);
        picker.Controls.Add(palLabel);
        _attributePalSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        _attributePalSelector.FlatStyle = FlatStyle.Flat;
        _attributePalSelector.DrawMode = DrawMode.OwnerDrawFixed;
        _attributePalSelector.ItemHeight = 26;
        _attributePalSelector.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _attributePalSelector.BackColor = CardRaised;
        _attributePalSelector.ForeColor = TextMain;
        _attributePalSelector.IntegralHeight = false;
        _attributePalSelector.DropDownHeight = 260;
        _attributePalSelector.DrawItem += (_, e) =>
        {
            using var backgroundBrush = new SolidBrush((e.State & DrawItemState.Selected) == DrawItemState.Selected ? Color.FromArgb(57, 47, 79) : CardRaised);
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
            var text = e.Index < 0 ? "Selecione um Pal da equipe" : _attributePalSelector.Items[e.Index]?.ToString() ?? string.Empty;
            TextRenderer.DrawText(e.Graphics, text, _attributePalSelector.Font, Rectangle.Inflate(e.Bounds, -10, 0),
                e.Index < 0 ? TextMuted : TextMain, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        _attributePalSelector.SetBounds(18, 34, 360, 34);
        picker.Controls.Add(_attributePalSelector);
        _refreshAttributePalsButton.Text = "Atualizar lista";
        _refreshAttributePalsButton.SetBounds(390, 34, 136, 34);
        StyleSecondaryButton(_refreshAttributePalsButton);
        picker.Controls.Add(_refreshAttributePalsButton);
        picker.SizeChanged += (_, _) =>
        {
            _attributePalSelector.Width = Math.Max(180, picker.ClientSize.Width - _refreshAttributePalsButton.Width - 60);
            _refreshAttributePalsButton.Left = _attributePalSelector.Right + 12;
        };
        layout.Controls.Add(picker, 0, 1);

        var editor = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Padding = new Padding(18, 14, 18, 12), Margin = new Padding(0, 0, 0, 10) };
        var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, BackColor = Card, Margin = Padding.Empty };
        rows.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        for (var index = 0; index < 7; index++)
            rows.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / 7));
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var attributeTitle = MakeLabel("ATRIBUTO", 8, FontStyle.Bold, TextMuted);
        attributeTitle.SetBounds(10, 5, 250, 18);
        header.Controls.Add(attributeTitle);
        var currentTitle = MakeLabel("ATUAL", 8, FontStyle.Bold, TextMuted);
        currentTitle.TextAlign = ContentAlignment.MiddleRight;
        currentTitle.SetBounds(0, 5, 190, 18);
        currentTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        header.Controls.Add(currentTitle);
        var newTitle = MakeLabel("NOVO VALOR", 8, FontStyle.Bold, TextMuted);
        newTitle.SetBounds(0, 5, 150, 18);
        newTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        header.SizeChanged += (_, _) =>
        {
            newTitle.Left = Math.Max(220, header.ClientSize.Width - newTitle.Width);
            currentTitle.Left = newTitle.Left - currentTitle.Width - 12;
        };
        header.Controls.Add(newTitle);
        rows.Controls.Add(header, 0, 0);

        AddAttributeRow(1, "Nível", $"1–{PalAttributeEditor.MaximumPalLevel}", _palLevelCurrent, _palLevelInput);
        AddAttributeRow(2, "Experiência", "EXP acumulada", _palExperienceCurrent, _palExperienceInput);
        AddAttributeRow(3, "Potencial de HP", "0–100", _palHpTalentCurrent, _palHpTalentInput);
        AddAttributeRow(4, "Potencial de ataque corpo a corpo", "0–100", _palMeleeTalentCurrent, _palMeleeTalentInput);
        AddAttributeRow(5, "Potencial de ataque à distância", "0–100", _palShotTalentCurrent, _palShotTalentInput);
        AddAttributeRow(6, "Potencial de defesa", "0–100", _palDefenseTalentCurrent, _palDefenseTalentInput);
        AddAttributeRow(7, "Estrelas do condensador", $"0–{PalAttributeEditor.MaximumStars} estrelas", _palStarsCurrent, _palStarsInput);
        editor.Controls.Add(rows);
        layout.Controls.Add(editor, 0, 2);

        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Background };
        _palAttributesStatus.Text = "Nível e EXP são campos separados. Conecte em mundo solo e escolha valores compatíveis.";
        _palAttributesStatus.Font = new Font("Segoe UI", 8.5F);
        _palAttributesStatus.ForeColor = TextMuted;
        _palAttributesStatus.SetBounds(0, 6, 500, 36);
        _palAttributesStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        footer.Controls.Add(_palAttributesStatus);
        _applyPalAttributesButton.Text = "Aplicar alterações";
        _applyPalAttributesButton.Size = new Size(168, 36);
        _applyPalAttributesButton.Enabled = false;
        _applyPalAttributesButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _applyPalAttributesButton.Top = 4;
        StylePrimaryButton(_applyPalAttributesButton);
        footer.SizeChanged += (_, _) =>
        {
            _applyPalAttributesButton.Left = Math.Max(0, footer.ClientSize.Width - _applyPalAttributesButton.Width);
            _palAttributesStatus.Width = Math.Max(0, _applyPalAttributesButton.Left - 12);
        };
        footer.Controls.Add(_applyPalAttributesButton);
        layout.Controls.Add(footer, 0, 3);
        scroll.Controls.Add(layout);
        return scroll;

        void AddAttributeRow(int rowIndex, string name, string detail, Label current, NumberStepper input)
        {
            var row = new Panel { Dock = DockStyle.Fill, BackColor = rowIndex % 2 == 0 ? Card : Color.FromArgb(29, 33, 46), Margin = Padding.Empty };
            var label = MakeLabel(name, 9, FontStyle.Bold, TextMain);
            label.SetBounds(12, 8, 260, 20);
            row.Controls.Add(label);
            var hint = MakeLabel(detail, 8, FontStyle.Regular, TextMuted);
            hint.SetBounds(12, 27, 240, 16);
            row.Controls.Add(hint);
            current.Text = "—";
            current.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            current.ForeColor = TextMuted;
            current.TextAlign = ContentAlignment.MiddleRight;
            current.SetBounds(0, 10, 190, 22);
            current.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.Controls.Add(current);
            input.SetBounds(0, 5, 142, 32);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.SizeChanged += (_, _) =>
            {
                input.Left = Math.Max(150, row.ClientSize.Width - input.Width - 8);
                current.Left = input.Left - current.Width - 12;
                label.Width = Math.Max(1, current.Left - 22);
                hint.Width = Math.Max(1, current.Left - 22);
            };
            row.Controls.Add(input);
            rows.Controls.Add(row, 0, rowIndex);
        }
    }

    private Control BuildWorkEditorPage()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var heading = PageHeading("EQUIPE", "Aptidões de trabalho", "Escolha um Pal e ajuste o nível de cada tarefa.");
        layout.Controls.Add(heading, 0, 0);

        var picker = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Margin = new Padding(0, 0, 0, 12) };
        var palLabel = MakeLabel("PAL DA EQUIPE", 8, FontStyle.Bold, Accent);
        palLabel.SetBounds(18, 12, 180, 17);
        picker.Controls.Add(palLabel);
        _palSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        _palSelector.FlatStyle = FlatStyle.Flat;
        _palSelector.DrawMode = DrawMode.OwnerDrawFixed;
        _palSelector.ItemHeight = 26;
        _palSelector.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _palSelector.BackColor = CardRaised;
        _palSelector.ForeColor = TextMain;
        _palSelector.IntegralHeight = false;
        _palSelector.DropDownHeight = 280;
        _palSelector.DrawItem += (_, e) =>
        {
            if (e.Index < 0)
            {
                using var emptyBrush = new SolidBrush(CardRaised);
                e.Graphics.FillRectangle(emptyBrush, e.Bounds);
                TextRenderer.DrawText(e.Graphics, "Selecione um Pal da equipe", _palSelector.Font, e.Bounds, TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }
            var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using var backgroundBrush = new SolidBrush(selected ? Color.FromArgb(57, 47, 79) : CardRaised);
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, _palSelector.Items[e.Index]?.ToString() ?? string.Empty, _palSelector.Font,
                Rectangle.Inflate(e.Bounds, -10, 0), TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        _palSelector.SetBounds(18, 37, 360, 36);
        picker.Controls.Add(_palSelector);
        _refreshPalsButton.Text = "Atualizar lista";
        _refreshPalsButton.SetBounds(390, 37, 136, 36);
        StyleSecondaryButton(_refreshPalsButton);
        picker.Controls.Add(_refreshPalsButton);
        _workEditorStatus.Text = "Conecte ao Palworld para carregar sua equipe.";
        _workEditorStatus.Font = new Font("Segoe UI", 8.5F);
        _workEditorStatus.ForeColor = TextMuted;
        _workEditorStatus.SetBounds(18, 80, 700, 20);
        picker.Controls.Add(_workEditorStatus);
        picker.SizeChanged += (_, _) =>
        {
            _palSelector.Width = Math.Max(180, picker.ClientSize.Width - _refreshPalsButton.Width - 60);
            _refreshPalsButton.Left = _palSelector.Right + 12;
            _workEditorStatus.Width = Math.Max(200, picker.ClientSize.Width - 36);
        };
        layout.Controls.Add(picker, 0, 1);

        var editor = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Padding = new Padding(18, 15, 18, 15) };
        var editorLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Card, Margin = Padding.Empty };
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        var columnHead = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var workTitle = MakeLabel("TAREFA", 8, FontStyle.Bold, TextMuted);
        workTitle.SetBounds(0, 5, 360, 20);
        columnHead.Controls.Add(workTitle);
        var levelTitle = MakeLabel("NÍVEL ATUAL       NOVO NÍVEL", 8, FontStyle.Bold, TextMuted);
        levelTitle.TextAlign = ContentAlignment.MiddleRight;
        levelTitle.SetBounds(0, 5, 300, 20);
        levelTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        columnHead.SizeChanged += (_, _) => levelTitle.Left = Math.Max(220, columnHead.ClientSize.Width - levelTitle.Width);
        columnHead.Controls.Add(levelTitle);
        editorLayout.Controls.Add(columnHead, 0, 0);

        var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = WorkSuitabilityCatalog.Items.Count, BackColor = Card, AutoScroll = true, Margin = Padding.Empty, Padding = new Padding(0, 0, 4, 0) };
        for (var i = 0; i < WorkSuitabilityCatalog.Items.Count; i++)
        {
            rows.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            var row = new Panel { Dock = DockStyle.Fill, BackColor = i % 2 == 0 ? Card : Color.FromArgb(29, 33, 46), Margin = Padding.Empty };
            var label = MakeLabel(WorkSuitabilityCatalog.Items[i].Name, 9, FontStyle.Bold, TextMain);
            label.SetBounds(12, 10, 330, 21);
            row.Controls.Add(label);
            var current = MakeLabel("—", 9, FontStyle.Regular, TextMuted);
            current.TextAlign = ContentAlignment.MiddleRight;
            current.SetBounds(0, 9, 150, 22);
            current.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.Controls.Add(current);
            var input = new NumberStepper(WorkSuitabilityCatalog.Items[i].Name, 0, 10) { Enabled = false };
            input.SetBounds(0, 5, 96, 32);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.SizeChanged += (_, _) => { input.Left = Math.Max(130, row.ClientSize.Width - input.Width - 8); current.Left = input.Left - current.Width - 15; label.Width = Math.Max(1, current.Left - 22); };
            row.Controls.Add(input);
            rows.Controls.Add(row, 0, i);
            _workCurrentLabels.Add(current);
            _workLevelInputs.Add(input);
        }
        editorLayout.Controls.Add(rows, 0, 1);

        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var note = MakeLabel("A lista mostra apenas membros do grupo ativo.", 8, FontStyle.Regular, TextMuted);
        note.SetBounds(0, 15, 530, 20);
        note.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        footer.Controls.Add(note);
        _applyWorkButton.Text = "Aplicar alterações";
        _applyWorkButton.Size = new Size(168, 36);
        _applyWorkButton.Enabled = false;
        _applyWorkButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _applyWorkButton.Top = 5;
        StylePrimaryButton(_applyWorkButton);
        footer.SizeChanged += (_, _) =>
        {
            _applyWorkButton.Left = Math.Max(0, footer.ClientSize.Width - _applyWorkButton.Width);
            note.Width = Math.Max(0, _applyWorkButton.Left - 12);
        };
        footer.Controls.Add(_applyWorkButton);
        editorLayout.Controls.Add(footer, 0, 2);
        editor.Controls.Add(editorLayout);
        layout.Controls.Add(editor, 0, 2);
        return layout;
    }

    private static void StyleSecondaryButton(PremiumButton button)
    {
        button.BorderColor = Border;
        button.BorderWidth = 1;
        button.HoverColor = Color.FromArgb(42, 46, 62);
        button.BackColor = CardRaised;
        button.ForeColor = TextMain;
        button.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private static void StylePrimaryButton(PremiumButton button)
    {
        button.BorderColor = Accent;
        button.BorderWidth = 0;
        button.HoverColor = Color.FromArgb(195, 170, 255);
        button.BackColor = Accent;
        button.ForeColor = Background;
        button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private static Panel PageHeading(string section, string title, string description, int reserved = 0)
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Background };
        var category = MakeLabel($"PALWORLD  /  {section}", 8, FontStyle.Bold, Accent);
        var heading = MakeLabel(title, 23, FontStyle.Bold, TextMain);
        var hint = MakeLabel(description, 9.5F, FontStyle.Regular, TextMuted);
        category.SetBounds(0, 0, 180, 18);
        heading.SetBounds(0, 20, 180, 37);
        hint.SetBounds(2, 59, 180, 21);
        panel.Controls.AddRange([category, heading, hint]);
        panel.SizeChanged += (_, _) =>
        {
            int width = Math.Max(1, panel.ClientSize.Width - reserved);
            category.Width = heading.Width = width;
            hint.Width = Math.Max(1, width - 2);
        };
        return panel;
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
        status.Controls.Add(_statusPill);
        status.Tag = dot;
        panel.Controls.Add(status);
        return panel;
    }

    private Control BuildConnectionCard()
    {
        var card = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 18, Margin = new Padding(0, 0, 0, 12) };
        var glow = new RoundedPanel { Bounds = new Rectangle(20, 22, 52, 52), FillColor = AccentSoft, Radius = 16 };
        var glyph = MakeLabel("PW", 10, FontStyle.Bold, Accent);
        glyph.Dock = DockStyle.Fill;
        glyph.TextAlign = ContentAlignment.MiddleCenter;
        glow.Controls.Add(glyph);
        card.Controls.Add(glow);

        _connectionTitle.Text = "Palworld não conectado";
        _connectionTitle.Font = new Font("Segoe UI", 11.5F, FontStyle.Bold);
        _connectionTitle.ForeColor = TextMain;
        _connectionTitle.SetBounds(88, 11, 430, 25);
        _connectionTitle.AutoEllipsis = true;
        card.Controls.Add(_connectionTitle);
        _connectionDetails.Text = "Abra o jogo e conecte em uma sessão solo.";
        _connectionDetails.Font = new Font("Segoe UI", 9F);
        _connectionDetails.ForeColor = TextMuted;
        _connectionDetails.SetBounds(88, 38, 530, 20);
        _connectionDetails.AutoEllipsis = true;
        card.Controls.Add(_connectionDetails);
        _footerStatus.Font = new Font("Segoe UI", 8.5F);
        _footerStatus.ForeColor = TextMuted;
        _footerStatus.SetBounds(88, 61, 530, 22);
        _footerStatus.AutoEllipsis = true;
        card.Controls.Add(_footerStatus);

        _connectButton.Text = "Conectar ao jogo";
        _connectButton.Size = new Size(194, 44);
        _connectButton.Location = new Point(card.ClientSize.Width - 218, 26);
        _connectButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _connectButton.BackColor = Accent;
        _connectButton.ForeColor = Background;
        _connectButton.Font = new Font("Segoe UI", 9.2F, FontStyle.Bold);
        _connectButton.Cursor = Cursors.Hand;
        card.Controls.Add(_connectButton);
        card.SizeChanged += (_, _) =>
        {
            _footerStatus.Width = Math.Max(0, card.ClientSize.Width - _footerStatus.Left - _connectButton.Width - 44);
            _connectionDetails.Width = Math.Max(0, card.ClientSize.Width - _connectionDetails.Left - _connectButton.Width - 44);
            _connectionTitle.Width = Math.Max(0, card.ClientSize.Width - _connectionTitle.Left - _connectButton.Width - 44);
        };
        return card;
    }


    private Control BuildFeatureGrid()
    {
        var host = new Panel { Dock = DockStyle.Fill, BackColor = Background, AutoScroll = true, Margin = Padding.Empty, Padding = Padding.Empty };
        var cards = new Control[]
        {
            BuildCharacterCard(),
            BuildBaseCard(),
            BuildWorldCard(),
            BuildTeamCard(),
            BuildTechnologyCard()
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
        var matches = cards;
        search.TextChanged += (_, _) =>
        {
            var query = search.Text.Trim();
            if (query.Equals("fôlego", StringComparison.OrdinalIgnoreCase) || query.Equals("folego", StringComparison.OrdinalIgnoreCase)) query = "stamina";
            bool Match(string? value) => System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(value ?? "", query,
                System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
            matches = cards.Where(card => query.Length == 0 || card.Controls.Cast<Control>().Any(c =>
                Match(c.Text) || Match(c.AccessibleName) || Match(c.AccessibleDescription))).ToArray();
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
            int columns = Math.Clamp((grid.ClientSize.Width + gap) / (minWidth + gap), 1, 3);
            int cardWidth = Math.Max(1, (grid.ClientSize.Width - (columns - 1) * gap) / columns);
            var bottoms = new int[columns];
            foreach (var card in matches)
            {
                int column = Array.IndexOf(bottoms, bottoms.Min());
                card.Width = cardWidth;
                if (card == cards[1])
                {
                    int top = card.LogicalToDeviceUnits(68);
                    foreach (var option in card.Controls.OfType<FeatureSwitch>())
                    {
                        option.Top = top;
                        option.Height = option.RequiredHeight();
                        top = option.Bottom + card.LogicalToDeviceUnits(2);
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
        return wrapper;
    }

    private RoundedPanel CreateCategoryCard(string title, string subtitle, string glyph)
    {
        var card = new RoundedPanel { Size = new Size(500, 324), FillColor = Card, Radius = 18, Margin = Padding.Empty, Padding = new Padding(16) };
        var icon = BuildIcon(glyph);
        icon.SetBounds(16, 15, 40, 40);
        card.Controls.Add(icon);
        var name = MakeLabel(title, 10.5F, FontStyle.Bold, TextMain);
        name.SetBounds(68, 16, 350, 21);
        card.Controls.Add(name);
        var detail = MakeLabel(subtitle, 8.5F, FontStyle.Regular, TextMuted);
        detail.SetBounds(68, 38, 350, 18);
        card.Controls.Add(detail);
        var divider = new Panel { Bounds = new Rectangle(16, 62, 400, 1), BackColor = Border };
        card.Controls.Add(divider);
        card.SizeChanged += (_, _) =>
        {
            var width = Math.Max(160, card.ClientSize.Width - 32);
            name.Width = width - 52;
            detail.Width = width - 52;
            divider.Width = width;
        };
        return card;
    }

    private static NumberStepper CreateMovementInput(string accessibleName) =>
        new(accessibleName, 1, MovementMultiplier.Maximum, 2, 0.5M, 1) { Enabled = false };

    private Control BuildCharacterCard()
    {
        var card = CreateCategoryCard("Personagem", "Proteção, energia e movimento", "01");
        var features = new[] { _staminaSwitch, _invulnerabilitySwitch, _hungerSwitch, _speedSwitch, _jumpSwitch, _noWeightLimitSwitch };
        for (var i = 0; i < features.Length; i++)
        {
            features[i].ShowDescription = false;
            features[i].SetBounds(18, 61 + i * 27, 340, 26);
            card.Controls.Add(features[i]);
        }

        _recoverPlayerNeedsButton.Text = "Recuperar vida e fome";
        _recoverPlayerNeedsButton.SetBounds(18, 229, 340, 30);
        _recoverPlayerNeedsButton.Enabled = false;
        StylePrimaryButton(_recoverPlayerNeedsButton);
        card.Controls.Add(_recoverPlayerNeedsButton);

        _playerNeedsStatus.Text = "Disponível para o personagem em mundo solo.";
        _playerNeedsStatus.Font = new Font("Segoe UI", 8F);
        _playerNeedsStatus.ForeColor = TextMuted;
        _playerNeedsStatus.AutoEllipsis = true;
        _playerNeedsStatus.SetBounds(18, 261, 380, 20);
        card.SizeChanged += (_, _) => _playerNeedsStatus.Width = Math.Max(180, card.ClientSize.Width - 36);
        card.Controls.Add(_playerNeedsStatus);

        var speedLabel = MakeLabel("Velocidade (×)", 8F, FontStyle.Bold, TextMuted);
        var jumpLabel = MakeLabel("Altura do pulo (×)", 8F, FontStyle.Bold, TextMuted);
        card.Controls.AddRange([speedLabel, jumpLabel, _speedInput, _jumpInput]);
        card.SizeChanged += (_, _) => Arrange();
        Arrange();
        return card;

        void Arrange()
        {
            var width = Math.Max(1, card.ClientSize.Width - 36);
            foreach (var feature in features)
                feature.Width = width;

            var column = Math.Max(1, (width - 12) / 2);
            var right = 30 + column;
            _recoverPlayerNeedsButton.Width = width;
            speedLabel.SetBounds(18, 287, column, 17);
            jumpLabel.SetBounds(right, 287, column, 17);
            _speedInput.SetBounds(18, 304, column, 32);
            _jumpInput.SetBounds(right, 304, column, 32);
        }
    }

    private Control BuildBaseCard()
    {
        var card = CreateCategoryCard("Construção e fabricação", "Ajustes rápidos para sua base", "02");
        var features = new[] { _buildMaterialsSwitch, _instantBuildSwitch, _freeCraftSwitch, _instantCraftSwitch, _ignoreBuildOverlapSwitch };
        for (var i = 0; i < features.Length; i++)
        {
            features[i].ShowDescription = false;
            features[i].SetBounds(18, 68 + i * 39, 360, 38);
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
            var top = i <= 3 ? 66 + i * 29 : 232 + (i - 4) * 30;
            features[i].SetBounds(18, top, 360, i <= 3 ? 29 : 28);
            card.Controls.Add(features[i]);
        }
        var resourceFilterPanel = new RoundedPanel
        {
            Bounds = new Rectangle(18, 188, 360, 36),
            FillColor = CardRaised,
            Radius = 8
        };
        var resourceFilterLabel = MakeLabel("RECURSO", 8F, FontStyle.Bold, TextMuted);
        resourceFilterLabel.SetBounds(12, 0, 74, 36);
        resourceFilterLabel.TextAlign = ContentAlignment.MiddleLeft;
        resourceFilterPanel.Controls.Add(resourceFilterLabel);
        _resourceEspFilter.FlatStyle = FlatStyle.Flat;
        _resourceEspFilter.BackColor = Color.FromArgb(39, 45, 60);
        _resourceEspFilter.ForeColor = TextMain;
        _resourceEspFilter.Font = new Font("Segoe UI", 8.5F);
        _resourceEspFilter.Items.AddRange(ResourceEspCatalog.Options.Cast<object>().ToArray());
        _resourceEspFilter.SelectedItem = ResourceEspCatalog.All;
        _resourceEspFilter.SetBounds(88, 5, 260, 26);
        resourceFilterPanel.Controls.Add(_resourceEspFilter);
        card.Controls.Add(resourceFilterPanel);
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
        _mapStatus.SetBounds(18, 326, 380, 28);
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
        Radius = 16,
        Margin = Padding.Empty
    };

    private RoundedPanel BuildIcon(string glyph)
    {
        var icon = new RoundedPanel { FillColor = Color.FromArgb(45, 36, 64), Radius = 13 };
        var symbol = glyph switch { "01" => "\uE77B", "02" => "⚒", "03" => "✥", "04" => "🐾", "05" => "\uE713", _ => glyph };
        var text = new Label { Text = symbol, Font = new Font(glyph is "02" or "03" or "04" ? "Segoe UI Symbol" : "Segoe MDL2 Assets", 13F), ForeColor = Accent, BackColor = Color.Transparent };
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
        var attached = _session.IsAttached;
        var enabled = attached && _session.HasPlayer;
        _connectButton.Text = attached ? "Desconectar" : _connectionFailed ? "Tentar novamente" : "Conectar ao jogo";
        _connectButton.BackColor = attached ? CardRaised : Accent;
        _connectButton.ForeColor = attached ? TextMain : Background;
        _connectButton.Enabled = true;
        _staminaSwitch.Enabled = enabled;
        _invulnerabilitySwitch.Enabled = enabled;
        _speedSwitch.Enabled = enabled;
        _jumpSwitch.Enabled = enabled;
        _noWeightLimitSwitch.Enabled = _session.ProfileAvailable && enabled;
        _speedInput.Enabled = enabled;
        _jumpInput.Enabled = enabled;
        _hungerSwitch.Enabled = enabled;
        _recoverPlayerNeedsButton.Enabled = _session.RegistryAvailable && enabled;
        _palCareSwitch.Enabled = _session.RegistryAvailable && enabled;
        _reviveDownedPalsButton.Enabled = _session.RegistryAvailable && enabled;

        if (!attached)
        {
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
        if (!enabled && _palTravelList.Items.Count > 0)
        {
            _palTravelList.Items.Clear();
            _palTravelStatus.Text = "Atualize a lista ao voltar para o mundo.";
            _palTravelStatus.ForeColor = TextMuted;
        }
        UpdatePalTravelControls();
        _refreshFastTravelButton.Enabled = _session.RegistryAvailable && enabled;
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
        UpdateActiveSkillButtons();
        _fastTravelSelector.Enabled = _session.RegistryAvailable && enabled && _fastTravelSelector.Items.Count > 0;
        _travelButton.Enabled = _session.RegistryAvailable && enabled && _fastTravelSelector.SelectedItem is FastTravelDestination;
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
            _fastTravelStatus.Text = attached
                ? "Aguardando o personagem local carregar."
                : "Conecte ao Palworld em um mundo solo para listar os destinos.";
            _fastTravelStatus.ForeColor = TextMuted;
        }
        RefreshTravelLists();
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
        _connectionDetails.Text = enabled ? "Prévia solo 27199634. Energia, invulnerabilidade, velocidade, pulo e saciedade." : attached
            ? "Carregue seu personagem em um mundo solo."
            : "Abra um mundo solo no Palworld e clique no botão ao lado.";
        _buildMaterialsSwitch.SetStatus(_session.BuildMaterialsStatus ?? (_buildMaterialsSwitch.Checked ? "Aplicando…" : null));
        _instantBuildSwitch.SetStatus(_session.InstantBuildStatus ?? (_instantBuildSwitch.Checked ? "Aplicando…" : null));
        _ignoreBuildOverlapSwitch.SetStatus(_session.BuildOverlapStatus ??
            (!_ignoreBuildOverlapSwitch.Enabled ? "Conecte o trainer e carregue um mundo solo." :
                _ignoreBuildOverlapSwitch.Checked ? "Aplicando…" : null));
        _freeCraftSwitch.SetStatus(_session.CraftingStatus);
        _instantCraftSwitch.SetStatus(_session.InstantCraftingStatus);
        var notices = new[] { _session.BuildOverlapStatus, _session.StaminaStatus, _session.WeightLimitStatus, _session.InstantBuildStatus, _session.BuildMaterialsStatus };
        _footerStatus.Text = enabled && notices.Any(x => x is not null)
            ? string.Join("  ", notices.Where(x => x is not null))
            : !enabled && (attached || _connectionFailed || _session.BuildOverlapStatus is not null)
                ? _session.Status : string.Empty;
        _footerStatus.ForeColor = _connectionFailed ? Warning : TextMuted;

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

    private async void RefreshFastTravelDestinations()
    {
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _fastTravelStatus.Text = "Conecte o trainer ao personagem em um mundo solo antes de atualizar.";
            _fastTravelStatus.ForeColor = Warning;
            return;
        }

        var previous = (_fastTravelSelector.SelectedItem as FastTravelDestination)?.GuidText;
        _refreshFastTravelButton.Enabled = false;
        _travelButton.Enabled = false;
        _connectButton.Enabled = false;
        UpdatePalTravelControls();
        _fastTravelStatus.Text = "Lendo os ícones de viagem rápida ativos no mapa...";
        _timer.Stop();
        try
        {
            var result = await Task.Run(() =>
            {
                var success = _session.TryListFastTravelDestinations(out var destinations);
                return (success, destinations);
            });
            if (result.success)
            {
                var items = result.destinations.ToList();
                _fastTravelSelector.BeginUpdate();
                try
                {
                    _fastTravelSelector.Items.Clear();
                    foreach (var destination in items)
                        _fastTravelSelector.Items.Add(destination);
                    var index = previous is null ? -1 : items.FindIndex(item => item.GuidText == previous);
                    if (items.Count > 0)
                        _fastTravelSelector.SelectedIndex = index >= 0 ? index : 0;
                }
                finally
                {
                    _fastTravelSelector.EndUpdate();
                }
                _fastTravelStatus.Text = _session.FastTravelStatus;
                _fastTravelStatus.ForeColor = Success;
            }
            else
            {
                _fastTravelSelector.Items.Clear();
                _fastTravelStatus.Text = _session.FastTravelStatus;
                _fastTravelStatus.ForeColor = Warning;
            }
        }
        catch (Exception ex)
        {
            _fastTravelSelector.Items.Clear();
            _fastTravelStatus.Text = $"Falha ao ler o mapa: {ex.Message}";
            _fastTravelStatus.ForeColor = Warning;
        }
        finally
        {
            if (_session.IsAttached)
                _timer.Start();
            _connectButton.Enabled = true;
            UpdatePalTravelControls();
            _refreshFastTravelButton.Enabled = _session.IsAttached && _session.RegistryAvailable;
            RefreshTravelLists();
            _fastTravelSelector.Enabled = _fastTravelSelector.Items.Count > 0 && _session.HasPlayer;
            _travelButton.Enabled = _fastTravelSelector.SelectedItem is FastTravelDestination && _session.HasPlayer;
        }
    }

    private async Task LoadMinimapCatalogAsync()
    {
        if (_minimapCatalog is not null || _loadingMinimapCatalog) return;
        _loadingMinimapCatalog = true;
        try
        {
            var catalog = await MinimapPoiCatalog.LoadAsync();
            if (IsDisposed) return;
            _minimapCatalog = catalog;
            foreach (var layer in MinimapPoiLayers)
            {
                var check = _minimapLayerFilters[layer.LayerId];
                var count = catalog[layer.LayerId].Count();
                check.Text = $"{layer.Label}  ·  {count:N0}";
                check.Enabled = count > 0;
            }
            RefreshMinimapFrame();
        }
        finally
        {
            _loadingMinimapCatalog = false;
        }
    }

    private void RefreshMinimapFrame(bool force = true)
    {
        if (_minimapPage?.Visible != true) return;
        Vector3? playerPosition = null;
        if (_session.IsAttached && _session.TryGetMinimapPlayerPosition(out var currentPosition))
            playerPosition = currentPosition;
        var world = _session.GetMinimapWorld();
        IReadOnlyList<EspMarker> liveMarkers = world != 0 && (_minimapResourceFilterEnabled.Checked || _minimapPalFilter.Checked)
            ? _session.GetMinimapMarkers() : Array.Empty<EspMarker>();
        var worldChanged = world != _lastMinimapWorld;
        if (!force && !worldChanged && ReferenceEquals(liveMarkers, _lastMinimapMarkers))
        {
            if (playerPosition != _lastMinimapPlayer)
            {
                _lastMinimapPlayer = playerPosition;
                _minimapSurface.SetPlayerPosition(playerPosition);
            }
            UpdateMinimapSelection();
            return;
        }
        _lastMinimapWorld = world;
        _lastMinimapPlayer = playerPosition;
        _lastMinimapMarkers = liveMarkers;
        if (worldChanged) _minimapSurface.ClearSelection();
        if (force || worldChanged) UpdateMinimapStaticTargets(world);

        var targets = new List<MinimapTarget>(_minimapStaticTargets.Count + liveMarkers.Count);
        targets.AddRange(_minimapStaticTargets);
        var resourceFilter = _minimapResourceFilter.SelectedItem as string ?? ResourceEspCatalog.All;
        foreach (var marker in liveMarkers)
        {
            if (marker.World != world) continue;
            if (marker.Kind == EspMarkerKind.Resource && _minimapResourceFilterEnabled.Checked &&
                (resourceFilter == ResourceEspCatalog.All || string.Equals(marker.Label, resourceFilter, StringComparison.OrdinalIgnoreCase)))
                targets.Add(new MinimapTarget($"resource:{marker.Actor:X}", marker.Label, marker.Position,
                    marker.Color, MinimapTargetKind.Resource, marker.Actor, marker.World));
            else if (marker.Kind == EspMarkerKind.Pal && _minimapPalFilter.Checked)
                targets.Add(new MinimapTarget($"pal:{marker.Actor:X}", marker.Label, marker.Position,
                    marker.Color, MinimapTargetKind.Pal, marker.Actor, marker.World));
        }
        var search = _minimapSearch.Text.Trim();
        if (search.Length > 0)
            targets.RemoveAll(target => !target.Label.Contains(search, StringComparison.OrdinalIgnoreCase));
        _minimapSurface.SetFrame(playerPosition, targets);
        if (force && !_readingMinimap)
        {
            var source = _minimapCatalog is null ? "Carregando catálogo…" : MinimapPoiCatalog.Status;
            _minimapStatus.Text = $"{source}\nPontos do catálogo são referências. Nós carregados são validados no jogo.";
            _minimapStatus.ForeColor = TextMuted;
        }
    }

    private void UpdateMinimapStaticTargets(ulong world)
    {
        var targets = _minimapStaticTargets;
        targets.Clear();
        if (_minimapTravelFilter.Checked)
        {
            targets.AddRange(_minimapDestinations
                .Where(destination => world != 0 && destination.World == world && MinimapSurface.IsValidPosition(destination.Position))
                .Select(destination => new MinimapTarget("travel:" + destination.GuidText, destination.Id,
                    destination.Position, Color.FromArgb(105, 186, 255), MinimapTargetKind.FastTravel,
                    Destination: destination)));
        }
        if (_minimapCatalog is null) return;
        foreach (var layer in MinimapPoiLayers)
        {
            if (!_minimapLayerFilters[layer.LayerId].Checked) continue;
            foreach (var poi in _minimapCatalog[layer.LayerId])
            {
                if (layer.LayerId == "fast_travel" && targets.Any(target =>
                        target.Kind == MinimapTargetKind.FastTravel && Vector3.DistanceSquared(target.Position, poi.Position) < 22500))
                    continue;
                targets.Add(new MinimapTarget($"poi:{poi.Id}", poi.Name, poi.Position, layer.Color,
                    MinimapTargetKind.CatalogPoi, World: world, LayerId: poi.LayerId, Details: poi.Notes));
            }
        }
    }

    private void UpdateMinimapSelection()
    {
        var target = _minimapSurface.SelectedTarget;
        _focusPlayer.Enabled = _lastMinimapPlayer is { } local && MinimapSurface.IsValidPosition(local);
        _focusDestination.Enabled = target is not null;
        _minimapRefresh.Enabled = _session.IsAttached && _session.RegistryAvailable && !_readingMinimap;
        _minimapSelection.Text = "Clique em um marcador. Clique de novo para alternar pontos próximos.";
        if (target is not null)
        {
            var position = target.Position;
            var distance = _lastMinimapPlayer is { } origin && MinimapSurface.IsValidPosition(origin)
                ? $" · {Vector2.Distance(new(origin.X, origin.Y), new(position.X, position.Y)) / 100:N0} m"
                : "";
            var altitude = target.Kind == MinimapTargetKind.CatalogPoi && position.Z == 0
                ? "sem altitude" : $"Z {position.Z / 100:N1} m";
            _minimapSelection.Text = $"{target.Label}{distance}\nX {position.X / 100:N0} · Y {position.Y / 100:N0} · {altitude}";
        }
        _minimapAction.Enabled = (target?.Kind is MinimapTargetKind.FastTravel or MinimapTargetKind.Resource or MinimapTargetKind.CatalogPoi) &&
            (target.Kind != MinimapTargetKind.CatalogPoi || (target.World != 0 && target.Position.Z != 0)) &&
            _session.IsAttached && _session.RegistryAvailable && !_readingMinimap &&
            _lastMinimapPlayer is { } player && MinimapSurface.IsValidPosition(player);
        _minimapAction.Text = target?.Kind switch
        {
            MinimapTargetKind.FastTravel => "Viajar pelo jogo",
            MinimapTargetKind.Resource => "Teleportar ao recurso",
            MinimapTargetKind.Pal => "Apenas localização",
            MinimapTargetKind.CatalogPoi when target.Position.Z == 0 => "Sem altitude para teleporte",
            MinimapTargetKind.CatalogPoi => "Teleportar ao ponto do catálogo",
            _ => "Selecione um destino"
        };
    }

    private async Task RefreshMinimapDestinations()
    {
        if (_readingMinimap) return;
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _minimapStatus.Text = "Conecte ao personagem em um mundo solo antes de atualizar.";
            _minimapStatus.ForeColor = Warning;
            return;
        }

        _readingMinimap = true;
        _minimapRefresh.Enabled = false;
        _minimapAction.Enabled = false;
        _connectButton.Enabled = false;
        _minimapStatus.Text = "Atualizando os locais oficiais e os alvos carregados no mundo...";
        _minimapStatus.ForeColor = TextMuted;
        _timer.Stop();
        try
        {
            var result = await Task.Run(() =>
            {
                var success = _session.TryListFastTravelDestinations(out var destinations);
                return (success, destinations);
            });
            _minimapDestinations = result.success ? result.destinations.ToArray() : [];
            _minimapStatus.Text = result.success
                ? $"{_minimapDestinations.Count(destination => destination.Position.LengthSquared() > 1)} ponto(s) oficial(is) com posição." 
                : _session.FastTravelStatus;
            _minimapStatus.ForeColor = result.success ? Success : Warning;
            RefreshMinimapFrame();
        }
        catch (Exception ex)
        {
            _minimapDestinations = [];
            _minimapStatus.Text = $"Falha ao atualizar destinos: {ex.Message}";
            _minimapStatus.ForeColor = Warning;
            RefreshMinimapFrame();
        }
        finally
        {
            _readingMinimap = false;
            _connectButton.Enabled = true;
            _minimapRefresh.Enabled = _session.IsAttached && _session.RegistryAvailable;
            if (_session.IsAttached) _timer.Start();
            UpdateMinimapSelection();
        }
    }

    private async Task ExecuteMinimapAction()
    {
        var target = _minimapSurface.SelectedTarget;
        if (target is null || !_minimapAction.Enabled || _readingMinimap) return;

        _readingMinimap = true;
        _minimapRefresh.Enabled = false;
        _minimapAction.Enabled = false;
        _connectButton.Enabled = false;
        _timer.Stop();
        _minimapSurface.Enabled = false;
        _minimapStatus.Text = $"Validando o destino {target.Label}...";
        _minimapStatus.ForeColor = TextMuted;
        var marker = new EspMarker(target.Position, target.Label, target.Color,
            EspMarkerKind.Resource, target.Actor, target.World, VisibleOnOverlay: false, VisibleOnMap: true);
        try
        {
            var success = await Task.Run(() => target.Kind switch
            {
                MinimapTargetKind.FastTravel when target.Destination is { } destination => _session.RequestFastTravel(destination),
                MinimapTargetKind.Resource => _session.TeleportToResource(marker),
                MinimapTargetKind.CatalogPoi => _session.TeleportToMapPoint(target.Position, target.Label, target.World),
                _ => false
            });
            _minimapStatus.Text = target.Kind == MinimapTargetKind.FastTravel
                ? _session.FastTravelStatus : _session.PalTravelStatus;
            _minimapStatus.ForeColor = success ? Success : Warning;
        }
        catch (Exception ex)
        {
            _minimapStatus.Text = $"Falha ao teleportar: {ex.Message}";
            _minimapStatus.ForeColor = Warning;
        }
        finally
        {
            _readingMinimap = false;
            _connectButton.Enabled = true;
            _minimapRefresh.Enabled = _session.IsAttached && _session.RegistryAvailable;
            if (_session.IsAttached) _timer.Start();
            _minimapSurface.Enabled = true;
            RefreshMinimapFrame(force: false);
            UpdateMinimapSelection();
        }
    }

    private void TravelToSelectedDestination()
    {
        if (_fastTravelSelector.SelectedItem is not FastTravelDestination destination)
        {
            _fastTravelStatus.Text = "Selecione um destino da lista.";
            _fastTravelStatus.ForeColor = Warning;
            return;
        }

        _travelButton.Enabled = false;
        try
        {
            var succeeded = _session.RequestFastTravel(destination);
            _fastTravelStatus.Text = _session.FastTravelStatus;
            _fastTravelStatus.ForeColor = succeeded ? Success : Warning;
        }
        catch (Exception ex)
        {
            _fastTravelStatus.Text = $"Falha ao solicitar a viagem: {ex.Message}";
            _fastTravelStatus.ForeColor = Warning;
        }
        finally
        {
            _travelButton.Enabled = _session.HasPlayer && _fastTravelSelector.SelectedItem is FastTravelDestination;
        }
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

    private void ApplyWorkSuitabilities()
    {
        if (_selectedWorkPal is not { } selected)
        {
            _workEditorStatus.Text = "Selecione um Pal da equipe antes de aplicar as altera\u00e7\u00f5es.";
            _workEditorStatus.ForeColor = Warning;
            return;
        }

        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _workEditorStatus.Text = "O personagem n\u00e3o est\u00e1 dispon\u00edvel. Conecte ao mundo e atualize a equipe.";
            _workEditorStatus.ForeColor = Warning;
            return;
        }

        var ranks = _workLevelInputs.Select(input => decimal.ToInt32(input.Value)).ToArray();
        _refreshPalsButton.Enabled = false;
        try
        {
            if (!_session.ApplyWorkSuitability(selected, ranks))
            {
                _workEditorStatus.Text = _session.WorkSuitabilityStatus;
                _workEditorStatus.ForeColor = Warning;
                return;
            }

            var appliedStatus = _session.WorkSuitabilityStatus;
            RequestPalList();
            _workEditorStatus.Text = appliedStatus;
            _workEditorStatus.ForeColor = Success;
        }
        catch (Exception exception)
        {
            _workEditorStatus.Text = $"Erro ao aplicar as aptid\u00f5es: {exception.Message}";
            _workEditorStatus.ForeColor = Warning;
        }
        finally
        {
            UpdateWorkApplyButton();
            _refreshPalsButton.Enabled = _session.IsAttached && _session.RegistryAvailable;
        }
    }

    private void RequestAttributePalList()
    {
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            SetPalAttributesStatus("Conecte o trainer ao personagem em um mundo solo antes de atualizar.", Warning);
            return;
        }

        var previousAddress = _selectedAttributePal?.Address;
        _refreshAttributePalsButton.Enabled = false;
        try
        {
            if (!_session.TryListTeamPals(out var pals))
            {
                _attributePalSelector.Items.Clear();
                SelectAttributePal(null);
                SetPalAttributesStatus(_session.WorkSuitabilityStatus, Warning);
                return;
            }

            var list = pals.ToList();
            _attributePalSelector.BeginUpdate();
            try
            {
                _attributePalSelector.Items.Clear();
                foreach (var pal in list)
                    _attributePalSelector.Items.Add(pal);
                var restoreIndex = previousAddress is null ? -1 : list.FindIndex(pal => pal.Address == previousAddress);
                _attributePalSelector.SelectedIndex = restoreIndex >= 0 ? restoreIndex : list.Count > 0 ? 0 : -1;
            }
            finally
            {
                _attributePalSelector.EndUpdate();
            }

            SelectAttributePal(_attributePalSelector.SelectedItem as WorkSuitabilityPal);
            if (list.Count == 0)
                SetPalAttributesStatus("Nenhum Pal da equipe foi encontrado.", Warning);
        }
        catch (Exception exception)
        {
            _attributePalSelector.Items.Clear();
            SelectAttributePal(null);
            SetPalAttributesStatus($"Erro ao atualizar a equipe: {exception.Message}", Warning);
        }
        finally
        {
            _refreshAttributePalsButton.Enabled = _session.IsAttached && _session.RegistryAvailable;
        }
    }

    private void SelectAttributePal(WorkSuitabilityPal? selected)
    {
        _selectedAttributePal = selected;
        _palAttributeValuesLoaded = false;
        SetPalAttributeInputsEnabled(false);
        if (selected is null)
        {
            SetPalAttributeCurrentLabels(null);
            UpdatePalAttributesApplyButton();
            return;
        }

        try
        {
            if (!_session.TryReadPalAttributes(selected, out var values))
            {
                SetPalAttributeCurrentLabels(null);
                SetPalAttributesStatus(_session.PalAttributeStatus, Warning);
                UpdatePalAttributesApplyButton();
                return;
            }

            _palLevelInput.Value = values.Level;
            _palExperienceInput.Value = values.Experience;
            _palHpTalentInput.Value = values.Hp;
            _palMeleeTalentInput.Value = values.Melee;
            _palShotTalentInput.Value = values.Shot;
            _palDefenseTalentInput.Value = values.Defense;
            _palStarsInput.Value = values.Stars ?? 0;
            SetPalAttributeCurrentLabels(values);
            SetPalAttributeInputsEnabled(true);
            _palStarsInput.Enabled = values.Stars.HasValue;
            _palAttributeValuesLoaded = true;
            SetPalAttributesStatus(_session.PalAttributeStatus, TextMuted);
        }
        catch (Exception exception)
        {
            SetPalAttributeCurrentLabels(null);
            SetPalAttributesStatus($"Erro ao ler os atributos: {exception.Message}", Warning);
        }
        UpdatePalAttributesApplyButton();
    }

    private void ApplyPalAttributes()
    {
        if (_selectedAttributePal is not { } selected || !_session.IsAttached || !_session.HasPlayer)
        {
            SetPalAttributesStatus("Selecione um Pal da equipe e conecte ao mundo solo.", Warning);
            return;
        }

        _applyPalAttributesButton.Enabled = false;
        try
        {
            var target = new PalAttributeValues(
                decimal.ToByte(_palLevelInput.Value),
                decimal.ToInt64(_palExperienceInput.Value),
                decimal.ToByte(_palHpTalentInput.Value),
                decimal.ToByte(_palMeleeTalentInput.Value),
                decimal.ToByte(_palShotTalentInput.Value),
                decimal.ToByte(_palDefenseTalentInput.Value),
                _palStarsInput.Enabled ? decimal.ToByte(_palStarsInput.Value) : null);
            if (!_session.ApplyPalAttributes(selected, target))
            {
                SetPalAttributesStatus(_session.PalAttributeStatus, Warning);
                return;
            }

            SelectAttributePal(selected);
            SetPalAttributesStatus(_session.PalAttributeStatus, Success);
        }
        catch (Exception exception)
        {
            SetPalAttributesStatus($"Erro ao aplicar os atributos: {exception.Message}", Warning);
        }
        finally
        {
            UpdatePalAttributesApplyButton();
        }
    }

    private void SetPalAttributeInputsEnabled(bool enabled)
    {
        _palLevelInput.Enabled = _session.RegistryAvailable && enabled;
        _palExperienceInput.Enabled = _session.RegistryAvailable && enabled;
        _palHpTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palMeleeTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palShotTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palDefenseTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palStarsInput.Enabled = _session.RegistryAvailable && enabled;
    }

    private void SetPalAttributeCurrentLabels(PalAttributeValues? values)
    {
        _palLevelCurrent.Text = values is { } value ? value.Level.ToString() : "—";
        _palExperienceCurrent.Text = values is { } exp ? exp.Experience.ToString("N0") : "—";
        _palHpTalentCurrent.Text = values is { } hp ? hp.Hp.ToString() : "—";
        _palMeleeTalentCurrent.Text = values is { } melee ? melee.Melee.ToString() : "—";
        _palShotTalentCurrent.Text = values is { } shot ? shot.Shot.ToString() : "—";
        _palDefenseTalentCurrent.Text = values is { } defense ? defense.Defense.ToString() : "—";
        _palStarsCurrent.Text = values?.Stars is { } stars ? stars.ToString() : "—";
    }

    private void SetPalAttributesStatus(string message, Color color)
    {
        _palAttributesStatus.Text = message;
        _palAttributesStatus.ForeColor = color;
    }

    private void UpdatePalAttributesApplyButton()
    {
        var enabled = _session.IsAttached && _session.RegistryAvailable && _selectedAttributePal is not null && _palAttributeValuesLoaded;
        _applyPalAttributesButton.Enabled = _session.RegistryAvailable && enabled;
        _applyPalAttributesButton.BackColor = enabled ? Accent : CardRaised;
        _applyPalAttributesButton.ForeColor = enabled ? Background : TextMuted;
        _applyPalAttributesButton.BorderColor = enabled ? Accent : Border;
        _applyPalAttributesButton.BorderWidth = enabled ? 0 : 1;
        _applyPalAttributesButton.HoverColor = enabled ? Color.FromArgb(195, 170, 255) : Color.FromArgb(42, 46, 62);
    }

    private void UpdateWorkEditorSelection(WorkSuitabilityPal? selected)
    {
        _selectedWorkPal = selected;
        for (var index = 0; index < _workLevelInputs.Count; index++)
        {
            var input = _workLevelInputs[index];
            if (selected is null)
            {
                _workCurrentLabels[index].Text = "-";
                input.Minimum = 0;
                input.Value = 0;
                input.Enabled = false;
                continue;
            }

            var current = Math.Clamp(selected.WorkLevels[index], 0, 10);
            var minimum = Math.Clamp(selected.MinimumLevel(index), 0, current);
            if (!selected.WorkAvailable[index])
            {
                _workCurrentLabels[index].Text = "—";
                input.Minimum = 0;
                input.Value = 0;
                input.Enabled = false;
                continue;
            }
            _workCurrentLabels[index].Text = $"{current}  ->";
            input.Minimum = minimum;
            input.Value = Math.Clamp(current, minimum, 10);
            input.Enabled = true;
        }
        UpdateWorkApplyButton();
    }

    private void UpdateWorkApplyButton()
    {
        var canApply = _session.IsAttached && _session.RegistryAvailable && _selectedWorkPal is not null;
        _applyWorkButton.Enabled = canApply;
        _applyWorkButton.BackColor = canApply ? Accent : CardRaised;
        _applyWorkButton.ForeColor = canApply ? Background : TextMuted;
        _applyWorkButton.BorderColor = canApply ? Accent : Border;
        _applyWorkButton.BorderWidth = canApply ? 0 : 1;
        _applyWorkButton.HoverColor = canApply ? Color.FromArgb(195, 170, 255) : Color.FromArgb(42, 46, 62);
    }
    private void ConnectButton_MouseLeave(object? sender, EventArgs e) =>
        _connectButton.BackColor = _session.IsAttached ? CardRaised : Accent;

    private void ConnectButton_MouseEnter(object? sender, EventArgs e) =>
        _connectButton.BackColor = _session.IsAttached ? Color.FromArgb(42, 44, 58) : Color.FromArgb(190, 155, 255);

    private static Label MakeLabel(string text, float size, FontStyle style, Color color) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", size, style),
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoEllipsis = true
    };
}

internal sealed class FeatureSwitch : Control
{
    private static readonly Color AccentColor = Color.FromArgb(168, 128, 255);
    private bool _checked;
    private readonly string _title;
    private readonly string _description;
    private string? _status;
    private bool _hovered;
    public event EventHandler? DetailChanged;
    private string _query = "";
    public void Highlight(string query) { _query = query; Invalidate(); }
    private bool Confirmed => _status == "Ignorar sobreposição está ativo." ||
        (_status?.StartsWith(_title + " aplicada a ", StringComparison.Ordinal) ?? false) ||
        (_status?.StartsWith(_title + " ativa em ", StringComparison.Ordinal) ?? false);
    private string Detail => Confirmed ? "✓ Ativo" : _status ?? _description;
    public int RequiredHeight()
    {
        if (_status == null) return LogicalToDeviceUnits(38);
        using var font = new Font("Segoe UI", 8F);
        int h = TextRenderer.MeasureText(Detail, font, new Size(Math.Max(1, Width - 60), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        return Math.Max(LogicalToDeviceUnits(38), LogicalToDeviceUnits(22) + h);
    }
    public void SetStatus(string? value)
    {
        if (_status == value) return;
        _status = value;
        AccessibleDescription = value ?? _description; DetailChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    private bool _showDescription = true;
    public event EventHandler? ValueChanged;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowDescription
    {
        get => _showDescription;
        set
        {
            if (_showDescription == value) return;
            _showDescription = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public FeatureSwitch(string title, string description, string number)
    {
        _title = title;
        _description = description;
        AccessibleDescription = description;
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Height = 42;
        TabStop = true;
        AccessibleRole = AccessibleRole.CheckButton;
        AccessibleName = title;
        AccessibleDefaultActionDescription = "Alternar recurso";
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Enabled && e.KeyCode is Keys.Space or Keys.Enter)
        {
            Checked = !Checked;
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnClick(EventArgs e)
    {
        if (Enabled) Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var opacity = Enabled ? 1f : 0.72f;

        using var titleFont = new Font("Segoe UI", 9.2F, FontStyle.Bold);
        using var descFont = new Font("Segoe UI", 8F);

        using var titleBrush = new SolidBrush(Color.FromArgb((int)(opacity * 255), 240, 239, 247));
        using var descBrush = new SolidBrush(Color.FromArgb((int)(opacity * 255), 156, 162, 180));
        if (Enabled && (_hovered || Checked || Focused))
        {
            using var fill = new SolidBrush(Color.FromArgb(_hovered ? 40 : 24, AccentColor));
            e.Graphics.FillRoundedRectangle(fill, ClientRectangle, 7);
        }
        if (Checked && Enabled)
        {
            using var indicator = new SolidBrush(AccentColor);
            e.Graphics.FillRectangle(indicator, 0, 4, 3, Math.Max(1, Height - 8));
        }
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle, AccentColor, BackColor);
        var showDetail = _showDescription || _status != null;
        var titleY = showDetail ? 0 : Math.Max(0, (Height - (int)Math.Ceiling(titleFont.GetHeight(e.Graphics))) / 2);
        
        TextRenderer.DrawText(e.Graphics, _title, titleFont, new Rectangle(6, titleY, Math.Max(1, Width - 54), Height - titleY), titleBrush.Color, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        int hit = _query.Length == 0 ? -1 : System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(_title, _query,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);
        if (hit >= 0 && hit + _query.Length <= _title.Length)
        {
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            int left = 6 + TextRenderer.MeasureText(e.Graphics, _title[..hit], titleFont, Size.Empty, flags).Width;
            TextRenderer.DrawText(e.Graphics, _title.Substring(hit, _query.Length), titleFont, new Point(left, titleY), AccentColor, flags);
        }
        if (showDetail)
            TextRenderer.DrawText(e.Graphics, Detail, descFont, new Rectangle(6, LogicalToDeviceUnits(18), Math.Max(1, Width - 60), Math.Max(1, Height - LogicalToDeviceUnits(18))), Confirmed ? AccentColor : descBrush.Color, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        var track = new Rectangle(Math.Max(0, Width - 43), Math.Max(0, (Height - 21) / 2), 40, 21);
        using var trackBrush = new SolidBrush(_checked
            ? Color.FromArgb((int)(opacity * 255), AccentColor)
            : Color.FromArgb((int)(opacity * 255), 65, 69, 84));
        e.Graphics.FillRoundedRectangle(trackBrush, track, 11);
        using var knobBrush = new SolidBrush(Color.White);
        var knobX = _checked ? track.Right - 18 : track.Left + 3;
        e.Graphics.FillEllipse(knobBrush, knobX, track.Top + 3, 15, 15);
    }
}

internal sealed class PremiumButton : Button
{
    private Color _borderColor = Color.Transparent;
    private Color _hoverColor = Color.Empty;
    private int _borderWidth;
    private bool _accentIndicator;
    private NavigationGlyph? _navigationGlyph;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get => _borderColor; set { _borderColor = value; FlatAppearance.BorderColor = value; } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color HoverColor { get => _hoverColor; set { _hoverColor = value; FlatAppearance.MouseOverBackColor = value; FlatAppearance.MouseDownBackColor = value; } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int BorderWidth { get => _borderWidth; set { _borderWidth = value; FlatAppearance.BorderSize = value; } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool AccentIndicator { get => _accentIndicator; set { _accentIndicator = value; Invalidate(); } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public NavigationGlyph? Glyph { get => _navigationGlyph; set { _navigationGlyph = value; Invalidate(); } }

    public PremiumButton()
    {
        AccessibleRole = AccessibleRole.PushButton;
        TabStop = true;
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.FromArgb(29, 33, 46);
        ForeColor = Color.FromArgb(247, 247, 251);
        Font = new Font("Segoe UI", 9F, FontStyle.Bold);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!Enabled && _navigationGlyph is null)
        {
            e.Graphics.Clear(Color.FromArgb(38, 43, 57));
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.FromArgb(165, 174, 193),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        if (_navigationGlyph is NavigationGlyph glyph && Width > 35 && Height > 16)
            DrawNavigationGlyph(e.Graphics, glyph, new Point(17, (Height - 16) / 2),
                _accentIndicator ? Color.FromArgb(205, 185, 255) : Color.FromArgb(156, 164, 185));

        if (_accentIndicator && Width > 4 && Height > 12)
        {
            using var indicator = new SolidBrush(Color.FromArgb(220, 157, 132, 255));
            e.Graphics.FillRoundedRectangle(indicator, new Rectangle(3, 8, 3, Height - 16), 2);
        }

        if (Focused && Enabled && Width > 4 && Height > 4)
        {
            using var focusPen = new Pen(Color.FromArgb(190, 157, 132, 255));
            e.Graphics.DrawRoundedBorder(focusPen, new Rectangle(1, 1, Width - 3, Height - 3), 5);
        }
    }

    private static void DrawNavigationGlyph(Graphics graphics, NavigationGlyph glyph, Point origin, Color color)
    {
        using var pen = new Pen(color, 1.6F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        var x = origin.X;
        var y = origin.Y;
        switch (glyph)
        {
            case NavigationGlyph.Overview:
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 1, y + 1, 6, 6), 1);
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 9, y + 1, 6, 6), 1);
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 1, y + 9, 6, 6), 1);
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 9, y + 9, 6, 6), 1);
                break;
            case NavigationGlyph.Inventory:
                graphics.DrawRectangle(pen, x + 2, y + 4, 12, 10);
                graphics.DrawLine(pen, x + 2, y + 7, x + 14, y + 7);
                graphics.DrawLine(pen, x + 6, y + 4, x + 8, y + 7);
                graphics.DrawLine(pen, x + 10, y + 4, x + 8, y + 7);
                break;
            case NavigationGlyph.Travel:
                graphics.DrawEllipse(pen, x + 3, y + 1, 10, 10);
                graphics.DrawEllipse(pen, x + 6, y + 4, 4, 4);
                graphics.DrawLine(pen, x + 4, y + 9, x + 8, y + 15);
                graphics.DrawLine(pen, x + 12, y + 9, x + 8, y + 15);
                break;
            case NavigationGlyph.Experience:
                graphics.DrawLine(pen, x + 2, y + 14, x + 2, y + 2);
                graphics.DrawLine(pen, x + 2, y + 14, x + 15, y + 14);
                graphics.DrawLines(pen, [new Point(x + 4, y + 11), new Point(x + 7, y + 8),
                    new Point(x + 10, y + 10), new Point(x + 14, y + 4)]);
                break;
            case NavigationGlyph.Aptitudes:
                graphics.DrawRectangle(pen, x + 1, y + 5, 14, 9);
                graphics.DrawLine(pen, x + 5, y + 5, x + 5, y + 3);
                graphics.DrawLine(pen, x + 5, y + 3, x + 11, y + 3);
                graphics.DrawLine(pen, x + 11, y + 3, x + 11, y + 5);
                graphics.DrawLine(pen, x + 1, y + 8, x + 15, y + 8);
                break;
            case NavigationGlyph.Attributes:
                graphics.DrawLine(pen, x + 3, y + 2, x + 3, y + 14);
                graphics.DrawLine(pen, x + 8, y + 2, x + 8, y + 14);
                graphics.DrawLine(pen, x + 13, y + 2, x + 13, y + 14);
                graphics.DrawEllipse(pen, x + 1, y + 5, 4, 4);
                graphics.DrawEllipse(pen, x + 6, y + 9, 4, 4);
                graphics.DrawEllipse(pen, x + 11, y + 3, 4, 4);
                break;
            case NavigationGlyph.Passives:
                var points = new PointF[10];
                for (var i = 0; i < points.Length; i++)
                {
                    var angle = -Math.PI / 2 + i * Math.PI / 5;
                    var radius = i % 2 == 0 ? 7.2F : 3.3F;
                    points[i] = new PointF(x + 8 + MathF.Cos((float)angle) * radius,
                        y + 8 + MathF.Sin((float)angle) * radius);
                }
                graphics.DrawPolygon(pen, points);
                break;
            case NavigationGlyph.ActiveSkills:
                graphics.DrawLine(pen, x + 2, y + 14, x + 14, y + 14);
                graphics.DrawLine(pen, x + 4, y + 12, x + 4, y + 8);
                graphics.DrawLine(pen, x + 8, y + 12, x + 8, y + 4);
                graphics.DrawLine(pen, x + 12, y + 12, x + 12, y + 1);
                break;
            case NavigationGlyph.Minimap:
                graphics.DrawEllipse(pen, x + 1, y + 1, 14, 14);
                graphics.DrawLine(pen, x + 8, y + 2, x + 8, y + 14);
                graphics.DrawLine(pen, x + 2, y + 8, x + 14, y + 8);
                graphics.DrawEllipse(pen, x + 6, y + 6, 4, 4);
                break;
        }
    }
}

internal sealed class RoundedPanel : Panel
{
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color FillColor { get; set; } = Color.FromArgb(22, 23, 32);
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int Radius { get; set; } = 14;

    public RoundedPanel()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        DoubleBuffered = true;
        BackColor = Color.Transparent;
        ResizeRedraw = true;
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        if (Width < 2 || Height < 2) return;
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        base.OnPaintBackground(e);
        using var path = CreatePath(new Rectangle(0, 0, Width - 1, Height - 1), Radius);
        using var brush = new SolidBrush(FillColor);
        e.Graphics.FillPath(brush, path);
        using var pen = new Pen(Color.FromArgb(50, 58, 67, 88));
        e.Graphics.DrawPath(pen, path);
    }

    private static GraphicsPath CreatePath(Rectangle bounds, int radius)
    {
        var diameter = Math.Min(radius * 2, Math.Min(bounds.Width, bounds.Height));
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics graphics, Brush brush, Rectangle bounds, int radius)
    {
        using var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        graphics.FillPath(brush, path);
    }

    public static void DrawRoundedBorder(this Graphics graphics, Pen pen, Rectangle bounds, int radius)
    {
        using var path = new GraphicsPath();
        var diameter = radius * 2;
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        graphics.DrawPath(pen, path);
    }
}
