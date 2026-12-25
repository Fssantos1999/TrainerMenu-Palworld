namespace TrainerMenuExternal;

internal sealed partial class TrainerSession
{
    public bool CanChangeTime => _memory is { IsOpen: true } m && HasPlayer &&
        GameWorld.IsSolo(m, _gWorldStorage);

    public async Task<(bool Success, string Message)> ChangeTimeAsync(string mode)
    {
        if ((mode is not ("read" or "day" or "night" or "freeze" or "resume" or "keep") && !(mode.StartsWith('h') && uint.TryParse(mode.AsSpan(1), out var h) && h < 24 && mode == $"h{h}")) || _memory is not { } m || !CanChangeTime ||
            !GameObjectRegistry.IsSupportedExecutable(m) || !m.TryRead(_gWorldStorage, out ulong world) ||
            !Addressing.IsPlausible(world) || Path.GetDirectoryName(m.ExecutablePath) is not string folder)
            return (false, "Conecte a um mundo solo compatível.");
        var dir = Path.Combine(folder, "ue4ss", "Mods", "TrainerWorldTime");
        if (!File.Exists(Path.Combine(dir, "Scripts", "main.lua")))
            return (false, "Instale o módulo TrainerWorldTime do pacote.");
        var token = Guid.NewGuid().ToString("N");
        var request = Path.Combine(dir, "request.txt");
        var response = Path.Combine(dir, "result.txt");
        try
        {
            long expires = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 5;
            File.WriteAllText(request + ".tmp", FormattableString.Invariant($"{world} {mode} {expires} {token}"));
            File.Move(request + ".tmp", request, true);
            for (int i = 0; i < 55; ++i)
            {
                await Task.Delay(100);
                if (m != _memory || !CanChangeTime || !m.TryRead(_gWorldStorage, out ulong current) || current != world)
                    return (false, "A sessão mudou. Confira o horário no jogo.");
                if (!File.Exists(response)) continue;
                string line;
                try { line = File.ReadAllText(response); }
                catch (IOException) { continue; }
                if (line.Split(' ') is [var key, var hours, var minutes, "night" or "day"] parts &&
                    key == token && int.TryParse(hours, out var hour) && hour is >= 0 and < 24 &&
                    int.TryParse(minutes, out var minute) && minute is >= 0 and < 60 &&
                    (mode is "read" or "freeze" or "resume" or "keep" || mode == parts[3] || mode == $"h{hour}"))
                    return (true, $"{hour:00}:{minute:00}  ·  {(parts[3] == "night" ? "Noite" : "Dia")} no mundo");
                if (line == $"{token} error") return (false, "O jogo não confirmou a mudança de horário.");
            }
            return (false, "Atualize o TrainerWorldTime e reinicie o jogo.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (false, "Confira as permissões da pasta TrainerWorldTime.");
        }
    }
}
