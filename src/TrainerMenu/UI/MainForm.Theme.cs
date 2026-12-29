using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    private PremiumButton CreateNavigationItem(string title, int top, int pageIndex, NavigationGlyph glyph)
    {
        var item = new PremiumButton
        {
            Text = title, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(42, 0, 0, 0),
            Bounds = new Rectangle(14, top, 210, 38), Font = new Font("Segoe UI", 10F),
            TabIndex = top, Glyph = glyph, AccessibleName = title
        };
        item.Click += (_, _) => ShowPage(pageIndex);
        return item;
    }

    private static void StyleSecondaryButton(PremiumButton button)
    {
        button.BorderColor = Border;
        button.BorderWidth = 1;
        button.HoverColor = DarkAmber.Hover;
        button.BackColor = Card;
        button.ForeColor = TextMain;
        button.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
        button.Cursor = Cursors.Hand;
    }

    private static void StylePrimaryButton(PremiumButton button)
    {
        button.BorderColor = Accent;
        button.BorderWidth = 0;
        button.HoverColor = DarkAmber.Highlight;
        button.BackColor = Accent;
        button.ForeColor = Background;
        button.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private static Panel PageHeading(string section, string title, string description, int reserved = 0)
    {
        var panel = new Panel { Dock = DockStyle.Fill, BackColor = Background };
        var category = MakeLabel($"PALWORLD  /  {section}", 8, FontStyle.Bold, Accent);
        var heading = MakeLabel(title, 23, FontStyle.Bold, TextMain);
        var hint = MakeLabel(description, 9.5F, FontStyle.Regular, TextMuted);
        // The smallest header has 76 logical pixels after the table cell margins.
        category.SetBounds(0, 0, 180, 16);
        heading.SetBounds(0, 16, 180, 42);
        hint.SetBounds(2, 58, 180, 18);
        panel.Controls.AddRange([category, heading, hint]);
        panel.SizeChanged += (_, _) =>
        {
            int width = Math.Max(1, panel.ClientSize.Width - reserved);
            category.Width = heading.Width = width;
            hint.Width = Math.Max(1, width - 2);
        };
        return panel;
    }

    private RoundedPanel CreateCategoryCard(string title, string subtitle, string glyph)
    {
        var card = new RoundedPanel { Size = new Size(500, 324), FillColor = Card, Radius = 12, Margin = Padding.Empty, Padding = new Padding(16) };
        var icon = BuildIcon(glyph);
        icon.SetBounds(16, 15, 40, 40);
        card.Controls.Add(icon);
        var name = MakeLabel(title, 11.5F, FontStyle.Bold, TextMain);
        name.SetBounds(64, 12, 350, 25);
        card.Controls.Add(name);
        var detail = MakeLabel(subtitle, 8.5F, FontStyle.Regular, TextMuted);
        detail.SetBounds(64, 37, 350, 19);
        card.Controls.Add(detail);
        var divider = new Panel { Bounds = new Rectangle(16, 62, 400, 1), BackColor = Border };
        card.Controls.Add(divider);
        card.SizeChanged += (_, _) =>
        {
            var width = Math.Max(160, card.ClientSize.Width - 32);
            name.Width = width - 52;
            detail.Width = width - 52;
            divider.Width = width;
        };
        return card;
    }

    private static void SetTabSequence(params Control[] controls)
    {
        for (int i = 0; i < controls.Length; i++) controls[i].TabIndex = i;
    }

    private static NumberStepper CreateMovementInput(string accessibleName) =>
        new(accessibleName, 1, MovementMultiplier.Maximum, 2, 0.5M, 1) { Enabled = false };

    private static Label MakeLabel(string text, float size, FontStyle style, Color color) => new()
    {
        Text = text,
        Font = new Font("Segoe UI", size, style),
        ForeColor = color,
        BackColor = Color.Transparent,
        AutoEllipsis = true
    };

}
