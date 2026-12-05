using System.Numerics;
using System.Text.Json;

namespace TrainerMenuExternal;

internal sealed record MinimapPoi(string Id, string Name, string LayerId, Vector3 Position, string? Notes);

internal static class MinimapPoiCatalog
{
    private static readonly Lazy<Task<ILookup<string, MinimapPoi>>> Points = new(() =>
        Task.Run(() => LoadCore().ToLookup(point => point.LayerId, StringComparer.OrdinalIgnoreCase)));

    public static Task<ILookup<string, MinimapPoi>> LoadAsync() => Points.Value;

    public static string Status { get; private set; } = "";

    public static int OutsideMapBounds { get; private set; }

    private static MinimapPoi[] LoadCore()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "MapData", "pois.json");
        if (!File.Exists(path))
        {
            Status = "Base de pontos do mapa ausente.";
            return [];
        }

        try
        {
            using var stream = File.OpenRead(path);
            using var document = JsonDocument.Parse(stream);
            var points = new List<MinimapPoi>();
            var outsideBounds = 0;
            foreach (var item in document.RootElement.EnumerateArray())
            {
                if (!TryGetString(item, "id", out var id) ||
                    !TryGetString(item, "name", out var name) ||
                    !TryGetString(item, "layerId", out var layerId) ||
                    !TryGetString(item, "mapId", out var mapId) ||
                    !string.Equals(mapId, "palpagos", StringComparison.OrdinalIgnoreCase) ||
                    !TryGetFloat(item, "x", out var x) || !TryGetFloat(item, "y", out var y) ||
                    !TryGetFloat(item, "z", out var z))
                    continue;

                var position = new Vector3(x, y, z);
                if (!MinimapSurface.IsValidPosition(position))
                {
                    outsideBounds++;
                    continue;
                }
                var notes = TryGetString(item, "notes", out var noteText) ? noteText : null;
                // The catalog's "soralite" layer contains NightStone spawners.
                if (layerId == "soralite" && id.Contains("NightStone", StringComparison.OrdinalIgnoreCase))
                    name = "Areia estelar (Nightstar Sand)";
                else if (layerId == "ore" && id.Contains("RockCopper", StringComparison.OrdinalIgnoreCase))
                    name = "Minério de cobre";
                points.Add(new MinimapPoi(id, name, layerId, position, notes));
            }

            OutsideMapBounds = outsideBounds;
            Status = $"{points.Count:N0} pontos na área do mapa · {outsideBounds:N0} fora dos limites atuais, ocultos.";
            return points.ToArray();
        }
        catch (Exception ex)
        {
            Status = $"Falha ao ler pontos do mapa: {ex.Message}";
            return [];
        }
    }

    private static bool TryGetString(JsonElement item, string name, out string value)
    {
        value = "";
        if (!item.TryGetProperty(name, out var property) || property.ValueKind != JsonValueKind.String) return false;
        value = property.GetString() ?? "";
        return value.Length > 0;
    }

    private static bool TryGetFloat(JsonElement item, string name, out float value)
    {
        value = 0;
        return item.TryGetProperty(name, out var property) && property.ValueKind == JsonValueKind.Number &&
            property.TryGetSingle(out value) && float.IsFinite(value);
    }
}
