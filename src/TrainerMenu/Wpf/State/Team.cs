namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    private void InitializeTeam()
    {
        _attributePalSelector.EmptyText = "Selecione um Pal da equipe";
        _refreshAttributePalsButton.Text = "Atualizar lista";
        _palAttributesStatus.Text = "Nível e EXP são campos separados. Conecte em mundo solo e escolha valores compatíveis.";
        _applyPalAttributesButton.Text = "Aplicar alterações";
        _applyPalAttributesButton.Enabled = false;
        foreach (var currentValue in new[] { _palLevelCurrent, _palExperienceCurrent, _palHpTalentCurrent, _palMeleeTalentCurrent, _palShotTalentCurrent, _palDefenseTalentCurrent, _palStarsCurrent })
            currentValue.Text = "—";
        _palSelector.EmptyText = "Selecione um Pal da equipe";
        _refreshPalsButton.Text = "Atualizar lista";
        _workEditorStatus.Text = "Conecte ao Palworld para carregar sua equipe.";
        _applyWorkButton.Text = "Aplicar alterações";
        for (var i = 0; i < WorkSuitabilityCatalog.Items.Count; i++)
        {
            var current = new TextState { Text = "—", ForeColor = TextMuted };
            var input = new NumberState(WorkSuitabilityCatalog.Items[i].Name, 0, 10) { Enabled = false };
            _workCurrentLabels.Add(current);
            _workLevelInputs.Add(input);
        }
    }
    private void ApplyWorkSuitabilities()
    {
        if (_selectedWorkPal is not { } selected)
        {
            _workEditorStatus.Text = "Selecione um Pal da equipe antes de aplicar as altera\u00e7\u00f5es.";
            _workEditorStatus.ForeColor = Warning;
            return;
        }

        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _workEditorStatus.Text = "O personagem n\u00e3o est\u00e1 dispon\u00edvel. Conecte ao mundo e atualize a equipe.";
            _workEditorStatus.ForeColor = Warning;
            return;
        }

        var ranks = _workLevelInputs.Select(input => decimal.ToInt32(input.Value)).ToArray();
        _refreshPalsButton.Enabled = false;
        try
        {
            if (!_session.ApplyWorkSuitability(selected, ranks))
            {
                _workEditorStatus.Text = _session.WorkSuitabilityStatus;
                _workEditorStatus.ForeColor = Warning;
                return;
            }

            var appliedStatus = _session.WorkSuitabilityStatus;
            RequestPalList();
            _workEditorStatus.Text = appliedStatus;
            _workEditorStatus.ForeColor = Success;
        }
        catch (Exception exception)
        {
            _workEditorStatus.Text = $"Erro ao aplicar as aptid\u00f5es: {exception.Message}";
            _workEditorStatus.ForeColor = Warning;
        }
        finally
        {
            UpdateWorkApplyButton();
            _refreshPalsButton.Enabled = _session.IsAttached && _session.RegistryAvailable;
        }
    }

    private void UpdateWorkEditorSelection(WorkSuitabilityPal? selected)
    {
        _selectedWorkPal = selected;
        for (var index = 0; index < _workLevelInputs.Count; index++)
        {
            var input = _workLevelInputs[index];
            if (selected is null)
            {
                _workCurrentLabels[index].Text = "-";
                input.Minimum = 0;
                input.Value = 0;
                input.Enabled = false;
                continue;
            }

            var current = Math.Clamp(selected.WorkLevels[index], 0, 10);
            var minimum = Math.Clamp(selected.MinimumLevel(index), 0, current);
            if (!selected.WorkAvailable[index])
            {
                _workCurrentLabels[index].Text = "—";
                input.Minimum = 0;
                input.Value = 0;
                input.Enabled = false;
                continue;
            }
            _workCurrentLabels[index].Text = $"{current}  ->";
            input.Minimum = minimum;
            input.Value = Math.Clamp(current, minimum, 10);
            input.Enabled = true;
        }
        UpdateWorkApplyButton();
    }

    private void UpdateWorkApplyButton()
    {
        var canApply = _session.IsAttached && _session.RegistryAvailable && _selectedWorkPal is not null;
        _applyWorkButton.Enabled = canApply;
        _applyWorkButton.BackColor = canApply ? Accent : CardRaised;
        _applyWorkButton.ForeColor = canApply ? Background : TextMuted;
    }


    private void RequestAttributePalList()
    {
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            SetPalAttributesStatus("Conecte o trainer ao personagem em um mundo solo antes de atualizar.", Warning);
            return;
        }

        var previousAddress = _selectedAttributePal?.Address;
        _refreshAttributePalsButton.Enabled = false;
        try
        {
            if (!_session.TryListTeamPals(out var pals))
            {
                _attributePalSelector.Items.Clear();
                SelectAttributePal(null);
                SetPalAttributesStatus(_session.WorkSuitabilityStatus, Warning);
                return;
            }

            var list = pals.ToList();
            _attributePalSelector.BeginUpdate();
            try
            {
                _attributePalSelector.Items.Clear();
                foreach (var pal in list)
                    _attributePalSelector.Items.Add(pal);
                var restoreIndex = previousAddress is null ? -1 : list.FindIndex(pal => pal.Address == previousAddress);
                _attributePalSelector.SelectedIndex = restoreIndex >= 0 ? restoreIndex : list.Count > 0 ? 0 : -1;
            }
            finally
            {
                _attributePalSelector.EndUpdate();
            }

            SelectAttributePal(_attributePalSelector.SelectedItem as WorkSuitabilityPal);
            if (list.Count == 0)
                SetPalAttributesStatus("Nenhum Pal da equipe foi encontrado.", Warning);
        }
        catch (Exception exception)
        {
            _attributePalSelector.Items.Clear();
            SelectAttributePal(null);
            SetPalAttributesStatus($"Erro ao atualizar a equipe: {exception.Message}", Warning);
        }
        finally
        {
            _refreshAttributePalsButton.Enabled = _session.IsAttached && _session.RegistryAvailable;
        }
    }

    private void SelectAttributePal(WorkSuitabilityPal? selected)
    {
        _selectedAttributePal = selected;
        _palAttributeValuesLoaded = false;
        SetPalAttributeInputsEnabled(false);
        if (selected is null)
        {
            SetPalAttributeCurrentLabels(null);
            UpdatePalAttributesApplyButton();
            return;
        }

        try
        {
            if (!_session.TryReadPalAttributes(selected, out var values))
            {
                SetPalAttributeCurrentLabels(null);
                SetPalAttributesStatus(_session.PalAttributeStatus, Warning);
                UpdatePalAttributesApplyButton();
                return;
            }

            _palLevelInput.Value = values.Level;
            _palExperienceInput.Value = values.Experience;
            _palHpTalentInput.Value = values.Hp;
            _palMeleeTalentInput.Value = values.Melee;
            _palShotTalentInput.Value = values.Shot;
            _palDefenseTalentInput.Value = values.Defense;
            _palStarsInput.Value = values.Stars ?? 0;
            SetPalAttributeCurrentLabels(values);
            SetPalAttributeInputsEnabled(true);
            _palStarsInput.Enabled = values.Stars.HasValue;
            _palAttributeValuesLoaded = true;
            SetPalAttributesStatus(_session.PalAttributeStatus, TextMuted);
        }
        catch (Exception exception)
        {
            SetPalAttributeCurrentLabels(null);
            SetPalAttributesStatus($"Erro ao ler os atributos: {exception.Message}", Warning);
        }
        UpdatePalAttributesApplyButton();
    }

    private void ApplyPalAttributes()
    {
        if (_selectedAttributePal is not { } selected || !_session.IsAttached || !_session.HasPlayer)
        {
            SetPalAttributesStatus("Selecione um Pal da equipe e conecte ao mundo solo.", Warning);
            return;
        }

        _applyPalAttributesButton.Enabled = false;
        try
        {
            var target = new PalAttributeValues(
                decimal.ToByte(_palLevelInput.Value),
                decimal.ToInt64(_palExperienceInput.Value),
                decimal.ToByte(_palHpTalentInput.Value),
                decimal.ToByte(_palMeleeTalentInput.Value),
                decimal.ToByte(_palShotTalentInput.Value),
                decimal.ToByte(_palDefenseTalentInput.Value),
                _palStarsInput.Enabled ? decimal.ToByte(_palStarsInput.Value) : null);
            if (!_session.ApplyPalAttributes(selected, target))
            {
                SetPalAttributesStatus(_session.PalAttributeStatus, Warning);
                return;
            }

            SelectAttributePal(selected);
            SetPalAttributesStatus(_session.PalAttributeStatus, Success);
        }
        catch (Exception exception)
        {
            SetPalAttributesStatus($"Erro ao aplicar os atributos: {exception.Message}", Warning);
        }
        finally
        {
            UpdatePalAttributesApplyButton();
        }
    }

    private void SetPalAttributeInputsEnabled(bool enabled)
    {
        _palLevelInput.Enabled = _session.RegistryAvailable && enabled;
        _palExperienceInput.Enabled = _session.RegistryAvailable && enabled;
        _palHpTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palMeleeTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palShotTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palDefenseTalentInput.Enabled = _session.RegistryAvailable && enabled;
        _palStarsInput.Enabled = _session.RegistryAvailable && enabled;
    }

    private void SetPalAttributeCurrentLabels(PalAttributeValues? values)
    {
        _palLevelCurrent.Text = values is { } value ? value.Level.ToString() : "—";
        _palExperienceCurrent.Text = values is { } exp ? exp.Experience.ToString("N0") : "—";
        _palHpTalentCurrent.Text = values is { } hp ? hp.Hp.ToString() : "—";
        _palMeleeTalentCurrent.Text = values is { } melee ? melee.Melee.ToString() : "—";
        _palShotTalentCurrent.Text = values is { } shot ? shot.Shot.ToString() : "—";
        _palDefenseTalentCurrent.Text = values is { } defense ? defense.Defense.ToString() : "—";
        _palStarsCurrent.Text = values?.Stars is { } stars ? stars.ToString() : "—";
    }

    private void SetPalAttributesStatus(string message, Color color)
    {
        _palAttributesStatus.Text = message;
        _palAttributesStatus.ForeColor = color;
    }

    private void UpdatePalAttributesApplyButton()
    {
        var enabled = _session.IsAttached && _session.RegistryAvailable && _selectedAttributePal is not null && _palAttributeValuesLoaded;
        _applyPalAttributesButton.Enabled = _session.RegistryAvailable && enabled;
        _applyPalAttributesButton.BackColor = enabled ? Accent : CardRaised;
        _applyPalAttributesButton.ForeColor = enabled ? Background : TextMuted;
    }

}
