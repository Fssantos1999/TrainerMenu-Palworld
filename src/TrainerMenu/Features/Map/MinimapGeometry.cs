using System.Numerics;

namespace TrainerMenuExternal;

internal enum MinimapTargetKind { FastTravel, Resource, Pal, CatalogPoi }

internal sealed record MinimapTarget(string Key, string Label, Vector3 Position, Color Color,
    MinimapTargetKind Kind, ulong Actor = 0, ulong World = 0, FastTravelDestination? Destination = null,
    string? LayerId = null, string? Details = null);

internal sealed partial class MinimapSurface
{
    private MinimapTarget[] _targets = [];
    private Vector3? _playerPosition;
    private MinimapTarget? _selected;
    private float _zoom = 1f;
    private PointF _pan;
    private Point _dragOrigin;
    private PointF _panOrigin;
    private bool _dragging;
    private bool _dragMoved;

    public event EventHandler? SelectedTargetChanged;
    public MinimapTarget? SelectedTarget => _selected;
    public float Zoom => _zoom;

    public void SetFrame(Vector3? playerPosition, IEnumerable<MinimapTarget> targets)
    {
        _playerPosition = GetDrawablePlayerPosition(playerPosition);
        _targets = targets.Where(target => IsValidPosition(target.Position)).ToArray();
        if (_selected is not null)
        {
            var previous = _selected;
            var refreshed = _targets.FirstOrDefault(target => target.Key == previous.Key);
            if (refreshed is { Kind: MinimapTargetKind.Resource })
                _selected = refreshed.World == previous.World &&
                    PalTravelEditor.MatchesSelectedResource(previous.Label, previous.Position, refreshed.Label, refreshed.Position)
                    ? previous : null;
            else
                _selected = refreshed;
        }
        Invalidate();
        SelectedTargetChanged?.Invoke(this, EventArgs.Empty);
    }

    public void SetPlayerPosition(Vector3? playerPosition)
    {
        var position = GetDrawablePlayerPosition(playerPosition);
        if (_playerPosition == position) return;
        _playerPosition = position;
        Invalidate();
    }

    private static Vector3? GetDrawablePlayerPosition(Vector3? position) =>
        position is { } player && IsValidPosition(player) ? player : null;

    public void ClearSelection()
    {
        _lastClick = null;
        if (_selected is null) return;
        _selected = null;
        Invalidate();
        SelectedTargetChanged?.Invoke(this, EventArgs.Empty);
    }

    public void FocusPosition(Vector3 position)
    {
        if (!IsValidPosition(position)) return;
        _lastClick = null;
        _zoom = Math.Max(4f, _zoom);
        _pan = PointF.Empty;
        var point = WorldToScreen(position, GetMapBounds());
        _pan = new PointF(ClientSize.Width / 2f - point.X, ClientSize.Height / 2f - point.Y);
        ClampPan();
        Invalidate();
    }

    public void ResetView()
    {
        _lastClick = null;
        _zoom = 1f;
        _pan = PointF.Empty;
        Invalidate();
    }

    private Point? _lastClick;

    private void SelectAt(Point location)
    {
        if (_lastClick is { } anchor && DistanceSquared(anchor, location) <= 9)
            location = anchor;
        var bounds = GetMapBounds();
        var hits = new List<(MinimapTarget Target, float Distance)>();
        foreach (var target in _targets)
        {
            var point = WorldToScreen(target.Position, bounds);
            var distance = DistanceSquared(point, location);
            if (distance <= 15 * 15 && ClientRectangle.Contains(Point.Round(point)))
                hits.Add((target, distance));
        }

        var ordered = hits.OrderBy(hit => hit.Distance)
            .ThenBy(hit => hit.Target.Key, StringComparer.Ordinal).ToArray();
        var index = 0;
        if (_lastClick is { } previous && DistanceSquared(previous, location) <= 9 && ordered.Length > 1)
        {
            var current = Array.FindIndex(ordered, hit => hit.Target.Key == _selected?.Key);
            index = (current + 1) % ordered.Length;
        }
        _lastClick = location;
        _selected = ordered.Length == 0 ? null : ordered[index].Target;
        Invalidate();
        SelectedTargetChanged?.Invoke(this, EventArgs.Empty);
    }

    private RectangleF GetMapBounds()
    {
        var side = Math.Max(1, Math.Min(ClientSize.Width, ClientSize.Height) - 24) * _zoom;
        var centerX = ClientSize.Width / 2F + _pan.X;
        var centerY = ClientSize.Height / 2F + _pan.Y;
        return new RectangleF(centerX - side / 2F, centerY - side / 2F, side, side);
    }

    private PointF WorldToScreen(Vector3 position, RectangleF mapBounds)
    {
        var x = (position.Y - WorldMapBounds.WorldMinY) / WorldMapBounds.WorldHeight;
        var y = (WorldMapBounds.WorldMaxX - position.X) / WorldMapBounds.WorldWidth;
        return new PointF(mapBounds.Left + x * mapBounds.Width, mapBounds.Top + y * mapBounds.Height);
    }

    private void ClampPan()
    {
        if (_zoom <= 1f)
        {
            _pan = PointF.Empty;
            return;
        }
        var side = Math.Min(ClientSize.Width, ClientSize.Height) - 24;
        var maxX = Math.Max(0, (side * _zoom - ClientSize.Width) / 2F);
        var maxY = Math.Max(0, (side * _zoom - ClientSize.Height) / 2F);
        _pan.X = Math.Clamp(_pan.X, -maxX, maxX);
        _pan.Y = Math.Clamp(_pan.Y, -maxY, maxY);
    }

    private static float DistanceSquared(PointF point, Point other)
    {
        var dx = point.X - other.X;
        var dy = point.Y - other.Y;
        return dx * dx + dy * dy;
    }

    public static bool IsValidPosition(Vector3 value) => WorldMapBounds.IsValidPosition(value);


    internal void ZoomAt(Point e, int delta)
    {
        _lastClick = null;
        var oldBounds = GetMapBounds();
        var anchorX = (e.X - oldBounds.Left) / oldBounds.Width;
        var anchorY = (e.Y - oldBounds.Top) / oldBounds.Height;
        _zoom = Math.Clamp(_zoom * (delta > 0 ? 1.18f : 1f / 1.18f), 0.75f, 8f);
        var newBounds = GetMapBounds();
        _pan.X += e.X - (newBounds.Left + anchorX * newBounds.Width);
        _pan.Y += e.Y - (newBounds.Top + anchorY * newBounds.Height);
        ClampPan();
        Invalidate();
    }

    internal void PanTo(Point e)
    {
        var dx = e.X - _dragOrigin.X;
        var dy = e.Y - _dragOrigin.Y;
        _dragMoved |= Math.Abs(dx) + Math.Abs(dy) > 2;
        if (!_dragMoved) return;
        _lastClick = null;
        _pan = new PointF(_panOrigin.X + dx, _panOrigin.Y + dy);
        ClampPan();
        Invalidate();
    }
}
