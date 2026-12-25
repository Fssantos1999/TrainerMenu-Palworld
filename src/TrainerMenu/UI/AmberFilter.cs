using System.Drawing.Drawing2D;

namespace TrainerMenuExternal;

// Keep the native drop-down, accessibility and keyboard selection.
internal sealed class AmberFilter : ComboBox
{
    private bool _hover;
    [System.ComponentModel.DefaultValue("")]
    internal string EmptyText { get; set; } = string.Empty;

    public AmberFilter()
    {
        DropDownStyle = ComboBoxStyle.DropDownList;
        FlatStyle = FlatStyle.Flat;
        BackColor = DarkAmber.Raised;
        ForeColor = DarkAmber.Ink;
        if (SystemInformation.HighContrast) return;
        DrawMode = DrawMode.OwnerDrawFixed;
        ItemHeight = LogicalToDeviceUnits(26);
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnDpiChangedAfterParent(EventArgs e)
    {
        base.OnDpiChangedAfterParent(e);
        if (DrawMode == DrawMode.OwnerDrawFixed) ItemHeight = LogicalToDeviceUnits(26);
    }

    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hover = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    protected override void OnDropDown(EventArgs e) { base.OnDropDown(e); Invalidate(); }
    protected override void OnDropDownClosed(EventArgs e) { base.OnDropDownClosed(e); Invalidate(); }
    protected override void OnSelectedIndexChanged(EventArgs e) { base.OnSelectedIndexChanged(e); Invalidate(); }

    private void DrawLabel(Graphics g, string text, Rectangle bounds, Color ink)
    {
        bounds.Inflate(-LogicalToDeviceUnits(10), 0);
        if (bounds.Width > 0)
            TextRenderer.DrawText(g, text, Font, bounds, ink, TextFormatFlags.VerticalCenter |
                TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (!GetStyle(ControlStyles.UserPaint)) { base.OnPaint(e); return; }
        var g = e.Graphics;
        g.Clear(Parent is RoundedPanel panel ? panel.FillColor : Parent?.BackColor ?? DarkAmber.Surface);
        if (Width < 24 || Height < 14) return;
        var active = Focused || DroppedDown;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        int radius = Math.Min(Height / 2, LogicalToDeviceUnits(6));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(_hover ? DarkAmber.Hover : BackColor);
        using var border = new Pen(active ? DarkAmber.Gold : _hover ? DarkAmber.Muted : DarkAmber.Outline);
        g.FillRoundedRectangle(fill, bounds, radius);
        g.DrawRoundedBorder(border, bounds, radius);
        bounds.Width -= LogicalToDeviceUnits(22);
        // Editable combos retain the native text child for the caret, IME and suggestions.
        if (DropDownStyle == ComboBoxStyle.DropDownList)
        {
            bool empty = SelectedIndex < 0;
            DrawLabel(g, empty ? EmptyText : GetItemText(SelectedItem) ?? Text, bounds,
                Enabled && !empty ? ForeColor : DarkAmber.Muted);
        }
        int x = Width - LogicalToDeviceUnits(16), y = Height / 2;
        int d = LogicalToDeviceUnits(4), h = DroppedDown ? -d : d;
        using var pen = new Pen(active || _hover ? DarkAmber.Gold : DarkAmber.Muted, 1.65f * DeviceDpi / 96f)
            { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        g.DrawLines(pen, new Point[] { new(x-d, y-h/2), new(x, y+h/2), new(x+d, y-h/2) });
    }

    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        bool selected = (e.State & DrawItemState.Selected) != 0;
        using var fill = new SolidBrush(selected ? DarkAmber.Selection : BackColor);
        e.Graphics.FillRectangle(fill, e.Bounds);
        if (e.Index < 0 || e.Index >= Items.Count) return;
        DrawLabel(e.Graphics, GetItemText(Items[e.Index]) ?? "", e.Bounds,
            selected ? DarkAmber.Highlight : ForeColor);
    }
}
