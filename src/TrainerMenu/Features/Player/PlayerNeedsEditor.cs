namespace TrainerMenuExternal;

internal sealed class PlayerNeedsEditor(Func<bool> isCurrentPlayer)
{
    private readonly PlayerSatiety _satiety = new();
    internal string? HungerWarning => _satiety.Warning;
    private const int FixedPointSize = 8;

    private (int ProcessId, ulong ModuleBase, ulong GetMaxHp, ulong GetHp, ulong SetHp, ulong GetStomach)? _cachedFunctions;
    private (int ProcessId, ulong ModuleBase, ulong GetMaxFullStomach, ulong SetFullStomach)? _cachedStomachFunctions;

    public string Status { get; private set; } = "Conecte em um mundo solo para recuperar vida e fome.";

    public bool Recover(MemoryReader memory, ulong worldStorage, ulong component, ulong individual)
    {
        if (!IsSoloWorld(memory, worldStorage) || !isCurrentPlayer() ||
            !Addressing.IsPlausible(component) || !Addressing.IsPlausible(individual) ||
            !memory.TryRead(component + GameProfile.ParameterIndividualParameter, out ulong linkedIndividual) ||
            linkedIndividual != individual)
        {
            Status = "Recuperação disponível somente para o personagem local em mundo solo.";
            return false;
        }

        var healthRecovered = RecoverHealth(memory, component, out var healthStatus);
        _satiety.Reset();
        var stomach = new Stomach(this, memory, individual);
        var hungerRecovered = PlayerSatiety.Recover(stomach, 0.01f, out var hungerStatus);
        if (hungerRecovered && !ConfirmComponent(memory, component, stomach))
        {
            hungerRecovered = false;
            hungerStatus = "o componente do personagem não confirmou a saciedade.";
        }
        Status = $"Vida: {healthStatus} Saciedade: {hungerStatus}";
        return healthRecovered && hungerRecovered;
    }

    private bool ConfirmComponent(MemoryReader memory, ulong component, Stomach stomach) =>
        _cachedFunctions is { GetStomach: > 0 } functions &&
        functions.ProcessId == memory.ProcessId && functions.ModuleBase == memory.ModuleBase &&
        isCurrentPlayer() &&
        FastTravelEditor.TryCallFunction(memory, component, functions.GetStomach, new byte[sizeof(float)], out var bytes) &&
        bytes.Length >= sizeof(float) && stomach.TryRead(out var reading) && reading.Satisfied(0.05f) &&
        float.IsFinite(BitConverter.ToSingle(bytes)) && BitConverter.ToSingle(bytes) >= reading.Maximum - 0.05f;

    internal void MaintainSatiety(MemoryReader memory, ulong individual, bool enabled) =>
        _satiety.Maintain(new Stomach(this, memory, individual), enabled, Environment.TickCount64);

    public void Reset()
    {
        _cachedFunctions = null;
        _cachedStomachFunctions = null;
        _satiety.Reset();
        Status = "Conecte em um mundo solo para recuperar vida e fome.";
    }

    private bool RecoverHealth(MemoryReader memory, ulong component, out string status)
    {
        status = "não confirmada.";
        if (!TryResolveFunctions(memory, out var getMaxHp, out var getHp, out var setHp))
        {
            status = "as funções nativas de vida não foram encontradas.";
            return false;
        }

        if (!isCurrentPlayer()) return false;
        var emptyParameter = new byte[FixedPointSize];
        if (!FastTravelEditor.TryCallFunction(memory, component, getMaxHp, emptyParameter, out var maximumBytes) ||
            maximumBytes.Length < FixedPointSize ||
            !FastTravelEditor.TryCallFunction(memory, component, getHp, emptyParameter, out var currentBytes) ||
            currentBytes.Length < FixedPointSize)
        {
            status = $"não foi possível consultar a vida. {memory.LastProcessEventStatus}";
            return false;
        }

        var maximum = BitConverter.ToInt64(maximumBytes);
        var current = BitConverter.ToInt64(currentBytes);
        if (maximum <= 0 || maximum > long.MaxValue / 2 || current < 0 || current > maximum)
        {
            status = "os valores de vida estão fora do intervalo esperado.";
            return false;
        }

        if (current == maximum)
        {
            status = "já está cheia.";
            return true;
        }

        var setParameter = maximumBytes.AsSpan(0, FixedPointSize).ToArray();
        if (!isCurrentPlayer() || !FastTravelEditor.TryCallFunction(memory, component, setHp, setParameter, out _))
        {
            status = $"o jogo recusou a recuperação. {memory.LastProcessEventStatus}";
            return false;
        }

        if (!isCurrentPlayer() || !FastTravelEditor.TryCallFunction(memory, component, getHp, emptyParameter, out var verifiedBytes) ||
            verifiedBytes.Length < FixedPointSize || BitConverter.ToInt64(verifiedBytes) != maximum)
        {
            status = "o jogo recebeu a solicitação, mas a vida máxima não foi confirmada.";
            return false;
        }

        status = "recuperada.";
        return true;
    }

    private readonly struct Stomach(PlayerNeedsEditor editor, MemoryReader memory, ulong individual) : ISatietySource
    {
        public bool TryRead(out SatietyReading reading)
        {
            reading = default;
            var save = individual + GameProfile.IndividualSaveParameter;
            if (!editor.IsCurrent() ||
                !memory.TryRead(save + GameProfile.SaveFullStomach, out float current) ||
                !memory.TryRead(save + GameProfile.SaveMaxFullStomach, out float maximum) ||
                !memory.TryRead(save + GameProfile.SaveHungerType, out byte hungerType))
                return false;

            reading = new(current, maximum, hungerType);
            return true;
        }

        public bool TryFill(float maximum)
        {
            if (!editor.TryResolveStomachFunctions(memory, out var getMaximum, out var setCurrent) ||
                !editor.IsCurrent() ||
                !FastTravelEditor.TryCallFunction(memory, individual, getMaximum, new byte[sizeof(float)], out var bytes) ||
                bytes.Length < sizeof(float) || BitConverter.ToSingle(bytes) != maximum)
                return false;

            // A primeira resolução pode demorar. Revalidar o personagem e possíveis bônus antes de repor.
            return TryRead(out var latest) && latest.Valid && latest.Maximum == maximum && latest.Current <= maximum &&
                (latest.Satisfied(0.01f) ||
                 FastTravelEditor.TryCallFunction(memory, individual, setCurrent, BitConverter.GetBytes(maximum), out _));
        }
    }

    private bool IsCurrent() => isCurrentPlayer();

    private bool TryResolveFunctions(MemoryReader memory, out ulong getMaxHp, out ulong getHp, out ulong setHp)
    {
        getMaxHp = getHp = setHp = 0;
        if (_cachedFunctions is { GetStomach: > 0 } cached && cached.ProcessId == memory.ProcessId && cached.ModuleBase == memory.ModuleBase)
        {
            getMaxHp = cached.GetMaxHp;
            getHp = cached.GetHp;
            setHp = cached.SetHp;
            return true;
        }

        const string owner = "PalCharacterParameterComponent";
        if (!OwnedFunctionResolver.TryFind(memory, owner, ["GetMaxHP", "GetHP", "SetHP", "GetFullStomach"], out var matches) &&
            !OwnedFunctionResolver.TryFind(memory, owner, ["GetMaxHP", "GetHP", "SetHP"], out matches))
            return false;

        getMaxHp = matches["GetMaxHP"];
        getHp = matches["GetHP"];
        setHp = matches["SetHP"];
        _cachedFunctions = (memory.ProcessId, memory.ModuleBase, getMaxHp, getHp, setHp, matches.GetValueOrDefault("GetFullStomach"));
        return true;
    }

    private bool TryResolveStomachFunctions(MemoryReader memory, out ulong getMaximum, out ulong setCurrent)
    {
        getMaximum = setCurrent = 0;
        if (_cachedStomachFunctions is { } cached && cached.ProcessId == memory.ProcessId && cached.ModuleBase == memory.ModuleBase)
        {
            getMaximum = cached.GetMaxFullStomach;
            setCurrent = cached.SetFullStomach;
            return true;
        }

        if (!OwnedFunctionResolver.TryFind(memory, "PalIndividualCharacterParameter",
                ["GetMaxFullStomach", "SetFullStomach"], out var matches) ||
            !matches.TryGetValue("GetMaxFullStomach", out getMaximum) ||
            !matches.TryGetValue("SetFullStomach", out setCurrent))
            return false;

        _cachedStomachFunctions = (memory.ProcessId, memory.ModuleBase, getMaximum, setCurrent);
        return true;
    }

    private static bool IsSoloWorld(MemoryReader memory, ulong worldStorage) =>
        GameObjectRegistry.IsSupportedExecutable(memory) && GameWorld.IsSolo(memory, worldStorage);
}
