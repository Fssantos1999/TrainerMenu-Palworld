using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace TrainerMenuExternal;

internal sealed record ReleaseInfo(Version Version, string Notes, long Size, string Digest, string ManifestDigest)
{
    internal string FileName => $"PalTrainer-{Version}.zip";
    internal string Page => $"{GitHubUpdates.Repository}/releases/tag/v{Version}";
    internal string Source => $"{GitHubUpdates.Repository}/tree/v{Version}";
    internal string Download => $"{GitHubUpdates.Repository}/releases/download/v{Version}/";
}

internal sealed partial class GitHubUpdates
{
    internal const string Project = "Fssantos1999/TrainerMenu-Palworld";
    internal const string Repository = "https://github.com/" + Project;
    private const string Latest = "https://api.github.com/repos/" + Project + "/releases/latest";
    private static readonly HttpClient Shared = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
    {
        Timeout = TimeSpan.FromSeconds(25)
    };
    private readonly HttpClient client;
    internal GitHubUpdates(HttpClient? transport = null)
    {
        client = transport ?? Shared;
        if (transport == null) ReadCooldown();
    }

    internal static ReleaseInfo Parse(byte[] json)
    {
        using var document = JsonDocument.Parse(json);
        var root = document.RootElement;
        var tag = root.GetProperty("tag_name").GetString() ?? "";
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean() ||
            !tag.StartsWith('v') || !Version.TryParse(tag[1..], out var version) || version.Build < 0 ||
            version.Revision >= 0 || tag != "v" + version ||
            root.GetProperty("html_url").GetString() != $"{Repository}/releases/tag/{tag}")
            throw new InvalidDataException("Release inválida ou fora do canal estável.");

        (string Hash, long Size) Asset(string name, long limit)
        {
            var matches = root.GetProperty("assets").EnumerateArray()
                .Where(a => a.GetProperty("name").GetString() == name).ToList();
            if (matches.Count != 1) throw new InvalidDataException($"Anexo ausente ou duplicado: {name}");
            var asset = matches[0];
            var size = asset.GetProperty("size").GetInt64();
            var digest = asset.GetProperty("digest").GetString() ?? "";
            if (size <= 0 || size > limit || asset.GetProperty("state").GetString() != "uploaded" ||
                asset.GetProperty("browser_download_url").GetString() != $"{Repository}/releases/download/{tag}/{name}" ||
                !Regex.IsMatch(digest, @"\Asha256:[a-fA-F0-9]{64}\z"))
                throw new InvalidDataException($"Origem, tamanho ou SHA-256 inválido: {name}");
            return (digest[7..].ToLowerInvariant(), size);
        }
        var package = Asset($"PalTrainer-{version}.zip", 256L * 1024 * 1024);
        var manifest = Asset("SHA256SUMS.txt", 65536);
        string notes = root.GetProperty("body").GetString() ?? "";
        return new(version, notes.ReplaceLineEndings(), package.Size, package.Hash, manifest.Hash);
    }

    private async Task Fetch(string url, Stream output, long limit, IProgress<int>? progress, CancellationToken token)
    {
        var uri = new Uri(url);
        for (int redirects = 0; redirects < 4; redirects++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.UserAgent.ParseAdd("PalTrainer-Updates/1.0");
            if (url == Latest) request.Headers.Accept.ParseAdd("application/vnd.github+json");
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            if (url == Latest) CheckQuota(response);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                if (!url.StartsWith(Repository + "/releases/download/", StringComparison.Ordinal) ||
                    response.Headers.Location is not { IsAbsoluteUri: true } next ||
                    next.Scheme != "https" || !next.IsDefaultPort || next.UserInfo.Length != 0 ||
                    next.Host is not ("release-assets.githubusercontent.com" or "objects.githubusercontent.com"))
                    throw new InvalidDataException("Redirecionamento externo bloqueado.");
                uri = next;
                continue;
            }
            if ((int)response.StatusCode != 200)
                throw new HttpRequestException($"GitHub retornou HTTP {(int)response.StatusCode}. Tente mais tarde.");
            bool needSize = limit == 0;
            if (needSize)
            {
                // A página de releases informa só o tamanho arredondado.
                limit = response.Content.Headers.ContentLength ?? 0;
                if (limit is <= 0 or > 268435456) throw new InvalidDataException("Tamanho do ZIP indisponível ou inválido.");
            }
            if (response.Content.Headers.ContentLength > limit) throw new InvalidDataException("Resposta maior que o limite.");
            await using var input = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            byte[] buffer = new byte[81920];
            long total = 0;
            int read, previous = -1;
            while ((read = await input.ReadAsync(buffer, token).ConfigureAwait(false)) != 0)
            {
                total += read;
                if (total > limit) throw new InvalidDataException("Download excedeu o tamanho esperado.");
                await output.WriteAsync(buffer.AsMemory(0, read), token).ConfigureAwait(false);
                int percent = (int)(100 * total / limit);
                if (percent != previous) progress?.Report(previous = percent);
            }
            if (needSize && total != limit) throw new InvalidDataException("Download incompleto.");
            return;
        }
        throw new InvalidDataException("Redirecionamentos em excesso.");
    }

    internal async Task<ReleaseInfo> Check(CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (_cached != null && Environment.TickCount64 - _checkedAt < 120_000 &&
            (!UsingPage || RetryAt > DateTimeOffset.UtcNow)) return _cached;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(30));
        ReleaseInfo result;
        UsingPage = false;
        if (RetryAt <= DateTimeOffset.UtcNow)
        {
            try
            {
                using var data = new MemoryStream();
                await Fetch(Latest, data, 1_048_576, null, timeout.Token).ConfigureAwait(false);
                result = Parse(data.ToArray());
            }
            catch (QuotaException) { result = await CheckPage(timeout.Token).ConfigureAwait(false); }
        }
        else result = await CheckPage(timeout.Token).ConfigureAwait(false);
        _checkedAt = Environment.TickCount64;
        return _cached = result;
    }

    internal async Task<string> Download(ReleaseInfo release, string folder, IProgress<int>? progress, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(5));
        token = timeout.Token;
        var path = Path.Combine(folder, release.FileName);
        if (File.Exists(path)) throw new IOException("Esse ZIP já existe. Escolha outra pasta.");
        using var sums = new MemoryStream();
        await Fetch(release.Download + "SHA256SUMS.txt", sums, 65536, null, token).ConfigureAwait(false);
        var data = sums.ToArray();
        var lines = Encoding.UTF8.GetString(data).TrimStart('\uFEFF').Split('\n')
            .Select(s => s.TrimEnd('\r')).Where(s => s.EndsWith(" " + release.FileName, StringComparison.Ordinal)).ToList();
        if (Convert.ToHexStringLower(SHA256.HashData(data)) != release.ManifestDigest ||
            lines.Count != 1 || !lines[0].Equals(release.Digest + "  " + release.FileName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("SHA256SUMS.txt não confere com a release do GitHub.");
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".part";
        try
        {
            await using (var file = new FileStream(temp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, true))
            {
                await Fetch(release.Download + release.FileName, file, release.Size, progress, token).ConfigureAwait(false);
                Verify(file, release);
            }
            MarkInternet(temp);
            token.ThrowIfCancellationRequested();
            File.Move(temp, path);
            return path;
        }
        finally { File.Delete(temp); }
    }

    private static void Verify(FileStream stream, ReleaseInfo release)
    {
        stream.Position = 0;
        if ((release.Size != 0 && stream.Length != release.Size) || stream.Length is <= 0 or > 268435456 ||
            Convert.ToHexStringLower(SHA256.HashData(stream)) != release.Digest)
            throw new InvalidDataException("SHA-256 do ZIP divergente ou arquivo incompleto.");
        stream.Position = 0;
    }

    private static void MarkInternet(string path) =>
        File.WriteAllText(path + ":Zone.Identifier", "[ZoneTransfer]\r\nZoneId=3\r\nHostUrl=" + Repository + "/releases\r\n", Encoding.ASCII);

    internal static string Prepare(ReleaseInfo release, string path, CancellationToken token,
        Dictionary<string, string>? verifiedFiles = null)
    {
        using var stream = File.OpenRead(path);
        Verify(stream, release);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        var parent = Path.GetDirectoryName(path)!;
        var target = Path.Combine(parent, $"PalTrainer-{release.Version}");
        if (Directory.Exists(target)) throw new IOException("A pasta da versão já existe. Nenhum arquivo foi substituído.");
        var temp = Path.Combine(parent, ".PalTrainer-" + Guid.NewGuid().ToString("N"));
        var required = new HashSet<string>(StringComparer.Ordinal)
        {
            "PalTrainer.exe", "PalTrainer.dll", "PalTrainer.deps.json", "PalTrainer.runtimeconfig.json",
            "TrainerExpBridge_1_4_11.dll", "Assets/T_WorldMap.png", "Assets/MapData/pois.json"
        };
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        long remaining = 512L * 1024 * 1024;
        Directory.CreateDirectory(temp);
        try
        {
            byte[] buffer = new byte[81920];
            foreach (var entry in archive.Entries)
            {
                token.ThrowIfCancellationRequested();
                var key = entry.FullName;
                if (names.Count >= 5000 || !names.Add(key) || key.Length > 240 ||
                    !Regex.IsMatch(key, @"\A[a-zA-Z0-9_./-]+\z") ||
                    key.TrimEnd('/').Split('/').Any(part => part.Length == 0 || part.EndsWith('.')) ||
                    (entry.ExternalAttributes & (int)FileAttributes.ReparsePoint) != 0 ||
                    ((entry.ExternalAttributes >> 16) & 0xf000) == 0xa000)
                    throw new InvalidDataException("Caminho inválido ou duplicado no ZIP.");
                if (key.EndsWith('/')) continue;
                if (!required.Remove(key) && !PackageLayout.IsLibrary(key) && !Regex.IsMatch(key,
                    @"\A(Assets/InventoryIcons/[\w-]+\.png|Assets/MapData/(NOTICE|PAL-ATLAS-LICENSE)\.txt|ue4ss/Mods/Trainer\w+/(Scripts/main\.lua|enabled\.txt|advanced\.tsv|species\.txt))\z"))
                    throw new InvalidDataException("Arquivo não previsto no pacote. Consulte a release.");
                if (entry.Length > remaining) throw new InvalidDataException("Pacote acima do limite.");
                remaining -= entry.Length;
                var file = Path.Combine(temp, key);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                using var digest = verifiedFiles == null ? null : IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
                using (var input = entry.Open())
                using (var output = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    int read;
                    while ((read = input.Read(buffer)) != 0)
                    {
                        token.ThrowIfCancellationRequested();
                        if (output.Length + read > entry.Length) throw new InvalidDataException("Tamanho inválido no ZIP.");
                        output.Write(buffer, 0, read);
                        digest?.AppendData(buffer, 0, read);
                    }
                    if (output.Length != entry.Length) throw new InvalidDataException("Arquivo incompleto no ZIP.");
                }
                MarkInternet(file);
                if (digest != null) verifiedFiles!.Add(key, Convert.ToHexString(digest.GetHashAndReset()));
            }
            if (required.Count != 0) throw new InvalidDataException("O pacote não contém todos os componentes obrigatórios.");
            PackageLayout.ValidateLibraries(temp);
            var version = System.Diagnostics.FileVersionInfo.GetVersionInfo(Path.Combine(temp, "PalTrainer.dll"));
            if (new Version(version.FileMajorPart, version.FileMinorPart, version.FileBuildPart) != release.Version)
                throw new InvalidDataException("A versão da DLL difere da tag.");
            token.ThrowIfCancellationRequested();
            Directory.Move(temp, target);
            return target;
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
}
