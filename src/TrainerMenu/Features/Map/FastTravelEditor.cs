using System.Globalization;
using System.Numerics;

namespace TrainerMenuExternal;

internal sealed record FastTravelDestination(string Id, string GuidText, ulong PointAddress, Vector3 Position, ulong World)
{
    internal int NameNumber { get; init; }
    public override string ToString() => $"{Id}  •  {GuidText}";
}

internal sealed class FastTravelEditor
{
    internal const int SlotsPerChunk = GameObjectRegistry.SlotsPerChunk;
    internal const int ObjectSlotSize = GameObjectRegistry.SlotSize;
    private const int ProcessEventVtableIndex = 0x4C;
    private const ulong ClassSuperStruct = 0x40;
    private const uint ClassDefaultOrArchetype = 0x30;
    private const ulong PointPosition = 0x50; // PalLocationPointStatic.Location
    private const ulong PointLocationId = 0x70;
    private const ulong PointFastTravelId = 0x84;

    private readonly Dictionary<MemoryReader, (ulong GetLocationPoint, ulong RequestFastTravel)> _functionCache = [];
    private readonly Dictionary<(ulong ClassAddress, uint ExpectedName), bool> _classCache = [];
    internal void ClearClassCache() => _classCache.Clear();

    public string Status { get; internal set; } = "Abra o mapa do jogo e atualize os destinos.";

    public bool TryListDestinations(MemoryReader memory, ulong worldStorage,
        out IReadOnlyList<FastTravelDestination> destinations)
    {
        destinations = [];
        if (!IsSupportedSoloWorld(memory, worldStorage, out var status))
        {
            Status = status;
            return false;
        }
        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world))
        {
            Status = "O mundo mudou durante a leitura dos ícones.";
            return false;
        }

        if (!TryResolveFunctions(memory, out var getLocationPoint, out _, out status))
        {
            Status = status;
            return false;
        }

        if (!FNameReader.TryFindNameIndices(memory, ["PalUIWorldMapIcon", "PalLocationPointFastTravel"], out var names))
        {
            Status = "O SDK deste build não reconhece os ícones de viagem rápida.";
            return false;
        }

        if (!TryGetRegistry(memory, out var chunkList, out var count, out _))
        {
            Status = "Não foi possível ler a lista de objetos do jogo.";
            return false;
        }

        _classCache.Clear();
        var found = new Dictionary<string, FastTravelDestination>(StringComparer.OrdinalIgnoreCase);
        var header = new byte[0x28];
        for (var first = 0; first < count; first += SlotsPerChunk)
        {
            var slots = Math.Min(SlotsPerChunk, count - first);
            var entries = new byte[slots * ObjectSlotSize];
            if (!memory.TryRead(chunkList + (ulong)(first / SlotsPerChunk) * sizeof(ulong), out ulong chunk) ||
                !Addressing.IsPlausible(chunk) || !memory.TryReadBlock(chunk, entries))
            {
                Status = "A lista de objetos mudou durante a leitura. Atualize novamente.";
                return false;
            }

            for (var index = 0; index < slots; index++)
            {
                var objectAddress = BitConverter.ToUInt64(entries, index * ObjectSlotSize);
                if (!Addressing.IsPlausible(objectAddress) || !memory.TryReadBlock(objectAddress, header) ||
                    BitConverter.ToInt32(header, 0x0C) != first + index ||
                    (BitConverter.ToUInt32(header, 8) & ClassDefaultOrArchetype) != 0)
                    continue;

                var classAddress = BitConverter.ToUInt64(header, 0x10);
                if (!IsClassOrChildOf(memory, classAddress, names["PalUIWorldMapIcon"]))
                    continue;

                if (!TryCallFunction(memory, objectAddress, getLocationPoint, new byte[8], out var pointResult) ||
                    pointResult.Length < 8)
                    continue;
                var point = BitConverter.ToUInt64(pointResult, 0);
                if (!Addressing.IsPlausible(point) ||
                    !IsClassOrChildOf(memory, ReadClassPointer(memory, point), names["PalLocationPointFastTravel"]))
                    continue;

                if (!TryReadGuid(memory, point + PointLocationId, out var guid) || guid == Guid.Empty)
                    continue;

                if (!memory.TryRead(point + PointFastTravelId, out uint pointNameIndex) ||
                    !FNameReader.TryReadName(memory, pointNameIndex, out var name) || string.IsNullOrWhiteSpace(name))
                    name = "Viagem rápida";

                var guidText = guid.ToString("D", CultureInfo.InvariantCulture);
                var position = ReadPointPosition(memory, point);
                int number = 0;
                if (name.StartsWith("WorldTree_", StringComparison.OrdinalIgnoreCase) &&
                    !memory.TryRead(point + PointFastTravelId + sizeof(uint), out number))
                    number = -1;
                found.TryAdd(guidText, new FastTravelDestination(name, guidText, point, position, world)
                    { NameNumber = number });
            }
        }

        if (!memory.TryRead(worldStorage, out ulong currentWorld) || currentWorld != world)
        {
            Status = "O mundo mudou durante a leitura dos destinos. Atualize a lista.";
            return false;
        }

        var sorted = found.Values
            .OrderBy(item => item.Id, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(item => item.GuidText, StringComparer.OrdinalIgnoreCase)
            .ToArray();
        destinations = sorted;
        Status = sorted.Length == 0
            ? "Nenhum ícone de viagem rápida foi encontrado. Abra o mapa (M) e atualize a lista."
            : $"{sorted.Length} destino(s) lido(s) dos ícones ativos do mapa.";
        return sorted.Length > 0;
    }

    public bool RequestTravel(MemoryReader memory, ulong worldStorage, ulong controller,
        FastTravelDestination destination)
    {
        if (!IsSupportedSoloWorld(memory, worldStorage, out var status))
        {
            Status = status;
            return false;
        }

        if (!memory.TryRead(worldStorage, out ulong world) || world != destination.World ||
            !Addressing.IsPlausible(controller) || !Addressing.IsPlausible(destination.PointAddress) ||
            !TryReadGuid(memory, destination.PointAddress + PointLocationId, out var currentGuid) ||
            !Guid.TryParse(destination.GuidText, out var selectedGuid) || currentGuid != selectedGuid)
        {
            Status = "Esse destino expirou. Abra o mapa e atualize a lista antes de viajar.";
            return false;
        }

        if (!TryResolveFunctions(memory, out _, out var requestFastTravel, out status))
        {
            Status = status;
            return false;
        }

        var parameters = selectedGuid.ToByteArray();
        if (!TryCallFunction(memory, controller, requestFastTravel, parameters, out _))
        {
            Status = "O jogo não aceitou o pedido de viagem rápida.";
            return false;
        }

        Status = $"Pedido de viagem enviado para {destination.Id}. O jogo aplica as próprias regras do destino.";
        return true;
    }

    private bool TryResolveFunctions(MemoryReader memory, out ulong getLocationPoint,
        out ulong requestFastTravel, out string status)
    {
        getLocationPoint = requestFastTravel = 0;
        if (_functionCache.TryGetValue(memory, out var cached))
        {
            getLocationPoint = cached.GetLocationPoint;
            requestFastTravel = cached.RequestFastTravel;
            status = string.Empty;
            return true;
        }

        if (!GameObjectRegistry.IsSupportedExecutable(memory))
        {
            status = "O executável não corresponde ao perfil Palworld Steam 27405241.";
            return false;
        }
        if (!FNameReader.TryFindNameIndices(memory,
                ["Function", "GetLocationPoint", "RequestFastTravel_ToServer", "PalUIWorldMapIcon", "PalPlayerController"],
                out var names))
        {
            status = "Não foi possível resolver os nomes das funções de viagem rápida nesta build.";
            return false;
        }
        NativeFunctionLookup.Signature[] signatures =
        [
            new(names["PalUIWorldMapIcon"], names["GetLocationPoint"], 8),
            new(names["PalPlayerController"], names["RequestFastTravel_ToServer"], 16)
        ];
        if (!NativeFunctionLookup.TryFind(memory, names["Function"], signatures, out var functions))
        {
            status = "Não foi possível validar as funções de viagem rápida desta build.";
            return false;
        }

        getLocationPoint = functions[0];
        requestFastTravel = functions[1];
        _functionCache.Clear();
        _functionCache[memory] = (getLocationPoint, requestFastTravel);
        status = string.Empty;
        return true;
    }

    private static bool IsSupportedSoloWorld(MemoryReader memory, ulong worldStorage, out string status)
    {
        if (GameObjectRegistry.IsSupportedExecutable(memory) &&
            memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
            memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) && netDriver == 0)
        {
            status = string.Empty;
            return true;
        }

        status = "A viagem rápida pelo trainer está disponível somente no build validado e em mundo solo.";
        return false;
    }

    internal static bool TryGetRegistry(MemoryReader memory, out ulong chunkList, out int count, out int chunks)
        => GameObjectRegistry.TryGetRegistry(memory, out chunkList, out count, out chunks);

    internal bool IsClassOrChildOf(MemoryReader memory, ulong classAddress, uint expectedName)
    {
        if (!Addressing.IsPlausible(classAddress))
            return false;
        var cacheKey = (classAddress, expectedName);
        if (_classCache.TryGetValue(cacheKey, out var cached))
            return cached;

        var current = classAddress;
        var found = false;
        for (var depth = 0; depth < 16 && Addressing.IsPlausible(current); depth++)
        {
            if (!memory.TryRead(current + 0x18, out uint nameId))
                break;
            if (nameId == expectedName)
            {
                found = true;
                break;
            }
            if (!memory.TryRead(current + ClassSuperStruct, out current))
                break;
        }

        _classCache[cacheKey] = found;
        return found;
    }

    private static ulong ReadClassPointer(MemoryReader memory, ulong objectAddress) =>
        memory.TryRead(objectAddress + 0x10, out ulong classAddress) ? classAddress : 0;

    private static Vector3 ReadPointPosition(MemoryReader memory, ulong point)
    {
        var bytes = new byte[24];
        if (!memory.TryReadBlock(point + PointPosition, bytes))
            return Vector3.Zero;
        var position = new Vector3((float)BitConverter.ToDouble(bytes, 0),
            (float)BitConverter.ToDouble(bytes, 8), (float)BitConverter.ToDouble(bytes, 16));
        return float.IsFinite(position.X) && float.IsFinite(position.Y) && float.IsFinite(position.Z)
            ? position : Vector3.Zero;
    }

    private static bool TryReadGuid(MemoryReader memory, ulong address, out Guid guid)
    {
        guid = Guid.Empty;
        var bytes = new byte[16];
        if (!memory.TryReadBlock(address, bytes))
            return false;
        guid = new Guid(bytes);
        return true;
    }

    internal static bool TryCallFunction(MemoryReader memory, ulong objectAddress, ulong functionAddress,
        byte[] parameters, out byte[] result)
    {
        result = [];
        if (!Addressing.IsPlausible(objectAddress) ||
            !memory.TryRead(objectAddress, out ulong vtable) || !Addressing.IsPlausible(vtable) ||
            !memory.TryRead(vtable + (ulong)ProcessEventVtableIndex * sizeof(ulong), out ulong processEvent) ||
            processEvent < memory.ModuleBase || processEvent >= memory.ModuleBase + (ulong)memory.ModuleSize)
            return false;
        return memory.TryCallProcessEvent(objectAddress, functionAddress, processEvent, parameters, out result);
    }
}
