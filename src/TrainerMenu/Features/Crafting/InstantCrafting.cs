namespace TrainerMenuExternal;

internal sealed class InstantCrafting
{
    // Steam 1.0.5. Use the station's existing automatic-work mechanism.
    private const ulong ConverterVtable = 0x75B8118;
    private const ulong ModelVtable = 0x757C0B8;
    private const ulong WorkVtable = 0x78847B8;
    private const ulong Outer = 0x20;
    private const ulong ConverterRate = 0xE8;
    private const ulong ActorModel = 0x390;
    private const ulong ConcreteModel = 0x238;
    private const ulong WorkeeModule = 0x210;
    private const ulong TargetWork = 0x40;
    private const ulong WorkOwner = 0x390;
    private const ulong WorkRate = 0x3F8;
    private const ulong PendingProducts = 0x29C;
    private const ulong IsWorkable = 0x2A0;
    private const float FastRate = 1_000_000f;
    private const long ScanIntervalMs = 5_000;

    private readonly record struct GameObject(ulong Address, ulong Vtable, int Index);
    private readonly record struct Station(GameObject Component, ulong Actor, float OriginalRate);
    private readonly record struct Work(GameObject Progress, ulong Model, float OriginalRate);
    private readonly Dictionary<ulong, Station> _stations = new();
    private readonly Dictionary<ulong, Work> _work = new();
    private readonly FreeCrafting _recipes = new(fast: true);
    private ulong _world;
    private long _nextScan;
    private bool _requested;
    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, bool enabled)
    {
        if (!enabled)
        {
            if (_requested)
                Reset(memory);
            return;
        }

        _requested = true;
        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0)
        {
            Reset(memory);
            Status ??= "Fabricação instantânea requer mundo solo.";
            return;
        }

        if (_world != 0 && _world != world)
        {
            Reset(memory);
            if (Status is not null)
                return;
            _requested = true;
        }

        _world = world;
        _recipes.Update(memory, worldStorage, true);
        var now = Environment.TickCount64;
        if (now >= _nextScan)
        {
            _nextScan = now + ScanIntervalMs;
            DiscoverStations(memory, world);
        }

        var found = 0;
        var failed = 0;
        foreach (var (address, saved) in _stations.ToArray())
        {
            if (!SameObject(memory, saved.Component))
            {
                _stations.Remove(address);
                continue;
            }

            if (!TryReadStation(memory, saved.Component, world, out var actor, out var work, out var model) ||
                !memory.TryRead(saved.Component.Address + ConverterRate, out float currentRate) ||
                !IsRate(currentRate))
                continue;

            found++;
            if (currentRate != FastRate)
            {
                if (!memory.TryWrite(saved.Component.Address + ConverterRate, FastRate))
                {
                    failed++;
                    continue;
                }
                _stations[address] = new Station(saved.Component, actor, currentRate);
            }

            if (!memory.TryRead(model + PendingProducts, out int remaining) || remaining <= 0 ||
                !memory.TryRead(model + IsWorkable, out byte workable) || workable != 1 ||
                !memory.TryRead(work.Address + WorkRate, out float actual) || !IsRate(actual))
                continue;

            if (_work.TryGetValue(work.Address, out var recorded) && recorded.Progress != work)
                _work.Remove(work.Address);

            if (actual == FastRate)
            {
                _work.TryAdd(work.Address, new Work(work, model, _stations[address].OriginalRate));
                continue;
            }

            if (memory.TryWrite(work.Address + WorkRate, FastRate))
                _work[work.Address] = new Work(work, model, actual);
            else
                failed++;
        }

        Status = failed > 0 ? "Não foi possível acelerar todas as bancadas." :
            found > 0 ? $"Fabricação automática ativa em {found} estações." :
            "Aguardando uma bancada de fabricação carregada.";
    }

    public void Reset(MemoryReader memory)
    {
        var restored = true;
        if (!memory.HasExited)
        {
            foreach (var station in _stations.Values)
            {
                if (!SameObject(memory, station.Component) ||
                    !memory.TryRead(station.Component.Address + Outer, out ulong actor) || actor != station.Actor)
                    continue;

                restored &= RestoreRate(memory, station.Component.Address + ConverterRate, station.OriginalRate);
                if (TryReadStation(memory, station.Component, _world, out _, out var work, out _) &&
                    !_work.ContainsKey(work.Address))
                    restored &= RestoreRate(memory, work.Address + WorkRate, station.OriginalRate);
            }

            foreach (var work in _work.Values)
                if (SameObject(memory, work.Progress) &&
                    memory.TryRead(work.Progress.Address + WorkOwner, out ulong owner) && owner == work.Model)
                    restored &= RestoreRate(memory, work.Progress.Address + WorkRate, work.OriginalRate);
        }

        _recipes.Reset(memory);
        Status = restored ? _recipes.Status : "Reinicie o Palworld para restaurar a velocidade original.";
        _stations.Clear();
        _work.Clear();
        _world = 0;
        _nextScan = 0;
        _requested = false;
    }

    private void DiscoverStations(MemoryReader memory, ulong world)
    {
        if (!GameObjectRegistry.TryFind(memory, ConverterVtable, 0, out var candidates, out _))
            return;

        foreach (var address in candidates)
            if (TryReadObject(memory, address, ConverterVtable, out var component) &&
                TryReadStation(memory, component, world, out var actor, out _, out _) &&
                memory.TryRead(address + ConverterRate, out float rate) && IsRate(rate) && rate != FastRate &&
                (!_stations.TryGetValue(address, out var station) || station.Component != component))
                _stations[address] = new Station(component, actor, rate);

        foreach (var (address, work) in _work.ToArray())
            if (!SameObject(memory, work.Progress))
                _work.Remove(address);
    }

    private static bool TryReadStation(MemoryReader memory, GameObject component, ulong world, out ulong actor,
        out GameObject work, out ulong model)
    {
        actor = model = 0;
        work = default;
        return memory.TryRead(component.Address + Outer, out actor) && BelongsToWorld(memory, actor, world) &&
            memory.TryRead(actor + ActorModel, out ulong mapObject) && Addressing.IsPlausible(mapObject) &&
            memory.TryRead(mapObject + ConcreteModel, out model) &&
            TryReadObject(memory, model, ModelVtable, out _) &&
            memory.TryRead(model + WorkeeModule, out ulong module) && Addressing.IsPlausible(module) &&
            memory.TryRead(module + TargetWork, out ulong progress) &&
            TryReadObject(memory, progress, WorkVtable, out work) &&
            memory.TryRead(progress + WorkOwner, out ulong owner) && owner == model;
    }

    private static bool BelongsToWorld(MemoryReader memory, ulong actor, ulong world)
    {
        var owner = actor;
        for (var depth = 0; depth < 8; depth++)
        {
            if (owner == world)
                return true;
            if (!Addressing.IsPlausible(owner) || !memory.TryRead(owner + Outer, out owner))
                return false;
        }
        return false;
    }

    private static bool TryReadObject(MemoryReader memory, ulong address, ulong vtableOffset, out GameObject obj)
    {
        obj = default;
        if (!Addressing.IsPlausible(address) || !memory.TryRead(address, out ulong vtable) ||
            vtable != memory.ModuleBase + vtableOffset || !memory.TryRead(address + 12, out int index) || index < 0)
            return false;

        obj = new GameObject(address, vtable, index);
        return true;
    }

    private static bool SameObject(MemoryReader memory, GameObject obj) =>
        memory.TryRead(obj.Address, out ulong vtable) && vtable == obj.Vtable &&
        memory.TryRead(obj.Address + 12, out int index) && index == obj.Index;

    private static bool IsRate(float rate) => float.IsFinite(rate) && rate is >= 0f and <= FastRate;

    private static bool RestoreRate(MemoryReader memory, ulong address, float original) =>
        memory.TryRead(address, out float current) && (current != FastRate || memory.TryWrite(address, original));
}
