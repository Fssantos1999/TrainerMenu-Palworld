namespace TrainerMenuExternal;

internal sealed record WorldTreeStop(string Name, FastTravelDestination Destination)
{
    // ftId da camada fast_travel do mapa worldtree em Assets/MapData/pois.json.
    private static readonly (string Id, string Name)[] Stops =
    [
        ("WorldTree_A", "Setor A"),
        ("WorldTree_B", "Setor B"),
        ("WorldTree_C_1", "Setor C1"),
        ("WorldTree_C_2", "Setor C2"),
        ("WorldTree_D", "Setor D"),
        ("WorldTree_E", "Setor E"),
        ("WorldTree_I", "Setor I"),
        ("WorldTree_L", "Setor L"),
        ("WorldTree_M", "Setor M"),
        ("WorldTree_N", "Setor N"),
        ("WorldTree_lab", "Laboratório"),
        ("WorldTree_MiddleBoss_1", "Chefe 1"),
        ("WorldTree_MiddleBoss_2", "Chefe 2"),
        ("WorldTree_MiddleBoss_3", "Chefe 3"),
        ("WorldTree_LastBoss", "Chefe final")
    ];

    internal static List<WorldTreeStop> Filter(IEnumerable<FastTravelDestination> destinations)
    {
        var found = new Dictionary<string, FastTravelDestination>(StringComparer.OrdinalIgnoreCase);
        foreach (var point in destinations)
        {
            if (!point.Id.StartsWith("WorldTree_", StringComparison.OrdinalIgnoreCase) || point.NameNumber < 0) continue;
            // FName guarda o sufixo numérico acrescido de um. Zero indica ausência de sufixo.
            string id = point.NameNumber == 0 ? point.Id : FormattableString.Invariant($"{point.Id}_{point.NameNumber - 1}");
            found.TryAdd(id, point);
        }
        var result = new List<WorldTreeStop>();
        foreach (var stop in Stops)
            if (found.TryGetValue(stop.Id, out var destination))
                result.Add(new(stop.Name, destination));
        return result;
    }

    public override string ToString() => Name;
}
