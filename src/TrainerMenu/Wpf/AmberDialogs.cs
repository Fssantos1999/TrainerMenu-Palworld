global using MessageBox = TrainerMenuExternal.AmberDialogs;
global using Clipboard = System.Windows.Clipboard;
using W = System.Windows;
using UI = System.Windows.Controls;
using static TrainerMenuExternal.AmberView;

namespace TrainerMenuExternal;

internal static class AmberDialogs
{
    internal static W.Window? Owner => W.Application.Current.Windows.OfType<W.Window>()
        .FirstOrDefault(w => w.IsActive) ?? W.Application.Current.MainWindow;

    internal static void Notify(string text, string title) => Show(null, text, title);

    internal static System.Windows.MessageBoxResult Show(object? sender, string message, string title,
        System.Windows.MessageBoxButton buttons = System.Windows.MessageBoxButton.OK, System.Windows.MessageBoxImage icon = System.Windows.MessageBoxImage.None,
        System.Windows.MessageBoxResult defaultButton = System.Windows.MessageBoxResult.Yes)
    {
        var ui = new AmberView();
        var body = new UI.Grid { Margin = new(20) };
        var window = ui.Window(title, body, 500, 282, Owner);
        window.MinWidth = Math.Min(360, window.Width);
        window.MinHeight = Math.Min(180, window.Height);
        bool question = buttons == System.Windows.MessageBoxButton.YesNo;
        var positive = ui.ActionButton(question ? "Sim" : "OK", () => window.DialogResult = true, true);
        positive.IsDefault = !question || defaultButton == System.Windows.MessageBoxResult.Yes;
        var actions = new UI.StackPanel { Orientation = UI.Orientation.Horizontal, HorizontalAlignment = W.HorizontalAlignment.Right };
        positive.Width = 105;
        actions.Children.Add(positive);
        if (question)
        {
            var no = ui.ActionButton("Não", () => window.DialogResult = false);
            no.Width = 105;
            no.Margin = new(8, 0, 0, 0);
            no.IsCancel = true;
            no.IsDefault = !positive.IsDefault;
            actions.Children.Add(no);
            window.Loaded += (_, _) => (no.IsDefault ? no : positive).Focus();
        }
        else positive.IsCancel = true;
        body.Children.Add(Frame(Space(ui.Text(title, 18, "Gold", true), 0, 12),
            ScrollArea(ui.Text(message, 14)), Space(actions, 14)));
        var accepted = window.ShowDialog() == true;
        return question ? (accepted ? System.Windows.MessageBoxResult.Yes : System.Windows.MessageBoxResult.No) : System.Windows.MessageBoxResult.OK;
    }
}

internal sealed partial class MainForm
{
    private static string? SelectFolder(string description)
    {
        var picker = new Microsoft.Win32.OpenFolderDialog { Title = description, Multiselect = false };
        return picker.ShowDialog(AmberDialogs.Owner) == true ? picker.FolderName : null;
    }

    private void ScheduleClose() => Shell.Dispatcher.BeginInvoke(() =>
    {
        if (!IsDisposed && Shell.IsVisible) Shell.Close();
    });
}

internal sealed class TrainerDialog
{
    internal string Text { get; init; } = "";
    internal Size ClientSize { get; init; }
    internal Func<AmberView, W.Window, W.FrameworkElement> View = null!;
    internal Func<bool>? CanDismiss;
    internal Func<Task>? OnShown;
    internal System.Windows.MessageBoxResult DialogResult;

    internal System.Windows.MessageBoxResult ShowDialog(MainForm owner)
    {
        var ui = new AmberView();
        int width = ClientSize.Width, height = ClientSize.Height;
        var frame = new UI.Grid { Margin = new(18, 14, 18, 16) };
        var window = ui.Window(Text, frame, width + 28, height + 56, owner.Shell);
        window.MinWidth = Math.Min(500, window.Width);
        window.MinHeight = Math.Min(340, window.Height);
        frame.Children.Add(View(ui, window));
        if (OnShown is { } load)
            window.Loaded += async (_, _) => await load();
        window.Closing += (_, e) => e.Cancel = CanDismiss?.Invoke() == false;
        window.KeyDown += (_, e) =>
        {
            if (e.Key != System.Windows.Input.Key.Escape || e.Handled) return;
            e.Handled = true;
            if (CanDismiss?.Invoke() != false) window.DialogResult = false;
        };
        return window.ShowDialog() == true ? System.Windows.MessageBoxResult.OK : System.Windows.MessageBoxResult.Cancel;
    }
}
