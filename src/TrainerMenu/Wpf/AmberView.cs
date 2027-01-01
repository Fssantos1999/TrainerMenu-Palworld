using W = System.Windows;
using UI = System.Windows.Controls;
using Media = System.Windows.Media;
using KeysWpf = System.Windows.Input.Key;
using Element = System.Windows.FrameworkElement;
using System.Windows.Automation;

namespace TrainerMenuExternal;

// As telas compartilham o estado da sessão já existente. As notificações seguem a thread da janela.
internal sealed partial class AmberView
{
    internal readonly W.ResourceDictionary Theme = (W.ResourceDictionary)W.Application.LoadComponent(
        new Uri("/PalTrainer;component/Themes/Controls.xaml", UriKind.Relative));

    internal Media.Brush Paint(string key) => (Media.Brush)Theme[key];
    internal W.Style Style(object key) => (W.Style)Theme[key];
    internal string Token(Color color) => color == DarkAmber.Gold ? "Gold" :
        color == DarkAmber.Highlight ? "Highlight" : color == DarkAmber.Ink ? "Ink" :
        color is { G: 220, B: 174 } or { G: 218, B: 178 } ? "Success" : color.R == 255 ? "Warning" : "Muted";

    internal UI.UserControl Root(Element child, string background = "Canvas")
    {
        var root = new UI.UserControl
        {
            Background = Paint(background), Foreground = Paint("Ink"), FontFamily = new("Segoe UI"),
            FontSize = 13, UseLayoutRounding = true, SnapsToDevicePixels = true, Focusable = false,
            HorizontalContentAlignment = W.HorizontalAlignment.Stretch,
            VerticalContentAlignment = W.VerticalAlignment.Stretch, Content = child
        };
        root.Resources.MergedDictionaries.Add(Theme);
        Media.TextOptions.SetTextFormattingMode(root, Media.TextFormattingMode.Display);
        return root;
    }

    internal UI.TextBlock Text(string? value, double size = 13, string color = "Ink", bool bold = false) =>
        new() { Text = value ?? "", Foreground = Paint(color), FontSize = size,
            FontWeight = bold ? W.FontWeights.SemiBold : W.FontWeights.Normal,
            VerticalAlignment = W.VerticalAlignment.Center, TextWrapping = W.TextWrapping.Wrap };

    internal UI.TextBlock Live(TextState label, double size = 12, bool bold = false)
    {
        var block = Text(label.Text, size, Token(label.ForeColor), bold);
        void Sync(object? sender, EventArgs args)
        {
            block.Text = label.Text;
            block.Foreground = Paint(Token(label.ForeColor));
            block.Visibility = block.Text.Length > 0 ? W.Visibility.Visible : W.Visibility.Collapsed;
        }
        label.TextChanged += Sync;
        label.ForeColorChanged += Sync;
        Sync(null, EventArgs.Empty);
        return block;
    }

    internal static T Space<T>(T item, double top = 8, double bottom = 0) where T : Element
    {
        item.Margin = new W.Thickness(0, top, 0, bottom);
        return item;
    }

    internal static UI.StackPanel Stack(params Element[] children)
    {
        var panel = new UI.StackPanel();
        foreach (var child in children) panel.Children.Add(child);
        return panel;
    }

    internal static UI.Grid Row(params (Element Item, double Width)[] cells)
    {
        var row = new UI.Grid();
        foreach (var (item, width) in cells)
        {
            if (row.ColumnDefinitions.Count > 0)
                row.ColumnDefinitions.Add(new() { Width = new W.GridLength(10) });
            UI.Grid.SetColumn(item, row.ColumnDefinitions.Count);
            row.ColumnDefinitions.Add(new() { Width = width > 0 ? new(width) : new(1, W.GridUnitType.Star) });
            row.Children.Add(item);
        }
        return row;
    }

    internal static UI.Grid Pair(Element left, Element right, double rightWidth = 0) => Row((left, 0), (right, rightWidth));

    internal static UI.DockPanel Frame(Element heading, Element content, Element? footer = null)
    {
        var panel = new UI.DockPanel();
        UI.DockPanel.SetDock(heading, UI.Dock.Top);
        panel.Children.Add(heading);
        if (footer != null)
        {
            UI.DockPanel.SetDock(footer, UI.Dock.Bottom);
            panel.Children.Add(footer);
        }
        panel.Children.Add(content);
        return panel;
    }

    internal UI.Border CardBox(Element child, int inset = 16, string surface = "Surface") =>
        new() { CornerRadius = new(12), Background = Paint(surface), Padding = new(inset),
            BorderBrush = Paint("Hover"), BorderThickness = new(1), Child = child };

    internal UI.StackPanel Heading(string section, string title, string hint) =>
        Space(Stack(Text("PALWORLD  /  " + section, 11, "Gold", true),
            Space(Text(title, 28, "Ink", true), 2), Space(Text(hint, 13, "Muted"), 2)), 2, 14);

    internal static UI.ScrollViewer ScrollArea(Element content) =>
        new() { Content = content, VerticalScrollBarVisibility = UI.ScrollBarVisibility.Auto,
            HorizontalScrollBarVisibility = UI.ScrollBarVisibility.Disabled, IsTabStop = false };

    internal static T Name<T>(T element, string? name) where T : Element
    {
        if (!string.IsNullOrEmpty(name)) AutomationProperties.SetName(element, name);
        return element;
    }

    internal static void Enabled(FieldState source, Element target)
    {
        target.IsEnabled = source.Enabled;
        source.EnabledChanged += (_, _) => target.IsEnabled = source.Enabled;
    }

    internal UI.Button ActionButton(string label, Action click, bool primary = false)
    {
        var button = new UI.Button { Content = label, Style = Style(primary ? "Primary" : typeof(UI.Button)) };
        button.Click += (_, _) => click();
        return button;
    }

    internal UI.Button Command(CommandState source, bool primary = false, string? icon = null)
    {
        var button = Name(ActionButton(icon ?? source.Text, source.PerformClick, primary), source.AccessibleName);
        if (icon is null) source.TextChanged += (_, _) => button.Content = source.Text;
        Enabled(source, button);
        return button;
    }

    private readonly Dictionary<FeatureState, UI.TextBlock> _titles = [];

    internal void Highlight(string query)
    {
        var compare = System.Globalization.CultureInfo.CurrentCulture.CompareInfo;
        const System.Globalization.CompareOptions options = System.Globalization.CompareOptions.IgnoreCase |
            System.Globalization.CompareOptions.IgnoreNonSpace;
        query = query.Trim();
        if (compare.Compare(query, "fôlego", options) == 0) query = "stamina";
        foreach (var (feature, label) in _titles)
        {
            string value = feature.AccessibleName ?? "";
            int i = query.Length == 0 ? -1 : compare.IndexOf(value, query, options);
            label.Inlines.Clear();
            if (i < 0 || i + query.Length > value.Length) { label.Text = value; continue; }
            label.Inlines.Add(value[..i]);
            label.Inlines.Add(new W.Documents.Run(value.Substring(i, query.Length)) { Foreground = Paint("Gold") });
            label.Inlines.Add(value[(i + query.Length)..]);
        }
    }

    internal UI.CheckBox Switch(FeatureState source, bool searchable = true)
    {
        var detail = Text("", 11.5, "Muted");
        var title = new UI.TextBlock { Text = source.AccessibleName, TextWrapping = W.TextWrapping.Wrap };
        if (searchable) _titles.Add(source, title);
        var check = Name(new UI.CheckBox { Content = Stack(title, detail), IsChecked = source.Checked }, source.AccessibleName);
        void Refresh(object? sender, EventArgs args)
        {
            detail.Text = source.DisplayDetail;
            detail.Foreground = Paint(detail.Text == "✓ Ativo" ? "Gold" : "Muted");
            detail.Visibility = detail.Text.Length > 0 ? W.Visibility.Visible : W.Visibility.Collapsed;
            AutomationProperties.SetHelpText(check, source.AccessibleDescription ?? "");
        }
        source.DetailChanged += Refresh;
        Refresh(null, EventArgs.Empty);
        Enabled(source, check);
        source.ValueChanged += (_, _) => check.IsChecked = source.Checked;
        check.Click += (_, _) => source.Checked = check.IsChecked == true;
        check.KeyDown += (_, e) =>
        {
            if (e.Key != KeysWpf.Enter) return;
            source.Checked = !source.Checked;
            e.Handled = true;
        };
        return check;
    }

    internal UI.TextBox Edit(InputState source)
    {
        var field = Name(new UI.TextBox { Text = source.Text, Tag = source.PlaceholderText,
            MaxLength = source.MaxLength, IsReadOnly = source.ReadOnly }, source.AccessibleName);
        field.TextChanged += (_, _) => { if (field.Text != source.Text) source.Text = field.Text; };
        source.TextChanged += (_, _) => { if (field.Text != source.Text) field.Text = source.Text; };
        Enabled(source, field);
        return field;
    }

    internal UI.Grid Number(NumberState input)
    {
        var field = Name(new UI.TextBox { Text = input.Editor.Text, MaxLength = input.Editor.MaxLength,
            TextAlignment = W.TextAlignment.Center, Padding = new(2) }, input.AccessibleName);
        AutomationProperties.SetHelpText(field, input.Editor.AccessibleDescription ?? "");
        input.AccessibleNameChanged += (_, _) => Name(field, input.AccessibleName);
        input.Editor.TextChanged += (_, _) => field.Text = input.Editor.Text;
        void Apply(int direction)
        {
            input.Editor.Text = field.Text;
            if (direction == 0) input.Commit();
            else input.Adjust(direction);
            field.Text = input.Editor.Text;
        }
        field.LostKeyboardFocus += (_, _) => Apply(0);
        field.PreviewKeyDown += (_, e) =>
        {
            switch (e.Key)
            {
                case KeysWpf.Up: Apply(1); break;
                case KeysWpf.Down: Apply(-1); break;
                case KeysWpf.Enter: Apply(0); break;
                case KeysWpf.Escape: field.Text = input.Editor.Text; break;
                default: return;
            }
            field.SelectAll();
            e.Handled = true;
        };
        UI.Button Step(int direction)
        {
            var button = ActionButton(direction == 1 ? "+" : "−", () => Apply(direction));
            button.Padding = new(0);
            button.FontSize = 16;
            string prefix = direction == 1 ? "Aumentar " : "Diminuir ";
            input.AccessibleNameChanged += (_, _) => Name(button, prefix + input.AccessibleName);
            return Name(button, prefix + input.AccessibleName);
        }
        var row = Row((Step(-1), 28), (field, 0), (Step(1), 28));
        row.ColumnDefinitions[1].Width = row.ColumnDefinitions[3].Width = new(3);
        Enabled(input, row);
        return row;
    }

    internal UI.ComboBox Picker(ChoiceState source, string? name = null, Action? committed = null)
    {
        var box = Name(new UI.ComboBox { IsTextSearchEnabled = true, Tag = source.EmptyText,
            IsEditable = source.Editable },
            name ?? source.AccessibleName);
        bool syncing = false;
        void Sync(object? sender, EventArgs args)
        {
            if (syncing) return;
            syncing = true;
            try
            {
                if (box.Items.Count != source.Items.Count || !SameItems())
                    box.ItemsSource = source.Items.Cast<object>().ToArray();
                if (box.SelectedIndex != source.SelectedIndex) box.SelectedIndex = source.SelectedIndex;
                if (box.IsEditable && box.Text != source.Text) box.Text = source.Text;
            }
            finally { syncing = false; }
        }
        bool SameItems()
        {
            for (int i = 0; i < box.Items.Count; i++)
                if (!ReferenceEquals(box.Items[i], source.Items[i])) return false;
            return true;
        }
        source.SelectedIndexChanged += Sync;
        source.OptionsChanged += Sync;
        source.TextChanged += Sync;
        source.EnabledChanged += Sync;
        box.IsVisibleChanged += (_, _) => Sync(null, EventArgs.Empty);
        box.Loaded += (_, _) => Sync(null, EventArgs.Empty);
        box.DropDownOpened += Sync;
        box.SelectionChanged += (_, _) =>
        {
            if (syncing) return;
            if (box.IsEditable && box.SelectedIndex < 0)
            {
                // A digitação pode remover a seleção antes de concluir o novo texto.
                syncing = true;
                try
                {
                    source.SelectedIndex = -1;
                    source.Text = box.Text;
                }
                finally { syncing = false; }
                return;
            }
            if (box.SelectedIndex >= 0 && box.SelectedIndex < source.Items.Count &&
                Equals(source.Items[box.SelectedIndex], box.SelectedItem))
            {
                source.SelectedIndex = box.SelectedIndex;
                committed?.Invoke();
            }
        };
        if (box.IsEditable)
        {
            box.AddHandler(UI.Primitives.TextBoxBase.TextChangedEvent, new UI.TextChangedEventHandler((_, e) =>
            {
                if (syncing || e.OriginalSource is not UI.TextBox input || source.Text == input.Text) return;
                syncing = true;
                try { source.Text = input.Text; }
                finally { syncing = false; }
            }));
        }
        Enabled(source, box);
        Sync(null, EventArgs.Empty);
        return box;
    }
}
