using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    private Control BuildMinimapPage()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Background,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        var heading = PageHeading("EXPLORAÇÃO", "Mapa do mundo", "Ative as camadas, selecione um marcador e confira o destino antes de viajar.");
        layout.Controls.Add(heading, 0, 0);

        var content = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 264));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        var filters = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 16,
            Padding = new Padding(12, 11, 12, 10), Margin = new Padding(0, 0, 10, 0) };
        var panel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 8,
            BackColor = Card, Margin = Padding.Empty, Padding = Padding.Empty };
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 35));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

        var filtersTitle = MakeLabel("FILTROS DO MAPA", 9, FontStyle.Bold, TextMuted);
        filtersTitle.Dock = DockStyle.Fill;
        panel.Controls.Add(filtersTitle, 0, 0);
        _minimapSearch.AccessibleName = "Buscar ponto, minério ou Pal (Ctrl+F)";
        _minimapSearch.Dock = DockStyle.Fill;
        _minimapSearch.BackColor = CardRaised;
        _minimapSearch.ForeColor = TextMain;
        _minimapSearch.BorderStyle = BorderStyle.FixedSingle;
        _minimapSearch.Font = new Font("Segoe UI", 9F);
        panel.Controls.Add(_minimapSearch, 0, 1);

        var hint = MakeLabel("Camadas do mapa", 8.5F, FontStyle.Bold, TextMain);
        hint.Dock = DockStyle.Fill;
        panel.Controls.Add(hint, 0, 2);

        var layerList = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, AutoScroll = true, FlowDirection = FlowDirection.TopDown,
            WrapContents = false, BackColor = Card, Margin = Padding.Empty, Padding = new Padding(0, 2, 2, 2)
        };
        layerList.SizeChanged += (_, _) =>
        {
            var width = Math.Max(160, layerList.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 6);
            foreach (Control child in layerList.Controls) child.Width = width;
        };
        foreach (var group in MinimapPoiLayers.GroupBy(layer => layer.Group))
        {
            var groupHeader = MakeLabel(group.Key, 8, FontStyle.Bold, Accent);
            groupHeader.Height = 24;
            groupHeader.Margin = new Padding(0, 7, 0, 1);
            layerList.Controls.Add(groupHeader);
            foreach (var layer in group)
            {
                var check = new CheckBox
                {
                    Text = layer.Label, Tag = layer.LayerId, Enabled = false,
                    AutoSize = false, Height = 25, Checked = false,
                    ForeColor = layer.Color, BackColor = Card, Font = new Font("Segoe UI", 8.5F),
                    UseVisualStyleBackColor = false, Margin = new Padding(0, 0, 0, 1), Padding = new Padding(2, 0, 0, 0)
                };
                check.CheckedChanged += (_, _) => RefreshMinimapFrame();
                _minimapLayerFilters[layer.LayerId] = check;
                layerList.Controls.Add(check);
            }
            if (group.Key == "LOCAIS")
            {
                StyleMinimapCheckBox(_minimapTravelFilter);
                _minimapTravelFilter.Text = "Destinos oficiais ativos";
                _minimapTravelFilter.Height = 25;
                _minimapTravelFilter.Margin = new Padding(0, 0, 0, 1);
                layerList.Controls.Add(_minimapTravelFilter);
            }
            else if (group.Key == "RECURSOS")
            {
                var loadedHeader = MakeLabel("NO MUNDO ATUAL", 7.3F, FontStyle.Bold, TextMuted);
                loadedHeader.Height = 20;
                loadedHeader.Margin = new Padding(0, 8, 0, 1);
                layerList.Controls.Add(loadedHeader);
                StyleMinimapCheckBox(_minimapResourceFilterEnabled);
                _minimapResourceFilterEnabled.Text = "Recursos carregados";
                _minimapResourceFilterEnabled.Height = 25;
                _minimapResourceFilterEnabled.Margin = new Padding(0, 0, 0, 1);
                layerList.Controls.Add(_minimapResourceFilterEnabled);
                _minimapResourceFilter.Items.Clear();
                _minimapResourceFilter.Items.AddRange(ResourceEspCatalog.Options);
                _minimapResourceFilter.SelectedIndex = 0;
                StyleMinimapCombo(_minimapResourceFilter);
                _minimapResourceFilter.Height = 30;
                layerList.Controls.Add(_minimapResourceFilter);
            }
            else if (group.Key == "INIMIGOS")
            {
                var palsHeader = MakeLabel("ALVOS CARREGADOS", 7.3F, FontStyle.Bold, TextMuted);
                palsHeader.Height = 20;
                palsHeader.Margin = new Padding(0, 8, 0, 1);
                layerList.Controls.Add(palsHeader);
                StyleMinimapCheckBox(_minimapPalFilter);
                _minimapPalFilter.Text = "Pals selvagens próximos";
                _minimapPalFilter.Height = 25;
                _minimapPalFilter.Margin = new Padding(0, 0, 0, 1);
                layerList.Controls.Add(_minimapPalFilter);
            }
        }
        panel.Controls.Add(layerList, 0, 3);

        _minimapRefresh.Text = "Atualizar destinos do jogo";
        _minimapRefresh.Enabled = false;
        StyleSecondaryButton(_minimapRefresh);
        _minimapRefresh.Dock = DockStyle.Fill;
        panel.Controls.Add(_minimapRefresh, 0, 4);

        _minimapSelection.Text = "Selecione um ponto no mapa.";
        _minimapSelection.ForeColor = TextMain;
        _minimapSelection.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _minimapSelection.Dock = DockStyle.Fill;
        _minimapSelection.AutoEllipsis = true;
        panel.Controls.Add(_minimapSelection, 0, 5);

        _minimapAction.Text = "Selecione um destino";
        _minimapAction.Enabled = false;
        StylePrimaryButton(_minimapAction);
        _minimapAction.Dock = DockStyle.Fill;
        panel.Controls.Add(_minimapAction, 0, 6);
        filters.Controls.Add(panel);

        var mapCard = new RoundedPanel { Dock = DockStyle.Fill, FillColor = Card, Radius = 16,
            Padding = new Padding(8), Margin = Padding.Empty };
        var mapLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
            BackColor = Card, Margin = Padding.Empty, Padding = Padding.Empty };
        mapLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        mapLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var mapToolbar = new Panel { Dock = DockStyle.Fill, BackColor = Card };
        var mapLabel = MakeLabel("PALPAGOS  ·  MAPA PRINCIPAL", 8.5F, FontStyle.Bold, TextMuted);
        mapLabel.SetBounds(8, 0, 210, 32);
        mapLabel.TextAlign = ContentAlignment.MiddleLeft;
        mapToolbar.Controls.Add(mapLabel);
        _minimapResetView.Text = "Ajustar mapa";
        StyleSecondaryButton(_minimapResetView);
        _minimapResetView.SetBounds(0, 3, 118, 32);
        mapToolbar.Controls.Add(_minimapResetView);
        _focusPlayer.Text = "Meu local";
        _focusDestination.Text = "Ver destino";
        foreach (var button in new[] { _focusPlayer, _focusDestination })
        {
            StyleSecondaryButton(button);
            button.SetBounds(0, 3, 96, 32);
            button.Enabled = false;
            mapToolbar.Controls.Add(button);
        }
        _focusPlayer.Click += (_, _) =>
        {
            if (_lastMinimapPlayer is { } player) _minimapSurface.FocusPosition(player);
        };
        _focusDestination.Click += (_, _) =>
        {
            if (_minimapSurface.SelectedTarget is { } selected) _minimapSurface.FocusPosition(selected.Position);
        };
        mapToolbar.SizeChanged += (_, _) =>
        {
            var width = Math.Min(112, Math.Max(80, (mapToolbar.ClientSize.Width - 16) / 3));
            var right = mapToolbar.ClientSize.Width - 4;
            foreach (var button in new[] { _minimapResetView, _focusDestination, _focusPlayer })
            {
                button.SetBounds(right - width, 3, width, 32);
                right -= width + 4;
            }
            mapLabel.Visible = right >= mapLabel.Right;
        };
        mapLayout.Controls.Add(mapToolbar, 0, 0);
        mapLayout.Controls.Add(_minimapSurface, 0, 1);
        mapCard.Controls.Add(mapLayout);
        content.Controls.Add(filters, 0, 0);
        content.Controls.Add(mapCard, 1, 0);
        layout.Controls.Add(content, 0, 1);

        _minimapStatus.Dock = DockStyle.Fill;
        _minimapStatus.ForeColor = TextMuted;
        _minimapStatus.Font = new Font("Segoe UI", 7.5F);
        _minimapStatus.AutoEllipsis = true;
        _minimapStatus.Text = "Carregando pontos locais…";
        panel.Controls.Add(_minimapStatus, 0, 7);
        return layout;

        static void StyleMinimapCheckBox(CheckBox check)
        {
            check.ForeColor = TextMain;
            check.BackColor = Card;
            check.Font = new Font("Segoe UI", 8.5F);
            check.UseVisualStyleBackColor = false;
            check.AutoSize = false;
            check.AutoEllipsis = true;
        }

        static void StyleMinimapCombo(ComboBox combo)
        {
            combo.BackColor = CardRaised;
            combo.ForeColor = TextMain;
            combo.FlatStyle = FlatStyle.Flat;
            combo.Dock = DockStyle.Fill;
            combo.Margin = new Padding(0, 2, 0, 4);
        }
    }

    private async Task LoadMinimapCatalogAsync()
    {
        if (_minimapCatalog is not null || _loadingMinimapCatalog) return;
        _loadingMinimapCatalog = true;
        try
        {
            var catalog = await MinimapPoiCatalog.LoadAsync();
            if (IsDisposed) return;
            _minimapCatalog = catalog;
            foreach (var layer in MinimapPoiLayers)
            {
                var check = _minimapLayerFilters[layer.LayerId];
                var count = catalog[layer.LayerId].Count();
                check.Text = $"{layer.Label}  ·  {count:N0}";
                check.Enabled = count > 0;
            }
            RefreshMinimapFrame();
        }
        finally
        {
            _loadingMinimapCatalog = false;
        }
    }

    private void RefreshMinimapFrame(bool force = true)
    {
        if (_minimapPage?.Visible != true) return;
        Vector3? playerPosition = null;
        if (_session.IsAttached && _session.TryGetMinimapPlayerPosition(out var currentPosition))
            playerPosition = currentPosition;
        var world = _session.GetMinimapWorld();
        IReadOnlyList<EspMarker> liveMarkers = world != 0 && (_minimapResourceFilterEnabled.Checked || _minimapPalFilter.Checked)
            ? _session.GetMinimapMarkers() : Array.Empty<EspMarker>();
        var worldChanged = world != _lastMinimapWorld;
        if (!force && !worldChanged && ReferenceEquals(liveMarkers, _lastMinimapMarkers))
        {
            if (playerPosition != _lastMinimapPlayer)
            {
                _lastMinimapPlayer = playerPosition;
                _minimapSurface.SetPlayerPosition(playerPosition);
            }
            UpdateMinimapSelection();
            return;
        }
        _lastMinimapWorld = world;
        _lastMinimapPlayer = playerPosition;
        _lastMinimapMarkers = liveMarkers;
        if (worldChanged) _minimapSurface.ClearSelection();
        if (force || worldChanged) UpdateMinimapStaticTargets(world);

        var targets = new List<MinimapTarget>(_minimapStaticTargets.Count + liveMarkers.Count);
        targets.AddRange(_minimapStaticTargets);
        var resourceFilter = _minimapResourceFilter.SelectedItem as string ?? ResourceEspCatalog.All;
        foreach (var marker in liveMarkers)
        {
            if (marker.World != world) continue;
            if (marker.Kind == EspMarkerKind.Resource && _minimapResourceFilterEnabled.Checked &&
                (resourceFilter == ResourceEspCatalog.All || string.Equals(marker.Label, resourceFilter, StringComparison.OrdinalIgnoreCase)))
                targets.Add(new MinimapTarget($"resource:{marker.Actor:X}", marker.Label, marker.Position,
                    marker.Color, MinimapTargetKind.Resource, marker.Actor, marker.World));
            else if (marker.Kind == EspMarkerKind.Pal && _minimapPalFilter.Checked)
                targets.Add(new MinimapTarget($"pal:{marker.Actor:X}", marker.Label, marker.Position,
                    marker.Color, MinimapTargetKind.Pal, marker.Actor, marker.World));
        }
        var search = _minimapSearch.Text.Trim();
        if (search.Length > 0)
            targets.RemoveAll(target => !target.Label.Contains(search, StringComparison.OrdinalIgnoreCase));
        _minimapSurface.SetFrame(playerPosition, targets);
        if (force && !_readingMinimap)
        {
            var source = _minimapCatalog is null ? "Carregando catálogo…" : MinimapPoiCatalog.Status;
            _minimapStatus.Text = $"{source}\nPontos do catálogo são referências. Nós carregados são validados no jogo.";
            _minimapStatus.ForeColor = TextMuted;
        }
    }

    private void UpdateMinimapStaticTargets(ulong world)
    {
        var targets = _minimapStaticTargets;
        targets.Clear();
        if (_minimapTravelFilter.Checked)
        {
            targets.AddRange(_minimapDestinations
                .Where(destination => world != 0 && destination.World == world && MinimapSurface.IsValidPosition(destination.Position))
                .Select(destination => new MinimapTarget("travel:" + destination.GuidText, destination.Id,
                    destination.Position, Color.FromArgb(105, 186, 255), MinimapTargetKind.FastTravel,
                    Destination: destination)));
        }
        if (_minimapCatalog is null) return;
        foreach (var layer in MinimapPoiLayers)
        {
            if (!_minimapLayerFilters[layer.LayerId].Checked) continue;
            foreach (var poi in _minimapCatalog[layer.LayerId])
            {
                if (layer.LayerId == "fast_travel" && targets.Any(target =>
                        target.Kind == MinimapTargetKind.FastTravel && Vector3.DistanceSquared(target.Position, poi.Position) < 22500))
                    continue;
                targets.Add(new MinimapTarget($"poi:{poi.Id}", poi.Name, poi.Position, layer.Color,
                    MinimapTargetKind.CatalogPoi, World: world, LayerId: poi.LayerId, Details: poi.Notes));
            }
        }
    }

    private void UpdateMinimapSelection()
    {
        var target = _minimapSurface.SelectedTarget;
        _focusPlayer.Enabled = _lastMinimapPlayer is { } local && MinimapSurface.IsValidPosition(local);
        _focusDestination.Enabled = target is not null;
        _minimapRefresh.Enabled = _session.IsAttached && _session.RegistryAvailable && !_readingMinimap;
        _minimapSelection.Text = "Clique em um marcador. Clique de novo para alternar pontos próximos.";
        if (target is not null)
        {
            var position = target.Position;
            var distance = _lastMinimapPlayer is { } origin && MinimapSurface.IsValidPosition(origin)
                ? $" · {Vector2.Distance(new(origin.X, origin.Y), new(position.X, position.Y)) / 100:N0} m"
                : "";
            var altitude = target.Kind == MinimapTargetKind.CatalogPoi && position.Z == 0
                ? "altura atual como referência" : $"Z {position.Z / 100:N1} m";
            _minimapSelection.Text = $"{target.Label}{distance}\nX {position.X / 100:N0} · Y {position.Y / 100:N0} · {altitude}";
        }
        _minimapAction.Enabled = (target?.Kind is MinimapTargetKind.FastTravel or MinimapTargetKind.Resource or MinimapTargetKind.CatalogPoi) &&
            (target.Kind != MinimapTargetKind.CatalogPoi || target.World != 0) &&
            _session.IsAttached && _session.RegistryAvailable && !_readingMinimap &&
            _lastMinimapPlayer is { } player && MinimapSurface.IsValidPosition(player);
        _minimapAction.Text = target?.Kind switch
        {
            MinimapTargetKind.FastTravel => "Viajar pelo jogo",
            MinimapTargetKind.Resource => "Teleportar ao recurso",
            MinimapTargetKind.Pal => "Apenas localização",
            MinimapTargetKind.CatalogPoi => "Teleportar ao ponto do catálogo",
            _ => "Selecione um destino"
        };
    }

    private async Task RefreshMinimapDestinations()
    {
        if (_readingMinimap) return;
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _minimapStatus.Text = "Conecte ao personagem em um mundo solo antes de atualizar.";
            _minimapStatus.ForeColor = Warning;
            return;
        }

        _readingMinimap = true;
        _minimapRefresh.Enabled = false;
        _minimapAction.Enabled = false;
        _connectButton.Enabled = false;
        _minimapStatus.Text = "Atualizando os locais oficiais e os alvos carregados no mundo...";
        _minimapStatus.ForeColor = TextMuted;
        _timer.Stop();
        try
        {
            var result = await Task.Run(() =>
            {
                var success = _session.TryListFastTravelDestinations(out var destinations);
                return (success, destinations);
            });
            _minimapDestinations = result.success ? result.destinations.ToArray() : [];
            _minimapStatus.Text = result.success
                ? $"{_minimapDestinations.Count(destination => destination.Position.LengthSquared() > 1)} ponto(s) oficial(is) com posição."
                : _session.FastTravelStatus;
            _minimapStatus.ForeColor = result.success ? Success : Warning;
            RefreshMinimapFrame();
        }
        catch (Exception ex)
        {
            _minimapDestinations = [];
            _minimapStatus.Text = $"Falha ao atualizar destinos: {ex.Message}";
            _minimapStatus.ForeColor = Warning;
            RefreshMinimapFrame();
        }
        finally
        {
            _readingMinimap = false;
            _connectButton.Enabled = true;
            _minimapRefresh.Enabled = _session.IsAttached && _session.RegistryAvailable;
            if (_session.IsAttached) _timer.Start();
            UpdateMinimapSelection();
        }
    }

    private async Task ExecuteMinimapAction()
    {
        var target = _minimapSurface.SelectedTarget;
        if (target is null || !_minimapAction.Enabled || _readingMinimap) return;

        _readingMinimap = true;
        _minimapRefresh.Enabled = false;
        _minimapAction.Enabled = false;
        _connectButton.Enabled = false;
        _timer.Stop();
        _minimapSurface.Enabled = false;
        _minimapStatus.Text = $"Validando o destino {target.Label}...";
        _minimapStatus.ForeColor = TextMuted;
        var marker = new EspMarker(target.Position, target.Label, target.Color,
            EspMarkerKind.Resource, target.Actor, target.World, VisibleOnOverlay: false, VisibleOnMap: true);
        try
        {
            var success = await Task.Run(() => target.Kind switch
            {
                MinimapTargetKind.FastTravel when target.Destination is { } destination => _session.RequestFastTravel(destination),
                MinimapTargetKind.Resource => _session.TeleportToResource(marker),
                MinimapTargetKind.CatalogPoi => _session.TeleportToMapPoint(target.Position, target.Label, target.World),
                _ => false
            });
            _minimapStatus.Text = target.Kind == MinimapTargetKind.FastTravel
                ? _session.FastTravelStatus : _session.PalTravelStatus;
            _minimapStatus.ForeColor = success ? Success : Warning;
        }
        catch (Exception ex)
        {
            _minimapStatus.Text = $"Falha ao teleportar: {ex.Message}";
            _minimapStatus.ForeColor = Warning;
        }
        finally
        {
            _readingMinimap = false;
            _connectButton.Enabled = true;
            _minimapRefresh.Enabled = _session.IsAttached && _session.RegistryAvailable;
            if (_session.IsAttached) _timer.Start();
            _minimapSurface.Enabled = true;
            RefreshMinimapFrame(force: false);
            UpdateMinimapSelection();
        }
    }

}
