using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace TrainerMenuExternal;

internal static class UpdatesSmoke
{
    internal static void SimulateCooldown(this GitHubUpdates service) =>
        typeof(GitHubUpdates).GetProperty(nameof(GitHubUpdates.RetryAt),
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(service, DateTimeOffset.Now.AddMinutes(10));

    private sealed class Limited(ReleaseInfo release, int code, string fault = "") : HttpMessageHandler
    {
        internal int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Requests++;
            var url = request.RequestUri!;
            if (url.Host == "api.github.com")
            {
                var limit = new HttpResponseMessage((HttpStatusCode)code);
                if (code == 429) limit.Headers.RetryAfter = new(TimeSpan.FromMinutes(5));
                else if (fault != "denied")
                {
                    limit.Headers.Add("X-RateLimit-Remaining", "0");
                    limit.Headers.Add("X-RateLimit-Reset", DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds().ToString());
                }
                return Task.FromResult(limit);
            }
            if (url.AbsolutePath.EndsWith("/latest"))
            {
                var redirect = new HttpResponseMessage(HttpStatusCode.Found);
                redirect.Headers.Location = new(fault == "redirect" ? "https://example.org/" : release.Page);
                return Task.FromResult(redirect);
            }
            string Row(string name, string hash) =>
                $"<li><a href=" + "\"" + new Uri(release.Download + name).AbsolutePath + $"\">{name}</a><span>sha256:{hash}</span></li>";
            var text = url.AbsolutePath.Contains("expanded_assets")
                ? Row(release.FileName, release.Digest) + (fault == "hash" ? "" : Row("SHA256SUMS.txt", release.ManifestDigest))
                : "<div data-test-selector=\"body-content\"><p>A &amp; B</p></div>";
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(text) });
        }
    }

    private sealed class Fixture(byte[] manifest, byte[] zip) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new ByteArrayContent(request.RequestUri!.AbsolutePath.EndsWith(".zip") ? zip : manifest)
            });
        }
    }

    internal static async Task Run()
    {
        var root = Directory.CreateTempSubdirectory("PalTrainer-updates-");
        try
        {
            static string Hash(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));
            const string tag = "v1.10.0";
            const string name = "PalTrainer-1.10.0.zip";
            var zip = "example"u8.ToArray();
            var manifest = Encoding.ASCII.GetBytes(Hash(zip) + "  " + name + "\r\n");
            static object Asset(string name, byte[] data) => new { name, size = data.Length, state = "uploaded",
                browser_download_url = GitHubUpdates.Repository + "/releases/download/" + tag + "/" + name,
                digest = "sha256:" + Hash(data) };
            var json = JsonSerializer.Serialize(new { tag_name = tag, body = "test", draft = false, prerelease = false,
                html_url = GitHubUpdates.Repository + "/releases/tag/" + tag,
                assets = new[] { Asset(name, zip), Asset("SHA256SUMS.txt", manifest) } });
            var release = GitHubUpdates.Parse(Encoding.UTF8.GetBytes(json));
            foreach (var (code, fault) in new[] { (403, ""), (429, ""), (403, "redirect"), (403, "hash"), (403, "denied") })
            {
                var fixture = new Limited(release, code, fault);
                using var web = new HttpClient(fixture);
                var service = new GitHubUpdates(web);
                try
                {
                    var result = await service.Check(default);
                    if (fault != "" || !service.UsingPage || service.RetryAt <= DateTimeOffset.UtcNow ||
                        result.Notes != "A & B" || result.Digest != release.Digest ||
                        await service.Check(default) != result || fixture.Requests != 4)
                        throw new Exception("Fallback or cache failed");
                }
                catch (HttpRequestException) when (fault != "")
                {
                    if (fault == "denied" && fixture.Requests != 1) throw new Exception("Unrelated 403 retried");
                }
            }
            Console.WriteLine("GitHub 403 and 429, cooldown, cache, foreign redirect, missing digest, unrelated denial OK");
            if (release.Version <= new Version(1,9,99)) throw new Exception("Version ordering");
            foreach (var bad in new[] {json.Replace("false","true"),json.Replace("github.com/","github.com.evil/"),json.Replace("sha256:", "md5:")})
            {
                try { GitHubUpdates.Parse(Encoding.UTF8.GetBytes(bad)); throw new Exception("Unsafe release"); }
                catch (InvalidDataException) { }
            }
            using var transport = new HttpClient(new Fixture(manifest, zip));
            var updates = new GitHubUpdates(transport);
            foreach (var bad in new[] {release with { ManifestDigest = "0" }, release with { Size = zip.Length+1 }})
            {
                try { await updates.Download(bad, root.FullName, null, default); throw new Exception("Invalid package"); }
                catch (InvalidDataException) { }
            }
            try { await updates.Download(release, root.FullName, null, new CancellationToken(true)); throw new Exception("Cancelled"); }
            catch (OperationCanceledException) { }
            if (root.GetFiles().Length != 0) throw new Exception("Leftover downloads");
            var path = await updates.Download(release, root.FullName, null, default);
            try { await updates.Download(release, root.FullName, null, default); throw new Exception("Overwrite"); }
            catch (IOException) { }
            File.WriteAllText(path,"changed");
            try { GitHubUpdates.Prepare(release, path, default); throw new Exception("Modified package"); }
            catch (InvalidDataException) { }
            File.Delete(path);
            using (var archive = System.IO.Compression.ZipFile.Open(path, System.IO.Compression.ZipArchiveMode.Create))
                archive.CreateEntry("../outside.txt");
            var malformed = File.ReadAllBytes(path);
            try
            {
                GitHubUpdates.Prepare(release with { Size = malformed.Length, Digest = Hash(malformed) }, path, default);
                throw new Exception("Traversal accepted");
            }
            catch (InvalidDataException) { }
            if (root.GetDirectories().Length > 0 || root.GetFiles().Length != 1) throw new Exception("Staging cleanup");
            Console.WriteLine("Release metadata, manifest, cancellation, tampering and overwrite guards OK");
            var install = root.CreateSubdirectory("installed").FullName;
            var backup = root.CreateSubdirectory("backup").FullName;
            var staged = root.CreateSubdirectory("staged").FullName;
            var expected = new Dictionary<string, string>();
            foreach (var key in new[] { "first", "new", "locked" })
            {
                if (key != "new") File.WriteAllText(Path.Combine(install, key), "old");
                File.WriteAllText(Path.Combine(staged, key), "updated");
                expected.Add(key, Hash("updated"u8.ToArray()).ToUpperInvariant());
            }
            var transaction = new UpdateTransaction(install, backup, staged);
            transaction.Snapshot(expected);
            using (File.Open(Path.Combine(install, "locked"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                try { transaction.Apply(() => throw new Exception("Unexpected launch")); throw new Exception("Lock ignored"); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            }
            if (File.Exists(Path.Combine(install, "new")) || File.ReadAllText(Path.Combine(install, "first")) != "old" ||
                File.ReadAllText(Path.Combine(install, "locked")) != "old" || File.Exists(Path.Combine(staged, "first")))
                throw new Exception("Partial transaction failed to roll back");
            Console.WriteLine("Locked file after two changes, rollback and removal of newly added file OK");
            if (Environment.GetEnvironmentVariable("UPDATES_LIVE") != "1") return;
            var github = new GitHubUpdates();
            if (Environment.GetEnvironmentVariable("UPDATES_PAGE") == "1") github.SimulateCooldown();
            var actual = await github.Check(default);
            Console.WriteLine(actual.FileName + " " + actual.Digest);
            var saved = await github.Download(actual, root.FullName, null, default);
            var extracted = GitHubUpdates.Prepare(actual, saved, default);
            var exe = FileTrust.Inspect(Path.Combine(extracted,"PalTrainer.exe"));
            Console.WriteLine("Live package OK " + exe.Signature);
            if (FileTrust.Inspect(Path.Combine(Environment.SystemDirectory,"kernel32.dll")).Signature.StartsWith("Válida"))
                Console.WriteLine("Trusted Windows component OK");
        }
        finally { root.Delete(true); }
    }
}
