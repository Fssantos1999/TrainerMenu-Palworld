using System.Globalization;
using W = System.Windows;
using Input = System.Windows.Input;
using M = System.Windows.Media;
using System.Windows.Media.Imaging;

namespace TrainerMenuExternal;

internal sealed partial class MinimapSurface : W.FrameworkElement
{
    private readonly Dictionary<Color, (M.Brush Fill, M.Brush Halo)> _brushes = [];
    private readonly M.Typeface _type = new("Segoe UI Semibold");
    private BitmapImage? _mapImage;
    private BitmapSource? _overview;
    private string? _mapError;
    private Task? _load;
    private readonly M.Pen _edge = new(Brush(DarkAmber.Canvas), 1.4);
    private readonly M.Pen _active = new(Brush(DarkAmber.Ink), 2);
    private Size ClientSize => new((int)Math.Round(ActualWidth), (int)Math.Round(ActualHeight));
    private Rectangle ClientRectangle => new(Point.Empty, ClientSize);
    internal bool Enabled { get => IsEnabled; set => IsEnabled = value; }
    internal bool Ready => _mapImage != null;
    private void Invalidate() => InvalidateVisual();

    public MinimapSurface()
    {
        ClipToBounds = true;
        Focusable = true;
        Cursor = Input.Cursors.Hand;
        W.Automation.AutomationProperties.SetName(this, "Mapa local de Palworld com filtros e destinos");
        M.RenderOptions.SetBitmapScalingMode(this, M.BitmapScalingMode.Linear);
        SizeChanged += (_, _) => { ClampPan(); Invalidate(); };
    }

    public Task LoadMapAsync() => _load ??= DecodeAsync();
    private async Task DecodeAsync()
    {
        try
        {
            (_mapImage, _overview) = await Task.Run(() =>
            {
                using var file = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "T_WorldMap.png"));
                var bitmap = new BitmapImage();
                bitmap.BeginInit();
                bitmap.CacheOption = BitmapCacheOption.OnLoad;
                bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
                bitmap.StreamSource = file;
                bitmap.EndInit();
                bitmap.Freeze();
                double ratio = Math.Min(1, 2048d / bitmap.PixelWidth);
                var reduced = new TransformedBitmap(bitmap, new M.ScaleTransform(ratio, ratio));
                reduced.Freeze();
                return (bitmap, reduced);
            });
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException
            or ArgumentException or FormatException or System.Runtime.InteropServices.ExternalException or OutOfMemoryException)
        {
            _mapError = "Não foi possível abrir T_WorldMap.png na pasta Assets.";
        }
        Invalidate();
    }

    private static M.Brush Brush(Color color, byte alpha = 255)
    {
        var brush = new M.SolidColorBrush(M.Color.FromArgb(alpha, color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    private M.FormattedText Label(string value, double size, string token, double width) =>
        new(value, CultureInfo.CurrentCulture, W.FlowDirection.LeftToRight, _type, size,
            (M.Brush)FindResource(token), M.VisualTreeHelper.GetDpi(this).PixelsPerDip)
        { MaxTextWidth = Math.Max(1, width), Trimming = W.TextTrimming.CharacterEllipsis };

    protected override void OnRender(M.DrawingContext dc)
    {
        var view = new W.Rect(RenderSize);
        dc.DrawRectangle((M.Brush)FindResource("Canvas"), null, view);
        if (ActualWidth < 50 || ActualHeight < 50) return;
        if (_mapImage == null)
        {
            var message = Label(_mapError ?? "Carregando mapa local…", 14, "Muted", ActualWidth);
            message.TextAlignment = W.TextAlignment.Center;
            dc.DrawText(message, new(0, (ActualHeight - message.Height) / 2));
            return;
        }
        var bounds = GetMapBounds();
        var image = bounds.Width * M.VisualTreeHelper.GetDpi(this).DpiScaleX <= 2048 ? _overview : _mapImage;
        dc.DrawImage(image, new(bounds.X, bounds.Y, bounds.Width, bounds.Height));
        foreach (var target in _targets)
            if (target.Key != _selected?.Key) DrawMarker(target, false);
        if (_selected != null) DrawMarker(_selected, true);
        if (_playerPosition is { } player)
        {
            var p = WorldToScreen(player, bounds);
            W.Point center = new(p.X, p.Y);
            dc.DrawEllipse(Brush(DarkAmber.Gold, 100), null, center, 12, 12);
            dc.DrawEllipse((M.Brush)FindResource("Gold"), _active, center, 6, 6);
        }
        var info = Label($"ZOOM {_zoom:P0}   ·   {_targets.Length} marcador(es)   ·   roda: zoom   ·   arraste: mover   ·   botão direito: limpar",
            11.5, "Muted", ActualWidth - 40);
        info.TextAlignment = W.TextAlignment.Center;
        var strip = new W.Rect(12, ActualHeight - info.Height - 22, ActualWidth - 24, info.Height + 12);
        dc.DrawRoundedRectangle(Brush(DarkAmber.Canvas, 225), null, strip, 6, 6);
        dc.DrawText(info, new(20, strip.Top + 6));

        void DrawMarker(MinimapTarget target, bool selected)
        {
            var point = WorldToScreen(target.Position, bounds);
            W.Point center = new(point.X, point.Y);
            if (!view.Contains(center)) return;
            if (!_brushes.TryGetValue(target.Color, out var ink))
                _brushes[target.Color] = ink = (Brush(target.Color), Brush(target.Color, 42));
            double radius = selected ? 7.5 : target.Kind switch
            {
                MinimapTargetKind.FastTravel => 5.5, MinimapTargetKind.CatalogPoi => 3.5, _ => 4.5
            };
            dc.DrawEllipse(selected ? Brush(target.Color, 80) : ink.Halo, null, center, radius * 2, radius * 2);
            dc.DrawEllipse(ink.Fill, selected ? _active : _edge, center, radius, radius);
            if (!selected) return;
            var label = Label(target.Label, 12, "Ink", Math.Min(236, ActualWidth / 2));
            label.MaxLineCount = 1;
            var width = Math.Min(ActualWidth - 8, Math.Max(80, label.Width + 16));
            var left = point.X + width + 18 > ActualWidth ? point.X - width - 12 : point.X + 12;
            var box = new W.Rect(Math.Clamp(left, 4, ActualWidth - width - 4), Math.Clamp(point.Y - 13, 4, ActualHeight - 30), width, 26);
            dc.DrawRoundedRectangle((M.Brush)FindResource("Surface"), new M.Pen(ink.Fill, 1), box, 5, 5);
            dc.DrawText(label, new(box.X + 8, box.Y + 5));
        }
    }

    private Point Local(Input.MouseEventArgs e)
    {
        var p = e.GetPosition(this);
        return new((int)Math.Round(p.X), (int)Math.Round(p.Y));
    }

    protected override void OnMouseWheel(Input.MouseWheelEventArgs e)
    {
        ZoomAt(Local(e), e.Delta);
        e.Handled = true;
    }

    protected override void OnMouseDown(Input.MouseButtonEventArgs e)
    {
        Focus();
        if (e.ChangedButton == Input.MouseButton.Right) { ClearSelection(); e.Handled = true; return; }
        if (e.ChangedButton != Input.MouseButton.Left || !CaptureMouse()) return;
        _dragging = true;
        _dragMoved = false;
        _dragOrigin = Local(e);
        _panOrigin = _pan;
        Cursor = Input.Cursors.SizeAll;
        e.Handled = true;
    }

    protected override void OnMouseMove(Input.MouseEventArgs e)
    {
        if (_dragging && e.LeftButton == Input.MouseButtonState.Pressed) PanTo(Local(e));
    }

    protected override void OnMouseUp(Input.MouseButtonEventArgs e)
    {
        if (!_dragging || e.ChangedButton != Input.MouseButton.Left) return;
        bool select = !_dragMoved && Ready;
        ReleaseMouseCapture();
        if (select) SelectAt(Local(e));
        e.Handled = true;
    }

    protected override void OnLostMouseCapture(Input.MouseEventArgs e)
    {
        _dragging = false;
        Cursor = Input.Cursors.Hand;
    }
}
