namespace TrainerMenuExternal;

internal static class GameObjectRegistry
{
    // Palworld Steam build 27199634, confirmed against UE4SS's live GUObjectArray address.
    internal const ulong ObjectRegistryOffset = 0x9193D40;
    internal const int SlotsPerChunk = 65536;
    internal const int SlotSize = 24;
    internal const int MaximumChunks = 32;

    internal static bool TryGetRegistry(MemoryReader memory, out ulong chunkList, out int count, out int chunks)
    {
        chunkList = 0;
        count = chunks = 0;
        if (!IsSupportedExecutable(memory))
            return false;

        var registry = memory.ModuleBase + ObjectRegistryOffset;
        if (!memory.TryRead(registry + 0x10, out chunkList) || !Addressing.IsPlausible(chunkList) ||
            !memory.TryRead(registry + 0x24, out count) || !memory.TryRead(registry + 0x2C, out chunks) ||
            count is <= 0 or > SlotsPerChunk * MaximumChunks ||
            chunks != (count + SlotsPerChunk - 1) / SlotsPerChunk)
        {
            chunkList = 0;
            count = chunks = 0;
            return false;
        }

        return true;
    }

    public static bool TryFind(MemoryReader memory, ulong vtableOffset, ulong otherVtableOffset,
        out List<ulong> matches, out List<ulong> otherMatches)
    {
        matches = [];
        otherMatches = [];
        if (!IsSupportedExecutable(memory))
            return false;

        if (!TryGetRegistry(memory, out var chunkList, out var count, out _))
            return false;

        var fullChunk = new byte[SlotsPerChunk * SlotSize];
        var header = new byte[16];
        for (var first = 0; first < count; first += SlotsPerChunk)
        {
            var slots = Math.Min(SlotsPerChunk, count - first);
            var buffer = slots == SlotsPerChunk ? fullChunk : new byte[slots * SlotSize];
            if (!memory.TryRead(chunkList + (ulong)(first / SlotsPerChunk) * 8, out ulong chunk) ||
                !memory.TryReadBlock(chunk, buffer))
                return false;

            for (var index = 0; index < slots; index++)
            {
                var candidate = BitConverter.ToUInt64(buffer, index * SlotSize);
                if (candidate == 0 || !memory.TryReadBlock(candidate, header) ||
                    BitConverter.ToInt32(header, 12) != first + index)
                    continue;

                var vtable = BitConverter.ToUInt64(header, 0);
                if (vtable == memory.ModuleBase + vtableOffset)
                    matches.Add(candidate);
                else if (otherVtableOffset != 0 && vtable == memory.ModuleBase + otherVtableOffset)
                    otherMatches.Add(candidate);
            }
        }

        return true;
    }

    public static bool IsSupportedExecutable(MemoryReader memory) =>
        GameProfile.MatchesBuild(memory);
}
