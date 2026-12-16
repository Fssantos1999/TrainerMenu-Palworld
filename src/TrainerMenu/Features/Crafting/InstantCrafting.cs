namespace TrainerMenuExternal;

internal sealed class InstantCrafting
{
    // Steam build 27199634. Vtables were read from the loaded UE4SS objects;
    // member offsets are from this build's UE4SS SDK headers.
    private const ulong MapObjectModelVtable = 0x71EEE40;
    private const ulong ConvertItemModelVtable = 0x71A28D0;
    private const ulong WorkeeModuleVtable = 0x7232698;
    private const ulong WorkProgressVtable = 0x74CFDA0;

    private const ulong Outer = 0x20;
    private const ulong ConcreteModel = 0x238;
    private const ulong WorkeeModuleCache = 0x210;
    private const ulong TargetWork = 0x40;
    private const ulong PendingProducts = 0x2B0;
    private const ulong IsWorkable = 0x2E8;
    private const ulong WorkSpeedAdditionalRate = 0x300;
    private const ulong AutoWorkSelfAmountBySec = 0x408;
    private const ulong CachedOwnerMapObjectConcreteModel = 0x3A0;
    private const float FastRate = 1_000_000f;
    private const long ScanIntervalMs = 5_000;

    private readonly record struct GameObject(ulong Address, ulong Vtable, int Index);
    private readonly record struct Station(GameObject Model, GameObject Converter, GameObject Workee,
        GameObject WorkProgress, ulong Manager, float OriginalConverterRate, float OriginalAutoWorkRate);
    private readonly record struct StationState(GameObject Model, GameObject Converter, GameObject Workee,
        GameObject WorkProgress, ulong Manager, float ConverterRate, float AutoWorkRate,
        int PendingProducts, byte IsWorkable);

    private readonly Dictionary<ulong, Station> _stations = new();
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
        if (!IsSolo(memory, worldStorage, out var world))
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
            if (!SameObject(memory, saved.Model) ||
                !TryReadStation(memory, saved.Model, world, out var current) ||
                current.Converter != saved.Converter)
            {
                _stations.Remove(address);
                continue;
            }

            var station = saved;
            if (current.WorkProgress != station.WorkProgress || current.Workee != station.Workee)
            {
                station = station with
                {
                    Workee = current.Workee,
                    WorkProgress = current.WorkProgress,
                    OriginalAutoWorkRate = current.AutoWorkRate
                };
                _stations[address] = station;
            }

            found++;
            if (current.ConverterRate != FastRate)
            {
                if (!IsRate(current.ConverterRate) ||
                    !memory.TryWrite(station.Converter.Address + WorkSpeedAdditionalRate, FastRate))
                {
                    failed++;
                    continue;
                }
            }

            if (current.PendingProducts <= 0 || current.IsWorkable != 1)
                continue;

            if (current.AutoWorkRate != FastRate)
            {
                if (!IsRate(current.AutoWorkRate) ||
                    !memory.TryWrite(station.WorkProgress.Address + AutoWorkSelfAmountBySec, FastRate))
                {
                    failed++;
                    continue;
                }
            }
        }

        Status = failed > 0 ? "Não foi possível acelerar todas as bancadas." :
            found > 0 ? $"Fabricação instantânea ativa em {found} estações." :
            "Aguardando uma bancada de fabricação carregada.";
    }

    public void Reset(MemoryReader memory)
    {
        var restored = true;
        if (!memory.HasExited)
        {
            foreach (var station in _stations.Values)
            {
                if (!SameObject(memory, station.Model) || !SameObject(memory, station.Converter) ||
                    !TryReadStation(memory, station.Model, _world, out var current) ||
                    current.Converter != station.Converter)
                    continue;

                restored &= RestoreRate(memory, station.Converter.Address + WorkSpeedAdditionalRate,
                    station.OriginalConverterRate);
                if (current.WorkProgress == station.WorkProgress &&
                    SameObject(memory, station.WorkProgress) &&
                    memory.TryRead(station.WorkProgress.Address + CachedOwnerMapObjectConcreteModel, out ulong owner) &&
                    owner == station.Converter.Address)
                    restored &= RestoreRate(memory, station.WorkProgress.Address + AutoWorkSelfAmountBySec,
                        station.OriginalAutoWorkRate);
            }
        }

        _recipes.Reset(memory);
        Status = !restored ? "Reinicie o Palworld para restaurar a velocidade original." : _recipes.Status;
        _stations.Clear();
        _world = 0;
        _nextScan = 0;
        _requested = false;
    }

    private void DiscoverStations(MemoryReader memory, ulong world)
    {
        if (!GameObjectRegistry.TryFind(memory, MapObjectModelVtable, 0, out var candidates, out _))
            return;

        foreach (var address in candidates)
        {
            if (!TryReadObject(memory, address, MapObjectModelVtable, out var model) ||
                !TryReadStation(memory, model, world, out var current))
                continue;

            if (_stations.TryGetValue(current.Converter.Address, out var previous) &&
                SameObject(memory, previous.Converter) && previous.WorkProgress == current.WorkProgress &&
                previous.Workee == current.Workee)
                continue;

            _stations[current.Converter.Address] = new Station(current.Model, current.Converter, current.Workee,
                current.WorkProgress, current.Manager, current.ConverterRate, current.AutoWorkRate);
        }

        foreach (var (address, station) in _stations.ToArray())
            if (!SameObject(memory, station.Model) || !SameObject(memory, station.Converter))
                _stations.Remove(address);
    }

    private static bool TryReadStation(MemoryReader memory, GameObject model, ulong world, out StationState state)
    {
        state = default;
        if (!SameObject(memory, model) ||
            !memory.TryRead(model.Address + Outer, out ulong manager) || !Addressing.IsPlausible(manager) ||
            !memory.TryRead(manager + Outer, out ulong managerWorld) || managerWorld != world ||
            !memory.TryRead(model.Address + ConcreteModel, out ulong converterAddress) ||
            !TryReadObject(memory, converterAddress, ConvertItemModelVtable, out var converter) ||
            !memory.TryRead(converterAddress + Outer, out ulong converterManager) || converterManager != manager ||
            !memory.TryRead(converterAddress + WorkeeModuleCache, out ulong workeeAddress) ||
            !TryReadObject(memory, workeeAddress, WorkeeModuleVtable, out var workee) ||
            !memory.TryRead(workeeAddress + TargetWork, out ulong workAddress) ||
            !TryReadObject(memory, workAddress, WorkProgressVtable, out var workProgress) ||
            !memory.TryRead(workAddress + CachedOwnerMapObjectConcreteModel, out ulong workOwner) ||
            workOwner != converterAddress ||
            !memory.TryRead(converterAddress + WorkSpeedAdditionalRate, out float converterRate) ||
            !IsRate(converterRate) ||
            !memory.TryRead(converterAddress + PendingProducts, out int pendingProducts) || pendingProducts < 0 ||
            !memory.TryRead(converterAddress + IsWorkable, out byte isWorkable) || isWorkable > 1 ||
            !memory.TryRead(workAddress + AutoWorkSelfAmountBySec, out float autoWorkRate) || !IsRate(autoWorkRate))
            return false;

        state = new StationState(model, converter, workee, workProgress, manager, converterRate,
            autoWorkRate, pendingProducts, isWorkable);
        return true;
    }

    private static bool IsSolo(MemoryReader memory, ulong storage, out ulong world) =>
        memory.TryRead(storage, out world) && Addressing.IsPlausible(world) &&
        memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) && driver == 0;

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
