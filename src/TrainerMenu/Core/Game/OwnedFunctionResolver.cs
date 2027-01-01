namespace TrainerMenuExternal;
internal static class OwnedFunctionResolver
{
    private const int ObjectSlotSize = GameObjectRegistry.SlotSize;
    internal static bool TryFind(MemoryReader memory, string ownerClass, string[] functionNames,
        out Dictionary<string, ulong> matches)
    {
        matches = new Dictionary<string, ulong>(StringComparer.Ordinal);
        var names = new List<string>(functionNames.Length + 2) { "Function", ownerClass };
        names.AddRange(functionNames);
        if (!FNameReader.TryFindNameIndices(memory, names, out var ids) ||
            !GameObjectRegistry.TryGetRegistry(memory, out var chunks, out var count, out _))
            return false;

        var functionIds = new Dictionary<uint, string>();
        foreach (var functionName in functionNames)
        {
            if (!ids.TryGetValue(functionName, out var nameId) || functionIds.ContainsKey(nameId))
                return false;
            functionIds.Add(nameId, functionName);
        }

        var header = new byte[0x28];
        for (var first = 0; first < count; first += GameObjectRegistry.SlotsPerChunk)
        {
            var slots = Math.Min(GameObjectRegistry.SlotsPerChunk, count - first);
            var entries = new byte[slots * ObjectSlotSize];
            if (!memory.TryRead(chunks + (ulong)(first / GameObjectRegistry.SlotsPerChunk) * sizeof(ulong), out ulong chunk) ||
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

}
