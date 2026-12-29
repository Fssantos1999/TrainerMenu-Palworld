namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly PremiumButton _noClipToggle = new() { Text = "Ativar NoClip", Enabled = false };
    private readonly PremiumButton _noClipReturn = new() { Text = "Voltar à origem", Enabled = false };
    private readonly Label _noClipHint = MakeLabel("", 8.5F, FontStyle.Regular, TextMuted);
    private readonly NumberStepper _noClipTurbo = new("Turbo do NoClip (Shift)", NoClipLink.MinTurbo,
        NoClipLink.MaxTurbo, NoClipLink.DefaultTurbo, 0.25m, 2);
    private readonly Label _noClipTurboInfo = MakeLabel("1× a 50× · Enter para aplicar", 8F, FontStyle.Regular, TextMuted);

    private void AddNoClipControls(Control card)
    {
        var divider = new Panel { BackColor = Border };
        var keys = MakeLabel("WASD · PgUp sobe · PgDn desce", 8.5F, FontStyle.Regular, TextMuted);
        var turboLabel = MakeLabel("Turbo · Shift (×)", 9F, FontStyle.Bold, TextMain);
        StylePrimaryButton(_noClipToggle);
        StyleSecondaryButton(_noClipReturn);
        _noClipToggle.AccessibleName = "NoClip · voo sem colisão";
        _noClipReturn.AccessibleName = "Desativar NoClip e voltar ao ponto de partida";
        _noClipToggle.Click += (_, _) => Toggle(false);
        _noClipReturn.Click += (_, _) => Toggle(true);
        card.Controls.AddRange([divider, keys, turboLabel, _noClipTurbo, _noClipTurboInfo,
            _noClipToggle, _noClipReturn, _noClipHint]);
        card.SizeChanged += (_, _) => LayoutControls();
        LayoutControls();

        void Toggle(bool back)
        {
            _session.NoClipTurbo = _noClipTurbo.Value;
            _session.ToggleNoClip(back);
            RefreshNoClipControls();
        }

        void LayoutControls()
        {
            int D(int pixels) => card.LogicalToDeviceUnits(pixels);
            var left = _speedInput.Left;
            var top = _speedInput.Bottom + D(12);
            var width = _jumpInput.Right - left;
            divider.SetBounds(left, top, width, 1);
            turboLabel.SetBounds(left, top + D(8), _speedInput.Width, D(20));
            _noClipTurboInfo.SetBounds(left, turboLabel.Bottom, _speedInput.Width, D(30));
            _noClipTurbo.SetBounds(_jumpInput.Left, top + D(13), _jumpInput.Width, D(32));
            _noClipToggle.SetBounds(left, _noClipTurboInfo.Bottom + D(4), _speedInput.Width, D(34));
            _noClipReturn.SetBounds(_jumpInput.Left, _noClipToggle.Top, _jumpInput.Width, _noClipToggle.Height);
            keys.SetBounds(left, _noClipToggle.Bottom + D(6), width, D(20));
            _noClipHint.SetBounds(left, keys.Bottom, width, D(34));
        }
    }

    private void RefreshNoClipControls()
    {
        _session.NoClipTurbo = _noClipTurbo.Value;
        var fast = _noClipTurbo.Value >= 10m;
        _noClipTurboInfo.ForeColor = fast ? Warning : TextMuted;
        _noClipTurboInfo.Text = fast ? "O terreno pode demorar a carregar." : "1× a 50× · Enter para aplicar";
        _session.RefreshNoClip();
        var active = _session.NoClipActive;
        var ready = !_travelBusy && !_session.NoClipPending && _session.CanNoClip;
        _noClipToggle.Enabled = ready;
        _noClipToggle.Text = active ? "Desativar NoClip" : "Ativar NoClip";
        _noClipReturn.Enabled = active && ready;
        _noClipHint.ForeColor = active ? Success : TextMuted;
        _noClipHint.Text = _session.NoClipStatus.Length > 0 ? _session.NoClipStatus :
            "Voo sem colisão · Somente a pé em mundo solo.";
    }

    private bool NoClipBlocksTravel(Label status)
    {
        if (_session.WildSpawnBusy)
        {
            status.Text = "Aguarde a confirmação do Gerador de Pals antes de viajar.";
            status.ForeColor = Warning;
            return true;
        }
        if (!_session.NoClipActive && !_session.NoClipPending) return false;
        status.Text = "Desative o NoClip em Personagem antes de viajar.";
        status.ForeColor = Warning;
        return true;
    }
}
