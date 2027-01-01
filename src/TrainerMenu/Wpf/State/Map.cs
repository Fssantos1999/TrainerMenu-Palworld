using System.Numerics;
namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly List<FieldState> _layers = [];
    private void InitializeMap()
    {
        _fastTravelSelector.AccessibleName = "Destinos internos da Árvore do Mundo";
        _refreshFastTravelButton.Text = "Atualizar";
        _travelButton.Text = "Viajar";
        _minimapSearch.AccessibleName = "Buscar ponto, minério ou Pal (Ctrl+F)";
        foreach (var group in MinimapPoiLayers.GroupBy(layer => layer.Group))
        {
            var groupHeader = new TextState { Text = group.Key, ForeColor = Accent };
            _layers.Add(groupHeader);
            foreach (var layer in group)
            {
                var check = new ToggleState { Text = layer.Label, Enabled = false, ForeColor = layer.Color };
                check.CheckedChanged += (_, _) => RefreshMinimapFrame();
                _minimapLayerFilters[layer.LayerId] = check;
                _layers.Add(check);
            }
            if (group.Key == "LOCAIS")
            {
                _minimapTravelFilter.Text = "Destinos oficiais ativos";
                _layers.Add(_minimapTravelFilter);
            }
            else if (group.Key == "RECURSOS")
            {
                var loadedHeader = new TextState { Text = "NO MUNDO ATUAL", ForeColor = TextMuted };
                _layers.Add(loadedHeader);
                _minimapResourceFilterEnabled.Text = "Recursos carregados";
                _layers.Add(_minimapResourceFilterEnabled);
                _minimapResourceFilter.Items.Clear();
                _minimapResourceFilter.Items.AddRange(ResourceEspCatalog.Options);
                _minimapResourceFilter.SelectedIndex = 0;
                _layers.Add(_minimapResourceFilter);
            }
            else if (group.Key == "INIMIGOS")
            {
                var palsHeader = new TextState { Text = "ALVOS CARREGADOS", ForeColor = TextMuted };
                _layers.Add(palsHeader);
                _minimapPalFilter.Text = "Pals selvagens próximos";
                _layers.Add(_minimapPalFilter);
            }
        }
        _minimapRefresh.Text = "Atualizar destinos do jogo";
        _minimapRefresh.Enabled = false;
        _minimapSelection.Text = "Selecione um ponto no mapa.";
        _minimapSelection.ForeColor = TextMain;
        _minimapAction.Text = "Selecione um destino";
        _minimapAction.Enabled = false;
        _minimapResetView.Text = "Ajustar mapa";
        _focusPlayer.Text = "Meu local";
        _focusDestination.Text = "Ver destino";
        _focusPlayer.Click += (_, _) =>
        {
            if (_lastMinimapPlayer is { } player) _minimapSurface.FocusPosition(player);
        };
        _focusDestination.Click += (_, _) =>
        {
            if (_minimapSurface.SelectedTarget is { } selected) _minimapSurface.FocusPosition(selected.Position);
        };
        _minimapStatus.ForeColor = TextMuted;
        _minimapStatus.Text = "Carregando pontos locais…";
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
        if (!IsMapPageActive) return;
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
        if (force && !_travelBusy)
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
        _minimapRefresh.Enabled = _session.IsAttached && _session.RegistryAvailable && !_travelBusy;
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
            _session.IsAttached && _session.RegistryAvailable && !_travelBusy &&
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
        if (_travelBusy) return;
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _minimapStatus.Text = "Conecte ao personagem em um mundo solo antes de atualizar.";
            _minimapStatus.ForeColor = Warning;
            return;
        }

        BeginTravelOperation();
        _minimapStatus.Text = "Atualizando os locais oficiais e os alvos carregados no mundo...";
        _minimapStatus.ForeColor = TextMuted;
        try
        {
            var result = await Task.Run(() =>
            {
                var success = _session.TryListFastTravelDestinations(out var destinations);
                return (success, destinations);
            });
            if (IsDisposed) return;
            _minimapDestinations = result.success ? result.destinations.ToArray() : [];
            _minimapStatus.Text = result.success
                ? $"{_minimapDestinations.Count(destination => destination.Position.LengthSquared() > 1)} ponto(s) oficial(is) com posição."
                : _session.FastTravelStatus;
            _minimapStatus.ForeColor = result.success ? Success : Warning;
            RefreshMinimapFrame();
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            _minimapDestinations = [];
            _minimapStatus.Text = $"Falha ao atualizar destinos: {ex.Message}";
            _minimapStatus.ForeColor = Warning;
            RefreshMinimapFrame();
        }
        finally
        {
            EndTravelOperation();
        }
    }

    private async Task ExecuteMinimapAction()
    {
        var target = _minimapSurface.SelectedTarget;
        if (target is null || !_minimapAction.Enabled || _travelBusy || NoClipBlocksTravel(_minimapStatus)) return;

        BeginTravelOperation();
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
            if (IsDisposed) return;
            _minimapStatus.Text = target.Kind == MinimapTargetKind.FastTravel
                ? _session.FastTravelStatus : _session.PalTravelStatus;
            _minimapStatus.ForeColor = success ? Success : Warning;
        }
        catch (Exception ex)
        {
            if (IsDisposed) return;
            _minimapStatus.Text = $"Falha ao teleportar: {ex.Message}";
            _minimapStatus.ForeColor = Warning;
        }
        finally
        {
            if (!IsDisposed) _minimapSurface.Enabled = true;
            EndTravelOperation();
            if (!IsDisposed) RefreshMinimapFrame(force: false);
        }
    }

}
