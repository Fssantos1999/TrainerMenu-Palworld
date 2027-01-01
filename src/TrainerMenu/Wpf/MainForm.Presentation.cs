using W = System.Windows;
using UI = System.Windows.Controls;
using Element = System.Windows.FrameworkElement;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private readonly AmberView _amber = new();
    private readonly Dictionary<int, UI.Button> _routes = [];
    private readonly Dictionary<int, Element> _views = [];
    internal W.Window Shell { get; private set; } = null!;
    private readonly UI.Grid _pages = new();
    private int _pageIndex = -1;

    private readonly CommandState _overviewNavigation = new() { Text = "Visão geral", AccessibleName = "Visão geral" };
    private readonly CommandState _inventoryNavigation = new() { Text = "Inventário", AccessibleName = "Inventário" };
    private readonly CommandState _fastTravelNavigation = new() { Text = "Árvore do Mundo", AccessibleName = "Árvore do Mundo" };
    private readonly CommandState _experienceMultiplierNavigation = new() { Text = "Multiplicador de EXP", AccessibleName = "Multiplicador de EXP" };
    private readonly CommandState _minimapNavigation = new() { Text = "Minimapa", AccessibleName = "Minimapa" };
    private readonly CommandState _workNavigation = new() { Text = "Aptidões dos Pals", AccessibleName = "Aptidões dos Pals" };
    private readonly CommandState _palAttributeNavigation = new() { Text = "Atributos dos Pals", AccessibleName = "Atributos dos Pals" };
    private readonly CommandState _palPassivesNavigation = new() { Text = "Passivas dos Pals", AccessibleName = "Passivas dos Pals" };
    private readonly CommandState _palActiveSkillsNavigation = new() { Text = "Perfis de ataques", AccessibleName = "Perfis de ataques" };
    private readonly CommandState _boxNavigation = new() { Text = "Palbox Manager", AccessibleName = "Palbox Manager" };
    private readonly CommandState _updatesNavigation = new() { Text = "Atualizações", AccessibleName = "Atualizações" };
    private readonly CommandState _securityNavigation = new() { Text = "Segurança", AccessibleName = "Segurança" };
    private void MountPresentation()
    {
        _views.Add(0, Dashboard());
        _views.Add(1, SkillsView(false));
        _views.Add(2, TreeView());
        _views.Add(3, RatesView());
        _views.Add(4, SkillsView(true));
        _views.Add(5, PassiveView());
        _views.Add(6, CatalogView());
        _views.Add(7, AttackView());
        _views.Add(8, MapView());
        _views.Add(9, StorageView());
        _views.Add(10, UpdatesView());
        _views.Add(11, SecurityView());
        foreach (var view in _views.Values)
        {
            view.Visibility = W.Visibility.Collapsed;
            _pages.Children.Add(view);
        }
        var rail = Name(new UI.Border { Background = _amber.Paint("Rail"), Child = Navigation() }, "Navegação");
        var session = Name(SessionView(), "Conexão");
        session.Height = 82;
        var workspace = Frame(Space(session, 0, 12), Name(_pages, "Recursos"));
        workspace.Margin = new W.Thickness(20, 14, 20, 14);
        var root = Row((rail, 240), (workspace, 0));
        root.ColumnDefinitions[1].Width = new(0);
        Shell = _amber.Window(Text + " · WPF", root, 1320, 840);
        Shell.MinWidth = Math.Min(980, W.SystemParameters.WorkArea.Width);
        Shell.MinHeight = Math.Min(660, W.SystemParameters.WorkArea.Height);
        Shell.PreviewKeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.F || System.Windows.Input.Keyboard.Modifiers != System.Windows.Input.ModifierKeys.Control ||
                _pageIndex is not (6 or 8)) return;
            bool handled = false;
            FocusSearch(ref handled);
            e.Handled = handled;
        };
        PresentPage(0);
    }

    private void PresentPage(int pageIndex)
    {
        if (_routes.Count == 0) return;
        if (_routes.TryGetValue(_pageIndex, out var old)) old.Tag = null;
        _pageIndex = pageIndex;
        var active = _routes[pageIndex];
        active.Tag = "current";
        active.BringIntoView();
        foreach (var (id, page) in _views)
            page.Visibility = id == pageIndex ? W.Visibility.Visible : W.Visibility.Collapsed;

    }

    private UI.TextBlock Glyph(string icon, double size = 17)
    {
        var block = _amber.Text(icon, size, "Gold");
        block.FontFamily = new("Segoe Fluent Icons, Segoe MDL2 Assets");
        block.HorizontalAlignment = W.HorizontalAlignment.Center;
        return block;
    }

    private Element Navigation()
    {
        var title = Stack(_amber.Text("PalTrainer", 19, "Ink", true),
            Space(_amber.Text("PALWORLD  ·  STEAM 27405241", 10, "Muted"), 2));
        title.VerticalAlignment = W.VerticalAlignment.Center;
        var mark = _amber.CardBox(Glyph("\uE7FC", 23), 0, "Tint");
        mark.Height = 44;
        var top = Row((mark, 44), (title, 0));
        top.Margin = new(18, 20, 10, 14);
        var links = new UI.StackPanel { Margin = new(12, 0, 10, 0) };
        void Group(string name)
        {
            var label = _amber.Text(name, 10.5, "Muted", true);
            label.Margin = new(12, 12, 0, 5);
            links.Children.Add(label);
        }
        void Link(int index, CommandState model, string icon)
        {
            var text = new UI.TextBlock { Text = model.Text, VerticalAlignment = W.VerticalAlignment.Center };
            model.TextChanged += (_, _) => text.Text = model.Text;
            var button = Name(_amber.ActionButton("", () => ShowPage(index)), model.AccessibleName);
            button.Style = _amber.Style("Navigation");
            button.Content = Row((Glyph(icon), 20), (text, 0));
            _routes[index] = button;
            links.Children.Add(button);
        }
        Group("SESSÃO");
        Link(0, _overviewNavigation!, "\uE80F");
        Link(6, _inventoryNavigation!, "\uE7B8");
        Link(2, _fastTravelNavigation!, "\uE707");
        Link(3, _experienceMultiplierNavigation!, "\uE9D9");
        Link(8, _minimapNavigation!, "\uE909");
        Group("EQUIPE");
        Link(1, _workNavigation!, "\uE821");
        Link(4, _palAttributeNavigation!, "\uE9D5");
        Link(5, _palPassivesNavigation!, "\uE734");
        Link(7, _palActiveSkillsNavigation!, "\uE945");
        Link(9, _boxNavigation!, "\uECAA");
        Group("APLICATIVO");
        Link(10, _updatesNavigation, "\uE895");
        Link(11, _securityNavigation, "\uEA18");
        var release = Name(_amber.ActionButton("", () => ShowPage(10)), _releaseShortcut.AccessibleName);
        release.Style = _amber.Style("Navigation");
        System.Windows.Input.KeyboardNavigation.SetTabIndex(release, 100);
        release.Margin = new(12, 4, 12, 6);
        release.Content = Row((Glyph("\uE946", 14), 20), (_amber.Live(_releaseShortcut), 0));
        return Frame(top, ScrollArea(links), release);
    }

    private Element SessionView()
    {
        var badge = _amber.CardBox(_amber.Text("PW", 14, "Gold", true), 0, "Tint");
        ((UI.TextBlock)badge.Child).TextAlignment = W.TextAlignment.Center;
        badge.Height = 44;
        var details = _amber.Live(_connectionDetails, 12);
        var status = Stack(_amber.Live(_connectionTitle, 16, true), details, _amber.Live(_footerStatus));
        foreach (UI.TextBlock line in status.Children)
        {
            line.TextWrapping = W.TextWrapping.NoWrap;
            line.TextTrimming = W.TextTrimming.CharacterEllipsis;
            var tip = new UI.ToolTip { Style = _amber.Style(typeof(UI.ToolTip)), MaxWidth = 520 };
            var text = _amber.Text("");
            text.SetBinding(UI.TextBlock.TextProperty, new System.Windows.Data.Binding("Text") { Source = line });
            tip.Content = text;
            line.ToolTip = tip;
        }
        details.TextWrapping = W.TextWrapping.Wrap;
        details.MaxHeight = 34;
        status.VerticalAlignment = W.VerticalAlignment.Center;
        var modules = _amber.ActionButton("Módulos", ShowModules);
        var connect = _amber.Command(_connectButton, true);
        _connectButton.BackColorChanged += (_, _) =>
            connect.Style = _amber.Style(_connectButton.BackColor == Accent ? "Primary" : typeof(UI.Button));
        modules.Height = connect.Height = 40;
        var header = Row((badge, 44), (status, 0), (modules, 100), (connect, 164));
        header.Margin = new(16, 0, 16, 0);
        return _amber.CardBox(header, 0);
    }
}
