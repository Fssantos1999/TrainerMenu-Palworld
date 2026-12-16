namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly ComboBox _activeSkillPalSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly PremiumButton _refreshActiveSkillPals = new() { Text = "Atualizar equipe" };
    private readonly ComboBox[] _activeSkillSlots = [new(), new(), new()];
    private readonly ListBox _activeSkillProfiles = new() { IntegralHeight = false };
    private readonly TextBox _activeSkillProfileName = new();
    private readonly PremiumButton _saveActiveSkillProfile = new() { Text = "Salvar perfil" };
    private readonly PremiumButton _applySelectedActiveSkills = new() { Text = "Aplicar ataques" };
    private readonly PremiumButton _applyActiveSkillProfile = new() { Text = "Aplicar perfil" };
    private readonly PremiumButton _deleteActiveSkillProfile = new() { Text = "Excluir" };
    private readonly Label _activeSkillStatus = new();
    private readonly Label _emptyActiveSkillPals = new();
    private readonly Label _emptyActiveProfiles = new();
    private Control? _palActiveSkillsPage;
    private PremiumButton? _palActiveSkillsNavigation;
    private ActiveSkillSnapshot? _activeSkillSnapshot;

    private Control BuildPalActiveSkillsPage()
    {
        var page = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        page.Controls.Add(layout);

        Add(PageHeading("EQUIPE", "Ataques ativos", "Escolha até três ataques e salve combinações para o Pal selecionado."), 88);

        var team = CardPanel();
        var picker = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2, BackColor = Card };
        picker.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        picker.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
        picker.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        picker.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        picker.Controls.Add(MakeLabel("PAL DA EQUIPE", 8, FontStyle.Bold, Accent), 0, 0);
        _activeSkillPalSelector.FlatStyle = FlatStyle.Flat;
        _activeSkillPalSelector.BackColor = CardRaised;
        _activeSkillPalSelector.ForeColor = TextMain;
        _activeSkillPalSelector.Font = new Font("Segoe UI", 10F);
        picker.Controls.Add(Field(_activeSkillPalSelector, _emptyActiveSkillPals, "Nenhum Pal selecionado"), 0, 1);
        StyleSecondaryButton(_refreshActiveSkillPals);
        _refreshActiveSkillPals.Dock = DockStyle.Fill;
        _refreshActiveSkillPals.Margin = new Padding(10, 0, 0, 0);
        picker.Controls.Add(_refreshActiveSkillPals, 1, 1);
        team.Controls.Add(picker);
        Add(team, 100);

        var columns = new TableLayoutPanel { ColumnCount = 2, RowCount = 1, Margin = Padding.Empty, Dock = DockStyle.Fill };
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var current = CardPanel();
        current.Margin = new Padding(0, 0, 5, 8);
        var profiles = CardPanel();
        profiles.Margin = new Padding(5, 0, 0, 8);
        columns.Controls.Add(current, 0, 0);
        columns.Controls.Add(profiles, 1, 0);

        var currentHeading = MakeLabel("Escolha os ataques ativos", 13, FontStyle.Bold, TextMain);
        currentHeading.Dock = DockStyle.Top;
        currentHeading.Height = 34;
        var slotGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 3, BackColor = Card };
        slotGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 76));
        slotGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < _activeSkillSlots.Length; i++)
        {
            slotGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100F / _activeSkillSlots.Length));
            var label = MakeLabel($"ATAQUE {i + 1}", 8, FontStyle.Bold, TextMuted);
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            slotGrid.Controls.Add(label, 0, i);
            var combo = _activeSkillSlots[i];
            combo.DropDownStyle = ComboBoxStyle.DropDown;
            combo.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            combo.AutoCompleteSource = AutoCompleteSource.ListItems;
            combo.FlatStyle = FlatStyle.Flat;
            combo.BackColor = CardRaised;
            combo.ForeColor = TextMain;
            combo.Font = new Font("Segoe UI", 9F);
            combo.MaxDropDownItems = 18;
            combo.Items.AddRange(PalWazaCatalog.GetCatalog().Cast<object>().ToArray());
            combo.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            combo.Margin = new Padding(0, 4, 0, 4);
            slotGrid.Controls.Add(combo, 1, i);
        }
        current.Controls.Add(slotGrid);
        current.Controls.Add(currentHeading);

        var profileHeading = MakeLabel("Perfis salvos para este Pal", 13, FontStyle.Bold, TextMain);
        profileHeading.Dock = DockStyle.Top;
        profileHeading.Height = 34;
        StyleList(_activeSkillProfiles);
        _activeSkillProfiles.DrawMode = DrawMode.OwnerDrawFixed;
        _activeSkillProfiles.ItemHeight = 34;
        _activeSkillProfiles.DrawItem += DrawTeamListItem;
        profiles.Controls.Add(Field(_activeSkillProfiles, _emptyActiveProfiles, "Ainda não há perfis salvos."));
        profiles.Controls.Add(profileHeading);
        Add(columns, 250);

        var actions = CardPanel();
        var actionGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 5, RowCount = 2, BackColor = Card };
        actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 28));
        for (var i = 0; i < 4; i++)
            actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
        actionGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        actionGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        actionGrid.Controls.Add(MakeLabel("NOME DO PERFIL", 8, FontStyle.Bold, TextMuted), 0, 0);
        _activeSkillProfileName.BackColor = CardRaised;
        _activeSkillProfileName.ForeColor = TextMain;
        _activeSkillProfileName.BorderStyle = BorderStyle.FixedSingle;
        _activeSkillProfileName.Font = new Font("Segoe UI", 9F);
        _activeSkillProfileName.PlaceholderText = "Ex.: Chefe, fogo, exploração";
        _activeSkillProfileName.MaxLength = 40;
        _activeSkillProfileName.Margin = new Padding(0, 0, 10, 0);
        actionGrid.Controls.Add(_activeSkillProfileName, 0, 1);

        StylePrimaryButton(_saveActiveSkillProfile);
        _saveActiveSkillProfile.Dock = DockStyle.Fill;
        _saveActiveSkillProfile.Margin = new Padding(4, 0, 4, 0);
        actionGrid.Controls.Add(_saveActiveSkillProfile, 1, 1);
        StylePrimaryButton(_applySelectedActiveSkills);
        _applySelectedActiveSkills.Dock = DockStyle.Fill;
        _applySelectedActiveSkills.Margin = new Padding(4, 0, 4, 0);
        actionGrid.Controls.Add(_applySelectedActiveSkills, 2, 1);
        StyleSecondaryButton(_applyActiveSkillProfile);
        _applyActiveSkillProfile.Dock = DockStyle.Fill;
        _applyActiveSkillProfile.Margin = new Padding(4, 0, 4, 0);
        actionGrid.Controls.Add(_applyActiveSkillProfile, 3, 1);
        StyleSecondaryButton(_deleteActiveSkillProfile);
        _deleteActiveSkillProfile.Dock = DockStyle.Fill;
        _deleteActiveSkillProfile.Margin = new Padding(4, 0, 0, 0);
        actionGrid.Controls.Add(_deleteActiveSkillProfile, 4, 1);
        actions.Controls.Add(actionGrid);
        Add(actions, 92);

        var hint = MakeLabel("Escolha ataques no catálogo e aplique ao Pal. Os perfis ficam neste computador e podem ser reaplicados ao mesmo indivíduo; alguns ataques podem não ser compatíveis com a espécie.",
            8.5F, FontStyle.Regular, TextMuted);
        hint.Dock = DockStyle.Fill;
        hint.AutoEllipsis = true;
        Add(hint, 38);

        _activeSkillStatus.Text = "Conecte em um mundo solo e atualize a equipe.";
        _activeSkillStatus.ForeColor = TextMuted;
        _activeSkillStatus.TextAlign = ContentAlignment.MiddleLeft;
        Add(_activeSkillStatus, 42);

        _refreshActiveSkillPals.Click += (_, _) => RefreshActiveSkillPals();
        _activeSkillPalSelector.SelectedIndexChanged += (_, _) => LoadActiveSkills();
        _activeSkillProfiles.SelectedIndexChanged += (_, _) => UpdateActiveSkillButtons();
        _activeSkillProfileName.TextChanged += (_, _) => UpdateActiveSkillButtons();
        foreach (var combo in _activeSkillSlots)
            combo.SelectedIndexChanged += (_, _) => UpdateActiveSkillButtons();
        _saveActiveSkillProfile.Click += (_, _) => SaveActiveSkillProfile();
        _applySelectedActiveSkills.Click += (_, _) => ApplySelectedActiveSkills();
        _applyActiveSkillProfile.Click += (_, _) => ApplyActiveSkillProfile();
        _deleteActiveSkillProfile.Click += (_, _) => DeleteActiveSkillProfile();
        UpdateActiveSkillButtons();
        return page;

        void Add(Control control, int height)
        {
            var row = layout.RowCount++;
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, height));
            control.Dock = DockStyle.Fill;
            layout.Controls.Add(control, 0, row);
        }

        static RoundedPanel CardPanel() => new()
        {
            Dock = DockStyle.Fill, FillColor = Card, Radius = 16,
            Padding = new Padding(18, 14, 18, 14), Margin = new Padding(0, 0, 0, 8)
        };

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

        static void StyleList(ListBox list)
        {
            list.BorderStyle = BorderStyle.None;
            list.BackColor = CardRaised;
            list.ForeColor = TextMain;
            list.Font = new Font("Segoe UI", 10F);
            list.ItemHeight = 30;
        }
    }

    private void RefreshActiveSkillPals()
    {
        var previous = (_activeSkillPalSelector.SelectedItem as ActiveSkillPal)?.InstanceId;
        _activeSkillPalSelector.Items.Clear();
        ClearActiveSkillSnapshot();
        if (!_session.TryListPalActiveSkillPals(out var pals))
        {
            _activeSkillStatus.Text = _session.PalActiveSkillStatus;
            UpdateActiveSkillButtons();
            return;
        }
        _activeSkillPalSelector.Items.AddRange(pals);
        var index = Array.FindIndex(pals, pal => pal.InstanceId == previous);
        _activeSkillPalSelector.SelectedIndex = Math.Max(index, 0);
        _activeSkillStatus.Text = _session.PalActiveSkillStatus;
        UpdateActiveSkillButtons();
    }

    private void LoadActiveSkills()
    {
        ClearActiveSkillSnapshot();
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal)
        {
            UpdateActiveSkillButtons();
            return;
        }
        if (_session.TryReadPalActiveSkills(pal, out var snapshot))
        {
            _activeSkillSnapshot = snapshot;
            for (var i = 0; i < _activeSkillSlots.Length; i++)
            {
                var combo = _activeSkillSlots[i];
                combo.Enabled = i < snapshot.Current.Length;
                combo.SelectedItem = i < snapshot.Current.Length ? snapshot.Current[i] : null;
            }
            _activeSkillProfiles.Items.AddRange(_session.GetPalActiveSkillProfiles(pal).Cast<object>().ToArray());
        }
        _activeSkillStatus.Text = _session.PalActiveSkillStatus;
        UpdateActiveSkillButtons();
    }

    private void SaveActiveSkillProfile()
    {
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal || _activeSkillSnapshot is not { } snapshot)
            return;
        if (!TryGetSelectedSkillValues(snapshot, out var skills))
        {
            _activeSkillStatus.Text = "Escolha um ataque válido para cada slot antes de salvar.";
            UpdateActiveSkillButtons();
            return;
        }
        if (_session.TrySavePalActiveSkillProfile(pal, snapshot, skills, _activeSkillProfileName.Text))
        {
            var name = _activeSkillProfileName.Text.Trim();
            LoadActiveSkills();
            _activeSkillProfiles.SelectedItem = _activeSkillProfiles.Items.Cast<ActiveSkillProfile>()
                .FirstOrDefault(profile => string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase));
        }
        _activeSkillStatus.Text = _session.PalActiveSkillStatus;
        UpdateActiveSkillButtons();
    }

    private void ApplySelectedActiveSkills()
    {
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal ||
            _activeSkillSnapshot is not { } snapshot || !TryGetSelectedSkillValues(snapshot, out var skills))
            return;
        if (_session.TryApplyPalActiveSkillSelection(pal, snapshot, skills, out var updated))
            ShowActiveSkillSnapshot(updated);
        else
        {
            var failure = _session.PalActiveSkillStatus;
            LoadActiveSkills();
            _activeSkillStatus.Text = failure;
            UpdateActiveSkillButtons();
            return;
        }
        _activeSkillStatus.Text = _session.PalActiveSkillStatus;
        UpdateActiveSkillButtons();
    }

    private void ApplyActiveSkillProfile()
    {
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal ||
            _activeSkillSnapshot is not { } snapshot || _activeSkillProfiles.SelectedItem is not ActiveSkillProfile profile)
            return;
        if (_session.TryApplyPalActiveSkillProfile(pal, snapshot, profile, out var updated))
            ShowActiveSkillSnapshot(updated);
        else
        {
            var failure = _session.PalActiveSkillStatus;
            LoadActiveSkills();
            _activeSkillStatus.Text = failure;
            UpdateActiveSkillButtons();
            return;
        }
        _activeSkillStatus.Text = _session.PalActiveSkillStatus;
        UpdateActiveSkillButtons();
    }

    private void DeleteActiveSkillProfile()
    {
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal ||
            _activeSkillProfiles.SelectedItem is not ActiveSkillProfile profile)
            return;
        if (!_session.TryDeletePalActiveSkillProfile(pal, profile))
        {
            _activeSkillStatus.Text = _session.PalActiveSkillStatus;
            UpdateActiveSkillButtons();
            return;
        }
        LoadActiveSkills();
        _activeSkillStatus.Text = _session.PalActiveSkillStatus;
        UpdateActiveSkillButtons();
    }

    private void ClearActiveSkillSnapshot()
    {
        _activeSkillSnapshot = null;
        foreach (var combo in _activeSkillSlots)
        {
            combo.SelectedIndex = -1;
            combo.Enabled = false;
        }
        _activeSkillProfiles.Items.Clear();
        _emptyActiveProfiles.Text = "Ainda não há perfis salvos.";
        UpdateActiveSkillButtons();
    }

    private void ShowActiveSkillSnapshot(ActiveSkillSnapshot snapshot)
    {
        _activeSkillSnapshot = snapshot;
        for (var i = 0; i < _activeSkillSlots.Length; i++)
        {
            var combo = _activeSkillSlots[i];
            combo.Enabled = i < snapshot.Current.Length;
            combo.SelectedItem = i < snapshot.Current.Length ? snapshot.Current[i] : null;
        }
    }

    private bool TryGetSelectedSkillValues(ActiveSkillSnapshot snapshot, out ushort[] values)
    {
        values = [];
        if (snapshot.Current.Length is < 1 or > 3)
            return false;
        var selected = new List<ushort>(snapshot.Current.Length);
        for (var i = 0; i < snapshot.Current.Length; i++)
        {
            var combo = _activeSkillSlots[i];
            if (combo.SelectedItem is not ActiveSkill skill ||
                !string.Equals(combo.Text, skill.Name, StringComparison.CurrentCultureIgnoreCase))
                return false;
            selected.Add(skill.Value);
        }
        if (selected.Distinct().Count() != selected.Count)
            return false;
        values = selected.ToArray();
        return true;
    }

    private void UpdateActiveSkillButtons()
    {
        var connected = _session.IsAttached && _session.RegistryAvailable;
        var hasPal = connected && _activeSkillPalSelector.SelectedItem is ActiveSkillPal;
        var hasSnapshot = hasPal && _activeSkillSnapshot is { Current.Length: > 0 };
        var hasSelection = hasSnapshot && TryGetSelectedSkillValues(_activeSkillSnapshot!, out _);
        var hasProfile = _activeSkillProfiles.SelectedItem is ActiveSkillProfile;
        _activeSkillPalSelector.Enabled = connected;
        _activeSkillPalSelector.Visible = _activeSkillPalSelector.Items.Count > 0;
        _refreshActiveSkillPals.Enabled = connected;
        _activeSkillProfiles.Visible = _activeSkillProfiles.Items.Count > 0;
        _emptyActiveSkillPals.Visible = _activeSkillPalSelector.Items.Count == 0;
        _emptyActiveProfiles.Visible = _activeSkillProfiles.Items.Count == 0;
        _saveActiveSkillProfile.Enabled = hasSelection && !string.IsNullOrWhiteSpace(_activeSkillProfileName.Text);
        _applySelectedActiveSkills.Enabled = hasSelection;
        _applyActiveSkillProfile.Enabled = hasSnapshot && hasProfile;
        _deleteActiveSkillProfile.Enabled = hasPal && hasProfile;
    }
}
