using System.Globalization;

namespace TrainerMenuExternal;

internal sealed class PassiveSkillTable
{
    private const ulong RowMap = 0x30;
    private const int SlotSize = 24;
    private readonly Dictionary<ulong, PalPassive> _rows = new();

    public PalPassive[] Catalog() => _rows.Values.Where(p => p.IsCatalogued)
        .GroupBy(p => p.Name, StringComparer.OrdinalIgnoreCase)
        .Where(group => group.Count() == 1).Select(group => group.Single())
        .OrderBy(p => p.Label, StringComparer.CurrentCultureIgnoreCase).ToArray();

    public PalPassive Resolve(ulong key, int slot) => key != 0 && _rows.TryGetValue(key, out var passive)
        ? passive : new(key, $"Passiva inválida (posição {slot + 1})") { IsInvalid = true };

    public static bool TryLoad(MemoryReader memory, ulong worldStorage, out PassiveSkillTable result)
    {
        result = null!;
        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldGameInstance, out ulong instance) || !Addressing.IsPlausible(instance) ||
            !memory.TryRead(instance + GameProfile.PalGameInstancePassiveSkillManager, out ulong manager) ||
            !Addressing.IsPlausible(manager) ||
            !memory.TryRead(manager + GameProfile.PassiveSkillDataTable, out ulong table) ||
            !NamePoolLocator.TryGetPool(memory, out var pool) ||
            !HasName(table, "DT_PassiveSkill_Main") ||
            !memory.TryRead(table + GameProfile.DataTableRowStruct, out ulong schema) ||
            !HasName(schema, "PalPassiveSkillDatabaseRow"))
            return false;

        var header = new byte[0x38];
        if (!memory.TryReadBlock(table + RowMap, header))
            return false;

        var data = BitConverter.ToUInt64(header);
        var slots = BitConverter.ToInt32(header, 8);
        var holes = BitConverter.ToInt32(header, 0x34);
        if (!Addressing.IsPlausible(data) || slots is < 1 or > 8192 ||
            BitConverter.ToInt32(header, 12) < slots || BitConverter.ToInt32(header, 0x28) != slots ||
            holes < 0 || holes >= slots)
            return false;

        var flags = new byte[((slots + 31) / 32) * 4];
        var flagsAddress = BitConverter.ToUInt64(header, 0x20);
        if (flagsAddress == 0 && flags.Length <= 16)
            header.AsSpan(0x10, flags.Length).CopyTo(flags);
        else if (!Addressing.IsPlausible(flagsAddress) || !memory.TryReadBlock(flagsAddress, flags))
            return false;

        var entries = new byte[slots * SlotSize];
        if (!memory.TryReadBlock(data, entries))
            return false;

        var live = new PassiveSkillTable();
        for (var i = 0; i < slots; i++)
        {
            if ((flags[i / 8] & (1 << (i % 8))) == 0)
                continue;

            var offset = i * SlotSize;
            var key = BitConverter.ToUInt64(entries, offset);
            if (!Addressing.IsPlausible(BitConverter.ToUInt64(entries, offset + 8)) ||
                !NamePoolLocator.TryReadEntry(memory, pool, (uint)key, out var name))
                return false;

            // A chave original inclui o número do FName. Índices de outra sessão não são válidos aqui.
            var number = (uint)(key >> 32);
            if (number != 0)
                name += "_" + (number - 1).ToString(CultureInfo.InvariantCulture);
            if (!live._rows.TryAdd(key, new(key, name)))
                return false;
        }

        var recheck = new byte[header.Length];
        if (live._rows.Count != slots - holes || !memory.TryReadBlock(table + RowMap, recheck) ||
            !header.AsSpan().SequenceEqual(recheck) || !memory.TryRead(worldStorage, out ulong current) || current != world)
            return false;

        result = live;
        return true;

        bool HasName(ulong address, string expected) => Addressing.IsPlausible(address) &&
            memory.TryRead(address + 0x18, out uint id) &&
            NamePoolLocator.TryReadEntry(memory, pool, id, out var actual) && actual == expected;
    }
}
