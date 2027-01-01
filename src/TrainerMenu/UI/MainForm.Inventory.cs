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
    private readonly Label _inventoryEmpty = new();
    private readonly Label _inventoryRarity = new() { TextAlign = ContentAlignment.MiddleRight };

    partial void FocusSearch(ref bool handled);
    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == (Keys.Control | Keys.F) && (_inventoryPage?.Visible == true || _minimapPage?.Visible == true))
        {
            bool handled = false;
            FocusSearch(ref handled);
            if (handled) return true;
            var search = _inventoryPage?.Visible == true ? _inventoryItemSearch : _minimapSearch;
            search.Focus();
            search.SelectAll();
            return true;
        }
        return base.ProcessCmdKey(ref msg, keyData);
    }

    private readonly PremiumButton _favoriteItem = new();
    private readonly AmberFilter _inventoryView = new();
    private readonly AmberFilter _rarityFilter = new();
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

    partial void CaptureQuantities(TableLayoutPanel quick, Button kits);
    private void BuildInventoryExtras(Control catalog, Control actions)
    {
        LoadInventoryLibrary();
        _inventoryItemList.Disposed += (_, _) =>
        {
            foreach (var image in _inventoryIcons.Values) image?.Dispose();
            _inventoryIcons.Clear();
        };
        _inventoryView.Items.AddRange(["Todos os itens", "★ Favoritos", "Histórico"]);
        _rarityFilter.Items.Add("Todas as raridades");
        _rarityFilter.Items.AddRange(RarityNames);
        foreach (var box in new[] { _inventoryView, _rarityFilter })
        {
            box.Font = _inventoryItemCategoryFilter.Font;
            box.BackColor = CardRaised;
            box.ForeColor = TextMain;
            box.FlatStyle = FlatStyle.Flat;
            box.SelectedIndex = 0;
            box.SelectedIndexChanged += (_, _) => FilterInventoryItems();
            catalog.Controls.Add(box);
        }
        _inventoryEmpty.TextAlign = ContentAlignment.MiddleCenter;
        _inventoryEmpty.ForeColor = TextMuted;
        _inventoryEmpty.BackColor = Card;
        catalog.Controls.Add(_inventoryEmpty);
        _inventoryEmpty.BringToFront();
        _inventoryItemList.SizeChanged += (_, _) => _inventoryEmpty.Bounds = _inventoryItemList.Bounds;
        _inventoryEmpty.Bounds = _inventoryItemList.Bounds;
        catalog.SizeChanged += (_, _) =>
        {
            var half = Math.Max(1, (catalog.ClientSize.Width - 44) / 2);
            _inventoryView.SetBounds(18, 118, half, 32);
            _rarityFilter.SetBounds(26 + half, 118, half, 32);
        };

        StyleSecondaryButton(_favoriteItem);
        actions.Controls.Add(_inventoryRarity);
        _favoriteItem.SetBounds(152, 92, 100, 29);
        _favoriteItem.Click += (_, _) =>
        {
            if (_inventoryItemList.SelectedItem is not PalItem item) return;
            if (!_library.Favorites.Add(item.Id)) _library.Favorites.Remove(item.Id);
            SaveInventoryLibrary();
            FilterInventoryItems();
        };
        actions.Controls.Add(_favoriteItem);
        var quick = new TableLayoutPanel { ColumnCount = 5, RowCount = 1, BackColor = Card };
        foreach (var amount in new[] { 1, 10, 50, 100, 999 })
        {
            quick.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));
            var button = new PremiumButton { Text = amount.ToString(), Dock = DockStyle.Fill, Margin = new Padding(1) };
            StyleSecondaryButton(button);
            button.Click += (_, _) => _inventoryItemCountInput.Value = amount;
            quick.Controls.Add(button);
        }
        var kits = new PremiumButton { Text = "Meus kits" };
        StyleSecondaryButton(kits);
        kits.Click += (_, _) => ShowInventoryKits();
        actions.Controls.AddRange([quick, kits]);
        CaptureQuantities(quick, kits);
        SetTabSequence(_favoriteItem, _inventoryAddOperation, _inventoryRemoveOperation,
            _inventorySetTotalOperation, _inventoryItemCountInput, quick, _addInventoryItemButton, kits);
        actions.SizeChanged += (_, _) =>
        {
            var width = Math.Max(150, actions.ClientSize.Width - 36);
            quick.SetBounds(18, 365, width, 32);
            kits.SetBounds(18, 449, width, 32);
            _favoriteItem.Left = width + 18 - _favoriteItem.Width;
            _inventoryRarity.SetBounds(158, 12, Math.Max(1, width - 140), 23);
        };
    }

    private readonly Dictionary<string, Bitmap?> _inventoryIcons = new();

    private Bitmap? GetInventoryIcon(string id)
    {
        if (_inventoryIcons.TryGetValue(id, out var cached)) return cached;
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "InventoryIcons", id + ".png");
        _inventoryIcons[id] = null;
        if (!File.Exists(path)) return null;
        try
        {
            using var file = File.OpenRead(path);
            if (file.Length > 8 * 1024 * 1024) return null;
            using var image = Image.FromStream(file);
            if (image.Width > 4096 || image.Height > 4096) return null;
            var scale = 32f / Math.Max(image.Width, image.Height);
            return _inventoryIcons[id] = new Bitmap(image, Math.Max(1, (int)(image.Width * scale)),
                Math.Max(1, (int)(image.Height * scale)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException
            or OutOfMemoryException or System.Runtime.InteropServices.ExternalException)
        {
            return null;
        }
    }

    private static string CategoryIcon(string category) => category switch
    {
        "accessory" => "♦", "ammo" => "◎", "armor" => "⛨", "blueprint" => "▤",
        "consumable" => "✚", "enhancement" => "⇧", "food" => "♨", "glider" => "✈",
        "ingredient" => "♧", "key" => "⚿", "material" => "⬡", "pal_egg" => "⬭",
        "pal_gear" => "⚙", "skill_fruit" => "✦", "sphere" => "◉", "sphere_module" => "⊕",
        "weapon" => "⚔", _ => "◆"
    };

    private void ShowInventoryKits()
    {
        using var dialog = BuildKitDialog();
        dialog.ShowDialog(this);
        FilterInventoryItems();
    }

    private TrainerDialog BuildKitDialog()
    {
        var items = PalItemCatalog.Items.Where(i => i.Category != "structure").ToDictionary(i => i.Id);
        var dialog = new TrainerDialog
        {
            Text = "Kits do inventário", ClientSize = new Size(600, 465), BackColor = Card,
            AutoScaleDimensions = new SizeF(96, 96), AutoScaleMode = AutoScaleMode.Dpi, AutoScroll = true,
            ForeColor = TextMain
        };
#if !PAL_WPF
        ConfigureDialog(dialog, resizable: false);
#endif
        var kits = new AmberFilter { DropDownStyle = ComboBoxStyle.DropDownList, AccessibleName = "Kit salvo" };
        kits.Items.Add("Novo kit");
        kits.Items.AddRange(_library.Kits.Keys.Order().ToArray());
        var name = new TextBox { PlaceholderText = "Nome do kit", MaxLength = 50, BorderStyle = BorderStyle.FixedSingle };
        var choice = new AmberFilter { DropDownStyle = ComboBoxStyle.DropDownList, FormattingEnabled = true,
            AutoCompleteSource = AutoCompleteSource.ListItems, AutoCompleteMode = AutoCompleteMode.SuggestAppend };
        choice.Format += (_, e) =>
        {
            if (e.ListItem is PalItem item) e.Value = $"{InventoryNames.Display(item)} · {item.Id}";
        };
        choice.Items.AddRange(items.Values.OrderBy(InventoryNames.Display, InventoryNames.SortOrder).ToArray());
        choice.SelectedItem = _inventoryItemList.SelectedItem;
        var quantity = new NumericUpDown { Minimum = 1, Maximum = 9999, Value = Math.Max(1, _inventoryItemCountInput.Value),
            BorderStyle = BorderStyle.FixedSingle };
        var lines = new ListBox { IntegralHeight = false, HorizontalScrollbar = true, BorderStyle = BorderStyle.FixedSingle };
        var entries = new Dictionary<string, int>();
        var feedback = MakeLabel("Selecione um item e defina a quantidade.", 9, FontStyle.Regular, TextMuted);
        feedback.SetBounds(18, 365, 564, 43);
        dialog.Controls.Add(feedback);
        void Place(Control control, int x, int y, int width, int height = 30)
        {
            control.SetBounds(x, y, width, height);
            control.BackColor = CardRaised;
            control.ForeColor = TextMain;
            dialog.Controls.Add(control);
        }
        PremiumButton ButtonAt(string text, int x, int y, int width)
        {
            var button = new PremiumButton { Text = text };
            StyleSecondaryButton(button);
            Place(button, x, y, width, 34);
            return button;
        }
        Place(kits, 18, 18, 215);
        Place(name, 245, 18 + (kits.Height - name.PreferredHeight) / 2, 337);
        Place(choice, 18, 65, 313);
        choice.DropDownWidth = dialog.LogicalToDeviceUnits(564);
        kits.DropDownWidth = dialog.LogicalToDeviceUnits(400);
        Place(quantity, 340, 65 + (choice.Height - quantity.PreferredHeight) / 2, 80);
        Place(lines, 18, 112, 564, 195);
        var include = ButtonAt("Incluir / atualizar", 430, 65 + (choice.Height - 34) / 2, 152);
        var remove = ButtonAt("Retirar do kit", 18, 318, 140);
        var delete = ButtonAt("Excluir kit salvo", 434, 318, 148);
        var save = ButtonAt("Salvar kit", 18, 412, 152);
        var apply = ButtonAt("Adicionar ao inventário", 350, 412, 232);
        StylePrimaryButton(apply);
        SetTabSequence(kits, name, choice, quantity, include, lines, remove, delete, save, apply);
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
                MessageBoxButtons.YesNo) != DialogResult.Yes) return;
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
                MessageBoxButtons.YesNo) != DialogResult.Yes) return;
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
                "Se houver falha, os itens já adicionados serão mantidos.", "Aplicar kit", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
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
#if PAL_WPF
        dialog.View = (ui, window) => KitView(ui, window, kits, name, choice, quantity, lines, include,
            remove, delete, feedback, save, apply);
#endif
        return dialog;
    }
}
