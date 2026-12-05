using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed class ChestOverlay : Form
{
    private const float DegreesToRadians = MathF.PI / 180;
    private const int LabelWidth = 180;
    private const int LabelHeight = 23;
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
        if (!TryGetGameBounds(session.ProcessId, out var bounds) ||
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
        var pitch = _camera.Rotation.X * DegreesToRadians;
        var yaw = _camera.Rotation.Y * DegreesToRadians;
        var roll = _camera.Rotation.Z * DegreesToRadians;
        var forward = new Vector3(MathF.Cos(pitch) * MathF.Cos(yaw), MathF.Cos(pitch) * MathF.Sin(yaw), MathF.Sin(pitch));
        var right = new Vector3(-MathF.Sin(yaw), MathF.Cos(yaw), 0);
        var up = Vector3.Cross(forward, right);
        var cameraRight = right * MathF.Cos(roll) - up * MathF.Sin(roll);
        var cameraUp = up * MathF.Cos(roll) + right * MathF.Sin(roll);
        var center = new PointF(ClientSize.Width / 2f, ClientSize.Height / 2f);
        var focal = center.X / MathF.Tan(_camera.FieldOfView * DegreesToRadians / 2);

        var occupied = new List<RectangleF>();
        foreach (var marker in _markers.OrderBy(marker => Vector3.DistanceSquared(marker.Position, _camera.Position)))
        {
            var delta = marker.Position + new Vector3(0, 0, 65) - _camera.Position;
            var depth = Vector3.Dot(delta, forward);
            if (depth < 10)
                continue;
            var x = center.X + focal * Vector3.Dot(delta, cameraRight) / depth;
            var y = center.Y - focal * Vector3.Dot(delta, cameraUp) / depth;
            var label = new RectangleF(x - LabelWidth / 2f, y - LabelHeight - 6, LabelWidth, LabelHeight);
            if (label.Left < 4 || label.Right > ClientSize.Width - 4 ||
                label.Top < 4 || y > ClientSize.Height - 4 || occupied.Any(other => other.IntersectsWith(label)))
                continue;

            occupied.Add(label);
            graphics.FillRectangle(_labelBackground, label);
            using var markerBrush = new SolidBrush(marker.Color);
            using var markerLine = new Pen(marker.Color, 1.5f);
            graphics.DrawLine(markerLine, x, label.Bottom, x, y);
            graphics.FillEllipse(markerBrush, x - 2, y - 2, 4, 4);
            graphics.DrawString($"{marker.Label}  {delta.Length() / 100:0} m", _labelFont, markerBrush, label, _textFormat);
        }

        if (_markers.Length > 0)
        {
            var nearest = _markers.OrderBy(marker => Vector3.DistanceSquared(marker.Position, _camera.Position)).First();
            var delta = nearest.Position - _camera.Position;
            var direction = MathF.Atan2(Vector3.Dot(delta, right),
                Vector3.Dot(delta, new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0)));
            var indicator = new RectangleF(ClientSize.Width - 290, 20, 270, 30);
            graphics.FillRectangle(_labelBackground, indicator);
            using var nearestBrush = new SolidBrush(nearest.Color);
            graphics.DrawString($"Mais próximo · {nearest.Label}  {delta.Length() / 100:0} m", _labelFont, nearestBrush,
                new RectangleF(indicator.X + 10, indicator.Y, indicator.Width - 20, indicator.Height), _textFormat);
            var arrowCenter = new PointF(indicator.X + 16, indicator.Y + 15);
            var arrowX = MathF.Sin(direction);
            var arrowY = -MathF.Cos(direction);
            graphics.FillPolygon(nearestBrush, new PointF[]
            {
                new(arrowCenter.X + 9 * arrowX, arrowCenter.Y + 9 * arrowY),
                new(arrowCenter.X - 4 * arrowX - 5 * arrowY, arrowCenter.Y - 4 * arrowY + 5 * arrowX),
                new(arrowCenter.X - 4 * arrowX + 5 * arrowY, arrowCenter.Y - 4 * arrowY - 5 * arrowX)
            });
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

    private static bool TryGetGameBounds(int processId, out Rectangle bounds)
    {
        bounds = default;
        var hWnd = GetForegroundWindow();
        if (processId == 0 || hWnd == IntPtr.Zero ||
            GetWindowThreadProcessId(hWnd, out var foregroundProcess) == 0 || foregroundProcess != processId ||
            !GetClientRect(hWnd, out var rect) || rect.Right < 320 || rect.Bottom < 180)
            return false;

        var title = new System.Text.StringBuilder(128);
        GetWindowText(hWnd, title, title.Capacity);
        if (title.ToString().Trim() != "Pal")
            return false;

        var origin = new WinPoint();
        if (!ClientToScreen(hWnd, ref origin))
            return false;

        bounds = new Rectangle(origin.X, origin.Y, rect.Right, rect.Bottom);
        return true;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinPoint { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    private struct WinRect { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out int processId);
    [DllImport("user32.dll")]
    private static extern bool GetClientRect(IntPtr window, out WinRect rect);
    [DllImport("user32.dll")]
    private static extern bool ClientToScreen(IntPtr window, ref WinPoint point);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr window, System.Text.StringBuilder text, int maxLength);
}
