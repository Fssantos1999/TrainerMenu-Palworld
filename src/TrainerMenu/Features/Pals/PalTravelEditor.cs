using System.Numerics;

namespace TrainerMenuExternal;

internal sealed record PalTravelTarget(string Name, ulong Actor, ulong Individual, Guid Instance,
    ulong World, uint Species, byte Level, double Distance)
{
    public override string ToString() => $"{Name}   ·   Nv. {Level}   ·   {Distance:N0} m";
}

internal sealed class PalTravelEditor
{
    private const ulong RootComponent = 0x198;
    private const ulong AttachParent = 0xB0;
    private const ulong RelativeLocation = 0x128;
    private const ulong RelativeRotation = 0x140;
    private const ulong OwningWorld = 0xB8;
    private const ulong IndividualInstanceGuid = GameProfile.IndividualInstanceGuid;
    private const ulong SaveLevel = 0x20;
    private const ulong SaveHealth = 0x78;
    private const ulong SaveOwner = 0xC0;
    private const float ResourcePositionTolerance = 300f;
    private const int TeleportParameterSize = 49;
    private static readonly int[] CatalogArrivalOffsets = [180, 420, 700];
    private readonly FastTravelEditor _classResolver = new();
    private ulong _teleport;
    private uint _monsterClass;
    private ulong _listedWorld;

    public string Status { get; set; } = "Atualize a lista para ver os Pals selvagens carregados.";

    public IReadOnlyList<PalTravelTarget> List(MemoryReader memory, ulong worldStorage, ulong player)
    {
        _teleport = _listedWorld = 0;
        _classResolver.ClearClassCache();
        if (!TryGetSoloWorld(memory, worldStorage, out var world) ||
            !TryReadRoot(memory, player, out _, out var origin))
        {
            Status = "Carregue o personagem em um mundo solo no Palworld Steam build 27405241.";
            return [];
        }

        if (!FNameReader.TryFindNameIndices(memory, ["Function", "Actor", "PalMonsterCharacter", "K2_TeleportTo"], out var ids) ||
            !FastTravelEditor.TryGetRegistry(memory, out var chunks, out var count, out _))
        {
            Status = "Não foi possível localizar a lista de Pals ou a função de teleporte.";
            return [];
        }

        _monsterClass = ids["PalMonsterCharacter"];
        var found = new List<PalTravelTarget>();
        var header = new byte[0x28];
        var teleport = 0UL;
        const int chunkSize = FastTravelEditor.SlotsPerChunk;
        const int slotSize = FastTravelEditor.ObjectSlotSize;
        for (var first = 0; first < count; first += chunkSize)
        {
            var slots = Math.Min(chunkSize, count - first);
            var entries = new byte[slots * slotSize];
            if (!memory.TryRead(chunks + (ulong)(first / chunkSize) * 8, out ulong chunk) ||
                !memory.TryReadBlock(chunk, entries))
            {
                Status = "A lista de objetos mudou durante a leitura. Atualize novamente.";
                return [];
            }

            for (var slot = 0; slot < slots; slot++)
            {
                var actor = BitConverter.ToUInt64(entries, slot * slotSize);
                if (!Addressing.IsPlausible(actor) || !memory.TryReadBlock(actor, header) ||
                    BitConverter.ToInt32(header, 0x0C) != first + slot)
                    continue;

                var type = BitConverter.ToUInt64(header, 0x10);
                var outer = BitConverter.ToUInt64(header, 0x20);
                if (BitConverter.ToUInt32(header, 0x18) == ids["K2_TeleportTo"] &&
                    memory.TryRead(type + 0x18, out uint kind) && kind == ids["Function"] &&
                    memory.TryRead(outer + 0x18, out uint owner) && owner == ids["Actor"])
                {
                    teleport = actor;
                    continue;
                }

                if (!IsMonster(memory, type) || !TryReadPal(memory, actor, world, out var pal) ||
                    !FNameReader.TryReadName(memory, pal.Species, out var name) || string.IsNullOrWhiteSpace(name))
                    continue;

                var delta = pal.Position - origin;
                found.Add(new PalTravelTarget(name, actor, pal.Individual, pal.Instance, world, pal.Species, pal.Level,
                    Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y + delta.Z * delta.Z) / 100));
            }
        }

        if (teleport == 0 || !TryGetSoloWorld(memory, worldStorage, out var currentWorld) || currentWorld != world)
        {
            Status = "O teleporte está indisponível. Carregue o mundo e atualize a lista.";
            return [];
        }
        _teleport = teleport;
        _listedWorld = world;
        Status = found.Count == 0 ? "Nenhum Pal selvagem carregado." : $"{found.Count} Pal(s) selvagem(ns) carregado(s).";
        return found.OrderBy(pal => pal.Distance).ToArray();
    }

    public bool Teleport(MemoryReader memory, ulong worldStorage, ulong player, PalTravelTarget target)
    {
        if (_teleport == 0 || !TryGetSoloWorld(memory, worldStorage, out var world) ||
            world != _listedWorld || target.World != world ||
            !memory.TryRead(target.Actor + 0x10, out ulong type) || !IsMonster(memory, type) ||
            !TryReadPal(memory, target.Actor, world, out var pal) ||
            pal.Individual != target.Individual || pal.Species != target.Species || pal.Instance != target.Instance)
        {
            Status = "O Pal selecionado saiu da lista de alvos válidos. Atualize a lista.";
            return false;
        }

        if (!TryReadRoot(memory, player, out var root, out var origin) ||
            !memory.TryRead(root + RelativeRotation, out Coordinates rotation) || !rotation.IsValid)
        {
            Status = "O personagem não está disponível para teleportar.";
            return false;
        }

        var delta = origin - pal.Position;
        var distance = Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
        var x = distance > 1 ? delta.X / distance : 1;
        var y = distance > 1 ? delta.Y / distance : 0;
        var destination = new Coordinates(pal.Position.X + x * 400, pal.Position.Y + y * 400, pal.Position.Z + 80);
        var parameters = new byte[49];
        System.Runtime.InteropServices.MemoryMarshal.Write(parameters.AsSpan(0, 24), in destination);
        System.Runtime.InteropServices.MemoryMarshal.Write(parameters.AsSpan(24, 24), in rotation);
        if (!FastTravelEditor.TryCallFunction(memory, player, _teleport, parameters, out var result) || result[48] == 0)
        {
            Status = "O jogo recusou o destino ou não confirmou o teleporte.";
            return false;
        }
        Status = $"Teleporte concluído para perto de {target.Name}.";
        return true;
    }

    public bool TeleportToResource(MemoryReader memory, ulong worldStorage, ulong player, EspMarker target)
    {
        if (target.Kind != EspMarkerKind.Resource || !Addressing.IsPlausible(target.Actor) ||
            !TryGetSoloWorld(memory, worldStorage, out var world) || world != target.World ||
            !memory.TryRead(target.Actor + 0x10, out ulong type) ||
            !FNameReader.TryFindNameIndices(memory, ["PalMapObjectSpawnerBase", "Function", "Actor", "K2_TeleportTo"], out var ids) ||
            !WorldEspLocator.TryGetResourceClassName(memory, type, ids["PalMapObjectSpawnerBase"], _classResolver,
                new Dictionary<ulong, string>(), ResourceEspCatalog.ClassNames, out var resourceName) ||
            !WorldEspLocator.TryReadActorPosition(memory, target.Actor, world, out var resourcePosition))
        {
            Status = "O nó de minério saiu do mundo carregado. Atualize o minimapa antes de teleportar.";
            return false;
        }

        if (!MinimapSurface.IsValidPosition(resourcePosition) ||
            !MatchesSelectedResource(target.Label, target.Position, resourceName, resourcePosition))
        {
            Status = "O marcador do minério ficou desatualizado ou foi substituído. Atualize os destinos e selecione o ponto novamente.";
            return false;
        }

        if (!TryResolveTeleportFunction(memory, ids, out var teleport))
        {
            Status = "Não foi possível localizar a função nativa de teleporte do jogo.";
            return false;
        }

        if (!TryGetSoloWorld(memory, worldStorage, out var currentWorld) || currentWorld != target.World ||
            !memory.TryRead(target.Actor + 0x10, out type) ||
            !WorldEspLocator.TryGetResourceClassName(memory, type, ids["PalMapObjectSpawnerBase"], _classResolver,
                new Dictionary<ulong, string>(), ResourceEspCatalog.ClassNames, out resourceName) ||
            !WorldEspLocator.TryReadActorPosition(memory, target.Actor, currentWorld, out resourcePosition))
        {
            Status = "O nó de minério mudou durante a validação. Atualize o minimapa antes de teleportar.";
            return false;
        }

        if (!MinimapSurface.IsValidPosition(resourcePosition) ||
            !MatchesSelectedResource(target.Label, target.Position, resourceName, resourcePosition))
        {
            Status = "O marcador do minério mudou durante a validação. Atualize os destinos e selecione o ponto novamente.";
            return false;
        }

        if (!TryReadRoot(memory, player, out var root, out var origin) ||
            !MinimapSurface.IsValidPosition(new Vector3((float)origin.X, (float)origin.Y, (float)origin.Z)) ||
            !memory.TryRead(root + RelativeRotation, out Coordinates rotation) || !rotation.IsValid)
        {
            Status = "O personagem não está disponível para teleportar.";
            return false;
        }

        var delta = new Coordinates(origin.X - resourcePosition.X, origin.Y - resourcePosition.Y, origin.Z - resourcePosition.Z);
        var distance = Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y);
        var x = distance > 1 ? delta.X / distance : 1;
        var y = distance > 1 ? delta.Y / distance : 0;
        var destination = new Coordinates(resourcePosition.X + x * 450, resourcePosition.Y + y * 450,
            resourcePosition.Z + 100);
        var parameters = new byte[49];
        System.Runtime.InteropServices.MemoryMarshal.Write(parameters.AsSpan(0, 24), in destination);
        System.Runtime.InteropServices.MemoryMarshal.Write(parameters.AsSpan(24, 24), in rotation);
        if (!FastTravelEditor.TryCallFunction(memory, player, teleport, parameters, out var result) || result[48] == 0)
        {
            Status = "O jogo recusou o destino ou não confirmou o teleporte.";
            return false;
        }
        Status = $"Teleporte concluído para perto de {resourceName}.";
        return true;
    }

    internal static bool MatchesSelectedResource(string selectedName, Vector3 selectedPosition,
        string currentName, Vector3 currentPosition) =>
        string.Equals(selectedName, currentName, StringComparison.OrdinalIgnoreCase) &&
        Vector3.DistanceSquared(selectedPosition, currentPosition) <= ResourcePositionTolerance * ResourcePositionTolerance;

    public bool TeleportToMapPoint(MemoryReader memory, ulong worldStorage, ulong player, ulong controller,
        Vector3 targetPosition, string targetName, ulong expectedWorld)
    {
        if (!MinimapSurface.IsValidPosition(targetPosition) || string.IsNullOrWhiteSpace(targetName) ||
            !TryGetSoloWorld(memory, worldStorage, out var world) || world != expectedWorld)
        {
            Status = "O ponto selecionado ou o mundo atual não é válido para teleporte.";
            return false;
        }

        if (!FNameReader.TryFindNameIndices(memory, ["Function", "Actor", "K2_TeleportTo"], out var ids) ||
            !TryResolveTeleportFunction(memory, ids, out var teleport))
        {
            Status = "Não foi possível localizar a função nativa de teleporte do jogo.";
            return false;
        }

        if (!TryGetSoloWorld(memory, worldStorage, out var currentWorld) || currentWorld != world)
        {
            Status = "O mundo mudou durante a validação. Atualize o mapa e tente novamente.";
            return false;
        }
        if (!TryReadRoot(memory, player, out var root, out var origin) ||
            !memory.TryRead(root + RelativeRotation, out Coordinates rotation) || !rotation.IsValid)
        {
            Status = "O personagem precisa estar a pé e fora de uma montaria para teleportar.";
            return false;
        }

        var missingAltitude = targetPosition.Z == 0;
        var arrivalZ = missingAltitude ? origin.Z : targetPosition.Z;
        var parameters = new byte[TeleportParameterSize];
        System.Runtime.InteropServices.MemoryMarshal.Write(parameters.AsSpan(24, 24), in rotation);
        foreach (var height in CatalogArrivalOffsets)
        {
            if (!TryGetSoloWorld(memory, worldStorage, out currentWorld) || currentWorld != expectedWorld ||
                !memory.TryRead(controller + GameProfile.ControllerAcknowledgedPawn, out ulong currentPawn) ||
                currentPawn != player ||
                !TryReadRoot(memory, player, out var currentRoot, out var before) || currentRoot != root)
            {
                Status = "O mundo ou o personagem mudou. Selecione o ponto novamente.";
                return false;
            }

            var destination = new Coordinates(targetPosition.X, targetPosition.Y, arrivalZ + height);
            if (!destination.IsValid)
                break;
            System.Runtime.InteropServices.MemoryMarshal.Write(parameters.AsSpan(0, 24), in destination);
            if (!FastTravelEditor.TryCallFunction(memory, player, teleport, parameters, out var result) ||
                result.Length < TeleportParameterSize)
            {
                Status = $"A chamada de teleporte não foi confirmada. {memory.LastProcessEventStatus}";
                return false;
            }

            if (!TryReadRoot(memory, player, out currentRoot, out var after) || currentRoot != root ||
                !TryGetSoloWorld(memory, worldStorage, out currentWorld) || currentWorld != expectedWorld)
            {
                Status = "Não foi possível confirmar a chegada. Confira a posição no jogo.";
                return false;
            }
            if (result[48] != 0 && IsNearDestination(after, destination))
            {
                Status = missingAltitude
                    ? $"Teleporte para {targetName} confirmado usando sua altura anterior como referência."
                    : $"Teleporte confirmado para perto de {targetName}.";
                return true;
            }
            var movement = after - before;
            if (result[48] != 0 || movement.X * movement.X + movement.Y * movement.Y + movement.Z * movement.Z > 100 * 100)
            {
                Status = "O jogo respondeu ao teleporte, mas a chegada ao ponto não foi confirmada.";
                return false;
            }
        }

        Status = "O jogo recusou as alturas próximas ao marcador. Selecione outro ponto.";
        return false;
    }

    private static bool IsNearDestination(Coordinates actual, Coordinates expected)
    {
        var difference = actual - expected;
        return difference.X * difference.X + difference.Y * difference.Y <= 300 * 300 &&
               Math.Abs(difference.Z) <= 700;
    }

    public static bool TryReadPosition(MemoryReader memory, ulong player, out System.Numerics.Vector3 position)
    {
        position = default;
        if (!TryReadRoot(memory, player, out _, out var coordinates)) return false;
        position = new System.Numerics.Vector3((float)coordinates.X, (float)coordinates.Y, (float)coordinates.Z);
        return float.IsFinite(position.LengthSquared()) && position.LengthSquared() < 1e14f;
    }

    private static bool TryResolveTeleportFunction(MemoryReader memory, IReadOnlyDictionary<string, uint> ids,
        out ulong function)
    {
        function = 0;
        if (!NativeFunctionLookup.TryFind(memory, ids["Function"],
                [new(ids["Actor"], ids["K2_TeleportTo"], TeleportParameterSize)], out var functions))
            return false;
        function = functions[0];
        return true;
    }

    private bool IsMonster(MemoryReader memory, ulong type) =>
        _classResolver.IsClassOrChildOf(memory, type, _monsterClass);

    private static bool TryGetSoloWorld(MemoryReader memory, ulong storage, out ulong world)
    {
        world = 0;
        return GameObjectRegistry.IsSupportedExecutable(memory) &&
            memory.TryRead(storage, out world) && Addressing.IsPlausible(world) &&
            memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) && driver == 0;
    }

    private static bool TryReadRoot(MemoryReader memory, ulong actor, out ulong root, out Coordinates position)
    {
        position = default;
        return memory.TryRead(actor + RootComponent, out root) && Addressing.IsPlausible(root) &&
            memory.TryRead(root + AttachParent, out ulong parent) && parent == 0 &&
            memory.TryRead(root + RelativeLocation, out position) && position.IsValid;
    }

    private static bool TryReadPal(MemoryReader memory, ulong actor, ulong world, out PalSnapshot pal)
    {
        pal = default;
        if (!memory.TryRead(actor + 0x20, out ulong level) || !Addressing.IsPlausible(level) ||
            !memory.TryRead(level + OwningWorld, out ulong ownerWorld) || ownerWorld != world ||
            !memory.TryRead(actor + GameProfile.CharacterParameterComponent, out ulong component) ||
            !memory.TryRead(component + GameProfile.ParameterIndividualParameter, out ulong individual) ||
            !Addressing.IsPlausible(individual))
            return false;

        var save = individual + GameProfile.IndividualSaveParameter;
        if (!memory.TryRead(save + SaveOwner, out Guid owner) || owner != Guid.Empty ||
            !memory.TryRead(save + SaveHealth, out long health) || health <= 0 ||
            !memory.TryRead(save, out uint species) || species == 0 ||
            !memory.TryRead(save + SaveLevel, out byte palLevel) || palLevel == 0 ||
            !memory.TryRead(individual + IndividualInstanceGuid, out Guid instance) || instance == Guid.Empty ||
            !TryReadRoot(memory, actor, out _, out var position))
            return false;

        pal = new PalSnapshot(individual, instance, species, palLevel, position);
        return true;
    }

    private readonly record struct PalSnapshot(ulong Individual, Guid Instance, uint Species, byte Level, Coordinates Position);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Coordinates(double X, double Y, double Z)
    {
        public bool IsValid => Math.Abs(X) < 1e8 && Math.Abs(Y) < 1e8 && Math.Abs(Z) < 1e8;
        public static Coordinates operator -(Coordinates a, Coordinates b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    }
}
