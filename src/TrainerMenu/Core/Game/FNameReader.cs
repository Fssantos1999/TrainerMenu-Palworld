using System.Globalization;
using System.Reflection;
using System.Text;

namespace TrainerMenuExternal;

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
