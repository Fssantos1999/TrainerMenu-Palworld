using System.Text.Json;

namespace TrainerMenuExternal;

internal sealed record WildOptions(int Gender = 0, bool Lucky = false, bool Alpha = false, int Stars = -1,
    int Hp = -1, int Melee = -1, int Shot = -1, int Defense = -1, int Count = 1)
{
    public string[] Passives { get; init; } = [];
    public ushort[] Attacks { get; init; } = [];
    internal bool Custom => Gender != 0 || Lucky || Alpha || Stars >= 0 || Hp >= 0 || Melee >= 0 ||
        Shot >= 0 || Defense >= 0 || Count > 1 || Passives.Length != 0 || Attacks.Length != 0;

    internal static bool Compatible(ushort skill, string id) =>
        skill != 1 && PalWazaCatalog.CanEquip(skill) && !PalWazaCatalog.NeedsReview(skill, id);

    internal bool Valid(string id) =>
        WildPalCatalog.Allowed.TryGetValue(id, out var pal) &&
        Gender is >= 0 and <= 2 && Stars is >= -1 and <= 4 && Count is >= 1 and <= 3 &&
        Hp is >= -1 and <= 100 && Melee is >= -1 and <= 100 && Shot is >= -1 and <= 100 && Defense is >= -1 and <= 100 &&
        Passives is { Length: <= 4 } && Passives.All(p => PalPassive.CatalogIds.Contains(p)) &&
        Passives.Distinct().Count() == Passives.Length &&
        Attacks is { Length: <= 3 } && Attacks.All(a => Compatible(a, id)) && Attacks.Distinct().Count() == Attacks.Length &&
        (!Alpha || (!Lucky && Count == 1 && WildPalCatalog.All.Any(p => p.Kind == "Alfa" &&
            p.Id.Equals("BOSS_" + id, StringComparison.OrdinalIgnoreCase)))) &&
        (pal.Kind == "Pal" || !Custom);

    internal string Encode(int index)
    {
        var traits = Passives.Length == 0 ? "-" : string.Join(',', Passives);
        var skills = Attacks.Length == 0 ? "-" : string.Join(',', Attacks);
        return FormattableString.Invariant($"{Gender} {(Lucky ? 1 : 0)} {(Alpha ? 1 : 0)} {Stars} {Hp} {Melee} {Shot} {Defense} {index} {traits} {skills}");
    }

    internal string Summary => string.Join(" · ", new[]
    {
        Alpha ? "Alpha" : Lucky ? "Lucky" : null, Gender == 1 ? "Macho" : Gender == 2 ? "Fêmea" : null,
        Stars >= 0 ? $"{Stars} ★" : null, Hp + Melee + Shot + Defense > -4 ? "IVs" : null,
        Passives.Length > 0 ? $"{Passives.Length} pass." : null, Attacks.Length > 0 ? $"{Attacks.Length} golpes" : null,
        Count > 1 ? $"×{Count}" : null
    }.Where(s => s != null));
}

internal sealed record WildPreset(string Name, string Id, int Level, WildOptions Options)
{
    internal bool Valid => !string.IsNullOrWhiteSpace(Name) && Name.Length <= 80 &&
        Level is >= 1 and <= PalAttributeEditor.MaximumPalLevel && Options != null && Options.Valid(Id ?? "");
    public override string ToString() => $"{Name}  ·  {WildPalCatalog.Allowed[Id].Name}  ·  Nv. {Level}";
}

internal sealed class WildLibrary
{
    public HashSet<string> Favorites { get; set; } = [];
    public List<WildPreset> Templates { get; set; } = [];
    public List<WildPreset> History { get; set; } = [];
    internal bool ReadFailed { get; private set; }
    internal static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TrainerMenu", "WildPals.json");

    internal static WildLibrary Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new();
            var data = JsonSerializer.Deserialize<WildLibrary>(File.ReadAllText(path));
            if (data?.Favorites == null || data.History == null || data.Templates == null) return new() { ReadFailed = true };
            data.Favorites.RemoveWhere(id => id == null || !WildPalCatalog.Allowed.ContainsKey(id));
            data.Templates.RemoveAll(p => p == null || !p.Valid);
            data.History = data.History.Where(p => p != null && p.Valid).Take(30).ToList();
            return data;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return new() { ReadFailed = true };
        }
    }

    internal bool Save(string path)
    {
        if (ReadFailed) return false;
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(this));
            File.Move(temp, path, true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            try { File.Delete(temp); }
            catch (Exception cleanup) when (cleanup is IOException or UnauthorizedAccessException) { }
            return false;
        }
    }
}
