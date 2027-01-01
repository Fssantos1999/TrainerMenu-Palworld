using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using W = System.Windows;
using M = System.Windows.Media;

namespace TrainerMenuExternal;

internal sealed class ChestOverlay : IDisposable
{
    private const int ExtendedStyle = -20;
    private const long PassThrough = 0x08000000 | 0x00000080 | 0x00000020;
    private const uint NoActivate = 0x0010;
    private OverlayCanvas? _canvas;
    private W.Window? _window;
    private nint _handle;
    private Rectangle _bounds;
    private bool _disposed;

    public void UpdateFrame(TrainerSession session)
    {
        if (_disposed) return;
        if (!OverlayGeometry.TryGetGameBounds(session.ProcessId, out var bounds) ||
            !session.TryGetEspView(out var markers, out var camera))
        {
            Hide();
            return;
        }
        Present(bounds, markers, camera);
    }

    internal void Present(Rectangle bounds, EspMarker[] markers, ChestCamera camera)
    {
        if (_disposed) return;
        if (markers.Length == 0 || bounds.Width < 320 || bounds.Height < 180)
        {
            Hide();
            return;
        }
        if (_window == null)
        {
            _canvas = new OverlayCanvas();
            _window = new W.Window
            {
                Title = "PalTrainer · Sobreposição",
                WindowStyle = W.WindowStyle.None, ResizeMode = W.ResizeMode.NoResize,
                AllowsTransparency = true, Background = M.Brushes.Transparent,
                ShowInTaskbar = false, ShowActivated = false, Focusable = false,
                IsHitTestVisible = false, Topmost = true,
                Width = 320, Height = 180, Content = _canvas
            };
            _window.Closed += (_, _) => { _window = null; _canvas = null; _handle = 0; _bounds = default; };
            _window.DpiChanged += (_, _) => _bounds = default;
            _handle = new WindowInteropHelper(_window).EnsureHandle();
        }

        if (!_window.IsVisible)
        {
            // A janela só é exibida se os cliques e o foco continuarem com o jogo.
            var style = GetWindowLongPtrW(_handle, ExtendedStyle);
            if (style == 0) return;
            SetWindowLongPtrW(_handle, ExtendedStyle, (nint)((long)style | PassThrough));
            if (((long)GetWindowLongPtrW(_handle, ExtendedStyle) & PassThrough) != PassThrough) return;
        }
        if (_bounds != bounds)
        {
            // ClientToScreen devolve pixels físicos, inclusive em monitores com origem negativa.
            if (!SetWindowPos(_handle, -1, bounds.X, bounds.Y, bounds.Width, bounds.Height, NoActivate))
            {
                Hide();
                return;
            }
            _bounds = bounds;
        }
        _canvas!.SetFrame(markers, camera);
        if (!_window.IsVisible) _window.Show();
    }

    public void Hide()
    {
        if (_window?.IsVisible == true) _window.Hide();
        _canvas?.SetFrame([], default);
        _bounds = default;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _window?.Close();
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern nint SetWindowLongPtrW(nint window, int index, nint value);
    [DllImport("user32.dll")]
    private static extern bool SetWindowPos(nint window, nint order, int x, int y, int width, int height, uint flags);
}

internal sealed class OverlayCanvas : W.FrameworkElement
{
    private readonly OverlayGeometry _geometry = new();
    private readonly M.Typeface _font = new("Segoe UI Bold");
    private readonly Dictionary<Color, M.Pen> _inks = [];
    private readonly M.Brush _surface = Ink(DarkAmber.Surface, 240);
    private EspMarker[] _markers = [];
    private ChestCamera _camera;

    internal void SetFrame(EspMarker[] markers, ChestCamera camera)
    {
        if (markers.Length == 0 && _markers.Length == 0) return;
        _markers = markers;
        _camera = camera;
        InvalidateVisual();
    }

    private static M.Brush Ink(Color color, byte alpha)
    {
        var brush = new M.SolidColorBrush(M.Color.FromArgb(alpha, color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    private M.Pen Pen(Color color)
    {
        if (_inks.TryGetValue(color, out var ink)) return ink;
        ink = new M.Pen(Ink(color, color.A), 1.5);
        ink.Freeze();
        return _inks[color] = ink;
    }

    protected override void OnRender(M.DrawingContext dc)
    {
        if (_markers.Length == 0) return;
        var dpi = M.VisualTreeHelper.GetDpi(this);
        _geometry.Project(_markers, _camera, new Size((int)Math.Round(ActualWidth), (int)Math.Round(ActualHeight)));
        foreach (var marker in _geometry.Labels)
        {
            var pen = Pen(marker.Color);
            var point = ToPoint(marker.Point);
            Caption(marker.Box, marker.Text, pen.Brush, 5);
            dc.DrawLine(pen, new(point.X, marker.Box.Bottom), point);
            dc.DrawEllipse(pen.Brush, null, point, 2, 2);
        }
        if (_geometry.Indicator is { } nearest)
        {
            var brush = Pen(nearest.Color).Brush;
            Caption(nearest.Box, nearest.Text, brush, 29);
            var arrow = new M.StreamGeometry();
            using (var context = arrow.Open())
            {
                context.BeginFigure(ToPoint(nearest.Tip), true, true);
                context.LineTo(ToPoint(nearest.Left), true, false);
                context.LineTo(ToPoint(nearest.Right), true, false);
            }
            arrow.Freeze();
            dc.DrawGeometry(brush, null, arrow);
        }

        static W.Point ToPoint(PointF p) => new(p.X, p.Y);
        void Caption(RectangleF box, string value, M.Brush color, int inset)
        {
            dc.DrawRoundedRectangle(_surface, null, new(box.X, box.Y, box.Width, box.Height), 5, 5);
            var label = new M.FormattedText(value, CultureInfo.CurrentCulture, W.FlowDirection.LeftToRight,
                _font, 12, color, dpi.PixelsPerDip)
            {
                MaxTextWidth = box.Width - inset - 5, MaxLineCount = 1,
                TextAlignment = W.TextAlignment.Center, Trimming = W.TextTrimming.CharacterEllipsis
            };
            dc.DrawText(label, new(box.X + inset, box.Y + (box.Height - label.Height) / 2));
        }
    }
}
