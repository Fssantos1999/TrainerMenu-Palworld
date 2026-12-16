using System.Globalization;
using System.Reflection;
using System.Text;

namespace TrainerMenuExternal;

internal sealed record WorkSuitabilityPal(
    string Address,
    string CharacterId,
    string Nickname,
    int Level,
    int CondenserRank,
    bool IsRare,
    int[] WorkLevels,
    int[] AddedRanks,
    bool[] WorkAvailable)
{
    public int MinimumLevel(int index) => Math.Clamp(WorkLevels[index] - AddedRanks[index], 0, 10);

    public override string ToString()
    {
        var identity = string.IsNullOrWhiteSpace(Nickname) ? CharacterId : $"{Nickname} ({CharacterId})";
        var marker = IsRare ? "  •  Raro" : string.Empty;
        return $"{identity}  •  Nv. {Level}  •  Rank {CondenserRank}{marker}";
    }
}

internal sealed class WorkSuitabilityMemoryEditor
{
    private sealed record AddedRankArraySnapshot(ulong Address, ulong Data, int Count, int Capacity, byte[] Entries);

    private const ulong SaveParameterOffset = GameProfile.IndividualSaveParameter;
    private const ulong CharacterIdOffset = 0x00;
    private const ulong LevelOffset = 0x20;
    private const ulong RankOffset = 0x21;
    private const ulong NicknameOffset = 0x30;
    private const ulong AddedRanksOffset = GameProfile.SaveAddedRanks;
    private const int WorkEntrySize = 8;
    private const int MaximumWorkEntries = 13;
    private readonly PalCare _partyScanner = new();
    private readonly Dictionary<MemoryReader, (ulong HasWork, ulong GetRank, ulong SetRank)> _functionCache = [];

    public string Status { get; internal set; } = "Conecte o jogo para carregar a equipe.";

    public bool TryListPals(MemoryReader memory, ulong worldStorage, ulong controller, ulong playerIndividual,
        out IReadOnlyList<WorkSuitabilityPal> pals)
    {
        pals = [];
        if (!IsSoloWorld(memory, worldStorage, out var worldStatus))
        {
            Status = worldStatus;
            return false;
        }

        if (!_partyScanner.TryGetPartyAddresses(memory, controller, playerIndividual, out var addresses, out var scanStatus))
        {
            Status = scanStatus;
            return false;
        }

        if (!TryResolveFunctions(memory, out var hasWork, out var getRank, out var setRank, out var functionStatus))
        {
            Status = functionStatus;
            return false;
        }

        var result = new List<WorkSuitabilityPal>(addresses.Count);
        foreach (var address in addresses)
        {
            if (!TryReadPal(memory, address, hasWork, getRank, out var pal))
                continue;
            result.Add(pal);
        }

        pals = result;
        Status = result.Count == 0 ? "N\u00e3o foi poss\u00edvel ler os Pals da equipe." : $"{result.Count} Pal(s) da equipe carregados.";
        return result.Count > 0;
    }

    public bool ApplyRanks(MemoryReader memory, ulong worldStorage, ulong controller, ulong playerIndividual,
        WorkSuitabilityPal pal, IReadOnlyList<int> targetRanks)
    {
        if (!IsSoloWorld(memory, worldStorage, out var worldStatus))
        {
            Status = worldStatus;
            return false;
        }
        if (targetRanks.Count != WorkSuitabilityCatalog.Items.Count || targetRanks.Any(level => level is < 0 or > 10))
        {
            Status = "Os n\u00edveis de aptid\u00e3o devem estar entre 0 e 10.";
            return false;
        }

        if (!ulong.TryParse(pal.Address, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var address) ||
            !Addressing.IsPlausible(address))
        {
            Status = "A sele\u00e7\u00e3o deste Pal expirou. Atualize a lista da equipe.";
            return false;
        }

        if (!_partyScanner.IsCurrentPartyMember(memory, controller, playerIndividual, address))
        {
            Status = "Este Pal n\u00e3o est\u00e1 mais no grupo. Atualize a lista antes de aplicar.";
            return false;
        }

        if (!TryResolveFunctions(memory, out var hasWork, out var getRank, out var setRank, out var functionStatus))
        {
            Status = functionStatus;
            return false;
        }

        if (!TryReadPal(memory, address, hasWork, getRank, out var current))
        {
            Status = "N\u00e3o foi poss\u00edvel validar os dados atuais deste Pal.";
            return false;
        }
        if (!string.Equals(current.CharacterId, pal.CharacterId, StringComparison.OrdinalIgnoreCase))
        {
            Status = "O Pal mudou desde a leitura da equipe. Atualize a lista.";
            return false;
        }

        for (var index = 0; index < targetRanks.Count; index++)
        {
            if (!current.WorkAvailable[index] && targetRanks[index] != 0)
            {
                Status = $"{WorkSuitabilityCatalog.Items[index].Name} n\u00e3o \u00e9 uma aptid\u00e3o dispon\u00edvel para este Pal.";
                return false;
            }
            var minimum = current.MinimumLevel(index);
            if (targetRanks[index] < minimum)
            {
                Status = $"{WorkSuitabilityCatalog.Items[index].Name} n\u00e3o pode ficar abaixo do n\u00edvel base {minimum}.";
                return false;
            }
        }

        if (targetRanks.SequenceEqual(current.WorkLevels))
        {
            Status = "As aptidões já estavam nesses níveis.";
            return true;
        }
        if (!TryApplyAddedRanks(memory, address + SaveParameterOffset + AddedRanksOffset, current,
                targetRanks, out var originalArray, out var writeStatus, out var needsNativeGrowth))
        {
            if (!needsNativeGrowth)
            {
                Status = writeStatus;
                return false;
            }

            return TryApplyWithNativeSetter(memory, address, hasWork, getRank, setRank, current, targetRanks);
        }

        if (!TryReadPal(memory, address, hasWork, getRank, out var verified))
        {
            var restored = TryRestoreAddedRanks(memory, address + SaveParameterOffset + AddedRanksOffset, originalArray);
            Status = restored
                ? "A grava\u00e7\u00e3o foi revertida porque n\u00e3o foi poss\u00edvel reler o Pal. Atualize a lista."
                : "N\u00e3o foi poss\u00edvel confirmar nem reverter a grava\u00e7\u00e3o. Feche o jogo sem salvar e reinicie o trainer.";
            return false;
        }

        for (var index = 0; index < targetRanks.Count; index++)
        {
            if (verified.WorkLevels[index] != targetRanks[index])
            {
                var restored = TryRestoreAddedRanks(memory, address + SaveParameterOffset + AddedRanksOffset, originalArray);
                Status = restored
                    ? $"O jogo n\u00e3o confirmou {WorkSuitabilityCatalog.Items[index].Name}; a altera\u00e7\u00e3o foi revertida."
                    : "A verifica\u00e7\u00e3o falhou e a revers\u00e3o tamb\u00e9m. Feche o jogo sem salvar e reinicie o trainer.";
                return false;
            }
        }

        Status = "Aptidões aplicadas e confirmadas para este Pal do grupo.";
        return true;
    }

    private static bool IsSoloWorld(MemoryReader memory, ulong worldStorage, out string status)
    {
        if (GameProfile.MatchesBuild(memory) &&
            memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
            memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) && driver == 0)
        {
            status = "Mundo solo validado.";
            return true;
        }
        status = "O editor de aptid\u00f5es est\u00e1 dispon\u00edvel somente em mundo solo.";
        return false;
    }

    private static bool TryReadPal(MemoryReader memory, ulong address, ulong hasWorkFunction, ulong getRankFunction,
        out WorkSuitabilityPal pal)
    {
        pal = null!;
        var save = address + SaveParameterOffset;
        if (!Addressing.IsPlausible(address) ||
            !memory.TryRead(save + CharacterIdOffset, out uint characterIdIndex) ||
            !FNameReader.TryReadName(memory, characterIdIndex, out var characterId) ||
            !memory.TryRead(save + LevelOffset, out byte level) ||
            !memory.TryRead(save + RankOffset, out byte rank) ||
            !TryReadNickname(memory, save + NicknameOffset, out var nickname) ||
            !TryReadAddedRanks(memory, save + AddedRanksOffset, out var addedRanks))
            return false;

        var workLevels = new int[WorkSuitabilityCatalog.Items.Count];
        var workAvailable = new bool[WorkSuitabilityCatalog.Items.Count];
        for (var index = 0; index < workLevels.Length; index++)
        {
            var workType = (byte)WorkSuitabilityCatalog.Items[index].Value;
            if (!TryCallFunction(memory, address, hasWorkFunction, [workType, 0], out var hasWorkResult) ||
                hasWorkResult.Length < 2)
                return false;
            if (hasWorkResult[1] > 1)
                return false;
            workAvailable[index] = hasWorkResult[1] != 0;
            if (!workAvailable[index])
            {
                workLevels[index] = 0;
                continue;
            }

            var parameters = new byte[8];
            parameters[0] = workType;
            if (!TryCallFunction(memory, address, getRankFunction, parameters, out var result) || result.Length < 8)
                return false;
            var current = BitConverter.ToInt32(result, 4);
            if (current is < 0 or > 10)
                return false;
            workLevels[index] = current;
        }

        pal = new WorkSuitabilityPal(address.ToString("X", CultureInfo.InvariantCulture), characterId,
            nickname, level, Math.Max(1, (int)rank), false, workLevels, addedRanks, workAvailable);
        return true;
    }

    private static bool TryReadAddedRanks(MemoryReader memory, ulong arrayAddress, out int[] ranks)
    {
        ranks = new int[WorkSuitabilityCatalog.Items.Count];
        if (!TryReadAddedRankArray(memory, arrayAddress, out var snapshot))
            return false;

        var seen = new HashSet<int>();
        for (var i = 0; i < snapshot.Count; i++)
        {
            var offset = i * WorkEntrySize;
            var workType = snapshot.Entries[offset];
            var rank = BitConverter.ToInt32(snapshot.Entries, offset + 4);
            if (workType is < 1 or > MaximumWorkEntries || rank is < 0 or > 10 || !seen.Add(workType))
                return false;
            ranks[workType - 1] = rank;
        }
        return true;
    }

    private static bool TryReadAddedRankArray(MemoryReader memory, ulong arrayAddress,
        out AddedRankArraySnapshot snapshot)
    {
        snapshot = null!;
        if (!Addressing.IsPlausible(arrayAddress) ||
            !memory.TryRead(arrayAddress, out ulong data) ||
            !memory.TryRead(arrayAddress + 8, out int count) ||
            !memory.TryRead(arrayAddress + 12, out int capacity) ||
            count is < 0 or > MaximumWorkEntries || capacity < count || capacity > 256 ||
            (capacity > 0 && (!Addressing.IsPlausible(data) ||
                              !Addressing.IsPlausible(data + (ulong)capacity * WorkEntrySize - 1))))
            return false;

        var entries = new byte[count * WorkEntrySize];
        if (count > 0 && !memory.TryReadBlock(data, entries))
            return false;

        snapshot = new AddedRankArraySnapshot(arrayAddress, data, count, capacity, entries);
        return true;
    }

    private static bool TryApplyAddedRanks(MemoryReader memory, ulong arrayAddress, WorkSuitabilityPal current,
        IReadOnlyList<int> targetRanks, out AddedRankArraySnapshot original, out string status,
        out bool needsNativeGrowth)
    {
        original = null!;
        status = string.Empty;
        needsNativeGrowth = false;
        if (!TryReadAddedRankArray(memory, arrayAddress, out original))
        {
            status = "A lista interna de aptid\u00f5es est\u00e1 inv\u00e1lida; nenhuma altera\u00e7\u00e3o foi feita.";
            return false;
        }

        var entries = new List<byte[]>(original.Count + WorkSuitabilityCatalog.Items.Count);
        var entryByWorkType = new Dictionary<int, byte[]>();
        for (var i = 0; i < original.Count; i++)
        {
            var entry = original.Entries.AsSpan(i * WorkEntrySize, WorkEntrySize).ToArray();
            var workType = entry[0];
            if (workType is < 1 or > MaximumWorkEntries ||
                BitConverter.ToInt32(entry, 4) is < 0 or > 10 || entryByWorkType.ContainsKey(workType))
            {
                status = "A lista interna cont\u00e9m entradas duplicadas ou inv\u00e1lidas; nada foi alterado.";
                return false;
            }
            entryByWorkType.Add(workType, entry);
            entries.Add(entry);
        }

        for (var index = 0; index < targetRanks.Count; index++)
        {
            if (!current.WorkAvailable[index])
                continue;

            var workType = index + 1;
            var newAddedRank = targetRanks[index] - current.MinimumLevel(index);
            if (newAddedRank is < 0 or > 10)
            {
                status = $"O valor calculado para {WorkSuitabilityCatalog.Items[index].Name} est\u00e1 fora do intervalo permitido.";
                return false;
            }

            if (entryByWorkType.TryGetValue(workType, out var existing))
            {
                if (newAddedRank == 0)
                {
                    entries.Remove(existing);
                    entryByWorkType.Remove(workType);
                }
                else
                {
                    BitConverter.GetBytes(newAddedRank).CopyTo(existing, 4);
                }
            }
            else if (newAddedRank > 0)
            {
                var added = new byte[WorkEntrySize];
                added[0] = (byte)workType;
                BitConverter.GetBytes(newAddedRank).CopyTo(added, 4);
                entries.Add(added);
                entryByWorkType.Add(workType, added);
            }
        }

        if (entries.Count > original.Capacity)
        {
            needsNativeGrowth = true;
            status = "A lista precisa crescer usando o setter do jogo.";
            return false;
        }

        var updatedBytes = new byte[entries.Count * WorkEntrySize];
        for (var index = 0; index < entries.Count; index++)
            entries[index].CopyTo(updatedBytes, index * WorkEntrySize);

        if (entries.Count == original.Count && updatedBytes.AsSpan().SequenceEqual(original.Entries))
            return true;

        if (updatedBytes.Length > 0 && !memory.TryWriteBlock(original.Data, updatedBytes))
        {
            var restored = TryRestoreAddedRanks(memory, arrayAddress, original);
            status = restored
                ? "N\u00e3o foi poss\u00edvel atualizar a lista interna do Pal; os dados originais foram restaurados."
                : "A grava\u00e7\u00e3o parcial n\u00e3o p\u00f4de ser revertida. Feche o jogo sem salvar e reinicie o trainer.";
            return false;
        }

        if (!memory.TryWrite(arrayAddress + 8, entries.Count) ||
            !TryReadAddedRankArray(memory, arrayAddress, out var verified) ||
            verified.Count != entries.Count || !verified.Entries.AsSpan().SequenceEqual(updatedBytes))
        {
            var restored = TryRestoreAddedRanks(memory, arrayAddress, original);
            status = restored
                ? "A verifica\u00e7\u00e3o da lista falhou; os dados originais foram restaurados."
                : "A verifica\u00e7\u00e3o e a revers\u00e3o falharam. Feche o jogo sem salvar e reinicie o trainer.";
            return false;
        }

        return true;
    }

    private static bool TryRestoreAddedRanks(MemoryReader memory, ulong arrayAddress, AddedRankArraySnapshot original)
    {
        var entriesRestored = original.Entries.Length == 0 || memory.TryWriteBlock(original.Data, original.Entries);
        var countRestored = memory.TryWrite(arrayAddress + 8, original.Count);
        if (!entriesRestored || !countRestored || !TryReadAddedRankArray(memory, arrayAddress, out var verified))
            return false;
        return verified.Count == original.Count && verified.Entries.AsSpan().SequenceEqual(original.Entries);
    }

    private bool TryApplyWithNativeSetter(MemoryReader memory, ulong address, ulong hasWorkFunction,
        ulong getRankFunction, ulong setRankFunction, WorkSuitabilityPal original, IReadOnlyList<int> targetRanks)
    {
        var setterFailed = false;
        for (var index = 0; index < targetRanks.Count; index++)
        {
            if (!original.WorkAvailable[index] || targetRanks[index] == original.WorkLevels[index])
                continue;

            var addedRank = targetRanks[index] - original.MinimumLevel(index);
            if (!TryCallSetRank(memory, address, setRankFunction, index + 1, addedRank))
            {
                setterFailed = true;
                break;
            }
        }

        if (!setterFailed && TryReadPal(memory, address, hasWorkFunction, getRankFunction, out var updated) &&
            !targetRanks.Where((target, index) => original.WorkAvailable[index] && target != updated.WorkLevels[index]).Any())
        {
            Status = "Aptid\u00f5es aplicadas e confirmadas pelo setter do jogo.";
            return true;
        }

        if (!TryReadPal(memory, address, hasWorkFunction, getRankFunction, out var current))
        {
            Status = "O setter do jogo n\u00e3o confirmou a altera\u00e7\u00e3o e o Pal n\u00e3o p\u00f4de ser relido. Feche o jogo sem salvar.";
            return false;
        }

        var rollbackCallsSucceeded = true;
        for (var index = 0; index < original.WorkLevels.Length; index++)
        {
            if (!original.WorkAvailable[index] || current.AddedRanks[index] == original.AddedRanks[index])
                continue;

            var previousAddedRank = original.AddedRanks[index];
            if (!TryCallSetRank(memory, address, setRankFunction, index + 1, previousAddedRank))
                rollbackCallsSucceeded = false;
        }

        var rollbackVerified = rollbackCallsSucceeded &&
            TryReadPal(memory, address, hasWorkFunction, getRankFunction, out var restored) &&
            original.WorkLevels.Where((level, index) => original.WorkAvailable[index] && level != restored.WorkLevels[index]).Any() == false;

        Status = rollbackVerified
            ? "O setter nativo n\u00e3o confirmou o resultado; os n\u00edveis originais foram restaurados."
            : "O setter nativo falhou e a restaura\u00e7\u00e3o n\u00e3o p\u00f4de ser confirmada. Feche o jogo sem salvar e reinicie o trainer.";
        return false;
    }

    private static bool TryReadNickname(MemoryReader memory, ulong fstringAddress, out string nickname)
    {
        nickname = string.Empty;
        if (!memory.TryRead(fstringAddress, out ulong data) ||
            !memory.TryRead(fstringAddress + 8, out int count) ||
            !memory.TryRead(fstringAddress + 12, out int capacity) ||
            count is < 0 or > 128 || capacity < count || capacity > 256)
            return false;
        if (count == 0)
            return true;
        if (!Addressing.IsPlausible(data))
            return false;
        var bytes = new byte[count * 2];
        if (!memory.TryReadBlock(data, bytes))
            return false;
        nickname = Encoding.Unicode.GetString(bytes).TrimEnd('\0');
        return true;
    }

    private bool TryResolveFunctions(MemoryReader memory, out ulong hasWork, out ulong getRank, out ulong setRank, out string status)
    {
        hasWork = getRank = setRank = 0;
        if (_functionCache.TryGetValue(memory, out var cached))
        {
            hasWork = cached.HasWork;
            getRank = cached.GetRank;
            setRank = cached.SetRank;
            status = string.Empty;
            return true;
        }

        const string owner = "PalIndividualCharacterParameter";
        var names = new[] { "Function", owner, "HasWorkSuitability", "GetWorkSuitabilityRankWithCharacterRank", "SetWorkSuitabilityAddRank" };
        if (!FNameReader.TryFindNameIndices(memory, names, out var ids))
        {
            status = "Não foi possível localizar os nomes das funções de aptidão.";
            return false;
        }

        NativeFunctionLookup.Signature[] signatures =
        [
            new(ids[owner], ids["HasWorkSuitability"], 2),
            new(ids[owner], ids["GetWorkSuitabilityRankWithCharacterRank"], 8),
            new(ids[owner], ids["SetWorkSuitabilityAddRank"], 8)
        ];
        if (!NativeFunctionLookup.TryFind(memory, ids["Function"], signatures, out var functions))
        {
            status = "Não foi possível validar as funções de aptidão desta build.";
            return false;
        }

        hasWork = functions[0];
        getRank = functions[1];
        setRank = functions[2];
        _functionCache.Clear();
        _functionCache[memory] = (hasWork, getRank, setRank);
        status = string.Empty;
        return true;
    }
    private static bool TryCallSetRank(MemoryReader memory, ulong palAddress, ulong functionAddress,
        int workType, int addedRank)
    {
        var parameters = new byte[8];
        parameters[0] = (byte)workType;
        BitConverter.GetBytes(addedRank).CopyTo(parameters, 4);
        return TryCallFunction(memory, palAddress, functionAddress, parameters, out _);
    }

    private static bool TryCallFunction(MemoryReader memory, ulong objectAddress, ulong functionAddress,
        byte[] parameters, out byte[] result) =>
        FastTravelEditor.TryCallFunction(memory, objectAddress, functionAddress, parameters, out result);
}

internal static class FNameReader
{
    private sealed record NameFallback(Dictionary<string, uint> ByName, Dictionary<uint, string> ById);
    private static readonly Lazy<NameFallback> Fallback = new(LoadFallback);

    public static bool TryResolveFName(MemoryReader memory, string value, out uint nameId, out int number, out string error)
    {
        nameId = 0;
        number = 0;
        error = "Não foi possível validar a tabela de nomes do jogo nesta sessão.";
        if (!NamePoolLocator.TryGetPool(memory, out var pool))
            return false;

        var separator = value.LastIndexOf('_');
        uint suffix = 0;
        var baseName = separator > 0 && separator < value.Length - 1 &&
                       (value.Length - separator == 2 || value[separator + 1] != '0') &&
                       uint.TryParse(value.AsSpan(separator + 1), NumberStyles.None, CultureInfo.InvariantCulture, out suffix) &&
                       suffix < int.MaxValue ? value[..separator] : null;
        var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { value };
        if (baseName is not null)
            wanted.Add(baseName);
        var ids = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        if (!ScanPool(memory, pool, wanted, ids) && !ids.ContainsKey(value))
            return false;

        error = $"O ID {value} está no catálogo do trainer, mas não foi encontrado nos nomes carregados do jogo.";
        if (ids.TryGetValue(value, out nameId))
            return true;
        if (baseName is null || !ids.TryGetValue(baseName, out nameId))
            return false;

        number = (int)suffix + 1;
        return true;
    }

    public static bool TryReadName(MemoryReader memory, uint id, out string name)
    {
        name = string.Empty;
        if (GameProfile.MatchesBuild(memory) && Fallback.Value.ById.TryGetValue(id, out var cachedName))
        {
            name = cachedName;
            return true;
        }
        return NamePoolLocator.TryGetPool(memory, out var pool) &&
               NamePoolLocator.TryReadEntry(memory, pool, id, out name);
    }

    public static bool TryFindNameIndices(MemoryReader memory, IReadOnlyList<string> names, out Dictionary<string, uint> ids)
    {
        ids = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        var wanted = new HashSet<string>(names, StringComparer.OrdinalIgnoreCase);
        if (GameProfile.MatchesBuild(memory))
        {
            var fallback = Fallback.Value.ByName;
            foreach (var name in wanted.ToArray())
            {
                if (fallback.TryGetValue(name, out var index))
                {
                    ids[name] = index;
                    wanted.Remove(name);
                }
            }
        }
        if (wanted.Count == 0)
            return true;

        return NamePoolLocator.TryGetPool(memory, out var pool) && ScanPool(memory, pool, wanted, ids) && wanted.Count == 0;
    }

    private static bool ScanPool(MemoryReader memory, ulong pool, HashSet<string> wanted, Dictionary<string, uint> ids)
    {
        if (!NamePoolLocator.TryGetBounds(memory, pool, out var lastBlock, out var used))
            return false;

        for (uint blockIndex = 0; blockIndex <= lastBlock && wanted.Count > 0; blockIndex++)
        {
            var size = blockIndex == lastBlock ? (int)used : NamePoolLocator.BlockSize;
            if (size == 0)
                continue;
            if (!memory.TryRead(pool + 0x10 + blockIndex * 8, out ulong block) || !Addressing.IsPlausible(block))
                return false;
            var bytes = new byte[size];
            if (!memory.TryReadBlock(block, bytes))
                return false;

            for (var offset = 0; offset <= bytes.Length - 2;)
            {
                var header = BitConverter.ToUInt16(bytes, offset);
                var wide = (header & 1) != 0;
                var length = header >> 6;
                if (length == 0)
                {
                    offset += 2;
                    continue;
                }

                var textLength = length * (wide ? 2 : 1);
                if (offset + 2 + textLength > bytes.Length)
                    break;

                string value;
                if (wide)
                    value = Encoding.Unicode.GetString(bytes, offset + 2, textLength);
                else
                    value = Encoding.ASCII.GetString(bytes, offset + 2, textLength);

                if (wanted.Remove(value))
                    ids[value] = (blockIndex << 16) | (uint)(offset / 2);

                offset += (2 + textLength + 1) & ~1;
            }
        }
        return true;
    }

    private static NameFallback LoadFallback()
    {
        var byName = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
        var byId = new Dictionary<uint, string>();
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("TrainerMenuExternal.PalNameIndexFallback.tsv");
        if (stream is null)
            return new NameFallback(byName, byId);

        using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        while (reader.ReadLine() is { } line)
        {
            var separator = line.IndexOf('\t');
            if (separator <= 0 || separator == line.Length - 1 ||
                !uint.TryParse(line.AsSpan(separator + 1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var id))
                continue;

            var value = line[..separator];
            if (byName.TryAdd(value, id))
                byId.TryAdd(id, value);
        }

        return new NameFallback(byName, byId);
    }
}

internal sealed record WorkSuitabilityOption(int Value, string Name, string ShortName);

internal static class WorkSuitabilityCatalog
{
    public static IReadOnlyList<WorkSuitabilityOption> Items { get; } =
    [
        new(1, "Acender", "Fogo"),
        new(2, "Regar", "Rega"),
        new(3, "Semear", "Plantio"),
        new(4, "Gerar eletricidade", "Eletricidade"),
        new(5, "Trabalho manual", "Artesanato"),
        new(6, "Coletar", "Coleta"),
        new(7, "Derrubar árvores", "Derrubada"),
        new(8, "Minerar", "Mineração"),
        new(9, "Extrair petróleo", "Petróleo"),
        new(10, "Produzir remédios", "Remédios"),
        new(11, "Resfriar", "Resfriamento"),
        new(12, "Transportar", "Transporte"),
        new(13, "Produzir na fazenda", "Fazenda")
    ];
}
