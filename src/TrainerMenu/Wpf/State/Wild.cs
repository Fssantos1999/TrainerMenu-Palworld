namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private static ChoiceState WildFilter(string name) => new() { AccessibleName = name };
    private static CommandState WildButton(string text) => CenterButton(text);
    private readonly InputState _wildSearch = new()
    {
        AccessibleName = "Buscar Pal selvagem", PlaceholderText = "Ex.: Fuack, água, #005B",
        BackColor = CardRaised, ForeColor = TextMain,
    };
    private readonly ChoiceState _wildCategory = WildFilter("Categoria do Pal");
    private readonly ChoiceState _wildElement = WildFilter("Elemento do Pal");
    private readonly ChoiceState _wildSpecies = WildFilter("Espécie selvagem");
    private readonly NumberState _wildLevel = new("Nível do Pal selvagem", 1, PalAttributeEditor.MaximumPalLevel, 10);
    private readonly CommandState _wildGenerate = new() { Text = "Gerar Pal", Enabled = false };
    private bool _generatingWildPal;
    private void InitializeWild()
    {
        var species = new TextState { Text = "Espécie", ForeColor = TextMuted };
        var status = new TextState();
        var detail = new TextState();
        var clear = new CommandState { Text = "", AccessibleName = "Limpar filtros de Pals",
            BackColor = CardRaised, ForeColor = TextMain };
        var favorite = WildButton("");
        favorite.AccessibleName = "Alternar favorito";
        var random = WildButton("Sortear");
        var edit = WildButton("Configurar");
        var library = WildButton("Biblioteca");
        var summary = new TextState { Text = "", ForeColor = Accent };
        CaptureGenerator(clear, favorite, random, edit, library, species, detail, summary, status);
        WildSpecies? last = null;
        _wildCategory.Items.AddRange(["Disponíveis", "Favoritos", "Normais", "Variantes", "Lendários", "Eventos", "Chefes", "Indisponíveis"]);
        _wildElement.Items.Add("Elementos");
        foreach (var element in WildPalCatalog.All.SelectMany(p => p.Elements.Split('/', StringSplitOptions.RemoveEmptyEntries))
                     .Distinct().OrderBy(e => e))
            _wildElement.Items.Add(element);
        _wildElement.SelectedIndex = _wildCategory.SelectedIndex = 0;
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
            var editor = BuildWildEditor(pal, (int)_wildLevel.Value);
            if (editor.ShowDialog(this) == System.Windows.MessageBoxResult.OK) ShowSelection();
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
        };
        Filter(null, EventArgs.Empty);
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
                    () => !IsDisposed && !_travelBusy);
                if (IsDisposed) return;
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
                if (!IsDisposed)
                {
                    clear.Enabled = _wildSearch.Enabled = _wildCategory.Enabled = _wildElement.Enabled = true;
                    _wildSpecies.Enabled = _wildLevel.Enabled = favorite.Enabled = library.Enabled = true;
                    random.Enabled = _wildSpecies.Items.Count > 1;
                    edit.Enabled = selected.Kind == "Pal";
                    RefreshWildPal();
                }
            }
        };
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
    }

    private void RefreshWildPal() =>
        _wildGenerate.Enabled = !_generatingWildPal && !_travelBusy &&
            _wildSpecies.SelectedItem is WildSpecies { Available: true } && _session.CanSpawnWildPal;
}
