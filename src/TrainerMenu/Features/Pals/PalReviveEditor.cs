namespace TrainerMenuExternal;

internal sealed class PalReviveEditor
{
    private const ulong IndividualActor = GameProfile.IndividualActor; // UPalIndividualCharacterParameter::IndividualActor
    private const ulong ComponentIndividualParameter = GameProfile.ParameterIndividualParameter;
    private const int ObjectSlotSize = 24;

    private readonly PalCare _partyScanner = new();
    private (int ProcessId, ulong ModuleBase, ulong IsDying, ulong ReviveFromDying)? _cachedFunctions;

    public string Status { get; internal set; } = "Conecte em um mundo solo para reviver os Pals caídos.";

    public bool ReviveDownedParty(MemoryReader memory, ulong worldStorage, ulong controller, ulong playerIndividual)
    {
        if (!IsSoloWorld(memory, worldStorage))
        {
            Status = "Reviver Pals só está disponível em mundo solo.";
            return false;
        }

        if (!_partyScanner.TryGetPartyAddresses(memory, controller, playerIndividual, out var party, out var partyStatus))
        {
            Status = partyStatus;
            return false;
        }

        if (!TryResolveFunctions(memory, out var isDying, out var reviveFromDying))
        {
            Status = "As funções de reviver não foram encontradas neste build do jogo.";
            return false;
        }

        var checkedPals = 0;
        var revivedPals = 0;
        var activeActors = 0;
        foreach (var individual in party)
        {
            if (!_partyScanner.IsCurrentPartyMember(memory, controller, playerIndividual, individual) ||
                !memory.TryRead(individual + IndividualActor, out ulong actor) || !Addressing.IsPlausible(actor) ||
                !memory.TryRead(actor + GameProfile.CharacterParameterComponent, out ulong component) ||
                !Addressing.IsPlausible(component) ||
                !memory.TryRead(component + ComponentIndividualParameter, out ulong linkedIndividual) ||
                linkedIndividual != individual)
                continue;
            activeActors++;

            if (!FastTravelEditor.TryCallFunction(memory, component, isDying, [0], out var dyingResult) || dyingResult.Length < 1)
            {
                Status = $"Não foi possível consultar o estado do Pal. {memory.LastProcessEventStatus}";
                return false;
            }

            if (dyingResult[0] == 0)
                continue;

            checkedPals++;
            if (!_partyScanner.IsCurrentPartyMember(memory, controller, playerIndividual, individual) ||
                !FastTravelEditor.TryCallFunction(memory, component, reviveFromDying, [0], out _))
            {
                Status = $"A chamada de reviver falhou. {memory.LastProcessEventStatus}";
                return false;
            }

            if (!FastTravelEditor.TryCallFunction(memory, component, isDying, [0], out var afterResult) || afterResult.Length < 1)
            {
                Status = $"O jogo recebeu a chamada, mas o novo estado do Pal não pôde ser confirmado. {memory.LastProcessEventStatus}";
                return false;
            }

            if (afterResult[0] == 0)
                revivedPals++;
        }

        if (checkedPals == 0)
        {
            Status = activeActors == 0
                ? "Nenhum Pal ativo da equipe foi localizado no mundo."
                : "Nenhum Pal ativo da equipe está caído.";
            return true;
        }

        if (revivedPals == checkedPals)
        {
            Status = revivedPals == 1 ? "1 Pal revivido." : $"{revivedPals} Pals revividos.";
            return true;
        }

        Status = $"{revivedPals} de {checkedPals} Pal(s) revivido(s); o jogo manteve os demais caídos.";
        return false;
    }

    public void Reset() => Status = "Conecte em um mundo solo para reviver os Pals caídos.";

    private bool TryResolveFunctions(MemoryReader memory, out ulong isDying, out ulong reviveFromDying)
    {
        isDying = reviveFromDying = 0;
        if (_cachedFunctions is { } cached && cached.ProcessId == memory.ProcessId && cached.ModuleBase == memory.ModuleBase)
        {
            isDying = cached.IsDying;
            reviveFromDying = cached.ReviveFromDying;
            return true;
        }

        if (!FNameReader.TryFindNameIndices(memory,
                ["Function", "PalCharacterParameterComponent", "IsDying", "ReviveFromDying"], out var ids) ||
            !FastTravelEditor.TryGetRegistry(memory, out var chunks, out var count, out _))
            return false;

        var matches = new Dictionary<uint, ulong>();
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

                var name = BitConverter.ToUInt32(header, 0x18);
                if (name != ids["IsDying"] && name != ids["ReviveFromDying"])
                    continue;

                var type = BitConverter.ToUInt64(header, 0x10);
                var outer = BitConverter.ToUInt64(header, 0x20);
                if (!Addressing.IsPlausible(type) || !Addressing.IsPlausible(outer) ||
                    !memory.TryRead(type + 0x18, out uint typeName) || typeName != ids["Function"] ||
                    !memory.TryRead(outer + 0x18, out uint ownerName) || ownerName != ids["PalCharacterParameterComponent"])
                    continue;

                matches[name] = address;
            }
        }

        if (!matches.TryGetValue(ids["IsDying"], out isDying) ||
            !matches.TryGetValue(ids["ReviveFromDying"], out reviveFromDying))
            return false;

        _cachedFunctions = (memory.ProcessId, memory.ModuleBase, isDying, reviveFromDying);
        return true;
    }

    private static bool IsSoloWorld(MemoryReader memory, ulong worldStorage) =>
        GameObjectRegistry.IsSupportedExecutable(memory) &&
        memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
        memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) && netDriver == 0;
}
