namespace TrainerMenuExternal;

internal sealed class NoWeightLimit(Func<ulong, bool> isLocalController)
{
    private readonly record struct Binding(MemoryReader Memory, ulong Storage, ulong World, ulong Controller,
        ulong Inventory, Guid Owner);

    private readonly Func<ulong, bool> _isLocalController = isLocalController;
    private readonly WeightMaintenance _limits = new();
    private Binding _binding;
    private ulong _updateWeight, _fixedWeight;

    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, ulong controller, bool enabled)
    {
        if (!enabled && !_limits.Pending) { Clear(); return; }
        if (!TryBind(memory, worldStorage, controller, out var current))
        {
            Status = "Peso: aguardando o inventário local em mundo solo.";
            return;
        }
        if (_binding != current)
        {
            if ((_binding with { Controller = controller }) == current)
                _limits.Resync();
            else
                Clear();
            _binding = current;
        }

        _limits.Check(new Inventory(this, current), enabled, Environment.TickCount64);
        Status = _limits.Status;
        if (!enabled && !_limits.Pending) Clear();
    }

    public void Reset(MemoryReader memory, ulong storage, bool detaching)
    {
        if (_limits.Pending && memory.IsOpen && !memory.HasExited &&
            TryBind(memory, storage, _binding.Controller, out var current) &&
            current == _binding && _isLocalController(current.Controller))
        {
            _limits.Check(new Inventory(this, current), false, Environment.TickCount64);
            Status = _limits.Status;
        }
        if (detaching || !_limits.Pending) Clear();
    }

    private void Clear()
    {
        _limits.Clear();
        _binding = default;
        _updateWeight = _fixedWeight = 0;
        Status = null;
    }

    private static bool TryBind(MemoryReader memory, ulong storage, ulong controller, out Binding binding)
    {
        binding = default;
        if (!GameProfile.MatchesBuild(memory) || !Addressing.IsPlausible(controller) ||
            !memory.TryRead(storage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) || netDriver != 0 ||
            !memory.TryRead(controller + GameProfile.ControllerPlayerState, out ulong state) || !Addressing.IsPlausible(state) ||
            !memory.TryRead(state + GameProfile.PlayerStateInventoryData, out ulong inventory) || !Addressing.IsPlausible(inventory) ||
            !memory.TryRead(state + GameProfile.PlayerStateUserId, out Guid owner) || owner == Guid.Empty ||
            !memory.TryRead(inventory + GameProfile.PlayerInventoryOwnerId, out Guid uid) || uid != owner)
            return false;

        binding = new(memory, storage, world, controller, inventory, owner);
        return true;
    }

    private bool Resolve(MemoryReader memory)
    {
        if (_updateWeight != 0 && _fixedWeight != 0) return true;
        if (!GameObjectRegistry.IsSupportedExecutable(memory) ||
            !OwnedFunctionResolver.TryFind(memory, "PalPlayerController",
                ["OnUpdateWeightInventory", "OnFixedWeightInventory"], out var matches)) return false;
        _updateWeight = matches["OnUpdateWeightInventory"];
        _fixedWeight = matches["OnFixedWeightInventory"];
        return true;
    }

    private readonly struct Inventory(NoWeightLimit owner, Binding binding) : IWeightAccess
    {
        private bool Current() =>
            owner._isLocalController(binding.Controller) &&
            TryBind(binding.Memory, binding.Storage, binding.Controller, out var live) && live == binding;

        public bool Read(out WeightReading reading) =>
            binding.Memory.TryRead(binding.Inventory + GameProfile.PlayerInventoryCurrentWeight, out reading);

        public bool Write(bool cache, float expected, float value)
        {
            var field = binding.Inventory + (cache ? GameProfile.PlayerInventoryCachedMaximumWeight
                : GameProfile.PlayerInventoryMaximumWeight);
            return Current() && binding.Memory.TryRead(field, out float actual) && actual == expected &&
                binding.Memory.TryWrite(field, value);
        }

        public bool Notify(bool clearOverload)
        {
            if (!owner.Resolve(binding.Memory) || !Current() || !Read(out var reading) || !reading.Valid)
                return false;
            if (!FastTravelEditor.TryCallFunction(binding.Memory, binding.Controller, owner._updateWeight,
                BitConverter.GetBytes(reading.Current), out _)) return false;
            if (!clearOverload) return true;
            // O evento de atualização pode recalcular a capacidade. Nunca liberar uma carga ainda acima dela.
            return Current() && Read(out var confirmed) && confirmed.Valid &&
                confirmed.Current < Math.Min(confirmed.Maximum, confirmed.Cached) &&
                FastTravelEditor.TryCallFunction(binding.Memory, binding.Controller, owner._fixedWeight,
                    BitConverter.GetBytes(confirmed.Current), out _);
        }
    }
}
