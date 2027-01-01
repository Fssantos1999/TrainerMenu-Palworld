namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly Label _treeEmpty = MakeLabel("", 10, FontStyle.Regular, TextMuted);
    private readonly Label _treeTitle = MakeLabel("Destinos internos", 11, FontStyle.Bold, TextMain);
    private bool _treeLoaded;

    private Control BuildFastTravelPage()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = Background, Margin = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.Controls.Add(PageHeading("EXPLORAÇÃO", "Árvore do Mundo",
            "Abra o mapa do jogo (M) e clique em Atualizar. Selecione um destino para viajar."), 0, 0);
        var items = _fastTravelSelector;
        var refresh = _refreshFastTravelButton;
        var travel = _travelButton;
        var status = _fastTravelStatus;
        var card = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 15,
            Padding = new Padding(16, 10, 16, 8), Margin = new Padding(0, 0, 0, 12) };
        var grid = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Card,
            ColumnCount = 2, RowCount = 4, Margin = Padding.Empty };
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 154));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        _treeTitle.Dock = DockStyle.Fill;
        grid.Controls.Add(_treeTitle, 0, 0);
        grid.SetColumnSpan(_treeTitle, 2);

        items.Dock = DockStyle.Fill;
        items.AccessibleName = "Destinos internos da Árvore do Mundo";
        items.BackColor = CardRaised;
        items.ForeColor = TextMain;
        items.BorderStyle = BorderStyle.None;
        items.DrawMode = DrawMode.OwnerDrawFixed;
        items.ItemHeight = 32;
        items.DrawItem += DrawTravelRow;
        var listArea = new Panel { Dock = DockStyle.Fill, BackColor = CardRaised, Margin = new Padding(3, 0, 10, 0) };
        _treeEmpty.Dock = DockStyle.Fill;
        _treeEmpty.TextAlign = ContentAlignment.MiddleCenter;
        listArea.Controls.AddRange([_treeEmpty, items]);
        grid.Controls.Add(listArea, 0, 1);
        grid.SetRowSpan(listArea, 2);

        refresh.Text = "Atualizar";
        travel.Text = "Viajar";
        StyleSecondaryButton(refresh);
        StylePrimaryButton(travel);
        foreach (var button in new[] { refresh, travel })
        {
            button.Dock = DockStyle.Top;
            button.Height = 38;
            button.Margin = Padding.Empty;
        }
        grid.Controls.Add(refresh, 1, 1);
        grid.Controls.Add(travel, 1, 2);

        status.ForeColor = TextMuted;
        status.Font = new Font("Segoe UI", 8.3F);
        status.AutoEllipsis = true;
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.Dock = DockStyle.Fill;
        grid.Controls.Add(status, 0, 3);
        grid.SetColumnSpan(status, 2);
        card.Controls.Add(grid);
        layout.Controls.Add(card, 0, 1);
        return layout;
    }

    private void UpdateTreeControls()
    {
        var count = _fastTravelSelector.Items.Count;
        var available = _session.RegistryAvailable && !_travelBusy;
        _refreshFastTravelButton.Enabled = available;
        _fastTravelSelector.Enabled = available && count > 0;
        _travelButton.Enabled = available && _fastTravelSelector.SelectedItem is WorldTreeStop;
        _fastTravelSelector.Visible = count > 0;
        _treeEmpty.Visible = count == 0;
        _treeEmpty.Text = !_session.IsAttached ? "Conecte o PalTrainer a um mundo solo."
            : !_session.HasPlayer ? "Aguardando o personagem."
            : !_session.RegistryAvailable ? "Mapa indisponível nesta versão."
            : _travelBusy ? "Aguarde…"
            : _treeLoaded ? "Nenhum destino interno encontrado." : "Atualize para ver os destinos da Árvore.";
    }

    private static void DrawTravelRow(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0 || e.Index >= list.Items.Count) return;
        var selected = e.State.HasFlag(DrawItemState.Selected);
        var bounds = e.Bounds;
        using var fill = new SolidBrush(selected ? AccentSoft : CardRaised);
        e.Graphics.FillRectangle(fill, bounds);
        if (selected)
        {
            using var marker = new SolidBrush(Accent);
            e.Graphics.FillRectangle(marker, bounds.Left, bounds.Top + 3, 3, bounds.Height - 6);
        }
        bounds.Inflate(-12, 0);
        TextRenderer.DrawText(e.Graphics, list.GetItemText(list.Items[e.Index]), list.Font, bounds,
            selected ? Accent : list.Enabled ? TextMain : TextMuted, TextFormatFlags.SingleLine |
            TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        e.DrawFocusRectangle();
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
        if (IsDisposed || Disposing) return;
        if (_closeAfterTravel)
        {
            _closeAfterTravel = false;
            Close();
            if (IsDisposed || Disposing) return;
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
            if (IsDisposed || Disposing) return;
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
            if (IsDisposed || Disposing) return;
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
