namespace TrainerMenuExternal;

internal sealed class NoWeightLimit
{
    private const ulong CurrentWeight = GameProfile.PlayerInventoryCurrentWeight;
    private const ulong MaximumWeight = GameProfile.PlayerInventoryMaximumWeight;
    private const ulong CachedMaximumWeight = GameProfile.PlayerInventoryCachedMaximumWeight;
    private const float UnboundedWeight = 1_000_000f;

    private ulong _inventoryData;
    private float _originalMaximum;
    private float _originalCachedMaximum;
    private bool _changedMaximum;
    private bool _changedCachedMaximum;
    private long _nextValidation;
    private ulong _controller;

    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, ulong controller, bool enabled)
    {
        var solo = GameProfile.MatchesBuild(memory) &&
            memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
            memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) && netDriver == 0;
        if (!enabled)
        {
            if (!Restore(memory))
                return;
            Status = null;
            return;
        }
        if (!solo)
        {
            if (!Restore(memory))
                return;
            Status = "Peso ilimitado só está disponível em mundo solo.";
            return;
        }
        if (!TryGetInventoryData(memory, controller, out var inventory))
        {
            if (!Restore(memory))
                return;
            Status = "O inventário local não corresponde à estrutura confirmada pelo SDK.";
            return;
        }

        if (_inventoryData != 0 && _inventoryData != inventory && !Restore(memory))
            return;

        var now = Environment.TickCount64;
        if (_inventoryData == inventory && _controller == controller && now < _nextValidation)
            return;
        _nextValidation = now + 1000;

        if (_inventoryData == 0)
        {
            if (!TryReadWeightFields(memory, inventory, out var current, out _originalMaximum, out _originalCachedMaximum))
            {
                Status = "Os dados de peso do inventário estão fora do intervalo esperado; escrita bloqueada.";
                return;
            }
            _inventoryData = inventory;
            _controller = controller;
        }

        if (!TryReadWeightFields(memory, inventory, out var weight, out var maximum, out var cachedMaximum))
        {
            Status = "Não foi possível validar os dados atuais de peso.";
            return;
        }

        if (maximum != UnboundedWeight)
        {
            if (maximum != _originalMaximum)
            {
                Status = "A capacidade mudou no jogo; reative o recurso para aplicar novamente.";
                return;
            }
            if (!memory.TryWrite(inventory + MaximumWeight, UnboundedWeight))
            {
                Status = "Não foi possível aplicar o limite de peso.";
                return;
            }
            _changedMaximum = true;
            if (!memory.TryRead(inventory + MaximumWeight, out float appliedMaximum) || appliedMaximum != UnboundedWeight)
            {
                Restore(memory);
                Status = "O limite de peso não foi confirmado e foi solicitada a restauração.";
                return;
            }
            maximum = appliedMaximum;
        }

        if (cachedMaximum != UnboundedWeight)
        {
            if (cachedMaximum != _originalCachedMaximum)
            {
                Restore(memory);
                Status = "O valor de peso em cache mudou no jogo; o limite não foi aplicado.";
                return;
            }
            if (!memory.TryWrite(inventory + CachedMaximumWeight, UnboundedWeight))
            {
                Restore(memory);
                Status = "Não foi possível sincronizar o limite de peso em cache.";
                return;
            }
            _changedCachedMaximum = true;
            if (!memory.TryRead(inventory + CachedMaximumWeight, out float appliedCached) || appliedCached != UnboundedWeight)
            {
                Restore(memory);
                Status = "O limite de peso em cache não foi confirmado e foi solicitada a restauração.";
                return;
            }
        }

        Status = $"Peso ilimitado ativo ({weight:0.#} / sem limite).";
    }

    public void Reset(MemoryReader memory) => Restore(memory);

    private bool Restore(MemoryReader memory)
    {
        var restored = true;
        if (_inventoryData != 0 && !memory.HasExited)
        {
            if (_changedCachedMaximum &&
                (!memory.TryRead(_inventoryData + CachedMaximumWeight, out float cached) || cached != UnboundedWeight ||
                 !memory.TryWrite(_inventoryData + CachedMaximumWeight, _originalCachedMaximum)))
                restored = false;
            if (_changedMaximum &&
                (!memory.TryRead(_inventoryData + MaximumWeight, out float maximum) || maximum != UnboundedWeight ||
                 !memory.TryWrite(_inventoryData + MaximumWeight, _originalMaximum)))
                restored = false;
        }

        if (!restored)
        {
            Status = "O jogo mudou a capacidade de peso; reconecte antes de alternar o recurso.";
            return false;
        }

        _inventoryData = 0;
        _controller = 0;
        _nextValidation = 0;
        _changedMaximum = _changedCachedMaximum = false;
        Status = null;
        return true;
    }

    private static bool TryReadWeightFields(MemoryReader memory, ulong inventory, out float weight,
        out float maximum, out float cachedMaximum)
    {
        weight = maximum = cachedMaximum = 0;
        return Addressing.IsPlausible(inventory) &&
            memory.TryRead(inventory + CurrentWeight, out weight) && float.IsFinite(weight) && weight is >= 0 and <= 1_000_000_000 &&
            memory.TryRead(inventory + MaximumWeight, out maximum) && float.IsFinite(maximum) && maximum is >= 1 and <= 1_000_000_000 &&
            memory.TryRead(inventory + CachedMaximumWeight, out cachedMaximum) && float.IsFinite(cachedMaximum) && cachedMaximum is >= 1 and <= 1_000_000_000;
    }

    private static bool TryGetInventoryData(MemoryReader memory, ulong controller, out ulong inventory)
    {
        inventory = 0;
        return Addressing.IsPlausible(controller) &&
            memory.TryRead(controller + GameProfile.ControllerPlayerState, out ulong playerState) &&
            Addressing.IsPlausible(playerState) &&
            memory.TryRead(playerState + GameProfile.PlayerStateInventoryData, out inventory) &&
            Addressing.IsPlausible(inventory);
    }
}
