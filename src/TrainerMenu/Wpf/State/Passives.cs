namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly ChoiceState _passivePal = new();
    private readonly ChoiceState _currentPassives = new();
    private readonly ChoiceState _availablePassives = new() { Editable = true };
    private readonly CommandState _refreshPassivePals = new() { Text = "Atualizar equipe" };
    private readonly CommandState _replacePassive = new() { Text = "Substituir" };
    private readonly TextState _passiveStatus = new();
    private readonly TextState _emptyPassives = new();
    private readonly TextState _emptyCatalog = new();
    private readonly TextState _replacementEffect = new() { ForeColor = TextMuted };
    private readonly TextState _passiveCount = new();
    private PalPassiveSnapshot? _passiveSnapshot;
    private void InitializePassives()
    {
        _emptyCatalog.Text = "Catálogo de passivas";
        _passiveStatus.Text = "Conecte em um mundo solo e atualize a equipe.";
        _refreshPassivePals.Click += (_, _) => RefreshPassivePals();
        _passivePal.SelectedIndexChanged += (_, _) => LoadPassives();
        _currentPassives.SelectedIndexChanged += (_, _) => UpdatePassiveButtons();
        _availablePassives.TextChanged += (_, _) => UpdatePassiveButtons();
        _replacePassive.Click += (_, _) => ReplacePassive();
        UpdatePassiveButtons();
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

    private void UpdatePassiveButtons()
    {
        var connected = _session.IsAttached && _session.RegistryAvailable;
        var ready = connected && _passiveSnapshot is { Current.Length: > 0 };
        var next = FindNewPassive();
        _emptyPassives.Text = _passiveSnapshot is null ? "Selecione um Pal da equipe." : "Este Pal não tem passivas.";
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
