using W = System.Windows;
using UI = System.Windows.Controls;
using Element = System.Windows.FrameworkElement;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private Element RatesView()
    {
        Element Rate(FeatureState toggle, NumberState number, ToggleState maximum)
        {
            var check = Name(new UI.CheckBox { Content = maximum.Text, IsChecked = maximum.Checked }, maximum.AccessibleName);
            Enabled(maximum, check);
            maximum.CheckedChanged += (_, _) => check.IsChecked = maximum.Checked;
            check.Click += (_, _) => maximum.Checked = check.IsChecked == true;
            return Space(_amber.CardBox(Stack(_amber.Switch(toggle, searchable: false), Space(Row(
                (_amber.Number(number), 190), (_amber.Text("× EXP", 12, "Muted", true), 62), (check, 190))))), 0, 12);
        }
        return ScrollArea(Stack(_amber.Heading("PROGRESSÃO", "Multiplicador de EXP",
                "A taxa individual substitui a taxa geral para o personagem ou a equipe."),
            Space(_amber.Live(_experienceSummary, 13, true), 0, 12),
            Rate(_experienceMultiplierSwitch, _experienceMultiplierInput, _maximumExperience),
            Rate(_playerExperienceSwitch, _playerExperienceInput, _maximumPlayerExperience),
            Rate(_partyExperienceSwitch, _partyExperienceInput, _maximumPartyExperience),
            _amber.Live(_experienceMultiplierStatus)));
    }

    private Element TreeView()
    {
        var source = _fastTravelSelector;
        var list = Name(new UI.ListBox(), source.AccessibleName);
        var empty = _amber.Live(_treeEmpty, 14);
        empty.HorizontalAlignment = W.HorizontalAlignment.Center;
        bool syncing = false;
        void Sync(object? sender, EventArgs args)
        {
            if (syncing) return;
            syncing = true;
            try
            {
                if (!list.Items.Cast<object>().SequenceEqual(source.Items.Cast<object>()))
                    list.ItemsSource = source.Items.Cast<object>().ToArray();
                list.SelectedIndex = source.SelectedIndex;
                empty.Visibility = source.Items.Count == 0 ? W.Visibility.Visible : W.Visibility.Collapsed;
            }
            finally { syncing = false; }
        }
        source.SelectedIndexChanged += Sync;
        source.OptionsChanged += Sync;
        list.IsVisibleChanged += (_, _) => Sync(null, EventArgs.Empty);
        _treeTitle.TextChanged += Sync;
        _treeEmpty.TextChanged += Sync;
        list.Loaded += (_, _) => Sync(null, EventArgs.Empty);
        Enabled(source, list);
        list.SelectionChanged += (_, _) =>
        {
            if (!syncing && list.SelectedItem is WorldTreeStop stop && source.Items.Contains(stop))
                source.SelectedItem = stop;
        };
        var area = new UI.Grid();
        area.Children.Add(list);
        area.Children.Add(empty);
        var actions = Stack(_amber.Command(_refreshFastTravelButton), Space(_amber.Command(_travelButton, true)));
        return Frame(_amber.Heading("EXPLORAÇÃO", "Árvore do Mundo",
            "Abra o mapa do jogo (M) e clique em Atualizar. Selecione um destino para viajar."),
            _amber.CardBox(Frame(Space(_amber.Live(_treeTitle, 16, true), 0, 12),
                Pair(area, actions, 154), Space(_amber.Live(_fastTravelStatus)))));
    }

    private Element SkillsView(bool attributes)
    {
        var picker = attributes ? _attributePalSelector : _palSelector;
        var refresh = attributes ? _refreshAttributePalsButton : _refreshPalsButton;
        var apply = attributes ? _applyPalAttributesButton : _applyWorkButton;
        var title = attributes ? _amber.Heading("EQUIPE", "Atributos dos Pals",
                "Compare os valores atuais com os novos antes de aplicar as alterações.")
            : _amber.Heading("EQUIPE", "Aptidões de trabalho", "Escolha um Pal e ajuste o nível de cada tarefa.");
        var team = Stack(_amber.Text("PAL DA EQUIPE", 11, "Gold", true),
            Space(Pair(_amber.Picker(picker, "Pal da equipe"), _amber.Command(refresh), 140)));
        if (!attributes) team.Children.Add(Space(_amber.Live(_workEditorStatus)));
        var header = Stack(title, Space(_amber.CardBox(team), 0, 12));
        var rows = Stack();
        int width = attributes ? 220 : 126;
        UI.Grid Line(Element label, Element current, Element input) => Row((label, 0), (current, 150), (input, width));
        void Add(string label, TextState current, NumberState input, string? hint = null)
        {
            var name = Stack(_amber.Text(label, 13, "Ink", true));
            if (hint != null) name.Children.Add(_amber.Text(hint, 11, "Muted"));
            name.VerticalAlignment = W.VerticalAlignment.Center;
            rows.Children.Add(Space(Line(name, _amber.Live(current, 13), _amber.Number(input)), 6, 6));
        }
        if (attributes)
        {
            Add("Nível", _palLevelCurrent, _palLevelInput, $"1–{PalAttributeEditor.MaximumPalLevel}");
            Add("Experiência", _palExperienceCurrent, _palExperienceInput, "EXP acumulada");
            Add("Potencial de HP", _palHpTalentCurrent, _palHpTalentInput, "0–100");
            Add("Potencial de ataque corpo a corpo", _palMeleeTalentCurrent, _palMeleeTalentInput, "0–100");
            Add("Potencial de ataque à distância", _palShotTalentCurrent, _palShotTalentInput, "0–100");
            Add("Potencial de defesa", _palDefenseTalentCurrent, _palDefenseTalentInput, "0–100");
            Add("Estrelas do condensador", _palStarsCurrent, _palStarsInput, $"0–{PalAttributeEditor.MaximumStars} estrelas");
        }
        else
        {
            for (var i = 0; i < _workLevelInputs.Count; i++)
                Add(WorkSuitabilityCatalog.Items[i].Name, _workCurrentLabels[i], _workLevelInputs[i]);
        }
        var columns = Line(_amber.Text(attributes ? "ATRIBUTO" : "TAREFA", 11, "Muted", true),
            _amber.Text(attributes ? "ATUAL" : "NÍVEL ATUAL", 11, "Muted", true),
            _amber.Text(attributes ? "NOVO VALOR" : "NOVO NÍVEL", 11, "Muted", true));
        var info = attributes ? _amber.Live(_palAttributesStatus) :
            _amber.Text("A lista mostra apenas membros do grupo ativo.", 12, "Muted");
        return Frame(header, _amber.CardBox(Frame(Stack(columns, Rule()), ScrollArea(rows))),
            Space(Pair(info, _amber.Command(apply, true), 178), 12));
    }
}
