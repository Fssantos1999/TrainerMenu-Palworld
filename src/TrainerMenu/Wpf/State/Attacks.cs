namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly ChoiceState _activeSkillPalSelector = new();
    private readonly CommandState _refreshActiveSkillPals = new() { Text = "Atualizar equipe" };
    private readonly ChoiceState[] _activeSkillSlots = [new(), new(), new()];
    private readonly ChoiceState _activeSkillProfiles = new();
    private readonly InputState _activeSkillProfileName = new();
    private readonly CommandState _saveActiveSkillProfile = new() { Text = "Salvar perfil" };
    private readonly CommandState _applySelectedActiveSkills = new() { Text = "Aplicar ataques" };
    private readonly CommandState _applyActiveSkillProfile = new() { Text = "Aplicar perfil" };
    private readonly CommandState _deleteActiveSkillProfile = new() { Text = "Excluir" };
    private readonly CommandState _suggestAttacks = new() { Text = "Sugerir" };
    private readonly CommandState _resetAttacks = new() { Text = "Desfazer" };
    private readonly CommandState _editProfile = new() { Text = "Editar cópia" };
    private readonly TextState[] _equipped = new TextState[3];
    private readonly TextState _draftHint = new();
    private readonly TextState _profileHeading = new TextState { Text = "", ForeColor = TextMain };
    private readonly TextState _activeSkillStatus = new();
    private readonly TextState _emptyActiveProfiles = new();
    private ActiveSkillSnapshot? _activeSkillSnapshot;
    private void InitializeAttacks()
    {
        for (var i = 0; i < _activeSkillSlots.Length; i++)
        {
            _equipped[i] = new();
            var combo = _activeSkillSlots[i];
            combo.Editable = true;
            combo.AccessibleName = $"Ataque {i + 1}";
            combo.Items.AddRange(PalWazaCatalog.GetCatalog().Where(s => PalWazaCatalog.CanEquip(s.Value)).ToArray());
        }
        _activeSkillProfiles.AccessibleName = "Perfis salvos deste Pal";
        _activeSkillProfileName.AccessibleName = "Nome do perfil";
        _activeSkillProfileName.MaxLength = 40;
        _activeSkillProfileName.PlaceholderText = "Nome do perfil  ·  Ex.: Chefes, fogo ou exploração";
        var suggestItem = _attackActions.Suggest;
        var resetItem = _attackActions.Reset;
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
        var copyItem = _attackActions.Copy;
        var deleteItem = _attackActions.Delete;
        deleteItem.Click += (_, _) => DeleteActiveSkillProfile();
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

        _activeSkillStatus.Text = "Conecte em um mundo solo e atualize a equipe.";
        _activeSkillStatus.AccessibleName = "Resultado da aplicação";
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
        MessageBox.Show(this, question, "Perfis de ataques", System.Windows.MessageBoxButton.YesNo,
            System.Windows.MessageBoxImage.Question, System.Windows.MessageBoxResult.No) == System.Windows.MessageBoxResult.Yes;

    private void ReloadProfiles(ActiveSkillPal pal)
    {
        _activeSkillProfiles.Items.Clear();
        _activeSkillProfiles.Items.AddRange(_session.GetPalActiveSkillProfiles(pal).Cast<object>().ToArray());
    }

    private static string AttackName(ushort id) =>
        PalWazaCatalog.TryGetName(id, out var name) ? name : $"ID {id}";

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

    private static void ShowAttackChoice(ChoiceState combo, ActiveSkill? skill)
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
        _refreshActiveSkillPals.Enabled = connected;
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
