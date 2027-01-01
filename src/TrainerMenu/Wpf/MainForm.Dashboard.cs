using W = System.Windows;
using UI = System.Windows.Controls;
using Element = System.Windows.FrameworkElement;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly InputState _filterSource = new() { AccessibleName = "Buscar recurso", PlaceholderText = "Buscar recurso…" };
    private (TextState Time, TextState Period, TextState Status) _clockLabels;
    private (CommandState Clear, CommandState Favorite, CommandState Random, CommandState Edit, CommandState Library,
        TextState Species, TextState Detail, TextState Summary, TextState Status) _generator;

    private void CaptureGenerator(CommandState clear, CommandState favorite, CommandState random, CommandState edit, CommandState library,
        TextState species, TextState detail, TextState summary, TextState status) =>
        _generator = (clear, favorite, random, edit, library, species, detail, summary, status);

    private Element Dashboard()
    {
        var heading = _amber.Heading("SESSÃO", "Visão geral", "Ajuste os recursos do personagem, da equipe e do mundo.");
        var status = _amber.Live(_statusPill, 11, true);
        var dot = new System.Windows.Shapes.Ellipse { Width = 7, Height = 7 };
        dot.SetBinding(System.Windows.Shapes.Shape.FillProperty, new System.Windows.Data.Binding("Foreground") { Source = status });
        var pill = _amber.CardBox(Row((dot, 8), (status, 0)), 11);
        pill.VerticalAlignment = W.VerticalAlignment.Center;
        var search = _amber.Edit(_filterSource);
        var clear = Name(_amber.ActionButton("×", () => { search.Clear(); search.Focus(); }), "Limpar busca");
        clear.Padding = new(0);
        var bar = Space(Pair(search, clear, 34), 0, 12);
        var headingArea = Stack(Pair(heading, pill, 145), bar);

        (string Title, string Hint, FieldState[] Fields)[] cards =
        [
            ("Personagem", "Proteção, energia e movimento", [_staminaSwitch, _invulnerabilitySwitch, _hungerSwitch, _speedSwitch, _jumpSwitch, _noWeightLimitSwitch, _recoverPlayerNeedsButton, _speedInput, _jumpInput, _playerNeedsStatus]),
            ("Construção e fabricação", "Ajustes rápidos para sua base", [_buildMaterialsSwitch, _instantBuildSwitch, _freeCraftSwitch, _instantCraftSwitch, _ignoreBuildOverlapSwitch]),
            ("Mundo", "Exploração e baús do mundo aberto", [_revealMapSwitch, _locateChestsSwitch, _ignoreChestKeysSwitch, _locateResourcesSwitch, _resourceEspFilter, _palEspSwitch, _luckyPalEspSwitch, _alphaPalEspSwitch, _mapStatus]),
            ("Horário do mundo", "Ajuste ou pause o ciclo de dia e noite.", [_dayButton, _nightButton, _freezeTime, _resumeTime, _applyHour, _readClock, _hourPicker, _clockLabels.Status]),
            ("Equipe", "Cuidados e aptidões dos seus Pals", [_palCareSwitch, _captureSwitch, _reviveDownedPalsButton, _palReviveStatus, new TextState { Text = "Abrir editor de aptidões" }]),
            ("Progressão", "Pontos de tecnologia do personagem local", [_technologyPointsInput, _ancientTechnologyPointsInput, _readTechnologyPointsButton, _applyTechnologyPointsButton, _technologyPointsStatus]),
            ("Gerador de Pals", "Mundo solo · A 5 m de você", [_wildSpecies, _wildElement, _wildCategory, _wildSearch, _wildLevel, _wildGenerate, _generator.Edit, _generator.Library, _generator.Favorite, _generator.Random, _generator.Detail, _generator.Status, _generator.Summary])
        ];
        Element Category(int index, string icon, Element body) => FeatureCard(cards[index].Title, cards[index].Hint, icon, body);
        var views = new Element[]
        {
            Category(0, "\uE77B", CharacterView()),
            Category(1, "\uE90F", Stack(_amber.Switch(_buildMaterialsSwitch), _amber.Switch(_instantBuildSwitch),
                _amber.Switch(_freeCraftSwitch), _amber.Switch(_instantCraftSwitch), _amber.Switch(_ignoreBuildOverlapSwitch))),
            Category(2, "\uE774", WorldView()),
            Category(3, "\uE823", ClockView()),
            Category(4, "\uE716", TeamView()),
            Category(5, "\uE9D9", TechnologyView()),
            Category(6, "\uE8B1", GeneratorView()),
            FeatureCard("NoClip", "Movimento livre · Segure Shift para acelerar", "\uE709", NoClipView())
        };
        var empty = _amber.Text("Nenhum recurso encontrado", 14, "Muted");
        var left = Stack();
        var right = Stack();
        var columns = Pair(left, right);
        var scroll = ScrollArea(Stack(empty, columns));
        int previous = -1;
        void Arrange()
        {
            bool split = scroll.ActualWidth >= 700;
            const int flight = 1 << 7;
            const int all = (flight << 1) - 1;
            var term = SearchTerm(search.Text);
            int mask = 0;
            bool Matches(string? value) => System.Globalization.CultureInfo.CurrentCulture.CompareInfo.IndexOf(
                value ?? "", term, System.Globalization.CompareOptions.IgnoreCase |
                System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;
            for (int i = 0; i < cards.Length; i++)
                if (Matches(cards[i].Title) || Matches(cards[i].Hint) || cards[i].Fields.Any(f =>
                    Matches(f.Text) || Matches(f.AccessibleName) || Matches(f.AccessibleDescription) ||
                    f is InputState input && Matches(input.PlaceholderText))) mask |= 1 << i;
            if (Matches("NoClip No Clip Voo sem colisão Mundo solo Movimento livre Segure Shift para acelerar Turbo PgUp PgDn WASD Voltar à origem") ||
                Matches(_noClipHint.Text) || Matches(_noClipTurboInfo.Text) ||
                Matches(_noClipToggle.Text) || Matches(_noClipReturn.AccessibleName) || Matches(_noClipToggle.AccessibleName))
                mask |= flight;
            // Outras dicas também mencionam NoClip como pré-requisito.
            if (term.Replace(" ", "").Equals("noclip", StringComparison.OrdinalIgnoreCase)) mask = flight;
            int state = mask * 2 + (split ? 1 : 0);
            if (previous == state) return;
            previous = state;
            left.Children.Clear();
            right.Children.Clear();
            columns.ColumnDefinitions[1].Width = new(split ? 12 : 0);
            columns.ColumnDefinitions[2].Width = new(split ? 1 : 0, W.GridUnitType.Star);
            int position = 0;
            foreach (int i in new[] { 0, 1, 7, 2, 3, 4, 5, 6 })
            {
                if ((mask & (1 << i)) == 0) continue;
                bool onRight = split && (mask == all ? i is 1 or 3 or 5 or 6 : position % 2 == 1);
                (onRight ? right : left).Children.Add(views[i]);
                position++;
            }
            empty.Visibility = mask == 0 ? W.Visibility.Visible : W.Visibility.Collapsed;
        }
        void Filter()
        {
            _amber.Highlight(SearchTerm(search.Text));
            clear.Visibility = search.Text.Length > 0 ? W.Visibility.Visible : W.Visibility.Collapsed;
            bar.ColumnDefinitions[1].Width = new(search.Text.Length > 0 ? 8 : 0);
            bar.ColumnDefinitions[2].Width = new(search.Text.Length > 0 ? 34 : 0);
            Arrange();
            scroll.ScrollToTop();
        }
        search.TextChanged += (_, _) => Filter();
        scroll.IsVisibleChanged += (_, _) => Arrange();
        scroll.Loaded += (_, _) => Arrange();
        scroll.SizeChanged += (_, _) => Arrange();
        Filter();
        return Frame(headingArea, scroll);
    }


    private Element FeatureCard(string name, string description, string icon, Element body)
    {
        var badge = _amber.CardBox(Glyph(icon, 18), 0, "Tint");
        badge.Height = 38;
        var title = Stack(_amber.Text(name, 16, "Ink", true), _amber.Text(description, 12, "Muted"));
        var head = Row((badge, 38), (title, 0));
        return Space(_amber.CardBox(Stack(head, Rule(), body)), 0, 12);
    }

    private Element Rule() => Space(new UI.Border { Height = 1, Background = _amber.Paint("Hover") }, 11, 7);

    private Element CharacterView()
    {
        Element Field(string name, NumberState input) =>
            Stack(_amber.Text(name, 12, "Muted", true), Space(_amber.Number(input), 5));
        return Stack(_amber.Switch(_staminaSwitch), _amber.Switch(_invulnerabilitySwitch),
            _amber.Switch(_hungerSwitch), _amber.Switch(_speedSwitch), _amber.Switch(_jumpSwitch),
            _amber.Switch(_noWeightLimitSwitch), Space(_amber.Command(_recoverPlayerNeedsButton)),
            Space(_amber.Live(_playerNeedsStatus), 5),
            Space(Pair(Field("Velocidade (×)", _speedInput), Field("Altura do pulo (×)", _jumpInput)), 12));
    }

    private Element NoClipView()
    {
        return Stack(Pair(Stack(_amber.Text("Turbo · Shift (×)", 13, "Ink", true), _amber.Live(_noClipTurboInfo)),
                _amber.Number(_noClipTurbo)),
            Space(Pair(_amber.Command(_noClipToggle, true), _amber.Command(_noClipReturn)), 10),
            Space(_amber.Text("WASD · PgUp sobe · PgDn desce", 12, "Muted")), _amber.Live(_noClipHint));
    }

    private Element WorldView() => Stack(_amber.Switch(_revealMapSwitch), _amber.Switch(_locateChestsSwitch),
        _amber.Switch(_ignoreChestKeysSwitch), _amber.Switch(_locateResourcesSwitch),
        Space(Row((_amber.Text("RECURSO", 11, "Muted", true), 65), (_amber.Picker(_resourceEspFilter, "Recurso"), 0)), 6, 6),
        _amber.Switch(_palEspSwitch), _amber.Switch(_luckyPalEspSwitch), _amber.Switch(_alphaPalEspSwitch), _amber.Live(_mapStatus));

    private Element ClockView() => Stack(
        Row((_amber.Live(_clockLabels.Time, 28, true), 108), (_amber.Live(_clockLabels.Period, 14), 0)),
        Space(Pair(_amber.Command(_dayButton), _amber.Command(_nightButton))),
        Space(Pair(_amber.Picker(_hourPicker), _amber.Command(_applyHour))),
        Space(Pair(_amber.Command(_freezeTime, true), _amber.Command(_resumeTime))),
        Space(Pair(_amber.Live(_clockLabels.Status), _amber.Command(_readClock), 105)));

    private Element TeamView() => Stack(_amber.Switch(_palCareSwitch), _amber.Switch(_captureSwitch),
        _amber.Live(_captureStatus), Rule(), _amber.Command(_reviveDownedPalsButton, true),
        _amber.Live(_palReviveStatus), Space(_amber.ActionButton("Abrir editor de aptidões", () => ShowPage(1))));

    private Element TechnologyView()
    {
        Element Points(string name, TextState current, NumberState value) =>
            Pair(Stack(_amber.Text(name, 11, "Muted", true), _amber.Live(current)), _amber.Number(value), 132);
        return Stack(Points("PONTOS DE TECNOLOGIA", _technologyPointsCurrent, _technologyPointsInput),
            Space(Points("PONTOS DE TECNOLOGIA ANTIGA", _ancientTechnologyPointsCurrent, _ancientTechnologyPointsInput), 14),
            Space(_amber.Live(_technologyPointsStatus), 12),
            Space(Pair(_amber.Command(_readTechnologyPointsButton), _amber.Command(_applyTechnologyPointsButton, true)), 12));
    }

    private Element GeneratorView()
    {
        var g = _generator;
        var search = _amber.Edit(_wildSearch);
        var clear = _amber.Command(g.Clear, icon: "×");
        clear.Click += (_, _) => search.Focus();
        var favorite = _amber.Command(g.Favorite, icon: "☆");
        favorite.Padding = clear.Padding = new(0);
        favorite.FontSize = clear.FontSize = 18;
        var species = _amber.Picker(_wildSpecies);
        void Favorite()
        {
            var saved = _wildSpecies.SelectedItem is WildSpecies pal && _wildLibrary.Favorites.Contains(pal.Id);
            favorite.Content = saved ? "★" : "☆";
            favorite.Foreground = _amber.Paint(saved ? "Gold" : "Muted");
        }
        favorite.Click += (_, _) => Favorite();
        _wildSpecies.SelectedIndexChanged += (_, _) => Favorite();
        g.Species.TextChanged += (_, _) => Favorite();
        Favorite();
        return Stack(_amber.Text("Nome, elemento ou nº da Paldeck", 12, "Muted", true),
            Space(Pair(search, clear, 34), 4), Space(Pair(_amber.Picker(_wildCategory), _amber.Picker(_wildElement))),
            Space(_amber.Live(g.Species, 12, true)), Space(Pair(species, favorite, 34), 4),
            Space(_amber.Live(g.Detail), 4), Space(_amber.Text("Nível", 12, "Muted", true)),
            Space(Pair(_amber.Number(_wildLevel), _amber.Command(g.Random)), 4),
            Space(Pair(_amber.Command(g.Edit), _amber.Command(g.Library))), Space(_amber.Live(g.Summary, 12, true)),
            Space(_amber.Command(_wildGenerate, true)), Space(_amber.Live(g.Status)));
    }
}
