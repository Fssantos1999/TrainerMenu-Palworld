namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly AmberFilter _activeSkillPalSelector = new() { DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly PremiumButton _refreshActiveSkillPals = new() { Text = "Atualizar equipe" };
    private readonly AmberFilter[] _activeSkillSlots = [new(), new(), new()];
    private readonly ListBox _activeSkillProfiles = new() { IntegralHeight = false };
    private readonly TextBox _activeSkillProfileName = new();
    private readonly PremiumButton _saveActiveSkillProfile = new() { Text = "Salvar perfil" };
    private readonly PremiumButton _applySelectedActiveSkills = new() { Text = "Aplicar ataques" };
    private readonly PremiumButton _applyActiveSkillProfile = new() { Text = "Aplicar perfil" };
    private readonly PremiumButton _deleteActiveSkillProfile = new() { Text = "Excluir" };
    private readonly PremiumButton _suggestAttacks = new() { Text = "Sugerir" };
    private readonly PremiumButton _resetAttacks = new() { Text = "Desfazer" };
    private readonly PremiumButton _editProfile = new() { Text = "Editar cópia" };
    private readonly Label[] _equipped = new Label[3];
    private readonly Label _draftHint = MakeLabel("", 8.5F, FontStyle.Regular, TextMuted);
    private readonly Label _profileHeading = MakeLabel("", 12, FontStyle.Bold, TextMain);
    private readonly Label _activeSkillStatus = new();
    private readonly Label _emptyActiveSkillPals = new();
    private readonly Label _emptyActiveProfiles = new();
    private Control? _palActiveSkillsPage;
    private PremiumButton? _palActiveSkillsNavigation;
    private ActiveSkillSnapshot? _activeSkillSnapshot;

    partial void SyncProfiles();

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

        Add(PageHeading("EQUIPE", "Perfis de ataques", "Escolha os ataques do seu Pal."), 88);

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

        var currentHeading = MakeLabel("Ataques", 13, FontStyle.Bold, TextMain);
        currentHeading.Dock = DockStyle.Top;
        currentHeading.Height = 34;
        var slotGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 6, BackColor = Card };
        slotGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42));
        slotGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (var i = 0; i < _activeSkillSlots.Length; i++)
        {
            slotGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 33.333F));
            slotGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 21));
            var label = MakeLabel($"0{i + 1}", 11, FontStyle.Bold, Accent);
            label.Dock = DockStyle.Fill;
            label.TextAlign = ContentAlignment.MiddleLeft;
            slotGrid.Controls.Add(label, 0, 2 * i);
            var detail = _equipped[i] = MakeLabel("", 8.5F, FontStyle.Regular, TextMuted);
            detail.Dock = DockStyle.Fill;
            slotGrid.Controls.Add(detail, 1, 2 * i + 1);
            var combo = _activeSkillSlots[i];
            combo.DropDownStyle = ComboBoxStyle.DropDown;
            combo.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
            combo.AutoCompleteSource = AutoCompleteSource.ListItems;
            combo.FlatStyle = FlatStyle.Flat;
            combo.BackColor = CardRaised;
            combo.ForeColor = TextMain;
            combo.Font = new Font("Segoe UI", 9F);
            combo.MaxDropDownItems = 12;
            combo.DropDownWidth = 360;
            combo.AccessibleName = $"Ataque {i + 1}";
            combo.Items.AddRange(PalWazaCatalog.GetCatalog().Where(s => PalWazaCatalog.CanEquip(s.Value)).ToArray());
            combo.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            combo.Margin = new Padding(0, 1, 0, 1);
            slotGrid.Controls.Add(combo, 1, 2 * i);
        }
        current.Controls.Add(slotGrid);
        _draftHint.Dock = DockStyle.Bottom;
        _draftHint.Height = 28;
        _draftHint.TextAlign = ContentAlignment.MiddleLeft;
        current.Controls.Add(_draftHint);
        current.Controls.Add(currentHeading);

        var profileHeading = _profileHeading;
        profileHeading.Dock = DockStyle.Top;
        profileHeading.Height = 34;
        StyleList(_activeSkillProfiles);
        _activeSkillProfiles.DrawMode = DrawMode.OwnerDrawFixed;
        _activeSkillProfiles.ItemHeight = 52;
        _activeSkillProfiles.DrawItem += DrawAttackProfile;
#if !PAL_WPF
        var details = new ToolTip { AutoPopDelay = 10000, InitialDelay = 350, ReshowDelay = 100 };
        page.Disposed += (_, _) => details.Dispose();
        _activeSkillProfiles.MouseMove += (_, e) =>
        {
            var index = _activeSkillProfiles.IndexFromPoint(e.Location);
            var text = index >= 0 && _activeSkillProfiles.Items[index] is ActiveSkillProfile p
                ? p.Name + Environment.NewLine + string.Join(Environment.NewLine, p.Skills.Select(AttackName))
                : "";
            if (details.GetToolTip(_activeSkillProfiles) != text)
                details.SetToolTip(_activeSkillProfiles, text);
        };
#endif
        _activeSkillProfiles.AccessibleName = "Perfis salvos deste Pal";
        profiles.Controls.Add(Field(_activeSkillProfiles, _emptyActiveProfiles, "Ainda não há perfis salvos."));
        profiles.Controls.Add(profileHeading);
        Add(columns, 334);

        var actions = CardPanel();
        var actionGrid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Card };
        actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        actionGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 158));
        _activeSkillProfileName.AccessibleName = "Nome do perfil";
        _activeSkillProfileName.BackColor = CardRaised;
        _activeSkillProfileName.ForeColor = TextMain;
        _activeSkillProfileName.BorderStyle = BorderStyle.FixedSingle;
        _activeSkillProfileName.Font = new Font("Segoe UI", 9F);
        _activeSkillProfileName.PlaceholderText = "Nome do perfil  ·  Ex.: Chefes, fogo ou exploração";
        _activeSkillProfileName.MaxLength = 40;
        _activeSkillProfileName.Margin = new Padding(0, 0, 10, 0);
        _activeSkillProfileName.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        actionGrid.Controls.Add(_activeSkillProfileName, 0, 0);

        StyleSecondaryButton(_saveActiveSkillProfile);
        _saveActiveSkillProfile.Dock = DockStyle.Fill;
        actionGrid.Controls.Add(_saveActiveSkillProfile, 1, 0);
        actions.Controls.Add(actionGrid);
        Add(actions, 78);

        AddButtons(current, _applySelectedActiveSkills);
#if PAL_WPF
        var suggestItem = _attackActions.Suggest;
        var resetItem = _attackActions.Reset;
#else
        var editMenu = new ContextMenuStrip();
        var suggestItem = editMenu.Items.Add("Sugerir ataques");
        var resetItem = editMenu.Items.Add("Desfazer edição");


        editMenu.Opening += (_, _) =>
        {
            suggestItem.Enabled = _suggestAttacks.Enabled;
            resetItem.Enabled = _resetAttacks.Enabled;
        };
        var editOptions = new PremiumButton { Text = "•••", Dock = DockStyle.Right, Width = 36 };
        StyleSecondaryButton(editOptions);
        currentHeading.Controls.Add(editOptions);
        editOptions.Click += (_, _) => editMenu.Show(editOptions, new Point(0, editOptions.Height));
        page.Disposed += (_, _) => editMenu.Dispose();
        details.SetToolTip(_suggestAttacks, "Troca na edição os golpes exclusivos de outra espécie por ataques comuns.");
#endif
        suggestItem.Click += (_, _) =>
        {
            if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal ||
                _activeSkillSnapshot is not { } snap || !TryGetSelectedSkillValues(snap, out var ids)) return;
            var alternatives = new ushort[] { 11, 12, 22 }.Where(PalWazaCatalog.CanEquip).Except(ids).GetEnumerator();
            using (alternatives)
            {
                for (var i = 0; i < ids.Length; i++)
                    if (PalWazaCatalog.NeedsReview(ids[i], pal.Species) && alternatives.MoveNext())
                        _activeSkillSlots[i].SelectedItem = PalWazaCatalog.GetCatalog().First(s => s.Value == alternatives.Current);
            }
            _activeSkillStatus.Text = "Sugestão pronta. Revise e clique em Aplicar ataques para equipar.";
            UpdateActiveSkillButtons();
        };
        AddButtons(profiles, _applyActiveSkillProfile);
        StyleSecondaryButton(_applyActiveSkillProfile);
#if PAL_WPF
        var copyItem = _attackActions.Copy;
        var deleteItem = _attackActions.Delete;
#else
        var profileMenu = new ContextMenuStrip();
        var copyItem = profileMenu.Items.Add("Editar cópia");
        var deleteItem = profileMenu.Items.Add("Excluir perfil");

        profileMenu.Opening += (_, _) =>
        {
            copyItem.Enabled = _editProfile.Enabled;
            deleteItem.Enabled = _deleteActiveSkillProfile.Enabled;
        };
        var profileOptions = new PremiumButton { Text = "•••", Dock = DockStyle.Right, Width = 36 };
        StyleSecondaryButton(profileOptions);
        profileHeading.Controls.Add(profileOptions);
        profileOptions.Click += (_, _) => profileMenu.Show(profileOptions, new Point(0, profileOptions.Height));
        page.Disposed += (_, _) => profileMenu.Dispose();
#endif
        deleteItem.Click += (_, _) => DeleteActiveSkillProfile();
        _deleteActiveSkillProfile.ForeColor = Color.LightCoral;
        resetItem.Click += (_, _) =>
        {
            if (_activeSkillSnapshot is not { } snapshot) return;
            ShowActiveSkillSnapshot(snapshot);
            _activeSkillStatus.Text = "Edição desfeita. Os ataques equipados foram mantidos.";
            UpdateActiveSkillButtons();
        };
        copyItem.Click += (_, _) =>
        {
            if (_activeSkillProfiles.SelectedItem is not ActiveSkillProfile profile || !_editProfile.Enabled) return;
            for (var i = 0; i < profile.Skills.Length; i++)
                ShowAttackChoice(_activeSkillSlots[i], PalWazaCatalog.GetCatalog().First(s => s.Value == profile.Skills[i]));
            _activeSkillProfileName.Clear();
            _activeSkillStatus.Text = "Cópia carregada para edição. Dê um novo nome para salvá-la.";
            UpdateActiveSkillButtons();
        };

        static void AddButtons(Control card, params PremiumButton[] buttons)
        {
            var bar = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = 38, ColumnCount = buttons.Length, RowCount = 1, BackColor = Card };
            for (var i = 0; i < buttons.Length; i++)
            {
                var button = buttons[i];
                bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F / buttons.Length));
                if (i == buttons.Length - 1) StylePrimaryButton(button);
                else StyleSecondaryButton(button);
                button.Dock = DockStyle.Fill;
                button.Margin = new Padding(2, 2, 2, 0);
                bar.Controls.Add(button, i, 0);
            }
            card.Controls.Add(bar);
            bar.SendToBack();
        }

#if !PAL_WPF
        var hint = MakeLabel("Atualização automática após aplicar, com o módulo UE4SS ativo. Golpes exclusivos podem exigir outra espécie.",
            8.5F, FontStyle.Regular, TextMuted);
        hint.Dock = DockStyle.Fill;
        hint.AutoEllipsis = true;
        details.SetToolTip(_applySelectedActiveSkills, hint.Text);
#endif

        _activeSkillStatus.Text = "Conecte em um mundo solo e atualize a equipe.";
        _activeSkillStatus.ForeColor = TextMuted;
        _activeSkillStatus.TextAlign = ContentAlignment.MiddleLeft;
        _activeSkillStatus.Font = new Font("Segoe UI", 9F);
        _activeSkillStatus.AccessibleName = "Resultado da aplicação";
        Add(_activeSkillStatus, 38);
        _activeSkillStatus.TextChanged += (_, _) =>
        {
            var message = _activeSkillStatus.Text;
            _activeSkillStatus.ForeColor =
                message.Contains("não confirmada", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("falha", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("não foi", StringComparison.OrdinalIgnoreCase)
                ? Color.Gold : message.Contains("IA sincronizada", StringComparison.OrdinalIgnoreCase)
                ? Color.FromArgb(116, 218, 178) : TextMuted;
        };
#if !PAL_WPF
        details.SetToolTip(_applySelectedActiveSkills,
            "Aplica a edição e solicita a atualização automática. Reaplicar repete a solicitação.");
#endif

        _refreshActiveSkillPals.Click += (_, _) => RefreshActiveSkillPals();
        _activeSkillPalSelector.SelectedIndexChanged += (_, _) => LoadActiveSkills();
        _activeSkillProfiles.SelectedIndexChanged += (_, _) => UpdateActiveSkillButtons();
        _activeSkillProfileName.TextChanged += (_, _) => UpdateActiveSkillButtons();
        foreach (var combo in _activeSkillSlots)
        {
            combo.SelectedIndexChanged += (_, _) => UpdateActiveSkillButtons();
            combo.TextChanged += (_, _) => UpdateActiveSkillButtons();
        }
        _saveActiveSkillProfile.Click += (_, _) => SaveActiveSkillProfile();
        _applySelectedActiveSkills.Click += (_, _) => ApplySelectedActiveSkills();
        _applyActiveSkillProfile.Click += (_, _) => ApplyActiveSkillProfile();
        _deleteActiveSkillProfile.Click += (_, _) => DeleteActiveSkillProfile();
        UpdateActiveSkillButtons();
        ApplyAttackPageAppearance(page);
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
            Dock = DockStyle.Fill, FillColor = Card, Radius = 11,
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
        var savedName = (_activeSkillProfiles.SelectedItem as ActiveSkillProfile)?.Name;
        _activeSkillPalSelector.Items.Clear();
        ClearActiveSkillSnapshot();
        if (!_session.TryListPalActiveSkillPals(out var pals))
        {
            _activeSkillStatus.Text = _session.PalActiveSkillStatus;
            UpdateActiveSkillButtons();
            return;
        }
        if (pals.Length == 0)
        {
            _activeSkillStatus.Text = "Adicione um Pal à equipe e clique em Atualizar equipe.";
            UpdateActiveSkillButtons();
            return;
        }
        _activeSkillPalSelector.Items.AddRange(pals);
        var index = Array.FindIndex(pals, pal => pal.InstanceId == previous);
        _activeSkillPalSelector.SelectedIndex = Math.Max(index, 0);
        if (index >= 0 && savedName != null)
            _activeSkillProfiles.SelectedItem = _activeSkillProfiles.Items.Cast<ActiveSkillProfile>()
                .FirstOrDefault(p => string.Equals(p.Name, savedName, StringComparison.OrdinalIgnoreCase));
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
            ShowActiveSkillSnapshot(snapshot);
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
        var key = _activeSkillProfileName.Text.Trim();
        if (_activeSkillProfiles.Items.Cast<ActiveSkillProfile>().Any(p => string.Equals(p.Name, key, StringComparison.OrdinalIgnoreCase)) &&
            !ConfirmProfileChange($"Substituir os ataques do perfil “{key}”?")) return;
        if (_session.TrySavePalActiveSkillProfile(pal, snapshot, skills, _activeSkillProfileName.Text))
        {
            var name = _activeSkillProfileName.Text.Trim();
            var message = _session.PalActiveSkillStatus;
            ReloadProfiles(pal);
            _activeSkillStatus.Text = message;
            _activeSkillProfiles.SelectedItem = _activeSkillProfiles.Items.Cast<ActiveSkillProfile>()
                .FirstOrDefault(profile => string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase));
            UpdateActiveSkillButtons();
            return;
        }
        _activeSkillStatus.Text = _session.PalActiveSkillStatus;
        UpdateActiveSkillButtons();
    }

    private void ApplySelectedActiveSkills()
    {
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal ||
            _activeSkillSnapshot is not { } snapshot || !TryGetSelectedSkillValues(snapshot, out var skills))
            return;
        if (!ConfirmExclusiveSkills(pal, skills)) return;
        CompleteActiveSkillApply(_session.TryApplyPalActiveSkillSelection(pal, snapshot, skills, out var updated), updated);
    }

    private void ApplyActiveSkillProfile()
    {
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal ||
            _activeSkillSnapshot is not { } snapshot || _activeSkillProfiles.SelectedItem is not ActiveSkillProfile profile)
            return;
        if (!ConfirmExclusiveSkills(pal, profile.Skills)) return;
        CompleteActiveSkillApply(_session.TryApplyPalActiveSkillProfile(pal, snapshot, profile, out var updated), updated);
    }

    private bool _syncingAttacks;

    private async void CompleteActiveSkillApply(bool success, ActiveSkillSnapshot updated)
    {
        if (success)
        {
            var message = _session.PalActiveSkillStatus;
            var sync = _session.AttackSyncResult;
            _syncingAttacks = true;
            ShowActiveSkillSnapshot(updated);
            var waiting = message + " Sincronizando IA…";
            _activeSkillStatus.Text = waiting;
            UpdateActiveSkillButtons();
            try
            {
                var result = await sync;
                if (!IsDisposed && ReferenceEquals(_activeSkillSnapshot, updated) &&
                    _session.IsAttached && _activeSkillStatus.Text == waiting)
                    _activeSkillStatus.Text = message + " " + result;
            }
            finally { _syncingAttacks = false; }
            if (IsDisposed) return;
        }
        else
        {
            var failure = _session.PalActiveSkillStatus;
            LoadActiveSkills();
            _activeSkillStatus.Text = failure;
        }
        UpdateActiveSkillButtons();
    }
    private void DeleteActiveSkillProfile()
    {
        if (_activeSkillPalSelector.SelectedItem is not ActiveSkillPal pal ||
            _activeSkillProfiles.SelectedItem is not ActiveSkillProfile profile)
            return;
        if (!ConfirmProfileChange($"Excluir o perfil “{profile.Name}” deste Pal?")) return;
        if (!_session.TryDeletePalActiveSkillProfile(pal, profile))
        {
            _activeSkillStatus.Text = _session.PalActiveSkillStatus;
            UpdateActiveSkillButtons();
            return;
        }
        var message = _session.PalActiveSkillStatus;
        ReloadProfiles(pal);
        _activeSkillStatus.Text = message;
        UpdateActiveSkillButtons();
    }

    private bool ConfirmExclusiveSkills(ActiveSkillPal pal, IEnumerable<ushort> skills)
    {
        var review = skills.Where(id => PalWazaCatalog.NeedsReview(id, pal.Species)).Select(AttackName).ToArray();
        return review.Length == 0 || ConfirmProfileChange(
            $"Estes golpes exclusivos podem não funcionar com {pal}:\n\n{string.Join("\n", review)}\n\nEquipar mesmo assim?");
    }

    private bool ConfirmProfileChange(string question) =>
        MessageBox.Show(this, question, "Perfis de ataques", MessageBoxButtons.YesNo,
            MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    private void ReloadProfiles(ActiveSkillPal pal)
    {
        _activeSkillProfiles.Items.Clear();
        _activeSkillProfiles.Items.AddRange(_session.GetPalActiveSkillProfiles(pal).Cast<object>().ToArray());
    }

    private static string AttackName(ushort id) =>
        PalWazaCatalog.TryGetName(id, out var name) ? name : $"ID {id}";

    private void DrawAttackProfile(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0 || e.Index >= _activeSkillProfiles.Items.Count ||
            _activeSkillProfiles.Items[e.Index] is not ActiveSkillProfile profile) return;
        var selected = (e.State & DrawItemState.Selected) != 0;
        var b = e.Bounds;
        using var fill = new SolidBrush(selected ? DarkAmber.Selection : CardRaised);
        e.Graphics.FillRectangle(fill, b);
        using var edge = new SolidBrush(Accent);
        if (selected) e.Graphics.FillRectangle(edge, b.X, b.Y, 3, b.Height);
        const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
        var row = new Rectangle(b.X + 10, b.Y + 3, Math.Max(1, b.Width - 20), 23);
        TextRenderer.DrawText(e.Graphics, profile.Name, _activeSkillProfiles.Font, row, TextMain, flags);
        row.Y += 21;
        TextRenderer.DrawText(e.Graphics, string.Join("  ·  ", (profile.Skills ?? []).Select(AttackName)),
            _draftHint.Font, row, selected ? Color.Lavender : TextMuted, flags);
        e.DrawFocusRectangle();
    }

    private void ClearActiveSkillSnapshot()
    {
        _activeSkillSnapshot = null;
        _activeSkillProfileName.Clear();
        foreach (var combo in _activeSkillSlots)
        {
            combo.SelectedIndex = -1;
            combo.Text = "";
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
            ShowAttackChoice(combo, i < snapshot.Current.Length ? snapshot.Current[i] : null);
        }
    }

    private static void ShowAttackChoice(AmberFilter combo, ActiveSkill? skill)
    {
        if (skill != null && !PalWazaCatalog.CanEquip(skill.Value))
        {
            combo.SelectedIndex = -1;
            combo.Text = $"{skill.Name} (indisponível)";
            return;
        }
        combo.SelectedItem = skill;
        combo.Text = skill?.Name ?? string.Empty;
    }

    private bool TryGetSelectedSkillValues(ActiveSkillSnapshot snapshot, out ushort[] values)
    {
        values = [];
        if (snapshot.Current.Length is < 1 or > 3)
            return false;
        Span<ushort> selected = stackalloc ushort[snapshot.Current.Length];
        for (var i = 0; i < snapshot.Current.Length; i++)
        {
            var combo = _activeSkillSlots[i];
            if (combo.SelectedItem is not ActiveSkill skill || !PalWazaCatalog.CanEquip(skill.Value) ||
                !string.Equals(combo.Text, skill.Name, StringComparison.CurrentCultureIgnoreCase))
                return false;
            if (selected[..i].Contains(skill.Value)) return false;
            selected[i] = skill.Value;
        }
        values = selected.ToArray();
        return true;
    }

    private bool? _attackConnection;

    private void UpdateAttackConnection()
    {
        if (_attackConnection != (_session.IsAttached && _session.RegistryAvailable))
            UpdateActiveSkillButtons();
    }

    private void UpdateActiveSkillButtons()
    {
        var connected = _session.IsAttached && _session.RegistryAvailable;
        _attackConnection = connected;
        var hasPal = connected && _activeSkillPalSelector.SelectedItem is ActiveSkillPal;
        var hasSnapshot = hasPal && _activeSkillSnapshot is { Current.Length: > 0 };
        var hasSelection = hasSnapshot && TryGetSelectedSkillValues(_activeSkillSnapshot!, out _);
        var profile = _activeSkillProfiles.SelectedItem as ActiveSkillProfile;
        var current = _activeSkillSnapshot?.Current ?? [];
        var ids = profile?.Skills ?? [];
        var editable = hasSnapshot && profile != null &&
            _activeSkillPalSelector.SelectedItem is ActiveSkillPal owner && owner.InstanceId == profile.PalInstanceId &&
            string.Equals(owner.Species, profile.Species, StringComparison.OrdinalIgnoreCase) && ids.Length == current.Length &&
            ids.Distinct().Count() == ids.Length && ids.All(id => PalWazaCatalog.TryGetName(id, out _));
        var compatible = editable && ids.All(PalWazaCatalog.CanEquip);
        var dirty = false;
        var invalid = false;
        var review = false;
        for (var i = 0; i < _equipped.Length; i++)
        {
            var slot = _activeSkillSlots[i];
            var equipped = i < current.Length ? current[i] : null;
            var picked = slot.SelectedItem as ActiveSkill;
            var valid = picked != null && string.Equals(slot.Text, picked.Name, StringComparison.CurrentCultureIgnoreCase);
            var changed = equipped != null && (!valid || picked!.Value != equipped.Value);
            dirty |= changed;
            invalid |= equipped != null && !valid;
            var color = changed ? Accent : TextMuted;
            var label = equipped == null ? (hasPal ? "Espaço indisponível" : "Aguardando Pal") :
                changed ? $"Atual: {equipped.Name}" : "";
            if (valid && equipped != null && _activeSkillPalSelector.SelectedItem is ActiveSkillPal pal &&
                PalWazaCatalog.NeedsReview(picked!.Value, pal.Species))
            {
                review = true;
                color = Color.Gold;
                label = "Exclusivo · compatibilidade incerta";
            }
            _equipped[i].ForeColor = color;
            _equipped[i].Text = label;
        }
        _profileHeading.Text = $"Perfis salvos";
        _draftHint.ForeColor = hasSnapshot && !hasSelection ? Color.Gold : TextMuted;
        _draftHint.Text = !hasSnapshot ? "Selecione um Pal da equipe." :
            invalid ? "Escolha um ataque da lista." : !hasSelection ? "Use ataques diferentes em cada posição." :
            dirty ? "Alterações pendentes" : "";
        _suggestAttacks.Enabled = hasSelection && review;
        if (_suggestAttacks.Enabled)
        {
            _draftHint.ForeColor = Color.Gold;
            _draftHint.Text = "Use Sugerir para testar golpes comuns.";
        }
        _resetAttacks.Enabled = hasSnapshot && dirty;
        _editProfile.Enabled = editable;
        if (editable && !compatible && !dirty)
        {
            _draftHint.Text = "Perfil indisponível. Use Editar cópia.";
            _draftHint.ForeColor = Color.Gold;
        }
        _emptyActiveProfiles.Text = hasSnapshot ? "Salve sua primeira combinação abaixo." : "Selecione um Pal para ver os perfis.";
        _activeSkillPalSelector.Enabled = connected;
        _activeSkillPalSelector.Visible = _activeSkillPalSelector.Items.Count > 0;
        _refreshActiveSkillPals.Enabled = connected;
        _activeSkillProfiles.Visible = _activeSkillProfiles.Items.Count > 0;
        _emptyActiveSkillPals.Visible = _activeSkillPalSelector.Items.Count == 0;
        _emptyActiveProfiles.Visible = _activeSkillProfiles.Items.Count == 0;
        _saveActiveSkillProfile.Enabled = hasSelection && !string.IsNullOrWhiteSpace(_activeSkillProfileName.Text);
        _applySelectedActiveSkills.Enabled = hasSelection && !_syncingAttacks;
        _applySelectedActiveSkills.Text = hasSelection && !dirty ? "Reaplicar" : "Aplicar ataques";
        _applyActiveSkillProfile.Enabled = compatible && !_syncingAttacks;
        _applyActiveSkillProfile.Text = compatible && ids.SequenceEqual(current.Select(s => s.Value))
            ? "Reaplicar perfil" : "Aplicar perfil";
        _deleteActiveSkillProfile.Enabled = hasPal && profile != null;
        SyncProfiles();
    }
}
