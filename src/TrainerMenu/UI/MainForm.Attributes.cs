using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

    private Control BuildPalAttributesPage()
    {
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 4,
            BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 420));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        var heading = PageHeading("EQUIPE", "Atributos dos Pals", "Compare os valores atuais com os novos antes de aplicar as alterações.");
        layout.Controls.Add(heading, 0, 0);

        var picker = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Margin = new Padding(0, 0, 0, 10) };
        var palLabel = MakeLabel("PAL DA EQUIPE", 8, FontStyle.Bold, Accent);
        palLabel.SetBounds(18, 10, 180, 17);
        picker.Controls.Add(palLabel);
        _attributePalSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        _attributePalSelector.FlatStyle = FlatStyle.Flat;
        _attributePalSelector.DrawMode = DrawMode.OwnerDrawFixed;
        _attributePalSelector.ItemHeight = 26;
        _attributePalSelector.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _attributePalSelector.BackColor = CardRaised;
        _attributePalSelector.ForeColor = TextMain;
        _attributePalSelector.IntegralHeight = false;
        _attributePalSelector.DropDownHeight = 260;
        _attributePalSelector.DrawItem += (_, e) =>
        {
            using var backgroundBrush = new SolidBrush((e.State & DrawItemState.Selected) == DrawItemState.Selected ? Color.FromArgb(57, 47, 79) : CardRaised);
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
            var text = e.Index < 0 ? "Selecione um Pal da equipe" : _attributePalSelector.Items[e.Index]?.ToString() ?? string.Empty;
            TextRenderer.DrawText(e.Graphics, text, _attributePalSelector.Font, Rectangle.Inflate(e.Bounds, -10, 0),
                e.Index < 0 ? TextMuted : TextMain, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        _attributePalSelector.SetBounds(18, 34, 360, 34);
        picker.Controls.Add(_attributePalSelector);
        _refreshAttributePalsButton.Text = "Atualizar lista";
        _refreshAttributePalsButton.SetBounds(390, 34, 136, 34);
        StyleSecondaryButton(_refreshAttributePalsButton);
        picker.Controls.Add(_refreshAttributePalsButton);
        picker.SizeChanged += (_, _) =>
        {
            _attributePalSelector.Width = Math.Max(180, picker.ClientSize.Width - _refreshAttributePalsButton.Width - 60);
            _refreshAttributePalsButton.Left = _attributePalSelector.Right + 12;
        };
        layout.Controls.Add(picker, 0, 1);

        var editor = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Padding = new Padding(18, 14, 18, 12), Margin = new Padding(0, 0, 0, 10) };
        var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8, BackColor = Card, Margin = Padding.Empty };
        rows.RowStyles.Add(new RowStyle(SizeType.Absolute, 32));
        for (var index = 0; index < 7; index++)
            rows.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / 7));
        var header = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var attributeTitle = MakeLabel("ATRIBUTO", 8, FontStyle.Bold, TextMuted);
        attributeTitle.SetBounds(10, 5, 250, 18);
        header.Controls.Add(attributeTitle);
        var currentTitle = MakeLabel("ATUAL", 8, FontStyle.Bold, TextMuted);
        currentTitle.TextAlign = ContentAlignment.MiddleRight;
        currentTitle.SetBounds(0, 5, 190, 18);
        currentTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        header.Controls.Add(currentTitle);
        var newTitle = MakeLabel("NOVO VALOR", 8, FontStyle.Bold, TextMuted);
        newTitle.SetBounds(0, 5, 150, 18);
        newTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        header.SizeChanged += (_, _) =>
        {
            newTitle.Left = Math.Max(220, header.ClientSize.Width - newTitle.Width);
            currentTitle.Left = newTitle.Left - currentTitle.Width - 12;
        };
        header.Controls.Add(newTitle);
        rows.Controls.Add(header, 0, 0);

        AddAttributeRow(1, "Nível", $"1–{PalAttributeEditor.MaximumPalLevel}", _palLevelCurrent, _palLevelInput);
        AddAttributeRow(2, "Experiência", "EXP acumulada", _palExperienceCurrent, _palExperienceInput);
        AddAttributeRow(3, "Potencial de HP", "0–100", _palHpTalentCurrent, _palHpTalentInput);
        AddAttributeRow(4, "Potencial de ataque corpo a corpo", "0–100", _palMeleeTalentCurrent, _palMeleeTalentInput);
        AddAttributeRow(5, "Potencial de ataque à distância", "0–100", _palShotTalentCurrent, _palShotTalentInput);
        AddAttributeRow(6, "Potencial de defesa", "0–100", _palDefenseTalentCurrent, _palDefenseTalentInput);
        AddAttributeRow(7, "Estrelas do condensador", $"0–{PalAttributeEditor.MaximumStars} estrelas", _palStarsCurrent, _palStarsInput);
        editor.Controls.Add(rows);
        layout.Controls.Add(editor, 0, 2);

        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Background };
        _palAttributesStatus.Text = "Nível e EXP são campos separados. Conecte em mundo solo e escolha valores compatíveis.";
        _palAttributesStatus.Font = new Font("Segoe UI", 8.5F);
        _palAttributesStatus.ForeColor = TextMuted;
        _palAttributesStatus.SetBounds(0, 6, 500, 36);
        _palAttributesStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        footer.Controls.Add(_palAttributesStatus);
        _applyPalAttributesButton.Text = "Aplicar alterações";
        _applyPalAttributesButton.Size = new Size(168, 36);
        _applyPalAttributesButton.Enabled = false;
        _applyPalAttributesButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _applyPalAttributesButton.Top = 4;
        StylePrimaryButton(_applyPalAttributesButton);
        footer.SizeChanged += (_, _) =>
        {
            _applyPalAttributesButton.Left = Math.Max(0, footer.ClientSize.Width - _applyPalAttributesButton.Width);
            _palAttributesStatus.Width = Math.Max(0, _applyPalAttributesButton.Left - 12);
        };
        footer.Controls.Add(_applyPalAttributesButton);
        layout.Controls.Add(footer, 0, 3);
        scroll.Controls.Add(layout);
        return scroll;

        void AddAttributeRow(int rowIndex, string name, string detail, Label current, NumberStepper input)
        {
            var row = new Panel { Dock = DockStyle.Fill, BackColor = rowIndex % 2 == 0 ? Card : Color.FromArgb(29, 33, 46), Margin = Padding.Empty };
            var label = MakeLabel(name, 9, FontStyle.Bold, TextMain);
            label.SetBounds(12, 8, 260, 20);
            row.Controls.Add(label);
            var hint = MakeLabel(detail, 8, FontStyle.Regular, TextMuted);
            hint.SetBounds(12, 27, 240, 16);
            row.Controls.Add(hint);
            current.Text = "—";
            current.Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
            current.ForeColor = TextMuted;
            current.TextAlign = ContentAlignment.MiddleRight;
            current.SetBounds(0, 10, 190, 22);
            current.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.Controls.Add(current);
            input.SetBounds(0, 5, 142, 32);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.SizeChanged += (_, _) =>
            {
                input.Left = Math.Max(150, row.ClientSize.Width - input.Width - 8);
                current.Left = input.Left - current.Width - 12;
                label.Width = Math.Max(1, current.Left - 22);
                hint.Width = Math.Max(1, current.Left - 22);
            };
            row.Controls.Add(input);
            rows.Controls.Add(row, 0, rowIndex);
        }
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
        _applyPalAttributesButton.BorderColor = enabled ? Accent : Border;
        _applyPalAttributesButton.BorderWidth = enabled ? 0 : 1;
        _applyPalAttributesButton.HoverColor = enabled ? Color.FromArgb(195, 170, 255) : Color.FromArgb(42, 46, 62);
    }

}
