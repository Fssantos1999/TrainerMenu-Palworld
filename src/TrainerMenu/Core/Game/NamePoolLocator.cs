using System.Runtime.CompilerServices;

namespace TrainerMenuExternal;

internal static class NamePoolLocator
{
    internal const int BlockSize = 0x20000;
    private const int MaximumBlocks = 8192;
    private static readonly ConditionalWeakTable<MemoryReader, SearchState> Searches = new();

    private sealed class SearchState
    {
        public ulong Pool;
        public long RetryAfter;
    }

    internal static bool TryGetPool(MemoryReader memory, out ulong pool)
    {
        var state = Searches.GetValue(memory, _ => new SearchState());
        lock (state)
        {
            if (state.Pool == 0 && Environment.TickCount64 >= state.RetryAfter)
            {
                state.Pool = FindPool(memory);
                state.RetryAfter = Environment.TickCount64 + 5000;
            }
            pool = state.Pool;
            return pool != 0;
        }
    }

    private static ulong FindPool(MemoryReader memory)
    {
        var headers = new byte[0x2000];
        if (!GameProfile.MatchesBuild(memory) || !memory.TryReadBlock(memory.ModuleBase, headers))
            return 0;

        var pe = BitConverter.ToInt32(headers, 0x3C);
        if (pe is < 0x40 or > 0x1000 || BitConverter.ToUInt32(headers, pe) != 0x4550)
            return 0;
        var sectionCount = BitConverter.ToUInt16(headers, pe + 6);
        var sections = pe + 24 + BitConverter.ToUInt16(headers, pe + 20);
        if (sections + sectionCount * 40 > headers.Length)
            return 0;

        ulong found = 0;
        for (var index = 0; index < sectionCount; index++)
        {
            var section = sections + index * 40;
            var flags = BitConverter.ToUInt32(headers, section + 36);
            if ((flags & 0xE0000000) != 0xC0000000)
                continue;

            var start = BitConverter.ToUInt32(headers, section + 12);
            var size = BitConverter.ToUInt32(headers, section + 8);
            if (size < 0x38 || (long)start + size > memory.ModuleSize)
                continue;
            var data = new byte[(int)size];
            if (!memory.TryReadBlock(memory.ModuleBase + start, data))
                return 0;
            for (var offset = (int)((8 - (start & 7)) & 7); offset <= data.Length - 0x38; offset += 8)
            {
                var last = BitConverter.ToUInt32(data, offset + 8);
                var used = BitConverter.ToUInt32(data, offset + 12);
                if (last is < 4 or >= MaximumBlocks || used > BlockSize || (used & 1) != 0 ||
                    !Addressing.IsPlausible(BitConverter.ToUInt64(data, offset + 0x10)) ||
                    !Addressing.IsPlausible(BitConverter.ToUInt64(data, offset + 0x30)))
                    continue;

                var candidate = memory.ModuleBase + start + (ulong)offset;
                // Comparison indices from the UE4SS dump for Steam build 27405241.
                if (!Matches(memory, candidate, 0, "None") ||
                    !Matches(memory, candidate, 0x219, "Function") ||
                    !Matches(memory, candidate, 0x4EEAC, "PalPlayerInventoryData"))
                    continue;
                if (found != 0)
                    return 0;
                found = candidate;
            }
        }
        return found;
    }

    internal static bool TryGetBounds(MemoryReader memory, ulong pool, out uint last, out uint used)
    {
        used = 0;
        return memory.TryRead(pool + 8, out last) && last < MaximumBlocks &&
               memory.TryRead(pool + 12, out used) && used <= BlockSize && (used & 1) == 0;
    }

    internal static bool TryReadEntry(MemoryReader memory, ulong pool, uint id, out string name)
    {
        name = string.Empty;
        var blockIndex = id >> 16;
        var offset = (id & 0xFFFF) * 2;
        if (!TryGetBounds(memory, pool, out var last, out var used) || blockIndex > last ||
            !memory.TryRead(pool + 0x10 + blockIndex * 8, out ulong block) || !Addressing.IsPlausible(block))
            return false;

        var limit = blockIndex == last ? used : BlockSize;
        if (offset + 2 > limit || !memory.TryRead(block + offset, out ushort header))
            return false;

        var wide = (header & 1) != 0;
        var length = (header >> 6) * (wide ? 2 : 1);
        if (length == 0 || offset + 2 + length > limit)
            return false;
        var bytes = new byte[length];
        if (!memory.TryReadBlock(block + offset + 2, bytes))
            return false;
        name = (wide ? System.Text.Encoding.Unicode : System.Text.Encoding.ASCII).GetString(bytes);
        return true;
    }

    private static bool Matches(MemoryReader memory, ulong pool, uint id, string expected) =>
        TryReadEntry(memory, pool, id, out var name) && string.Equals(name, expected, StringComparison.Ordinal);
}
