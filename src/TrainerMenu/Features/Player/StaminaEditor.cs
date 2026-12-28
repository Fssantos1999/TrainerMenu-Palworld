namespace TrainerMenuExternal;

internal sealed class StaminaEditor
{
    private const int ObjectSlotSize = 24;
    private const int FixedPointSize = 8;
    private const long MaximumFixedPointRaw = 1_000_000_000_000;
    private const long UpdateIntervalMilliseconds = 500;

    private (int ProcessId, ulong ModuleBase, ulong IsInfinitySp, ulong GetSp, ulong GetMaxSp, ulong SetSp)? _cachedFunctions;
    private ulong _component;
    private byte[]? _maximumSp;
    private long _nextCheck;

    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, ulong component, bool enabled, bool flagConfirmed)
    {
        if (!enabled)
        {
            ResetActivation();
            return;
        }

        if (!IsSoloWorld(memory, worldStorage) || !Addressing.IsPlausible(component))
        {
            Status = "Fôlego infinito: disponível somente no personagem local em mundo solo.";
            return;
        }

        if (!flagConfirmed)
        {
            Status = "Fôlego infinito: o flag do jogo não confirmou a ativação.";
            return;
        }

        if (component != _component)
        {
            _component = component;
            _maximumSp = null;
            _nextCheck = 0;
        }

        var now = Environment.TickCount64;
        if (now < _nextCheck)
            return;
        _nextCheck = now + UpdateIntervalMilliseconds;

        if (!TryResolveFunctions(memory, out var isInfinitySp, out var getSp, out var getMaxSp, out var setSp))
        {
            Status = "Fôlego infinito: funções de stamina não encontradas neste build.";
            return;
        }

        if (_maximumSp is null)
        {
            if (!FastTravelEditor.TryCallFunction(memory, component, getMaxSp, new byte[FixedPointSize], out var maximumBytes) ||
                maximumBytes.Length < FixedPointSize)
            {
                Status = $"Fôlego infinito: não foi possível consultar o máximo. {memory.LastProcessEventStatus}";
                return;
            }

            var maximumRaw = BitConverter.ToInt64(maximumBytes);
            if (maximumRaw <= 0 || maximumRaw > MaximumFixedPointRaw)
            {
                Status = "Fôlego infinito: máximo de stamina fora do intervalo esperado.";
                return;
            }
            _maximumSp = maximumBytes.AsSpan(0, FixedPointSize).ToArray();
        }

        if (!FastTravelEditor.TryCallFunction(memory, component, isInfinitySp, [0], out var infiniteResult) ||
            infiniteResult.Length < 1 || infiniteResult[0] > 1)
        {
            Status = $"Fôlego infinito: o jogo não confirmou o estado. {memory.LastProcessEventStatus}";
            return;
        }

        if (!FastTravelEditor.TryCallFunction(memory, component, getSp, new byte[FixedPointSize], out var currentBytes) ||
            currentBytes.Length < FixedPointSize)
        {
            Status = $"Fôlego infinito: não foi possível consultar a stamina. {memory.LastProcessEventStatus}";
            return;
        }

        var currentRaw = BitConverter.ToInt64(currentBytes);
        var maximum = BitConverter.ToInt64(_maximumSp);
        if (currentRaw < 0 || currentRaw > maximum)
        {
            Status = "Fôlego infinito: stamina fora do intervalo esperado; nenhuma correção aplicada.";
            return;
        }

        var infinityFlag = infiniteResult[0] == 1;
        if (currentRaw >= maximum)
        {
            Status = infinityFlag
                ? "Fôlego infinito confirmado pelo jogo."
                : "Stamina no máximo; recarga automática ativa (flag infinito não confirmado).";
            return;
        }

        if (!FastTravelEditor.TryCallFunction(memory, component, setSp, _maximumSp, out _))
        {
            Status = $"Fôlego infinito: o jogo recusou a recarga. {memory.LastProcessEventStatus}";
            return;
        }

        if (!FastTravelEditor.TryCallFunction(memory, component, getSp, new byte[FixedPointSize], out var verifiedBytes) ||
            verifiedBytes.Length < FixedPointSize || BitConverter.ToInt64(verifiedBytes) != maximum)
        {
            Status = "Fôlego infinito: a recarga foi solicitada, mas o máximo não foi confirmado.";
            return;
        }

        Status = infinityFlag
            ? "Fôlego infinito confirmado; stamina restaurada ao máximo."
            : "Recarga automática ativa; stamina restaurada ao máximo.";
    }

    public void Reset()
    {
        _cachedFunctions = null;
        ResetActivation();
    }

    private void ResetActivation()
    {
        _component = 0;
        _maximumSp = null;
        _nextCheck = 0;
        Status = null;
    }

    private bool TryResolveFunctions(MemoryReader memory, out ulong isInfinitySp, out ulong getSp,
        out ulong getMaxSp, out ulong setSp)
    {
        isInfinitySp = getSp = getMaxSp = setSp = 0;
        if (_cachedFunctions is { } cached && cached.ProcessId == memory.ProcessId && cached.ModuleBase == memory.ModuleBase)
        {
            isInfinitySp = cached.IsInfinitySp;
            getSp = cached.GetSp;
            getMaxSp = cached.GetMaxSp;
            setSp = cached.SetSp;
            return true;
        }

        if (!OwnedFunctionResolver.TryFind(memory, "PalCharacterParameterComponent",
                ["IsInfinitySP", "GetSP", "GetMaxSP", "SetSP"], out var matches) ||
            !matches.TryGetValue("IsInfinitySP", out isInfinitySp) ||
            !matches.TryGetValue("GetSP", out getSp) ||
            !matches.TryGetValue("GetMaxSP", out getMaxSp) ||
            !matches.TryGetValue("SetSP", out setSp))
            return false;

        _cachedFunctions = (memory.ProcessId, memory.ModuleBase, isInfinitySp, getSp, getMaxSp, setSp);
        return true;
    }

    private static bool IsSoloWorld(MemoryReader memory, ulong worldStorage) =>
        GameObjectRegistry.IsSupportedExecutable(memory) && GameWorld.IsSolo(memory, worldStorage);
}
