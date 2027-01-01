namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly CommandState _noClipToggle = new() { Text = "Ativar NoClip", Enabled = false };
    private readonly CommandState _noClipReturn = new() { Text = "Voltar à origem", Enabled = false };
    private readonly TextState _noClipHint = new();
    private readonly NumberState _noClipTurbo = new("Turbo do NoClip (Shift)", NoClipLink.MinTurbo,
        NoClipLink.MaxTurbo, NoClipLink.DefaultTurbo, 0.25m, 2);
    private readonly TextState _noClipTurboInfo = new TextState { Text = "1× a 50× · Enter para aplicar", ForeColor = TextMuted };
    private static NumberState CreateMovementInput(string accessibleName) =>
        new(accessibleName, 1, MovementMultiplier.Maximum, 2, 0.5M, 1) { Enabled = false };
    private static float ExperienceRate(NumberState input, ToggleState maximum) =>
        maximum.Checked ? float.PositiveInfinity : (float)input.Value;

    private (float Player, float Team) GetExperienceRates()
    {
        var combinedExp = _experienceMultiplierSwitch.Checked
            ? ExperienceRate(_experienceMultiplierInput, _maximumExperience) : 1f;
        var playerRate = _playerExperienceSwitch.Checked ? ExperienceRate(_playerExperienceInput, _maximumPlayerExperience) : combinedExp;
        var teamRate = _partyExperienceSwitch.Checked ? ExperienceRate(_partyExperienceInput, _maximumPartyExperience) : combinedExp;
        return (playerRate, teamRate);
    }

    private void InitializePlayer()
    {
        _palCareSwitch.ShowDescription = true;
        _recoverPlayerNeedsButton.Text = "Recuperar vida e fome";
        _recoverPlayerNeedsButton.Enabled = false;
        _playerNeedsStatus.Text = "Disponível para o personagem em mundo solo.";
        _resourceEspFilter.Items.AddRange(ResourceEspCatalog.Options.Cast<object>().ToArray());
        _resourceEspFilter.SelectedItem = ResourceEspCatalog.All;
        _reviveDownedPalsButton.Text = "Reviver Pals caídos";
        _reviveDownedPalsButton.Enabled = false;
        _technologyPointsCurrent.Text = "Atual: —";
        _ancientTechnologyPointsCurrent.Text = "Atual: —";
        _technologyPointsStatus.Text = "Leia os saldos antes de definir os novos valores.";
        _readTechnologyPointsButton.Text = "Ler saldos";
        _applyTechnologyPointsButton.Text = "Aplicar saldos";
        void SetRate(FeatureState toggle, NumberState input, ToggleState maximum)
        {
            maximum.Text = "Máximo por ganho";
            maximum.AccessibleName = $"EXP máxima: {toggle.AccessibleName ?? input.AccessibleName}";
            toggle.ShowDescription = true;
            maximum.CheckedChanged += (_, _) =>
            {
                if (maximum.Checked && toggle.Enabled)
                    toggle.Checked = true;
                input.Enabled = toggle.Enabled && !maximum.Checked;
            };
        }
        SetRate(_experienceMultiplierSwitch, _experienceMultiplierInput, _maximumExperience);
        SetRate(_playerExperienceSwitch, _playerExperienceInput, _maximumPlayerExperience);
        SetRate(_partyExperienceSwitch, _partyExperienceInput, _maximumPartyExperience);
        _noClipToggle.AccessibleName = "NoClip · voo sem colisão";
        _noClipReturn.AccessibleName = "Desativar NoClip e voltar ao ponto de partida";
        _noClipToggle.Click += (_, _) => Toggle(false);
        _noClipReturn.Click += (_, _) => Toggle(true);
        void Toggle(bool back)
        {
            _session.NoClipTurbo = _noClipTurbo.Value;
            _session.ToggleNoClip(back);
            RefreshNoClipControls();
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

    private bool NoClipBlocksTravel(TextState status)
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
