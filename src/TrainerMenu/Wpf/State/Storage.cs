namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly ChoiceState _boxBase = WildFilter("Base de destino");
    private readonly ChoiceState _boxOpenKey = WildFilter("Tecla para abrir a Palbox no jogo");
    private readonly ChoiceState _boxTravelKey = WildFilter("Tecla para viajar à base");
    private readonly ChoiceState _boxSort = WildFilter("Ordenar Pals");
    private readonly ChoiceState _boxNumber = WildFilter("Página da Palbox");
    private readonly CommandState _boxLoadBases = new() { Text = "Listar bases" };
    private readonly CommandState _boxOpen = new() { Text = "Abrir no jogo" };
    private readonly CommandState _boxTravel = new() { Text = "Ir à base" };
    private readonly CommandState _boxRefresh = new() { Text = "Ler página" };
    private readonly InputState _boxSearch = new()
    {
        PlaceholderText = "Buscar nesta página…", AccessibleName = "Filtrar Pals por espécie ou número da vaga",
        BackColor = CardRaised, ForeColor = TextMain,
    };
    private readonly TextState _boxStatus = new();
    private readonly TextState _boxSummary = new();
    private readonly DesktopTimer _boxKeys = new() { Interval = 50 };
    private (int Pid, ulong World, ulong Player) _boxSession;
    private BoxPage? _boxData;
    private long _boxNoticeUntil;
    private bool _loadingBox;
    private bool _boxKeyHeld = true;
    private int _boxOpenCode, _boxTravelCode;

    private sealed record StorageRow(string Species, object[] Values);
    private static readonly (string Name, int Width)[] StorageColumns = [("Vaga", 50), ("Espécie", 180),
        ("Nv.", 45), ("Estrelas", 68), ("HP", 45), ("Corpo", 60), ("Dist.", 50), ("Defesa", 60), ("IV total", 75)];
    private readonly List<StorageRow> _storageRows = [];
    private void InitializeStorage()
    {
        _boxBase.EmptyText = "Palbox automática";
        _boxStatus.Text = "Conecte em mundo solo e liste as bases. Requer TrainerPalbox.";
        _boxSort.Items.AddRange(["Por vaga", "Maior nível", "Melhores IVs", "Favoritos"]);
        _boxSort.SelectedIndex = 0;
        _boxNumber.Items.Add("Página 1");
        _boxNumber.SelectedIndex = 0;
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
    }
    private void RenderBox()
    {
        _storageRows.Clear();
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
            _storageRows.Add(new(p.Species, [p.Slot, (p.Favorite ? "★ " : "") + p.Name + (p.Locked ? " · bloqueado" : ""),
                p.Level, p.Stars, p.Hp, p.Melee, p.Shot, p.Defense, $"{p.Total}/400"]));
        }
        _boxSummary.Text = $"{_storageRows.Count} exibidos   ·   {data.Pals.Count + data.Pending}/{data.Size} ocupadas   ·   " +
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
            if (IsDisposed) return;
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
