using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;

namespace TrainerMenuExternal;

internal sealed partial class GitHubUpdates
{
    private sealed class QuotaException : Exception;
    private static string CooldownPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TrainerMenu", "github-retry.txt");
    private ReleaseInfo? _cached;
    private long _checkedAt;
    internal DateTimeOffset RetryAt { get; private set; }
    internal bool UsingPage { get; private set; }

    private void ReadCooldown()
    {
        try
        {
            if (File.Exists(CooldownPath) && long.TryParse(File.ReadAllText(CooldownPath), out var stamp) &&
                stamp > DateTimeOffset.UtcNow.ToUnixTimeSeconds() && stamp <= DateTimeOffset.UtcNow.AddDays(1).ToUnixTimeSeconds())
                RetryAt = DateTimeOffset.FromUnixTimeSeconds(stamp);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
    }

    private void CheckQuota(HttpResponseMessage response)
    {
        var headers = response.Headers;
        bool exhausted = headers.TryGetValues("X-RateLimit-Remaining", out var left) && left.Contains("0");
        bool denied = response.StatusCode is HttpStatusCode.Forbidden or HttpStatusCode.TooManyRequests;
        var retry = headers.RetryAfter;
        if (!exhausted && !(denied && (retry != null || response.StatusCode == HttpStatusCode.TooManyRequests))) return;

        var now = DateTimeOffset.UtcNow;
        var until = retry?.Date ?? now.Add(retry?.Delta ?? TimeSpan.Zero);
        if (exhausted && headers.TryGetValues("X-RateLimit-Reset", out var values) &&
            long.TryParse(values.FirstOrDefault(), out long reset) && reset is > 0 and < 253402300798)
        {
            var boundary = DateTimeOffset.FromUnixTimeSeconds(reset);
            if (boundary > until) until = boundary;
        }
        RetryAt = until > now ? until.AddSeconds(1) : now.AddMinutes(1);
        if (client == Shared)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(CooldownPath)!);
                File.WriteAllText(CooldownPath, RetryAt.ToUnixTimeSeconds().ToString());
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }
        if (denied) throw new QuotaException();
    }

    private async Task<ReleaseInfo> CheckPage(CancellationToken token)
    {
        UsingPage = true;
        try
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, Repository + "/releases/latest");
            request.Headers.UserAgent.ParseAdd("PalTrainer-Updates/1.0");
            using var redirect = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
            const string prefix = Repository + "/releases/tag/v";
            var location = redirect.Headers.Location?.OriginalString ?? "";
            if ((int)redirect.StatusCode is not (301 or 302 or 307 or 308) ||
                !location.StartsWith(prefix, StringComparison.Ordinal) ||
                !Version.TryParse(location[prefix.Length..], out var version) || version.Build < 0 || version.Revision >= 0 ||
                location != prefix + version)
                throw new InvalidDataException("Destino da release não reconhecido.");

            async Task<string> Html(string url)
            {
                using var buffer = new MemoryStream();
                await Fetch(url, buffer, 2_097_152, null, token).ConfigureAwait(false);
                return Encoding.UTF8.GetString(buffer.ToArray());
            }

            var assets = await Html($"{Repository}/releases/expanded_assets/v{version}").ConfigureAwait(false);
            string Digest(string name)
            {
                string link = $"href=\"/{Project}/releases/download/v{version}/{name}\"";
                var rows = assets.Split("</li>", StringSplitOptions.None).Where(row => row.Contains(link, StringComparison.Ordinal)).ToArray();
                if (rows.Length == 1)
                {
                    var hashes = Regex.Matches(rows[0], @">sha256:([a-fA-F0-9]{64})<", RegexOptions.NonBacktracking);
                    if (hashes.Count == 1) return hashes[0].Groups[1].Value.ToLowerInvariant();
                }
                throw new InvalidDataException("Hash não confirmado para " + name + ".");
            }

            string zip = Digest($"PalTrainer-{version}.zip");
            string manifest = Digest("SHA256SUMS.txt");
            var page = await Html(location).ConfigureAwait(false);
            string notes = "Use GitHub para abrir as notas da versão.";
            int start = page.IndexOf("data-test-selector=\"body-content\"", StringComparison.Ordinal);
            if (start >= 0 && (start = page.IndexOf('>', start)) >= 0)
            {
                int end = page.IndexOf("</div>", start, StringComparison.Ordinal);
                if (end > start)
                {
                    // Apenas texto. O HTML das notas nunca fornece links ou hashes para o download.
                    var body = page[(start + 1)..end].Replace("<li>", "• ");
                    notes = WebUtility.HtmlDecode(Regex.Replace(body, "<[^>]*>", "", RegexOptions.NonBacktracking))
                        .Trim().ReplaceLineEndings();
                }
            }
            return new(version, notes, 0, zip, manifest);
        }
        catch (Exception e) when (e is HttpRequestException or InvalidDataException)
        {
            throw new HttpRequestException($"API limitada até {RetryAt.LocalDateTime:HH:mm:ss}. Não foi possível conferir a página da release. Use o botão GitHub.", e);
        }
    }
}
