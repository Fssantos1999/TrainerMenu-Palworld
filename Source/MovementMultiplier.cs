namespace TrainerMenuExternal;

internal sealed class MovementMultiplier(ulong fieldOffset)
{
    public const int Maximum = 50;
    private float _original;
    private float? _applied;

    public void Update(MemoryReader memory, ulong component, float multiplier)
    {
        if (multiplier <= 1f || !float.IsFinite(multiplier))
        {
            Restore(memory, component);
            return;
        }

        var address = component + fieldOffset;
        if (!memory.TryRead(address, out float current))
            return;

        if (_applied != current)
        {
            _applied = null;
            if (!float.IsFinite(current) || current is < 1f or > 2000f)
                return;
            _original = current;
        }

        var target = _original * Math.Min(multiplier, Maximum);
        if (target != current && memory.TryWrite(address, target))
            _applied = target;
    }

    public void Restore(MemoryReader memory, ulong component)
    {
        if (_applied is not float applied)
            return;
        var address = component + fieldOffset;
        if (!memory.TryRead(address, out float current))
            return;
        if (current != applied || memory.TryWrite(address, _original))
            _applied = null;
    }

    public void Clear() => _applied = null;
}
