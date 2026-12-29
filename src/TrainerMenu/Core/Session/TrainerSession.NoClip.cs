namespace TrainerMenuExternal;

internal sealed partial class TrainerSession
{
    private NoClipLink? _noClip;
    internal decimal NoClipTurbo { get; set; } = NoClipLink.DefaultTurbo;
    internal bool NoClipActive => _noClip?.Active == true;
    internal bool NoClipPending => _noClip?.Pending == true;
    internal string NoClipStatus { get; private set; } = "";
    internal bool CanNoClip => !WildSpawnBusy && RegistryAvailable && _memory is { IsOpen: true } memory &&
        GameProfile.MatchesBuild(memory) && GameWorld.IsSolo(memory, _gWorldStorage) &&
        GetMinimapWorld() == _playerWorld;

    internal void ToggleNoClip(bool returnToStart = false)
    {
        if (NoClipPending) return;
        if (_noClip != null)
        {
            _noClip.Stop(returnToStart, Environment.TickCount64);
            NoClipStatus = _noClip.Status;
            return;
        }
        if (returnToStart || !CanNoClip || _memory is not { } memory ||
            !TryGetPlayerComponents(out var pawn, out _, out _, out var movement, out _) ||
            pawn != _player || movement != _movementComponent ||
            Path.GetDirectoryName(memory.ExecutablePath) is not string folder)
        {
            NoClipStatus = "Conecte ao personagem em mundo solo.";
            return;
        }

        var dir = Path.Combine(folder, "ue4ss", "Mods", "TrainerNoClip");
        if (!File.Exists(Path.Combine(dir, "Scripts", "main.lua")))
        {
            NoClipStatus = "Instale o TrainerNoClip e reinicie o jogo.";
            return;
        }
        var link = new NoClipLink(dir, _playerWorld, pawn) { Turbo = NoClipTurbo };
        link.Start(Environment.TickCount64);
        NoClipStatus = link.Status;
        if (!link.Finished) _noClip = link;
    }

    internal void RefreshNoClip()
    {
        if (_noClip is not { } link) return;
        if (!CanNoClip || !link.Matches(_playerWorld, _player))
        {
            ReleaseNoClip();
            return;
        }
        link.Turbo = NoClipTurbo;
        link.Poll(Environment.TickCount64);
        NoClipStatus = link.Status;
        if (link.Finished) _noClip = null;
    }

    private void ReleaseNoClip()
    {
        _noClip?.Abandon();
        _noClip = null;
        NoClipStatus = "";
    }
}

// Only a confirmed activation can be renewed. A timed-out request never restarts flight.
internal sealed class NoClipLink(string directory, ulong world, ulong pawn)
{
    internal const decimal MinTurbo = 1, DefaultTurbo = 2, MaxTurbo = 50;
    private int _requestedPercent = (int)(DefaultTurbo * 100);
    private int _sentPercent;
    internal decimal Turbo
    {
        get => _requestedPercent / 100m;
        set => _requestedPercent = (int)decimal.Round(Math.Clamp(value, MinTurbo, MaxTurbo) * 100m,
            0, MidpointRounding.AwayFromZero);
    }
    private readonly string _lease = Guid.NewGuid().ToString("N");
    private readonly string _request = Path.Combine(directory, "request.txt");
    private readonly string _response = Path.Combine(directory, "result.txt");
    private string _mode = "";
    private int _sequence;
    private long _deadline;
    private long _renewAt;
    private bool _waiting;

    internal bool Active { get; private set; }
    internal bool Finished { get; private set; }
    internal bool Pending => _waiting && _mode != "keep";
    internal string Status { get; private set; } = "";
    internal bool Matches(ulong currentWorld, ulong currentPawn) => currentWorld == world && currentPawn == pawn;
    internal void Start(long now) => Send("start", now);
    internal void Stop(bool back, long now) => Send(back ? "back" : "off", now);
    internal void Abandon()
    {
        if (!Finished && _mode is ("start" or "keep")) Send("back", Environment.TickCount64);
    }

    private void Send(string mode, long now)
    {
        _mode = mode;
        _sequence++;
        var expiry = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 5;
        var temp = _request + "." + _lease + ".tmp";
        try
        {
            // Integer hundredths keep the wire format independent of the Windows locale.
            _sentPercent = _requestedPercent;
            var message = FormattableString.Invariant($"{world} {pawn} {mode} {expiry} {_lease} {_sequence}");
            if (mode is "start" or "keep") message += FormattableString.Invariant($" {_sentPercent}");
            File.WriteAllText(temp, message);
            File.Move(temp, _request, true);
            _waiting = true;
            _deadline = now + 3500;
            if (mode != "keep") Status = mode == "start" ? "Aguardando o jogo…" : "Restaurando movimento…";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Finish("Falha de comunicação. Confira o TrainerNoClip.");
        }
    }

    internal void Poll(long now)
    {
        if (Finished) return;
        if (_waiting && now >= _deadline)
        {
            Abandon();
            Finish("Sem confirmação. Reinicie o jogo com o TrainerNoClip v3.");
            return;
        }
        try
        {
            if (File.Exists(_response) && File.ReadAllText(_response).Split(' ') is [var key, var sequence, var result] &&
                key == _lease && int.TryParse(sequence, out var number) && number == _sequence)
            {
                if (result == FormattableString.Invariant($"active:{_sentPercent}") && _mode is ("start" or "keep"))
                {
                    if (_waiting)
                    {
                        _renewAt = now + 1200;
                        Active = true;
                        _waiting = false;
                        Status = $"Ativo · Turbo {_sentPercent / 100m:0.##}× confirmado.";
                    }
                }
                else
                {
                    Finish(result switch
                    {
                        "off" => "Colisão e movimento restaurados.",
                        "back" => "De volta ao ponto de partida.",
                        "ground" => "Fique a pé e no chão para ativar.",
                        "busy" => "NoClip já está em uso por outra sessão.",
                        "expired" => "NoClip interrompido. Confira o personagem.",
                        _ => "Sem confirmação. Confira o personagem e o UE4SS."
                    });
                }
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            if (!_waiting && now >= _renewAt)
            {
                Abandon();
                Finish("Sem comunicação. Confira o personagem.");
            }
            return;
        }
        if (!Finished && Active && !_waiting && (now >= _renewAt || _requestedPercent != _sentPercent))
            Send("keep", now);
    }

    private void Finish(string message)
    {
        Active = _waiting = false;
        Finished = true;
        Status = message;
    }
}
