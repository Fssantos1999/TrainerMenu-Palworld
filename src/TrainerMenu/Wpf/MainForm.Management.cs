using W = System.Windows;
using UI = System.Windows.Controls;
using Element = System.Windows.FrameworkElement;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private (CommandState[] Files, CommandState Refresh, CommandState Source, CommandState Workflow) _security;
    private Action? _renderStorage;

    private UI.TextBox Document(InputState source)
    {
        var view = _amber.Edit(source);
        view.TextWrapping = W.TextWrapping.Wrap;
        view.VerticalScrollBarVisibility = UI.ScrollBarVisibility.Auto;
        view.VerticalContentAlignment = W.VerticalAlignment.Top;
        view.Padding = new(12, 8, 12, 8);
        return view;
    }

    private UI.Grid Commands(params UI.Button[] controls)
    {
        foreach (var button in controls) button.Padding = new(3);
        return Row(controls.Select(item => ((Element)item, 0d)).ToArray());
    }

    private Element UpdatesView()
    {
        var summary = Row((Stack(_amber.Text("INSTALADA", 11, "Gold", true),
            Space(_amber.Text("v" + Installed, 18, "Ink", true))), 0),
            (Stack(_amber.Text("GITHUB", 11, "Gold", true), Space(_amber.Live(_latest, 15, true))), 0),
            (Stack(_amber.Text("CONSULTA", 11, "Gold", true), Space(_amber.Command(_check, true))), 184));
        var header = Stack(_amber.Heading("APLICATIVO", "Central de atualizações",
            "Canal estável · Fssantos1999/TrainerMenu-Palworld · Você decide quando atualizar."), Space(_amber.CardBox(summary), 0, 12));
        var check = new UI.CheckBox { Content = new UI.TextBlock { Text = _onStart.Text, TextWrapping = W.TextWrapping.Wrap },
            IsChecked = _onStart.Checked };
        Enabled(_onStart, check);
        _onStart.CheckedChanged += (_, _) => check.IsChecked = _onStart.Checked;
        check.Click += (_, _) =>
        {
            _onStart.Checked = check.IsChecked == true;
            ChangeReleasePreference();
        };
        var notes = _amber.CardBox(Frame(Space(_amber.Text("Notas da versão", 14, "Gold", true), 0, 8), Document(_releaseNotes)));
        var actions = Commands(_amber.ActionButton("GitHub", () => OpenExternal(_release?.Page ?? GitHubUpdates.Repository + "/releases")),
            _amber.Command(_later), _amber.Command(_cancelFetch), _amber.Command(_folder),
            _amber.Command(_prepare), _amber.Command(_download, true));
        var body = Frame(header, notes, Stack(Space(Pair(check, _amber.Command(_restart, true), 184)),
            Space(_amber.Live(_releaseStatus), 6, 10), actions));
        return StretchPage(body, 426);
    }

    private static Element StretchPage(Element page, int minimum)
    {
        var scroll = ScrollArea(page);
        page.MinHeight = minimum;
        scroll.SizeChanged += (_, _) => page.Height = Math.Max(minimum, scroll.ActualHeight);
        return scroll;
    }

    private Element SecurityView()
    {
        var controls = _security;
        var buttons = controls.Files.Select(source =>
        {
            var button = _amber.Command(source);
            button.Style = _amber.Style("ChoiceButton");
            void Highlight() => button.Tag = source.BackColor == AccentSoft ? "current" : null;
            source.BackColorChanged += (_, _) => Highlight();
            Highlight();
            return button;
        }).ToArray();
        var file = Document(_fileHash);
        file.FontFamily = new("Consolas");
        file.MinHeight = 46;
        var top = Stack(_amber.Heading("APLICATIVO", "Segurança e transparência",
            "Confira os arquivos locais e entenda quais dados o PalTrainer acessa."),
            Space(_amber.CardBox(Stack(Commands(buttons), Space(_amber.Live(_signature)), Space(file),
                Space(Commands(_amber.Command(controls.Refresh), _amber.Command(_copyHash), _amber.Command(_virusTotal)))), 12), 0, 10));
        var info = _securityInfo;
        var details = _amber.CardBox(Frame(Space(_amber.Text("Origem, permissões e privacidade", 14, "Gold", true), 0, 6), Document(info)), 12);
        return StretchPage(Frame(top, details, Space(Commands(_amber.Command(controls.Source), _amber.Command(controls.Workflow),
            _amber.ActionButton("Módulos", ShowModules), _amber.ActionButton("Atualizações", () => ShowPage(10))))), 466);
    }

    private void SyncStorage() => _renderStorage?.Invoke();

    private Element StorageView()
    {
        var title = _amber.Heading("EQUIPE", "Palbox Manager",
            "Consulte os Pals armazenados. Para trocar a equipe, abra a Palbox original no jogo.");
        var basePicker = _amber.Picker(_boxBase);
        var destination = Row((basePicker, 0), (_amber.Command(_renameBase), 98), (_amber.Command(_boxLoadBases), 106),
            (_amber.Command(_boxOpen, true), 124), (_amber.Command(_boxTravel), 94));
        UI.ComboBox Shortcut(ChoiceState source) => _amber.Picker(source, committed: () => SaveBoxKeys(source, EventArgs.Empty));
        var keys = Row((_amber.Text("Atalho Palbox"), 94), (Shortcut(_boxOpenKey), 124),
            (_amber.Text("Ir à base"), 62), (Shortcut(_boxTravelKey), 124), (_amber.Text("Com o jogo em foco", 12, "Muted"), 0));
        var filter = Row((_amber.Edit(_boxSearch), 0), (_amber.Picker(_boxSort), 150),
            (_amber.Picker(_boxNumber), 128), (_amber.Command(_boxRefresh), 112));
        var table = Name(new UI.ListBox(), "Pals armazenados e potenciais individuais");
        table.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.C ||
                System.Windows.Input.Keyboard.Modifiers != System.Windows.Input.ModifierKeys.Control ||
                table.SelectedIndex < 0 || table.SelectedIndex >= _storageRows.Count) return;
            try { Clipboard.SetText(string.Join("\t", _storageRows[table.SelectedIndex].Values)); }
            catch (System.Runtime.InteropServices.ExternalException) { BoxMessage("Área de transferência indisponível.", true); }
            e.Handled = true;
        };
        UI.Grid Cells(StorageRow? data)
        {
            var line = new UI.Grid();
            for (int index = 0; index < StorageColumns.Length; index++)
            {
                var (name, width) = StorageColumns[index];
                var cell = _amber.Text(data == null ? name : data.Values[index].ToString(),
                    12, data == null ? "Gold" : "Ink", data == null);
                cell.TextAlignment = index == 1 ? W.TextAlignment.Left : W.TextAlignment.Center;
                if (data != null && index == 1) cell.ToolTip = data.Species;
                line.ColumnDefinitions.Add(new() { Width = new(width, W.GridUnitType.Star) });
                UI.Grid.SetColumn(cell, index);
                line.Children.Add(cell);
            }
            return line;
        }
        _renderStorage = () =>
        {
            table.Items.Clear();
            foreach (var row in _storageRows)
                table.Items.Add(Cells(row));
        };
        _renderStorage();
        var head = Stack(title, _amber.CardBox(Stack(destination, Space(keys), Space(_amber.Live(_boxStatus))), 12),
            Space(filter, 12, 10), new UI.Border { Child = Cells(null), Padding = new(15, 9, 15, 9), Background = _amber.Paint("Raised") });
        return StretchPage(Frame(head, table, Space(_amber.Live(_boxSummary))), 395);
    }
}
