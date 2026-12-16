namespace TrainerMenuExternal;

internal sealed class BuildMaterials(bool instant = false)
{
    // The SDK confirms the row fields. Container layouts remain the original trainer's UE container model.
    private readonly record struct MapLayout(ulong Offset, int Stride, bool Inline);
    private static readonly MapLayout WorldLayout = new(0x28, 0xA8, true);
    private static readonly MapLayout TableLayout = new(0x30, 0x18, false);
    private static readonly int[] CountOffsets =
    [
        checked((int)GameProfile.BuildObjectMaterial1Count), checked((int)GameProfile.BuildObjectMaterial2Count),
        checked((int)GameProfile.BuildObjectMaterial3Count), checked((int)GameProfile.BuildObjectMaterial4Count)
    ];
    private const int WorkAmountOffset = checked((int)GameProfile.BuildObjectRequiredWork);
    private const int RowPrefixSize = 0x64;
    private const int MaxRows = 8192;

    private readonly record struct Map(ulong Address, long ObjectIdentity, ulong Data, int Slots, int Holes);
    private readonly record struct Row(ulong Entry, ulong Key, ulong Address, ulong ObjectId, int[] Counts,
        ulong[] Materials, float WorkAmount);
    private readonly record struct Write(Map Source, MapLayout Layout, Row Row, int Offset, int OriginalBits);

    private readonly List<Write> _writes = [];
    private string FeatureName => instant ? "Construção instantânea" : "Construção livre";
    private Map _worldMap;
    private Map _tableMap;
    private ulong _world;
    private bool _attempted;
    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, bool requested, ulong mapObject, ulong tableObject)
    {
        if (!requested)
        {
            if (_attempted || _writes.Count != 0)
                Reset(memory);
            return;
        }

        var solo = memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
            memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) && netDriver == 0;

        if (_attempted)
        {
            if (_writes.Count != 0 &&
                (!solo || world != _world || !IsSameMap(memory, _worldMap) || !IsSameMap(memory, _tableMap)))
            {
                var restored = Restore(memory);
                Status = restored ? $"O mundo mudou. Reative {FeatureName}." :
                    $"O mundo mudou. Parte dos valores de {FeatureName} não pôde ser restaurada.";
            }
            return;
        }

        _attempted = true;
        if (!solo)
        {
            Status = $"{FeatureName} requer um mundo solo com multijogador desligado.";
            return;
        }

        var automatic = mapObject == 0 && tableObject == 0;
        if (!TryResolveRows(memory, world, mapObject, tableObject, instant, out _worldMap, out _tableMap,
            out var worldRows, out var tableRows))
        {
            Status = automatic ? "Busca automática indisponível. Reative a opção para tentar novamente." :
                "Os dados de construção não coincidem. Atualize os dois endereços e tente de novo.";
            return;
        }

        if (!memory.TryRead(worldStorage, out ulong currentWorld) || currentWorld != world ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong currentNetDriver) || currentNetDriver != 0 ||
            !IsSameMap(memory, _worldMap) || !IsSameMap(memory, _tableMap))
        {
            Status = $"O mundo ou as tabelas mudaram. Reative {FeatureName}.";
            return;
        }

        _world = world;
        if (!Apply(memory, _worldMap, WorldLayout, worldRows.Values) ||
            !Apply(memory, _tableMap, TableLayout, tableRows.Values))
        {
            var restored = Restore(memory);
            Status = restored ? $"Não foi possível aplicar {FeatureName}. Os valores foram restaurados." :
                $"Não foi possível restaurar todos os valores de {FeatureName}. Reinicie o Palworld.";
            return;
        }

        Status = $"{FeatureName} aplicada a {worldRows.Count} registros.";
    }

    private static bool TryResolveRows(MemoryReader memory, ulong world, ulong mapObject, ulong tableObject, bool verifyWork,
        out Map worldMap, out Map tableMap, out Dictionary<ulong, Row> worldRows, out Dictionary<ulong, Row> tableRows)
    {
        worldMap = tableMap = default;
        worldRows = tableRows = [];
        List<ulong> candidates;
        if (mapObject == 0 && tableObject == 0)
        {
            if (!BuildObjectLocator.TryFindCandidates(memory, world, out mapObject, out candidates))
                return false;
        }
        else
        {
            candidates = [tableObject];
        }

        if (!TryReadRows(memory, mapObject, WorldLayout, out worldMap, out worldRows))
            return false;

        foreach (var candidate in candidates)
        {
            if (!memory.TryRead(candidate + TableLayout.Offset + 8, out int slots) ||
                !memory.TryRead(candidate + TableLayout.Offset + 0x34, out int holes) ||
                (long)slots - holes != worldRows.Count ||
                !TryReadRows(memory, candidate, TableLayout, out var map, out var rows) ||
                !RowsMatch(worldRows, rows, verifyWork))
                continue;

            if (tableMap != default)
                return false;
            tableMap = map;
            tableRows = rows;
        }

        return tableMap != default;
    }

    private static bool RowsMatch(Dictionary<ulong, Row> worldRows, Dictionary<ulong, Row> tableRows, bool verifyWork) =>
        tableRows.Count == worldRows.Count && worldRows.All(pair =>
            tableRows.TryGetValue(pair.Key, out var row) && row.ObjectId == pair.Value.ObjectId &&
            row.Materials.SequenceEqual(pair.Value.Materials) &&
            (!verifyWork || (float.IsFinite(row.WorkAmount) && row.WorkAmount is >= 0 and <= 10_000_000 &&
                row.WorkAmount == pair.Value.WorkAmount)));

    public void Reset(MemoryReader memory)
    {
        if (memory.HasExited)
        {
            _writes.Clear();
            Status = null;
        }
        else
        {
            Status = Restore(memory) ? null : $"Parte dos valores de {FeatureName} não pôde ser restaurada.";
        }
        _attempted = false;
        _world = 0;
    }

    private bool Apply(MemoryReader memory, Map map, MapLayout layout, IEnumerable<Row> rows)
    {
        if (!IsSameMap(memory, map))
            return false;

        foreach (var row in rows)
        {
            if (!IsSameRow(memory, layout, row))
                return false;

            if (instant)
            {
                if (row.WorkAmount > 0 &&
                    !TryZero(memory, map, layout, row, WorkAmountOffset, BitConverter.SingleToInt32Bits(row.WorkAmount)))
                    return false;
                continue;
            }

            for (var i = 0; i < CountOffsets.Length; i++)
            {
                if (row.Counts[i] != 0 && !TryZero(memory, map, layout, row, CountOffsets[i], row.Counts[i]))
                    return false;
            }
        }

        return true;
    }

    private bool TryZero(MemoryReader memory, Map map, MapLayout layout, Row row, int offset, int originalBits)
    {
        var address = row.Address + (ulong)offset;
        if (!memory.TryRead(address, out int current) || current != originalBits || !memory.TryWrite(address, 0))
            return false;

        _writes.Add(new Write(map, layout, row, offset, originalBits));
        return true;
    }

    private bool Restore(MemoryReader memory)
    {
        var restored = true;
        foreach (var write in _writes)
        {
            if (!IsSameMap(memory, write.Source) || !IsSameRow(memory, write.Layout, write.Row))
            {
                restored = false;
                continue;
            }

            var address = write.Row.Address + (ulong)write.Offset;
            if (!memory.TryRead(address, out int current) ||
                (current == 0 && !memory.TryWrite(address, write.OriginalBits)))
                restored = false;
        }

        _writes.Clear();
        return restored;
    }

    private static bool IsSameMap(MemoryReader memory, Map map) =>
        memory.TryRead(map.Address - 0x20, out long identity) && identity == map.ObjectIdentity &&
        memory.TryRead(map.Address, out ulong data) && data == map.Data &&
        memory.TryRead(map.Address + 8, out int slots) && slots == map.Slots &&
        memory.TryRead(map.Address + 0x34, out int holes) && holes == map.Holes;

    private static bool IsSameRow(MemoryReader memory, MapLayout layout, Row row) =>
        memory.TryRead(row.Entry, out ulong key) && key == row.Key &&
        (layout.Inline || (memory.TryRead(row.Entry + 8, out ulong target) && target == row.Address)) &&
        memory.TryRead(row.Address + 8, out ulong objectId) && objectId == row.ObjectId;

    private static bool TryReadRows(MemoryReader memory, ulong owner, MapLayout layout, out Map map,
        out Dictionary<ulong, Row> rows)
    {
        rows = new();
        map = default;
        if (!Addressing.IsPlausible(owner) || owner % 8 != 0 ||
            !memory.TryRead(owner, out ulong vtable) ||
            vtable < memory.ModuleBase || vtable - memory.ModuleBase >= (ulong)memory.ModuleSize)
            return false;

        var address = owner + layout.Offset;
        var header = new byte[0x38];
        if (!memory.TryReadBlock(address, header) || !memory.TryRead(address - 0x20, out long identity))
            return false;

        var slots = BitConverter.ToInt32(header, 8);
        var capacity = BitConverter.ToInt32(header, 12);
        var bitCount = BitConverter.ToInt32(header, 0x28);
        var holes = BitConverter.ToInt32(header, 0x34);
        if (slots < 1 || slots > MaxRows || capacity < slots || bitCount != slots || holes < 0 || holes >= slots)
            return false;

        var data = BitConverter.ToUInt64(header, 0);
        var entries = new byte[slots * layout.Stride];
        if (!memory.TryReadBlock(data, entries))
            return false;

        var bitData = BitConverter.ToUInt64(header, 0x20);
        var flags = new byte[(slots + 31) / 32 * 4];
        if (bitData == 0 && flags.Length <= 16)
            Array.Copy(header, 0x10, flags, 0, flags.Length);
        else if (!memory.TryReadBlock(bitData, flags))
            return false;

        map = new Map(address, identity, data, slots, holes);
        var rowBuffer = new byte[RowPrefixSize];
        for (var slot = 0; slot < slots; slot++)
        {
            if ((flags[slot / 8] & (1 << (slot % 8))) == 0)
                continue;

            var offset = slot * layout.Stride;
            var key = BitConverter.ToUInt64(entries, offset);
            var entry = data + (ulong)offset;
            var rowAddress = layout.Inline ? entry + 8 : BitConverter.ToUInt64(entries, offset + 8);
            if (layout.Inline)
                Array.Copy(entries, offset + 8, rowBuffer, 0, rowBuffer.Length);
            else if (!memory.TryReadBlock(rowAddress, rowBuffer))
                return false;

            var counts = new int[CountOffsets.Length];
            var materials = new ulong[CountOffsets.Length];
            for (var i = 0; i < CountOffsets.Length; i++)
            {
                counts[i] = BitConverter.ToInt32(rowBuffer, CountOffsets[i]);
                materials[i] = BitConverter.ToUInt64(rowBuffer, CountOffsets[i] - 8);
                if (counts[i] is < 0 or > 100000)
                    return false;
            }

            var objectId = BitConverter.ToUInt64(rowBuffer, 8);
            var workAmount = BitConverter.ToSingle(rowBuffer, WorkAmountOffset);
            if (!rows.TryAdd(key, new Row(entry, key, rowAddress, objectId, counts, materials, workAmount)))
                return false;
        }

        return rows.Count == slots - holes && IsSameMap(memory, map);
    }
}
