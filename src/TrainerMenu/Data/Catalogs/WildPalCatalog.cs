using System.Globalization;

namespace TrainerMenuExternal;

internal sealed record WildSpecies(string Id, string Name, string Number, string Elements, string Kind, bool Legendary)
{
    internal bool Available => Kind is "Pal" or "Evento";
    internal bool Variant => Number.EndsWith('B');
    internal string Category => Kind switch
    {
        "Pal" when Legendary => "Lendário",
        "Pal" when Variant => "Variante",
        "Pal" => "Normal",
        "Bloqueado" => "Indisponível",
        "Especial" => "Encontro especial",
        _ => Kind
    };

    public override string ToString()
    {
        var number = Number.Length == 0 ? "" : $"#{Number}  ";
        var label = Kind == "Bloqueado" && Name == Id ? $"Sem nome · {Id}" : Name;
        return number + label + (Available || Kind == "Bloqueado" ? "" : $" · {Category}");
    }

    internal bool Matches(string search, string element, string category)
    {
        var include = category switch
        {
            "Disponíveis" => Available,
            "Normais" => Kind == "Pal" && !Variant && !Legendary,
            "Variantes" => Kind == "Pal" && Variant,
            "Lendários" => Legendary,
            "Eventos" => Kind == "Evento",
            "Chefes" => Kind is "Alfa" or "Torre" or "Raid" or "Especial",
            "Indisponíveis" => Kind == "Bloqueado",
            _ => false
        };
        if (!include || (element != "Elementos" && !Elements.Split('/').Contains(element))) return false;
        if (search.Length == 0) return true;
        var digits = search.AsSpan().TrimStart('#');
        if (digits.Length > 0 && char.IsAsciiDigit(digits[0]))
        {
            var suffix = char.IsAsciiLetter(digits[^1]) ? char.ToUpperInvariant(digits[^1]) : '\0';
            if (suffix != '\0') digits = digits[..^1];
            return int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var n) &&
                Number.Length >= 3 && int.TryParse(Number.AsSpan(0, 3), NumberStyles.None, CultureInfo.InvariantCulture, out var dex) && dex == n &&
                (suffix == '\0' || Number.EndsWith(suffix));
        }
        const CompareOptions flags = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
        var compare = CultureInfo.InvariantCulture.CompareInfo;
        return compare.IndexOf(Name, search, flags) >= 0 || compare.IndexOf(Elements, search, flags) >= 0 ||
            Id.Contains(search, StringComparison.OrdinalIgnoreCase);
    }
}

internal static class WildPalCatalog
{
    internal static readonly WildSpecies[] All = Load();
    internal static readonly IReadOnlyDictionary<string, WildSpecies> Allowed =
        All.Where(p => p.Available).ToDictionary(p => p.Id, StringComparer.Ordinal);

    private static WildSpecies[] Load()
    {
        using var stream = typeof(WildPalCatalog).Assembly.GetManifestResourceStream("TrainerMenuExternal.WildPalCatalog.tsv");
        if (stream == null) return [];
        using var reader = new StreamReader(stream);
        reader.ReadLine();
        var rows = new List<WildSpecies>();
        while (reader.ReadLine() is { } line)
        {
            if (line.Split('\t') is not [var id, var name, var number, var elements, var kind, var legendary]) continue;
            rows.Add(new(id, name, number, elements, kind, legendary == "1"));
        }
        return rows.OrderBy(p => p.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(p => p.Kind).ToArray();
    }
}
