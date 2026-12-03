using System.ComponentModel;
using System.Globalization;

namespace TrainerMenuExternal;

internal sealed class NumberStepper : UserControl
{
    private static readonly Color Surface = Color.FromArgb(31, 37, 51);
    private static readonly Color TextColor = Color.FromArgb(246, 247, 252);
    private static readonly Color Muted = Color.FromArgb(166, 174, 194);
    private static readonly Color Accent = Color.FromArgb(177, 155, 255);

    private readonly RoundedPanel _surface = new() { Dock = DockStyle.Fill, FillColor = Surface, Radius = 8 };
    private readonly TextBox _editor = new()
    {
        BorderStyle = BorderStyle.None, TextAlign = HorizontalAlignment.Center,
        BackColor = Surface, ForeColor = TextColor, Font = new Font("Segoe UI", 9F), MaxLength = 32
    };
    private readonly PremiumButton _decrease;
    private readonly PremiumButton _increase;
    private readonly decimal _maximum;
    private readonly decimal _step;
    private readonly int _precision;
    private decimal _minimum;
    private decimal _value;

    public NumberStepper(string name, decimal minimum, decimal maximum, decimal value = 0,
        decimal step = 1, int precision = 0)
    {
        AccessibleName = name;
        _minimum = minimum;
        _maximum = maximum;
        _step = step;
        _precision = precision;
        BackColor = Color.Transparent;
        TabStop = false;
        _editor.AccessibleName = name;
        _editor.AccessibleDescription = "Digite um valor e pressione Enter. Use as setas para ajustar.";
        _decrease = CreateButton("−", $"Diminuir {name}", -1);
        _increase = CreateButton("+", $"Aumentar {name}", 1);
        _decrease.TabIndex = 0;
        _editor.TabIndex = 1;
        _increase.TabIndex = 2;
        _editor.KeyDown += HandleEditorKey;
        _editor.Leave += (_, _) => Commit();
        _surface.Controls.AddRange([_decrease, _editor, _increase]);
        _surface.SizeChanged += (_, _) => Arrange();
        Controls.Add(_surface);
        Value = value;
        Arrange();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal Minimum
    {
        get => _minimum;
        set
        {
            _minimum = Math.Min(value, _maximum);
            Value = _value;
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public decimal Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(decimal.Round(value, _precision, MidpointRounding.AwayFromZero), _minimum, _maximum);
            _editor.Text = _value.ToString($"F{_precision}", CultureInfo.CurrentCulture);
        }
    }

    private PremiumButton CreateButton(string symbol, string name, int direction)
    {
        var button = new PremiumButton
        {
            Text = symbol, AccessibleName = name, BackColor = Color.FromArgb(43, 39, 65),
            ForeColor = Accent, HoverColor = Color.FromArgb(59, 51, 89),
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        button.Click += (_, _) => Adjust(direction);
        return button;
    }

    private void Arrange()
    {
        var inset = LogicalToDeviceUnits(3);
        var gap = LogicalToDeviceUnits(3);
        var height = Math.Max(1, ClientSize.Height - 2 * inset);
        var buttonWidth = Math.Max(1, Math.Min(LogicalToDeviceUnits(27), (ClientSize.Width - 2 * inset) / 4));
        var right = ClientSize.Width - inset - buttonWidth;
        _decrease.SetBounds(inset, inset, buttonWidth, height);
        _increase.SetBounds(right, inset, buttonWidth, height);
        var editorLeft = _decrease.Right + gap;
        _editor.SetBounds(editorLeft, Math.Max(0, (ClientSize.Height - _editor.PreferredHeight) / 2),
            Math.Max(1, right - gap - editorLeft), _editor.PreferredHeight);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _editor.ForeColor = Enabled ? TextColor : Muted;
    }

    private void Commit()
    {
        var text = _editor.Text.Trim().Replace(',', '.');
        if (decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var value))
            Value = value;
        else
            Value = _value;
    }

    private void Adjust(int direction)
    {
        Commit();
        Value = _value + direction * _step;
    }

    private void HandleEditorKey(object? sender, KeyEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Up: Adjust(1); break;
            case Keys.Down: Adjust(-1); break;
            case Keys.Enter: Commit(); break;
            case Keys.Escape: Value = _value; break;
            default: return;
        }

        _editor.SelectAll();
        e.SuppressKeyPress = true;
    }
}
