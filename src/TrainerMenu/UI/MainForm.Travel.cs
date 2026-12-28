using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    private Control BuildFastTravelPage()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4,
            AutoScroll = true, BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 208));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 208));
        layout.ClientSizeChanged += (_, _) =>
        {
            var height = Math.Max(208, (layout.ClientSize.Height - 88) / 2);
            if (layout.RowStyles[1].Height == height) return;
            layout.RowStyles[1].Height = height;
            layout.RowStyles[2].Height = height;
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var heading = PageHeading("EXPLORAÇÃO", "Viagem rápida", "Atualize a lista e escolha um destino oficial ou um Pal selvagem próximo.");
        layout.Controls.Add(heading, 0, 0);

        layout.Controls.Add(BuildTravelCard("Destinos do mapa", _fastTravelSelector,
            _refreshFastTravelButton, "Atualizar destinos", _travelButton, "Viajar",
            _fastTravelStatus, "Abra o mapa (M) no jogo e atualize os destinos."), 0, 1);
        layout.Controls.Add(BuildTravelCard("Pals selvagens", _palTravelList,
            _refreshPalTravel, "Atualizar Pals", _teleportToPal, "Teleportar",
            _palTravelStatus, "Atualize a lista para ver os Pals selvagens carregados."), 0, 2);
        return layout;
    }

    private void RefreshTravelLists()
    {
        foreach (var update in _travelListUpdates) update();
    }

    private Control BuildTravelCard(string title, ListBox items, PremiumButton refresh,
        string refreshText, PremiumButton travel, string travelText, Label status, string hint)
    {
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
        var label = MakeLabel(title, 11, FontStyle.Bold, TextMain);
        label.Dock = DockStyle.Fill;
        grid.Controls.Add(label, 0, 0);
        grid.SetColumnSpan(label, 2);

        items.Dock = DockStyle.Fill;
        items.AccessibleName = title;
        items.BackColor = CardRaised;
        items.ForeColor = TextMain;
        items.BorderStyle = BorderStyle.None;
        items.DrawMode = DrawMode.OwnerDrawFixed;
        items.ItemHeight = 36;
        items.DrawItem += DrawTravelRow;
        items.Margin = new Padding(3, 0, 10, 0);
        var listArea = new Panel { Dock = DockStyle.Fill, BackColor = CardRaised, Margin = items.Margin };
        var empty = MakeLabel("", 9, FontStyle.Regular, TextMuted);
        empty.Dock = DockStyle.Fill;
        empty.TextAlign = ContentAlignment.MiddleCenter;
        listArea.Controls.AddRange([empty, items]);
        int lastCount = -1;
        bool lastEnabled = false;
        void UpdateListState()
        {
            var count = items.Items.Count;
            if (lastCount == count && lastEnabled == refresh.Enabled) return;
            lastCount = count;
            lastEnabled = refresh.Enabled;
            items.Visible = count > 0;
            empty.Visible = count == 0;
            label.Text = count == 0 ? title : $"{title}   ·   {count:N0}";
            empty.Text = refresh.Enabled ? $"Use “{refreshText}” para carregar a lista."
                : items == _fastTravelSelector ? "Nenhum destino carregado." : "Nenhum Pal carregado.";
        }
        _travelListUpdates.Add(UpdateListState);
        UpdateListState();
        grid.Controls.Add(listArea, 0, 1);
        grid.SetRowSpan(listArea, 2);

        refresh.Text = refreshText;
        travel.Text = travelText;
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

        status.Text = hint;
        status.ForeColor = TextMuted;
        status.Font = new Font("Segoe UI", 8.3F);
        status.AutoEllipsis = true;
        status.TextAlign = ContentAlignment.MiddleLeft;
        status.Dock = DockStyle.Fill;
        grid.Controls.Add(status, 0, 3);
        grid.SetColumnSpan(status, 2);
        card.Controls.Add(grid);
        return card;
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
        var (name, detail) = list.Items[e.Index] switch
        {
            FastTravelDestination d when d.Id.StartsWith("FTPoint", StringComparison.OrdinalIgnoreCase)
                && int.TryParse(d.Id.AsSpan(7), out var number) => ($"Ponto {number}", d.GuidText[..8]),
            FastTravelDestination d => (d.Id, d.GuidText[..8]),
            PalTravelTarget p => (p.Name, $"Nv. {p.Level}   ·   {p.Distance:N0} m"),
            _ => (list.GetItemText(list.Items[e.Index]) ?? "", "")
        };
        var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
            TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        bounds.Inflate(-10, 0);
        var detailWidth = Math.Min(bounds.Width / 2, TextRenderer.MeasureText(detail, list.Font).Width + 18);
        var meta = new Rectangle(bounds.Right - detailWidth, bounds.Y, detailWidth, bounds.Height);
        bounds.Width = Math.Max(0, bounds.Width - detailWidth - 8);
        TextRenderer.DrawText(e.Graphics, name, list.Font, bounds, list.Enabled ? TextMain : TextMuted, flags);
        meta.Inflate(0, -6);
        using var badge = new SolidBrush(Color.FromArgb(28, Accent));
        e.Graphics.FillRoundedRectangle(badge, meta, 9);
        TextRenderer.DrawText(e.Graphics, detail, list.Font, meta, TextMain, flags | TextFormatFlags.HorizontalCenter);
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
        UpdatePalTravelControls();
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

    private void UpdatePalTravelControls()
    {
        var ready = !_travelBusy && _connectButton.Enabled && _session.IsAttached && _session.RegistryAvailable;
        _refreshPalTravel.Enabled = ready;
        _palTravelList.Enabled = ready && _palTravelList.Items.Count > 0;
        _teleportToPal.Enabled = ready && _palTravelList.SelectedItem is PalTravelTarget;
        RefreshTravelLists();
    }

    private async void RefreshPalTravel()
    {
        if (_travelBusy || !_connectButton.Enabled || !_session.IsAttached || !_session.HasPlayer)
            return;

        BeginTravelOperation();
        _workNavigation!.Enabled = false;
        _palTravelStatus.Text = "Procurando Pals selvagens no mundo carregado…";
        _palTravelStatus.ForeColor = TextMuted;
        var selectedInstance = (_palTravelList.SelectedItem as PalTravelTarget)?.Instance;
        try
        {
            var targets = await Task.Run(_session.ListPalTravelTargets);
            if (IsDisposed || Disposing) return;
            _palTravelList.BeginUpdate();
            try
            {
                _palTravelList.Items.Clear();
                foreach (var target in targets)
                {
                    var index = _palTravelList.Items.Add(target);
                    if (target.Instance == selectedInstance)
                        _palTravelList.SelectedIndex = index;
                }
            }
            finally
            {
                _palTravelList.EndUpdate();
            }
            _palTravelStatus.Text = _session.PalTravelStatus;
            _palTravelStatus.ForeColor = targets.Count > 0 ? TextMuted : Warning;
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            _palTravelList.Items.Clear();
            _palTravelStatus.Text = $"Falha ao atualizar a lista: {ex.Message}";
            _palTravelStatus.ForeColor = Warning;
        }
        finally
        {
            if (!IsDisposed && !Disposing) _workNavigation!.Enabled = true;
            EndTravelOperation();
        }
    }

    private async void RefreshFastTravelDestinations()
    {
        if (_travelBusy) return;
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _fastTravelStatus.Text = "Conecte o trainer ao personagem em um mundo solo antes de atualizar.";
            _fastTravelStatus.ForeColor = Warning;
            return;
        }

        var previous = (_fastTravelSelector.SelectedItem as FastTravelDestination)?.GuidText;
        BeginTravelOperation();
        _fastTravelStatus.Text = "Lendo os ícones de viagem rápida ativos no mapa...";
        try
        {
            var result = await Task.Run(() =>
            {
                var success = _session.TryListFastTravelDestinations(out var destinations);
                return (success, destinations);
            });
            if (IsDisposed || Disposing) return;
            if (result.success)
            {
                var items = result.destinations.ToList();
                _fastTravelSelector.BeginUpdate();
                try
                {
                    _fastTravelSelector.Items.Clear();
                    foreach (var destination in items)
                        _fastTravelSelector.Items.Add(destination);
                    var index = previous is null ? -1 : items.FindIndex(item => item.GuidText == previous);
                    if (items.Count > 0)
                        _fastTravelSelector.SelectedIndex = index >= 0 ? index : 0;
                }
                finally
                {
                    _fastTravelSelector.EndUpdate();
                }
                _fastTravelStatus.Text = _session.FastTravelStatus;
                _fastTravelStatus.ForeColor = Success;
            }
            else
            {
                _fastTravelSelector.Items.Clear();
                _fastTravelStatus.Text = _session.FastTravelStatus;
                _fastTravelStatus.ForeColor = Warning;
            }
        }
        catch (Exception ex)
        {
            if (IsDisposed || Disposing) return;
            _fastTravelSelector.Items.Clear();
            _fastTravelStatus.Text = $"Falha ao ler o mapa: {ex.Message}";
            _fastTravelStatus.ForeColor = Warning;
        }
        finally
        {
            EndTravelOperation();
        }
    }

    private void TravelToSelectedDestination()
    {
        if (_travelBusy || NoClipBlocksTravel(_fastTravelStatus)) return;
        if (_fastTravelSelector.SelectedItem is not FastTravelDestination destination)
        {
            _fastTravelStatus.Text = "Selecione um destino da lista.";
            _fastTravelStatus.ForeColor = Warning;
            return;
        }

        _travelButton.Enabled = false;
        try
        {
            var succeeded = _session.RequestFastTravel(destination);
            _fastTravelStatus.Text = _session.FastTravelStatus;
            _fastTravelStatus.ForeColor = succeeded ? Success : Warning;
        }
        catch (Exception ex)
        {
            _fastTravelStatus.Text = $"Falha ao solicitar a viagem: {ex.Message}";
            _fastTravelStatus.ForeColor = Warning;
        }
        finally
        {
            _travelButton.Enabled = _session.HasPlayer && _fastTravelSelector.SelectedItem is FastTravelDestination;
        }
    }

}
