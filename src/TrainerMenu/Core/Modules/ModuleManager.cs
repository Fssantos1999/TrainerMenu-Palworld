using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection.PortableExecutable;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace TrainerMenuExternal;

internal static class ModuleManager
{
    internal const string Shipping = "Palworld-Win64-Shipping";
    internal const string ZipName = "UE4SS-Palworld.zip";
    private const string Url = "https://github.com/Okaetsu/RE-UE4SS/releases/download/palworld-4.0.0/" + ZipName;
    private const string ArchiveHash = "442B24C696413A4309C8AB3320F3E4B783144AB326E241E021C790B94D4CE53D";
    private const string Loader = "dwmapi.dll", Engine = "ue4ss/UE4SS.dll";
    private const string Mods = "ue4ss/Mods/";
    private static readonly (string Path, string Current, string Old)[] Runtime =
    [
        (Loader, "21FAFB3E49958E2B16721D57D5C1AF3EFCAAAE6D91A430BB6124A67E80F5FB42", "0C30D47B9A6722ADA9240A7746B3D165C5220C750438A7A58D9D4A825A4FC7E7"),
        (Engine, "3843D81A8280096B0DE3C750EEBF15507E374C250DC551CBF07E7BE7ACC1E2BA", "2D76EEE05CD3DE480539F1D96DA7366BF8FE445EF6B85A5C9DDD38BD503E508E")
    ];
    private static readonly Dictionary<string,string> Previous = new()
    {
        ["TrainerSkillSync/Scripts/main.lua"] = "40C844BCBD3C7CD385C4B97B9E2B9D8DB00BC37A94B347B86E5733BCEB152B35",
        ["TrainerWildPal/Scripts/main.lua"] = "99507B2BF973033F17B205BEA1611D6C1970D4F9FF9278DBDD8C086691A2457C",
        ["TrainerWildPal/species.txt"] = "FEF3DD1383D9D024B398AF23DDE6D333803B6BBA6C89AE56B8F02AACD5D6191B"
    };
    internal static readonly string[] Names = ["TrainerSkillSync", "TrainerWorldTime", "TrainerNoClip", "TrainerWildPal", "TrainerPalbox"];
    internal sealed record Row(string Name, string State, bool Ok, bool Pending = false);
    internal sealed record Report(List<Row> Rows, string Message, bool CanApply);
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(45), MaxResponseContentBufferSize = 12_000_000 };
    private static readonly SemaphoreSlim Gate = new(1, 1);

    internal static string? Locate(string folder)
    {
        if (string.IsNullOrWhiteSpace(folder) || !Path.IsPathFullyQualified(folder) || folder.StartsWith(@"\\"))
            return null;
        foreach (string sub in new[] { "", "Pal/Binaries/Win64", "steamapps/common/Palworld/Pal/Binaries/Win64" })
        {
            var win = Path.TrimEndingDirectorySeparator(Path.GetFullPath(Path.Combine(folder, sub)));
            if (win.EndsWith(@"\Pal\Binaries\Win64", StringComparison.OrdinalIgnoreCase) &&
                File.Exists(Path.Combine(win, Shipping + ".exe"))) return win;
        }
        return null;
    }

    internal static string? Detect()
    {
        var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in new[] { @"HKEY_CURRENT_USER\Software\Valve\Steam", @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam" })
            if (Registry.GetValue(key, key.Contains("CURRENT_USER") ? "SteamPath" : "InstallPath", null) is string steam)
                roots.Add(steam);
        roots.Add(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam"));
        foreach (var drive in DriveInfo.GetDrives().Where(d => d.DriveType == DriveType.Fixed))
            foreach (var suffix in new[] { "Steam", "SteamLibrary" }) roots.Add(Path.Combine(drive.Name, suffix));
        foreach (string path in roots.ToArray())
        {
            try
            {
                var file = Path.Combine(path, "steamapps/libraryfolders.vdf");
                if (!File.Exists(file)) continue;
                foreach (var line in File.ReadLines(file))
                {
                    var parts = line.Split('"');
                    if (parts.Length >= 5 && parts[1] == "path") roots.Add(parts[3].Replace(@"\\", @"\"));
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return roots.Select(Locate).FirstOrDefault(d => d != null);
    }

    private static bool Playing()
    {
        var processes = Process.GetProcessesByName(Shipping);
        foreach (var p in processes) p.Dispose();
        return processes.Length != 0;
    }

    private static void RequireClosed()
    {
        if (Playing()) throw new IOException("Feche o Palworld antes de instalar ou atualizar.");
    }

    internal static async Task<Report> Run(string root, bool apply)
    {
        await Gate.WaitAsync().ConfigureAwait(false);
        try
        {
            var path = Locate(root) ?? throw new IOException("Selecione a pasta do Palworld da Steam.");
            var files = new ModuleFiles(path);
            using var stream = File.Open(files.Resolve(Shipping + ".exe"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var pe = new PEReader(stream);
            if (pe.PEHeaders.CoffHeader.TimeDateStamp != 0x6B20E3DB || pe.PEHeaders.PEHeader?.SizeOfImage != 0x9C95000)
                throw new IOException("Build não reconhecida. Instalação disponível para Steam 27405241.");
            if (apply) RequireClosed();
            using var mutex = apply ? new FileStream(files.Resolve(".PalTrainer.lock"), FileMode.CreateNew,
                FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose) : null;
            return await Inspect(files, apply, Playing(), RequireClosed).ConfigureAwait(false);
        }
        finally { Gate.Release(); }
    }

    internal static async Task<Report> Inspect(ModuleFiles files, bool apply, bool running, Action ensureClosed)
    {
        var rows = new List<Row>();
        var replace = new Dictionary<string, byte[]?>();
        bool conflict = false;
        foreach (var (path, current, old) in Runtime)
        {
            var bytes = files.Read(path);
            var hash = bytes == null ? null : ModuleFiles.Hash(bytes);
            if (hash == current) continue;
            if (hash != null && hash != old) conflict = true;
            replace[path] = bytes;
        }
        if (replace.Count != 0 && (File.Exists(files.Resolve("UE4SS.dll")) || File.Exists(files.Resolve("xinput1_3.dll"))))
            conflict = true;
        bool runtime = replace.Count > 0 || !File.Exists(files.Resolve("ue4ss/UE4SS-settings.ini")) ||
            !File.Exists(files.Resolve(Mods + "mods.txt"));
        rows.Add(new("UE4SS · Palworld 4.0.0", conflict ? "Outra instalação · preservada" :
            !runtime ? "Versão conferida" : replace.Count == 2 && replace.Values.All(v => v == null) ? "Ausente" :
            "Atualizar ou reparar", !runtime && !conflict, runtime && !conflict));

        string config = Encoding.UTF8.GetString(files.Read(Mods + "mods.txt") ?? []);
        string log = ReadLog(files.Resolve("ue4ss/UE4SS.log"));
        foreach (string name in Names)
        {
            var settings = Regex.Match(config, @"(?im)^\s*" + name + @"\s*:\s*([01])\b");
            bool exists = Directory.Exists(files.Resolve(Mods + name));
            bool marker = File.Exists(files.Resolve(Mods + name + "/enabled.txt"));
            if (settings.Groups[1].Value == "0" || (exists && !marker && !settings.Success))
            {
                rows.Add(new(name, "Desativado · preservado", false));
                continue;
            }
            string[] entries = name == "TrainerWildPal" ? ["Scripts/main.lua", "species.txt", "advanced.tsv"] : ["Scripts/main.lua"];
            var pending = new List<(string Path, byte[] Data, byte[]? Before)>();
            bool custom = false;
            foreach (var entry in entries)
            {
                string key = name + "/" + entry;
                using var source = typeof(ModuleManager).Assembly.GetManifestResourceStream("Modules/" + key)
                    ?? throw new InvalidDataException($"Arquivo interno ausente: {key}");
                using var data = new MemoryStream();
                source.CopyTo(data);
                var expected = data.ToArray();
                var current = files.Read(Mods + key);
                if (current != null)
                {
                    string hash = TextHash(current);
                    if (hash == TextHash(expected)) continue;
                    if (hash != Previous.GetValueOrDefault(key)) custom = true;
                }
                pending.Add((Mods + key, expected, current));
            }
            if (custom) { rows.Add(new(name, "Modificado · preservado", false)); continue; }
            if (!exists && !marker) pending.Add((Mods + name + "/enabled.txt", [], null));
            foreach (var item in pending) files.Plan(item.Path, item.Data, item.Before);
            bool ready = Regex.IsMatch(log, @"\[" + name + @"\] (v\d+ )?ready\b");
            rows.Add(new(name, !exists ? "Ausente" : pending.Count > 0 ? "Atualizar ou reparar" :
                ready ? "Íntegro · ready no log" : "Íntegro · sem registro", pending.Count == 0, pending.Count > 0));
        }
        bool needed = runtime || files.Count > 0;
        if (!apply || conflict || running || !needed)
            return new(rows, conflict ? "UE4SS desconhecido ou duplicado. Instalação bloqueada para preservar os arquivos." :
                running ? "Jogo aberto. Somente leitura até fechar o Palworld." :
                needed ? "Feche o jogo e aplique as pendências. Arquivos personalizados serão preservados." :
                rows.All(r => r.Ok) ? "Arquivos conferidos. O log se refere à última execução do jogo." :
                "Sem atualizações aplicáveis. Confira os módulos preservados.", needed && !running && !conflict);

        if (runtime) await PlanRuntime(files, replace).ConfigureAwait(false);
        foreach (var (path, current, _) in Runtime)
            if (!replace.ContainsKey(path) && (files.Read(path) is not { } data || ModuleFiles.Hash(data) != current))
                throw new IOException("UE4SS alterado durante a verificação. Verifique novamente.");
        var backup = files.Commit(ensureClosed);
        var after = await Inspect(new ModuleFiles(Path.GetDirectoryName(files.Resolve(Loader))!), false, false, ensureClosed).ConfigureAwait(false);
        return after with { Message = $"{files.Count} arquivo(s) aplicado(s). Inicie o jogo para carregar." +
            (backup == null ? "" : $" Backup em {backup}") };
    }

    private static string TextHash(byte[] data) =>
        ModuleFiles.Hash(Encoding.UTF8.GetBytes(Encoding.UTF8.GetString(data).Replace("\r\n", "\n")));

    private static string ReadLog(string path)
    {
        try
        {
            using var input = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            input.Position = Math.Max(0, input.Length - 2_000_000);
            using var reader = new StreamReader(input);
            return reader.ReadToEnd();
        }
        catch (IOException) { return ""; }
        catch (UnauthorizedAccessException) { return ""; }
    }

    private static async Task PlanRuntime(ModuleFiles files, Dictionary<string, byte[]?> replace)
    {
        byte[]? zip = null;
        foreach (string path in new[] { files.Resolve(ZipName), Path.Combine(AppContext.BaseDirectory, ZipName),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", ZipName) })
        {
            if (!File.Exists(path) || new FileInfo(path).Length != 8_530_872) continue;
            var data = File.ReadAllBytes(path);
            if (ModuleFiles.Hash(data) == ArchiveHash) { zip = data; break; }
        }
        zip ??= await Client.GetByteArrayAsync(Url).ConfigureAwait(false);
        if (ModuleFiles.Hash(zip) != ArchiveHash) throw new InvalidDataException("SHA-256 do UE4SS divergente. Instalação cancelada.");
        using var archive = new ZipArchive(new MemoryStream(zip));
        foreach (var entry in archive.Entries.OrderBy(e => e.FullName == Loader))
        {
            string key = entry.FullName;
            if (key.EndsWith('/')) continue;
            if (key != Loader && !key.StartsWith("ue4ss/", StringComparison.Ordinal)) throw new InvalidDataException(key);
            if (!replace.TryGetValue(key, out var before) &&
                (key is Loader or Engine || File.Exists(files.Resolve(key)))) continue;
            using var input = entry.Open();
            using var data = new MemoryStream();
            input.CopyTo(data);
            files.Plan(key, data.ToArray(), before);
        }
    }
}
