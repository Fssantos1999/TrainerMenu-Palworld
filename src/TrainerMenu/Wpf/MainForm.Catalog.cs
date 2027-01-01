using W = System.Windows;
using UI = System.Windows.Controls;
using Media = System.Windows.Media;
using Imaging = System.Windows.Media.Imaging;
using Element = System.Windows.FrameworkElement;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private CommandState _resetCatalog = null!, _kits = null!;
    private CommandState[] _quantities = [];
    private Action? _updateCatalog;
    private UI.TextBox _findItem = null!, _findPoint = null!;
    private readonly Dictionary<string, Imaging.BitmapImage?> _iconCache = [];

    private void SyncCatalog() => _updateCatalog?.Invoke();
    private void FocusSearch(ref bool handled)
    {
        var input = _pageIndex == 6 ? _findItem : _findPoint;
        if (input is null || !input.IsVisible) return;
        input.Focus();
        input.SelectAll();
        handled = true;
    }

    private static Media.Brush SemanticColor(Color color)
    {
        var brush = new Media.SolidColorBrush(Media.Color.FromRgb(color.R, color.G, color.B));
        brush.Freeze();
        return brush;
    }

    private Imaging.BitmapImage? InventoryIcon(string id)
    {
        if (_iconCache.TryGetValue(id, out var cached)) return cached;
        _iconCache[id] = null;
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "InventoryIcons", id + ".png");
        if (!File.Exists(path)) return null;
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length > 8 * 1024 * 1024) return null;
            var decoder = new Imaging.PngBitmapDecoder(stream, Imaging.BitmapCreateOptions.DelayCreation, Imaging.BitmapCacheOption.None);
            var frame = decoder.Frames[0];
            if (frame.PixelWidth > 4096 || frame.PixelHeight > 4096) return null;
            stream.Position = 0;
            var image = new Imaging.BitmapImage();
            image.BeginInit();
            if (frame.PixelWidth >= frame.PixelHeight) image.DecodePixelWidth = 32;
            else image.DecodePixelHeight = 32;
            image.CacheOption = Imaging.BitmapCacheOption.OnLoad;
            image.StreamSource = stream;
            image.EndInit();
            image.Freeze();
            return _iconCache[id] = image;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or
            NotSupportedException or ArgumentException or System.Runtime.InteropServices.ExternalException)
        {
            return null;
        }
    }

    private sealed class CatalogRow(MainForm form, PalItem item, bool favorite, Media.Brush color)
    {
        public string Title => (favorite ? "★ " : "") + InventoryNames.Display(item);
        public string Detail => $"{PalItemCatalog.CategoryLabel(item.Category)} · {item.Id}";
        public string Rarity => RarityNames[Rarities.GetValueOrDefault(item.Id, 5)];
        public Media.Brush Color => color;
        public Imaging.BitmapImage? Icon => form.InventoryIcon(item.Id);
        public string Glyph => Icon == null ? CategoryIcon(item.Category) : "";
        public override string ToString() => Title;
    }

    private Element CatalogView()
    {
        var colors = RarityColors.Select(SemanticColor).ToArray();
        var query = _findItem = _amber.Edit(_inventoryItemSearch);
        var clear = _amber.Command(_resetCatalog);
        clear.Click += (_, _) => query.Focus();
        var title = Pair(_amber.Text("CATÁLOGO", 12, "Ink", true), _amber.Live(_inventoryItemCatalogStatus));
        var head = Stack(title, Space(Pair(query, clear, 110)), Space(_amber.Picker(_inventoryItemCategoryFilter)),
            Space(Pair(_amber.Picker(_inventoryView, "Itens exibidos"), _amber.Picker(_rarityFilter, "Raridade")), 8, 8));
        var results = Name(new UI.ListBox { ItemTemplate = (W.DataTemplate)_amber.Theme["CatalogRow"] }, _inventoryItemList.AccessibleName);
        var empty = _amber.Live(_inventoryEmpty);
        empty.HorizontalAlignment = W.HorizontalAlignment.Center;
        var list = new UI.Grid();
        list.Children.Add(results);
        list.Children.Add(empty);
        var rarity = _amber.Live(_inventoryRarity, 12, true);
        bool changing = false;
        void Reflect()
        {
            if (changing) return;
            changing = true;
            try
            {
                results.SelectedIndex = _inventoryItemList.SelectedIndex;
                rarity.Foreground = colors[_inventoryItemList.SelectedItem is PalItem item ? Rarities.GetValueOrDefault(item.Id, 5) : 5];
            }
            finally { changing = false; }
        }
        _updateCatalog = () =>
        {
            changing = true;
            try
            {
                results.ItemsSource = _inventoryItemList.Items.Cast<PalItem>().Select(x =>
                    new CatalogRow(this, x, _library.Favorites.Contains(x.Id), colors[Rarities.GetValueOrDefault(x.Id, 5)])).ToArray();
                empty.Visibility = results.Items.Count > 0 ? W.Visibility.Collapsed : W.Visibility.Visible;
            }
            finally { changing = false; }
            Reflect();
            if (results.Items.Count > 0) results.ScrollIntoView(results.SelectedItem ?? results.Items[0]);
        };
        _inventoryItemList.SelectedIndexChanged += (_, _) => Reflect();
        results.SelectionChanged += (_, _) =>
        {
            if (!changing && results.SelectedIndex >= 0 && results.SelectedIndex < _inventoryItemList.Items.Count)
                _inventoryItemList.SelectedIndex = results.SelectedIndex;
        };
        query.PreviewKeyDown += (_, e) =>
        {
            if (e.Key == System.Windows.Input.Key.Escape) query.Clear();
            else if (e.Key == System.Windows.Input.Key.Down && results.Items.Count > 0)
            {
                if (results.SelectedIndex < 0) results.SelectedIndex = 0;
                results.Focus();
                results.ScrollIntoView(results.SelectedItem);
            }
            else return;
            e.Handled = true;
        };
        _updateCatalog();
        var count = _amber.Number(_inventoryItemCountInput);
        UI.Button Operation(ToggleState source)
        {
            var button = _amber.ActionButton(source.Text, source.PerformClick);
            Enabled(source, button);
            button.Style = _amber.Style("ChoiceButton");
            button.Tag = source.Checked ? "current" : null;
            source.CheckedChanged += (_, _) => button.Tag = source.Checked ? "current" : null;
            return Space(button, 4);
        }
        var actions = Stack(Pair(_amber.Text("ITEM SELECIONADO", 11, "Muted", true), rarity, 85),
            Space(_amber.Live(_inventoryItemSelected, 16, true)),
            Space(Pair(_amber.Live(_inventoryItemSelectedCategory, 12, true), _amber.Command(_favoriteItem), 106)),
            Space(_amber.Live(_inventoryItemSelectedId), 4), Rule(),
            _amber.Text("OPERAÇÃO", 11, "Muted", true), Operation(_inventoryAddOperation),
            Operation(_inventoryRemoveOperation), Operation(_inventorySetTotalOperation),
            Space(_amber.Text("QUANTIDADE", 11, "Muted", true), 12), Space(count, 4),
            Space(Commands(_quantities.Select(b => _amber.Command(b)).ToArray())),
            Space(_amber.Command(_addInventoryItemButton, true)), Space(_amber.Command(_kits)));
        var columns = Pair(_amber.CardBox(Frame(head, list), 12), _amber.CardBox(ScrollArea(actions), 12));
        columns.ColumnDefinitions[0].Width = new(62, W.GridUnitType.Star);
        columns.ColumnDefinitions[2].Width = new(38, W.GridUnitType.Star);
        columns.ColumnDefinitions[2].MinWidth = 282;
        return Frame(_amber.Heading("INVENTÁRIO", "Inventário",
            "Ctrl+F para buscar por nome ou ID. Use os filtros para encontrar favoritos e itens recentes."),
            columns, Space(_amber.Live(_inventoryItemStatus)));
    }
}
