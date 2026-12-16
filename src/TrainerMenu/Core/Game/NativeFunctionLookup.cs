namespace TrainerMenuExternal;

internal static class NativeFunctionLookup
{
    internal readonly record struct Signature(uint Owner, uint Name, ushort ParameterSize);

    internal static bool TryFind(MemoryReader memory, uint functionClass,
        IReadOnlyList<Signature> signatures, out ulong[] functions)
    {
        functions = new ulong[signatures.Count];
        if (!GameObjectRegistry.TryGetRegistry(memory, out var chunkList, out var count, out _))
            return false;

        const int chunkSize = GameObjectRegistry.SlotsPerChunk;
        const int slotSize = GameObjectRegistry.SlotSize;
        var header = new byte[0x28];
        for (var first = 0; first < count; first += chunkSize)
        {
            var entries = new byte[Math.Min(chunkSize, count - first) * slotSize];
            if (!memory.TryRead(chunkList + (ulong)(first / chunkSize) * 8, out ulong chunk) ||
                !Addressing.IsPlausible(chunk) || !memory.TryReadBlock(chunk, entries))
                return false;

            for (var offset = 0; offset < entries.Length; offset += slotSize)
            {
                var address = BitConverter.ToUInt64(entries, offset);
                if (!Addressing.IsPlausible(address) || !memory.TryReadBlock(address, header) ||
                    BitConverter.ToInt32(header, 0x0C) != first + offset / slotSize)
                    continue;

                var name = BitConverter.ToUInt32(header, 0x18);
                for (var index = 0; index < signatures.Count; index++)
                {
                    var signature = signatures[index];
                    if (name != signature.Name ||
                        !HasName(memory, BitConverter.ToUInt64(header, 0x10), functionClass) ||
                        !HasName(memory, BitConverter.ToUInt64(header, 0x20), signature.Owner))
                        continue;

                    // UFunction::ParmsSize from the UE4SS runtime layout for build 27199634.
                    if (functions[index] != 0 ||
                        !memory.TryRead(address + 0xB6, out ushort size) || size != signature.ParameterSize)
                        return false;
                    functions[index] = address;
                }
            }
        }
        return Array.TrueForAll(functions, address => address != 0);
    }

    private static bool HasName(MemoryReader memory, ulong address, uint expected) =>
        Addressing.IsPlausible(address) && memory.TryRead(address + 0x18, out uint name) && name == expected;
}
