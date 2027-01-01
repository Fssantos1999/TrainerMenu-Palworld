using System.Security.Cryptography;

namespace TrainerMenuExternal;

internal sealed class UpdateTransaction(string root, string backup, string staged)
{
    private sealed record Change(string Key, string? Before, string After);
    private readonly List<Change> changes = [];
    private readonly Stack<Change> applied = new();

    internal static string Resolve(string folder, string key)
    {
        if (key.Contains(':') || key.Contains('\\') || key.Split('/').Any(part => part is "" or "." or ".."))
            throw new IOException("Caminho inválido no pacote.");
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        foreach (var part in key.Split('/'))
        {
            path = Path.Combine(path, part);
            try
            {
                if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException("Link de arquivo ou pasta bloqueado: " + key);
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return path;
    }

    private static string? Hash(string path)
    {
        if (Directory.Exists(path)) throw new IOException("Uma pasta ocupa o caminho de um arquivo: " + path);
        if (!File.Exists(path)) return null;
        using var input = File.OpenRead(path);
        return Convert.ToHexString(SHA256.HashData(input));
    }

    internal static void CopyChecked(string source, string destination)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
        File.Copy(source, destination, false);
        if (Hash(source) != Hash(destination)) throw new IOException("A cópia não confere: " + source);
    }

    internal void Snapshot(Dictionary<string, string> verified)
    {
        // Trocar o executável por último reduz a janela de inicialização parcial.
        foreach (var (key, expected) in verified.OrderBy(pair => pair.Key == "PalTrainer.exe"))
        {
            string target = Resolve(root, key);
            var before = Hash(target);
            if (Hash(Resolve(staged, key)) != expected) throw new IOException("Arquivo extraído alterado: " + key);
            if (before != null)
            {
                var saved = Resolve(backup, key);
                if (!File.Exists(saved)) CopyChecked(target, saved);
                if (Hash(saved) != before) throw new IOException("Backup inconsistente: " + key);
            }
            changes.Add(new(key, before, expected));
        }
    }

    internal void Apply(Action launch)
    {
        try
        {
            foreach (var change in changes)
            {
                string key = change.Key;
                string target = Resolve(root, key);
                string source = Resolve(staged, key);
                if (Hash(target) != change.Before || Hash(source) != change.After ||
                    Hash(Resolve(backup, key)) != change.Before)
                    throw new IOException("Arquivo alterado durante a atualização: " + key);
                if (change.Before == change.After) continue;
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(source, target, change.Before != null);
                applied.Push(change);
                if (Hash(target) != change.After) throw new IOException("Falha ao verificar " + key);
            }
            foreach (var change in changes)
                if (Hash(Resolve(root, change.Key)) != change.After)
                    throw new IOException("Falha na verificação final: " + change.Key);
            launch();
        }
        catch (Exception error)
        {
            var failed = new List<string>();
            foreach (var change in applied)
            {
                try
                {
                    var key = change.Key;
                    var target = Resolve(root, key);
                    if (change.Before == null)
                    {
                        if (Hash(target) == change.After) File.Delete(target);
                    }
                    else
                    {
                        var copy = Resolve(staged, key);
                        CopyChecked(Resolve(backup, key), copy);
                        if (Hash(copy) != change.Before) throw new IOException();
                        File.Move(copy, target, true);
                    }
                    if (Hash(target) != change.Before) throw new IOException();
                }
                catch { failed.Add(change.Key); }
            }
            if (failed.Count > 0)
                throw new AggregateException("Restauração incompleta: " + string.Join(", ", failed), error);
            throw;
        }
    }
}
