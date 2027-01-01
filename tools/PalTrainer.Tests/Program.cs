using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;

namespace TrainerMenuExternal;

internal static class OfflineChecks
{
    private static async Task Main(string[] args)
    {
        if (args is ["--package", var zip, var version])
            VerifyPackage(zip, Version.Parse(version));
        else if (args.Length == 0) await Run();
        else throw new ArgumentException("Use --package <zip> <versão> ou execute sem argumentos.");
    }

    internal static async Task Run()
    {
        CheckBoundaries();
        CheckPackaging();
        PlayerSatietySmoke.Run();
        WeightSmoke.Run();
        ModuleSmoke.Run();
        await UpdatesSmoke.Run();
    }

    private static void CheckBoundaries()
    {
        static void Check(Type type, string name, params string[] allowed)
        {
            var assembly = type.Assembly;
            if (assembly.GetName().Name != "PalTrainer." + name)
                throw new Exception($"Assembly inesperado para {type.Name}.");
            foreach (var reference in assembly.GetReferencedAssemblies())
            {
                string dependency = reference.Name!;
                if (dependency.StartsWith("System.Windows.Forms") || dependency == "PalTrainer" ||
                    (dependency.StartsWith("PalTrainer.") && !allowed.Contains(dependency)))
                    throw new Exception($"{name} depende de {dependency}.");
            }
        }

        Check(typeof(WildPalCatalog), "Core");
        Check(typeof(FNameReader), "Game");
        Check(typeof(TrainerSession), "Features", "PalTrainer.Game", "PalTrainer.Core");
        Check(typeof(ModuleManager), "Modules");
        Check(typeof(GitHubUpdates), "Updates");
        if (PalItemCatalog.Items.Count == 0 || WildPalCatalog.Allowed.Count == 0 ||
            PalSpeciesNames.GetDisplayName("BadCatgirl") != "Nyafia" ||
            PalPassive.CatalogIds.Length == 0 || PalWazaCatalog.GetCatalog().Count == 0 ||
            !typeof(FNameReader).Assembly.GetManifestResourceNames().Contains("TrainerMenuExternal.PalNameIndexFallback.tsv") ||
            typeof(ModuleManager).Assembly.GetManifestResourceNames().Count(k => k.StartsWith("Modules/")) != 7)
            throw new Exception("Recursos incorporados ausentes.");
        if (!WorldMapBounds.IsValidPosition(new Vector3(100, 100, 0)) ||
            WorldMapBounds.IsValidPosition(Vector3.Zero) || WorldMapBounds.IsValidPosition(new Vector3(float.NaN)) ||
            WorldMapBounds.IsValidPosition(new Vector3(WorldMapBounds.WorldMaxX + 1, 0, 0)))
            throw new Exception("Limites do mapa divergentes.");
        Console.WriteLine("Dependências, catálogos, recursos e limites do mapa OK");
    }

    private static void CheckPackaging()
    {
        var root = Directory.CreateTempSubdirectory("PalTrainer-layout-");
        try
        {
            string folder = root.FullName;
            var manifest = Path.Combine(folder, "PalTrainer.deps.json");
            void Reject()
            {
                try { PackageLayout.ValidateLibraries(folder); }
                catch (InvalidDataException) { return; }
                throw new Exception("Pacote incompleto aceito.");
            }
            File.WriteAllText(manifest, """{"libraries":{"PalTrainer/1.6.2":{}}}""");
            PackageLayout.ValidateLibraries(folder);
            var libraries = PackageLayout.Bootstrap.Where(PackageLayout.IsLibrary).ToArray();
            if (libraries.Length != 5 || PackageLayout.IsLibrary("PalTrainer.Unknown.dll"))
                throw new Exception("Lista de bibliotecas inválida.");
            var declarations = libraries.ToDictionary(file => Path.GetFileNameWithoutExtension(file) + "/1.6.2", _ => new { });
            File.WriteAllText(manifest, JsonSerializer.Serialize(new { libraries = declarations }));
            Reject();
            foreach (var file in libraries) File.WriteAllText(Path.Combine(folder, file), "fixture");
            PackageLayout.ValidateLibraries(folder);
            foreach (var file in libraries)
            {
                var path = Path.Combine(folder, file);
                File.Delete(path);
                Reject();
                File.WriteAllText(path, "fixture");
            }
            Console.WriteLine("Pacotes anterior, modular e incompletos OK");
        }
        finally { root.Delete(true); }
    }

    private static void VerifyPackage(string path, Version version)
    {
        var root = Directory.CreateTempSubdirectory("PalTrainer-package-");
        try
        {
            var copy = Path.Combine(root.FullName, "test.zip");
            File.Copy(path, copy);
            using var stream = File.OpenRead(copy);
            var release = new ReleaseInfo(version, "", stream.Length, Convert.ToHexStringLower(SHA256.HashData(stream)), "");
            string staged = GitHubUpdates.Prepare(release, copy, default);
            foreach (var key in PackageLayout.Bootstrap)
            {
                string file = Path.Combine(staged, key);
                if (!File.Exists(file)) throw new Exception($"Arquivo ausente: {key}");
                if (!PackageLayout.IsLibrary(key)) continue;
                var info = System.Diagnostics.FileVersionInfo.GetVersionInfo(file);
                if (new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart) != version)
                    throw new Exception($"Versão divergente: {key}");
            }
            var modules = typeof(ModuleManager).Assembly;
            foreach (string name in modules.GetManifestResourceNames().Where(n => n.StartsWith("Modules/")))
            {
                var relative = name["Modules/".Length..];
                string folder = Path.Combine(staged, "ue4ss", "Mods");
                using var source = modules.GetManifestResourceStream(name)!;
                using var packaged = File.OpenRead(Path.Combine(folder, relative));
                if (!SHA256.HashData(source).SequenceEqual(SHA256.HashData(packaged)) ||
                    !File.Exists(Path.Combine(folder, relative.Split('/')[0], "enabled.txt")))
                    throw new Exception($"Módulo ausente ou divergente: {relative}");
            }
            Console.WriteLine($"Pacote {version} validado pelo atualizador. Versões e módulos conferidos.");
        }
        finally { root.Delete(true); }
    }
}
