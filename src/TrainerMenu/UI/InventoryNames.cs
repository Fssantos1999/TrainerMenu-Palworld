using System.Globalization;

namespace TrainerMenuExternal;

internal static class InventoryNames
{
    private static readonly CultureInfo Portuguese = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly Dictionary<string, string> Names = Load();
    public static readonly StringComparer SortOrder = StringComparer.Create(Portuguese, true);

    public static string Display(PalItem item) => Names.GetValueOrDefault(item.Id, item.Name);

    public static bool Matches(PalItem item, string query) =>
        query.Length == 0 ||
        Portuguese.CompareInfo.IndexOf(Display(item), query, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0 ||
        item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
        item.Id.Contains(query, StringComparison.OrdinalIgnoreCase);

    private static Dictionary<string, string> Load()
    {
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        using var stream = typeof(InventoryNames).Assembly.GetManifestResourceStream("TrainerMenuExternal.PalItemNames.pt-BR.tsv");
        if (stream is null) return names;
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            var fields = line.Split('\t');
            if (fields.Length == 2 && !string.IsNullOrWhiteSpace(fields[1]))
                names.TryAdd(fields[0], fields[1]);
        }
        return names;
    }
}
