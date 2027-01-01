using W = System.Windows;
using UI = System.Windows.Controls;
using Element = System.Windows.FrameworkElement;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly (UI.MenuItem Suggest, UI.MenuItem Reset, UI.MenuItem Copy, UI.MenuItem Delete) _attackActions =
        (new() { Header = "Sugerir ataques" }, new() { Header = "Desfazer edição" },
         new() { Header = "Editar cópia" }, new() { Header = "Excluir perfil" });
    private Action? _profileList, _passiveList;

    private void SyncProfiles() => _profileList?.Invoke();
    private void SyncPassives() => _passiveList?.Invoke();

    private Element TeamSelector(ChoiceState selector, CommandState refresh)
    {
        var combo = _amber.Picker(selector, "Pal da equipe");
        combo.Tag = "Nenhum Pal selecionado";
        return Space(_amber.CardBox(Stack(_amber.Text("PAL DA EQUIPE", 11, "Gold", true),
            Space(Pair(combo, _amber.Command(refresh), 154)))), 0, 12);
    }

    private Element Selection(ChoiceState source, TextState placeholder, string name, out Action refresh)
    {
        var list = Name(new UI.ListBox(), name);
        Enabled(source, list);
        var empty = _amber.Live(placeholder, 13);
        empty.HorizontalAlignment = W.HorizontalAlignment.Center;
        var area = new UI.Grid { MinHeight = 142 };
        area.Children.Add(list);
        area.Children.Add(empty);
        bool busy = false;
        object[] values = [];
        void Sync()
        {
            if (busy) return;
            busy = true;
            try
            {
                if (!values.SequenceEqual(source.Items.Cast<object>()))
                {
                    values = source.Items.Cast<object>().ToArray();
                    list.ItemsSource = values.Select(item => item is ActiveSkillProfile profile
                        ? profile.Name + Environment.NewLine + string.Join(" · ", profile.Skills.Select(AttackName))
                        : item.ToString()).ToArray();
                }
                list.SelectedIndex = source.SelectedIndex;
                empty.Visibility = values.Length == 0 ? W.Visibility.Visible : W.Visibility.Collapsed;
            }
            finally { busy = false; }
        }
        list.SelectionChanged += (_, _) =>
        {
            int i = list.SelectedIndex;
            if (!busy && i >= 0 && i < source.Items.Count && Equals(values[i], source.Items[i])) source.SelectedIndex = i;
        };
        source.SelectedIndexChanged += (_, _) => Sync();
        source.OptionsChanged += (_, _) => Sync();
        list.IsVisibleChanged += (_, _) => Sync();
        placeholder.TextChanged += (_, _) => Sync();
        refresh = Sync;
        Sync();
        return area;
    }

    private Element PassiveView()
    {
        var current = Selection(_currentPassives, _emptyPassives, "Passivas atuais", out _passiveList);
        var replace = _amber.Picker(_availablePassives, "Buscar pelo nome");
        replace.Tag = _emptyCatalog.Text;
        var left = _amber.CardBox(Frame(_amber.Text("Passivas atuais", 17, "Ink", true),
            Space(current), Space(_amber.Live(_passiveCount))));
        var right = _amber.CardBox(Frame(Stack(_amber.Text("Substituir passiva", 17, "Ink", true),
            Space(_amber.Text("Buscar pelo nome", 12, "Muted")), Space(replace, 4)),
            Space(_amber.Live(_replacementEffect)), Space(_amber.Command(_replacePassive, true))));
        return ScrollArea(Stack(_amber.Heading("EQUIPE", "Passivas dos Pals",
            "Selecione uma passiva equipada e confira o efeito da substituta."),
            TeamSelector(_passivePal, _refreshPassivePals), Pair(left, right), Space(_amber.Live(_passiveStatus))));
    }

    private Element Options(string name, params (UI.MenuItem Item, CommandState State)[] actions)
    {
        var menu = new UI.ContextMenu { Style = _amber.Style(typeof(UI.ContextMenu)) };
        foreach (var (option, state) in actions)
        {
            option.Style = _amber.Style(typeof(UI.MenuItem));
            Enabled(state, option);
            menu.Items.Add(option);
        }
        var more = Name(_amber.ActionButton("•••", () => menu.IsOpen = true), name);
        more.Padding = new(0);
        more.ContextMenu = menu;
        menu.PlacementTarget = more;
        menu.Placement = UI.Primitives.PlacementMode.Bottom;
        return more;
    }

    private Element AttackView()
    {
        var actions = _attackActions;
        actions.Suggest.ToolTip = new UI.ToolTip { Style = _amber.Style(typeof(UI.ToolTip)),
            Content = "Troca na edição os golpes exclusivos de outra espécie por ataques comuns." };
        var edit = Options("Opções dos ataques", (actions.Suggest, _suggestAttacks), (actions.Reset, _resetAttacks));
        var saved = Options("Opções do perfil", (actions.Copy, _editProfile), (actions.Delete, _deleteActiveSkillProfile));
        var slots = Stack();
        for (int i = 0; i < _activeSkillSlots.Length; i++)
        {
            var field = _amber.Picker(_activeSkillSlots[i]);
            var detail = _amber.Live(_equipped[i]);
            detail.MinHeight = 17;
            slots.Children.Add(Space(Row((_amber.Text($"0{i+1}", 14, "Gold", true), 24),
                (Stack(field, detail), 0)), 8));
        }
        var apply = _amber.Command(_applySelectedActiveSkills, true);
        apply.ToolTip = new UI.ToolTip { Style = _amber.Style(typeof(UI.ToolTip)),
            Content = "Aplica a edição e solicita a atualização automática. Reaplicar repete a solicitação." };
        var current = _amber.CardBox(Frame(Pair(_amber.Text("Ataques", 17, "Ink", true), edit, 36), slots,
            Stack(Space(_amber.Live(_draftHint)), Space(apply))));
        var available = Selection(_activeSkillProfiles, _emptyActiveProfiles, "Perfis salvos deste Pal", out _profileList);
        available.MaxHeight = 217;
        var profiles = _amber.CardBox(Frame(Pair(_amber.Live(_profileHeading, 17, true), saved, 36),
            Space(available), Space(_amber.Command(_applyActiveSkillProfile))));
        return ScrollArea(Stack(_amber.Heading("EQUIPE", "Perfis de ataques", "Escolha os ataques do seu Pal."),
            TeamSelector(_activeSkillPalSelector, _refreshActiveSkillPals), Pair(current, profiles),
            Space(_amber.CardBox(Pair(_amber.Edit(_activeSkillProfileName), _amber.Command(_saveActiveSkillProfile), 154)), 12),
            Space(_amber.Live(_activeSkillStatus, 13))));
    }
}
