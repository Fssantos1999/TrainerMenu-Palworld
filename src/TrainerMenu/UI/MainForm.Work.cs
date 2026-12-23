using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    private Control BuildWorkEditorPage()
    {
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 124));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var heading = PageHeading("EQUIPE", "Aptidões de trabalho", "Escolha um Pal e ajuste o nível de cada tarefa.");
        layout.Controls.Add(heading, 0, 0);

        var picker = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Margin = new Padding(0, 0, 0, 12) };
        var palLabel = MakeLabel("PAL DA EQUIPE", 8, FontStyle.Bold, Accent);
        palLabel.SetBounds(18, 12, 180, 17);
        picker.Controls.Add(palLabel);
        _palSelector.DropDownStyle = ComboBoxStyle.DropDownList;
        _palSelector.FlatStyle = FlatStyle.Flat;
        _palSelector.DrawMode = DrawMode.OwnerDrawFixed;
        _palSelector.ItemHeight = 26;
        _palSelector.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        _palSelector.BackColor = CardRaised;
        _palSelector.ForeColor = TextMain;
        _palSelector.IntegralHeight = false;
        _palSelector.DropDownHeight = 280;
        _palSelector.DrawItem += (_, e) =>
        {
            if (e.Index < 0)
            {
                using var emptyBrush = new SolidBrush(CardRaised);
                e.Graphics.FillRectangle(emptyBrush, e.Bounds);
                TextRenderer.DrawText(e.Graphics, "Selecione um Pal da equipe", _palSelector.Font, e.Bounds, TextMuted,
                    TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                return;
            }
            var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using var backgroundBrush = new SolidBrush(selected ? Color.FromArgb(57, 47, 79) : CardRaised);
            e.Graphics.FillRectangle(backgroundBrush, e.Bounds);
            TextRenderer.DrawText(e.Graphics, _palSelector.Items[e.Index]?.ToString() ?? string.Empty, _palSelector.Font,
                Rectangle.Inflate(e.Bounds, -10, 0), TextMain,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        _palSelector.SetBounds(18, 37, 360, 36);
        picker.Controls.Add(_palSelector);
        _refreshPalsButton.Text = "Atualizar lista";
        _refreshPalsButton.SetBounds(390, 37, 136, 36);
        StyleSecondaryButton(_refreshPalsButton);
        picker.Controls.Add(_refreshPalsButton);
        _workEditorStatus.Text = "Conecte ao Palworld para carregar sua equipe.";
        _workEditorStatus.Font = new Font("Segoe UI", 8.5F);
        _workEditorStatus.ForeColor = TextMuted;
        _workEditorStatus.SetBounds(18, 80, 700, 20);
        picker.Controls.Add(_workEditorStatus);
        picker.SizeChanged += (_, _) =>
        {
            _palSelector.Width = Math.Max(180, picker.ClientSize.Width - _refreshPalsButton.Width - 60);
            _refreshPalsButton.Left = _palSelector.Right + 12;
            _workEditorStatus.Width = Math.Max(200, picker.ClientSize.Width - 36);
        };
        layout.Controls.Add(picker, 0, 1);

        var editor = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15, Padding = new Padding(18, 15, 18, 15) };
        var editorLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, BackColor = Card, Margin = Padding.Empty };
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        editorLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        var columnHead = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var workTitle = MakeLabel("TAREFA", 8, FontStyle.Bold, TextMuted);
        workTitle.SetBounds(0, 5, 360, 20);
        columnHead.Controls.Add(workTitle);
        var levelTitle = MakeLabel("NÍVEL ATUAL       NOVO NÍVEL", 8, FontStyle.Bold, TextMuted);
        levelTitle.TextAlign = ContentAlignment.MiddleRight;
        levelTitle.SetBounds(0, 5, 300, 20);
        levelTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        columnHead.SizeChanged += (_, _) => levelTitle.Left = Math.Max(220, columnHead.ClientSize.Width - levelTitle.Width);
        columnHead.Controls.Add(levelTitle);
        editorLayout.Controls.Add(columnHead, 0, 0);

        var rows = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = WorkSuitabilityCatalog.Items.Count, BackColor = Card, AutoScroll = true, Margin = Padding.Empty, Padding = new Padding(0, 0, 4, 0) };
        for (var i = 0; i < WorkSuitabilityCatalog.Items.Count; i++)
        {
            rows.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            var row = new Panel { Dock = DockStyle.Fill, BackColor = i % 2 == 0 ? Card : Color.FromArgb(29, 33, 46), Margin = Padding.Empty };
            var label = MakeLabel(WorkSuitabilityCatalog.Items[i].Name, 9, FontStyle.Bold, TextMain);
            label.SetBounds(12, 10, 330, 21);
            row.Controls.Add(label);
            var current = MakeLabel("—", 9, FontStyle.Regular, TextMuted);
            current.TextAlign = ContentAlignment.MiddleRight;
            current.SetBounds(0, 9, 150, 22);
            current.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.Controls.Add(current);
            var input = new NumberStepper(WorkSuitabilityCatalog.Items[i].Name, 0, 10) { Enabled = false };
            input.SetBounds(0, 5, 96, 32);
            input.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            row.SizeChanged += (_, _) => { input.Left = Math.Max(130, row.ClientSize.Width - input.Width - 8); current.Left = input.Left - current.Width - 15; label.Width = Math.Max(1, current.Left - 22); };
            row.Controls.Add(input);
            rows.Controls.Add(row, 0, i);
            _workCurrentLabels.Add(current);
            _workLevelInputs.Add(input);
        }
        editorLayout.Controls.Add(rows, 0, 1);

        var footer = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var note = MakeLabel("A lista mostra apenas membros do grupo ativo.", 8, FontStyle.Regular, TextMuted);
        note.SetBounds(0, 15, 530, 20);
        note.Anchor = AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Top;
        footer.Controls.Add(note);
        _applyWorkButton.Text = "Aplicar alterações";
        _applyWorkButton.Size = new Size(168, 36);
        _applyWorkButton.Enabled = false;
        _applyWorkButton.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        _applyWorkButton.Top = 5;
        StylePrimaryButton(_applyWorkButton);
        footer.SizeChanged += (_, _) =>
        {
            _applyWorkButton.Left = Math.Max(0, footer.ClientSize.Width - _applyWorkButton.Width);
            note.Width = Math.Max(0, _applyWorkButton.Left - 12);
        };
        footer.Controls.Add(_applyWorkButton);
        editorLayout.Controls.Add(footer, 0, 2);
        editor.Controls.Add(editorLayout);
        layout.Controls.Add(editor, 0, 2);
        return layout;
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
        _applyWorkButton.BorderColor = canApply ? Accent : Border;
        _applyWorkButton.BorderWidth = canApply ? 0 : 1;
        _applyWorkButton.HoverColor = canApply ? Color.FromArgb(195, 170, 255) : Color.FromArgb(42, 46, 62);
    }

}
