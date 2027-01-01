using System.Drawing.Drawing2D;

namespace TrainerMenuExternal;

internal sealed class ChestOverlay : Form
{
    private readonly OverlayGeometry _geometry = new();
    private static readonly Color TransparentColor = Color.Fuchsia;
    private static readonly Color Accent = Color.FromArgb(218, 186, 255);
    private readonly Font _labelFont = new("Segoe UI", 9, FontStyle.Bold);
    private readonly SolidBrush _labelBackground = new(Color.FromArgb(23, 18, 36));
    private readonly SolidBrush _accent = new(Accent);
    private readonly StringFormat _textFormat = new() { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    private EspMarker[] _markers = [];
    private ChestCamera _camera;

    public ChestOverlay()
    {
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;
        TopMost = true;
        BackColor = TransparentColor;
        TransparencyKey = TransparentColor;
        DoubleBuffered = true;
    }

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var parameters = base.CreateParams;
            // The overlay passes clicks through to Palworld and never takes keyboard focus.
            parameters.ExStyle |= 0x08000000 | 0x00000080 | 0x00000020;
            return parameters;
        }
    }

    public void UpdateFrame(TrainerSession session)
    {
        if (!OverlayGeometry.TryGetGameBounds(session.ProcessId, out var bounds) ||
            !session.TryGetEspView(out _markers, out _camera))
        {
            if (Visible)
                Hide();
            return;
        }

        if (Bounds != bounds)
            Bounds = bounds;
        if (!Visible)
            Show();
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var graphics = e.Graphics;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        _geometry.Project(_markers, _camera, ClientSize);
        foreach (var marker in _geometry.Labels)
        {
            var (x, y) = (marker.Point.X, marker.Point.Y);
            graphics.FillRectangle(_labelBackground, marker.Box);
            using var markerBrush = new SolidBrush(marker.Color);
            using var markerLine = new Pen(marker.Color, 1.5f);
            graphics.DrawLine(markerLine, x, marker.Box.Bottom, x, y);
            graphics.FillEllipse(markerBrush, x - 2, y - 2, 4, 4);
            graphics.DrawString(marker.Text, _labelFont, markerBrush, marker.Box, _textFormat);
        }

        if (_geometry.Indicator is { } nearest)
        {
            var indicator = nearest.Box;
            graphics.FillRectangle(_labelBackground, indicator);
            using var nearestBrush = new SolidBrush(nearest.Color);
            graphics.DrawString(nearest.Text, _labelFont, nearestBrush,
                new RectangleF(indicator.X + 10, indicator.Y, indicator.Width - 20, indicator.Height), _textFormat);
            graphics.FillPolygon(nearestBrush, new PointF[] { nearest.Tip, nearest.Left, nearest.Right });
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _labelFont.Dispose();
            _labelBackground.Dispose();
            _accent.Dispose();
            _textFormat.Dispose();
        }
        base.Dispose(disposing);
    }
}
