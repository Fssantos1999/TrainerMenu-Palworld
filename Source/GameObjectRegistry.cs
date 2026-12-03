namespace TrainerMenuExternal;

internal static class GameObjectRegistry
{
    // Palworld Steam 1.0.5 executable, relative to the loaded module.
    private const uint ExecutableTimestamp = 0x6AA377C1;
    private const int ExecutableSize = 0xA011000;
    private const ulong ObjectRegistryOffset = 0x9520980;
    private const int SlotsPerChunk = 65536;
    private const int SlotSize = 24;
    private const int MaximumChunks = 32;

    public static bool TryFind(MemoryReader memory, ulong vtableOffset, ulong otherVtableOffset,
        out List<ulong> matches, out List<ulong> otherMatches)
    {
        matches = [];
        otherMatches = [];
        if (!IsSupportedExecutable(memory))
            return false;

        var registry = memory.ModuleBase + ObjectRegistryOffset;
        if (!memory.TryRead(registry + 0x10, out ulong chunkList) ||
            !memory.TryRead(registry + 0x24, out int count) ||
            !memory.TryRead(registry + 0x2C, out int chunks) ||
            count <= 0 || count > SlotsPerChunk * MaximumChunks ||
            chunks < (count + SlotsPerChunk - 1) / SlotsPerChunk || chunks > MaximumChunks)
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
        memory.ModuleSize == ExecutableSize &&
        memory.TryRead(memory.ModuleBase + 0x3C, out int peOffset) &&
        peOffset is >= 0x40 and <= 0x1000 &&
        memory.TryRead(memory.ModuleBase + (ulong)peOffset, out uint signature) && signature == 0x00004550 &&
        memory.TryRead(memory.ModuleBase + (ulong)peOffset + 8, out uint timestamp) &&
        timestamp == ExecutableTimestamp;
}
