namespace TrainerMenuExternal;

internal static class WeightSnapshot
{
    internal static void ReadWeightSnapshot()
    {
        if (!MemoryReader.TryOpenPalworld(out var opened, out var status, readOnly: true) || opened == null)
            throw new InvalidOperationException(status);
        using var memory = opened;
        if (!GameProfile.MatchesBuild(memory) || !GWorldResolver.TryResolve(memory, out var storage, out status) ||
            !GameWorld.IsSolo(memory, storage)) throw new InvalidOperationException("Sem mundo solo compatível.");
        if (!LocalPlayer.TryGetComponents(memory, storage, out _, out _, out _, out _, out var controller) ||
            !memory.TryRead(controller + GameProfile.ControllerPlayerState, out ulong state) ||
            !memory.TryRead(state + GameProfile.PlayerStateInventoryData, out ulong inventory) ||
            !memory.TryRead(inventory + GameProfile.PlayerInventoryCurrentWeight, out float weight) ||
            !memory.TryRead(inventory + GameProfile.PlayerInventoryMaximumWeight, out float maximum) ||
            !memory.TryRead(inventory + GameProfile.PlayerInventoryCachedMaximumWeight, out float cached))
            throw new InvalidOperationException("Inventário indisponível.");
        if (!memory.TryRead(inventory + GameProfile.PlayerInventoryCurrentWeight, out WeightReading reading) ||
            reading != new WeightReading(weight, maximum, cached)) throw new Exception("Leitura de peso inconsistente.");
        bool sameOwner = memory.TryRead(state + GameProfile.PlayerStateUserId, out Guid player) && player != Guid.Empty &&
            memory.TryRead(inventory + GameProfile.PlayerInventoryOwnerId, out Guid owner) && player == owner;
        Console.WriteLine($"Peso={weight} Limite={maximum} Cache={cached} Mesmo dono={sameOwner}");
        Console.WriteLine("Notificações presentes: " + OwnedFunctionResolver.TryFind(memory, "PalPlayerController",
            ["OnUpdateWeightInventory","OnFixedWeightInventory"], out _));
    }
}

internal sealed class WeightSmoke : IWeightAccess
{
    private WeightReading data = new(715, 400, 420);
    private int writes, notifications;
    private bool failCache, failNotify, heavy = true;

    public bool Read(out WeightReading reading) { reading = data; return true; }
    public bool Write(bool cache, float expected, float value)
    {
        if (cache && failCache) return false;
        if (expected != (cache ? data.Cached : data.Maximum)) throw new Exception("Stale weight overwrite");
        data = cache ? data with { Cached = value } : data with { Maximum = value };
        writes++;
        return true;
    }

    public bool Notify(bool clearOverload)
    {
        notifications++;
        if (failNotify) return false;
        heavy = data.Current > Math.Min(data.Maximum, data.Cached);
        if (clearOverload && heavy) throw new Exception("Premature movement update");
        return true;
    }

    internal static void Run()
    {
        static void Require(bool valid, string stage)
        {
            if (!valid) throw new Exception("Weight: " + stage);
        }
        var limits = new WeightMaintenance();
        var bag = new WeightSmoke();
        void Tick(bool active = true, long now = 0) => limits.Check(bag, active, now);
        Tick();
        Require(!bag.heavy && bag.data.Current == 715 && bag.writes == 2, "already overloaded");
        for (int i = 0; i < 500; i++) Tick();
        Require(bag.notifications == 1 && bag.writes == 2, "idle");
        bag.data = new(815, 550, 590);
        bag.heavy = true;
        Tick();
        Require(!bag.heavy && bag.data.Maximum > 815 && bag.data.Cached > 815, "capacity recalculated");
        bag.data = bag.data with { Cached = 630 };
        Tick();
        limits.Resync();
        Tick();
        Tick(false);
        Require(bag.heavy && bag.data == new WeightReading(815, 550, 630) && !limits.Pending, "latest values");
        Tick();
        bag.data = bag.data with { Maximum = 650 };
        Tick(false);
        Require(!limits.Pending && bag.data == new WeightReading(815, 650, 630), "game restored one field");
        bag.failCache = true;
        Tick();
        Require(bag.data.Maximum == 650 && !limits.Pending, "partial activation");
        bag.failCache = false;
        Tick();
        bag.failCache = true;
        Tick(false);
        Require(limits.Pending && bag.data.Maximum == 650, "restore retry pending");
        bag.failCache = false;
        Tick(false);
        Require(!limits.Pending && bag.data.Cached == 630, "restore retry complete");
        int previous = bag.notifications;
        bag.failNotify = true;
        Tick();
        Tick(true, 250);
        Require(bag.notifications == previous + 1 && limits.Status!.Contains("aguardando"), "sync cooldown");
        bag.failNotify = false;
        Tick(true, 3100);
        Require(!bag.heavy && bag.notifications == previous + 2, "sync retry");
        bag.data = bag.data with { Current = 1_200_000 };
        Tick();
        Require(bag.data.Maximum > bag.data.Current && !bag.heavy, "load above old ceiling");
        Tick(false);
        Require(bag.data == new WeightReading(1_200_000, 650, 630), "large load restored");
        bag.data = bag.data with { Current = float.NaN };
        int writes = bag.writes;
        Tick();
        Require(writes == bag.writes && !limits.Pending, "invalid reading");
        bag.data = new(150, 380, 390);
        Tick();
        limits.Clear();
        bag.data = new(200, 600, 670);
        for (int i=0; i<100; i++) { Tick(); Tick(false); }
        Require(bag.data == new WeightReading(200, 600, 670) && !limits.Pending, "new inventory and toggles");
        Console.WriteLine("Weight recalculation, overload, cache, rollback, retry, large load, invalid data and 100 toggles OK");
    }
}
