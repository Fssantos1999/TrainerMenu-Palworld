namespace TrainerMenuExternal;

internal sealed class TechnologyPointsEditor
{
    private const ulong ControllerPlayerState = 0x298;
    private const ulong PlayerStateTechnologyData = 0x648;
    private const ulong TechnologyPointOffset = 0x150;
    private const ulong AncientTechnologyPointOffset = 0x154;
    private const ulong NamePoolOffset = 0x9481280;
    private const ulong ObjectRegistryOffset = 0x9520980;
    private const int ProcessEventVtableIndex = 0x4C;
    private const int SlotsPerChunk = 65536;
    private const int SlotSize = 24;
    private const int MaximumChunks = 32;
    private const int MaximumPointValue = 999999;

    private readonly Dictionary<ulong, (ulong Regular, ulong Ancient)> _notifyFunctions = [];

    public string Status { get; internal set; } = "Conecte ao jogo para ler os pontos.";

    public bool TryRead(MemoryReader memory, ulong worldStorage, ulong controller, out int regular, out int ancient)
    {
        regular = ancient = 0;
        if (!TryLocate(memory, worldStorage, controller, out var data, out var status))
        {
            Status = status;
            return false;
        }

        if (!TryReadValues(memory, data, out regular, out ancient))
        {
            Status = "Os saldos de tecnologia não passaram na validação.";
            return false;
        }

        Status = "Saldos lidos do personagem local.";
        return true;
    }

    public bool Apply(MemoryReader memory, ulong worldStorage, ulong controller, int regular, int ancient)
    {
        if (regular is < 0 or > MaximumPointValue || ancient is < 0 or > MaximumPointValue)
        {
            Status = $"Informe valores entre 0 e {MaximumPointValue:N0}.";
            return false;
        }

        if (!TryLocate(memory, worldStorage, controller, out var data, out var status) ||
            !TryReadValues(memory, data, out var originalRegular, out var originalAncient))
        {
            Status = status.Length == 0 ? "Não foi possível validar os saldos atuais." : status;
            return false;
        }

        if (!TryResolveNotifyFunctions(memory, out var regularNotify, out var ancientNotify))
        {
            Status = "Não foi possível localizar as notificações de tecnologia deste build.";
            return false;
        }

        var regularAddress = data + TechnologyPointOffset;
        var ancientAddress = data + AncientTechnologyPointOffset;
        if (!memory.TryWrite(regularAddress, regular))
        {
            Status = "Não foi possível atualizar os pontos de tecnologia.";
            return false;
        }

        if (!memory.TryWrite(ancientAddress, ancient))
        {
            memory.TryWrite(regularAddress, originalRegular);
            Status = "A alteração foi revertida porque o segundo saldo não pôde ser atualizado.";
            return false;
        }

        if (!memory.TryRead(regularAddress, out int verifiedRegular) || verifiedRegular != regular ||
            !memory.TryRead(ancientAddress, out int verifiedAncient) || verifiedAncient != ancient)
        {
            memory.TryWrite(regularAddress, originalRegular);
            memory.TryWrite(ancientAddress, originalAncient);
            Status = "A verificação falhou; os saldos originais foram restaurados.";
            return false;
        }

        var regularUpdated = TryCallNotify(memory, data, regularNotify);
        var ancientUpdated = TryCallNotify(memory, data, ancientNotify);
        Status = regularUpdated && ancientUpdated
            ? "Pontos atualizados. O jogo salvará o novo saldo no personagem local."
            : "Saldos alterados, mas a interface não confirmou a atualização. Feche e reabra o menu de tecnologia.";
        return true;
    }

    private static bool TryLocate(MemoryReader memory, ulong worldStorage, ulong controller, out ulong data, out string status)
    {
        data = 0;
        if (!GameObjectRegistry.IsSupportedExecutable(memory))
        {
            status = "O editor de pontos não reconhece este build do Palworld.";
            return false;
        }

        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) || netDriver != 0)
        {
            status = "O editor de pontos está disponível somente em mundo solo.";
            return false;
        }

        if (!Addressing.IsPlausible(controller) ||
            !memory.TryRead(controller + ControllerPlayerState, out ulong playerState) || !Addressing.IsPlausible(playerState) ||
            !memory.TryRead(playerState + PlayerStateTechnologyData, out data) || !Addressing.IsPlausible(data))
        {
            status = "Os dados de tecnologia do personagem local ainda não estão disponíveis.";
            return false;
        }

        if (!FNameReader.TryFindNameIndices(memory, ["PalTechnologyData"], out var ids) ||
            !memory.TryRead(data + 0x10, out ulong classAddress) || !Addressing.IsPlausible(classAddress) ||
            !memory.TryRead(classAddress + 0x18, out uint className) || className != ids["PalTechnologyData"])
        {
            status = "A estrutura de tecnologia não corresponde ao perfil validado.";
            return false;
        }

        status = string.Empty;
        return true;
    }

    private static bool TryReadValues(MemoryReader memory, ulong data, out int regular, out int ancient)
    {
        regular = ancient = 0;
        return memory.TryRead(data + TechnologyPointOffset, out regular) &&
               memory.TryRead(data + AncientTechnologyPointOffset, out ancient) &&
               regular is >= 0 and <= MaximumPointValue && ancient is >= 0 and <= MaximumPointValue;
    }

    private bool TryResolveNotifyFunctions(MemoryReader memory, out ulong regular, out ulong ancient)
    {
        regular = ancient = 0;
        if (_notifyFunctions.TryGetValue(memory.ModuleBase, out var cached))
        {
            regular = cached.Regular;
            ancient = cached.Ancient;
            return true;
        }

        var names = new[] { "Function", "OnRep_TechnologyPoint", "OnRep_BossTechnologyPoint" };
        if (!FNameReader.TryFindNameIndices(memory, names, out var ids) ||
            !TryFindFunctions(memory, ids["Function"], ids["OnRep_TechnologyPoint"],
                ids["OnRep_BossTechnologyPoint"], out regular, out ancient))
            return false;

        _notifyFunctions[memory.ModuleBase] = (regular, ancient);
        return true;
    }

    private static bool TryFindFunctions(MemoryReader memory, uint functionClassName, uint regularName,
        uint ancientName, out ulong regular, out ulong ancient)
    {
        regular = ancient = 0;
        var registry = memory.ModuleBase + ObjectRegistryOffset;
        if (!memory.TryRead(registry + 0x10, out ulong chunkList) ||
            !memory.TryRead(registry + 0x24, out int count) ||
            !memory.TryRead(registry + 0x2C, out int chunks) ||
            count <= 0 || count > SlotsPerChunk * MaximumChunks ||
            chunks < (count + SlotsPerChunk - 1) / SlotsPerChunk || chunks > MaximumChunks)
            return false;

        for (var first = 0; first < count; first += SlotsPerChunk)
        {
            var slots = Math.Min(SlotsPerChunk, count - first);
            var bytes = new byte[slots * SlotSize];
            if (!memory.TryRead(chunkList + (ulong)(first / SlotsPerChunk) * 8, out ulong chunk) ||
                !memory.TryReadBlock(chunk, bytes))
                return false;

            var header = new byte[0x20];
            for (var index = 0; index < slots; index++)
            {
                var candidate = BitConverter.ToUInt64(bytes, index * SlotSize);
                if (!Addressing.IsPlausible(candidate) || !memory.TryReadBlock(candidate, header) ||
                    BitConverter.ToInt32(header, 0x0C) != first + index)
                    continue;

                var name = BitConverter.ToUInt32(header, 0x18);
                if (name != regularName && name != ancientName)
                    continue;

                var classAddress = BitConverter.ToUInt64(header, 0x10);
                if (!Addressing.IsPlausible(classAddress) ||
                    !memory.TryRead(classAddress + 0x18, out uint className) || className != functionClassName)
                    continue;

                if (name == regularName) regular = candidate;
                if (name == ancientName) ancient = candidate;
            }
        }

        return regular != 0 && ancient != 0;
    }

    private static bool TryCallNotify(MemoryReader memory, ulong data, ulong function)
    {
        if (!memory.TryRead(data, out ulong vtable) || !Addressing.IsPlausible(vtable) ||
            !memory.TryRead(vtable + (ulong)ProcessEventVtableIndex * 8, out ulong processEvent) ||
            processEvent < memory.ModuleBase || processEvent >= memory.ModuleBase + (ulong)memory.ModuleSize)
            return false;

        return memory.TryCallProcessEvent(data, function, processEvent, [0], out _);
    }
}
