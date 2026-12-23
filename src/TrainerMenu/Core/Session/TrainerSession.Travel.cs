using System.Numerics;

namespace TrainerMenuExternal;
internal sealed partial class TrainerSession
{
    public IReadOnlyList<PalTravelTarget> ListPalTravelTargets()
    {
        if (_memory is { } memory && TryGetPlayerComponents(out var player, out _, out _, out _, out _))
            return _palTravelEditor.List(memory, _gWorldStorage, player);

        _palTravelEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
        return [];
    }

    public bool TeleportToPal(PalTravelTarget target)
    {
        if (_memory is { } memory && TryGetPlayerComponents(out var player, out _, out _, out _, out _))
            return _palTravelEditor.Teleport(memory, _gWorldStorage, player, target);

        _palTravelEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
        return false;
    }

    public IReadOnlyList<EspMarker> GetMinimapMarkers() => _worldEspLocator.MapSnapshot();

    public ulong GetMinimapWorld() =>
        _memory is { } memory && memory.TryRead(_gWorldStorage, out ulong world) && Addressing.IsPlausible(world)
            ? world : 0;

    public bool TryGetMinimapPlayerPosition(out Vector3 position)
    {
        position = default;
        return _memory is { } memory && TryGetPlayerComponents(out var player, out _, out _, out _, out _) &&
            PalTravelEditor.TryReadPosition(memory, player, out position);
    }

    public bool TeleportToResource(EspMarker target)
    {
        if (_memory is { } memory && TryGetPlayerComponents(out var player, out _, out _, out _, out _))
            return _palTravelEditor.TeleportToResource(memory, _gWorldStorage, player, target);
        _palTravelEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
        return false;
    }

    public bool TeleportToMapPoint(Vector3 position, string name, ulong expectedWorld)
    {
        if (_memory is { } memory && TryGetPlayerComponents(out var player, out _, out _, out _, out var controller))
            return _palTravelEditor.TeleportToMapPoint(memory, _gWorldStorage, player, controller, position, name, expectedWorld);
        _palTravelEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
        return false;
    }

    public bool TryListFastTravelDestinations(out IReadOnlyList<FastTravelDestination> destinations)
    {
        destinations = [];
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out _, out _, out _))
        {
            _fastTravelEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _fastTravelEditor.TryListDestinations(_memory, _gWorldStorage, out destinations);
    }

    public bool RequestFastTravel(FastTravelDestination destination)
    {
        if (_memory is null || !TryGetPlayerComponents(out _, out _, out _, out _, out var controller))
        {
            _fastTravelEditor.Status = "Conecte o trainer ao personagem em um mundo solo.";
            return false;
        }
        return _fastTravelEditor.RequestTravel(_memory, _gWorldStorage, controller, destination);
    }

}
