using System.Windows.Threading;

namespace TrainerMenuExternal;

internal sealed class DesktopTimer : IDisposable
{
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Background);
    private bool _disposed;
    private bool _inTick;

    public DesktopTimer() => _timer.Tick += OnTick;

    public int Interval
    {
        get => (int)_timer.Interval.TotalMilliseconds;
        init
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(value);
            _timer.Interval = TimeSpan.FromMilliseconds(value);
        }
    }

    public bool Enabled
    {
        get => _timer.IsEnabled;
        set { if (value) Start(); else Stop(); }
    }

    public event EventHandler? Tick;

    public void Start()
    {
        if (!_disposed && !_timer.IsEnabled) _timer.Start();
    }

    public void Stop() => _timer.Stop();

    private void OnTick(object? sender, EventArgs args)
    {
        if (_disposed || _inTick || !_timer.IsEnabled) return;
        _inTick = true;
        try { Tick?.Invoke(this, args); }
        finally { _inTick = false; }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _timer.Tick -= OnTick;
        Tick = null;
    }
}
