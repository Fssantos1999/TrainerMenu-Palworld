using W = System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using System.Runtime.InteropServices;

namespace TrainerMenuExternal;

internal sealed partial class AmberView
{
    internal W.Window Window(string title, W.FrameworkElement content, double width, double height, W.Window? owner = null)
    {
        var area = W.SystemParameters.WorkArea;
        var window = new W.Window
        {
            Title = title, Background = Paint("Canvas"), Foreground = Paint("Ink"),
            Width = Math.Min(width, area.Width), Height = Math.Min(height, area.Height),
            WindowStartupLocation = owner is null ? W.WindowStartupLocation.CenterScreen : W.WindowStartupLocation.CenterOwner,
            ShowInTaskbar = owner is null, Content = Root(content)
        };
        if (owner != null) window.Owner = owner;
        window.SourceInitialized += (_, _) => MainForm.DarkCaption(new WindowInteropHelper(window).Handle);
        return window;
    }
}

internal sealed partial class MainForm
{
    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int valueSize);

    internal static void DarkCaption(nint handle)
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 17763)) return;
        int dark = 1;
        DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int));
    }

    private void Close() => Shell.Close();
    internal void BindLifetime()
    {
        Shell.Closing += (_, args) =>
        {
            if (_travelBusy) { args.Cancel = _closeAfterTravel = true; return; }
            if (_moduleWrite)
            {
                args.Cancel = true;
                _footerStatus.Text = "Aguarde a conclusão da atualização dos módulos.";
                return;
            }
            if (_updateOperation != null)
            {
                args.Cancel = _closeAfterUpdate = true;
                _updateOperation.Cancel();
            }
        };
        Shell.Closed += (_, _) => Dispose();
    }
}

internal static class Desktop
{
    [STAThread]
    private static int Main(string[] args)
    {
        var app = new W.Application { ShutdownMode = W.ShutdownMode.OnExplicitShutdown };
        SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext(app.Dispatcher));
        if (args.FirstOrDefault() == RestartUpdate.Worker)
            return RestartUpdate.RunWorker(args, message => AmberDialogs.Notify(message, "PalTrainer · Atualização"));
        string? ticket = args is [RestartUpdate.Restart, var id] ? id : null;
        if (ticket == null && RestartUpdate.Updating)
        {
            AmberDialogs.Notify("Aguarde o término da atualização.", "PalTrainer");
            return 1;
        }

        using var model = new MainForm();
        model.BindLifetime();
        if (ticket != null) model.Shell.IsEnabled = false;
        var window = model.Shell;
        app.MainWindow = window;
        app.ShutdownMode = W.ShutdownMode.OnMainWindowClose;
        window.ContentRendered += OnReady;
        async void OnReady(object? sender, EventArgs e)
        {
            window.ContentRendered -= OnReady;
            if (ticket != null)
            {
                await Task.Yield();
                bool accepted = await RestartUpdate.ConfirmStartup(ticket);
                if (model.IsDisposed) return;
                if (!accepted) { window.Close(); return; }
                model.Shell.IsEnabled = true;
            }
            if (model.IsDisposed) return;
            model.CheckModuleUpdates();
            model.CheckReleasePreference();
        }
        int exitCode = app.Run(window);
        using var pending = model.PendingUpdate;
        if (exitCode == 0 && model.IsDisposed) pending?.Commit();
        return exitCode;
    }
}
