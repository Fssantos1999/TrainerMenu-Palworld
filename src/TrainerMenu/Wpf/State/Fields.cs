global using System.Drawing;
using System.Globalization;
using System.Collections.ObjectModel;
namespace TrainerMenuExternal;

internal class FieldState
{
    internal event EventHandler? AccessibleNameChanged;
    internal string? AccessibleName
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            AccessibleNameChanged?.Invoke(this, EventArgs.Empty);
        }
    }
    internal string? AccessibleDescription { get; set; }
    internal event EventHandler? TextChanged, EnabledChanged, ForeColorChanged, BackColorChanged;
    internal string Text
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            TextChanged?.Invoke(this, EventArgs.Empty);
        }
    } = "";
    internal bool Enabled
    {
        get;
        set { if (field != value) { field = value; EnabledChanged?.Invoke(this, EventArgs.Empty); } }
    } = true;
    internal Color ForeColor
    {
        get;
        set { if (field != value) { field = value; ForeColorChanged?.Invoke(this, EventArgs.Empty); } }
    } = DarkAmber.Muted;
    internal Color BackColor
    {
        get;
        set { if (field != value) { field = value; BackColorChanged?.Invoke(this, EventArgs.Empty); } }
    }
}
internal sealed class TextState : FieldState;
internal sealed class InputState : FieldState
{
    public string PlaceholderText { get; set; } = "";
    public int MaxLength { get; set; }
    public bool ReadOnly { get; set; }
    public void Clear() => Text = "";
}
internal class CommandState : FieldState
{
    internal event EventHandler? Click;
    internal void PerformClick()
    {
        if (Enabled) Click?.Invoke(this, EventArgs.Empty);
    }
}

internal class ToggleState : CommandState
{
    public event EventHandler? CheckedChanged;
    public bool Checked
    {
        get;
        set
        {
            if (field == value) return;
            field = value;
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

internal sealed class ChoiceState : FieldState
{
    internal sealed class Options(ChoiceState owner) : Collection<object>
    {
        public void AddRange(IEnumerable<object> values)
        {
            owner.BeginUpdate();
            try { foreach (var item in values) Add(item); }
            finally { owner.EndUpdate(); }
        }
        protected override void InsertItem(int index, object item)
        {
            base.InsertItem(index, item);
            if (index <= owner.SelectedIndex) owner.SelectedIndex++;
            owner.NotifyOptionsChanged();
        }
        protected override void SetItem(int index, object item)
        {
            base.SetItem(index, item);
            if (index == owner.SelectedIndex) owner.Text = owner.GetItemText(item);
            owner.NotifyOptionsChanged();
        }
        protected override void ClearItems()
        {
            if (Count == 0)
            {
                owner.Text = "";
                return;
            }
            base.ClearItems();
            if (owner.SelectedIndex < 0) owner.Text = "";
            else owner.SelectedIndex = -1;
            owner.NotifyOptionsChanged();
        }
        protected override void RemoveItem(int index)
        {
            base.RemoveItem(index);
            if (owner.SelectedIndex == index) owner.SelectedIndex = -1;
            else if (owner.SelectedIndex > index) owner.SelectedIndex--;
            owner.NotifyOptionsChanged();
        }
    }

    internal ChoiceState() => Items = new(this);
    internal Options Items { get; }
    internal bool Editable { get; set; }
    internal string EmptyText { get; set; } = "";
    internal Func<object, string>? Format { get; set; }
    internal string GetItemText(object item) => Format?.Invoke(item) ?? item.ToString() ?? "";
    private int _depth;
    private bool _optionsChanged;
    public void BeginUpdate() => _depth++;
    public void EndUpdate()
    {
        if (_depth == 0 || --_depth != 0 || !_optionsChanged) return;
        _optionsChanged = false;
        NotifyOptionsChanged();
    }
    private void NotifyOptionsChanged()
    {
        if (_depth > 0) _optionsChanged = true;
        else OptionsChanged?.Invoke(this, EventArgs.Empty);
    }
    internal event EventHandler? OptionsChanged;
    internal event EventHandler? SelectedIndexChanged;
    internal object? SelectedItem
    {
        get => SelectedIndex < 0 ? null : Items[SelectedIndex];
        set => SelectedIndex = value == null ? -1 : Items.IndexOf(value);
    }
    internal int SelectedIndex
    {
        get;
        set
        {
            if (value < -1 || value >= Items.Count) throw new ArgumentOutOfRangeException(nameof(value));
            if (field == value) return;
            field = value;
            Text = value == -1 ? "" : GetItemText(Items[value]);
            SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
        }
    } = -1;
}

internal sealed class QuantityState
{
    public decimal Minimum { get; set; }
    public decimal Maximum { get; set; }
    public event EventHandler? ValueChanged;
    public decimal Value
    {
        get;
        set
        {
            var next = Math.Clamp(value, Minimum, Maximum);
            if (field == next) return;
            field = next;
            ValueChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}

internal sealed class NumberState : FieldState
{
    private readonly InputState _editor = new() { MaxLength = 32 };
    private readonly decimal _maximum;
    private readonly decimal _step;
    private readonly int _precision;
    private decimal _minimum;
    private decimal _value;

    public NumberState(string name, decimal minimum, decimal maximum, decimal value = 0,
        decimal step = 1, int precision = 0)
    {
        AccessibleName = name;
        _minimum = minimum;
        _maximum = maximum;
        _step = step;
        _precision = precision;
        _editor.AccessibleName = name;
        _editor.AccessibleDescription = "Digite um valor e pressione Enter. Use as setas para ajustar.";
        Value = value;
    }
    public decimal Minimum
    {
        get => _minimum;
        set
        {
            _minimum = Math.Min(value, _maximum);
            Value = _value;
        }
    }

    public decimal Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(decimal.Round(value, _precision, MidpointRounding.AwayFromZero), _minimum, _maximum);
            _editor.Text = _value.ToString($"F{_precision}", CultureInfo.CurrentCulture);
        }
    }
    internal InputState Editor => _editor;
    internal void Commit()
    {
        var text = _editor.Text.Trim().Replace(',', '.');
        if (decimal.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out var value))
            Value = value;
        else
            Value = _value;
    }

    internal void Adjust(int direction)
    {
        Commit();
        Value = _value + direction * _step;
    }
}

internal sealed class FeatureState : ToggleState
{
    private readonly string _title;
    private readonly string _description;
    private string? _status;
    public event EventHandler? DetailChanged;
    public event EventHandler? ValueChanged { add => CheckedChanged += value; remove => CheckedChanged -= value; }
    public bool ShowDescription { get; set; }
    private bool Confirmed => _status == "Ignorar sobreposição está ativo." ||
        (_status?.StartsWith(_title + " aplicada a ", StringComparison.Ordinal) ?? false) ||
        (_status?.StartsWith(_title + " ativa em ", StringComparison.Ordinal) ?? false);
    private string Detail => Confirmed ? "✓ Ativo" : _status ?? _description;
    internal string DisplayDetail => ShowDescription || _status != null ? Detail : "";
    public void SetStatus(string? value)
    {
        if (_status == value) return;
        _status = value;
        AccessibleDescription = value ?? _description; DetailChanged?.Invoke(this, EventArgs.Empty);
    }
    public FeatureState(string title, string description, string number)
    {
        _title = AccessibleName = title;
        _description = AccessibleDescription = description;
    }
}
