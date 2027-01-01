namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly AmberFilter _passivePal = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly ListBox _currentPassives = new() { IntegralHeight = false };
    private readonly AmberFilter _availablePassives = new()
    {
        DropDownStyle = ComboBoxStyle.DropDown,
        AutoCompleteMode = AutoCompleteMode.SuggestAppend,
        AutoCompleteSource = AutoCompleteSource.ListItems
    };
    private readonly PremiumButton _refreshPassivePals = new() { Text = "Atualizar equipe" };
    private readonly PremiumButton _replacePassive = new() { Text = "Substituir" };
    private readonly Label _passiveStatus = new();
    private readonly Label _emptyPassives = new();
    private readonly Label _emptyCatalog = new();
    private readonly Label _replacementEffect = new() { ForeColor = TextMuted, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _passiveCount = new();
    private readonly Label _emptyTeam = new();
    private Control? _palPassivesPage;
    private PremiumButton? _palPassivesNavigation;
    private PalPassiveSnapshot? _passiveSnapshot;

    private static void DrawTeamListItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0 || e.Index >= list.Items.Count) return;
        var selected = e.State.HasFlag(DrawItemState.Selected);
        using var fill = new SolidBrush(selected ? AccentSoft : CardRaised);
        e.Graphics.FillRectangle(fill, e.Bounds);
        if (selected)
        {
            using var accent = new SolidBrush(Accent);
            e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top + 4, 3, e.Bounds.Height - 8);
        }
        TextRenderer.DrawText(e.Graphics, list.GetItemText(list.Items[e.Index]), list.Font,
            Rectangle.Inflate(e.Bounds, -10, 0), TextMain, TextFormatFlags.VerticalCenter |
            TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        e.DrawFocusRectangle();
    }

    private Control BuildPalPassivesPage()
    {
        var page = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, BackColor = Background
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        Add(PageHeading("EQUIPE", "Passivas dos Pals", "Selecione uma passiva equipada e confira o efeito da substituta."), 88);

        var team = CardPanel();
        var picker = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Card };
        picker.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        picker.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
        picker.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        picker.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        picker.Controls.Add(MakeLabel("PAL DA EQUIPE", 8, FontStyle.Bold, Accent), 0, 0);
        ConfigureCombo(_passivePal);
        var teamField = Field(_passivePal, _emptyTeam, "Nenhum Pal selecionado");
        picker.Controls.Add(teamField, 0, 1);
        StyleSecondaryButton(_refreshPassivePals);
        _refreshPassivePals.Dock = DockStyle.Fill;
        _refreshPassivePals.Margin = new Padding(10, 0, 0, 0);
        picker.Controls.Add(_refreshPassivePals, 1, 1);
        team.Controls.Add(picker);
        Add(team, 102);

        var columns = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Margin = Padding.Empty };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var equipped = CardPanel();
        equipped.Margin = new Padding(0, 0, 5, 8);
        var change = CardPanel();
        change.Margin = new Padding(5, 0, 0, 8);
        columns.Controls.Add(equipped, 0, 0);
        columns.Controls.Add(change, 1, 0);

        var currentHeading = MakeLabel("Passivas atuais", 13, FontStyle.Bold, TextMain);
        currentHeading.Dock = DockStyle.Top;
        currentHeading.Height = 34;
        _currentPassives.BorderStyle = BorderStyle.None;
        _currentPassives.BackColor = CardRaised;
        _currentPassives.ForeColor = TextMain;
        _currentPassives.DrawMode = DrawMode.OwnerDrawFixed;
        _currentPassives.ItemHeight = 34;
        _currentPassives.DrawItem += DrawTeamListItem;
        equipped.Controls.Add(Field(_currentPassives, _emptyPassives, "Selecione um Pal da equipe."));
        _passiveCount.Dock = DockStyle.Bottom;
        _passiveCount.Height = 46;
        _passiveCount.ForeColor = TextMuted;
        equipped.Controls.Add(_passiveCount);
        equipped.Controls.Add(currentHeading);

        var edit = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, BackColor = Card };
        foreach (int height in new[] { 36, 24, 36 })
            edit.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
        edit.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        edit.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        edit.Controls.Add(MakeLabel("Substituir passiva", 13, FontStyle.Bold, TextMain), 0, 0);
        edit.Controls.Add(MakeLabel("Buscar pelo nome", 9, FontStyle.Regular, TextMuted), 0, 1);
        ConfigureCombo(_availablePassives);
        edit.Controls.Add(Field(_availablePassives, _emptyCatalog, "Catálogo de passivas"), 0, 2);
        StylePrimaryButton(_replacePassive);
        _replacePassive.Width = 152;
        _replacePassive.Dock = DockStyle.Right;
        edit.Controls.Add(_replacementEffect, 0, 3);
        edit.Controls.Add(_replacePassive, 0, 4);
        foreach (var label in edit.Controls.OfType<Label>()) label.Dock = DockStyle.Fill;
        change.Controls.Add(edit);
        Add(columns, 266);

        _passiveStatus.ForeColor = TextMuted;
        _passiveStatus.TextAlign = ContentAlignment.MiddleLeft;
        _passiveStatus.Text = "Conecte em um mundo solo e atualize a equipe.";
        Add(_passiveStatus, 48);
        page.Controls.Add(layout);

        _refreshPassivePals.Click += (_, _) => RefreshPassivePals();
        _passivePal.SelectedIndexChanged += (_, _) => LoadPassives();
        _currentPassives.SelectedIndexChanged += (_, _) => UpdatePassiveButtons();
        _availablePassives.TextChanged += (_, _) => UpdatePassiveButtons();
        _replacePassive.Click += (_, _) => ReplacePassive();
        UpdatePassiveButtons();
        return page;

        void Add(Control input, int height)
        {
            var row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            input.Dock = DockStyle.Fill;
            layout.Controls.Add(input, 0, row);
        }

        static RoundedPanel CardPanel() => new()
        {
            Dock = DockStyle.Fill, FillColor = Card, Radius = 11,
            Padding = new Padding(18, 14, 18, 14), Margin = new Padding(0, 0, 0, 8)
        };

        static void ConfigureCombo(ComboBox combo)
        {
            combo.FlatStyle = FlatStyle.Flat;
            combo.BackColor = CardRaised;
            combo.ForeColor = TextMain;
            combo.Font = new Font("Segoe UI", 10F);
        }

        static Panel Field(Control control, Label placeholder, string text)
        {
            var panel = new Panel { Dock = DockStyle.Fill, BackColor = CardRaised, Margin = Padding.Empty, Padding = new Padding(4) };
            control.Dock = DockStyle.Fill;
            panel.Controls.Add(control);
            placeholder.Text = text;
            placeholder.TextAlign = ContentAlignment.MiddleLeft;
            placeholder.Dock = DockStyle.Fill;
            placeholder.Padding = new Padding(8, 0, 0, 0);
            placeholder.BackColor = CardRaised;
            placeholder.ForeColor = TextMuted;
            panel.Controls.Add(placeholder);
            placeholder.BringToFront();
            return panel;
        }
    }

    private void RefreshPassivePals()
    {
        var previous = (_passivePal.SelectedItem as PassivePal)?.InstanceId;
        _passivePal.Items.Clear();
        ClearPassiveSnapshot();
        if (!_session.TryListPassivePals(out var pals))
        {
            _passiveStatus.Text = _session.PalPassiveStatus;
            return;
        }

        _passivePal.Items.AddRange(pals);
        var index = Array.FindIndex(pals, pal => pal.InstanceId == previous);
        _passivePal.SelectedIndex = Math.Max(index, 0);
    }

    private void LoadPassives()
    {
        ClearPassiveSnapshot();
        if (_passivePal.SelectedItem is not PassivePal pal)
            return;

        if (_session.TryReadPalPassives(pal, out var snapshot))
            ShowPassiveSnapshot(snapshot);
        _passiveStatus.Text = _session.PalPassiveStatus;
    }

    private PalPassive? FindNewPassive() =>
        _passiveSnapshot?.Catalog.FirstOrDefault(passive =>
            string.Equals(passive.Label, _availablePassives.Text, StringComparison.CurrentCultureIgnoreCase) ||
            (passive.Name.Equals("Rare", StringComparison.OrdinalIgnoreCase) &&
             _availablePassives.Text.Equals("Raro", StringComparison.CurrentCultureIgnoreCase)) ||
            string.Equals(passive.Name, _availablePassives.Text, StringComparison.OrdinalIgnoreCase));

    private void ReplacePassive()
    {
        if (_passiveSnapshot is not { } snapshot || _passivePal.SelectedItem is not PassivePal pal ||
            _currentPassives.SelectedItem is not PalPassive current || FindNewPassive() is not { } next)
            return;

        if (_session.TryReplacePalPassive(pal, snapshot, current, next, out var updated))
            ShowPassiveSnapshot(updated);
        else
            ClearPassiveSnapshot();
        _passiveStatus.Text = _session.PalPassiveStatus;
    }

    private void ShowPassiveSnapshot(PalPassiveSnapshot snapshot)
    {
        ClearPassiveSnapshot();
        _passiveSnapshot = snapshot;
        _currentPassives.Items.AddRange(snapshot.Current);
        _availablePassives.Items.AddRange(snapshot.Catalog);
        UpdatePassiveButtons();
    }

    private void ClearPassiveSnapshot()
    {
        _passiveSnapshot = null;
        _currentPassives.Items.Clear();
        _availablePassives.Items.Clear();
        _availablePassives.Text = "";
        UpdatePassiveButtons();
    }

    partial void SyncPassives();
    private void UpdatePassiveButtons()
    {
        var connected = _session.IsAttached && _session.RegistryAvailable;
        var ready = connected && _passiveSnapshot is { Current.Length: > 0 };
        var next = FindNewPassive();
        _passivePal.Visible = _passivePal.Items.Count > 0;
        _currentPassives.Visible = _currentPassives.Items.Count > 0;
        _availablePassives.Visible = ready && _availablePassives.Items.Count > 0;
        _emptyTeam.Visible = _passivePal.Items.Count == 0;
        _emptyPassives.Visible = _currentPassives.Items.Count == 0;
        _emptyPassives.Text = _passiveSnapshot is null ? "Selecione um Pal da equipe." : "Este Pal não tem passivas.";
        _emptyCatalog.Visible = !ready || _availablePassives.Items.Count == 0;
        _passiveCount.Text = _currentPassives.SelectedItem is PalPassive equipped ? equipped.Effect :
            _passiveSnapshot is null ? "" : $"{_currentPassives.Items.Count} / 4";
        _replacementEffect.Text = next?.Effect ?? "";
        _refreshPassivePals.Enabled = connected;
        _passivePal.Enabled = connected;
        _currentPassives.Enabled = ready;
        _availablePassives.Enabled = ready;
        SyncPassives();
        _replacePassive.Enabled = ready && _currentPassives.SelectedItem is PalPassive &&
            next is not null && !_passiveSnapshot!.Current.Any(passive => passive.Value == next.Value);
    }
}
