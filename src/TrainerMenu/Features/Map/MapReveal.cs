using System.Text;

namespace TrainerMenuExternal;

internal sealed class MapReveal
{
    // Palworld Steam build 27199634. SDK fields from WBP_Map_Base_C, WBP_Map_Body_C and UWidget.
    private const ulong MapWidgetVtable = 0x7820A28;
    private const ulong MapBody = 0x518;
    private const ulong MapMask = 0x488;
    private const ulong ObjectIndex = 0xC;
    private const ulong ObjectClass = 0x10;
    private const ulong ObjectName = 0x18;
    private const ulong Outer = 0x20;
    private const ulong NamePool = 0x9481280;
    private const ulong CachedWidget = 0x100;
    private const ulong ImageVtable = 0x7E5E2A0;
    // The cached SImage has its own Slate render opacity. The saved map mask is independent.
    private const ulong SlateImageVtable = 0x79AAA18;
    private const ulong SlateOpacity = 0x1D4;
    private const int ScanIntervalMs = 2500;

    private readonly record struct MaskImage(ulong Address, int Index, ulong Slate);

    private ulong _world;
    private ulong _mapWidget;
    private long _nextScan;
    private MaskImage? _changedImage;
    private float _originalOpacity;

    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, bool enabled)
    {
        if (!enabled)
        {
            Reset(memory);
            return;
        }

        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0 ||
            !memory.TryRead(world + GameProfile.WorldGameInstance, out ulong gameInstance) ||
            !Addressing.IsPlausible(gameInstance))
        {
            Reset(memory);
            Status ??= "Disponível em mundo solo.";
            return;
        }

        if (_world != world)
        {
            Reset(memory);
            if (_changedImage is not null)
                return;
            _world = world;
        }

        if (!TryGetMask(memory, _mapWidget, gameInstance, out var mask, out var opacity))
        {
            if (!Restore(memory))
                return;
            _mapWidget = 0;
            var now = Environment.TickCount64;
            if (now >= _nextScan)
            {
                _nextScan = now + ScanIntervalMs;
                if (!GameObjectRegistry.IsSupportedExecutable(memory))
                {
                    Status = "Mapa disponível no Palworld Steam build 27199634.";
                    return;
                }

                if (GameObjectRegistry.TryFind(memory, MapWidgetVtable, 0, out var widgets, out _))
                    foreach (var widget in widgets)
                        if (TryGetMask(memory, widget, gameInstance, out mask, out opacity))
                        {
                            _mapWidget = widget;
                            break;
                        }
            }

            if (_mapWidget == 0)
            {
                Status ??= "Abra o mapa com M para revelar o terreno.";
                return;
            }
        }

        if (_changedImage != mask && !Restore(memory))
            return;

        if (opacity > 0)
        {
            if (!memory.TryWrite(mask.Slate + SlateOpacity, 0f))
            {
                Status = "Não foi possível ocultar a névoa.";
                return;
            }

            _changedImage = mask;
            _originalOpacity = opacity;
        }

        Status = "Mapa revelado. Abra com M.";
    }

    public void Reset(MemoryReader memory, bool detaching = false)
    {
        Restore(memory);
        if (detaching)
            _changedImage = null;
        _world = 0;
        _mapWidget = 0;
        _nextScan = 0;
    }

    private bool Restore(MemoryReader memory)
    {
        if (_changedImage is MaskImage image && !memory.HasExited &&
            TryGetImage(memory, image.Address, out var current, out var opacity) && current == image &&
            opacity == 0f && !memory.TryWrite(image.Slate + SlateOpacity, _originalOpacity))
        {
            Status = "Não foi possível restaurar a névoa.";
            return false;
        }

        _changedImage = null;
        Status = null;
        return true;
    }

    private static bool TryGetMask(MemoryReader memory, ulong widget, ulong gameInstance,
        out MaskImage image, out float opacity)
    {
        image = default;
        opacity = 0;
        return Addressing.IsPlausible(widget) &&
            memory.TryRead(widget, out ulong vtable) && vtable == memory.ModuleBase + MapWidgetVtable &&
            ClassIs(memory, widget, "WBP_Map_Base_C") &&
            memory.TryRead(widget + Outer, out ulong layoutTree) && ClassIs(memory, layoutTree, "WidgetTree") &&
            memory.TryRead(layoutTree + Outer, out ulong layout) && ClassIs(memory, layout, "WBP_PalOverallUILayout_C") &&
            memory.TryRead(layout + Outer, out ulong owner) && owner == gameInstance &&
            memory.TryRead(widget + MapBody, out ulong body) && ClassIs(memory, body, "WBP_Map_Body_C") &&
            memory.TryRead(body + MapMask, out ulong mask) && TryGetImage(memory, mask, out image, out opacity) &&
            memory.TryRead(mask + Outer, out ulong bodyTree) && ClassIs(memory, bodyTree, "WidgetTree") &&
            memory.TryRead(bodyTree + Outer, out ulong maskOwner) && maskOwner == body;
    }

    private static bool TryGetImage(MemoryReader memory, ulong address, out MaskImage image, out float opacity)
    {
        image = default;
        opacity = 0;
        if (!Addressing.IsPlausible(address) ||
            !memory.TryRead(address, out ulong vtable) || vtable != memory.ModuleBase + ImageVtable ||
            !NameIs(memory, address, "Image_MapMask") ||
            !memory.TryRead(address + ObjectIndex, out int index) || index < 0 ||
            !memory.TryRead(address + CachedWidget, out ulong slate) || !Addressing.IsPlausible(slate) ||
            !memory.TryRead(slate, out ulong slateVtable) || slateVtable != memory.ModuleBase + SlateImageVtable ||
            !memory.TryRead(slate + SlateOpacity, out opacity) || !(opacity is >= 0f and <= 1f))
            return false;

        image = new MaskImage(address, index, slate);
        return true;
    }

    private static bool ClassIs(MemoryReader memory, ulong address, string expected) =>
        Addressing.IsPlausible(address) &&
        memory.TryRead(address + ObjectClass, out ulong type) && NameIs(memory, type, expected);

    private static bool NameIs(MemoryReader memory, ulong address, string expected)
    {
        // FName IDs are assigned per process. Resolve the comparison name from the game's pool.
        if (!Addressing.IsPlausible(address) || !memory.TryRead(address + ObjectName, out uint id))
            return false;

        var pool = memory.ModuleBase + NamePool;
        var blockIndex = id >> 16;
        if (!memory.TryRead(pool + 8, out uint lastBlock) || blockIndex > lastBlock || blockIndex >= 8192 ||
            !memory.TryRead(pool + 0x10 + blockIndex * 8, out ulong block) || !Addressing.IsPlausible(block))
            return false;

        var entry = block + (id & 0xFFFF) * 2;
        if (!memory.TryRead(entry, out ushort header) || (header & 1) != 0 || header >> 6 != expected.Length)
            return false;

        var bytes = new byte[expected.Length];
        return memory.TryReadBlock(entry + 2, bytes) && Encoding.ASCII.GetString(bytes) == expected;
    }
}
