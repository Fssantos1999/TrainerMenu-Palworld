using System.Numerics;

namespace TrainerMenuExternal;

internal sealed class WorldChests
{
    // Steam build 27405241. Vtables confirmed on the loaded world.
    private const ulong ManagerVtable = 0x71DEF90;
    private const ulong ChestVtable = 0x7220690;
    private const ulong ModelMap = 0x2D0;
    private const ulong CommonKeyMap = 0x900;
    private const int StageId = 0x39C;
    private const int StageValid = StageId + 0x10;
    private const int MapEntrySize = 32;
    private const int KeyEntrySize = 20;
    private static readonly byte[] KeyGrades = [1, 3, 5];

    private ulong _manager;
    private int _managerIndex;
    private ulong _keyData;
    private readonly List<(int Slot, ulong Name)> _keyEdits = [];
    private long _nextMarkerRefresh;
    private bool _onWorldMap;
    private ulong _controller;

    public Vector3[] Markers { get; private set; } = [];
    public string? LocatorStatus { get; private set; }
    public string? KeyStatus { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, bool locate, bool ignoreKeys, bool needCamera = false)
    {
        if ((!locate && !ignoreKeys && !needCamera) ||
            !memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0 ||
            !TryGetWorldMapController(memory, world, out _controller))
        {
            Reset(memory);
            if (locate && LocatorStatus is null)
                LocatorStatus = "Disponível no mundo aberto solo.";
            if (ignoreKeys && KeyStatus is null)
                KeyStatus = "Disponível no mundo aberto solo.";
            return;
        }

        _onWorldMap = true;
        if (!locate && !ignoreKeys)
        {
            Markers = [];
            LocatorStatus = null;
            RestoreKeys(memory);
            return;
        }

        if (!IsManager(memory, _manager) ||
            !memory.TryRead(_manager + 0x20, out ulong owner) || owner != world)
        {
            if (!RestoreKeys(memory))
                return;
            _manager = 0;
            Markers = [];
            var now = Environment.TickCount64;
            if (now >= _nextMarkerRefresh)
            {
                _nextMarkerRefresh = now + 1500;
                FindManager(memory, world);
            }
        }

        if (_manager == 0)
        {
            LocatorStatus = locate ? "Aguardando os baús do mundo aberto." : null;
            KeyStatus = ignoreKeys ? "Aguardando a tabela de chaves comuns." : null;
            return;
        }

        if (locate && Environment.TickCount64 >= _nextMarkerRefresh)
        {
            _nextMarkerRefresh = Environment.TickCount64 + 1500;
            Markers = ReadMarkers(memory);
            LocatorStatus = $"{Markers.Length} baús comuns disponíveis.";
        }
        else if (!locate)
        {
            Markers = [];
            LocatorStatus = null;
        }

        if (!ignoreKeys)
        {
            RestoreKeys(memory);
            return;
        }

        if (_keyEdits.Count == KeyGrades.Length)
        {
            if (TryReadKeyMap(memory, out var data) && data == _keyData &&
                _keyEdits.All(edit => memory.TryRead(data + (ulong)(edit.Slot * KeyEntrySize + 4), out ulong name) && name == 0))
                return;
        }

        if (!RestoreKeys(memory))
            return;
        if (TryDisableKeys(memory))
            KeyStatus = "Chaves comuns desativadas na tabela.";
        else if (_keyEdits.Count == 0)
            KeyStatus = "Tabela de chaves comuns indisponível.";
    }

    public void Reset(MemoryReader memory)
    {
        _onWorldMap = false;
        _controller = 0;
        Markers = [];
        LocatorStatus = null;
        if (RestoreKeys(memory))
        {
            _manager = 0;
            _nextMarkerRefresh = 0;
        }
    }

    public bool TryReadCamera(MemoryReader memory, out ChestCamera camera)
    {
        camera = default;
        if (!_onWorldMap ||
            !memory.TryRead(_controller + 0x348, out ulong manager) || !Addressing.IsPlausible(manager))
            return false;

        // APlayerCameraManager.CameraCachePrivate.POV, with doubles for LWC.
        var data = new byte[0x51];
        if (!memory.TryReadBlock(manager + 0x22C0, data) || data[0x50] != 0 ||
            !TryReadVector(data, 0, out var cameraLocation) ||
            !TryReadVector(data, 0x18, out var rotation) ||
            Vector3.Abs(rotation).LengthSquared() > 400_000)
            return false;

        var fov = BitConverter.ToSingle(data, 0x30);
        if (!(fov is >= 30 and <= 140))
            return false;

        camera = new ChestCamera(cameraLocation, rotation, fov);
        return true;
    }

    private static bool TryGetWorldMapController(MemoryReader memory, ulong world, out ulong controller)
    {
        controller = 0;
        return memory.TryRead(world + GameProfile.WorldGameInstance, out ulong instance) && Addressing.IsPlausible(instance) &&
            memory.TryRead(instance + GameProfile.GameInstanceLocalPlayers, out ulong players) && Addressing.IsPlausible(players) &&
            memory.TryRead(players, out ulong local) && Addressing.IsPlausible(local) &&
            memory.TryRead(local + GameProfile.LocalPlayerController, out controller) && Addressing.IsPlausible(controller) &&
            memory.TryRead(controller + 0x298, out ulong playerState) && Addressing.IsPlausible(playerState) &&
            memory.TryRead(playerState + 0x650, out ulong record) && Addressing.IsPlausible(record) &&
            memory.TryRead(record + 0x2F58, out Guid enteredStage) && enteredStage == Guid.Empty &&
            memory.TryRead(record + 0x2F68, out byte stageValid) && stageValid == 0;
    }

    private void FindManager(MemoryReader memory, ulong world)
    {
        if (!GameObjectRegistry.TryFind(memory, ManagerVtable, 0, out var candidates, out _))
            return;

        var matches = candidates.Where(candidate => memory.TryRead(candidate + 0x20, out ulong owner) && owner == world).ToArray();
        if (matches.Length == 1 && memory.TryRead(matches[0] + 0xC, out _managerIndex))
        {
            _manager = matches[0];
            _nextMarkerRefresh = 0;
        }
    }

    private bool IsManager(MemoryReader memory, ulong address) =>
        Addressing.IsPlausible(address) &&
        memory.TryRead(address, out ulong vtable) && vtable == memory.ModuleBase + ManagerVtable &&
        memory.TryRead(address + 0xC, out int index) && index == _managerIndex;

    private Vector3[] ReadMarkers(MemoryReader memory)
    {
        var address = _manager + ModelMap;
        var header = new byte[0x38];
        if (!NamePoolLocator.TryGetPool(memory, out var pool) || !memory.TryReadBlock(address, header))
            return [];

        var data = BitConverter.ToUInt64(header, 0);
        var count = BitConverter.ToInt32(header, 8);
        var bitCount = BitConverter.ToInt32(header, 0x28);
        if (count is < 1 or > 40_000 || bitCount != count)
            return [];

        var entries = new byte[count * MapEntrySize];
        var flags = new byte[(count + 31) / 32 * 4];
        var flagData = BitConverter.ToUInt64(header, 0x20);
        if (flags.Length <= 16 && flagData == 0)
            Array.Copy(header, 0x10, flags, 0, flags.Length);
        else if (!memory.TryReadBlock(flagData, flags))
            return [];

        if (!memory.TryReadBlock(data, entries) ||
            !memory.TryRead(address, out ulong currentData) || currentData != data)
            return [];

        var results = new List<Vector3>();
        const int modelSliceStart = 0x238;
        var modelData = new byte[StageValid - modelSliceStart + 1];
        for (var slot = 0; slot < count; slot++)
        {
            if ((flags[slot / 8] & (1 << (slot % 8))) == 0)
                continue;
            var model = BitConverter.ToUInt64(entries, slot * MapEntrySize + 16);
            if (!Addressing.IsPlausible(model) ||
                !memory.TryRead(model + 0x238, out ulong chest) || !Addressing.IsPlausible(chest) ||
                !memory.TryRead(chest, out ulong vtable) || vtable != memory.ModuleBase + ChestVtable ||
                !memory.TryRead(chest + 0xC0, out byte disposed) || disposed != 0 ||
                !memory.TryRead(chest + 0x248, out ushort gradeAndType) || gradeAndType > 5 ||
                !memory.TryRead(model + 0x15C, out uint itemName) ||
                !NamePoolLocator.TryReadEntry(memory, pool, itemName, out var name) || name != "TreasureBox" ||
                !memory.TryRead(chest + 0x270, out byte opened) || opened != 0 ||
                !memory.TryReadBlock(model + 0x238, modelData) ||
                BitConverter.ToUInt64(modelData) != chest ||
                new Guid(modelData.AsSpan(StageId - modelSliceStart, 16)) != Guid.Empty ||
                modelData[StageValid - modelSliceStart] != 0 ||
                !TryReadVector(modelData, 0x2B0 - modelSliceStart, out var position))
                continue;

            results.Add(position);
        }
        return results.ToArray();
    }

    private bool TryDisableKeys(MemoryReader memory)
    {
        if (!NamePoolLocator.TryGetPool(memory, out var pool) || !TryReadKeyMap(memory, out var data))
            return false;

        var original = new ulong[KeyGrades.Length];
        for (var i = 0; i < KeyGrades.Length; i++)
        {
            var slot = data + (ulong)(i * KeyEntrySize);
            if (!memory.TryRead(slot, out byte grade) || grade != KeyGrades[i] ||
                !memory.TryRead(slot + 4, out original[i]) || original[i] > uint.MaxValue ||
                !NamePoolLocator.TryReadEntry(memory, pool, (uint)original[i], out var name) ||
                name != $"TreasureBoxKey0{i + 1}")
                return false;
        }

        _keyData = data;
        for (var i = 0; i < original.Length; i++)
        {
            var keyAddress = data + (ulong)(i * KeyEntrySize + 4);
            if (!TryReadKeyMap(memory, out var currentData) || currentData != data ||
                !memory.TryRead(keyAddress, out ulong name) || name != original[i] ||
                !memory.TryWrite(keyAddress, 0UL))
            {
                RestoreKeys(memory);
                return false;
            }
            _keyEdits.Add((i, original[i]));
            if (!memory.TryRead(keyAddress, out ulong applied) || applied != 0)
            {
                RestoreKeys(memory);
                return false;
            }
        }
        return true;
    }

    private bool TryReadKeyMap(MemoryReader memory, out ulong data)
    {
        data = 0;
        return IsManager(memory, _manager) &&
            memory.TryRead(_manager + CommonKeyMap, out data) && Addressing.IsPlausible(data) &&
            memory.TryRead(_manager + CommonKeyMap + 8, out int slots) && slots == KeyGrades.Length &&
            memory.TryRead(_manager + CommonKeyMap + 0x34, out int holes) && holes == 0;
    }

    private bool RestoreKeys(MemoryReader memory)
    {
        if (_keyEdits.Count != 0 && !memory.HasExited)
        {
            if (!TryReadKeyMap(memory, out var data) || data != _keyData)
            {
                KeyStatus = "Não foi possível reconfirmar a tabela de chaves para restaurá-la.";
                return false;
            }
            for (var i = _keyEdits.Count - 1; i >= 0; i--)
            {
                var edit = _keyEdits[i];
                var slot = data + (ulong)(edit.Slot * KeyEntrySize);
                if (memory.TryRead(slot, out byte grade) && grade == KeyGrades[edit.Slot] &&
                    memory.TryRead(slot + 4, out ulong current) &&
                    (current != 0 || memory.TryWrite(slot + 4, edit.Name)))
                    _keyEdits.RemoveAt(i);
            }
            if (_keyEdits.Count != 0)
            {
                KeyStatus = "Não foi possível restaurar a tabela de chaves.";
                return false;
            }
        }
        _keyEdits.Clear();
        _keyData = 0;
        KeyStatus = null;
        return true;
    }

    private static bool TryReadVector(byte[] data, int offset, out Vector3 vector)
    {
        vector = new Vector3((float)BitConverter.ToDouble(data, offset), (float)BitConverter.ToDouble(data, offset + 8),
            (float)BitConverter.ToDouble(data, offset + 16));
        return float.IsFinite(vector.LengthSquared()) && vector.LengthSquared() < 1e14f;
    }
}

internal readonly record struct ChestCamera(Vector3 Position, Vector3 Rotation, float FieldOfView);
