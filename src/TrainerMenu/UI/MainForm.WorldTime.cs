namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly PremiumButton _dayButton = new() { Text = "Deixar de dia", Enabled = false };
    private readonly PremiumButton _nightButton = new() { Text = "Deixar de noite", Enabled = false };
    private bool _changingTime;
    private bool _clockHeld;
    private readonly DesktopTimer _clockRenewal = new() { Interval = 3000 };
    private (int Process, ulong World) _clockContext;
    private long _clockGeneration;
    private Action? _clearClockDisplay;
    private Task? _renewalTask;
    private readonly PremiumButton _freezeTime = new() { Text = "Congelar tempo", Enabled = false };
    private readonly PremiumButton _resumeTime = new() { Text = "Retomar ciclo", Enabled = false };
    private readonly PremiumButton _applyHour = new() { Text = "Aplicar hora", Enabled = false };
    private readonly PremiumButton _readClock = new() { Text = "Consultar", Enabled = false };
    private readonly AmberFilter _hourPicker = new()
    {
        AccessibleName = "Hora personalizada", DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat, Enabled = false, BackColor = CardRaised, ForeColor = TextMain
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

    partial void CaptureClock(Label clock, Label period, Label status);
    private Control BuildWorldTimeCard()
    {
        var card = CreateCategoryCard("Horário do mundo", "Ajuste ou pause o ciclo de dia e noite.", "06");
        var status = MakeLabel("Disponível em mundo solo.", 8.5F, FontStyle.Regular, TextMuted);
        status.SetBounds(18, 263, 330, 42);
        var clock = MakeLabel("--:--", 24F, FontStyle.Bold, TextMain);
        clock.SetBounds(18, 69, 140, 46);
        var period = MakeLabel("Última leitura", 10F, FontStyle.Regular, TextMuted);
        CaptureClock(clock, period, status);
        period.SetBounds(162, 84, 142, 25);
        card.Controls.AddRange([clock, period]);
        status.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        StyleSecondaryButton(_dayButton);
        StyleSecondaryButton(_nightButton);
        StyleSecondaryButton(_applyHour);
        StyleSecondaryButton(_readClock);
        StylePrimaryButton(_freezeTime);
        StyleSecondaryButton(_resumeTime);
        _hourPicker.Items.AddRange(Enumerable.Range(0, 24).Select(h => $"{h:00}:00").ToArray());
        _hourPicker.SelectedIndex = 12;
        card.Controls.AddRange([_dayButton, _nightButton, _applyHour, _readClock, _hourPicker, _freezeTime, _resumeTime, status]);
        SetTabSequence(_dayButton, _nightButton, _hourPicker, _applyHour, _freezeTime, _resumeTime, _readClock);
        void Arrange()
        {
            int margin = card.LogicalToDeviceUnits(18), gap = card.LogicalToDeviceUnits(10);
            int width = Math.Max(1, (card.ClientSize.Width - 2 * margin - gap) / 2);
            _dayButton.SetBounds(margin, card.LogicalToDeviceUnits(126), width, card.LogicalToDeviceUnits(36));
            _nightButton.Bounds = _dayButton.Bounds with { X = margin + width + gap };
            _applyHour.Bounds = _nightButton.Bounds with { Y = card.LogicalToDeviceUnits(172) };
            _hourPicker.SetBounds(margin, _applyHour.Top + (_applyHour.Height - _hourPicker.Height) / 2, width, _hourPicker.Height);
            _freezeTime.Bounds = _dayButton.Bounds with { Y = card.LogicalToDeviceUnits(218) };
            _resumeTime.Bounds = _nightButton.Bounds with { Y = _freezeTime.Top };
            _readClock.Bounds = _applyHour.Bounds with { Y = card.LogicalToDeviceUnits(264), Width = card.LogicalToDeviceUnits(106), X = _applyHour.Right - card.LogicalToDeviceUnits(106) };
            status.Width = Math.Max(1, _readClock.Left - gap - margin);
        }
        card.SizeChanged += (_, _) => Arrange();
        Arrange();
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

        card.Disposed += (_, _) => _clockRenewal.Dispose();
        _clockRenewal.Tick += async (_, _) =>
        {
            if (_changingTime || !_clockHeld || _renewalTask != null) return;
            _renewalTask = ChangeTime("keep");
            try { await _renewalTask; }
            finally { _renewalTask = null; }
        };
        return card;

        async Task ChangeTime(string mode)
        {
            if (_changingTime || card.IsDisposed) return;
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
                    if (card.IsDisposed) return;
                    RefreshClock();
                    if (generation != _clockGeneration) return;
                    status.Text = "Conferindo o horário no jogo…";
                    status.ForeColor = TextMuted;
                }
                var result = await _session.ChangeTimeAsync(mode);
                if (card.IsDisposed) return;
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
                    if (!card.IsDisposed) RefreshClock();
                }
            }
        }
    }
}
