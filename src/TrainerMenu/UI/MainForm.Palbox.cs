namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private Control? _boxPage;
    private PremiumButton? _boxNavigation;
    private readonly AmberFilter _boxBase = WildFilter("Base de destino");
    private readonly AmberFilter _boxOpenKey = WildFilter("Tecla para abrir a Palbox no jogo");
    private readonly AmberFilter _boxTravelKey = WildFilter("Tecla para viajar à base");
    private readonly AmberFilter _boxSort = WildFilter("Ordenar Pals");
    private readonly AmberFilter _boxNumber = WildFilter("Página da Palbox");
    private readonly PremiumButton _boxLoadBases = new() { Text = "Listar bases" };
    private readonly PremiumButton _boxOpen = new() { Text = "Abrir no jogo" };
    private readonly PremiumButton _boxTravel = new() { Text = "Ir à base" };
    private readonly PremiumButton _boxRefresh = new() { Text = "Ler página" };
    private readonly TextBox _boxSearch = new()
    {
        PlaceholderText = "Buscar nesta página…", AccessibleName = "Filtrar Pals por espécie ou número da vaga",
        BackColor = CardRaised, ForeColor = TextMain, BorderStyle = BorderStyle.FixedSingle
    };
    private readonly DataGridView _boxTable = new();
    private readonly Label _boxStatus = MakeLabel("", 9, FontStyle.Regular, TextMuted);
    private readonly Label _boxSummary = MakeLabel("", 9, FontStyle.Regular, TextMuted);
    private readonly DesktopTimer _boxKeys = new() { Interval = 50 };
    private (int Pid, ulong World, ulong Player) _boxSession;
    private BoxPage? _boxData;
    private long _boxNoticeUntil;
    private bool _loadingBox;
    private bool _boxKeyHeld = true;
    private int _boxOpenCode, _boxTravelCode;

    private Control BuildPalboxPage()
    {
        var page = new TableLayoutPanel
        {
            Dock = DockStyle.Fill, BackColor = Background, Margin = Padding.Empty, ColumnCount = 1, RowCount = 7,
            AutoScroll = true
        };
        page.ColumnStyles.Add(new(SizeType.Percent, 100));
        foreach (var height in new[] { 88, 58, 52, 36, 50, 0, 30 })
            page.RowStyles.Add(height == 0 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.Absolute, height));
        page.Controls.Add(PageHeading("EQUIPE", "Palbox Manager",
            "Consulte os Pals armazenados. Para trocar a equipe, abra a Palbox original no jogo."), 0, 0);

        static TableLayoutPanel Line(params int[] widths)
        {
            var row = new TableLayoutPanel { Dock = DockStyle.Fill, BackColor = Card, Margin = Padding.Empty,
                Padding = new Padding(9, 3, 9, 3), ColumnCount = widths.Length, RowCount = 1 };
            row.RowStyles.Add(new(SizeType.Percent, 100));
            foreach (int w in widths)
                row.ColumnStyles.Add(w == 0 ? new ColumnStyle(SizeType.Percent, 100) : new ColumnStyle(SizeType.Absolute, w));
            return row;
        }
        static void Put(TableLayoutPanel line, params Control[] controls)
        {
            for (int i = 0; i < controls.Length; i++)
            {
                var c = controls[i];
                if (c is Label l) { l.TextAlign = ContentAlignment.MiddleLeft; l.Dock = DockStyle.Fill; }
                else if (c is PremiumButton) c.Dock = DockStyle.Fill;
                else c.Anchor = AnchorStyles.Left | AnchorStyles.Right;
                c.Margin = new Padding(5, 4, 5, 4);
                line.Controls.Add(c, i, 0);
            }
        }
        foreach (var b in new[] { _boxLoadBases, _boxTravel, _boxRefresh }) StyleSecondaryButton(b);
        StylePrimaryButton(_boxOpen);
        _boxBase.EmptyText = "Palbox automática";
        var destination = Line(0, 120, 139, 110);
        Put(destination, _boxBase, _boxLoadBases, _boxOpen, _boxTravel);
        page.Controls.Add(destination, 0, 1);
        var keys = Line(105, 145, 76, 145, 0);
        Put(keys, MakeLabel("Atalho Palbox", 9, FontStyle.Bold, TextMain), _boxOpenKey,
            MakeLabel("Ir à base", 9, FontStyle.Bold, TextMain), _boxTravelKey,
            MakeLabel("Com o jogo em foco", 8.5f, FontStyle.Regular, TextMuted));
        page.Controls.Add(keys, 0, 2);
        _boxStatus.TextAlign = ContentAlignment.MiddleLeft;
        _boxStatus.Dock = DockStyle.Fill;
        _boxStatus.Text = "Conecte em mundo solo e liste as bases. Requer TrainerPalbox.";
        page.Controls.Add(_boxStatus, 0, 3);
        var filter = Line(0, 176, 150, 120);
        _boxSort.Items.AddRange(["Por vaga", "Maior nível", "Melhores IVs", "Favoritos"]);
        _boxSort.SelectedIndex = 0;
        _boxNumber.Items.Add("Página 1");
        _boxNumber.SelectedIndex = 0;
        Put(filter, _boxSearch, _boxSort, _boxNumber, _boxRefresh);
        page.Controls.Add(filter, 0, 4);
        _boxTable.Dock = DockStyle.Fill;
        _boxTable.Margin = Padding.Empty;
        _boxTable.MinimumSize = new Size(0, 110);
        _boxTable.BackgroundColor = Card;
        _boxTable.ForeColor = TextMain;
        _boxTable.BorderStyle = BorderStyle.None;
        _boxTable.GridColor = DarkAmber.Hover;
        _boxTable.ReadOnly = true;
        _boxTable.AllowUserToAddRows = _boxTable.AllowUserToDeleteRows = _boxTable.AllowUserToResizeRows = false;
        _boxTable.RowHeadersVisible = _boxTable.MultiSelect = _boxTable.EnableHeadersVisualStyles = false;
        _boxTable.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _boxTable.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _boxTable.ColumnHeadersHeight = _boxTable.RowTemplate.Height = 34;
        _boxTable.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _boxTable.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _boxTable.DefaultCellStyle = new DataGridViewCellStyle { BackColor = Card, ForeColor = TextMain,
            SelectionBackColor = AccentSoft, SelectionForeColor = TextMain, Alignment = DataGridViewContentAlignment.MiddleCenter };
        _boxTable.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle { BackColor = CardRaised,
            ForeColor = Accent, SelectionBackColor = CardRaised, Alignment = DataGridViewContentAlignment.MiddleCenter };
        _boxTable.AccessibleName = "Pals armazenados e potenciais individuais";
        foreach (var (title, width) in new[] { ("Vaga", 50), ("Espécie", 180), ("Nv.", 45), ("Estrelas", 68),
            ("HP", 45), ("Corpo", 60), ("Dist.", 50), ("Defesa", 60), ("IV total", 75) })
            _boxTable.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = title, FillWeight = width,
                MinimumWidth = width == 180 ? 113 : width - 4, SortMode = DataGridViewColumnSortMode.NotSortable });
        _boxTable.Columns[1].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
        page.Controls.Add(_boxTable, 0, 5);
        _boxSummary.Dock = DockStyle.Fill;
        _boxSummary.TextAlign = ContentAlignment.MiddleLeft;
        page.Controls.Add(_boxSummary, 0, 6);
        _boxLoadBases.Click += async (_, _) => await RunBoxAsync("bases");
        _boxOpen.Click += async (_, _) => await RunBoxAsync("open");
        _boxTravel.Click += async (_, _) => await RunBoxAsync("travel");
        _boxRefresh.Click += async (_, _) => await RunBoxAsync("page");
        _boxBase.SelectedIndexChanged += (_, _) => RefreshPalboxButtons();
        _boxSort.SelectedIndexChanged += (_, _) => RenderBox();
        _boxSearch.TextChanged += (_, _) => RenderBox();
        _boxNumber.SelectedIndexChanged += (_, _) =>
        {
            if (!_loadingBox && _boxData?.Index != _boxNumber.SelectedIndex) { _boxData = null; RenderBox(); }
        };
        InitializeBoxKeys();
        RenderBox();
        return page;
    }

    partial void SyncStorage();
    private void RenderBox()
    {
        _boxTable.Rows.Clear();
        if (_boxData is not { } data)
        {
            _boxSummary.Text = "Use Ler página para consultar as vagas da Palbox.";
            SyncStorage();
            return;
        }
        var query = _boxSearch.Text.Trim();
        var visible = data.Pals.Where(p => p.Name.Contains(query, StringComparison.OrdinalIgnoreCase) ||
            p.Species.Contains(query, StringComparison.OrdinalIgnoreCase) || p.Slot.ToString() == query);
        visible = _boxSort.SelectedIndex switch
        {
            1 => visible.OrderByDescending(p => p.Level),
            2 => visible.OrderByDescending(p => p.Total),
            3 => visible.Where(p => p.Favorite),
            _ => visible
        };
        foreach (var p in visible)
        {
            int index = _boxTable.Rows.Add(p.Slot, (p.Favorite ? "★ " : "") + p.Name + (p.Locked ? " · bloqueado" : ""),
                p.Level, p.Stars, p.Hp, p.Melee, p.Shot, p.Defense, $"{p.Total}/400");
            _boxTable.Rows[index].Cells[1].ToolTipText = p.Species;
        }
        _boxSummary.Text = $"{_boxTable.Rows.Count} exibidos   ·   {data.Pals.Count + data.Pending}/{data.Size} ocupadas   ·   " +
            $"{data.Pending} sem dados   ·   Página {data.Index + 1} de {data.Pages}";
        SyncStorage();
    }

    private void RefreshPalboxState()
    {
        var now = _session.PalboxSession;
        if (_boxSession != now)
        {
            _boxSession = now;
            _boxData = null;
            _boxBase.Items.Clear();
            _boxNumber.Items.Clear();
            _boxNumber.Items.Add("Página 1");
            _boxNumber.SelectedIndex = 0;
            _boxKeyHeld = true;
            _boxNoticeUntil = 0;
            _boxStatus.Text = now == default ? "Conecte em mundo solo. Requer TrainerPalbox." :
                "A tecla da Palbox abre o armazenamento direto no jogo. Liste as bases para viajar.";
            _boxStatus.ForeColor = TextMuted;
            RenderBox();
        }
        RefreshPalboxButtons();
    }

    private void RefreshPalboxButtons()
    {
        bool ready = !_loadingBox && !_travelBusy && _boxSession != default &&
            !_session.NoClipActive && !_session.NoClipPending && !_session.WildSpawnBusy;
        _boxLoadBases.Enabled = _boxRefresh.Enabled = ready;
        _boxOpen.Enabled = ready;
        _boxTravel.Enabled = ready && _boxBase.SelectedItem is HomeBase;
        _boxBase.Enabled = _boxNumber.Enabled = !_loadingBox;
    }

    private void BoxMessage(string message, bool warning = false)
    {
        _boxStatus.Text = message;
        _boxStatus.ForeColor = warning ? Warning : TextMuted;
        _boxNoticeUntil = Environment.TickCount64 + 6000;
    }

    private async Task RunBoxAsync(string op)
    {
        if (_loadingBox || _travelBusy || _boxSession == default || _session.PalboxSession != _boxSession ||
            NoClipBlocksTravel(_boxStatus)) return;
        var chosen = _boxBase.SelectedItem as HomeBase;
        if (op == "travel" && chosen == null)
        {
            BoxMessage("Selecione uma base na aba Palbox Manager.", true);
            return;
        }
        var index = Math.Max(0, _boxNumber.SelectedIndex);
        _loadingBox = true;
        BeginTravelOperation();
        RefreshPalboxButtons();
        BoxMessage("Aguardando o jogo…");
        try
        {
            var rows = await _session.RequestPalboxAsync(op, op == "page" ? index.ToString() :
                op == "bases" ? "-" : chosen?.Id ?? "-");
            if (IsDisposed || Disposing) return;
            if (op == "bases" && rows[0] == "bases")
            {
                var camps = PalboxProtocol.ReadBases(rows);
                _boxBase.Items.Clear();
                _boxBase.Items.AddRange(camps.ToArray());
                _boxBase.SelectedIndex = camps.Count == 1 ? 0 : camps.FindIndex(b => b.Id == chosen?.Id);
                BoxMessage(camps.Count == 0 ? "Nenhuma base disponível para seu grupo." :
                    $"{camps.Count} base(s) disponíveis. Escolha a base para viagem e acesso à Palbox.");
            }
            else if (op == "page" && rows[0].StartsWith("page ", StringComparison.Ordinal))
            {
                _boxData = PalboxProtocol.ReadPage(rows, index);
                _boxNumber.Items.Clear();
                for (int i = 1; i <= _boxData.Pages; i++) _boxNumber.Items.Add($"Página {i}");
                _boxNumber.SelectedIndex = index;
                RenderBox();
                BoxMessage("Leitura concluída. Atualize a página depois de trocar Pals.");
            }
            else if (op == "open" && rows is ["opened"])
            {
                _boxData = null;
                RenderBox();
                BoxMessage("Palbox aberta no jogo. Use a tela original para trocar os Pals.");
            }
            else if (op == "travel" && rows is ["arrived" or "near"])
                BoxMessage(rows[0] == "near" ? "Você já está perto da base." : "Chegada à base confirmada.");
            else
            {
                if (op == "page") { _boxData = null; RenderBox(); }
                if (op == "bases" || rows[0] == "base") _boxBase.Items.Clear();
                BoxMessage(rows[0] switch
                {
                    "session" => "A sessão mudou. Confira o mundo solo e atualize a lista.",
                    "module" => "Instale o módulo TrainerPalbox e carregue os mods.",
                    "storage" => "A caixa não foi carregada. Abra a Palbox na base e tente novamente.",
                    "ground" => "Desmonte e fique de pé em terreno firme.",
                    "busy" => "Feche os menus do jogo e aguarde o fim da transição.",
                    "base" => "Base indisponível. Atualize a lista de bases.",
                    "menu" => "Menu indisponível. Abra a Palbox na base uma vez e tente novamente.",
                    "unavailable" => "A viagem rápida para essa base não está disponível.",
                    "timeout" => "Sem confirmação. Confira o jogo e o módulo TrainerPalbox antes de repetir.",
                    _ => "O módulo não confirmou a operação. Consulte o log do UE4SS."
                }, true);
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException)
        {
            _boxData = null;
            RenderBox();
            BoxMessage("Não foi possível validar a resposta do TrainerPalbox. Confira o módulo.", true);
        }
        finally
        {
            _loadingBox = false;
            EndTravelOperation();
        }
    }
}
