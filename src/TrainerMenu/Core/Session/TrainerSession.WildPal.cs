namespace TrainerMenuExternal;

internal sealed partial class TrainerSession
{
    private bool _wildSpawnBusy;
    internal bool CanSpawnWildPal => !_wildSpawnBusy && !NoClipActive && !NoClipPending &&
        RegistryAvailable && _memory is { IsOpen: true } m && GameProfile.MatchesBuild(m) &&
        GameWorld.IsSolo(m, _gWorldStorage) && GetMinimapWorld() == _playerWorld;

    internal async Task<(bool Success, string Message)> SpawnWildPalAsync(string id, int level)
    {
        if (!CanSpawnWildPal || level is < 1 or > PalAttributeEditor.MaximumPalLevel ||
            !PalSpeciesNames.WildIds.Contains(id) || _memory is not { } m ||
            !TryGetPlayerComponents(out var pawn, out _, out _, out _, out _) || pawn != _player ||
            Path.GetDirectoryName(m.ExecutablePath) is not string folder)
            return (false, "Confira o personagem, o nível e o mundo solo.");
        var world = _playerWorld;
        var dir = Path.Combine(folder, "ue4ss", "Mods", "TrainerWildPal");
        var request = Path.Combine(dir, "request.txt");
        var response = Path.Combine(dir, "result.txt");
        var token = Guid.NewGuid().ToString("N");
        _wildSpawnBusy = true;
        try
        {
            if (!File.Exists(Path.Combine(dir, "Scripts", "main.lua")) ||
                !File.Exists(Path.Combine(dir, "species.txt")) ||
                !File.Exists(Path.Combine(dir, "enabled.txt")))
                return (false, "Instale o TrainerWildPal e reinicie o jogo.");
            var expiry = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 9;
            var temp = request + "." + token + ".tmp";
            File.WriteAllText(temp, FormattableString.Invariant($"wild6 {world} {pawn} {id} {level} {expiry} {token}"));
            File.Move(temp, request, true);
            for (var i = 0; i < 100; i++)
            {
                await Task.Delay(100);
                if (_memory != m || !HasPlayer || pawn != _player || GetMinimapWorld() != world ||
                    !GameWorld.IsSolo(m, _gWorldStorage))
                    return (false, "A sessão mudou. Confira o local antes de repetir.");
                if (!File.Exists(response)) continue;
                string[] parts;
                try { parts = File.ReadAllText(response).Split(' '); }
                catch (IOException) { continue; }
                if (parts.Length < 2 || parts[0] != token) continue;
                if (parts is [_, "ok", var species, var rank, var distance] && species == id &&
                    int.TryParse(rank, out var actual) && actual == level &&
                    int.TryParse(distance, out var cm) && cm is >= 475 and <= 525)
                    return (true, $"{PalSpeciesNames.GetDisplayName(id)} · Nv. {level} · {cm / 100m:0.00} m à frente.");
                return (false, parts[1] switch
                {
                    "ground" => "Fique a pé no chão, com o NoClip desligado.",
                    "session" => "Personagem indisponível. Confira o mundo solo.",
                    "spawner" => "O jogo não posicionou o gerador a 5 m. Nenhum Pal solicitado.",
                    "group" => "Grupo do encontro indisponível. Nenhum Pal solicitado.",
                    "species" or "init" => "O jogo não inicializou a espécie selecionada.",
                    "position" => "Pal criado fora da posição prevista. Confira o local.",
                    "timeout" => "Nenhum Pal novo confirmado em 9 s. Confira o local antes de repetir.",
                    _ => "Geração não confirmada. Confira o local antes de repetir."
                });
            }
            return (false, "Sem resposta. Confira o local e se o UE4SS carregou TrainerWildPal v6.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return (false, "Falha de comunicação com o TrainerWildPal.");
        }
        finally { _wildSpawnBusy = false; }
    }
}
