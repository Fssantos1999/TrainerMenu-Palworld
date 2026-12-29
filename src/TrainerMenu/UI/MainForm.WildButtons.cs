using System.Drawing.Drawing2D;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private enum WildActionTone { Utility, Secondary, Profile, Primary }

    private static void StyleWildAction(Button button, WildActionTone tone, Func<WildIcon>? icon = null,
        WildIcon? leadingIcon = null)
    {
        if (!SystemInformation.HighContrast)
        {
            button.FlatAppearance.BorderSize = 0;
            button.FlatAppearance.MouseOverBackColor = DarkAmber.Surface;
            button.FlatAppearance.MouseDownBackColor = DarkAmber.Surface;
            button.BackColor = tone == WildActionTone.Utility ? DarkAmber.Raised : DarkAmber.Surface;
        }
        bool hover = false, pressed = false;
        button.MouseEnter += (_, _) => { hover = true; button.Invalidate(); };
        button.MouseLeave += (_, _) => { hover = false; button.Invalidate(); };
        button.MouseDown += (_, e) => { pressed = e.Button == MouseButtons.Left; button.Invalidate(); };
        button.MouseUp += (_, _) => { pressed = false; button.Invalidate(); };
        button.MouseCaptureChanged += (_, _) => { if (!button.Capture) { pressed = false; button.Invalidate(); } };
        button.KeyDown += (_, e) => { if (e.KeyCode == Keys.Space) { pressed = true; button.Invalidate(); } };
        button.KeyUp += (_, e) => { if (e.KeyCode == Keys.Space) { pressed = false; button.Invalidate(); } };
        button.GotFocus += (_, _) => button.Invalidate();
        button.LostFocus += (_, _) => { pressed = false; button.Invalidate(); };

        void Paint(Graphics g, Rectangle area, int dpi, bool enabled)
        {
            if (area.Width < 6 || area.Height < 6) return;
            var glyph = icon?.Invoke();
            if (SystemInformation.HighContrast)
            {
                if (glyph is { } nativeGlyph)
                    DrawWildIcon(g, area, dpi, enabled ? SystemColors.ControlText : SystemColors.GrayText, nativeGlyph);
                return;
            }

            if (tone == WildActionTone.Utility && glyph is { } inlineIcon)
            {
                var inlineState = g.Save();
                try
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias;
                    using var background = new SolidBrush(DarkAmber.Raised);
                    g.FillRectangle(background, area);
                    bool emphasized = enabled && (hover || pressed || button.Focused);
                    if (emphasized)
                    {
                        using var activeFill = new SolidBrush(pressed ? DarkAmber.Selection : DarkAmber.Hover);
                        var chip = Rectangle.Inflate(area, -2, -2);
                        g.FillRoundedRectangle(activeFill, chip, Math.Min(button.LogicalToDeviceUnits(5), Math.Min(chip.Width, chip.Height) / 2));
                    }
                    DrawWildIcon(g, area, dpi, enabled && inlineIcon == WildIcon.StarFilled ? DarkAmber.Gold
                        : emphasized ? DarkAmber.Ink : DarkAmber.Muted, inlineIcon);
                }
                finally { g.Restore(inlineState); }
                return;
            }

            Color fill, ink, outline;
            if (tone == WildActionTone.Primary)
            {
                fill = !enabled ? DarkAmber.Tint : pressed ? DarkAmber.Highlight : hover ? DarkAmber.Highlight : DarkAmber.Gold;
                ink = enabled ? DarkAmber.Canvas : DarkAmber.Muted;
                outline = enabled ? fill : DarkAmber.Selection;
            }
            else if (tone == WildActionTone.Profile)
            {
                fill = !enabled ? DarkAmber.Surface : pressed ? DarkAmber.Selection : hover ? DarkAmber.GoldHover : DarkAmber.Tint;
                ink = enabled ? DarkAmber.Highlight : DarkAmber.Muted;
                outline = enabled ? DarkAmber.GoldHover : DarkAmber.Raised;
            }
            else
            {
                fill = !enabled ? DarkAmber.Surface : pressed ? DarkAmber.Outline : hover ? DarkAmber.Hover : DarkAmber.Raised;
                ink = !enabled ? DarkAmber.Muted : glyph == WildIcon.StarFilled ? DarkAmber.Gold
                    : tone == WildActionTone.Utility && !hover && !button.Focused ? DarkAmber.Muted : DarkAmber.Ink;
                outline = hover && enabled ? DarkAmber.Outline : Color.FromArgb(155, DarkAmber.Outline);
            }

            var state = g.Save();
            try
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using var background = new SolidBrush(DarkAmber.Surface);
                using var fillBrush = new SolidBrush(fill);
                using var border = new Pen(outline);
                g.FillRectangle(background, area);
                var face = new Rectangle(area.X + 1, area.Y + 1, area.Width - 3, area.Height - 3);
                int r = Math.Max(1, Math.Min(button.LogicalToDeviceUnits(8), Math.Min(face.Width, face.Height) / 2));
                g.FillRoundedRectangle(fillBrush, face, r);
                g.DrawRoundedBorder(border, face, r);
                if (enabled && button.Focused)
                {
                    var focus = Rectangle.Inflate(face, -2, -2);
                    if (focus.Width > 4 && focus.Height > 4)
                    {
                        using var focusPen = new Pen(tone == WildActionTone.Primary ? DarkAmber.Canvas : DarkAmber.Gold,
                            Math.Max(1f, dpi / 96f));
                        g.DrawRoundedBorder(focusPen, focus, Math.Max(1, r - 2));
                    }
                }
                if (glyph is { } controlGlyph)
                    DrawWildIcon(g, area, dpi, ink, controlGlyph);
                else
                {
                    var text = Rectangle.Inflate(area, -button.LogicalToDeviceUnits(8), 0);
                    if (leadingIcon is { } leading)
                    {
                        int slot = button.LogicalToDeviceUnits(24);
                        int width = TextRenderer.MeasureText(g, button.Text, button.Font).Width;
                        if (text.Width >= width + slot)
                        {
                            int x = text.Left + (text.Width - width - slot) / 2;
                            DrawWildIcon(g, new Rectangle(x, text.Top, slot, text.Height), dpi, ink, leading);
                            text.X += slot;
                            text.Width -= slot;
                        }
                    }
                    if (text.Width > 0)
                        TextRenderer.DrawText(g, button.Text, button.Font, text, ink,
                            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                            TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
                }
            }
            finally { g.Restore(state); }
        }

        if (button is PremiumButton premium)
            premium.DrawAdornment = Paint;
        else
            button.Paint += (_, e) => Paint(e.Graphics, button.ClientRectangle, button.DeviceDpi, button.Enabled);
    }
}
