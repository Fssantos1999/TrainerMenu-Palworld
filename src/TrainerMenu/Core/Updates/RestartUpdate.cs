using System.Diagnostics;

namespace TrainerMenuExternal;

internal sealed class RestartUpdate : IDisposable
{
    internal const string Worker = "--paltrainer-update";
    internal const string Restart = "--paltrainer-restart";
    private const string Backups = "PalTrainer-backups";
    private const string Lock = ".PalTrainer-update.lock";
    private const string Exe = "PalTrainer.exe";
    private static string Root => Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
    private readonly string id = Guid.NewGuid().ToString("N");
    private readonly EventWaitHandle commit;
    private readonly EventWaitHandle cancel;
    private bool committed;

    private static string Signal(string id, string stage) => @"Local\PalTrainer-" + id + "-" + stage;
    private static EventWaitHandle Create(string id, string stage) =>
        new(false, EventResetMode.ManualReset, Signal(id, stage));

    internal RestartUpdate()
    {
        commit = Create(id, "commit");
        cancel = Create(id, "cancel");
    }

    internal static bool Updating => File.Exists(Path.Combine(Root, Lock));
    private static bool SamePath(string? path, string expected) =>
        string.Equals(path, expected, StringComparison.OrdinalIgnoreCase);

    internal async Task Prepare(GitHubUpdates updates, ReleaseInfo release, string? existingZip,
        IProgress<int> progress, CancellationToken token)
    {
        if (!SamePath(Environment.ProcessPath, Path.Combine(Root, Exe)) || !File.Exists(Path.Combine(Root, "PalTrainer.dll")))
            throw new IOException("Esta instalação requer a atualização manual por ZIP.");
        if (Updating) throw new IOException("Uma atualização já está em andamento.");
        if (File.Exists(Path.Combine(Root, "Palworld-Win64-Shipping.exe")))
            throw new IOException("Separe o PalTrainer da pasta Win64 do jogo antes de atualizar.");
        var instances = Process.GetProcessesByName("PalTrainer");
        try
        {
            foreach (var other in instances)
            {
                if (other.Id == Environment.ProcessId || other.HasExited) continue;
                try
                {
                    if (SamePath(other.MainModule?.FileName, Path.Combine(Root, Exe)))
                        throw new IOException("Feche a outra instância desta instalação do PalTrainer antes de atualizar.");
                }
                catch (InvalidOperationException) { }
            }
        }
        finally { foreach (var instance in instances) instance.Dispose(); }
        string backup = UpdateTransaction.Resolve(Root, Backups + "/" + id);
        string incoming = Path.Combine(backup, "incoming");
        Directory.CreateDirectory(incoming);
        bool started = false;
        try
        {
            if (existingZip != null && File.Exists(existingZip))
                UpdateTransaction.CopyChecked(existingZip, Path.Combine(incoming, release.FileName));
            else
                await updates.Download(release, incoming, progress, token).ConfigureAwait(false);
            token.ThrowIfCancellationRequested();
            foreach (var file in PackageLayout.Bootstrap)
                UpdateTransaction.CopyChecked(UpdateTransaction.Resolve(Root, file), Path.Combine(backup, file));

            using var ready = Create(id, "ready");
            var info = new ProcessStartInfo(Path.Combine(backup, Exe)) { WorkingDirectory = backup, UseShellExecute = false };
            foreach (var arg in new[] { Worker, id, Environment.ProcessId.ToString(), release.Version.ToString(), release.Digest })
                info.ArgumentList.Add(arg);
            using var worker = Process.Start(info) ?? throw new IOException("Não foi possível iniciar o atualizador.");
            started = true;
            long deadline = Environment.TickCount64 + 120_000;
            while (!ready.WaitOne(0))
            {
                if (worker.HasExited)
                {
                    var log = Path.Combine(backup, "update-error.txt");
                    throw new IOException(File.Exists(log) ? File.ReadAllText(log) : "O atualizador não iniciou.");
                }
                if (Environment.TickCount64 > deadline) throw new IOException("O backup demorou demais. A sessão foi mantida.");
                await Task.Delay(100, token).ConfigureAwait(false);
            }
            token.ThrowIfCancellationRequested();
        }
        catch
        {
            cancel.Set();
            if (!started) TryClean(backup);
            throw;
        }
    }

    internal void Commit()
    {
        commit.Set();
        committed = true;
    }

    public void Dispose()
    {
        if (!committed) cancel.Set();
        cancel.Dispose();
        commit.Dispose();
    }

    private static void TryClean(string path)
    {
        try { Directory.Delete(path, true); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    internal static int RunWorker(string[] args, Action<string> report)
    {
        if (args is not [Worker, var id, var pid, var versionText, var digest] ||
            !Guid.TryParseExact(id, "N", out _) || !int.TryParse(pid, out int parentId) ||
            !Version.TryParse(versionText, out var version) || version.Build < 0 || version.Revision >= 0 ||
            version <= Version.Parse(System.Reflection.Assembly.GetEntryAssembly()!.GetName().Version!.ToString(3)) ||
            digest.Length != 64 || !digest.All(char.IsAsciiHexDigit)) return 1;
        var backup = new DirectoryInfo(Root);
        if (backup.Name != id || backup.Parent?.Name != Backups || backup.Parent.Parent is not { } install) return 1;
        var root = install.FullName;
        string incoming = Path.Combine(Root, "incoming");
        bool authorized = false;
        bool ownsWork = false;
        try
        {
            using var parent = Process.GetProcessById(parentId);
            if (!SamePath(parent.MainModule?.FileName, Path.Combine(root, Exe)) ||
                !SamePath(UpdateTransaction.Resolve(root, Backups + "/" + id + "/incoming"), incoming)) return 1;
            using var ready = EventWaitHandle.OpenExisting(Signal(id, "ready"));
            using var commit = EventWaitHandle.OpenExisting(Signal(id, "commit"));
            using var cancel = EventWaitHandle.OpenExisting(Signal(id, "cancel"));
            ownsWork = true;
            using var guard = new FileStream(Path.Combine(root, Lock), FileMode.CreateNew, FileAccess.Write, FileShare.None,
                1, FileOptions.DeleteOnClose);
            var release = new ReleaseInfo(version, "", 0, digest, "");
            var verified = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var staged = GitHubUpdates.Prepare(release, Path.Combine(incoming, release.FileName), default, verified);
            var transaction = new UpdateTransaction(root, Root, staged);
            transaction.Snapshot(verified);
            ready.Set();
            // O processo pai só sinaliza commit depois de sair do loop do WinForms.
            if (WaitHandle.WaitAny([commit, cancel], 60_000) != 0 || !parent.WaitForExit(30_000))
                return 1;

            authorized = true;
            transaction.Apply(() => LaunchAndCheck(root, id));
            return 0;
        }
        catch (Exception error)
        {
            if (!ownsWork) return 1;
            try { File.WriteAllText(Path.Combine(Root, "update-error.txt"), error.Message); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            if (authorized)
            {
                bool restored = error is not AggregateException;
                string message = restored ? "Versão anterior restaurada." : "Restauração incompleta. Confira o backup.";
                if (restored)
                {
                    try { Start(root, null)?.Dispose(); }
                    catch (Exception) { message += " Abra o PalTrainer manualmente."; }
                }
                report($"{message}\n{error.Message}\n\nBackup: {Root}");
            }
            return 1;
        }
        finally { if (ownsWork) TryClean(incoming); }
    }

    private static Process? Start(string root, string? id)
    {
        var info = new ProcessStartInfo(Path.Combine(root, Exe)) { WorkingDirectory = root, UseShellExecute = true };
        if (id != null) { info.ArgumentList.Add(Restart); info.ArgumentList.Add(id); }
        return Process.Start(info);
    }

    private static void LaunchAndCheck(string root, string id)
    {
        using var shown = Create(id, "shown");
        using var accept = Create(id, "accept");
        using var child = Start(root, id) ?? throw new IOException("Falha ao abrir a nova versão.");
        long deadline = Environment.TickCount64 + 45_000;
        try
        {
            while (!shown.WaitOne(100))
            {
                if (child.HasExited || Environment.TickCount64 >= deadline)
                    throw new IOException("A nova janela não confirmou a inicialização.");
            }
            if (child.WaitForExit(1000)) throw new IOException("O novo PalTrainer encerrou durante a inicialização.");
            accept.Set();
        }
        catch
        {
            if (!child.HasExited)
            {
                // Somente o processo iniciado por esta transação, antes de liberar a interface.
                child.Kill();
                child.WaitForExit(5000);
            }
            throw;
        }
    }

    internal static async Task<bool> ConfirmStartup(string id)
    {
        if (!Guid.TryParseExact(id, "N", out _)) return false;
        try
        {
            using var shown = EventWaitHandle.OpenExisting(Signal(id, "shown"));
            using var accept = EventWaitHandle.OpenExisting(Signal(id, "accept"));
            shown.Set();
            return await Task.Run(() => accept.WaitOne(10_000));
        }
        catch (WaitHandleCannotBeOpenedException) { return false; }
    }
}
