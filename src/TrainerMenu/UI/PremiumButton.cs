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
        BackColor = Color.FromArgb(29, 33, 46);
        ForeColor = Color.FromArgb(247, 247, 251);
        Font = new Font("Segoe UI", 9F, FontStyle.Bold);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!Enabled && _navigationGlyph is null)
        {
            e.Graphics.Clear(Color.FromArgb(38, 43, 57));
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Color.FromArgb(165, 174, 193),
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            return;
        }
        base.OnPaint(e);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        if (_navigationGlyph is NavigationGlyph glyph && Width > 35 && Height > 16)
            DrawNavigationGlyph(e.Graphics, glyph, new Point(17, (Height - 16) / 2),
                _accentIndicator ? Color.FromArgb(205, 185, 255) : Color.FromArgb(156, 164, 185));

        if (_accentIndicator && Width > 4 && Height > 12)
        {
            using var indicator = new SolidBrush(Color.FromArgb(220, 157, 132, 255));
            e.Graphics.FillRoundedRectangle(indicator, new Rectangle(3, 8, 3, Height - 16), 2);
        }

        if (Focused && Enabled && Width > 4 && Height > 4)
        {
            using var focusPen = new Pen(Color.FromArgb(190, 157, 132, 255));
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
