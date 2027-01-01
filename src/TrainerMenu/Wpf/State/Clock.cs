namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly CommandState _dayButton = new() { Text = "Deixar de dia", Enabled = false };
    private readonly CommandState _nightButton = new() { Text = "Deixar de noite", Enabled = false };
    private bool _changingTime;
    private bool _clockHeld;
    private readonly DesktopTimer _clockRenewal = new() { Interval = 3000 };
    private (int Process, ulong World) _clockContext;
    private long _clockGeneration;
    private Action? _clearClockDisplay;
    private Task? _renewalTask;
    private readonly CommandState _freezeTime = new() { Text = "Congelar tempo", Enabled = false };
    private readonly CommandState _resumeTime = new() { Text = "Retomar ciclo", Enabled = false };
    private readonly CommandState _applyHour = new() { Text = "Aplicar hora", Enabled = false };
    private readonly CommandState _readClock = new() { Text = "Consultar", Enabled = false };
    private readonly ChoiceState _hourPicker = new()
    {
        AccessibleName = "Hora personalizada",
        Enabled = false, BackColor = CardRaised, ForeColor = TextMain
    };

    private void RefreshClock()
    {
        var current = _session.CanChangeTime ? (_session.ProcessId, _session.GetMinimapWorld()) : default;
        if (current != _clockContext)
        {
            _clockGeneration++;
            _clockContext = current;
            _clockHeld = false;
            _clockRenewal.Stop();
            _clearClockDisplay?.Invoke();
        }
        EnableClock(_clockContext.World != 0 && !_changingTime);
    }

    private void EnableClock(bool enabled) =>
        _dayButton.Enabled = _nightButton.Enabled = _applyHour.Enabled =
        _readClock.Enabled = _hourPicker.Enabled = _freezeTime.Enabled = _resumeTime.Enabled = enabled;

    private void InitializeClock()
    {
        var status = new TextState { Text = "Disponível em mundo solo.", ForeColor = TextMuted };
        var clock = new TextState { Text = "--:--", ForeColor = TextMain };
        var period = new TextState { Text = "Última leitura", ForeColor = TextMuted };
        _hourPicker.Items.AddRange(Enumerable.Range(0, 24).Select(h => $"{h:00}:00").ToArray());
        _hourPicker.SelectedIndex = 12;
        _clockLabels = (clock, period, status);
        _clearClockDisplay = () =>
        {
            clock.Text = "--:--";
            period.Text = "Última leitura";
            period.ForeColor = status.ForeColor = TextMuted;
            status.Text = "Disponível em mundo solo.";
        };
        _dayButton.Click += async (_, _) => await ChangeTime("day");
        _nightButton.Click += async (_, _) => await ChangeTime("night");
        _readClock.Click += async (_, _) => await ChangeTime("read");
        _applyHour.Click += async (_, _) => await ChangeTime($"h{_hourPicker.SelectedIndex}");
        _freezeTime.Click += async (_, _) => await ChangeTime("freeze");
        _resumeTime.Click += async (_, _) => await ChangeTime("resume");
        _clockRenewal.Tick += async (_, _) =>
        {
            if (_changingTime || !_clockHeld || _renewalTask != null) return;
            _renewalTask = ChangeTime("keep");
            try { await _renewalTask; }
            finally { _renewalTask = null; }
        };

        async Task ChangeTime(string mode)
        {
            if (_changingTime || IsDisposed) return;
            var generation = _clockGeneration;
            RefreshClock();
            if (_clockContext.World == 0 || generation != _clockGeneration) return;
            try
            {
                if (mode != "keep")
                {
                    _changingTime = true;
                    EnableClock(false);
                    if (_renewalTask != null) await _renewalTask;
                    if (IsDisposed) return;
                    RefreshClock();
                    if (generation != _clockGeneration) return;
                    status.Text = "Conferindo o horário no jogo…";
                    status.ForeColor = TextMuted;
                }
                var result = await _session.ChangeTimeAsync(mode);
                if (IsDisposed) return;
                RefreshClock();
                if (generation != _clockGeneration) return;
                if (mode is "freeze" or "resume" or "keep")
                {
                    _clockHeld = result.Success && mode != "resume";
                    _clockRenewal.Enabled = _clockHeld;
                }
                status.Text = result.Success && _clockHeld ? result.Message + " · Congelado" :
                    mode == "keep" && !result.Success ? "Pausa não confirmada. Consulte o horário." : result.Message;
                if (result.Success && result.Message.Length >= 5 && result.Message[2] == ':')
                {
                    clock.Text = result.Message[..5];
                    period.Text = result.Message.Contains("Noite") ? "Noite" : "Dia";
                    period.ForeColor = Accent;
                    status.Text = _clockHeld ? "Tempo congelado" : "Última leitura do mundo";
                }
                status.ForeColor = result.Success ? Success : Warning;
            }
            finally
            {
                if (mode != "keep")
                {
                    _changingTime = false;
                    if (!IsDisposed) RefreshClock();
                }
            }
        }
    }
}
