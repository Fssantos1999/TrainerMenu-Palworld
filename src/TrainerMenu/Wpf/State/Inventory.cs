using System.Text.Json;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private sealed class InventoryLibrary
    {
        public HashSet<string> Favorites { get; set; } = [];
        public List<string> Recent { get; set; } = [];
        public Dictionary<string, Dictionary<string, int>> Kits { get; set; } = [];
    }

    private static readonly string LibraryPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TrainerMenu", "Inventory.json");
    private InventoryLibrary _library = new();
    private bool _libraryReadFailed;
    private readonly TextState _inventoryEmpty = new();
    private readonly TextState _inventoryRarity = new();
    private readonly CommandState _favoriteItem = new();
    private readonly ChoiceState _inventoryView = new();
    private readonly ChoiceState _rarityFilter = new();
    private static readonly string[] RarityNames = ["Comum", "Incomum", "Raro", "Épico", "Lendário", "Sem dados"];
    private static readonly Color[] RarityColors = [Color.Silver, Color.LightGreen, Color.LightSkyBlue,
        Color.Plum, Color.Gold, Color.LightSlateGray];
    private static readonly Dictionary<string, int> Rarities = LoadRarities();

    private static Dictionary<string, int> LoadRarities()
    {
        var values = new Dictionary<string, int>();
        using var stream = typeof(MainForm).Assembly.GetManifestResourceStream("TrainerMenuExternal.InventoryRarity.tsv");
        if (stream is null) return values;
        using var reader = new StreamReader(stream);
        while (reader.ReadLine() is { } line)
        {
            var fields = line.Split('\t');
            if (fields.Length == 2 && int.TryParse(fields[1], out var index) && index is >= 0 and <= 4)
                values[fields[0]] = index;
        }
        return values;
    }

    private void LoadInventoryLibrary()
    {
        try
        {
            if (!File.Exists(LibraryPath)) return;
            var data = JsonSerializer.Deserialize<InventoryLibrary>(File.ReadAllText(LibraryPath));
            if (data is not { Favorites: not null, Recent: not null, Kits: not null } ||
                data.Kits.Values.Any(kit => kit is null)) throw new JsonException();
            _library = data;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            _libraryReadFailed = true;
        }
    }

    private bool SaveInventoryLibrary()
    {
        var temp = LibraryPath + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            if (_libraryReadFailed) throw new IOException("Arquivo de preferências ilegível. O original foi preservado.");
            Directory.CreateDirectory(Path.GetDirectoryName(LibraryPath)!);
            File.WriteAllText(temp, JsonSerializer.Serialize(_library));
            File.Move(temp, LibraryPath, true);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Alterações disponíveis apenas nesta sessão. {ex.Message}", "Inventário");
            return false;
        }
    }

    private void RememberAddition(string id)
    {
        _library.Recent.Remove(id);
        _library.Recent.Insert(0, id);
        if (_library.Recent.Count > 20) _library.Recent.RemoveRange(20, _library.Recent.Count - 20);
    }

    private static string CategoryIcon(string category) => category switch
    {
        "accessory" => "♦", "ammo" => "◎", "armor" => "⛨", "blueprint" => "▤",
        "consumable" => "✚", "enhancement" => "⇧", "food" => "♨", "glider" => "✈",
        "ingredient" => "♧", "key" => "⚿", "material" => "⬡", "pal_egg" => "⬭",
        "pal_gear" => "⚙", "skill_fruit" => "✦", "sphere" => "◉", "sphere_module" => "⊕",
        "weapon" => "⚔", _ => "◆"
    };
    private static ToggleState CreateInventoryOperationOption(string text) => new() { Text = text };
    private void InitializeInventory()
    {
        LoadInventoryLibrary();
        _inventoryItemSearch.PlaceholderText = "Buscar item por nome ou ID";
        _inventoryItemSearch.AccessibleName = "Buscar item por nome ou ID";
        _inventoryItemSearch.MaxLength = 128;
        _inventoryItemCategoryFilter.AccessibleName = "Filtrar itens por categoria";
        _inventoryItemCategoryFilter.Items.Add("Todas as categorias");
        _inventoryCategoryIds.Clear();
        foreach (var category in PalItemCatalog.Items.Select(item => item.Category)
                     .Where(category => category != "structure")
                     .Distinct(StringComparer.OrdinalIgnoreCase)
                     .OrderBy(PalItemCatalog.CategoryLabel, StringComparer.CurrentCultureIgnoreCase))
        {
            _inventoryCategoryIds.Add(category);
            _inventoryItemCategoryFilter.Items.Add(PalItemCatalog.CategoryLabel(category));
        }
        _inventoryItemCategoryFilter.SelectedIndex = 0;
        _inventoryItemCategoryFilter.SelectedIndexChanged += (_, _) => FilterInventoryItems();
        _inventoryItemList.AccessibleName = "Resultados da busca de itens";
        _inventoryItemSelectedCategory.ForeColor = Accent;
        _inventoryAddOperation.Checked = true;
        _inventoryItemStatus.Text = "Conecte ao Palworld em um mundo solo para adicionar itens.";
        _resetCatalog = CenterButton("Limpar filtros");
        _resetCatalog.AccessibleName = "Limpar a busca do inventário";
        _resetCatalog.Click += (_, _) =>
        {
            _inventoryItemSearch.Clear();
            _inventoryView.SelectedIndex = 0;
            _rarityFilter.SelectedIndex = 0;
            _inventoryItemCategoryFilter.SelectedIndex = 0;
        };
        ToggleState[] operations = [_inventoryAddOperation, _inventoryRemoveOperation, _inventorySetTotalOperation];
        foreach (var operation in operations)
            operation.Click += (_, _) =>
            {
                foreach (var other in operations) other.Checked = other == operation;
                UpdateInventoryItemOperation();
            };
        UpdateInventoryItemOperation();
        _inventoryView.Items.AddRange(["Todos os itens", "★ Favoritos", "Histórico"]);
        _rarityFilter.Items.Add("Todas as raridades");
        _rarityFilter.Items.AddRange(RarityNames);
        foreach (var box in new[] { _inventoryView, _rarityFilter })
        {
            box.SelectedIndex = 0;
            box.SelectedIndexChanged += (_, _) => FilterInventoryItems();
        }
        _favoriteItem.Click += (_, _) =>
        {
            if (_inventoryItemList.SelectedItem is not PalItem item) return;
            if (!_library.Favorites.Add(item.Id)) _library.Favorites.Remove(item.Id);
            SaveInventoryLibrary();
            FilterInventoryItems();
        };
        _quantities = new[] { 1, 10, 50, 100, 999 }.Select(amount =>
        {
            var button = CenterButton(amount.ToString());
            button.Click += (_, _) => _inventoryItemCountInput.Value = amount;
            return button;
        }).ToArray();
        _kits = CenterButton("Meus kits");
        _kits.Click += (_, _) => ShowInventoryKits();
        FilterInventoryItems();
    }

    private void FilterInventoryItems()
    {
        var query = _inventoryItemSearch.Text.Trim();
        var selectedId = (_inventoryItemList.SelectedItem as PalItem)?.Id;
        var categoryIndex = _inventoryItemCategoryFilter.SelectedIndex;
        var selectedCategory = categoryIndex > 0 && categoryIndex <= _inventoryCategoryIds.Count
            ? _inventoryCategoryIds[categoryIndex - 1]
            : null;
        var matches = PalItemCatalog.Items.Where(item => item.Category != "structure" &&
            (selectedCategory is null || string.Equals(item.Category, selectedCategory, StringComparison.OrdinalIgnoreCase)) &&
            (_inventoryView.SelectedIndex != 1 || _library.Favorites.Contains(item.Id)) &&
            (_inventoryView.SelectedIndex != 2 || _library.Recent.Contains(item.Id)) &&
            (_rarityFilter.SelectedIndex <= 0 || Rarities.GetValueOrDefault(item.Id, 5) == _rarityFilter.SelectedIndex - 1) &&
            InventoryNames.Matches(item, query))
            .OrderBy(item => _inventoryView.SelectedIndex == 2 ? _library.Recent.IndexOf(item.Id) : 0)
            .ThenBy(InventoryNames.Display, InventoryNames.SortOrder).ToArray();

        _inventoryItemList.BeginUpdate();
        try
        {
            _inventoryItemList.Items.Clear();
            _inventoryItemList.Items.AddRange(matches);
            if (selectedId is not null)
            {
                for (var index = 0; index < _inventoryItemList.Items.Count; index++)
                {
                    if (_inventoryItemList.Items[index] is PalItem item && item.Id == selectedId)
                    {
                        _inventoryItemList.SelectedIndex = index;
                        break;
                    }
                }
            }
        }
        finally
        {
            _inventoryItemList.EndUpdate();
        }

        var catalogCount = PalItemCatalog.Items.Count(item => item.Category != "structure");
        _inventoryItemCatalogStatus.Text = matches.Length == 0
            ? _inventoryView.SelectedIndex == 1 && _library.Favorites.Count == 0 ? "Sem favoritos" :
              _inventoryView.SelectedIndex == 2 && _library.Recent.Count == 0 ? "Histórico vazio" : "Sem resultados"
            : $"{matches.Length:N0} de {catalogCount:N0} itens";
        _inventoryItemCatalogStatus.ForeColor = matches.Length == 0 ? Warning : TextMuted;
        if (matches.Length == 0)
            _inventoryEmpty.Text = _inventoryView.SelectedIndex switch
            {
                1 when _library.Favorites.Count == 0 => "Selecione um item no catálogo e clique em Favoritar.",
                2 when _library.Recent.Count == 0 => "Os últimos itens adicionados aparecerão aqui.",
                _ => "Nenhum item corresponde à busca.\nTente outro nome ou clique em Limpar filtros."
            };
        UpdateInventoryItemSelection();
        SyncCatalog();
    }

    private void UpdateInventoryItemSelection()
    {
        _inventoryRarity.Text = _inventoryItemList.SelectedItem is PalItem shown ? RarityNames[Rarities.GetValueOrDefault(shown.Id, 5)] : "";
        _inventoryRarity.ForeColor = _inventoryItemList.SelectedItem is PalItem picked ? RarityColors[Rarities.GetValueOrDefault(picked.Id, 5)] : TextMuted;
        _favoriteItem.Enabled = _inventoryItemList.SelectedItem is PalItem;
        _favoriteItem.Text = _inventoryItemList.SelectedItem is PalItem current && _library.Favorites.Contains(current.Id)
            ? "★ Favorito" : "☆ Favoritar";
        if (_inventoryItemList.SelectedItem is PalItem item)
        {
            _inventoryItemSelected.Text = InventoryNames.Display(item);
            _inventoryItemSelected.ForeColor = TextMain;
            _inventoryItemSelectedCategory.Text = PalItemCatalog.CategoryLabel(item.Category);
            _inventoryItemSelectedId.Text = $"ID  {item.Id}";
        }
        else
        {
            _inventoryItemSelected.Text = "Selecione um item";
            _inventoryItemSelected.ForeColor = TextMain;
            _inventoryItemSelectedCategory.Text = "—";
            _inventoryItemSelectedId.Text = "Escolha um item no catálogo";
        }

        _addInventoryItemButton.Enabled = _session.IsAttached && _session.RegistryAvailable &&
            _inventoryItemList.SelectedItem is PalItem;
    }

    private void UpdateInventoryItemOperation()
    {
        _addInventoryItemButton.Text = _inventoryRemoveOperation.Checked ? "Remover item"
            : _inventorySetTotalOperation.Checked ? "Definir total" : "Adicionar item";
        _inventoryItemCountInput.AccessibleName = _inventorySetTotalOperation.Checked
            ? "Quantidade total desejada"
            : "Quantidade da operação";
    }
    private void AddInventoryItem()
    {
        if (!_session.IsAttached || !_session.HasPlayer)
        {
            _inventoryItemStatus.Text = "Conecte ao Palworld em um mundo solo antes de adicionar itens.";
            _inventoryItemStatus.ForeColor = Warning;
            return;
        }

        if (_inventoryItemList.SelectedItem is not PalItem selectedItem)
        {
            _inventoryItemStatus.Text = "Busque e selecione um item antes de adicionar.";
            _inventoryItemStatus.ForeColor = Warning;
            return;
        }

        var count = decimal.ToInt32(_inventoryItemCountInput.Value);
        var succeeded = _inventoryRemoveOperation.Checked ? _session.RemoveInventoryItem(selectedItem.Id, count)
            : _inventorySetTotalOperation.Checked ? _session.SetInventoryItemTotal(selectedItem.Id, count)
            : _session.AddInventoryItem(selectedItem.Id, count);
        _inventoryItemStatus.Text = _session.InventoryItemStatus;
        _inventoryItemStatus.ForeColor = succeeded ? Success : Warning;
        if (succeeded && _inventoryAddOperation.Checked && count > 0)
        {
            RememberAddition(selectedItem.Id);
            SaveInventoryLibrary();
            if (_inventoryView.SelectedIndex == 2) FilterInventoryItems();
        }
    }
    private void ShowInventoryKits()
    {
        var dialog = BuildKitDialog();
        dialog.ShowDialog(this);
        FilterInventoryItems();
    }

    private TrainerDialog BuildKitDialog()
    {
        var items = PalItemCatalog.Items.Where(i => i.Category != "structure").ToDictionary(i => i.Id);
        var dialog = WildWindow("Kits do inventário", 600, 465);
        var kits = new ChoiceState { AccessibleName = "Kit salvo" };
        kits.Items.Add("Novo kit");
        kits.Items.AddRange(_library.Kits.Keys.Order().ToArray());
        var name = new InputState { PlaceholderText = "Nome do kit", MaxLength = 50 };
        var choice = new ChoiceState { Format = value => value is PalItem item
            ? $"{InventoryNames.Display(item)} · {item.Id}" : value.ToString() ?? "" };
        choice.Items.AddRange(items.Values.OrderBy(InventoryNames.Display, InventoryNames.SortOrder).ToArray());
        choice.SelectedItem = _inventoryItemList.SelectedItem;
        var quantity = new QuantityState { Minimum = 1, Maximum = 9999, Value = Math.Max(1, _inventoryItemCountInput.Value) };
        var lines = new ChoiceState();
        var entries = new Dictionary<string, int>();
        var feedback = new TextState { Text = "Selecione um item e defina a quantidade.", ForeColor = TextMuted };
        var include = CenterButton("Incluir / atualizar");
        var remove = CenterButton("Retirar do kit");
        var delete = CenterButton("Excluir kit salvo");
        var save = CenterButton("Salvar kit");
        var apply = CenterButton("Adicionar ao inventário");
        void RefreshLines()
        {
            lines.Items.Clear();
            foreach (var (id, amount) in entries)
            {
                var label = items.TryGetValue(id, out var item) ? InventoryNames.Display(item) : "Indisponível";
                lines.Items.Add($"{amount:N0} × {label}  ·  {id}");
            }
            feedback.Text = $"{entries.Count} itens diferentes. Salve o kit para reutilizá-lo.";
            apply.Enabled = entries.Count > 0 && entries.All(pair => items.ContainsKey(pair.Key) && pair.Value is >= 1 and <= 9999);
        }
        kits.SelectedIndexChanged += (_, _) =>
        {
            if (kits.SelectedIndex < 0) return;
            delete.Enabled = kits.SelectedIndex > 0;
            name.Text = delete.Enabled ? kits.Text : "";
            entries = delete.Enabled ? new(_library.Kits[kits.Text]) : new();
            RefreshLines();
        };
        kits.SelectedIndex = 0;
        lines.SelectedIndexChanged += (_, _) =>
        {
            if (lines.SelectedIndex < 0) return;
            var pair = entries.ElementAt(lines.SelectedIndex);
            choice.SelectedItem = items.GetValueOrDefault(pair.Key);
            quantity.Value = Math.Clamp(pair.Value, 1, 9999);
        };
        include.Click += (_, _) =>
        {
            if (choice.SelectedItem is not PalItem item) { feedback.Text = "Selecione um item."; return; }
            entries[item.Id] = (int)quantity.Value;
            RefreshLines();
        };
        remove.Click += (_, _) =>
        {
            if (lines.SelectedIndex < 0) return;
            entries.Remove(entries.Keys.ElementAt(lines.SelectedIndex));
            RefreshLines();
        };
        delete.Click += (_, _) =>
        {
            if (kits.SelectedIndex <= 0 || MessageBox.Show(dialog, $"Excluir o kit {kits.Text}?", "Kits",
                System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes) return;
            var key = kits.Text;
            _library.Kits.Remove(key);
            kits.SelectedIndex = 0;
            kits.Items.Remove(key);
            SaveInventoryLibrary();
        };
        save.Click += (_, _) =>
        {
            var key = name.Text.Trim();
            if (key.Length == 0 || key == "Novo kit" || entries.Count == 0)
            {
                feedback.Text = "Informe um nome próprio e inclua ao menos um item.";
                return;
            }
            if (_library.Kits.ContainsKey(key) && MessageBox.Show(dialog, $"Substituir o kit {key}?", "Kits",
                System.Windows.MessageBoxButton.YesNo) != System.Windows.MessageBoxResult.Yes) return;
            _library.Kits[key] = new(entries);
            if (!kits.Items.Contains(key)) kits.Items.Add(key);
            kits.SelectedItem = key;
            if (SaveInventoryLibrary()) feedback.Text = $"Kit {key} salvo.";
        };
        apply.Click += (_, _) =>
        {
            if (!_session.IsAttached || !_session.HasPlayer || !_session.RegistryAvailable)
            {
                feedback.Text = "Conecte ao personagem em mundo solo antes de aplicar o kit.";
                return;
            }
            if (MessageBox.Show(dialog, $"Adicionar {entries.Values.Sum(v => (long)v):N0} unidades de {entries.Count} itens? " +
                "Se houver falha, os itens já adicionados serão mantidos.", "Aplicar kit", System.Windows.MessageBoxButton.YesNo,
                System.Windows.MessageBoxImage.Question, System.Windows.MessageBoxResult.No) != System.Windows.MessageBoxResult.Yes) return;
            var completed = 0;
            string? error = null;
            foreach (var (id, amount) in entries.ToArray())
            {
                if (!_session.AddInventoryItem(id, amount))
                {
                    error = $"{InventoryNames.Display(items[id])} — {_session.InventoryItemStatus}";
                    break;
                }
                entries.Remove(id);
                RememberAddition(id);
                completed++;
            }
            RefreshLines();
            feedback.Text = error is null ? $"Kit aplicado. {completed} itens adicionados."
                : $"{completed} concluídos. Confira o inventário antes de repetir. {error}";
            if (completed > 0) SaveInventoryLibrary();
        };
        dialog.View = (ui, window) => KitView(ui, window, kits, name, choice, quantity, lines, include,
            remove, delete, feedback, save, apply);
        return dialog;
    }
}
