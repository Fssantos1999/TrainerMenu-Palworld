using System.Numerics;

namespace TrainerMenuExternal;

internal enum MinimapTargetKind { FastTravel, Resource, Pal, CatalogPoi }

internal sealed record MinimapTarget(string Key, string Label, Vector3 Position, Color Color,
    MinimapTargetKind Kind, ulong Actor = 0, ulong World = 0, FastTravelDestination? Destination = null,
    string? LayerId = null, string? Details = null);

internal sealed class MinimapSurface : Control
{
    private static readonly Color Surface = DarkAmber.Canvas;
    private static readonly Color TextMuted = DarkAmber.Muted;
    private static readonly Color PlayerColor = DarkAmber.Gold;
    // T_WorldMap (Palpagos), calibrated against the same 8192 px texture in PalMap.
    private const float WorldMinX = -1099401f;
    private const float WorldMaxX = 349385f;
    private const float WorldMinY = -724397f;
    private const float WorldMaxY = 724389f;
    private const float WorldWidth = WorldMaxX - WorldMinX;
    private const float WorldHeight = WorldMaxY - WorldMinY;

    private Image? _mapImage;
    private Bitmap? _mapOverview;
    private bool _mapLoading;
    private string? _mapError;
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

    public async Task LoadMapAsync()
    {
        if (_mapLoading || _mapImage is not null || _mapError is not null) return;
        _mapLoading = true;
        try
        {
            var (image, overview) = await Task.Run(LoadWorldMap);
            if (IsDisposed)
            {
                image.Dispose();
                overview.Dispose();
                return;
            }
            _mapImage = image;
            _mapOverview = overview;
        }
        catch (Exception ex) when (ex is IOException or ArgumentException or System.Runtime.InteropServices.ExternalException or OutOfMemoryException)
        {
            _mapError = "Não foi possível abrir T_WorldMap.png na pasta Assets.";
        }
        finally
        {
            _mapLoading = false;
            if (!IsDisposed) Invalidate();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _mapOverview?.Dispose();
            _mapImage?.Dispose();
        }
        base.Dispose(disposing);
    }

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

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.Clear(Surface);
        graphics.SetClip(ClientRectangle);
        var mapBounds = GetMapBounds();

        var image = mapBounds.Width <= 2048 ? _mapOverview : _mapImage;
        if (image is not null)
        {
            var visible = RectangleF.Intersect(mapBounds, ClientRectangle);
            if (visible.Width > 0 && visible.Height > 0)
            {
                var scale = image.Width / mapBounds.Width;
                var source = new RectangleF((visible.Left - mapBounds.Left) * scale,
                    (visible.Top - mapBounds.Top) * scale, visible.Width * scale, visible.Height * scale);
                graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                graphics.DrawImage(image, visible, source, GraphicsUnit.Pixel);
            }
        }
        else
        {
            using var errorFont = new Font("Segoe UI", 11F, FontStyle.Bold);
            TextRenderer.DrawText(graphics, _mapError ?? "Carregando mapa local…", errorFont,
                ClientRectangle, Color.White, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            graphics.ResetClip();
            return;
        }

        var brushes = new Dictionary<Color, SolidBrush>();
        using var outlineNormal = new Pen(Color.FromArgb(235, 8, 12, 18), 1.4F);
        using var outlineSelected = new Pen(Color.White, 2.5F);
        try
        {
            for (var i = 0; i <= _targets.Length; i++)
            {
                var target = i == _targets.Length ? _selected : _targets[i];
                if (target is null || (i < _targets.Length && target.Key == _selected?.Key)) continue;
                var point = WorldToScreen(target.Position, mapBounds);
                if (!ClientRectangle.Contains(Point.Round(point))) continue;
                var selected = _selected?.Key == target.Key;
                var size = selected ? 15F : target.Kind == MinimapTargetKind.FastTravel ? 11F : target.Kind == MinimapTargetKind.CatalogPoi ? 7F : 9F;
                var halo = GetBrush(Color.FromArgb(selected ? 80 : 42, target.Color));
                var brush = GetBrush(target.Color);
                var outline = selected ? outlineSelected : outlineNormal;
                graphics.FillEllipse(halo, point.X - size, point.Y - size, size * 2, size * 2);
                graphics.FillEllipse(brush, point.X - size / 2F, point.Y - size / 2F, size, size);
                graphics.DrawEllipse(outline, point.X - size / 2F, point.Y - size / 2F, size, size);

                if (selected)
                {
                    using var nameFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);
                    var labelSize = TextRenderer.MeasureText(target.Label, nameFont);
                    var labelBounds = new Rectangle((int)point.X + 11, (int)point.Y - labelSize.Height / 2,
                        Math.Clamp(labelSize.Width + 14, 80, Math.Min(250, Math.Max(80, ClientSize.Width / 2))), 24);
                    if (labelBounds.Right > ClientSize.Width - 6) labelBounds.X = (int)point.X - labelBounds.Width - 11;
                    using var labelFill = new SolidBrush(Color.FromArgb(238, DarkAmber.Surface));
                    using var labelBorder = new Pen(Color.FromArgb(180, target.Color), 1F);
                    graphics.FillRectangle(labelFill, labelBounds);
                    graphics.DrawRectangle(labelBorder, labelBounds);
                    TextRenderer.DrawText(graphics, target.Label, nameFont, labelBounds, Color.White,
                        TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.LeftAndRightPadding);
                }
            }
        }
        finally
        {
            foreach (var brush in brushes.Values) brush.Dispose();
        }

        SolidBrush GetBrush(Color color)
        {
            if (!brushes.TryGetValue(color, out var brush))
                brushes.Add(color, brush = new SolidBrush(color));
            return brush;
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

        using var footerFill = new SolidBrush(Color.FromArgb(218, DarkAmber.Canvas));
        using var footerFont = new Font("Segoe UI", 8F, FontStyle.Bold);
        var summary = $"ZOOM {_zoom:P0}   ·   {_targets.Length} marcador(es)";
        const string gestures = "roda: zoom   ·   arraste: mover   ·   botão direito: limpar";
        var footer = $"{summary}   ·   {gestures}";
        const TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPrefix;
        int inset = LogicalToDeviceUnits(12);
        int width = Math.Max(1, ClientSize.Width - 2 * inset);
        var textSize = TextRenderer.MeasureText(graphics, footer, footerFont, Size.Empty, flags);
        if (textSize.Width > width)
        {
            footer = $"{summary}\n{gestures}";
            textSize = TextRenderer.MeasureText(graphics, footer, footerFont, new Size(width, int.MaxValue),
                flags | TextFormatFlags.WordBreak);
        }
        int height = Math.Max(LogicalToDeviceUnits(24), textSize.Height + LogicalToDeviceUnits(6));
        var footerBounds = new Rectangle(inset, Math.Max(0, ClientSize.Height - LogicalToDeviceUnits(10) - height), width, height);
        graphics.FillRectangle(footerFill, footerBounds);
        footerBounds.Y += (height - textSize.Height) / 2;
        TextRenderer.DrawText(graphics, footer, footerFont, footerBounds, TextMuted, flags | TextFormatFlags.WordBreak);
        graphics.ResetClip();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        _lastClick = null;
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
        if (e.Button == MouseButtons.Right)
        {
            ClearSelection();
            return;
        }
        if (e.Button != MouseButtons.Left) return;
        _dragging = true;
        _dragMoved = false;
        _dragOrigin = e.Location;
        _panOrigin = _pan;
        Cursor = Cursors.SizeAll;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!_dragging || (Control.MouseButtons & MouseButtons.Left) == 0) return;
        var dx = e.X - _dragOrigin.X;
        var dy = e.Y - _dragOrigin.Y;
        _dragMoved |= Math.Abs(dx) + Math.Abs(dy) > 2;
        if (!_dragMoved) return;
        _lastClick = null;
        _pan = new PointF(_panOrigin.X + dx, _panOrigin.Y + dy);
        ClampPan();
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !_dragging) return;
        _dragging = false;
        Cursor = Cursors.Hand;
        if (!_dragMoved && _mapImage is not null) SelectAt(e.Location);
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
        var x = (position.Y - WorldMinY) / WorldHeight;
        var y = (WorldMaxX - position.X) / WorldWidth;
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

    private static (Image Image, Bitmap Overview) LoadWorldMap()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "T_WorldMap.png");
        var image = Image.FromFile(path);
        Bitmap? overview = null;
        try
        {
            overview = new Bitmap(2048, 2048, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using var graphics = Graphics.FromImage(overview);
            graphics.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBilinear;
            graphics.DrawImage(image, new Rectangle(0, 0, overview.Width, overview.Height));
            return (image, overview);
        }
        catch
        {
            overview?.Dispose();
            image.Dispose();
            throw;
        }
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

}
