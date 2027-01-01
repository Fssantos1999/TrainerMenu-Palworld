using System.Globalization;
using W = System.Windows;
using UI = System.Windows.Controls;
using Element = System.Windows.FrameworkElement;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private static Element ModuleView(AmberView ui, W.Window window, TextState path, CommandState select, CommandState open,
        string[] titles, List<TextState> states, ToggleState auto, TextState note, CommandState close, CommandState check, CommandState apply,
        Action saveAuto)
    {
        var heading = Stack(ui.Text("Módulos do PalTrainer", 22, "Ink", true),
            Space(Row((ui.Live(path), 0), (ui.Command(select), 130), (ui.Command(open), 115)), 12),
            Space(ui.Text("COMPONENTES     /     STEAM 27405241", 11, "Gold", true), 16, 8));
        var components = Stack();
        for (int i = 0; i < titles.Length; i++)
            components.Children.Add(Space(Pair(ui.Text(titles[i], 13, "Ink", true), ui.Live(states[i], 13)), 8, 8));
        var automatic = Name(new UI.CheckBox { Content = new UI.TextBlock { Text = auto.Text, TextWrapping = W.TextWrapping.Wrap },
            IsChecked = auto.Checked }, auto.Text);
        Enabled(auto, automatic);
        auto.CheckedChanged += (_, _) => automatic.IsChecked = auto.Checked;
        automatic.Click += (_, _) => { auto.Checked = automatic.IsChecked == true; saveAuto(); };
        var done = ui.ActionButton(close.Text, window.Close);
        Enabled(close, done);
        var buttons = Row((done, 104), (Stack(), 0), (ui.Command(check), 106), (ui.Command(apply, true), 174));
        return Frame(heading, ScrollArea(Stack(ui.CardBox(components), Space(automatic), Space(ui.Live(note, 13)))),
            Space(buttons, 14));
    }

    private static Element PresetsView(AmberView ui, W.Window window, ChoiceState source, ChoiceState entries,
        TextState info, CommandState remove, CommandState use)
    {
        var list = ui.Picker(entries);
        var load = ui.Command(use, true);
        load.Click += (_, _) => { if (entries.SelectedItem is WildPreset) window.DialogResult = true; };
        var delete = ui.Command(remove);
        var head = Stack(ui.Text("Biblioteca", 21, "Ink", true), Space(ui.Picker(source), 14),
            Space(list, 10));
        return Frame(head, Space(ScrollArea(ui.CardBox(ui.Live(info, 14))), 12),
            Space(Row((delete, 108), (Stack(), 0), (load, 170)), 12));
    }

    private Element EncounterView(AmberView ui, W.Window window, TrainerDialog model, WildSpecies pal, int level,
        ChoiceState gender, ChoiceState kind, ChoiceState stars, ChoiceState amount, CommandState max, ChoiceState[] iv,
        ChoiceState[] passives, ChoiceState[] skills, InputState name, TextState hint, CommandState reset, CommandState cancel, CommandState apply)
    {
        Element Title(string icon, string text) => Row((Glyph(icon, 16), 20), (ui.Text(text, 14, "Gold", true), 0));
        Element Field(string text, Element input) => Stack(ui.Text(text, 12, "Muted"), Space(input, 4));
        var first = ui.Picker(gender);
        var identity = Row((Glyph("\uE8B1", 25), 35), (Stack(ui.Text(pal.Name, 22, "Ink", true),
            ui.Text($"#{pal.Number}   •   Nv. {level}   •   {pal.Elements}", 12, "Muted")), 0));
        var attributes = Row((Field("Sexo", first), 0), (Field("Tipo de encontro", ui.Picker(kind)), 0),
            (Field("Estrelas", ui.Picker(stars)), 0));
        var location = ui.CardBox(Row((Glyph("\uE707", 14), 18), (ui.Text("5 m à sua frente"), 0)), 6, "Rail");
        location.Height = 34;
        var encounter = ui.CardBox(Stack(Title("\uE9E9", "Atributos do encontro"), Space(attributes),
            Space(Title("\uE707", "Quantidade e destino"), 14),
            Space(Pair(Field("Quantidade", ui.Picker(amount)), Field("Local de geração", location)))));
        var potentials = ui.CardBox(Stack(Pair(Title("\uE9D9", "Potenciais (IVs)"), ui.Command(max), 136),
            Space(Pair(Field("HP", ui.Picker(iv[0])), Field("Ataque corpo a corpo", ui.Picker(iv[1])))),
            Space(Pair(Field("Ataque à distância", ui.Picker(iv[2])), Field("Defesa", ui.Picker(iv[3]))))));
        var abilities = Stack(Pair(Title("\uEA18", "Passivas"), Title("\uE945", "Ataques equipados")));
        for (int i = 0; i < passives.Length; i++)
            abilities.Children.Add(Space(Pair(Field($"Passiva {i+1}", ui.Picker(passives[i])),
                i < skills.Length ? Field($"Ataque {i+1}", ui.Picker(skills[i])) :
                    ui.Text("Lista vazia preserva a do jogo.", 12, "Muted"))));
        var template = ui.CardBox(Stack(Title("\uE734", "Modelo opcional"), Space(ui.Edit(name))));
        var fields = Stack(identity, Space(encounter, 14), Space(potentials, 12), Space(ui.CardBox(abilities), 12), Space(template, 12));
        var accept = ui.Command(apply, true);
        accept.Click += (_, _) => { if (model.DialogResult == System.Windows.MessageBoxResult.OK) window.DialogResult = true; };
        var cancelView = ui.ActionButton(cancel.Text, () => window.DialogResult = false);
        var actions = Row((Stack(), 0), (ui.Command(reset), 146), (cancelView, 106), (accept, 166));
        var footer = Stack(Space(ui.Live(hint, 13), 10), Space(actions));
        window.Loaded += (_, _) => first.Focus();
        return Frame(Stack(), ScrollArea(fields), footer);
    }

    private static Element KitView(AmberView ui, W.Window window, ChoiceState kits, InputState name,
        ChoiceState choice, QuantityState quantity, ChoiceState lines, CommandState include, CommandState remove,
        CommandState delete, TextState feedback, CommandState save, CommandState apply)
    {
        var list = Name(new UI.ListBox(), "Itens do kit");
        var items = Name(new UI.ComboBox { IsTextSearchEnabled = true, Tag = "Selecione um item",
            ItemsSource = choice.Items.Cast<object>().Select(choice.GetItemText).ToArray(),
            SelectedIndex = choice.SelectedIndex }, "Item do catálogo");
        items.SelectionChanged += (_, _) => choice.SelectedIndex = items.SelectedIndex;
        choice.SelectedIndexChanged += (_, _) => items.SelectedIndex = choice.SelectedIndex;
        var amount = Name(new UI.TextBox { Text = quantity.Value.ToString("0"), MaxLength = 4,
            TextAlignment = W.TextAlignment.Center, Padding = new(2) }, "Quantidade do kit");
        void Adjust(int step)
        {
            if (!int.TryParse(amount.Text, NumberStyles.None, CultureInfo.InvariantCulture, out int n))
                n = (int)quantity.Value;
            quantity.Value = Math.Clamp(n + step, quantity.Minimum, quantity.Maximum);
            amount.Text = quantity.Value.ToString("0");
        }
        amount.LostKeyboardFocus += (_, _) => Adjust(0);
        amount.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is not (System.Windows.Input.Key.Enter or System.Windows.Input.Key.Up or System.Windows.Input.Key.Down)) return;
            Adjust(e.Key == System.Windows.Input.Key.Enter ? 0 : e.Key == System.Windows.Input.Key.Up ? 1 : -1);
            amount.SelectAll();
            e.Handled = true;
        };
        quantity.ValueChanged += (_, _) => amount.Text = quantity.Value.ToString("0");
        var less = Name(ui.ActionButton("−", () => Adjust(-1)), "Diminuir quantidade");
        var more = Name(ui.ActionButton("+", () => Adjust(1)), "Aumentar quantidade");
        less.Padding = more.Padding = new(0);
        var stepper = Row((less, 24), (amount, 0), (more, 24));
        stepper.ColumnDefinitions[1].Width = stepper.ColumnDefinitions[3].Width = new(2);
        void Sync()
        {
            list.ItemsSource = lines.Items.Cast<string>().ToArray();
            items.SelectedIndex = choice.SelectedIndex;
        }
        list.SelectionChanged += (_, _) => { if (list.SelectedIndex >= 0) lines.SelectedIndex = list.SelectedIndex; };
        UI.Button Command(CommandState button, bool primary = false)
        {
            var control = ui.Command(button, primary);
            control.Click += (_, _) => Sync();
            return control;
        }
        var first = ui.Picker(kits, committed: Sync);
        var head = Stack(ui.Text("Kits do inventário", 21, "Ink", true),
            Space(Row((first, 198), (Name(ui.Edit(name), "Nome do kit"), 0)), 14),
            Space(Row((items, 0), (stepper, 110), (Command(include), 144)), 10, 12));
        var foot = Stack(Space(Row((Command(remove), 140), (Stack(), 0), (Command(delete), 148))),
            Space(ui.Live(feedback, 13)), Space(Row((Command(save), 142), (Stack(), 0), (Command(apply, true), 215)), 14));
        window.MinWidth = Math.Min(window.Width, 580);
        Sync();
        return Frame(head, list, foot);
    }
}
