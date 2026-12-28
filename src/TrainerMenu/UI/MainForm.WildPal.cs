namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private sealed record WildSpecies(string Id)
    {
        public override string ToString() => PalSpeciesNames.GetDisplayName(Id);
    }

    private readonly AmberFilter _wildSpecies = new()
    {
        AccessibleName = "Espécie selvagem", DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat, BackColor = CardRaised, ForeColor = TextMain, MaxDropDownItems = 12
    };
    private readonly NumberStepper _wildLevel = new("Nível do Pal selvagem", 1, PalAttributeEditor.MaximumPalLevel, 10);
    private readonly PremiumButton _wildGenerate = new() { Text = "Gerar Pal", Enabled = false };
    private bool _generatingWildPal;

    private Control BuildWildPalCard()
    {
        var card = CreateCategoryCard("Gerador de Pals selvagens", "Experimental · Mundo solo · 5 m à frente", "04");
        var species = MakeLabel("Espécie", 9F, FontStyle.Bold, TextMuted);
        var level = MakeLabel("Nível", 9F, FontStyle.Bold, TextMuted);
        var status = MakeLabel("Fique a pé em área aberta, com o NoClip desligado.", 9F, FontStyle.Regular, TextMuted);
        var options = PalSpeciesNames.WildIds.Select(id => new WildSpecies(id))
            .OrderBy(item => item.ToString(), StringComparer.CurrentCultureIgnoreCase).ToArray();
        _wildSpecies.Items.AddRange(options);
        _wildSpecies.SelectedIndex = Array.FindIndex(options, item => item.Id == "SheepBall");
        StylePrimaryButton(_wildGenerate);
        card.Controls.AddRange([species, level, _wildSpecies, _wildLevel, _wildGenerate, status]);
        card.SizeChanged += (_, _) => LayoutFields();
        LayoutFields();
        _wildGenerate.Click += async (_, _) =>
        {
            if (_generatingWildPal || _travelBusy || _wildSpecies.SelectedItem is not WildSpecies selected) return;
            _generatingWildPal = true;
            _wildGenerate.Enabled = _wildSpecies.Enabled = _wildLevel.Enabled = false;
            status.Text = "Aguardando confirmação do jogo…";
            status.ForeColor = TextMuted;
            try
            {
                var result = await _session.SpawnWildPalAsync(selected.Id, (int)_wildLevel.Value);
                if (card.IsDisposed) return;
                status.Text = result.Message;
                status.ForeColor = result.Success ? Success : Warning;
                await Task.Delay(2000);
            }
            finally
            {
                _generatingWildPal = false;
                if (!card.IsDisposed)
                {
                    _wildSpecies.Enabled = _wildLevel.Enabled = true;
                    RefreshWildPal();
                }
            }
        };
        return card;

        void LayoutFields()
        {
            int D(int n) => card.LogicalToDeviceUnits(n);
            var width = Math.Max(1, card.ClientSize.Width - D(36));
            species.SetBounds(D(18), D(76), width, D(20));
            _wildSpecies.SetBounds(D(18), D(100), width, _wildSpecies.PreferredHeight);
            level.SetBounds(D(18), D(140), width, D(20));
            _wildLevel.SetBounds(D(18), D(164), width, D(34));
            _wildGenerate.SetBounds(D(18), D(212), width, D(36));
            status.SetBounds(D(18), D(254), width, D(50));
        }
    }

    private void RefreshWildPal() =>
        _wildGenerate.Enabled = !_generatingWildPal && !_travelBusy && _session.CanSpawnWildPal;
}
