using System.Drawing.Drawing2D;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private enum WildIcon { Paw, Clear, Star, StarFilled, Check, Target, Info, Sliders, Chart, Shield, Sword, Bookmark, Pin }

    private static void DrawWildIcon(Graphics g, Rectangle bounds, int dpi, Color color, WildIcon icon)
    {
        if (bounds.Width < 2 || bounds.Height < 2) return;
        float scale = Math.Min(dpi / 96f, Math.Min(bounds.Width, bounds.Height) / 24f);
        var state = g.Save();
        try
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(bounds.Left + bounds.Width / 2f, bounds.Top + bounds.Height / 2f);
            g.ScaleTransform(scale, scale);
            using var pen = new Pen(color, 1.55f)
            {
                StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round
            };
            using var fill = new SolidBrush(color);

            if (icon == WildIcon.Clear)
            {
                g.DrawLine(pen, -4.5f, -4.5f, 4.5f, 4.5f);
                g.DrawLine(pen, 4.5f, -4.5f, -4.5f, 4.5f);
            }
            else if (icon == WildIcon.Check)
            {
                pen.Width = 2;
                g.DrawLines(pen, new PointF[] { new(-5.5f, 0), new(-1.5f, 4), new(6f, -4) });
            }
            else if (icon == WildIcon.Target)
            {
                g.DrawEllipse(pen, -7, -7, 14, 14);
                g.DrawEllipse(pen, -3, -3, 6, 6);
                g.DrawLine(pen, 0, -9, 0, -6);
                g.DrawLine(pen, 0, 6, 0, 9);
                g.DrawLine(pen, -9, 0, -6, 0);
                g.DrawLine(pen, 6, 0, 9, 0);
            }
            else if (icon == WildIcon.Info)
            {
                g.DrawEllipse(pen, -7, -7, 14, 14);
                g.DrawLine(pen, 0, -0.7f, 0, 3.5f);
                g.FillEllipse(fill, -0.9f, -4.2f, 1.8f, 1.8f);
            }
            else if (icon == WildIcon.Pin)
            {
                using var pin = new GraphicsPath();
                pin.AddArc(-6.5f, -9, 13, 13, 180, 180);
                pin.AddBezier(6.5f, -2.5f, 6.5f, 2, 2, 6, 0, 9);
                pin.AddBezier(0, 9, -2, 6, -6.5f, 2, -6.5f, -2.5f);
                g.DrawPath(pen, pin);
                g.DrawEllipse(pen, -2.25f, -4.75f, 4.5f, 4.5f);
            }
            else if (icon == WildIcon.Sliders)
            {
                for (int y = -6; y <= 6; y += 6)
                {
                    int x = y == 0 ? 3 : -3;
                    g.DrawLine(pen, -8, y, x - 2, y);
                    g.DrawEllipse(pen, x - 2, y - 2, 4, 4);
                    g.DrawLine(pen, x + 2, y, 8, y);
                }
            }
            else if (icon == WildIcon.Chart)
            {
                pen.Width = 3;
                g.DrawLine(pen, -6, 7, -6, 2);
                g.DrawLine(pen, 0, 7, 0, -2);
                g.DrawLine(pen, 6, 7, 6, -7);
            }
            else if (icon == WildIcon.Shield)
            {
                using var shield = new GraphicsPath();
                shield.AddLines(new Point[] { new(-7, -5), new(0, -8), new(7, -5), new(7, 0) });
                shield.AddBezier(7, 0, 7, 4, 4, 7, 0, 9);
                shield.AddBezier(0, 9, -4, 7, -7, 4, -7, 0);
                shield.CloseFigure();
                g.DrawPath(pen, shield);
                g.DrawLines(pen, new Point[] { new(-3, 0), new(-1, 2), new(3, -2) });
            }
            else if (icon == WildIcon.Sword)
            {
                g.DrawPolygon(pen, new Point[] { new(-5, 2), new(4, -7), new(8, -8), new(7, -4), new(-2, 5) });
                g.DrawLine(pen, -7, 0, 0, 7);
                g.DrawLine(pen, -3.5f, 3.5f, -8, 8);
                g.DrawLine(pen, -9, 7, -7, 9);
            }
            else if (icon == WildIcon.Bookmark)
            {
                g.DrawPolygon(pen, new Point[] { new(-6, -8), new(6, -8), new(6, 8), new(0, 4), new(-6, 8) });
            }
            else if (icon == WildIcon.Paw)
            {
                void Print(float x, float y, float angle)
                {
                    var printState = g.Save();
                    try
                    {
                        g.TranslateTransform(x, y);
                        g.RotateTransform(angle);
                        g.ScaleTransform(0.57f, 0.57f);
                        g.FillEllipse(fill, -9f, -4f, 4.5f, 6f);
                        g.FillEllipse(fill, -4.8f, -8f, 4.2f, 6f);
                        g.FillEllipse(fill, 0.6f, -8f, 4.2f, 6f);
                        g.FillEllipse(fill, 4.5f, -4f, 4.5f, 6f);
                        using var pad = new GraphicsPath();
                        pad.AddBezier(0, -1, -3.5f, -1, -6.5f, 4, -6.5f, 6);
                        pad.AddBezier(-6.5f, 6, -6.5f, 9, -2, 8.8f, 0, 7);
                        pad.AddBezier(0, 7, 2, 8.8f, 6.5f, 9, 6.5f, 6);
                        pad.AddBezier(6.5f, 6, 6.5f, 4, 3.5f, -1, 0, -1);
                        pad.CloseFigure();
                        g.FillPath(fill, pad);
                    }
                    finally { g.Restore(printState); }
                }
                Print(-5.2f, -4.8f, -17f);
                Print(5.2f, 4.8f, 15f);
            }
            else
            {
                var points = new PointF[10];
                for (int i = 0; i < points.Length; i++)
                {
                    float angle = -MathF.PI / 2 + i * MathF.PI / 5;
                    float radius = i % 2 == 0 ? 7f : 3.2f;
                    points[i] = new PointF(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius + 0.7f);
                }
                if (icon == WildIcon.StarFilled) g.FillPolygon(fill, points);
                g.DrawPolygon(pen, points);
            }
        }
        finally { g.Restore(state); }
    }
}
