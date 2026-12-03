namespace TrainerMenuExternal;

internal sealed class PlayerNeedsEditor
{
    private const ulong ComponentIndividualParameter = GameProfile.ParameterIndividualParameter;
    private const int ObjectSlotSize = 24;
    private const int FixedPointSize = 8;

    private (int ProcessId, ulong ModuleBase, ulong GetMaxHp, ulong GetHp, ulong SetHp)? _cachedFunctions;
    private (int ProcessId, ulong ModuleBase, ulong GetMaxFullStomach, ulong GetFullStomach, ulong SetFullStomach)? _cachedStomachFunctions;
    private (int ProcessId, ulong ModuleBase, ulong OnRepIndividualParameter, ulong GetFullStomach)? _cachedComponentStomachFunctions;

    public string Status { get; private set; } = "Conecte em um mundo solo para recuperar vida e fome.";

    public bool Recover(MemoryReader memory, ulong worldStorage, ulong component, ulong individual)
    {
        if (!IsSoloWorld(memory, worldStorage) || !Addressing.IsPlausible(component) ||
            !Addressing.IsPlausible(individual) ||
            !memory.TryRead(component + ComponentIndividualParameter, out ulong linkedIndividual) ||
            linkedIndividual != individual)
        {
            Status = "Recuperação disponível somente para o personagem local em mundo solo.";
            return false;
        }

        var healthRecovered = RecoverHealth(memory, component, out var healthStatus);
        var hungerRecovered = RecoverHunger(memory, individual, component, out var hungerStatus);
        Status = $"Vida: {healthStatus} Fome: {hungerStatus}";
        return healthRecovered && hungerRecovered;
    }

    public void Reset() => Status = "Conecte em um mundo solo para recuperar vida e fome.";

    private bool RecoverHealth(MemoryReader memory, ulong component, out string status)
    {
        status = "não confirmada.";
        if (!TryResolveFunctions(memory, out var getMaxHp, out var getHp, out var setHp))
        {
            status = "as funções nativas de vida não foram encontradas.";
            return false;
        }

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
        if (!FastTravelEditor.TryCallFunction(memory, component, setHp, setParameter, out _))
        {
            status = $"o jogo recusou a recuperação. {memory.LastProcessEventStatus}";
            return false;
        }

        if (!FastTravelEditor.TryCallFunction(memory, component, getHp, emptyParameter, out var verifiedBytes) ||
            verifiedBytes.Length < FixedPointSize || BitConverter.ToInt64(verifiedBytes) != maximum)
        {
            status = "o jogo recebeu a solicitação, mas a vida máxima não foi confirmada.";
            return false;
        }

        status = "recuperada.";
        return true;
    }

    private bool RecoverHunger(MemoryReader memory, ulong individual, ulong component, out string status)
    {
        status = "não confirmada.";
        if (!TryResolveStomachFunctions(memory, out var getMaximum, out var getCurrent, out var setCurrent))
        {
            status = "as funções de saciedade do jogo não foram encontradas.";
            return false;
        }

        var emptyParameter = new byte[sizeof(float)];
        if (!FastTravelEditor.TryCallFunction(memory, individual, getMaximum, emptyParameter, out var maximumBytes) ||
            maximumBytes.Length < sizeof(float) ||
            !FastTravelEditor.TryCallFunction(memory, individual, getCurrent, emptyParameter, out var currentBytes) ||
            currentBytes.Length < sizeof(float))
        {
            status = $"não foi possível consultar a saciedade. {memory.LastProcessEventStatus}";
            return false;
        }

        var maximum = BitConverter.ToSingle(maximumBytes);
        var current = BitConverter.ToSingle(currentBytes);
        if (!float.IsFinite(current) || current < 0 || current > 100000 ||
            !float.IsFinite(maximum) || maximum < 1 || maximum > 10000)
        {
            status = "os valores de saciedade estão fora do intervalo esperado.";
            return false;
        }

        var changed = current < maximum - 0.01f;
        if (changed && !FastTravelEditor.TryCallFunction(memory, individual, setCurrent, BitConverter.GetBytes(maximum), out _))
        {
            status = $"o jogo recusou a recuperação da fome. {memory.LastProcessEventStatus}";
            return false;
        }

        if (!TryResolveComponentStomachFunctions(memory, out var refreshComponent, out var getComponentStomach))
        {
            status = "a saciedade foi definida, mas as funções para atualizar o componente do HUD não foram encontradas.";
            return false;
        }

        if (!FastTravelEditor.TryCallFunction(memory, component, refreshComponent, [0], out _))
        {
            status = $"a saciedade mudou, mas a atualização do componente do HUD falhou. {memory.LastProcessEventStatus}";
            return false;
        }

        if (!FastTravelEditor.TryCallFunction(memory, component, getComponentStomach,
                new byte[sizeof(float)], out var componentStomachBytes) ||
            componentStomachBytes.Length < sizeof(float) || !float.IsFinite(BitConverter.ToSingle(componentStomachBytes)) ||
            MathF.Abs(BitConverter.ToSingle(componentStomachBytes) - maximum) > 0.05f)
        {
            status = "o menu registrou a saciedade, mas o componente do HUD não confirmou o valor máximo.";
            return false;
        }

        if (!FastTravelEditor.TryCallFunction(memory, individual, getCurrent, emptyParameter, out var verifiedBytes) ||
            verifiedBytes.Length < sizeof(float) || !float.IsFinite(BitConverter.ToSingle(verifiedBytes)) ||
            MathF.Abs(BitConverter.ToSingle(verifiedBytes) - maximum) > 0.05f)
        {
            status = "o componente do HUD atualizou, mas o valor de saciedade do personagem não foi confirmado.";
            return false;
        }

        status = changed ? "recuperada; componente do HUD atualizado." : "já estava cheia; componente do HUD atualizado.";
        return true;
    }

    private bool TryResolveFunctions(MemoryReader memory, out ulong getMaxHp, out ulong getHp, out ulong setHp)
    {
        getMaxHp = getHp = setHp = 0;
        if (_cachedFunctions is { } cached && cached.ProcessId == memory.ProcessId && cached.ModuleBase == memory.ModuleBase)
        {
            getMaxHp = cached.GetMaxHp;
            getHp = cached.GetHp;
            setHp = cached.SetHp;
            return true;
        }

        if (!TryFindOwnedFunctions(memory, "PalCharacterParameterComponent", ["GetMaxHP", "GetHP", "SetHP"], out var matches))
        {
            Status = "As funções nativas de vida não foram localizadas neste build.";
            return false;
        }

        if (!matches.TryGetValue("GetMaxHP", out getMaxHp) ||
            !matches.TryGetValue("GetHP", out getHp) ||
            !matches.TryGetValue("SetHP", out setHp))
        {
            Status = "As funções nativas de vida não foram encontradas neste build.";
            return false;
        }

        _cachedFunctions = (memory.ProcessId, memory.ModuleBase, getMaxHp, getHp, setHp);
        return true;
    }

    private bool TryResolveStomachFunctions(MemoryReader memory, out ulong getMaximum, out ulong getCurrent, out ulong setCurrent)
    {
        getMaximum = getCurrent = setCurrent = 0;
        if (_cachedStomachFunctions is { } cached && cached.ProcessId == memory.ProcessId && cached.ModuleBase == memory.ModuleBase)
        {
            getMaximum = cached.GetMaxFullStomach;
            getCurrent = cached.GetFullStomach;
            setCurrent = cached.SetFullStomach;
            return true;
        }

        if (!TryFindOwnedFunctions(memory, "PalIndividualCharacterParameter",
                ["GetMaxFullStomach", "GetFullStomach", "SetFullStomach"], out var matches) ||
            !matches.TryGetValue("GetMaxFullStomach", out getMaximum) ||
            !matches.TryGetValue("GetFullStomach", out getCurrent) ||
            !matches.TryGetValue("SetFullStomach", out setCurrent))
            return false;

        _cachedStomachFunctions = (memory.ProcessId, memory.ModuleBase, getMaximum, getCurrent, setCurrent);
        return true;
    }

    private bool TryResolveComponentStomachFunctions(MemoryReader memory, out ulong refreshComponent, out ulong getCurrent)
    {
        refreshComponent = getCurrent = 0;
        if (_cachedComponentStomachFunctions is { } cached && cached.ProcessId == memory.ProcessId && cached.ModuleBase == memory.ModuleBase)
        {
            refreshComponent = cached.OnRepIndividualParameter;
            getCurrent = cached.GetFullStomach;
            return true;
        }

        if (!TryFindOwnedFunctions(memory, "PalCharacterParameterComponent",
                ["OnRep_IndividualParameter", "GetFullStomach"], out var matches) ||
            !matches.TryGetValue("OnRep_IndividualParameter", out refreshComponent) ||
            !matches.TryGetValue("GetFullStomach", out getCurrent))
            return false;

        _cachedComponentStomachFunctions = (memory.ProcessId, memory.ModuleBase, refreshComponent, getCurrent);
        return true;
    }

    private static bool TryFindOwnedFunctions(MemoryReader memory, string ownerClass, string[] functionNames,
        out Dictionary<string, ulong> matches)
    {
        matches = new Dictionary<string, ulong>(StringComparer.Ordinal);
        var names = new List<string>(functionNames.Length + 2) { "Function", ownerClass };
        names.AddRange(functionNames);
        if (!FNameReader.TryFindNameIndices(memory, names, out var ids) ||
            !FastTravelEditor.TryGetRegistry(memory, out var chunks, out var count, out _))
            return false;

        var functionIds = new Dictionary<uint, string>();
        foreach (var functionName in functionNames)
        {
            if (!ids.TryGetValue(functionName, out var nameId) || functionIds.ContainsKey(nameId))
                return false;
            functionIds.Add(nameId, functionName);
        }

        var header = new byte[0x28];
        for (var first = 0; first < count; first += FastTravelEditor.SlotsPerChunk)
        {
            var slots = Math.Min(FastTravelEditor.SlotsPerChunk, count - first);
            var entries = new byte[slots * ObjectSlotSize];
            if (!memory.TryRead(chunks + (ulong)(first / FastTravelEditor.SlotsPerChunk) * sizeof(ulong), out ulong chunk) ||
                !Addressing.IsPlausible(chunk) || !memory.TryReadBlock(chunk, entries))
                return false;

            for (var index = 0; index < slots; index++)
            {
                var address = BitConverter.ToUInt64(entries, index * ObjectSlotSize);
                if (!Addressing.IsPlausible(address) || !memory.TryReadBlock(address, header) ||
                    BitConverter.ToInt32(header, 0x0C) != first + index)
                    continue;

                var nameId = BitConverter.ToUInt32(header, 0x18);
                if (!functionIds.TryGetValue(nameId, out var functionName))
                    continue;

                var type = BitConverter.ToUInt64(header, 0x10);
                var outer = BitConverter.ToUInt64(header, 0x20);
                if (!Addressing.IsPlausible(type) || !Addressing.IsPlausible(outer) ||
                    !memory.TryRead(type + 0x18, out uint typeName) || typeName != ids["Function"] ||
                    !memory.TryRead(outer + 0x18, out uint ownerName) || ownerName != ids[ownerClass])
                    continue;

                if (matches.TryGetValue(functionName, out var existing) && existing != address)
                    return false;
                matches[functionName] = address;
            }
        }

        return functionNames.All(matches.ContainsKey);
    }

    private static bool IsSoloWorld(MemoryReader memory, ulong worldStorage) =>
        GameObjectRegistry.IsSupportedExecutable(memory) &&
        memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
        memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) && netDriver == 0;
}
