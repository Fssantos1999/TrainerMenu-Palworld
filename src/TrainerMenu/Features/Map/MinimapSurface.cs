using System.Numerics;

namespace TrainerMenuExternal;

internal sealed partial class MinimapSurface : Control
{
    private static readonly Color Surface = DarkAmber.Canvas;
    private static readonly Color TextMuted = DarkAmber.Muted;
    private static readonly Color PlayerColor = DarkAmber.Gold;
    private Image? _mapImage;
    private Bitmap? _mapOverview;
    private bool _mapLoading;
    private string? _mapError;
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
        ZoomAt(e.Location, e.Delta);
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
        PanTo(e.Location);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (e.Button != MouseButtons.Left || !_dragging) return;
        _dragging = false;
        Cursor = Cursors.Hand;
        if (!_dragMoved && _mapImage is not null) SelectAt(e.Location);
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

}
