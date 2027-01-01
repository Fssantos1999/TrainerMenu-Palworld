using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal readonly record struct OverlayLabel(RectangleF Box, PointF Point, Color Color, string Text);
internal readonly record struct OverlayIndicator(RectangleF Box, Color Color, string Text, PointF Tip, PointF Left, PointF Right);

internal sealed class OverlayGeometry
{
    private const float DegreesToRadians = MathF.PI / 180;
    private const int LabelWidth = 180;
    private const int LabelHeight = 23;
    private readonly List<OverlayLabel> _labels = [];
    public IReadOnlyList<OverlayLabel> Labels => _labels;
    public OverlayIndicator? Indicator { get; private set; }

    public void Project(EspMarker[] markers, ChestCamera camera, Size size)
    {
        _labels.Clear();
        Indicator = null;
        if (markers.Length == 0 || size.Width < 1 || size.Height < 1 ||
            !Finite(camera.Position) || !Finite(camera.Rotation) || !(camera.FieldOfView is > 0 and < 180)) return;
        var pitch = camera.Rotation.X * DegreesToRadians;
        var yaw = camera.Rotation.Y * DegreesToRadians;
        var roll = camera.Rotation.Z * DegreesToRadians;
        var forward = new Vector3(MathF.Cos(pitch) * MathF.Cos(yaw), MathF.Cos(pitch) * MathF.Sin(yaw), MathF.Sin(pitch));
        var right = new Vector3(-MathF.Sin(yaw), MathF.Cos(yaw), 0);
        var up = Vector3.Cross(forward, right);
        var cameraRight = right * MathF.Cos(roll) - up * MathF.Sin(roll);
        var cameraUp = up * MathF.Cos(roll) + right * MathF.Sin(roll);
        var center = new PointF(size.Width / 2f, size.Height / 2f);
        var focal = center.X / MathF.Tan(camera.FieldOfView * DegreesToRadians / 2);

        EspMarker? nearest = null;
        foreach (var marker in markers.Where(m => m.VisibleOnOverlay && Finite(m.Position)).OrderBy(marker => Vector3.DistanceSquared(marker.Position, camera.Position)))
        {
            nearest ??= marker;
            var delta = marker.Position + new Vector3(0, 0, 65) - camera.Position;
            var depth = Vector3.Dot(delta, forward);
            if (depth < 10)
                continue;
            var x = center.X + focal * Vector3.Dot(delta, cameraRight) / depth;
            var y = center.Y - focal * Vector3.Dot(delta, cameraUp) / depth;
            var label = new RectangleF(x - LabelWidth / 2f, y - LabelHeight - 6, LabelWidth, LabelHeight);
            if (!float.IsFinite(x) || !float.IsFinite(y) || label.Left < 4 || label.Right > size.Width - 4 ||
                label.Top < 4 || y > size.Height - 4 || Overlaps(label))
                continue;

            _labels.Add(new(label, new(x, y), marker.Color, $"{marker.Label}  {delta.Length() / 100:0} m"));
        }

        if (nearest != null)
        {
            var delta = nearest.Position - camera.Position;
            var direction = MathF.Atan2(Vector3.Dot(delta, right),
                Vector3.Dot(delta, new Vector3(MathF.Cos(yaw), MathF.Sin(yaw), 0)));
            var indicator = new RectangleF(size.Width - 290, 20, 270, 30);
            var arrowCenter = new PointF(indicator.X + 16, indicator.Y + 15);
            var arrowX = MathF.Sin(direction);
            var arrowY = -MathF.Cos(direction);
            Indicator = new(indicator, nearest.Color, $"Mais próximo · {nearest.Label}  {delta.Length() / 100:0} m",
                new(arrowCenter.X + 9 * arrowX, arrowCenter.Y + 9 * arrowY),
                new(arrowCenter.X - 4 * arrowX - 5 * arrowY, arrowCenter.Y - 4 * arrowY + 5 * arrowX),
                new(arrowCenter.X - 4 * arrowX + 5 * arrowY, arrowCenter.Y - 4 * arrowY - 5 * arrowX));
        }
    }

    private bool Overlaps(RectangleF label)
    {
        foreach (var other in _labels)
            if (other.Box.IntersectsWith(label)) return true;
        return false;
    }

    private static bool Finite(Vector3 point) =>
        float.IsFinite(point.X) && float.IsFinite(point.Y) && float.IsFinite(point.Z);

    internal static bool TryGetGameBounds(int processId, out Rectangle bounds)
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
