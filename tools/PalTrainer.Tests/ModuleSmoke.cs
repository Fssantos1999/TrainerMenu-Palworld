namespace TrainerMenuExternal;

internal static class ModuleSmoke
{
    internal static void Run()
    {
        static void Require(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException("Module smoke: " + name);
        }
        var temp = Directory.CreateTempSubdirectory("PalTrainer-smoke-");
        try
        {
            var root = temp.FullName;
            var files = new ModuleFiles(root);
            string PathOf(string name) => files.Resolve(name);
            ModuleManager.Report Check(bool write = false, bool running = false) =>
                ModuleManager.Inspect(new ModuleFiles(root), write, running, () => { }).GetAwaiter().GetResult();
            try { PathOf("../test"); throw new Exception("Traversal"); } catch (InvalidDataException) { }
            Require(Check().CanApply && !Check(true, true).CanApply && !temp.EnumerateFileSystemInfos().Any(), "game open");
            File.WriteAllText(PathOf("dwmapi.dll"), "foreign");
            Require(!Check(true).CanApply && !Directory.Exists(PathOf("ue4ss")), "foreign loader");
            File.Delete(PathOf("dwmapi.dll"));
            File.WriteAllText(PathOf("old"), "keep");
            files.Plan("old", [2], files.Read("old"));
            files.Plan("new/test", [1], null);
            int count = 0;
            try { files.Commit(() => { if (++count == 4) throw new IOException("game opened"); }); }
            catch (IOException e) when (e.Message == "game opened") { }
            Require(count == 4 && File.ReadAllText(PathOf("old")) == "keep" && !Directory.Exists(PathOf("new")), "rollback");
            var copy = new ModuleFiles(root);
            copy.Plan("old", [4], copy.Read("old"));
            string? backup = copy.Commit(() => { });
            Require(backup != null && File.ReadAllText(Path.Combine(backup, "old")) == "keep", "backup");
            Console.WriteLine("Module conflict, game running, rollback, backup OK");
            var zip = Environment.GetEnvironmentVariable("PALTRAINER_TEST_ZIP");
            if (zip == null) return;
            File.Copy(zip, PathOf(ModuleManager.ZipName));
            var report = Check(true);
            Require(report.Rows.All(row => row.Ok) && !Check().CanApply, "offline install");
            if (Environment.GetEnvironmentVariable("PALTRAINER_TEST_UPGRADE") == "1")
            {
                using var http = new System.Net.Http.HttpClient();
                var previous = http.GetByteArrayAsync("https://github.com/Okaetsu/RE-UE4SS/releases/download/experimental-palworld/UE4SS-Palworld.zip").GetAwaiter().GetResult();
                Require(ModuleFiles.Hash(previous) == "110061ACE044842F2AF2D3FF4B6DAE578C5F4C7E27CE5AE5C99A8ED963CD9B77", "previous zip");
                using var archive = new System.IO.Compression.ZipArchive(new MemoryStream(previous));
                foreach (string runtime in new[] { "dwmapi.dll", "ue4ss/UE4SS.dll" })
                {
                    using var input = archive.GetEntry(runtime)!.Open();
                    using var output = File.Create(PathOf(runtime));
                    input.CopyTo(output);
                }
                Require(Check().CanApply && Check(true).Rows.All(r => r.Ok) && !Check().CanApply, "UE4SS upgrade");
                Console.WriteLine("UE4SS experimental -> Palworld 4.0.0 OK");
            }
            var config = PathOf("ue4ss/Mods/mods.txt");
            File.AppendAllText(config, "\nTrainerThirdParty : 1\nTrainerNoClip : 0\n");
            var text = File.ReadAllText(config);
            var custom = PathOf("ue4ss/Mods/TrainerSkillSync/Scripts/main.lua");
            File.WriteAllText(custom, "--custom");
            var data = PathOf("ue4ss/Mods/TrainerWildPal/advanced.tsv");
            File.Delete(data);
            File.Delete(PathOf("ue4ss/Mods/TrainerPalbox/enabled.txt"));
            Require(Check().CanApply, "missing data");
            var after = Check(true);
            Require(File.Exists(data) && File.ReadAllText(config) == text && File.ReadAllText(custom) == "--custom" &&
                !after.Rows[1].Ok && !after.Rows[3].Ok && !after.Rows[5].Ok && !Check().CanApply, "preservation");
            Console.WriteLine("UE4SS offline installation, 5 modules, repair and preservation OK");
            var game = ModuleManager.Detect() ?? throw new Exception("Steam detection");
            var live = ModuleManager.Run(game, false).GetAwaiter().GetResult();
            foreach (var row in live.Rows) Console.WriteLine(row.Name + " " + row.State);
        }
        finally { temp.Delete(true); }
    }
}
