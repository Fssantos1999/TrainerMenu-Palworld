using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed class PremiumButton : Button
{
    private Color _borderColor = Color.Transparent;
    private Color _hoverColor = Color.Empty;
    private int _borderWidth;
    private bool _accentIndicator;
    private NavigationGlyph? _navigationGlyph;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal Action<Graphics, Rectangle, int, bool>? DrawAdornment { get; set; }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color BorderColor { get => _borderColor; set { _borderColor = value; FlatAppearance.BorderColor = value; } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public Color HoverColor { get => _hoverColor; set { _hoverColor = value; FlatAppearance.MouseOverBackColor = value; FlatAppearance.MouseDownBackColor = value; } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public int BorderWidth { get => _borderWidth; set { _borderWidth = value; FlatAppearance.BorderSize = value; } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool AccentIndicator { get => _accentIndicator; set { _accentIndicator = value; Invalidate(); } }
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public NavigationGlyph? Glyph { get => _navigationGlyph; set { _navigationGlyph = value; Invalidate(); } }

    public PremiumButton()
    {
        AccessibleRole = AccessibleRole.PushButton;
        TabStop = true;
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        UseVisualStyleBackColor = false;
        FlatAppearance.BorderSize = 0;
        BackColor = DarkAmber.Raised;
        ForeColor = DarkAmber.Ink;
        Font = new Font("Segoe UI", 9F, FontStyle.Bold);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!Enabled && _navigationGlyph is null)
        {
            e.Graphics.Clear(DarkAmber.Disabled);
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, DarkAmber.Muted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
                TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            DrawAdornment?.Invoke(e.Graphics, ClientRectangle, DeviceDpi, false);
            return;
        }
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        DrawAdornment?.Invoke(e.Graphics, ClientRectangle, DeviceDpi, true);

        int D(int value) => LogicalToDeviceUnits(value);
        if (_navigationGlyph is NavigationGlyph glyph && Width > D(35) && Height > D(16))
        {
            var state = e.Graphics.Save();
            try
            {
                e.Graphics.TranslateTransform(D(17), (Height - D(16)) / 2);
                e.Graphics.ScaleTransform(DeviceDpi / 96f, DeviceDpi / 96f);
                // Center the artwork within its 16-unit slot without moving the button.
                float glyphOffsetY = glyph switch
                {
                    NavigationGlyph.Inventory => -1f,
                    NavigationGlyph.Aptitudes => -0.5f,
                    NavigationGlyph.ActiveSkills => 0.5f,
                    _ => 0f
                };
                if (glyphOffsetY != 0f)
                    e.Graphics.TranslateTransform(0f, glyphOffsetY);
                DrawNavigationGlyph(e.Graphics, glyph, Point.Empty,
                    _accentIndicator ? DarkAmber.Highlight : DarkAmber.Muted);
            }
            finally { e.Graphics.Restore(state); }
        }

        if (_accentIndicator && Width > D(6) && Height > 2 * D(8))
        {
            using var indicator = new SolidBrush(Color.FromArgb(220, DarkAmber.Gold));
            e.Graphics.FillRoundedRectangle(indicator, new Rectangle(D(3), D(8), D(3), Height - 2 * D(8)), D(2));
        }

        if (Focused && Enabled && Width > 4 && Height > 4)
        {
            using var focusPen = new Pen(Color.FromArgb(190, DarkAmber.Gold));
            e.Graphics.DrawRoundedBorder(focusPen, new Rectangle(1, 1, Width - 3, Height - 3), 5);
        }
    }

    private static void DrawNavigationGlyph(Graphics graphics, NavigationGlyph glyph, Point origin, Color color)
    {
        using var pen = new Pen(color, 1.6F)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round,
            LineJoin = LineJoin.Round
        };
        var x = origin.X;
        var y = origin.Y;
        switch (glyph)
        {
            case NavigationGlyph.Updates:
                graphics.DrawLine(pen, x + 8, y + 1, x + 8, y + 11);
                graphics.DrawLines(pen, new Point[] { new(x+4,y+7), new(x+8,y+11), new(x+12,y+7) });
                graphics.DrawLine(pen, x + 2, y + 15, x + 14, y + 15);
                break;
            case NavigationGlyph.Security:
                graphics.DrawPolygon(pen, new Point[] { new(x+8,y+1), new(x+14,y+3), new(x+13,y+11),
                    new(x+8,y+15), new(x+3,y+11), new(x+2,y+3) });
                graphics.DrawLines(pen, new Point[] { new(x+5,y+8), new(x+7,y+10), new(x+11,y+6) });
                break;
            case NavigationGlyph.Overview:
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 1, y + 1, 6, 6), 1);
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 9, y + 1, 6, 6), 1);
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 1, y + 9, 6, 6), 1);
                graphics.DrawRoundedBorder(pen, new Rectangle(x + 9, y + 9, 6, 6), 1);
                break;
            case NavigationGlyph.Inventory:
                graphics.DrawRectangle(pen, x + 2, y + 4, 12, 10);
                graphics.DrawLine(pen, x + 2, y + 7, x + 14, y + 7);
                graphics.DrawLine(pen, x + 6, y + 4, x + 8, y + 7);
                graphics.DrawLine(pen, x + 10, y + 4, x + 8, y + 7);
                break;
            case NavigationGlyph.Travel:
                graphics.DrawEllipse(pen, x + 3, y + 1, 10, 10);
                graphics.DrawEllipse(pen, x + 6, y + 4, 4, 4);
                graphics.DrawLine(pen, x + 4, y + 9, x + 8, y + 15);
                graphics.DrawLine(pen, x + 12, y + 9, x + 8, y + 15);
                break;
            case NavigationGlyph.Experience:
                graphics.DrawLine(pen, x + 2, y + 14, x + 2, y + 2);
                graphics.DrawLine(pen, x + 2, y + 14, x + 15, y + 14);
                graphics.DrawLines(pen, [new Point(x + 4, y + 11), new Point(x + 7, y + 8),
                    new Point(x + 10, y + 10), new Point(x + 14, y + 4)]);
                break;
            case NavigationGlyph.Aptitudes:
                graphics.DrawRectangle(pen, x + 1, y + 5, 14, 9);
                graphics.DrawLine(pen, x + 5, y + 5, x + 5, y + 3);
                graphics.DrawLine(pen, x + 5, y + 3, x + 11, y + 3);
                graphics.DrawLine(pen, x + 11, y + 3, x + 11, y + 5);
                graphics.DrawLine(pen, x + 1, y + 8, x + 15, y + 8);
                break;
            case NavigationGlyph.Attributes:
                graphics.DrawLine(pen, x + 3, y + 2, x + 3, y + 14);
                graphics.DrawLine(pen, x + 8, y + 2, x + 8, y + 14);
                graphics.DrawLine(pen, x + 13, y + 2, x + 13, y + 14);
                graphics.DrawEllipse(pen, x + 1, y + 5, 4, 4);
                graphics.DrawEllipse(pen, x + 6, y + 9, 4, 4);
                graphics.DrawEllipse(pen, x + 11, y + 3, 4, 4);
                break;
            case NavigationGlyph.Passives:
                var points = new PointF[10];
                for (var i = 0; i < points.Length; i++)
                {
                    var angle = -Math.PI / 2 + i * Math.PI / 5;
                    var radius = i % 2 == 0 ? 7.2F : 3.3F;
                    points[i] = new PointF(x + 8 + MathF.Cos((float)angle) * radius,
                        y + 8 + MathF.Sin((float)angle) * radius);
                }
                graphics.DrawPolygon(pen, points);
                break;
            case NavigationGlyph.ActiveSkills:
                graphics.DrawLine(pen, x + 2, y + 14, x + 14, y + 14);
                graphics.DrawLine(pen, x + 4, y + 12, x + 4, y + 8);
                graphics.DrawLine(pen, x + 8, y + 12, x + 8, y + 4);
                graphics.DrawLine(pen, x + 12, y + 12, x + 12, y + 1);
                break;
            case NavigationGlyph.Minimap:
                graphics.DrawEllipse(pen, x + 1, y + 1, 14, 14);
                graphics.DrawLine(pen, x + 8, y + 2, x + 8, y + 14);
                graphics.DrawLine(pen, x + 2, y + 8, x + 14, y + 8);
                graphics.DrawEllipse(pen, x + 6, y + 6, 4, 4);
                break;
        }
    }
}
