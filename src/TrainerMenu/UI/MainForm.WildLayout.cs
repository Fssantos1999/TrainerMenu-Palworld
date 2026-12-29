namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private static TableLayoutPanel WildGrid(int columns = 1)
    {
        var table = new TableLayoutPanel
        {
            ColumnCount = columns, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Margin = Padding.Empty, Padding = Padding.Empty, BackColor = Color.Transparent,
            Dock = DockStyle.Fill, TabStop = false
        };
        for (int column = 0; column < columns; column++)
            table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / columns));
        return table;
    }

    private static void WildRow(TableLayoutPanel table, params (Control Control, int Span)[] cells)
    {
        int row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        int column = 0;
        foreach (var (control, span) in cells)
        {
            control.TabIndex = row * table.ColumnCount + column;
            table.Controls.Add(control, column, row);
            if (span > 1) table.SetColumnSpan(control, span);
            column += span;
        }
    }

    private static TableLayoutPanel WildSection(TableLayoutPanel parent)
    {
        var section = WildGrid(2);
        section.Margin = new Padding(0, 0, 0, 12);
        section.Padding = new Padding(16, 12, 16, 14);
        section.Paint += (_, e) =>
        {
            if (section.Width < 2 || section.Height < 2) return;
            var bounds = new Rectangle(0, 0, section.Width - 1, section.Height - 1);
            int radius = section.LogicalToDeviceUnits(11);
            using var fill = new SolidBrush(Card);
            using var outline = new Pen(Color.FromArgb(155, Border));
            var state = e.Graphics.Save();
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillRoundedRectangle(fill, bounds, radius);
            e.Graphics.DrawRoundedBorder(outline, bounds, radius);
            e.Graphics.Restore(state);
        };
        WildRow(parent, (section, 1));
        return section;
    }

    private static void WildIdentity(TableLayoutPanel fields, WildSpecies pal, int level)
    {
        var identity = WildGrid();
        identity.Margin = new Padding(0, 0, 0, 16);
        identity.Padding = new Padding(60, 0, 0, 0);
        identity.MinimumSize = new Size(0, 48);
        identity.Paint += (_, e) =>
        {
            int size = identity.LogicalToDeviceUnits(46);
            var tile = new Rectangle(0, (identity.Height - size) / 2, size, size);
            using var fill = new SolidBrush(DarkAmber.Tint);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillRoundedRectangle(fill, tile, identity.LogicalToDeviceUnits(12));
            DrawWildIcon(e.Graphics, tile, identity.DeviceDpi, Accent, WildIcon.Paw);
        };
        var title = MakeLabel(pal.Name, 16, FontStyle.Bold, TextMain);
        title.AutoSize = true;
        title.Margin = Padding.Empty;
        var meta = WildCaption($"#{pal.Number}  •  Nv. {level}  •  {pal.Elements}");
        meta.Margin = new Padding(0, 2, 0, 0);
        WildRow(identity, (title, 1));
        WildRow(identity, (meta, 1));
        WildRow(fields, (identity, 1));
    }

    private static Label WildHeading(string text, WildIcon icon)
    {
        var label = MarkWildLabel(WildCaption(text, true), icon);
        label.MinimumSize = new Size(0, 20);
        label.Margin = new Padding(0, 0, 0, 6);
        return label;
    }

    private static Label WildCaption(string text, bool heading = false)
    {
        var label = MakeLabel(text, heading ? 10f : 9f, heading ? FontStyle.Bold : FontStyle.Regular,
            heading ? Accent : TextMuted);
        label.AutoSize = true;
        label.AutoEllipsis = false;
        label.Margin = new Padding(0, 0, 0, heading ? 9 : 4);
        return label;
    }

    private static Label MarkWildLabel(Label label, WildIcon icon)
    {
        label.Padding = new Padding(25, 0, 0, 0);
        label.MinimumSize = new Size(0, 22);
        label.TextAlign = ContentAlignment.MiddleLeft;
        label.Paint += (_, e) =>
        {
            int slot = Math.Min(label.Height, label.LogicalToDeviceUnits(21));
            DrawWildIcon(e.Graphics, new Rectangle(0, (label.Height - slot) / 2, slot, slot),
                label.DeviceDpi, label.ForeColor, icon);
        };
        return label;
    }

    private static Control WildNameInput(TextBox name)
    {
        name.Margin = Padding.Empty;
        if (SystemInformation.HighContrast) return name;
        name.BorderStyle = BorderStyle.None;
        var row = WildGrid();
        row.Padding = new Padding(12, 9, 12, 9);
        row.BackColor = Card;
        WildRow(row, (name, 1));
        name.GotFocus += (_, _) => row.Invalidate();
        name.LostFocus += (_, _) => row.Invalidate();
        row.Paint += (_, e) =>
        {
            if (row.Width < 2 || row.Height < 2) return;
            var bounds = new Rectangle(0, 0, row.Width - 1, row.Height - 1);
            int radius = row.LogicalToDeviceUnits(6);
            using var fill = new SolidBrush(CardRaised);
            using var pen = new Pen(name.Focused ? Accent : Border);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillRoundedRectangle(fill, bounds, radius);
            e.Graphics.DrawRoundedBorder(pen, bounds, radius);
        };
        return row;
    }

    private static Control WildLocation()
    {
        var row = WildGrid();
        row.AutoSize = false;
        row.Padding = new Padding(9, 0, 9, 0);
        row.Size = new Size(1, 32);
        var value = MarkWildLabel(WildCaption("5 m à sua frente"), WildIcon.Pin);
        value.Margin = Padding.Empty;
        value.Anchor = AnchorStyles.Left;
        value.ForeColor = TextMain;
        WildRow(row, (value, 1));
        row.RowStyles[0] = new RowStyle(SizeType.Percent, 100f);
        row.Paint += (_, e) =>
        {
            var bounds = new Rectangle(0, 0, row.Width - 1, row.Height - 1);
            using var fill = new SolidBrush(DarkAmber.Rail);
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            e.Graphics.FillRoundedRectangle(fill, bounds, row.LogicalToDeviceUnits(6));
        };
        return row;
    }

    private static Control WildNote(string text, WildIcon icon, int top = 0)
    {
        var note = MarkWildLabel(WildCaption(text), icon);
        note.Anchor = AnchorStyles.Left | AnchorStyles.Right;
        note.Margin = new Padding(0, top + 19, 0, 0);
        return note;
    }

    private static void PaintWildInputGroup(TableLayoutPanel group, Control field, Button action, Graphics g)
    {
        if (group.ClientSize.Width < 24 || group.ClientSize.Height < 14) return;
        var state = g.Save();
        try
        {
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int D(int value) => group.LogicalToDeviceUnits(value);
            var frame = new Rectangle(1, 1, group.ClientSize.Width - 3, group.ClientSize.Height - 3);
            using var fill = new SolidBrush(DarkAmber.Raised);
            using var border = new Pen(field.Focused || action.Focused ? DarkAmber.Gold : DarkAmber.Outline);
            g.FillRoundedRectangle(fill, frame, D(6));
            g.DrawRoundedBorder(border, frame, D(6));
            using var divider = new Pen(Color.FromArgb(140, DarkAmber.Outline));
            int x = action.Left - D(2);
            if (x > frame.Left && x < frame.Right)
                g.DrawLine(divider, x, frame.Top + D(7), x, frame.Bottom - D(7));
        }
        finally { g.Restore(state); }
    }

    private TableLayoutPanel BuildWildGeneratorLayout(RoundedPanel card, Label searchLabel, Button clear,
        Label species, PremiumButton favorite, Label detail, PremiumButton random, Label level,
        PremiumButton edit, PremiumButton library, Label summary)
    {
        var body = WildGrid(2);
        body.Dock = DockStyle.None;
        body.AutoSize = false;
        body.TabIndex = 0;

        int D(int n) => card.LogicalToDeviceUnits(n);
        void Caption(Label label)
        {
            label.AutoSize = true;
            label.AutoEllipsis = false;
            label.Margin = new Padding(0, D(2), 0, D(3));
        }
        void Input(Control control, int minHeight, int right = 0)
        {
            control.Dock = DockStyle.Fill;
            control.Margin = new Padding(0, 0, D(right), D(6));
            control.MinimumSize = new Size(0, D(minHeight));
        }
        void FitText(Label label, int minHeight)
        {
            label.AutoSize = false;
            label.AutoEllipsis = true;
            label.Dock = DockStyle.Fill;
            label.Height = D(minHeight);
            label.MinimumSize = new Size(0, D(minHeight));
            label.Margin = new Padding(0, 0, 0, D(3));
        }
        TableLayoutPanel WithAction(Control field, Button action)
        {
            var row = WildGrid(2);
            row.AutoSize = false;
            bool integrated = !SystemInformation.HighContrast;
            int actionSize = D(30);
            if (integrated)
            {
                row.Padding = new Padding(D(3), D(2), D(4), D(2));
                row.Margin = new Padding(0, 0, 0, D(6));
                row.Paint += (_, e) => PaintWildInputGroup(row, field, action, e.Graphics);
                field.GotFocus += (_, _) => row.Invalidate();
                field.LostFocus += (_, _) => row.Invalidate();
                action.GotFocus += (_, _) => row.Invalidate();
                action.LostFocus += (_, _) => row.Invalidate();
                if (field is TextBox search) search.BorderStyle = BorderStyle.None;
                if (field is AmberFilter combo) combo.InsetFrame = true;
            }
            row.ColumnStyles[1] = new ColumnStyle(SizeType.Absolute, actionSize);
            field.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            field.Margin = integrated ? new Padding(D(field is TextBox ? 7 : 0), 0, D(3), 0) : new Padding(0, 0, D(8), 0);
            action.Anchor = AnchorStyles.Right;
            action.Size = new Size(actionSize, integrated ? D(26) : actionSize);
            action.Margin = Padding.Empty;
            WildRow(row, (field, 1), (action, 1));
            row.RowStyles[0] = new RowStyle(SizeType.Percent, 100f);
            return row;
        }

        Caption(searchLabel);
        Caption(species);
        Caption(level);
        Input(_wildCategory, 26, 6);
        Input(_wildElement, 26);
        Input(_wildLevel, 34, 6);
        Input(random, 34);
        Input(edit, 34, 6);
        Input(library, 34);
        FitText(detail, 20);
        FitText(summary, 22);

        WildRow(body, (searchLabel, 2));
        WildRow(body, (WithAction(_wildSearch, clear), 2));
        WildRow(body, (_wildCategory, 1), (_wildElement, 1));
        WildRow(body, (species, 2));
        WildRow(body, (WithAction(_wildSpecies, favorite), 2));
        WildRow(body, (detail, 2));
        WildRow(body, (level, 2));
        WildRow(body, (_wildLevel, 1), (random, 1));
        WildRow(body, (edit, 1), (library, 1));
        WildRow(body, (summary, 2));

        // The existing overview host owns vertical scrolling and card positioning.
        // These local indices also make each nested field/action row unambiguous.
        _wildSearch.TabIndex = 0;
        _wildSpecies.TabIndex = 1;
        favorite.TabIndex = 2;
        return body;
    }
}
