using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed class FeatureSwitch : Control
{
    internal const int CompactHeight = 29;
    private static readonly Color AccentColor = DarkAmber.Gold;
    private bool _checked;
    private readonly string _title;
    private readonly string _description;
    private string? _status;
    private bool _hovered;
    public event EventHandler? DetailChanged;
    private string _query = "";
    public void Highlight(string query) { _query = query; Invalidate(); }
    private bool Confirmed => _status == "Ignorar sobreposição está ativo." ||
        (_status?.StartsWith(_title + " aplicada a ", StringComparison.Ordinal) ?? false) ||
        (_status?.StartsWith(_title + " ativa em ", StringComparison.Ordinal) ?? false);
    private string Detail => Confirmed ? "✓ Ativo" : _status ?? _description;
    internal string DisplayDetail => _showDescription || _status != null ? Detail : "";
    public int RequiredHeight()
    {
        if (_status == null) return LogicalToDeviceUnits(_showDescription ? 38 : CompactHeight);
        using var font = new Font("Segoe UI", 8F);
        int h = TextRenderer.MeasureText(Detail, font, new Size(Math.Max(1, Width - LogicalToDeviceUnits(60)), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        return LogicalToDeviceUnits(28) + h;
    }
    public void SetStatus(string? value)
    {
        if (_status == value) return;
        _status = value;
        AccessibleDescription = value ?? _description; DetailChanged?.Invoke(this, EventArgs.Empty);
        Invalidate();
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); _hovered = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); _hovered = false; Invalidate(); }
    protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
    protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }
    private bool _showDescription = true;
    public event EventHandler? ValueChanged;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool ShowDescription
    {
        get => _showDescription;
        set
        {
            if (_showDescription == value) return;
            _showDescription = value;
            Invalidate();
        }
    }

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value) return;
            _checked = value;
            Invalidate();
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    public FeatureSwitch(string title, string description, string number)
    {
        _title = title;
        _description = description;
        AccessibleDescription = description;
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
        BackColor = Color.Transparent;
        Cursor = Cursors.Hand;
        Height = 42;
        TabStop = true;
        AccessibleRole = AccessibleRole.CheckButton;
        AccessibleName = title;
        AccessibleDefaultActionDescription = "Alternar recurso";
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (Enabled && e.KeyCode is Keys.Space or Keys.Enter)
        {
            Checked = !Checked;
            e.Handled = true;
        }
        base.OnKeyDown(e);
    }

    protected override void OnClick(EventArgs e)
    {
        if (Enabled) Checked = !Checked;
        base.OnClick(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width <= 0 || Height <= 0) return;
        int D(int value) => LogicalToDeviceUnits(value);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var opacity = Enabled ? 1f : 0.72f;

        using var titleFont = new Font("Segoe UI", 9.6F, FontStyle.Regular);
        using var descFont = new Font("Segoe UI", 8F);

        using var titleBrush = new SolidBrush(Color.FromArgb((int)(opacity * 255), DarkAmber.Ink));
        using var descBrush = new SolidBrush(Color.FromArgb((int)(opacity * 255), DarkAmber.Muted));
        if (Enabled && (_hovered || Checked || Focused))
        {
            using var fill = new SolidBrush(Color.FromArgb(_hovered ? 40 : 24, AccentColor));
            e.Graphics.FillRoundedRectangle(fill, ClientRectangle, D(7));
        }
        if (Checked && Enabled)
        {
            using var indicator = new SolidBrush(AccentColor);
            e.Graphics.FillRectangle(indicator, 0, D(4), D(3), Math.Max(1, Height - D(8)));
        }
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle, AccentColor, BackColor);
        var showDetail = _showDescription || _status != null;
        var titleY = showDetail ? (_status == null ? 0 : D(5))
            : Math.Max(0, (Height - (int)Math.Ceiling(titleFont.GetHeight(e.Graphics))) / 2);

        var titleBounds = new Rectangle(D(6), titleY, Math.Max(1, Width - D(54)), Height - titleY);
        const TextFormatFlags flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        TextRenderer.DrawText(e.Graphics, _title, titleFont, titleBounds, titleBrush.Color, flags | TextFormatFlags.EndEllipsis);
        int hit = _query.Length == 0 ? -1 : System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(_title, _query,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);
        if (hit >= 0 && hit + _query.Length <= _title.Length &&
            TextRenderer.MeasureText(e.Graphics, _title, titleFont, Size.Empty, flags).Width <= titleBounds.Width)
        {
            int left = titleBounds.Left + TextRenderer.MeasureText(e.Graphics, _title[..hit], titleFont, Size.Empty, flags).Width;
            TextRenderer.DrawText(e.Graphics, _title.Substring(hit, _query.Length), titleFont, new Point(left, titleY), AccentColor, flags);
        }
        if (showDetail)
        {
            int detailY = titleY + D(18);
            TextRenderer.DrawText(e.Graphics, Detail, descFont, new Rectangle(D(6), detailY, Math.Max(1, Width - D(60)), Math.Max(1, Height - detailY)), Confirmed ? AccentColor : descBrush.Color, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }

        using var line = new Pen(Color.FromArgb(90, DarkAmber.Outline));
        e.Graphics.DrawLine(line, D(6), Height - 1, Width - D(4), Height - 1);
        var track = new Rectangle(Math.Max(0, Width - D(43)), Math.Max(0, (Height - D(21)) / 2), D(40), D(21));
        using var trackBrush = new SolidBrush(_checked
            ? Color.FromArgb((int)(opacity * 255), AccentColor)
            : Color.FromArgb((int)(opacity * 255), 76, 76, 77));
        e.Graphics.FillRoundedRectangle(trackBrush, track, D(11));
        using var knobBrush = new SolidBrush(_checked ? DarkAmber.Canvas : DarkAmber.Ink);
        int inset = D(3), diameter = track.Height - 2 * inset;
        var knobX = _checked ? track.Right - inset - diameter : track.Left + inset;
        e.Graphics.FillEllipse(knobBrush, knobX, track.Top + inset, diameter, diameter);
    }
}
