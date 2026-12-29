namespace TrainerMenuExternal;

internal sealed partial class TrainerSession
{
    private WildPalChannel? _wildChannel;
    internal bool WildSpawnBusy => _wildChannel != null;
    internal bool CanSpawnWildPal => !WildSpawnBusy && !NoClipActive && !NoClipPending &&
        RegistryAvailable && _memory is { IsOpen: true } m && GameProfile.MatchesBuild(m) &&
        GameWorld.IsSolo(m, _gWorldStorage) && GetMinimapWorld() == _playerWorld;

    internal Task<(bool Success, string Message)> SpawnWildPalAsync(string id, int level) =>
        SpawnWildPalAsync(id, level, new WildOptions(), () => true);

    internal async Task<(bool Success, string Message)> SpawnWildPalAsync(string id, int level, WildOptions options,
        Func<bool> canContinue)
    {
        if (!CanSpawnWildPal || !options.Valid(id) || level is < 1 or > PalAttributeEditor.MaximumPalLevel ||
            !WildPalCatalog.Allowed.TryGetValue(id, out var entry) || _memory is not { } m ||
            !TryGetPlayerComponents(out var pawn, out _, out _, out _, out _) || pawn != _player ||
            Path.GetDirectoryName(m.ExecutablePath) is not string folder)
            return (false, "Confira o personagem, o nível e o mundo solo.");
        var world = _playerWorld;
        var dir = Path.Combine(folder, "ue4ss", "Mods", "TrainerWildPal");
        int confirmed = 0;
        WildPalChannel? channel = null;
        bool CurrentSession() => channel == _wildChannel && _memory == m && m.IsOpen && RegistryAvailable &&
            _player == pawn && _playerWorld == world && !NoClipActive && !NoClipPending &&
            GetMinimapWorld() == world && GameWorld.IsSolo(m, _gWorldStorage);
        try
        {
            if (!File.Exists(Path.Combine(dir, "Scripts", "main.lua")) ||
                !File.Exists(Path.Combine(dir, "species.txt")) ||
                !File.Exists(Path.Combine(dir, "enabled.txt")))
                return (false, "Instale o TrainerWildPal e reinicie o jogo.");
            if (options.Custom && !File.Exists(Path.Combine(dir, "advanced.tsv")))
                return (false, "Instale o TrainerWildPal v8 com advanced.tsv e reinicie os mods.");
            _wildChannel = channel = new WildPalChannel(dir);
            for (; confirmed < options.Count; confirmed++)
            {
                if (!canContinue() || !CurrentSession())
                    return (false, $"Interrompido · {confirmed}/{options.Count} confirmado(s).");
                var result = await SendOne(channel, confirmed);
                if (!result.Success || options.Count == 1)
                    return confirmed == 0 ? result : (false, $"{confirmed}/{options.Count} confirmados. {result.Message}");
            }
            return (true, $"{options.Count} encontros confirmados · {entry.Name} · Nv. {level}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (false, $"{confirmed}/{options.Count} confirmado(s). Módulo ocupado ou inacessível. Confira o local.");
        }
        finally
        {
            if (_wildChannel == channel) _wildChannel = null;
            channel?.Dispose();
        }

        async Task<(bool Success, string Message)> SendOne(WildPalChannel connection, int index)
        {
            var token = Guid.NewGuid().ToString("N");
            var expiry = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 9;
            var payload = FormattableString.Invariant($"{world} {pawn} {id} {level} {expiry} {token}");
            connection.Send(options.Custom ? $"wild8 {payload} {options.Encode(index)}" : $"wild6 {payload}");
            long start = Environment.TickCount64;
            while (Environment.TickCount64 - start < 10_000)
            {
                await Task.Delay(100);
                if (!CurrentSession())
                    return (false, "A sessão mudou. Confira o local antes de repetir.");
                if (connection.ReadReply(token) is not { } parts) continue;
                if (parts is [_, "ok", var species, var rank, var distance] && species == id &&
                    int.TryParse(rank, out var actual) && actual == level &&
                    int.TryParse(distance, out var cm) && cm is >= 475 and <= 525)
                    return (true, $"{(options.Alpha ? "Alpha " : "")}{entry.Name} · Nv. {level} · {cm / 100m:0.00} m à frente.");
                return (false, parts[1] switch
                {
                    "ground" => "Fique parado, a pé no chão e com o NoClip desligado.",
                    "busy" => "O gerador está em intervalo. Aguarde 2 s antes de tentar novamente.",
                    "invalid" => "O módulo rejeitou o perfil. Confira as habilidades e a espécie.",
                    "custom" => "Pal criado, mas o perfil não foi confirmado. Confira o local.",
                    "session" => "Sessão interrompida. Confira o local antes de repetir.",
                    "unknown" => "Identidade ou vínculo do Pal não confirmado. Confira o local.",
                    "dispatch" or "verify" => "Encontro enviado, mas sem confirmação. Confira o local antes de repetir.",
                    "spawner" => "O jogo não posicionou o gerador a 5 m. Nenhum Pal solicitado.",
                    "group" => "Grupo do encontro indisponível. Nenhum Pal solicitado.",
                    "species" or "init" => "O jogo não inicializou a espécie selecionada.",
                    "position" => "Pal criado fora da posição prevista. Confira o local.",
                    "timeout" => "Nenhum Pal novo confirmado em 9 s. Confira o local antes de repetir.",
                    _ => "Geração não confirmada. Confira o local antes de repetir."
                });
            }
            return (false, "Sem resposta. Confira o local e se o UE4SS carregou TrainerWildPal v8.");
        }
    }
}

// Both files are shared by all trainer instances. Keep one writer for the entire batch.
internal sealed class WildPalChannel(string directory) : IDisposable
{
    private readonly FileStream _lease = new(Path.Combine(directory, "request.lock"), FileMode.OpenOrCreate,
        FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
    private readonly string _request = Path.Combine(directory, "request.txt");
    private readonly string _response = Path.Combine(directory, "result.txt");
    private string? _pending;

    internal void Send(string message)
    {
        ObjectDisposedException.ThrowIf(!_lease.CanWrite, this);
        var temp = _request + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, message);
            File.Move(temp, _request, true);
            _pending = message;
        }
        catch
        {
            File.Delete(temp);
            throw;
        }
    }

    internal string[]? ReadReply(string token)
    {
        if (!File.Exists(_response)) return null;
        string[] parts;
        try { parts = File.ReadAllText(_response).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries); }
        catch (IOException) { return null; }
        if (parts.Length < 2 || parts[0] != token || (parts[1] == "ok" && parts.Length < 5)) return null;
        _pending = null;
        return parts;
    }

    public void Dispose()
    {
        try
        {
            // Revoking a pending request stops the module before its next stage.
            if (_pending != null && File.ReadAllText(_request) == _pending) File.Delete(_request);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The module also enforces the request expiry.
        }
        finally { _pending = null; _lease.Dispose(); }
    }
}
