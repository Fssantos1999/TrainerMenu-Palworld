using System.Reflection;

namespace TrainerMenuExternal;

internal static class PalSpeciesNames
{
    private static readonly Lazy<IReadOnlyDictionary<string, string>> Names = new(Load);
    internal static IEnumerable<string> WildIds => Names.Value.Keys.Where(id =>
        !id.Contains("Boss", StringComparison.OrdinalIgnoreCase) &&
        !id.StartsWith("RAID_", StringComparison.OrdinalIgnoreCase));

    public static string GetDisplayName(string codename) =>
        Names.Value.TryGetValue(codename, out var displayName) ? displayName : codename;

    public static string? SkillOwner(string key)
    {
        for (var i = key.LastIndexOf('_'); i > 0; i = key.LastIndexOf('_', i - 1))
            if (Names.Value.ContainsKey(key[..i])) return key[..i];
        return null;
    }

    private static IReadOnlyDictionary<string, string> Load()
    {
        var assembly = Assembly.GetExecutingAssembly();
        var resourceName = assembly.GetManifestResourceNames()
            .FirstOrDefault(name => name.EndsWith("PalSpeciesNames.tsv", StringComparison.Ordinal));
        if (resourceName is null)
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        using var stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
            return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        using var reader = new StreamReader(stream);
        var names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        _ = reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            var columns = line.Split('\t', 2);
            if (columns.Length == 2 && !string.IsNullOrWhiteSpace(columns[0]) &&
                !string.IsNullOrWhiteSpace(columns[1]))
                names[columns[0]] = columns[1];
        }

        return names;
    }
}
