namespace TrainerMenuExternal;

internal sealed record PalItem(string Id, string Name, string Category);

internal static class PalItemCatalog
{
    public static IReadOnlyList<PalItem> Items { get; } = Load();

    public static string CategoryLabel(string category) => category switch
    {
        "accessory" => "Acessório",
        "ammo" => "Munição",
        "armor" => "Armadura",
        "blueprint" => "Projeto",
        "consumable" => "Consumível",
        "enhancement" => "Aprimoramento",
        "food" => "Comida",
        "glider" => "Planador",
        "ingredient" => "Ingrediente",
        "key" => "Chave",
        "material" => "Material",
        "pal_egg" => "Ovo de Pal",
        "pal_gear" => "Equipamento de Pal",
        "skill_fruit" => "Fruta de habilidade",
        "sphere" => "Esfera",
        "sphere_module" => "Módulo de esfera",
        "structure" => "Estrutura",
        "weapon" => "Arma",
        _ => category
    };

    private static IReadOnlyList<PalItem> Load()
    {
        using var stream = typeof(PalItemCatalog).Assembly.GetManifestResourceStream("TrainerMenuExternal.PalItemCatalog.tsv")
            ?? throw new InvalidOperationException("O catálogo de itens não foi incorporado ao trainer.");
        using var reader = new StreamReader(stream);
        var items = new List<PalItem>();
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        _ = reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            var fields = line.Split('\t');
            if (fields.Length != 3 || fields[0].Length is < 1 or > 128 ||
                fields[1].Length is < 1 or > 160 || !fields[0].All(ch => char.IsAsciiLetterOrDigit(ch) || ch == '_') ||
                !ids.Add(fields[0]))
                continue;

            items.Add(new PalItem(fields[0], fields[1], fields[2]));
        }

        return items.OrderBy(item => item.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}
