namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly TextState _treeEmpty = new();
    private readonly TextState _treeTitle = new TextState { Text = "Destinos internos", ForeColor = TextMain };
    private bool _treeLoaded;
    private void UpdateTreeControls()
    {
        var count = _fastTravelSelector.Items.Count;
        var available = _session.RegistryAvailable && !_travelBusy;
        _refreshFastTravelButton.Enabled = available;
        _fastTravelSelector.Enabled = available && count > 0;
        _travelButton.Enabled = available && _fastTravelSelector.SelectedItem is WorldTreeStop;
        _treeEmpty.Text = !_session.IsAttached ? "Conecte o PalTrainer a um mundo solo."
            : !_session.HasPlayer ? "Aguardando o personagem."
            : !_session.RegistryAvailable ? "Mapa indisponível nesta versão."
            : _travelBusy ? "Aguarde…"
            : _treeLoaded ? "Nenhum destino interno encontrado." : "Atualize para ver os destinos da Árvore.";
    }

    private void BeginTravelOperation()
    {
        _travelBusy = true;
        _noClipToggle.Enabled = _noClipReturn.Enabled = false;
        _timer.Stop();
        _connectButton.Enabled = _refreshFastTravelButton.Enabled = _travelButton.Enabled = false;
        _minimapRefresh.Enabled = _minimapAction.Enabled = false;
        _recoverPlayerNeedsButton.Enabled = _reviveDownedPalsButton.Enabled = false;
        UpdateTreeControls();
    }

    private void EndTravelOperation()
    {
        _travelBusy = false;
        if (IsDisposed) return;
        if (_closeAfterTravel)
        {
            _closeAfterTravel = false;
            Close();
            if (IsDisposed) return;
        }
        _timer.Start();
        RefreshState();
        UpdateMinimapSelection();
    }

    private void SetTreeDestinations(IEnumerable<FastTravelDestination> destinations)
    {
        var previous = (_fastTravelSelector.SelectedItem as WorldTreeStop)?.Destination.GuidText;
        var items = WorldTreeStop.Filter(destinations);
        _fastTravelSelector.BeginUpdate();
        try
        {
            _fastTravelSelector.Items.Clear();
            _fastTravelSelector.Items.AddRange(items.ToArray());
            if (items.Count > 0)
                _fastTravelSelector.SelectedIndex = Math.Max(0, items.FindIndex(item => item.Destination.GuidText == previous));
        }
        finally { _fastTravelSelector.EndUpdate(); }
        _treeTitle.Text = items.Count == 0 ? "Destinos internos" : $"Destinos internos  ·  {items.Count}";
        _treeLoaded = true;
        _fastTravelStatus.Text = items.Count == 0 ? "Abra o mapa da Árvore e atualize novamente." : "";
        _fastTravelStatus.ForeColor = TextMuted;
        UpdateTreeControls();
    }

    private async void RefreshFastTravelDestinations()
    {
        if (_travelBusy || !_session.RegistryAvailable) return;
        BeginTravelOperation();
        _fastTravelStatus.Text = "Atualizando destinos…";
        _fastTravelStatus.ForeColor = TextMuted;
        try
        {
            var result = await Task.Run(() =>
            {
                var success = _session.TryListFastTravelDestinations(out var destinations);
                return (success, destinations);
            });
            if (IsDisposed) return;
            if (result.success)
                SetTreeDestinations(result.destinations);
            else
            {
                _treeLoaded = true;
                _fastTravelSelector.Items.Clear();
                _treeTitle.Text = "Destinos internos";
                _fastTravelStatus.Text = _session.FastTravelStatus;
                _fastTravelStatus.ForeColor = Warning;
            }
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            _treeLoaded = true;
            _fastTravelSelector.Items.Clear();
            _treeTitle.Text = "Destinos internos";
            _fastTravelStatus.Text = $"Falha ao ler o mapa: {ex.Message}";
            _fastTravelStatus.ForeColor = Warning;
        }
        finally { EndTravelOperation(); }
    }

    private void TravelToSelectedDestination()
    {
        if (_travelBusy || !_session.RegistryAvailable || NoClipBlocksTravel(_fastTravelStatus) ||
            _fastTravelSelector.SelectedItem is not WorldTreeStop stop) return;
        _travelButton.Enabled = false;
        try
        {
            var succeeded = _session.RequestFastTravel(stop.Destination);
            _fastTravelStatus.Text = succeeded ? $"Viagem solicitada para {stop.Name}." : _session.FastTravelStatus;
            _fastTravelStatus.ForeColor = succeeded ? Success : Warning;
        }
        catch (Exception ex)
        {
            _fastTravelStatus.Text = $"Falha ao solicitar a viagem: {ex.Message}";
            _fastTravelStatus.ForeColor = Warning;
        }
        finally { UpdateTreeControls(); }
    }
}
