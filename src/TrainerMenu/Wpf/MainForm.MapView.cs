using W = System.Windows;
using UI = System.Windows.Controls;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal sealed partial class MainForm
{
    private W.FrameworkElement MapView()
    {
        var heading = _amber.Heading("EXPLORAÇÃO", "Mapa do mundo",
            "Ative as camadas, selecione um marcador e confira o destino antes de viajar.");
        var options = Stack();
        foreach (FieldState control in _layers)
        {
            if (control is TextState label) options.Children.Add(Space(_amber.Live(label, 11, true), 10, 4));
            if (control is ToggleState check)
            {
                var text = _amber.Text(check.Text, 12);
                text.Foreground = SemanticColor(check.ForeColor);
                var field = new UI.CheckBox { Content = text, IsChecked = check.Checked };
                Enabled(check, field);
                check.TextChanged += (_, _) => text.Text = check.Text;
                check.CheckedChanged += (_, _) => field.IsChecked = check.Checked;
                field.Click += (_, _) => check.Checked = field.IsChecked == true;
                options.Children.Add(field);
            }
            if (control is ChoiceState box) options.Children.Add(_amber.Picker(box, "Recurso do mapa"));
        }
        _findPoint = _amber.Edit(_minimapSearch);
        var top = Stack(_amber.Text("FILTROS DO MAPA", 12, "Muted", true), Space(_findPoint),
            Space(_amber.Text("Camadas do mapa", 12, "Ink", true)));
        var bottom = Stack(Space(_amber.Command(_minimapRefresh)), Space(_amber.Live(_minimapSelection, 12, true)),
            Space(_amber.Command(_minimapAction, true)), Space(_amber.Live(_minimapStatus, 11)));
        var filters = Name(_amber.CardBox(Frame(top, ScrollArea(options), bottom), 12), "Camadas e destinos");
        var brand = _amber.Text("PALPAGOS  ·  MAPA PRINCIPAL", 11, "Muted", true);
        var tools = Row((brand, 0), (_amber.Command(_focusPlayer), 105),
            (_amber.Command(_focusDestination), 105), (_amber.Command(_minimapResetView), 112));
        tools.SizeChanged += (_, _) => brand.Visibility = tools.ActualWidth >= 545 ? W.Visibility.Visible : W.Visibility.Collapsed;
        var chart = _amber.CardBox(Frame(Space(tools, 0, 6), _minimapSurface), 8);
        return Frame(heading, Row((filters, 254), (chart, 0)));
    }
}
