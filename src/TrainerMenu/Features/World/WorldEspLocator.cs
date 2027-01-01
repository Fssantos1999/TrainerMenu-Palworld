using System.Drawing;
using System.Numerics;

namespace TrainerMenuExternal;

internal enum EspMarkerKind { Unknown, Resource, Pal, Chest }

internal sealed record EspMarker(Vector3 Position, string Label, Color Color,
    EspMarkerKind Kind = EspMarkerKind.Unknown, ulong Actor = 0, ulong World = 0,
    bool VisibleOnOverlay = true, bool VisibleOnMap = true);

internal static class ResourceEspCatalog
{
    public const string All = "Todos os recursos";

    private static readonly (string Pattern, string Label)[] Definitions =
    [
        ("RockCoal", "Carvão"),
        ("RockCopper", "Minério de cobre"),
        ("RockQuartz", "Quartzo"),
        ("SkyIslandOre", "Soralita"),
        ("NightStone", "Areia estelar (Nightstar Sand)"),
        ("RockStone", "Pedra"),
        ("SmallStone", "Pedra"),
        ("Sulfur", "Enxofre"),
        ("log", "Madeira"),
        ("RedBerry", "Frutas vermelhas"),
        ("CaveMushroom", "Cogumelo"),
        ("SkillFruits", "Fruta de habilidade")
    ];

    public static readonly string[] Options =
    [All, .. Definitions.Select(entry => entry.Label).Distinct(StringComparer.OrdinalIgnoreCase)];

    public static readonly IReadOnlyDictionary<string, string> ClassNames =
        Definitions.ToDictionary(entry => entry.Pattern, entry => entry.Label, StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string? selection) =>
        Options.FirstOrDefault(option => string.Equals(option, selection, StringComparison.OrdinalIgnoreCase)) ?? All;
}

internal sealed class WorldEspLocator
{
    private const ulong RootComponent = 0x198;
    private const ulong RelativeLocation = 0x128;
    private const ulong AttachParent = 0xB0;
    private const ulong OwningWorld = 0xB8;
    private const ulong SaveOwner = 0xC0;
    private const ulong SaveRarePal = 0x50;
    private const ulong SaveCharacterClass = 0x18;
    private const ulong SaveHealth = 0x78;
    private const ulong IndividualInstanceGuid = GameProfile.IndividualInstanceGuid;
    private const ulong MapSpawnerBaseObjectName = 0x18;
    private const long RefreshIntervalMs = 1500;
    private static readonly Color PalColor = Color.FromArgb(192, 167, 255);
    private static readonly Color LuckyColor = Color.FromArgb(255, 220, 96);
    private static readonly Color AlphaColor = Color.FromArgb(255, 150, 115);
    private static readonly Color ResourceColor = Color.FromArgb(114, 222, 174);

    private readonly object _sync = new();
    private EspMarker[] _markers = [];
    private EspMarker[] _mapMarkers = [];
    private Task? _scanTask;
    private ulong _world;
    private MemoryReader? _namePoolOwner;
    private uint _palMonsterClassName;
    private uint _mapSpawnerBaseClassName;
    private string _resourceFilter = ResourceEspCatalog.All;
    private string _mapResourceFilter = ResourceEspCatalog.All;
    private long _nextRefresh;
    private int _generation;
    private int _featureMask;

    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, ulong player, bool resources,
        string? resourceFilter, bool pals, bool luckyPals, bool alphaPals,
        bool mapResources = false, string? mapResourceFilter = null,
        bool mapPals = false, bool mapLuckyPals = false, bool mapAlphaPals = false)
    {
        if (!resources && !pals && !luckyPals && !alphaPals &&
            !mapResources && !mapPals && !mapLuckyPals && !mapAlphaPals)
        {
            Reset();
            return;
        }

        if (!GameObjectRegistry.IsSupportedExecutable(memory) ||
            !memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0)
        {
            Reset();
            Status = "Indicadores disponíveis no mundo aberto solo.";
            return;
        }

        lock (_sync)
        {
            if (_world != world)
            {
                _world = world;
                _markers = [];
                _mapMarkers = [];
                _generation++;
                _nextRefresh = 0;
            }

            var selectedResource = resources ? ResourceEspCatalog.Normalize(resourceFilter) : ResourceEspCatalog.All;
            var selectedMapResource = mapResources ? ResourceEspCatalog.Normalize(mapResourceFilter) : ResourceEspCatalog.All;
            var featureMask = (resources ? 1 : 0) | (pals ? 2 : 0) | (luckyPals ? 4 : 0) | (alphaPals ? 8 : 0) |
                (mapResources ? 16 : 0) | (mapPals ? 32 : 0) | (mapLuckyPals ? 64 : 0) | (mapAlphaPals ? 128 : 0);
            if (_featureMask != featureMask || _resourceFilter != selectedResource || _mapResourceFilter != selectedMapResource)
            {
                _featureMask = featureMask;
                _resourceFilter = selectedResource;
                _mapResourceFilter = selectedMapResource;
                _markers = [];
                _mapMarkers = [];
                _generation++;
                _nextRefresh = 0;
            }

            var now = Environment.TickCount64;
            if (_scanTask is null && now >= _nextRefresh)
            {
                _nextRefresh = now + RefreshIntervalMs;
                var generation = _generation;
                Status = "Localizando recursos e Pals carregados…";
                _scanTask = Task.Run(() =>
                {
                    EspMarker[] result = [];
                    EspMarker[] mapResult = [];
                    string status = "A leitura dos indicadores foi interrompida.";
                    try
                    {
                        result = Scan(generation, memory, worldStorage, world, player, resources, selectedResource,
                            pals, luckyPals, alphaPals, mapResources, selectedMapResource,
                            mapPals, mapLuckyPals, mapAlphaPals, out mapResult, out status);
                    }
                    catch
                    {
                        result = [];
                        mapResult = [];
                        status = "A leitura dos indicadores falhou; o recurso foi pausado.";
                    }
                    finally
                    {
                        lock (_sync)
                        {
                            if (_generation == generation && _world == world)
                            {
                                _markers = result;
                                _mapMarkers = mapResult;
                                Status = status;
                            }
                            _scanTask = null;
                        }
                    }
                });
            }
        }
    }

    public EspMarker[] Snapshot()
    {
        lock (_sync)
            return [.. _markers];
    }

    public IReadOnlyList<EspMarker> MapSnapshot()
    {
        lock (_sync)
            return _mapMarkers;
    }

    public void Reset()
    {
        lock (_sync)
        {
            _world = 0;
            _namePoolOwner = null;
            _featureMask = 0;
            _resourceFilter = ResourceEspCatalog.All;
            _markers = [];
            _mapMarkers = [];
            _nextRefresh = 0;
            _generation++;
            Status = null;
            _mapResourceFilter = ResourceEspCatalog.All;
        }
    }

    private EspMarker[] Scan(int generation, MemoryReader memory, ulong worldStorage, ulong world, ulong player,
        bool resources, string resourceFilter, bool pals, bool luckyPals, bool alphaPals,
        bool mapResources, string mapResourceFilter, bool mapPals, bool mapLuckyPals, bool mapAlphaPals,
        out EspMarker[] mapMarkers, out string status)
    {
        mapMarkers = [];
        status = "Localizando recursos e Pals carregados…";
        if (!TryGetClassNameIds(generation, memory, out var palMonsterClass, out var mapSpawnerBaseClass))
        {
            status = "Não foi possível resolver as classes de Pals e recursos.";
            return [];
        }
        if (!FastTravelEditor.TryGetRegistry(memory, out var chunks, out var count, out _))
        {
            status = "Não foi possível validar o registro de objetos do mundo.";
            return [];
        }

        var classResolver = new FastTravelEditor();
        var markers = new List<EspMarker>();
        var header = new byte[0x28];
        var typeNameCache = new Dictionary<ulong, string>();
        byte[]? fullChunk = null;
        for (var first = 0; first < count; first += FastTravelEditor.SlotsPerChunk)
        {
            if (Volatile.Read(ref _generation) != generation || memory.HasExited) return [];
            var slots = Math.Min(FastTravelEditor.SlotsPerChunk, count - first);
            var size = slots * FastTravelEditor.ObjectSlotSize;
            var entries = slots == FastTravelEditor.SlotsPerChunk ? fullChunk ??= new byte[size] : new byte[size];
            if (!memory.TryRead(chunks + (ulong)(first / FastTravelEditor.SlotsPerChunk) * 8, out ulong chunk) ||
                !memory.TryReadBlock(chunk, entries))
            {
                status = "O registro de objetos mudou durante a leitura; os indicadores foram pausados.";
                return [];
            }

            for (var slot = 0; slot < slots; slot++)
            {
                if ((slot & 255) == 0 && Volatile.Read(ref _generation) != generation) return [];
                var actor = BitConverter.ToUInt64(entries, slot * FastTravelEditor.ObjectSlotSize);
                if (!Addressing.IsPlausible(actor) || !memory.TryReadBlock(actor, header) ||
                    BitConverter.ToInt32(header, 0x0C) != first + slot)
                    continue;

                var type = BitConverter.ToUInt64(header, 0x10);
                var isPal = (pals || luckyPals || alphaPals || mapPals || mapLuckyPals || mapAlphaPals) &&
                    classResolver.IsClassOrChildOf(memory, type, palMonsterClass);
                if (isPal && TryReadPal(memory, actor, world, player, out var pal))
                {
                    var isLucky = pal.Rare;
                    var isAlpha = alphaPals && IsAlphaClass(memory, pal.CharacterClass);
                    var label = isAlpha && isLucky ? $"Alpha Lucky · {pal.Name}"
                        : isAlpha ? $"Alpha · {pal.Name}"
                        : isLucky ? $"Lucky · {pal.Name}" : $"Pal · {pal.Name}";
                    var color = isAlpha ? AlphaColor : isLucky ? LuckyColor : PalColor;
                    var includeOverlay = pals || (luckyPals && isLucky) || (alphaPals && isAlpha);
                    var includeMap = mapPals || (mapLuckyPals && isLucky) || (mapAlphaPals && isAlpha);
                    if (includeOverlay || includeMap)
                        markers.Add(new EspMarker(pal.Position, label, color, EspMarkerKind.Pal, actor, world,
                            includeOverlay, includeMap));
                }

                if ((resources || mapResources) &&
                    TryGetResourceClassName(memory, type, mapSpawnerBaseClass, classResolver, typeNameCache,
                        ResourceEspCatalog.ClassNames, out var resourceName) &&
                    TryReadActorPosition(memory, actor, world, out var resourcePosition))
                {
                    var includeOverlay = resources && (resourceFilter == ResourceEspCatalog.All ||
                        string.Equals(resourceName, resourceFilter, StringComparison.OrdinalIgnoreCase));
                    var includeMap = mapResources && (mapResourceFilter == ResourceEspCatalog.All ||
                        string.Equals(resourceName, mapResourceFilter, StringComparison.OrdinalIgnoreCase));
                    if (includeOverlay || includeMap)
                        markers.Add(new EspMarker(resourcePosition, resourceName, ResourceColor,
                            EspMarkerKind.Resource, actor, world, includeOverlay, includeMap));
                }
            }
        }

        if (!memory.TryRead(worldStorage, out ulong currentWorld) || currentWorld != world ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) || netDriver != 0)
        {
            status = "O mundo mudou durante a leitura; os indicadores foram descartados.";
            return [];
        }

        var overlayMarkers = markers.Where(marker => marker.VisibleOnOverlay).ToArray();
        mapMarkers = markers.Where(marker => marker.VisibleOnMap).ToArray();
        status = markers.Count == 0
            ? "Nenhum alvo carregado nas categorias selecionadas."
            : $"{markers.Count} indicador(es) localizado(s).";
        return overlayMarkers;
    }

    private bool TryGetClassNameIds(int generation, MemoryReader memory, out uint palMonsterClass, out uint mapSpawnerBaseClass)
    {
        palMonsterClass = mapSpawnerBaseClass = 0;
        lock (_sync)
        {
            if (_generation != generation) return false;
            if (_namePoolOwner == memory && _palMonsterClassName != 0 && _mapSpawnerBaseClassName != 0)
            {
                palMonsterClass = _palMonsterClassName;
                mapSpawnerBaseClass = _mapSpawnerBaseClassName;
                return true;
            }
        }

        if (!FNameReader.TryFindNameIndices(memory, ["PalMonsterCharacter", "PalMapObjectSpawnerBase"], out var ids))
        {
            palMonsterClass = mapSpawnerBaseClass = 0;
            return false;
        }

        lock (_sync)
        {
            if (_generation != generation) return false;
            _namePoolOwner = memory;
            _palMonsterClassName = palMonsterClass = ids["PalMonsterCharacter"];
            _mapSpawnerBaseClassName = mapSpawnerBaseClass = ids["PalMapObjectSpawnerBase"];
        }
        return true;
    }

    private static bool TryReadPal(MemoryReader memory, ulong actor, ulong world, ulong player,
        out PalTarget pal)
    {
        pal = default;
        if (!TryReadActorPosition(memory, actor, world, out var position) ||
            !memory.TryRead(actor + GameProfile.CharacterParameterComponent, out ulong component) || !Addressing.IsPlausible(component) ||
            !memory.TryRead(component + GameProfile.ParameterIndividualParameter, out ulong individual) || !Addressing.IsPlausible(individual))
            return false;

        var save = individual + GameProfile.IndividualSaveParameter;
        if (!memory.TryRead(save + SaveOwner, out Guid owner) || owner != Guid.Empty ||
            !memory.TryRead(save + SaveHealth, out long health) || health <= 0 ||
            !memory.TryRead(save, out uint species) || species == 0 ||
            !FNameReader.TryReadName(memory, species, out var name) || string.IsNullOrWhiteSpace(name) ||
            !memory.TryRead(save + SaveRarePal, out byte rare) || rare > 1 ||
            !memory.TryRead(save + SaveCharacterClass, out ulong characterClass) || !Addressing.IsPlausible(characterClass) ||
            !memory.TryRead(individual + IndividualInstanceGuid, out Guid instance) || instance == Guid.Empty)
            return false;

        if (actor == player)
            return false;
        pal = new PalTarget(PalSpeciesNames.GetDisplayName(name), position, rare != 0, characterClass);
        return true;
    }

    private static bool IsAlphaClass(MemoryReader memory, ulong characterClass)
    {
        if (!memory.TryRead(characterClass + MapSpawnerBaseObjectName, out uint nameIndex) ||
            !FNameReader.TryReadName(memory, nameIndex, out var className))
            return false;
        return className.Contains("BOSS", StringComparison.OrdinalIgnoreCase) ||
            className.Contains("ALPHA", StringComparison.OrdinalIgnoreCase);
    }

    internal static bool TryGetResourceClassName(MemoryReader memory, ulong type, uint mapSpawnerBaseClass,
        FastTravelEditor resolver, Dictionary<ulong, string> cache, IReadOnlyDictionary<string, string> resourceNames,
        out string label)
    {
        label = string.Empty;
        if (!resolver.IsClassOrChildOf(memory, type, mapSpawnerBaseClass))
            return false;
        if (!cache.TryGetValue(type, out var name))
        {
            if (!memory.TryRead(type + MapSpawnerBaseObjectName, out uint nameIndex) ||
                !FNameReader.TryReadName(memory, nameIndex, out name))
                return false;
            cache[type] = name;
        }
        foreach (var pair in resourceNames)
        {
            if (name.Contains(pair.Key, StringComparison.OrdinalIgnoreCase))
            {
                label = pair.Value;
                return true;
            }
        }
        return false;
    }

    internal static bool TryReadActorPosition(MemoryReader memory, ulong actor, ulong world, out Vector3 position)
    {
        position = default;
        if (!memory.TryRead(actor + 0x20, out ulong level) || !Addressing.IsPlausible(level) ||
            !memory.TryRead(level + OwningWorld, out ulong ownerWorld) || ownerWorld != world ||
            !memory.TryRead(actor + RootComponent, out ulong root) || !Addressing.IsPlausible(root) ||
            !memory.TryRead(root + AttachParent, out ulong parent) || parent != 0 ||
            !memory.TryRead(root + RelativeLocation, out Coordinates point) || !point.IsValid)
            return false;
        position = new Vector3((float)point.X, (float)point.Y, (float)point.Z);
        return float.IsFinite(position.LengthSquared()) && position.LengthSquared() < 1e14f;
    }

    private readonly record struct PalTarget(string Name, Vector3 Position, bool Rare, ulong CharacterClass);

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private readonly record struct Coordinates(double X, double Y, double Z)
    {
        public bool IsValid => double.IsFinite(X) && double.IsFinite(Y) && double.IsFinite(Z) &&
            Math.Abs(X) < 1e8 && Math.Abs(Y) < 1e8 && Math.Abs(Z) < 1e8;
    }
}
