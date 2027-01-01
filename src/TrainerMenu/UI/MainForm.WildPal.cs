namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private static AmberFilter WildFilter(string name) => new()
    {
        AccessibleName = name, DropDownStyle = ComboBoxStyle.DropDownList,
        FlatStyle = FlatStyle.Flat, BackColor = CardRaised, ForeColor = TextMain, MaxDropDownItems = 12
    };

    private readonly TextBox _wildSearch = new()
    {
        AccessibleName = "Buscar Pal selvagem", PlaceholderText = "Ex.: Fuack, água, #005B",
        BackColor = CardRaised, ForeColor = TextMain, BorderStyle = BorderStyle.FixedSingle
    };
    private readonly AmberFilter _wildCategory = WildFilter("Categoria do Pal");
    private readonly AmberFilter _wildElement = WildFilter("Elemento do Pal");
    private readonly AmberFilter _wildSpecies = WildFilter("Espécie selvagem");
    private readonly NumberStepper _wildLevel = new("Nível do Pal selvagem", 1, PalAttributeEditor.MaximumPalLevel, 10);
    private readonly PremiumButton _wildGenerate = new() { Text = "Gerar Pal", Enabled = false };
    private bool _generatingWildPal;

    partial void CaptureGenerator(Button clear, Button favorite, Button random, Button edit, Button library,
        Label species, Label detail, Label summary, Label status);

    private Control BuildWildPalCard()
    {
        var card = CreateCategoryCard("Gerador de Pals", "Mundo solo · A 5 m de você", "wild-pal");
        var searchLabel = MakeLabel("Nome, elemento ou nº da Paldeck", 9F, FontStyle.Bold, TextMuted);
        var species = MakeLabel("Espécie", 9F, FontStyle.Bold, TextMuted);
        var level = MakeLabel("Nível", 9F, FontStyle.Bold, TextMuted);
        var status = MakeLabel("", 9F, FontStyle.Regular, TextMuted);
        var detail = MakeLabel("", 9F, FontStyle.Regular, TextMuted);
        var clear = new Button { Text = "", AccessibleName = "Limpar filtros de Pals", FlatStyle = FlatStyle.Flat,
            BackColor = CardRaised, ForeColor = TextMain };
        clear.FlatAppearance.BorderColor = Border;
        var favorite = WildButton("");
        favorite.AccessibleName = "Alternar favorito";
        bool isFavorite = false;
        StyleWildAction(clear, WildActionTone.Utility, () => WildIcon.Clear);
        StyleWildAction(favorite, WildActionTone.Utility,
            () => isFavorite ? WildIcon.StarFilled : WildIcon.Star);
        var random = WildButton("Sortear");
        var edit = WildButton("Configurar");
        var library = WildButton("Biblioteca");
        StyleWildAction(random, WildActionTone.Secondary);
        StyleWildAction(edit, WildActionTone.Profile);
        StyleWildAction(library, WildActionTone.Secondary);
        StyleWildAction(_wildGenerate, WildActionTone.Primary);
        var summary = MakeLabel("", 9F, FontStyle.Bold, Accent);
        CaptureGenerator(clear, favorite, random, edit, library, species, detail, summary, status);
        WildSpecies? last = null;
        _wildCategory.Items.AddRange(["Disponíveis", "Favoritos", "Normais", "Variantes", "Lendários", "Eventos", "Chefes", "Indisponíveis"]);
        _wildElement.Items.Add("Elementos");
        foreach (var element in WildPalCatalog.All.SelectMany(p => p.Elements.Split('/', StringSplitOptions.RemoveEmptyEntries))
                     .Distinct().OrderBy(e => e))
            _wildElement.Items.Add(element);
        _wildElement.SelectedIndex = _wildCategory.SelectedIndex = 0;
        StylePrimaryButton(_wildGenerate);
        var body = BuildWildGeneratorLayout(card, searchLabel, clear, species, favorite,
            detail, random, level, edit, library, summary);
        card.Controls.AddRange([body, _wildGenerate, status]);
        _wildGenerate.TabIndex = 1;
        _wildGenerate.AccessibleDescription = "Executa a geração com a seleção e o perfil atuais.";
        bool updating = false;
        _wildSearch.TextChanged += Filter;
        _wildCategory.SelectedIndexChanged += Filter;
        _wildElement.SelectedIndexChanged += Filter;
        _wildSpecies.SelectedIndexChanged += (_, _) => { if (!updating) ShowSelection(); };
        favorite.Click += (_, _) =>
        {
            if (_wildSpecies.SelectedItem is not WildSpecies { Available: true } pal) return;
            if (!_wildLibrary.Favorites.Add(pal.Id)) _wildLibrary.Favorites.Remove(pal.Id);
            if (_wildCategory.SelectedItem as string == "Favoritos") Filter(null, EventArgs.Empty);
            else ShowSelection();
            if (!_wildLibrary.Save(WildLibrary.DefaultPath))
            { status.Text = "Favorito alterado apenas nesta sessão."; status.ForeColor = Warning; }
        };
        random.Click += (_, _) =>
        {
            int count = _wildSpecies.Items.Count;
            if (count < 2) return;
            _wildSpecies.SelectedIndex = (_wildSpecies.SelectedIndex + Random.Shared.Next(1, count)) % count;
        };
        edit.Click += (_, _) =>
        {
            if (_wildSpecies.SelectedItem is not WildSpecies { Kind: "Pal" } pal) return;
            using var editor = BuildWildEditor(pal, (int)_wildLevel.Value);
            if (editor.ShowDialog(this) == DialogResult.OK) ShowSelection();
        };
        library.Click += (_, _) =>
        {
            if (BrowseWildPresets() is not { Valid: true } preset) return;
            clear.PerformClick();
            _wildSpecies.SelectedItem = WildPalCatalog.Allowed[preset.Id];
            _wildLevel.Value = preset.Level;
            _wildOptions = preset.Options;
            ShowSelection();
        };
        clear.Click += (_, _) =>
        {
            updating = true;
            _wildSearch.Clear();
            _wildElement.SelectedIndex = _wildCategory.SelectedIndex = 0;
            updating = false;
            Filter(null, EventArgs.Empty);
            _wildSearch.Focus();
        };
        Filter(null, EventArgs.Empty);
        card.SizeChanged += (_, _) => LayoutFields();
        LayoutFields();

        _wildGenerate.Click += async (_, _) =>
        {
            if (_generatingWildPal || _travelBusy || _wildSpecies.SelectedItem is not WildSpecies { Available: true } selected) return;
            _generatingWildPal = true;
            favorite.Enabled = random.Enabled = edit.Enabled = library.Enabled = false;
            clear.Enabled = _wildSearch.Enabled = _wildCategory.Enabled = _wildElement.Enabled = false;
            _wildGenerate.Enabled = _wildSpecies.Enabled = _wildLevel.Enabled = false;
            status.Text = "Aguardando confirmação do jogo…";
            status.ForeColor = TextMuted;
            try
            {
                var rank = (int)_wildLevel.Value;
                var result = await _session.SpawnWildPalAsync(selected.Id, rank, _wildOptions,
                    () => !card.IsDisposed && !Disposing && !IsDisposed && !_travelBusy);
                if (card.IsDisposed) return;
                status.Text = result.Message;
                status.ForeColor = result.Success ? Success : Warning;
                if (result.Success)
                {
                    _wildLibrary.History.Insert(0,new WildPreset(DateTime.Now.ToString("dd/MM HH:mm"), selected.Id, rank, _wildOptions));
                    if (_wildLibrary.History.Count > 30) _wildLibrary.History.RemoveAt(30);
                    if (!_wildLibrary.Save(WildLibrary.DefaultPath)) status.Text += " Histórico local não salvo.";
                }
                await Task.Delay(2000);
            }
            finally
            {
                _generatingWildPal = false;
                if (!card.IsDisposed)
                {
                    clear.Enabled = _wildSearch.Enabled = _wildCategory.Enabled = _wildElement.Enabled = true;
                    _wildSpecies.Enabled = _wildLevel.Enabled = favorite.Enabled = library.Enabled = true;
                    random.Enabled = _wildSpecies.Items.Count > 1;
                    edit.Enabled = selected.Kind == "Pal";
                    RefreshWildPal();
                }
            }
        };
        return card;

        void Filter(object? sender, EventArgs args)
        {
            if (updating) return;
            var previous = (_wildSpecies.SelectedItem as WildSpecies)?.Id ?? "SheepBall";
            var query = _wildSearch.Text.Trim();
            var element = _wildElement.SelectedItem as string ?? "Elementos";
            var category = _wildCategory.SelectedItem as string ?? "Disponíveis";
            var favorites = category == "Favoritos";
            var options = WildPalCatalog.All.Where(p => (!favorites || _wildLibrary.Favorites.Contains(p.Id)) &&
                p.Matches(query, element, favorites ? "Disponíveis" : category)).ToArray();
            updating = true;
            _wildSpecies.BeginUpdate();
            try
            {
                _wildSpecies.Items.Clear();
                _wildSpecies.Items.AddRange(options);
                if (options.Length > 0)
                    _wildSpecies.SelectedIndex = Math.Max(0, Array.FindIndex(options, p => p.Id == previous));
            }
            finally
            {
                _wildSpecies.EndUpdate();
                updating = false;
            }
            species.Text = $"Espécie · {options.Length}";
            ShowSelection();
        }

        void ShowSelection()
        {
            var pal = _wildSpecies.SelectedItem as WildSpecies;
            if (last != pal) _wildOptions = new();
            last = pal;
            favorite.Enabled = pal is { Available: true };
            isFavorite = pal != null && _wildLibrary.Favorites.Contains(pal.Id);
            favorite.Invalidate();
            edit.Enabled = pal is { Kind: "Pal" };
            random.Enabled = favorite.Enabled && _wildSpecies.Items.Count > 1;
            summary.Text = _wildOptions.Custom ? _wildOptions.Summary : pal is { Available: true } ? "Perfil natural" : "";
            summary.ForeColor = _wildOptions.Custom ? Accent : TextMuted;
            _wildGenerate.Text = _wildOptions.Count > 1 ? $"Gerar {_wildOptions.Count} Pals" :
                _wildOptions.Alpha ? "Gerar Alpha" : _wildOptions.Lucky ? "Gerar Lucky" : "Gerar Pal";
            detail.Text = pal is null ? "" : string.Join(" · ", new[] { pal.Category, pal.Elements }.Where(s => s.Length > 0));
            status.ForeColor = pal is { Available: true } ? TextMuted : Warning;
            status.Text = pal switch
            {
                null => "Nenhum resultado. Limpe ou ajuste os filtros.",
                { Kind: "Bloqueado" } => "Somente consulta. Registro sem dados suficientes nesta versão.",
                { Available: false } => "Somente consulta. Chefes exigem um encontro próprio.",
                _ when _wildOptions.Custom => "Experimental · Fique parado até a confirmação.",
                _ => "Fique a pé em área aberta, com o NoClip desligado."
            };
            _wildSpecies.Enabled = pal != null;
            _wildLevel.Enabled = pal is { Available: true };
            RefreshWildPal();
        }

        void LayoutFields()
        {
            int D(int n) => card.LogicalToDeviceUnits(n);
            var width = Math.Max(1, card.ClientSize.Width - D(36));
            int[] logicalRows = [22, 40, 39, 23, 42, 24, 24, 42, 42, 26];
            body.SuspendLayout();
            for (int i = 0; i < logicalRows.Length; i++)
            {
                body.RowStyles[i].SizeType = SizeType.Absolute;
                body.RowStyles[i].Height = D(logicalRows[i]);
            }
            body.SetBounds(D(18), D(72), width, logicalRows.Sum(D));
            body.ResumeLayout();
            _wildSpecies.DropDownWidth = Math.Max(width, D(315));

            _wildGenerate.SetBounds(D(18), body.Bottom + D(6), width, D(40));
            status.AutoEllipsis = false;
            status.SetBounds(D(18), _wildGenerate.Bottom + D(7), width, D(43));
        }
    }

    private void RefreshWildPal() =>
        _wildGenerate.Enabled = !_generatingWildPal && !_travelBusy &&
            _wildSpecies.SelectedItem is WildSpecies { Available: true } && _session.CanSpawnWildPal;
}
