using System.Numerics;

namespace TrainerMenuExternal;

internal enum MinimapTargetKind { FastTravel, Resource, Pal, CatalogPoi }

internal sealed record MinimapTarget(string Key, string Label, Vector3 Position, Color Color,
    MinimapTargetKind Kind, ulong Actor = 0, ulong World = 0, FastTravelDestination? Destination = null,
    string? LayerId = null, string? Details = null);

internal sealed class MinimapSurface : Control
{
    private static readonly Color Surface = Color.FromArgb(10, 15, 22);
    private static readonly Color TextMuted = Color.FromArgb(190, 199, 215);
    private static readonly Color PlayerColor = Color.FromArgb(177, 155, 255);
    private const float WorldMinX = -582888f;
    private const float WorldMaxX = 335112f;
    private const float WorldMinY = -301000f;
    private const float WorldMaxY = 617000f;
    private const float WorldWidth = WorldMaxX - WorldMinX;
    private const float WorldHeight = WorldMaxY - WorldMinY;

    private readonly Image? _mapImage = LoadWorldMap();
    private MinimapTarget[] _targets = [];
    private readonly List<(MinimapTarget Target, PointF Position)> _visibleTargets = [];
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

    public MinimapSurface()
    {
        DoubleBuffered = true;
        BackColor = Surface;
        ForeColor = TextMuted;
        MinimumSize = new Size(320, 300);
        AccessibleName = "Mapa local de Palworld com filtros e destinos";
        Cursor = Cursors.Hand;
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
    }

    public void SetFrame(Vector3? playerPosition, IEnumerable<MinimapTarget> targets)
    {
        _playerPosition = playerPosition is { } player && IsValid(player) ? player : null;
        _targets = targets.Where(target => IsValid(target.Position)).ToArray();
        if (_selected is not null)
        {
            var previous = _selected;
            var refreshed = _targets.FirstOrDefault(target => target.Key == previous.Key);
            var resourceMoved = refreshed is { Kind: MinimapTargetKind.Resource } &&
                Vector3.DistanceSquared(previous.Position, refreshed.Position) > 300f * 300f;
            _selected = resourceMoved ? null : refreshed;
        }
        Invalidate();
        SelectedTargetChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSelection()
    {
        if (_selected is null) return;
        _selected = null;
        Invalidate();
        SelectedTargetChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ResetView()
    {
        _zoom = 1f;
        _pan = PointF.Empty;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.Clear(Surface);
        _visibleTargets.Clear();
        graphics.SetClip(ClientRectangle);
        graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
        var mapBounds = GetMapBounds();

        if (_mapImage is not null)
            graphics.DrawImage(_mapImage, mapBounds);
        else
        {
            using var errorFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            TextRenderer.DrawText(graphics, "T_WorldMap.png não encontrado na pasta Assets.", errorFont,
                ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }

        foreach (var target in _targets)
        {
            var point = WorldToScreen(target.Position, mapBounds);
            if (!ClientRectangle.Contains(Point.Round(point))) continue;
            var selected = _selected?.Key == target.Key;
            var size = selected ? 15F : target.Kind == MinimapTargetKind.FastTravel ? 11F : target.Kind == MinimapTargetKind.CatalogPoi ? 7F : 9F;
            using var halo = new SolidBrush(Color.FromArgb(selected ? 80 : 42, target.Color));
            using var brush = new SolidBrush(target.Color);
            using var outline = new Pen(selected ? Color.White : Color.FromArgb(235, 8, 12, 18), selected ? 2.5F : 1.4F);
            graphics.FillEllipse(halo, point.X - size, point.Y - size, size * 2, size * 2);
            graphics.FillEllipse(brush, point.X - size / 2F, point.Y - size / 2F, size, size);
            graphics.DrawEllipse(outline, point.X - size / 2F, point.Y - size / 2F, size, size);
            _visibleTargets.Add((target, point));

            if (selected)
            {
                using var nameFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                var labelSize = TextRenderer.MeasureText(target.Label, nameFont);
                var labelBounds = new Rectangle((int)point.X + 11, (int)point.Y - labelSize.Height / 2,
                    Math.Clamp(labelSize.Width + 14, 80, Math.Min(250, Math.Max(80, ClientSize.Width / 2))), 24);
                if (labelBounds.Right > ClientSize.Width - 6) labelBounds.X = (int)point.X - labelBounds.Width - 11;
                using var labelFill = new SolidBrush(Color.FromArgb(238, 13, 17, 26));
                using var labelBorder = new Pen(Color.FromArgb(180, target.Color), 1F);
                graphics.FillRectangle(labelFill, labelBounds);
                graphics.DrawRectangle(labelBorder, labelBounds);
                TextRenderer.DrawText(graphics, target.Label, nameFont, labelBounds, Color.White,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.LeftAndRightPadding);
            }
        }

        if (_playerPosition is { } player)
        {
            var point = WorldToScreen(player, mapBounds);
            if (ClientRectangle.Contains(Point.Round(point)))
            {
                using var halo = new SolidBrush(Color.FromArgb(100, PlayerColor));
                using var brush = new SolidBrush(PlayerColor);
                using var outline = new Pen(Color.White, 2F);
                graphics.FillEllipse(halo, point.X - 12, point.Y - 12, 24, 24);
                graphics.FillEllipse(brush, point.X - 6, point.Y - 6, 12, 12);
                graphics.DrawEllipse(outline, point.X - 6, point.Y - 6, 12, 12);
            }
        }

        using var footerFill = new SolidBrush(Color.FromArgb(218, 10, 15, 22));
        using var footerFont = new Font("Segoe UI", 8F, FontStyle.Bold);
        var footer = $"ZOOM {_zoom:P0}   ·   {_targets.Length} marcador(es)   ·   roda do mouse: zoom   ·   arraste: mover";
        var footerBounds = new Rectangle(12, Math.Max(8, ClientSize.Height - 34), Math.Max(80, ClientSize.Width - 24), 24);
        graphics.FillRectangle(footerFill, footerBounds);
        TextRenderer.DrawText(graphics, footer, footerFont, footerBounds, TextMuted,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        graphics.ResetClip();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        var oldBounds = GetMapBounds();
        var anchorX = (e.X - oldBounds.Left) / oldBounds.Width;
        var anchorY = (e.Y - oldBounds.Top) / oldBounds.Height;
        _zoom = Math.Clamp(_zoom * (e.Delta > 0 ? 1.18f : 1f / 1.18f), 0.75f, 8f);
        var newBounds = GetMapBounds();
        _pan.X += e.X - (newBounds.Left + anchorX * newBounds.Width);
        _pan.Y += e.Y - (newBounds.Top + anchorY * newBounds.Height);
        ClampPan();
        Invalidate();
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var selected = _visibleTargets
            .Where(entry => DistanceSquared(entry.Position, e.Location) <= 15 * 15)
            .OrderBy(entry => DistanceSquared(entry.Position, e.Location))
            .Select(entry => entry.Target)
            .FirstOrDefault();
        if (selected is not null)
        {
            _selected = selected;
            _dragging = false;
            Invalidate();
            SelectedTargetChanged?.Invoke(this, EventArgs.Empty);
            return;
        }
        _selected = null;
        _dragging = true;
        _dragMoved = false;
        _dragOrigin = e.Location;
        _panOrigin = _pan;
        Cursor = Cursors.SizeAll;
        SelectedTargetChanged?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging || (Control.MouseButtons & MouseButtons.Left) == 0) return;
        var dx = e.X - _dragOrigin.X;
        var dy = e.Y - _dragOrigin.Y;
        _dragMoved |= Math.Abs(dx) + Math.Abs(dy) > 2;
        _pan = new PointF(_panOrigin.X + dx, _panOrigin.Y + dy);
        ClampPan();
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left) return;
        _dragging = false;
        Cursor = Cursors.Hand;
        if (!_dragMoved) Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        if ((Control.MouseButtons & MouseButtons.Left) == 0)
        {
            _dragging = false;
            Cursor = Cursors.Hand;
        }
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
        var x = (position.X - WorldMinX) / WorldWidth;
        var y = (WorldMaxY - position.Y) / WorldHeight;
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

    private static Image? LoadWorldMap()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "T_WorldMap.png");
        return File.Exists(path) ? Image.FromFile(path) : null;
    }

    private static float DistanceSquared(PointF point, Point other)
    {
        var dx = point.X - other.X;
        var dy = point.Y - other.Y;
        return dx * dx + dy * dy;
    }

    public static bool IsValidPosition(Vector3 value) => float.IsFinite(value.X) && float.IsFinite(value.Y) && float.IsFinite(value.Z) &&
        value.X >= WorldMinX && value.X <= WorldMaxX && value.Y >= WorldMinY && value.Y <= WorldMaxY &&
        value.LengthSquared() > 1 && value.LengthSquared() < 1e14f;

    private static bool IsValid(Vector3 value) => IsValidPosition(value);
}
