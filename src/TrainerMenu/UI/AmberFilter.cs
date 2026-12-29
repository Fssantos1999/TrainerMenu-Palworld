using System.Drawing.Drawing2D;

namespace TrainerMenuExternal;

// Keep the native drop-down, accessibility and keyboard selection.
internal sealed class AmberFilter : ComboBox
{
    private bool _hover;
    [System.ComponentModel.DefaultValue(false)]
    internal bool InsetFrame { get; set; }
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
        ConfigurePainting();
    }

    private void ConfigurePainting()
    {
        // UserPaint suppresses the native edit brush (WM_CTLCOLOREDIT).
        // Let Windows erase and paint the text child, including selection and IME.
        SetStyle(ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.AllPaintingInWmPaint, DropDownStyle == ComboBoxStyle.DropDownList && !SystemInformation.HighContrast);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnDropDownStyleChanged(EventArgs e)
    {
        ConfigurePainting();
        base.OnDropDownStyleChanged(e);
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
        PaintFrame(e.Graphics);
    }

    protected override void WndProc(ref Message m)
    {
        const int Paint = 0x000F, Print = 0x0317, PrintClient = 0x0318;
        base.WndProc(ref m);
        if (m.Msg is not (Paint or Print or PrintClient) || !IsHandleCreated ||
            DropDownStyle != ComboBoxStyle.DropDown || SystemInformation.HighContrast ||
            (m.Msg != Paint && m.WParam == IntPtr.Zero)) return;

        // Only decorate the border and drop button. The native edit owns its pixels.
        using var g = m.Msg == Paint ? CreateGraphics() : Graphics.FromHdc(m.WParam);
        var state = g.Save();
        try
        {
            int edge = LogicalToDeviceUnits(2);
            g.ExcludeClip(new Rectangle(edge, edge,
                Math.Max(0, Width - SystemInformation.VerticalScrollBarWidth - 2 * edge),
                Math.Max(0, Height - 2 * edge)));
            PaintFrame(g);
        }
        finally { g.Restore(state); }
    }

    private void PaintFrame(Graphics g)
    {
        var surface = Parent is RoundedPanel panel ? panel.FillColor : Parent?.BackColor ?? DarkAmber.Surface;
        using var background = new SolidBrush(InsetFrame ? BackColor : surface.A == 0 ? DarkAmber.Surface : surface);
        g.FillRectangle(background, ClientRectangle);
        if (Width < 24 || Height < 14) return;
        var active = Enabled && (ContainsFocus || DroppedDown);
        var hover = Enabled && _hover;
        var bounds = new Rectangle(0, 0, Width - 1, Height - 1);
        int radius = Math.Min(Height / 2, LogicalToDeviceUnits(6));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var fill = new SolidBrush(hover && DropDownStyle == ComboBoxStyle.DropDownList ? DarkAmber.Hover : BackColor);
        using var border = new Pen(active ? DarkAmber.Gold : hover ? DarkAmber.Muted : DarkAmber.Outline);
        if (!InsetFrame)
        {
            g.FillRoundedRectangle(fill, bounds, radius);
            g.DrawRoundedBorder(border, bounds, radius);
        }
        bounds.Width -= LogicalToDeviceUnits(22);
        // Editable combos retain the native text child for the caret, IME and suggestions.
        if (DropDownStyle == ComboBoxStyle.DropDownList)
        {
            bool empty = SelectedIndex < 0;
            DrawLabel(g, empty ? EmptyText : GetItemText(SelectedItem) ?? Text, bounds,
                Enabled && !empty ? ForeColor : DarkAmber.Muted);
        }
        int x = Width - (DropDownStyle == ComboBoxStyle.DropDownList
            ? LogicalToDeviceUnits(16) : SystemInformation.VerticalScrollBarWidth / 2 + 2), y = Height / 2;
        int d = LogicalToDeviceUnits(4), h = DroppedDown ? -d : d;
        using var pen = new Pen(active || hover ? DarkAmber.Gold : DarkAmber.Muted, 1.65f * DeviceDpi / 96f)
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
