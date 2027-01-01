namespace TrainerMenuExternal;

internal readonly record struct SatietyReading(float Current, float Maximum, byte HungerType)
{
    // EPalStatusHungerType: Default = 0, Hunger = 1, Starvation = 2.
    internal bool Valid => Current is >= 0 and <= 100000 && Maximum is >= 1 and <= 10000 && HungerType <= 2;
    internal bool Satisfied(float tolerance) => Valid && HungerType == 0 && Current >= Maximum - tolerance;
}

internal interface ISatietySource
{
    bool TryRead(out SatietyReading reading);
    bool TryFill(float maximum);
}

internal sealed class PlayerSatiety
{
    private long _nextCheck;
    internal string? Warning { get; private set; }

    internal void Reset()
    {
        _nextCheck = 0;
        Warning = null;
    }

    internal void Maintain<T>(T source, bool enabled, long now) where T : ISatietySource
    {
        if (!enabled)
        {
            Reset();
            return;
        }
        if (now < _nextCheck) return;

        // Não reagir a cada pequena queda natural da barra.
        var ok = Recover(source, 0.25f, out var status);
        Warning = ok ? null : $"Sem fome: {status}";
        _nextCheck = now + (ok ? 2000 : 5000);
    }

    internal static bool Recover<T>(T source, float tolerance, out string status) where T : ISatietySource
    {
        status = "leitura de saciedade inválida.";
        if (!source.TryRead(out var before) || !before.Valid) return false;
        if (before.Satisfied(tolerance))
        {
            status = "já está cheia.";
            return true;
        }

        // Não reduzir um bônus acima do máximo nem gravar diretamente o estado de fome.
        status = "reposição não confirmada.";
        if (before.Current > before.Maximum || !source.TryFill(before.Maximum) ||
            !source.TryRead(out var after) || !after.Valid || after.Maximum != before.Maximum)
            return false;

        if (!after.Satisfied(0.05f))
        {
            status = after.HungerType == 2 ? "inanição ainda ativa." :
                after.HungerType == 1 ? "fome ainda ativa." : "barra incompleta.";
            return false;
        }

        status = "recuperada.";
        return true;
    }
}
