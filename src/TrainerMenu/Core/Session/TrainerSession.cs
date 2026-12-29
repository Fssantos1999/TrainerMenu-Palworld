namespace TrainerMenuExternal;

using System.Numerics;

internal sealed partial class TrainerSession : IDisposable
{
    private MemoryReader? _memory;
    private ulong _gWorldStorage;
    private ulong _player;
    private ulong _playerWorld;
    private bool _playerSuspended;
    private ulong _parameterComponent;
    private ulong _individualParameter;
    private ulong _movementComponent;
    private byte _originalStamina;
    private byte _originalInvulnerable;
    private readonly MovementMultiplier _walkSpeed = new(GameProfile.MovementMaxWalkSpeed);
    private readonly MovementMultiplier _jumpHeight = new(GameProfile.MovementJumpZVelocity);
    private float _originalFullStomach;
    private bool _fullStomachWasChanged;
    private readonly BuildMaterials _buildMaterials = new();
    private readonly BuildMaterials _instantBuild = new(instant: true);
    private readonly BuildOverlap _buildOverlap = new();
    private readonly CaptureChance _captureChance = new();
    private readonly FreeCrafting _freeCrafting = new();
    private readonly InstantCrafting _instantCrafting = new();
    private readonly MapReveal _mapReveal = new();
    private readonly WorldChests _worldChests = new();
    private readonly WorldEspLocator _worldEspLocator = new();
    private readonly PalCare _palCare = new();
    private readonly PalReviveEditor _palReviveEditor = new();
    private readonly PlayerNeedsEditor _playerNeedsEditor = new();
    private readonly StaminaEditor _staminaEditor = new();
    private readonly NoWeightLimit _noWeightLimit = new();
    private readonly WorkSuitabilityMemoryEditor _workSuitabilityEditor = new();
    private readonly PalAttributeEditor _palAttributeEditor = new();
    private readonly TechnologyPointsEditor _technologyPointsEditor = new();
    private readonly InventoryItemEditor _inventoryItemEditor = new();
    private readonly FastTravelEditor _fastTravelEditor = new();
    private readonly PalTravelEditor _palTravelEditor = new();
    public string PalTravelStatus => _palTravelEditor.Status;
    public string PalReviveStatus => _palReviveEditor.Status;
    public string PlayerNeedsStatus => _playerNeedsEditor.Status;
    public string? StaminaStatus => _staminaEditor.Status;
    public string? WeightLimitStatus => _noWeightLimit.Status;

    public bool ReviveDownedPals()
    {
        if (_memory is { } memory && TryGetPlayerComponents(out _, out _, out var individual, out _, out var controller))
            return _palReviveEditor.ReviveDownedParty(memory, _gWorldStorage, controller, individual);

        _palReviveEditor.Status = "Conecte ao personagem em um mundo solo para reviver os Pals caídos.";
        return false;
    }

    public bool RecoverPlayerNeeds()
    {
        if (_memory is { } memory && TryGetPlayerComponents(out _, out var component, out var individual, out _, out _))
        {
            var recovered = _playerNeedsEditor.Recover(memory, _gWorldStorage, component, individual);
            if (_fullStomachWasChanged &&
                memory.TryRead(individual + GameProfile.IndividualSaveParameter + GameProfile.SaveFullStomach, out float stomach) &&
                float.IsFinite(stomach) && stomach >= _originalFullStomach && stomach <= 100000)
                _originalFullStomach = stomach;
            return recovered;
        }

        _playerNeedsEditor.Reset();
        return false;
    }

    private ExperienceMultiplierBridge? _experienceMultiplierBridge;

    public string Status { get; private set; } = "Desconectado";
    public string? BuildMaterialsStatus => _buildMaterials.Status;
    public string? InstantBuildStatus => _instantBuild.Status;
    public string? BuildOverlapStatus => _buildOverlap.Status;
    public string? CaptureStatus => _captureChance.Status;
    public string? CraftingStatus => _freeCrafting.Status;
    public string? InstantCraftingStatus => _instantCrafting.Status;
    public string? MapRevealStatus => _mapReveal.Status;
    public string? ChestLocatorStatus => _worldChests.LocatorStatus;
    public string? ChestKeyStatus => _worldChests.KeyStatus;
    public string? WorldEspStatus => _worldEspLocator.Status;
    public string? PalCareStatus => _palCare.Status;
    public string WorkSuitabilityStatus => _workSuitabilityEditor.Status;
    public string PalAttributeStatus => _palAttributeEditor.Status;
    public string TechnologyPointsStatus => _technologyPointsEditor.Status;
    public string InventoryItemStatus => _inventoryItemEditor.Status;
    public string FastTravelStatus => _fastTravelEditor.Status;
    public string ExperienceMultiplierStatus => _experienceMultiplierBridge?.GetStatus() ??
        (!IsAttached ? "Conecte ao Palworld para usar o multiplicador de EXP."
            : "Ative uma taxa de EXP acima de 1× em mundo solo.");
    public int ProcessId => _memory?.ProcessId ?? 0;
    public string? GameExecutablePath => _memory?.ExecutablePath;
    public bool IsAttached => _memory?.IsOpen == true;
    internal bool ProcessCheckFailed { get; private set; }
    private bool _registrySupported;
    public bool RegistryAvailable => HasPlayer && _registrySupported;
    public bool ProfileAvailable => HasPlayer && _memory is not null && GameProfile.MatchesBuild(_memory);
    public bool HasPlayer => _player != 0 && !_playerSuspended;

    public bool Attach()
    {
        Detach();
        if (!MemoryReader.TryOpenPalworld(out var memory, out var status) || memory is null)
        {
            Status = status;
            return false;
        }

        try
        {
            if (!GWorldResolver.TryResolve(memory, out var storage, out status))
            {
                Status = status;
                return false;
            }

            _registrySupported = GameObjectRegistry.IsSupportedExecutable(memory);
            _gWorldStorage = storage;
            _memory = memory;
            Status = status;
            return true;
        }
        finally
        {
            if (_memory != memory) memory.Dispose();
        }
    }

    public void Update(bool infiniteStamina, bool invulnerable, bool speedEnabled, float speedMultiplier, bool noHunger,
        bool noBuildMaterials, ulong buildMapAddress, ulong buildTableAddress, bool guaranteedCapture, bool instantBuild,
        bool freeCrafting, bool instantCrafting, bool revealMap, bool locateChests, bool ignoreChestKeys,
        bool palCare = false, float playerExperienceMultiplier = 1.0f, float partyExperienceMultiplier = 1.0f,
        float jumpHeightMultiplier = 1.0f, bool noWeightLimit = false,
        bool locateResources = false, bool palEsp = false, bool luckyPalEsp = false, bool alphaPalEsp = false,
        string? resourceEspFilter = null, bool mapResources = false, string? mapResourceFilter = null,
        bool mapPals = false, bool mapLuckyPals = false, bool mapAlphaPals = false, bool ignoreBuildOverlap = false)
    {
        if (_memory is null)
        {
            return;
        }

        if (!_memory.IsRunning(out var error))
        {
            DetachCore(processUnavailable: true);
            ProcessCheckFailed = error != 0;
            Status = error == 0 ? "O jogo foi fechado." : $"Falha ao verificar o processo (Win32 {error}).";
            return;
        }

        var solo = _memory.TryRead(_gWorldStorage, out ulong expWorld) && Addressing.IsPlausible(expWorld) &&
                   _memory.TryRead(expWorld + GameProfile.WorldNetDriver, out ulong expNetDriver) && expNetDriver == 0;
        if (solo && (playerExperienceMultiplier > 1 || partyExperienceMultiplier > 1))
            _experienceMultiplierBridge ??= ExperienceMultiplierBridge.Create(_memory);
        _experienceMultiplierBridge?.Set(solo ? playerExperienceMultiplier : 1, solo ? partyExperienceMultiplier : 1);

        if (!TryGetPlayerComponents(out var pawn, out var parameters, out var individual, out var movement, out var controllerAddress))
        {
            LosePlayer("Personagem local ainda nao encontrado; carregue um mundo solo.", solo && expWorld == _playerWorld);
            return;
        }

        if (!solo || !_memory.TryRead(_gWorldStorage, out ulong activeWorld) || activeWorld != expWorld ||
            !_memory.TryRead(activeWorld + GameProfile.WorldNetDriver, out ulong activeNetDriver) || activeNetDriver != 0)
        {
            LosePlayer("Os controles de personagem estão disponíveis somente em mundo solo.");
            return;
        }

        var samePlayer = activeWorld == _playerWorld && pawn == _player;
        if (!TryReadFlags(_memory, parameters, out var staminaFlag, out var invulnerableFlag))
        {
            LosePlayer("Dados do personagem fora do esperado; escrita bloqueada.", samePlayer);
            return;
        }

        if (!samePlayer)
        {
            ClearPlayer();
            _staminaEditor.Reset();
            _playerWorld = activeWorld;
            _player = pawn;
        }
        if (parameters != _parameterComponent)
        {
            _parameterComponent = parameters;
            _originalStamina = staminaFlag;
            _originalInvulnerable = invulnerableFlag;
        }
        if (individual != _individualParameter)
        {
            _individualParameter = individual;
            _fullStomachWasChanged = false;
        }
        if (movement != _movementComponent)
        {
            _walkSpeed.Clear();
            _jumpHeight.Clear();
            _movementComponent = movement;
        }

        float fullStomach = 0;
        float maxFullStomach = 0;
        if ((noHunger || _fullStomachWasChanged) &&
            !TryReadStomach(_memory, individual, out fullStomach, out maxFullStomach))
        {
            LosePlayer("Dados de saciedade fora do esperado; escrita bloqueada.", suspend: true);
            return;
        }

        _playerSuspended = false;
        var invulnerableValue = invulnerable ? (byte)1 : _originalInvulnerable;

        if (noHunger)
        {
            if (!_fullStomachWasChanged) _originalFullStomach = fullStomach;
            if (_memory.TryWrite(individual + GameProfile.IndividualSaveParameter + GameProfile.SaveFullStomach, maxFullStomach))
                _fullStomachWasChanged = true;
        }
        else if (_fullStomachWasChanged)
        {
            if (_memory.TryWrite(individual + GameProfile.IndividualSaveParameter + GameProfile.SaveFullStomach, _originalFullStomach))
                _fullStomachWasChanged = false;
        }

        var staminaValue = infiniteStamina ? (byte)1 : _originalStamina;
        var staminaFlagConfirmed = _memory.TryWrite(_parameterComponent + GameProfile.ParameterInfiniteStamina, staminaValue) &&
            _memory.TryRead(_parameterComponent + GameProfile.ParameterInfiniteStamina, out byte appliedStaminaFlag) &&
            appliedStaminaFlag == staminaValue;
        _staminaEditor.Update(_memory, _gWorldStorage, _parameterComponent,
            infiniteStamina, staminaFlagConfirmed && infiniteStamina);
        _memory.TryWrite(_parameterComponent + GameProfile.ParameterInvulnerable, invulnerableValue);
        _walkSpeed.Update(_memory, movement, speedEnabled ? speedMultiplier : 1.0f);
        // At constant gravity, jump height scales with the square of the initial vertical speed.
        var jumpImpulse = MathF.Sqrt(Math.Clamp(jumpHeightMultiplier, 1.0f, MovementMultiplier.Maximum));
        _jumpHeight.Update(_memory, movement, jumpImpulse);
        _buildMaterials.Update(_memory, _gWorldStorage, noBuildMaterials, buildMapAddress, buildTableAddress);
        _instantBuild.Update(_memory, _gWorldStorage, instantBuild, buildMapAddress, buildTableAddress);
        _buildOverlap.Update(_memory, _gWorldStorage, ignoreBuildOverlap);
        _captureChance.Update(_memory, _gWorldStorage, guaranteedCapture);
        _freeCrafting.Update(_memory, _gWorldStorage, freeCrafting);
        _instantCrafting.Update(_memory, _gWorldStorage, instantCrafting);
        _mapReveal.Update(_memory, _gWorldStorage, revealMap);
        var needsWorldCamera = locateResources || palEsp || luckyPalEsp || alphaPalEsp;
        _worldChests.Update(_memory, _gWorldStorage, locateChests, ignoreChestKeys, needsWorldCamera);
        _worldEspLocator.Update(_memory, _gWorldStorage, pawn, locateResources, resourceEspFilter,
            palEsp, luckyPalEsp, alphaPalEsp, mapResources, mapResourceFilter,
            mapPals, mapLuckyPals, mapAlphaPals);
        _palCare.Update(_memory, _gWorldStorage, controllerAddress, individual, palCare);
        _noWeightLimit.Update(_memory, _gWorldStorage, controllerAddress, noWeightLimit);
        Status = "Conectado ao personagem local. Use somente em mundo solo.";
    }

    public void Detach() => DetachCore(processUnavailable: false);

    private void DetachCore(bool processUnavailable)
    {
        _wildChannel?.Dispose();
        _wildChannel = null;
        ReleaseNoClip();
        var memory = _memory;
        _worldEspLocator.Reset();
        try
        {
            _experienceMultiplierBridge?.Dispose();
            if (memory is null) return;
            if (processUnavailable || memory.HasExited) memory.Dispose();
            else RestorePlayer();
            _buildMaterials.Reset(memory);
            _instantBuild.Reset(memory);
            _buildOverlap.Reset(memory);
            _captureChance.Reset(memory);
            _freeCrafting.Reset(memory);
            _instantCrafting.Reset(memory);
            _mapReveal.Reset(memory, detaching: true);
            _worldChests.Reset(memory);
            _palCare.Reset(memory);
            _noWeightLimit.Reset(memory);
        }
        finally
        {
            _memory = null;
            if (memory?.IsOpen == true) memory.Dispose();
            _experienceMultiplierBridge = null;
            _registrySupported = false;
            ProcessCheckFailed = false;
            _gWorldStorage = 0;
            _palReviveEditor.Reset();
            _playerNeedsEditor.Reset();
            _staminaEditor.Reset();
            ClearPlayer();
            Status = _buildOverlap.Status ?? "Desconectado";
        }
    }

    public void Dispose() => Detach();

    public bool TryGetEspView(out EspMarker[] markers, out ChestCamera camera)
    {
        markers = [.. _worldChests.Markers.Select(position => new EspMarker(position, "Baú", Color.FromArgb(218, 186, 255))),
            .. _worldEspLocator.Snapshot()];
        camera = default;
        return _memory is not null && _worldChests.TryReadCamera(_memory, out camera);
    }

    public bool TryListTeamPals(out IReadOnlyList<WorkSuitabilityPal> pals)
    {
        pals = [];
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out var individual, out _, out var controller))
        {
            _workSuitabilityEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _workSuitabilityEditor.TryListPals(_memory, _gWorldStorage, controller, individual, out pals);
    }

    public bool ApplyWorkSuitability(WorkSuitabilityPal pal, IReadOnlyList<int> targetRanks)
    {
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out var individual, out _, out var controller))
        {
            _workSuitabilityEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _workSuitabilityEditor.ApplyRanks(_memory, _gWorldStorage, controller, individual, pal, targetRanks);
    }

    private readonly PalPassiveMemoryEditor _passiveEditor = new();
    public string PalPassiveStatus => _passiveEditor.Status;

    private readonly PalActiveSkillEditor _activeSkillEditor = new();
    public string PalActiveSkillStatus => _activeSkillEditor.Status;

    public bool TryReadTechnologyPoints(out int regular, out int ancient)
    {
        regular = ancient = 0;
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out _, out _, out var controller))
        {
            _technologyPointsEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _technologyPointsEditor.TryRead(_memory, _gWorldStorage, controller, out regular, out ancient);
    }

    public bool ApplyTechnologyPoints(int regular, int ancient)
    {
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out _, out _, out var controller))
        {
            _technologyPointsEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _technologyPointsEditor.Apply(_memory, _gWorldStorage, controller, regular, ancient);
    }

    private bool TryGetPlayerComponents(out ulong pawn, out ulong parameters, out ulong individual, out ulong movement, out ulong controllerAddress)
    {
        pawn = parameters = individual = movement = controllerAddress = 0;
        if (_memory is null || !_memory.TryRead(_gWorldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !_memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0 ||
            !_memory.TryRead(world + GameProfile.WorldGameInstance, out ulong gameInstance) || !Addressing.IsPlausible(gameInstance))
        {
            return false;
        }

        var localPlayers = gameInstance + GameProfile.GameInstanceLocalPlayers;
        if (!_memory.TryRead(localPlayers, out ulong data) || !Addressing.IsPlausible(data) ||
            !_memory.TryRead(localPlayers + sizeof(ulong), out int count) || count < 1 || count > 4)
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            var slot = data + (ulong)index * sizeof(ulong);
            if (!_memory.TryRead(slot, out ulong localPlayer) || !Addressing.IsPlausible(localPlayer) ||
                !_memory.TryRead(localPlayer + GameProfile.LocalPlayerController, out ulong controller) || !Addressing.IsPlausible(controller) ||
                !_memory.TryRead(controller + GameProfile.ControllerAcknowledgedPawn, out ulong candidatePawn) || !Addressing.IsPlausible(candidatePawn))
            {
                continue;
            }

            if (!_memory.TryRead(candidatePawn + GameProfile.CharacterParameterComponent, out ulong candidateParameters) || !Addressing.IsPlausible(candidateParameters) ||
                !_memory.TryRead(candidateParameters + GameProfile.ParameterIndividualParameter, out ulong candidateIndividual) || !Addressing.IsPlausible(candidateIndividual) ||
                !_memory.TryRead(candidateIndividual + GameProfile.IndividualSaveParameter + GameProfile.SaveIsPlayer, out byte isPlayer) || isPlayer != 1 ||
                !_memory.TryRead(candidatePawn + GameProfile.CharacterMovement, out ulong candidateMovement) || !Addressing.IsPlausible(candidateMovement))
            {
                continue;
            }

            controllerAddress = controller;
            pawn = candidatePawn;
            parameters = candidateParameters;
            individual = candidateIndividual;
            movement = candidateMovement;
            return true;
        }

        return false;
    }

    private static bool TryReadFlags(MemoryReader memory, ulong parameters, out byte stamina, out byte invulnerable)
    {
        invulnerable = 0;
        return memory.TryRead(parameters + GameProfile.ParameterInfiniteStamina, out stamina) && stamina <= 1 &&
            memory.TryRead(parameters + GameProfile.ParameterInvulnerable, out invulnerable) && invulnerable <= 1;
    }

    private static bool TryReadStomach(MemoryReader memory, ulong individual, out float current, out float maximum)
    {
        maximum = 0;
        var save = individual + GameProfile.IndividualSaveParameter;
        return memory.TryRead(save + GameProfile.SaveFullStomach, out current) && current is >= 0 and <= 100000 &&
            memory.TryRead(save + GameProfile.SaveMaxFullStomach, out maximum) && maximum is >= 1 and <= 10000;
    }

    private void LosePlayer(string message, bool suspend = false)
    {
        // Uma leitura incompleta não pode transformar valores aplicados em novos valores originais.
        if (suspend) _playerSuspended = true;
        else ClearPlayer();
        _palReviveEditor.Reset();
        _playerNeedsEditor.Reset();
        _staminaEditor.Reset();
        if (_memory is not null)
        {
            _buildMaterials.Update(_memory, _gWorldStorage, false, 0, 0);
            _instantBuild.Update(_memory, _gWorldStorage, false, 0, 0);
            _buildOverlap.Reset(_memory);
            _captureChance.Update(_memory, _gWorldStorage, false);
            _freeCrafting.Update(_memory, _gWorldStorage, false);
            _instantCrafting.Update(_memory, _gWorldStorage, false);
            _mapReveal.Reset(_memory);
            _worldChests.Reset(_memory);
            _worldEspLocator.Reset();
            _palCare.Reset(_memory);
            _noWeightLimit.Reset(_memory);
        }
        Status = message;
    }

    private void ClearPlayer()
    {
        _playerSuspended = false;
        _playerWorld = _player = _parameterComponent = _individualParameter = _movementComponent = 0;
        _originalStamina = _originalInvulnerable = 0;
        _originalFullStomach = 0;
        _fullStomachWasChanged = false;
        _walkSpeed.Clear();
        _jumpHeight.Clear();
    }

    private void RestorePlayer()
    {
        try
        {
            // Uma troca de mundo pode invalidar os componentes antes do próximo tick.
            if (_memory is null || _player == 0 ||
                !TryGetPlayerComponents(out var player, out var parameters, out var individual, out var movement, out _) ||
                player != _player || parameters != _parameterComponent || individual != _individualParameter ||
                !_memory.TryRead(_gWorldStorage, out ulong world) || world != _playerWorld ||
                !TryReadFlags(_memory, parameters, out _, out _))
                return;

            _memory.TryWrite(parameters + GameProfile.ParameterInfiniteStamina, _originalStamina);
            _memory.TryWrite(parameters + GameProfile.ParameterInvulnerable, _originalInvulnerable);
            if (movement == _movementComponent)
            {
                _walkSpeed.Restore(_memory, movement);
                _jumpHeight.Restore(_memory, movement);
            }
            if (_fullStomachWasChanged && TryReadStomach(_memory, individual, out _, out _))
                _memory.TryWrite(individual + GameProfile.IndividualSaveParameter + GameProfile.SaveFullStomach, _originalFullStomach);
        }
        finally { ClearPlayer(); }
    }
}
