using System.Numerics;

namespace TrainerMenuExternal;
internal sealed partial class MainForm : IDisposable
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
    private readonly CommandState _connectButton = new();
    private readonly TextState _connectionTitle = new() { ForeColor = TextMain };
    private readonly TextState _connectionDetails = new();
    private readonly TextState _statusPill = new();
    private readonly TextState _footerStatus = new();
    private readonly FeatureState _staminaSwitch = new("Stamina infinita", "Energia sempre disponível", "01");
    private readonly FeatureState _invulnerabilitySwitch = new("Invulnerabilidade", "Proteção contra dano", "02");
    private readonly FeatureState _speedSwitch = new("Velocidade", "Controle o ritmo de movimento", "03");
    private readonly FeatureState _hungerSwitch = new("Sem fome", "Saciedade no máximo", "04");
    private readonly FeatureState _buildMaterialsSwitch = new("Construção livre", "Zera os custos de construção", "05");
    private readonly FeatureState _captureSwitch = new("Captura 100%", "Qualquer esfera em alvo válido", "06");
    private readonly FeatureState _instantBuildSwitch = new("Construção instantânea", "Conclui ao posicionar", "07");
    private readonly FeatureState _ignoreBuildOverlapSwitch = new("Ignorar sobreposição", "Ignora o bloqueio por sobreposição ao posicionar peças", "23");
    private readonly FeatureState _freeCraftSwitch = new("Fabricação livre", "Receitas sem ingredientes", "08");
    private readonly FeatureState _instantCraftSwitch = new("Fabricação instantânea", "Receita instantânea", "09");
    private readonly FeatureState _revealMapSwitch = new("Revelar mapa", "Oculta a névoa do mapa (M)", "10");
    private readonly FeatureState _locateChestsSwitch = new("ESP de baús", "Direção e distância na tela", "11");
    private readonly FeatureState _ignoreChestKeysSwitch = new("Baús sem chave", "Baús comuns do mundo aberto", "12");
    private readonly FeatureState _locateResourcesSwitch = new("ESP de recursos", "Pontos de coleta no mundo", "19");
    private readonly ChoiceState _resourceEspFilter = new();
    private readonly FeatureState _palEspSwitch = new("Pal ESP", "Visualizar Pals selvagens", "20");
    private readonly FeatureState _luckyPalEspSwitch = new("Lucky Pal ESP", "Indicadores para Pals raros", "21");
    private readonly FeatureState _alphaPalEspSwitch = new("Alpha Pal ESP", "Localizar Pals Alpha", "22");
    private readonly FeatureState _palCareSwitch = new("Pals sem fome", "Equipe com fome e sanidade no máximo", "13");
    private readonly CommandState _reviveDownedPalsButton = new();
    private readonly TextState _palReviveStatus = new();
    private readonly CommandState _recoverPlayerNeedsButton = new();
    private readonly TextState _playerNeedsStatus = new();
    private readonly TextState _mapStatus = new();
    private readonly TextState _captureStatus = new();
    private readonly FeatureState _jumpSwitch = new("Pulo alto", "Aumenta a altura do salto", "17");
    private readonly FeatureState _noWeightLimitSwitch = new("Peso ilimitado", "Sem limite de carga", "18");
    private readonly NumberState _speedInput = CreateMovementInput("Multiplicador de velocidade");
    private readonly NumberState _jumpInput = CreateMovementInput("Multiplicador da altura do pulo");
    private readonly DesktopTimer _timer = new() { Interval = 250 };
    private readonly DesktopTimer _overlayTimer = new() { Interval = 50 };
    private readonly ChestOverlay _chestOverlay = new();
    private readonly ChoiceState _palSelector = new();
    private readonly CommandState _refreshPalsButton = new();
    private readonly CommandState _applyWorkButton = new() { Enabled = false };
    private readonly TextState _workEditorStatus = new();
    private readonly List<NumberState> _workLevelInputs = [];
    private readonly List<TextState> _workCurrentLabels = [];
    private WorkSuitabilityPal? _selectedWorkPal;
    private readonly ChoiceState _attributePalSelector = new();
    private readonly CommandState _refreshAttributePalsButton = new();
    private readonly CommandState _applyPalAttributesButton = new();
    private readonly TextState _palAttributesStatus = new();
    private readonly NumberState _palLevelInput = new("Nível do Pal", 1, PalAttributeEditor.MaximumPalLevel) { Enabled = false };
    private readonly NumberState _palExperienceInput = new("EXP do Pal", 0, 9223372036854775807M) { Enabled = false };
    private readonly NumberState _palHpTalentInput = new("Potencial de HP", 0, 100) { Enabled = false };
    private readonly NumberState _palMeleeTalentInput = new("Potencial de ataque corpo a corpo", 0, 100) { Enabled = false };
    private readonly NumberState _palShotTalentInput = new("Potencial de ataque à distância", 0, 100) { Enabled = false };
    private readonly NumberState _palDefenseTalentInput = new("Potencial de defesa", 0, 100) { Enabled = false };
    private readonly TextState _palLevelCurrent = new();
    private readonly TextState _palExperienceCurrent = new();
    private readonly TextState _palHpTalentCurrent = new();
    private readonly TextState _palMeleeTalentCurrent = new();
    private readonly TextState _palShotTalentCurrent = new();
    private readonly TextState _palDefenseTalentCurrent = new();
    private readonly TextState _palStarsCurrent = new();
    private readonly NumberState _palStarsInput = new("Estrelas do condensador", 0, PalAttributeEditor.MaximumStars) { Enabled = false };
    private WorkSuitabilityPal? _selectedAttributePal;
    private bool _palAttributeValuesLoaded;
    private readonly NumberState _technologyPointsInput = new("pontos de tecnologia", 0, 999999) { Enabled = false };
    private readonly NumberState _ancientTechnologyPointsInput = new("pontos de tecnologia antiga", 0, 999999) { Enabled = false };
    private readonly TextState _technologyPointsCurrent = new();
    private readonly TextState _ancientTechnologyPointsCurrent = new();
    private readonly TextState _technologyPointsStatus = new();
    private readonly CommandState _readTechnologyPointsButton = new();
    private readonly CommandState _applyTechnologyPointsButton = new();
    private bool _technologyPointsLoaded;
    private readonly InputState _inventoryItemSearch = new();
    private readonly ChoiceState _inventoryItemCategoryFilter = new();
    private readonly List<string> _inventoryCategoryIds = [];
    private readonly ChoiceState _inventoryItemList = new();
    private readonly ToggleState _inventoryAddOperation = CreateInventoryOperationOption("Adicionar");
    private readonly ToggleState _inventoryRemoveOperation = CreateInventoryOperationOption("Remover");
    private readonly ToggleState _inventorySetTotalOperation = CreateInventoryOperationOption("Definir total");
    private readonly NumberState _inventoryItemCountInput = new("Quantidade", 0, 9999, 1) { Enabled = false };
    private readonly CommandState _addInventoryItemButton = new();
    private readonly TextState _inventoryItemStatus = new();
    private readonly TextState _inventoryItemSelected = new();
    private readonly TextState _inventoryItemSelectedCategory = new();
    private readonly TextState _inventoryItemSelectedId = new();
    private readonly TextState _inventoryItemCatalogStatus = new();
    private readonly ChoiceState _fastTravelSelector = new() { Enabled = false };
    private readonly CommandState _refreshFastTravelButton = new();
    private readonly CommandState _travelButton = new();
    private readonly TextState _fastTravelStatus = new();
    private readonly MinimapSurface _minimapSurface = new();
    private readonly InputState _minimapSearch = new() { PlaceholderText = "Buscar ponto, minério ou Pal..." };
    private readonly ToggleState _minimapTravelFilter = new() { Text = "Viagem rápida", Checked = true };
    private readonly ToggleState _minimapResourceFilterEnabled = new() { Text = "Recursos e minérios", Checked = true };
    private readonly ToggleState _minimapPalFilter = new() { Text = "Pals selvagens" };
    private readonly ChoiceState _minimapResourceFilter = new();
    private readonly CommandState _minimapRefresh = new();
    private readonly CommandState _minimapAction = new();
    private readonly CommandState _focusPlayer = new();
    private readonly CommandState _focusDestination = new();
    private readonly CommandState _minimapResetView = new();
    private readonly TextState _minimapSelection = new();
    private readonly TextState _minimapStatus = new();
    private readonly Dictionary<string, ToggleState> _minimapLayerFilters = new(StringComparer.OrdinalIgnoreCase);
    private FastTravelDestination[] _minimapDestinations = [];
    private ILookup<string, MinimapPoi>? _minimapCatalog;
    private IReadOnlyList<EspMarker>? _lastMinimapMarkers;
    private Vector3? _lastMinimapPlayer;
    private ulong? _lastMinimapWorld;
    private bool _loadingMinimapCatalog;
    private readonly List<MinimapTarget> _minimapStaticTargets = [];
    private bool _travelBusy;
    private bool _closeAfterTravel;
    private readonly FeatureState _experienceMultiplierSwitch = new("Multiplicador de EXP", "Aplica ao personagem e aos Pals da equipe", "14");
    private readonly NumberState _experienceMultiplierInput = new("EXP geral", 1, 900000, 2, 0.25M, 2) { Enabled = false };
    private readonly FeatureState _playerExperienceSwitch = new("Somente personagem", "Substitui a taxa geral para o personagem", "15");
    private readonly FeatureState _partyExperienceSwitch = new("Somente Pals da equipe", "Substitui a taxa geral para os Pals da equipe", "16");
    private readonly NumberState _playerExperienceInput = new("EXP do personagem", 1, 900000, 2, 0.25M, 2) { Enabled = false };
    private readonly NumberState _partyExperienceInput = new("EXP da equipe", 1, 900000, 2, 0.25M, 2) { Enabled = false };
    private readonly ToggleState _maximumExperience = new();
    private readonly ToggleState _maximumPlayerExperience = new();
    private readonly ToggleState _maximumPartyExperience = new();
    private readonly TextState _experienceSummary = new();
    private readonly TextState _experienceMultiplierStatus = new();
    public string Text => "PalTrainer | Palworld 27405241 | Prévia com recursos limitados";
    public bool IsDisposed { get; private set; }
    public void Dispose()
    {
        if (IsDisposed) return;
        IsDisposed = true;
        _updateOperation?.Cancel();
        _clockRenewal.Dispose();
        _boxKeys.Dispose();
        _overlayTimer.Dispose();
        _timer.Dispose();
        _chestOverlay.Dispose();
        _session.Dispose();
    }

    public MainForm() : this(null) { }

    internal MainForm(string? baseNamesDirectory)
    {
        _baseNames = new BaseNames(baseNamesDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrainerMenu", "BaseNames"));
        InitializePlayer();
        InitializeMap();
        InitializeClock();
        InitializeTeam();
        InitializeAttacks();
        InitializePassives();
        InitializeInventory();
        InitializeWild();
        InitializeStorage();
        InitializeUpdates();
        InitializeSecurity();
        _connectButton.Click += ConnectButton_Click;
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
        RefreshState();
        MountPresentation();
        _timer.Start();
    }
    private bool IsMapPageActive => _pageIndex == 8;
    private void ShowPage(int pageIndex)
    {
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

    private static string SearchTerm(string text)
    {
        var term = text.Trim();
        return term.Equals("fôlego", StringComparison.OrdinalIgnoreCase) || term.Equals("folego", StringComparison.OrdinalIgnoreCase)
            ? "stamina" : term;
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
}
