using System.Security.Cryptography;
using TrainerMenuExternal;

internal static class TestHost
{
    [STAThread]
    private static int Main(string[] args)
    {
        var root = AppContext.BaseDirectory;
        if (args.FirstOrDefault() == RestartUpdate.Worker)
            return RestartUpdate.RunWorker(args, msg => File.WriteAllText(Path.Combine(root, "report.txt"), msg));
        if (!File.Exists(Path.Combine(root, "fixture.txt"))) return 1;
        if (args is ["install"])
        {
            var zip = Path.Combine(root, "next.zip");
            var bytes = File.ReadAllBytes(zip);
            var release = new ReleaseInfo(new Version(2, 0, 0), "", bytes.Length, Convert.ToHexStringLower(SHA256.HashData(bytes)), "");
            using var job = new RestartUpdate();
            job.Prepare(new GitHubUpdates(), release, zip, new Progress<int>(), default).GetAwaiter().GetResult();
            job.Commit();
            return 0;
        }
        if (args is [RestartUpdate.Restart, var id])
        {
            if (File.Exists(Path.Combine(root, "fail.txt"))) return 1;
            using var window = new Form { Opacity = 0, ShowInTaskbar = false };
            window.Shown += async (_, _) =>
            {
                if (await RestartUpdate.ConfirmStartup(id)) File.WriteAllText(Path.Combine(root, "ready.txt"), Environment.ProcessPath!);
                window.Close();
            };
            Application.Run(window);
        }
        else File.WriteAllText(Path.Combine(root, "restored.txt"), Environment.ProcessPath!);
        return 0;
    }
}
