using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed class FeatureSwitch : Control
{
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
    public int RequiredHeight()
    {
        if (_status == null) return LogicalToDeviceUnits(38);
        using var font = new Font("Segoe UI", 8F);
        int h = TextRenderer.MeasureText(Detail, font, new Size(Math.Max(1, Width - 60), int.MaxValue),
            TextFormatFlags.WordBreak | TextFormatFlags.NoPadding).Height;
        return Math.Max(LogicalToDeviceUnits(38), LogicalToDeviceUnits(22) + h);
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
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var opacity = Enabled ? 1f : 0.72f;

        using var titleFont = new Font("Segoe UI", 9.6F, FontStyle.Regular);
        using var descFont = new Font("Segoe UI", 8F);

        using var titleBrush = new SolidBrush(Color.FromArgb((int)(opacity * 255), DarkAmber.Ink));
        using var descBrush = new SolidBrush(Color.FromArgb((int)(opacity * 255), DarkAmber.Muted));
        if (Enabled && (_hovered || Checked || Focused))
        {
            using var fill = new SolidBrush(Color.FromArgb(_hovered ? 40 : 24, AccentColor));
            e.Graphics.FillRoundedRectangle(fill, ClientRectangle, 7);
        }
        if (Checked && Enabled)
        {
            using var indicator = new SolidBrush(AccentColor);
            e.Graphics.FillRectangle(indicator, 0, 4, 3, Math.Max(1, Height - 8));
        }
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, ClientRectangle, AccentColor, BackColor);
        var showDetail = _showDescription || _status != null;
        var titleY = showDetail ? 0 : Math.Max(0, (Height - (int)Math.Ceiling(titleFont.GetHeight(e.Graphics))) / 2);

        TextRenderer.DrawText(e.Graphics, _title, titleFont, new Rectangle(6, titleY, Math.Max(1, Width - 54), Height - titleY), titleBrush.Color, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine | TextFormatFlags.NoPadding);
        int hit = _query.Length == 0 ? -1 : System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(_title, _query,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace);
        if (hit >= 0 && hit + _query.Length <= _title.Length)
        {
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
            int left = 6 + TextRenderer.MeasureText(e.Graphics, _title[..hit], titleFont, Size.Empty, flags).Width;
            TextRenderer.DrawText(e.Graphics, _title.Substring(hit, _query.Length), titleFont, new Point(left, titleY), AccentColor, flags);
        }
        if (showDetail)
            TextRenderer.DrawText(e.Graphics, Detail, descFont, new Rectangle(6, LogicalToDeviceUnits(18), Math.Max(1, Width - 60), Math.Max(1, Height - LogicalToDeviceUnits(18))), Confirmed ? AccentColor : descBrush.Color, TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);

        using var line = new Pen(Color.FromArgb(90, DarkAmber.Outline));
        e.Graphics.DrawLine(line, 6, Height - 1, Width - 4, Height - 1);
        var track = new Rectangle(Math.Max(0, Width - 43), Math.Max(0, (Height - 21) / 2), 40, 21);
        using var trackBrush = new SolidBrush(_checked
            ? Color.FromArgb((int)(opacity * 255), AccentColor)
            : Color.FromArgb((int)(opacity * 255), 76, 76, 77));
        e.Graphics.FillRoundedRectangle(trackBrush, track, 11);
        using var knobBrush = new SolidBrush(_checked ? DarkAmber.Canvas : DarkAmber.Ink);
        var knobX = _checked ? track.Right - 18 : track.Left + 3;
        e.Graphics.FillEllipse(knobBrush, knobX, track.Top + 3, 15, 15);
    }
}
