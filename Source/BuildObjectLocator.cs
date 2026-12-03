namespace TrainerMenuExternal;

internal static class BuildObjectLocator
{
    private const ulong BuildMapVtableOffset = 0x7360BE8;
    private const ulong CompositeTableVtableOffset = 0x80DD048;
    private const ulong OuterOffset = 0x20;
    private const ulong ManagerBuildOperatorOffset = 0x2B0;
    private const ulong OperatorDataMapOffset = 0xA8;

    public static bool TryFindCandidates(MemoryReader memory, ulong world, out ulong map, out List<ulong> tables)
    {
        map = 0;
        tables = [];
        if (!GameObjectRegistry.TryFind(memory, BuildMapVtableOffset, CompositeTableVtableOffset,
            out var maps, out tables))
            return false;

        foreach (var candidate in maps)
        {
            if (!IsWorldBuildMap(memory, world, candidate))
                continue;
            if (map != 0)
                return false;
            map = candidate;
        }

        return map != 0 && tables.Count > 0;
    }

    private static bool IsWorldBuildMap(MemoryReader memory, ulong world, ulong map)
    {
        if (!memory.TryRead(map + OuterOffset, out ulong buildOperator) || !Addressing.IsPlausible(buildOperator) ||
            !memory.TryRead(buildOperator + OperatorDataMapOffset, out ulong operatorMap) || operatorMap != map ||
            !memory.TryRead(buildOperator + OuterOffset, out ulong manager) || !Addressing.IsPlausible(manager) ||
            !memory.TryRead(manager + ManagerBuildOperatorOffset, out ulong managerOperator) ||
            managerOperator != buildOperator)
            return false;

        var owner = manager;
        for (var depth = 0; depth < 8; depth++)
        {
            if (owner == world)
                return true;
            if (!Addressing.IsPlausible(owner) || !memory.TryRead(owner + OuterOffset, out owner))
                return false;
        }

        return false;
    }
}
