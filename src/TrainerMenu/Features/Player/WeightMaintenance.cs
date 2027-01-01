namespace TrainerMenuExternal;

internal readonly record struct WeightReading(float Current, float Maximum, float Cached)
{
    internal bool Valid => Current is >= 0 and <= 1_000_000_000 &&
        Maximum is >= 1 and <= 1_000_000_000 && Cached is >= 1 and <= 1_000_000_000;
}

internal interface IWeightAccess
{
    bool Read(out WeightReading reading);
    bool Write(bool cache, float expected, float value);
    bool Notify(bool clearOverload);
}

internal sealed class WeightMaintenance
{
    private struct Capacity
    {
        internal float Original;
        internal float Applied;

        internal void Observe(float value)
        {
            // Uma alteração do jogo passa a ser a referência para a próxima restauração.
            if (Applied == value) return;
            Original = value;
            Applied = 0;
        }

        internal bool Raise<T>(T access, bool cache, float current, float target) where T : IWeightAccess
        {
            if (current >= target) return true;
            if (!access.Write(cache, current, target)) return false;
            Applied = target;
            return true;
        }

        internal bool Restore<T>(T access, bool cache, float current) where T : IWeightAccess
        {
            Observe(current);
            return Applied == 0 || access.Write(cache, Applied, Original);
        }
    }

    private Capacity _maximum, _cached;
    private bool _active, _notify;
    private float _lastWeight;
    private long _retryAt;
    internal bool Pending => _active || _notify || _maximum.Applied != 0 || _cached.Applied != 0;
    internal string? Status { get; private set; }

    internal void Resync()
    {
        _notify = true;
        _retryAt = 0;
    }

    internal void Clear()
    {
        _maximum = _cached = default;
        _active = _notify = false;
        _lastWeight = 0;
        _retryAt = 0;
        Status = null;
    }

    internal void Check<T>(T access, bool enabled, long now) where T : IWeightAccess
    {
        if (!enabled && !Pending) { Clear(); return; }
        if (!access.Read(out var before) || !before.Valid)
        {
            Status = "Peso: leitura inválida. Aguardando o inventário.";
            return;
        }

        if (!enabled)
        {
            Restore(access, before, now);
            return;
        }

        _maximum.Observe(before.Maximum);
        _cached.Observe(before.Cached);
        float target = 1_000_000;
        while (target < 1_000_000_000 && before.Current >= target * 0.8f) target *= 10;
        if (before.Current >= target)
        {
            Status = "Peso: carga acima da capacidade segura.";
            return;
        }

        var changed = before.Maximum < target || before.Cached < target;
        if (changed)
        {
            if (!_maximum.Raise(access, false, before.Maximum, target) ||
                !_cached.Raise(access, true, before.Cached, target) ||
                !access.Read(out var after) || !after.Valid || after.Maximum < target ||
                after.Cached < target || after.Current >= target)
            {
                if (access.Read(out var actual) && actual.Valid) Restore(access, actual, now);
                Status = "Peso: ajuste não confirmado. Tentando novamente.";
                return;
            }
            before = after;
        }

        if (!_active || changed || (before.Current != _lastWeight &&
            Math.Max(_lastWeight, before.Current) >= Math.Min(_maximum.Original, _cached.Original)))
            _notify = true;
        if (!_active) _retryAt = 0;
        _active = true;
        _lastWeight = before.Current;
        if (!Sync(access, true, now)) return;
        Status = "Peso ilimitado ativo.";
    }

    private void Restore<T>(T access, WeightReading current, long now) where T : IWeightAccess
    {
        bool ok = _cached.Restore(access, true, current.Cached);
        ok &= _maximum.Restore(access, false, current.Maximum);
        if (!ok || !access.Read(out var after) || !after.Valid ||
            after.Maximum == _maximum.Applied || after.Cached == _cached.Applied)
        {
            Status = "Peso: restauração pendente.";
            return;
        }
        _maximum = _cached = default;
        if (_active) Resync();
        _active = false;
        if (Sync(access, false, now)) Clear();
    }

    private bool Sync<T>(T access, bool active, long now) where T : IWeightAccess
    {
        if (!_notify) return true;
        if (now >= _retryAt)
        {
            if (access.Notify(active))
            {
                _notify = false;
                _retryAt = 0;
                return true;
            }
            _retryAt = now + 3000;
        }
        Status = "Peso: aguardando sincronização do movimento.";
        return false;
    }
}
