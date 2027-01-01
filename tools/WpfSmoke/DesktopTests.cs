using System.Drawing;
using System.Numerics;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Windows.Interop;
using W = System.Windows;
using TrainerMenuExternal;

internal static partial class Program
{
    private static async Task TestUpdateClose()
    {
        using var model = new MainForm();
        model.BindLifetime();
        var shell = model.Shell;
        shell.Show();
        var run = typeof(MainForm).GetMethod("RunUpdate", BindingFlags.Instance | BindingFlags.NonPublic)!;
        CancellationToken pending = default;
        Task Simulate(CancellationToken token)
        {
            pending = token;
            return Task.Delay(Timeout.Infinite, token);
        }
        var operation = (Task)run.Invoke(model, ["Simulação local", (Func<CancellationToken, Task>)Simulate])!;
        shell.Close();
        Check(pending.IsCancellationRequested && !model.IsDisposed, "Cancelar atualização ao fechar");
        await operation.WaitAsync(TimeSpan.FromSeconds(5));
        await shell.Dispatcher.InvokeAsync(() => { }, System.Windows.Threading.DispatcherPriority.Background);
        Check(model.IsDisposed && !shell.IsVisible, "Janela aberta após cancelar atualização");
        Console.WriteLine("OK fechamento durante atualização simulada");
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern nint WindowFromPoint(Point point);
    [DllImport("user32.dll")] private static extern nint GetWindowLongPtrW(nint window, int index);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint window, out NativeRect bounds);
    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect { public int Left, Top, Right, Bottom; }

    private static async Task<Dictionary<string, DesktopTimer>> TestDesktop(MainForm form, Action<string, W.Window?> capture)
    {
        var timers = typeof(MainForm).GetFields(BindingFlags.Instance | BindingFlags.NonPublic)
            .Where(f => f.FieldType == typeof(DesktopTimer)).ToDictionary(f => f.Name, f => (DesktopTimer)f.GetValue(form)!);
        Check(timers.Count == 4 && timers["_timer"].Interval == 250 && timers["_timer"].Enabled &&
            timers["_clockRenewal"].Interval == 3000 && timers["_boxKeys"].Interval == 50 &&
            timers["_overlayTimer"].Interval == 50, "Intervalos WPF");
        var thread = Environment.CurrentManagedThreadId;
        int ticks = 0;
        using (var timer = new DesktopTimer { Interval = 15 })
        {
            var ready = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            timer.Tick += (_, _) =>
            {
                Check(Environment.CurrentManagedThreadId == thread, "Dispatcher fora da thread");
                timer.Stop();
                ticks++;
                ready.TrySetResult();
            };
            timer.Start();
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
            await Task.Delay(90);
            Check(ticks == 1 && !timer.Enabled, "Pausa do DispatcherTimer");
            ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
            timer.Start();
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(3));
            timer.Start();
        }
        await Task.Delay(90);
        Check(ticks == 2, "Tick após descarte");

        var camera = new ChestCamera(Vector3.Zero, Vector3.Zero, 90);
        EspMarker[] markers =
        [
            new(new(2400, 0, -65), "Distante", Color.White),
            new(new(1000, 0, -65), "Baú", DarkAmber.Gold),
            new(new(1000, 800, -65), "Fora", Color.Red),
            new(new(-1700, 0, 0), "Atrás", Color.Red),
            new(new(500, 0, 0), "Só no mapa", Color.Red, VisibleOnOverlay: false),
            new(new(float.NaN, 1, 2), "Inválido", Color.Red)
        ];
        var scene = new OverlayGeometry();
        scene.Project(markers, camera, new(640, 360));
        Check(scene.Labels.Count == 1 && scene.Labels[0].Text == "Baú  10 m" &&
            scene.Labels[0].Point == new PointF(320, 180) && scene.Indicator?.Text.Contains("Baú") == true,
            "Projeção / visibilidade / oclusão");
        scene.Project(markers, camera with { FieldOfView = 0 }, new(640, 360));
        Check(scene.Labels.Count == 0 && scene.Indicator == null, "Câmera inválida");
        var origin = form.Shell.PointToScreen(new W.Point(36, 56));
        var bounds = new Rectangle((int)origin.X, (int)origin.Y, 640, 360);
        var testPoint = new Point(bounds.X + 320, bounds.Y + 166);
        var under = WindowFromPoint(testPoint);
        var foreground = GetForegroundWindow();
        using var overlay = new ChestOverlay();
        overlay.Present(bounds, markers, camera);
        await Task.Delay(150);
        var popup = W.Application.Current.Windows.OfType<W.Window>().Single(w => w.Content is OverlayCanvas);
        nint handle = new WindowInteropHelper(popup).Handle;
        Check(popup.IsVisible && !popup.IsActive && popup.Topmost && !popup.ShowActivated &&
            popup.AllowsTransparency && !popup.IsHitTestVisible && !popup.ShowInTaskbar, "Janela ESP");
        Check(((long)GetWindowLongPtrW(handle, -20) & 0x080800A0) == 0x080800A0, "Estilo nativo da sobreposição");
        Check(GetForegroundWindow() == foreground && WindowFromPoint(testPoint) == under && under != 0,
            "Foco ou alvo do clique mudou");
        void CheckBounds()
        {
            Check(GetWindowRect(handle, out var r) && Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) == bounds,
                $"Limites da sobreposição: {r.Left},{r.Top} {r.Right-r.Left}x{r.Bottom-r.Top}, esperado {bounds}");
        }
        CheckBounds();
        capture("overlay", popup);
        bounds = new(bounds.X + 32, bounds.Y + 12, 512, 288);
        overlay.Present(bounds, markers, camera);
        await Task.Delay(100);
        CheckBounds();
        overlay.Present(bounds, [], camera);
        Check(!popup.IsVisible, "Ocultar quadro vazio");
        overlay.Present(bounds, markers, camera);
        Check(popup.IsVisible, "Reexibir overlay");
        using var session = new TrainerSession();
        overlay.UpdateFrame(session);
        Check(!popup.IsVisible, "Ocultar desconectado");
        overlay.Dispose();
        overlay.Present(bounds, markers, camera);
        Check(!W.Application.Current.Windows.OfType<W.Window>().Any(w => w.Content is OverlayCanvas), "Descarte do overlay");
        Console.WriteLine("OK 4 timers WPF, thread, parada e descarte. Overlay WPF, foco, cliques, projeção e limites.");
        return timers;
    }
}
