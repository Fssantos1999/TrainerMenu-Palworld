using System.Drawing.Drawing2D;
using System.Numerics;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{

    partial void CaptureClear(Button button);
    private Control BuildInventoryPage()
    {
        var scroll = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Background };
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Top, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 1, RowCount = 3, BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 512));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));

        scroll.ClientSizeChanged += (_, _) =>
        {
            var height = Math.Max(512, scroll.ClientSize.Height - 136);
            if (layout.RowStyles[1].Height != height) layout.RowStyles[1].Height = height;
        };

        var heading = PageHeading("INVENTÁRIO", "Inventário", "Ctrl+F para buscar por nome ou ID. Use os filtros para encontrar favoritos e itens recentes.");
        layout.Controls.Add(heading, 0, 0);

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1,
            BackColor = Background, Margin = Padding.Empty, Padding = Padding.Empty
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62F));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38F));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var catalogCard = new RoundedPanel
        {
            Dock = DockStyle.Fill, FillColor = Card, Radius = 15,
            Margin = new Padding(0, 0, 12, 0), Padding = Padding.Empty
        };
        var catalogTitle = MakeLabel("CATÁLOGO", 9F, FontStyle.Bold, TextMuted);
        catalogTitle.SetBounds(18, 14, 98, 19);
        catalogCard.Controls.Add(catalogTitle);
        _inventoryItemSearch.SetBounds(18, 40, 420, 32);
        _inventoryItemSearch.BackColor = CardRaised;
        _inventoryItemSearch.ForeColor = TextMain;
        _inventoryItemSearch.BorderStyle = BorderStyle.FixedSingle;
        _inventoryItemSearch.Font = new Font("Segoe UI", 9F);
        _inventoryItemSearch.PlaceholderText = "Buscar item por nome ou ID";
        _inventoryItemSearch.AccessibleName = "Buscar item por nome ou ID";
        _inventoryItemSearch.MaxLength = 128;
        var clearSearch = new PremiumButton { Text = "Limpar filtros" };
        CaptureClear(clearSearch);
        StyleSecondaryButton(clearSearch);
        clearSearch.SetBounds(0, 40, 100, 28);
        _inventoryItemSearch.Top = clearSearch.Top + (clearSearch.Height - _inventoryItemSearch.PreferredHeight) / 2;
        clearSearch.AccessibleName = "Limpar a busca do inventário";
        clearSearch.Click += (_, _) =>
        {
            _inventoryItemSearch.Clear();
            _inventoryView.SelectedIndex = 0;
            _rarityFilter.SelectedIndex = 0;
            _inventoryItemCategoryFilter.SelectedIndex = 0;
            _inventoryItemSearch.Focus();
        };
        _inventoryItemSearch.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Escape) _inventoryItemSearch.Clear();
            else if (e.KeyCode == Keys.Down && _inventoryItemList.Items.Count > 0)
            {
                _inventoryItemList.Focus();
                if (_inventoryItemList.SelectedIndex < 0) _inventoryItemList.SelectedIndex = 0;
            }
            else return;
            e.SuppressKeyPress = true;
        };
        catalogCard.SizeChanged += (_, _) =>
        {
            clearSearch.Left = catalogCard.ClientSize.Width - clearSearch.Width - 18;
            _inventoryItemSearch.Width = Math.Max(1, clearSearch.Left - _inventoryItemSearch.Left - 8);
            _inventoryItemCategoryFilter.Width = Math.Max(1, catalogCard.ClientSize.Width - 36);
            _inventoryItemCatalogStatus.Width = Math.Max(1, catalogCard.ClientSize.Width - 132);
            _inventoryItemList.SetBounds(18, 160, Math.Max(1, catalogCard.ClientSize.Width - 36),
                Math.Max(1, catalogCard.ClientSize.Height - 178));
        };
        catalogCard.Controls.Add(_inventoryItemSearch);
        catalogCard.Controls.Add(clearSearch);

        _inventoryItemCategoryFilter.FlatStyle = FlatStyle.Flat;
        _inventoryItemCategoryFilter.BackColor = CardRaised;
        _inventoryItemCategoryFilter.ForeColor = TextMain;
        _inventoryItemCategoryFilter.Font = new Font("Segoe UI", 9.5F);
        _inventoryItemCategoryFilter.AccessibleName = "Filtrar itens por categoria";
        _inventoryItemCategoryFilter.SetBounds(18, 78, 420, 32);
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
        catalogCard.Controls.Add(_inventoryItemCategoryFilter);

        _inventoryItemCatalogStatus.Font = new Font("Segoe UI", 8F);
        _inventoryItemCatalogStatus.ForeColor = TextMuted;
        _inventoryItemCatalogStatus.AutoEllipsis = true;
        _inventoryItemCatalogStatus.TextAlign = ContentAlignment.MiddleRight;
        _inventoryItemCatalogStatus.SetBounds(114, 14, 300, 19);
        catalogCard.Controls.Add(_inventoryItemCatalogStatus);

        _inventoryItemList.SetBounds(18, 160, 420, 330);
        _inventoryItemList.BackColor = CardRaised;
        _inventoryItemList.ForeColor = TextMain;
        _inventoryItemList.AccessibleName = "Resultados da busca de itens";
        _inventoryItemList.BorderStyle = BorderStyle.None;
        _inventoryItemList.Font = new Font("Segoe UI", 9F);
        _inventoryItemList.ItemHeight = 52;
        _inventoryItemList.IntegralHeight = false;
        _inventoryItemList.DrawItem += DrawInventoryItemRow;
        catalogCard.Controls.Add(_inventoryItemList);
        var actionCard = new RoundedPanel
        {
            Dock = DockStyle.Fill, FillColor = Card, Radius = 15,
            Margin = Padding.Empty, Padding = Padding.Empty
        };
        var selectedTitle = MakeLabel("ITEM SELECIONADO", 8F, FontStyle.Bold, TextMuted);
        selectedTitle.SetBounds(18, 15, 139, 18);
        actionCard.Controls.Add(selectedTitle);
        _inventoryItemSelected.Text = "Selecione um item";
        _inventoryItemSelected.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
        _inventoryItemSelected.ForeColor = TextMain;
        _inventoryItemSelected.AutoEllipsis = true;
        _inventoryItemSelected.TextAlign = ContentAlignment.MiddleLeft;
        _inventoryItemSelected.SetBounds(18, 45, 260, 43);
        _inventoryItemSelectedCategory.Text = "—";
        _inventoryItemSelectedCategory.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
        _inventoryItemSelectedCategory.ForeColor = Accent;
        _inventoryItemSelectedCategory.BackColor = AccentSoft;
        _inventoryItemSelectedCategory.TextAlign = ContentAlignment.MiddleCenter;
        _inventoryItemSelectedCategory.SetBounds(18, 94, 126, 24);
        _inventoryItemSelectedId.Text = "Escolha um item no catálogo";
        _inventoryItemSelectedId.Font = new Font("Segoe UI", 8F);
        _inventoryItemSelectedId.ForeColor = TextMuted;
        _inventoryItemSelectedId.AutoEllipsis = true;
        _inventoryItemSelectedId.SetBounds(18, 124, 260, 20);
        actionCard.Controls.AddRange([_inventoryItemSelected, _inventoryItemSelectedCategory, _inventoryItemSelectedId]);

        var divider = new Panel { Bounds = new Rectangle(18, 151, 260, 1), BackColor = Border };
        actionCard.Controls.Add(divider);
        var operationTitle = MakeLabel("OPERAÇÃO", 8F, FontStyle.Bold, TextMuted);
        operationTitle.SetBounds(18, 165, 260, 16);
        actionCard.Controls.Add(operationTitle);

        _inventoryAddOperation.Checked = true;
        var operations = new RadioButton[] { _inventoryAddOperation, _inventoryRemoveOperation, _inventorySetTotalOperation };
        for (var i = 0; i < operations.Length; i++)
        {
            var option = operations[i];
            option.SetBounds(18, 188 + i * 34, 260, 30);
            option.CheckedChanged += (_, _) => UpdateInventoryItemOperation();
            actionCard.Controls.Add(option);
        }

        var quantityTitle = MakeLabel("QUANTIDADE", 8F, FontStyle.Bold, TextMuted);
        quantityTitle.SetBounds(18, 301, 260, 16);
        actionCard.Controls.Add(quantityTitle);
        _inventoryItemCountInput.SetBounds(18, 322, 260, 40);
        actionCard.Controls.Add(_inventoryItemCountInput);

        UpdateInventoryItemOperation();
        _addInventoryItemButton.SetBounds(18, 403, 260, 40);
        StylePrimaryButton(_addInventoryItemButton);
        actionCard.Controls.Add(_addInventoryItemButton);
        actionCard.SizeChanged += (_, _) =>
        {
            var width = Math.Max(150, actionCard.ClientSize.Width - 36);
            _inventoryItemSelected.Width = width;
            _inventoryItemSelectedCategory.Width = Math.Max(96, width - 108);
            _inventoryItemSelectedId.Width = width;
            divider.Width = width;
            operationTitle.Width = width;
            quantityTitle.Width = width;
            _inventoryItemCountInput.Width = width;
            _addInventoryItemButton.Width = width;
            foreach (var option in operations)
                option.Width = width;
        };

        BuildInventoryExtras(catalogCard, actionCard);
        SetTabSequence(_inventoryItemSearch, clearSearch, _inventoryItemCategoryFilter, _inventoryView,
            _rarityFilter, _inventoryItemList);
        FilterInventoryItems();
        content.Controls.Add(catalogCard, 0, 0);
        content.Controls.Add(actionCard, 1, 0);
        layout.Controls.Add(content, 0, 1);

        _inventoryItemStatus.Text = "Conecte ao Palworld em um mundo solo para adicionar itens.";
        _inventoryItemStatus.Font = new Font("Segoe UI", 8.5F);
        _inventoryItemStatus.ForeColor = TextMuted;
        _inventoryItemStatus.Dock = DockStyle.Fill;
        _inventoryItemStatus.TextAlign = ContentAlignment.MiddleLeft;
        _inventoryItemStatus.AutoEllipsis = true;
        layout.Controls.Add(_inventoryItemStatus, 0, 2);
        scroll.Controls.Add(layout);
        return scroll;
    }

    partial void SyncCatalog();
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
        _inventoryEmpty.Visible = matches.Length == 0;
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

    private static RadioButton CreateInventoryOperationOption(string text) =>
        new()
        {
            Text = text,
            Appearance = Appearance.Button,
            FlatStyle = FlatStyle.Flat,
            UseVisualStyleBackColor = false,
            BackColor = CardRaised,
            ForeColor = TextMain,
            TextAlign = ContentAlignment.MiddleCenter,
            Font = new Font("Segoe UI", 9F, FontStyle.Bold),
            Cursor = Cursors.Hand,
            AccessibleName = text,
            Size = new Size(110, 33),
            Margin = new Padding(0, 0, 8, 0)
        };

    private void UpdateInventoryItemOperation()
    {
        StyleInventoryOperationOption(_inventoryAddOperation);
        StyleInventoryOperationOption(_inventoryRemoveOperation);
        StyleInventoryOperationOption(_inventorySetTotalOperation);
        _addInventoryItemButton.Text = _inventoryRemoveOperation.Checked ? "Remover item"
            : _inventorySetTotalOperation.Checked ? "Definir total" : "Adicionar item";
        _inventoryItemCountInput.AccessibleName = _inventorySetTotalOperation.Checked
            ? "Quantidade total desejada"
            : "Quantidade da operação";
    }

    private static void StyleInventoryOperationOption(RadioButton option)
    {
        option.BackColor = option.Checked ? AccentSoft : CardRaised;
        option.ForeColor = option.Checked ? TextMain : TextMuted;
        option.FlatAppearance.BorderColor = option.Checked ? Accent : Border;
        option.FlatAppearance.CheckedBackColor = AccentSoft;
        option.FlatAppearance.MouseOverBackColor = option.Checked ? AccentSoft : Card;
        option.FlatAppearance.MouseDownBackColor = AccentSoft;
    }

    private void DrawInventoryItemRow(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ListBox list || e.Index < 0 || e.Index >= list.Items.Count ||
            list.Items[e.Index] is not PalItem item)
            return;

        var selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
        using var background = new SolidBrush(selected ? DarkAmber.Selection : Card);
        e.Graphics.FillRectangle(background, e.Bounds);
        if (selected)
        {
            using var stripe = new SolidBrush(Accent);
            e.Graphics.FillRectangle(stripe, e.Bounds.Left, e.Bounds.Top + 4, 3, e.Bounds.Height - 8);
        }
        const int categoryWidth = 88;
        var rarity = Rarities.GetValueOrDefault(item.Id, 5);
        if (GetInventoryIcon(item.Id) is { } icon)
        {
            e.Graphics.DrawImageUnscaled(icon, e.Bounds.Left + 21 - icon.Width / 2,
                e.Bounds.Top + (e.Bounds.Height - icon.Height) / 2);
        }
        else
        {
            using var glyph = new Font("Segoe UI Symbol", 15);
            TextRenderer.DrawText(e.Graphics, CategoryIcon(item.Category), glyph,
                new Rectangle(e.Bounds.Left + 3, e.Bounds.Top, 36, e.Bounds.Height), RarityColors[rarity],
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        }
        var name = new Rectangle(e.Bounds.Left + 44, e.Bounds.Top + 6,
            Math.Max(60, e.Bounds.Width - categoryWidth - 54), 19);
        var category = new Rectangle(e.Bounds.Right - categoryWidth - 10, e.Bounds.Top + 5,
            categoryWidth, 17);
        var id = new Rectangle(e.Bounds.Left + 44, e.Bounds.Top + 28,
            Math.Max(60, e.Bounds.Width - 58), 16);
        using var nameFont = new Font("Segoe UI", 9F, FontStyle.Bold);
        using var detailFont = new Font("Segoe UI", 8F, FontStyle.Regular);
        const TextFormatFlags flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
            TextFormatFlags.EndEllipsis | TextFormatFlags.VerticalCenter;
        TextRenderer.DrawText(e.Graphics, (_library.Favorites.Contains(item.Id) ? "★ " : "") + InventoryNames.Display(item), nameFont, name, TextMain, flags);
        TextRenderer.DrawText(e.Graphics, $"{PalItemCatalog.CategoryLabel(item.Category)}  ·  {item.Id}", detailFont, id, TextMuted, flags);
        category.Y = e.Bounds.Top + 14;
        category.Height = 24;
        using var badge = new SolidBrush(Color.FromArgb(25, RarityColors[rarity]));
        e.Graphics.FillRoundedRectangle(badge, category, 9);
        TextRenderer.DrawText(e.Graphics, RarityNames[rarity], detailFont, category, RarityColors[rarity], flags | TextFormatFlags.HorizontalCenter);
        using var separator = new Pen(Color.FromArgb(105, DarkAmber.Outline));
        e.Graphics.DrawLine(separator, e.Bounds.Left + 10, e.Bounds.Bottom - 1, e.Bounds.Right - 10, e.Bounds.Bottom - 1);
        e.DrawFocusRectangle();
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

}
