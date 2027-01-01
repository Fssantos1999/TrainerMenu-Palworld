using System.Text.Json;

namespace TrainerMenuExternal;

internal static class PackageLayout
{
    private static readonly string[] Libraries =
    [
        "PalTrainer.Core.dll", "PalTrainer.Game.dll", "PalTrainer.Features.dll",
        "PalTrainer.Modules.dll", "PalTrainer.Updates.dll"
    ];

    internal static IEnumerable<string> Bootstrap =>
        ["PalTrainer.exe", "PalTrainer.dll", "PalTrainer.deps.json", "PalTrainer.runtimeconfig.json", .. Libraries];

    internal static bool IsLibrary(string key) => Libraries.Contains(key, StringComparer.Ordinal);

    internal static void ValidateLibraries(string folder)
    {
        // A distribuição pública anterior não declarava bibliotecas separadas.
        using var stream = File.OpenRead(Path.Combine(folder, "PalTrainer.deps.json"));
        using var manifest = JsonDocument.Parse(stream);
        if (!manifest.RootElement.TryGetProperty("libraries", out var entries) || entries.ValueKind != JsonValueKind.Object)
            throw new InvalidDataException("Manifesto de dependências inválido.");

        var declared = entries.EnumerateObject()
            .Select(entry => entry.Name.Split('/')[0])
            .Where(name => name.StartsWith("PalTrainer.", StringComparison.Ordinal))
            .Select(name => name + ".dll").ToHashSet(StringComparer.Ordinal);
        var present = Libraries.Where(name => File.Exists(Path.Combine(folder, name))).ToArray();
        if (declared.Count == 0 && present.Length == 0) return;
        if (!declared.SetEquals(Libraries) || present.Length != Libraries.Length)
            throw new InvalidDataException("As bibliotecas do PalTrainer estão incompletas ou divergem do manifesto.");
    }
}
