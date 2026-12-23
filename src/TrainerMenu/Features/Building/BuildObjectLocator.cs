namespace TrainerMenuExternal;

internal static class BuildObjectLocator
{
    // Steam build 27405241. These vtables were read from live UE4SS objects.
    private const ulong BuildMapVtableOffset = 0x6F701E8;
    private const ulong CompositeTableVtableOffset = 0x7D32738;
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
            managerOperator != buildOperator ||
            !memory.TryRead(manager + OuterOffset, out ulong managerWorld) || managerWorld != world)
            return false;
        return true;
    }
}
