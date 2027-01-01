using System.Security.Cryptography;

namespace TrainerMenuExternal;

internal sealed class ModuleFiles(string root)
{
    private sealed record Change(string Name, byte[] Data, string? Before);
    private readonly List<Change> changes = [];
    internal int Count => changes.Count;
    internal static string Hash(byte[] data) => Convert.ToHexString(SHA256.HashData(data));

    internal string Resolve(string name)
    {
        if (Path.IsPathRooted(name) || name.Contains(':') || name.Contains('\\') ||
            name.Split('/').Any(s => s is "" or "." or ".."))
            throw new InvalidDataException("Caminho de módulo inválido.");
        string path = Path.Combine(root, name.Replace('/', Path.DirectorySeparatorChar));
        for (string? item = path; item != null; item = Path.GetDirectoryName(item))
        {
            try
            {
                if ((File.GetAttributes(item) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException($"Link de pasta ou arquivo não permitido: {item}");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return path;
    }

    internal byte[]? Read(string name)
    {
        string path = Resolve(name);
        if (Directory.Exists(path)) throw new IOException($"Há uma pasta no lugar de {name}.");
        if (!File.Exists(path)) return null;
        if (new FileInfo(path).Length > 48_000_000) throw new IOException($"Tamanho inesperado em {name}.");
        return File.ReadAllBytes(path);
    }

    internal void Plan(string name, byte[] data, byte[]? previous)
        => changes.Add(new(name, data, previous == null ? null : Hash(previous)));

    internal string? Commit(Action ensureClosed)
    {
        if (changes.Count == 0) return null;
        string backup = $".PalTrainer-backups/{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}";
        var applied = new Stack<Change>();
        var created = new Stack<string>();
        void EnsureFolder(string path)
        {
            string parent = Path.GetDirectoryName(path)!;
            if (Directory.Exists(parent)) return;
            EnsureFolder(parent);
            Directory.CreateDirectory(parent);
            created.Push(parent);
        }
        try
        {
            foreach (var change in changes)
            {
                ensureClosed();
                string target = Resolve(change.Name);
                EnsureFolder(target);
                string temp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    File.WriteAllBytes(temp, change.Data);
                    var current = Read(change.Name);
                    if ((current == null ? null : Hash(current)) != change.Before)
                        throw new IOException($"Arquivo alterado durante a verificação: {change.Name}");
                    ensureClosed();
                    if (current == null) File.Move(temp, target);
                    else
                    {
                        string copy = Resolve(backup + "/" + change.Name);
                        EnsureFolder(copy);
                        File.Replace(temp, target, copy);
                    }
                    applied.Push(change);
                    if (!change.Data.AsSpan().SequenceEqual(Read(change.Name)))
                        throw new IOException($"Falha ao conferir {change.Name}.");
                }
                finally { File.Delete(temp); }
            }
            return changes.Any(c => c.Before != null) ? Resolve(backup) : null;
        }
        catch (Exception error)
        {
            var failures = new List<string>();
            foreach (var change in applied)
            {
                try
                {
                    var path = Resolve(change.Name);
                    if (!change.Data.AsSpan().SequenceEqual(Read(change.Name))) throw new IOException();
                    if (change.Before == null) File.Delete(path);
                    else File.Move(Resolve(backup + "/" + change.Name), path, true);
                }
                catch { failures.Add(change.Name); }
            }
            foreach (var dir in created)
                try { Directory.Delete(dir, false); } catch (IOException) { } catch (UnauthorizedAccessException) { }
            if (failures.Count > 0)
                throw new IOException($"Restauração incompleta em {string.Join(", ", failures)}. Confira {backup}.", error);
            throw;
        }
    }
}
