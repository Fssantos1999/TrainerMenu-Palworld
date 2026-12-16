namespace TrainerMenuExternal;

internal sealed class CaptureChance
{
    // Vtables of the active Blueprint classes in build 27199634.
    private const ulong WorldOptionVtable = 0x7299DD0;
    private const ulong GameSettingVtable = 0x70B2F58;
    private const ulong GameInstanceSetting = 0x498;
    private const ulong SphereLevelMap = GameProfile.CaptureSphereLevelMap;
    private const ulong ActiveCaptureRate = 0x378 + 0x28;
    private const ulong CachedCaptureRate = 0x590 + 0x28;
    private const int SphereTierCount = 10;
    private const int BoostedSpherePower = 512;
    private static readonly int BoostedRate = BitConverter.SingleToInt32Bits(100f);

    private readonly record struct Edit(ulong Address, int Original, int Boost, byte Tier = 0);
    private readonly List<Edit> _applied = [];
    private ulong _world;
    private ulong _settings;
    private ulong _options;
    private ulong _sphereEntries;
    private bool _requested;
    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, bool requested)
    {
        if (!requested)
        {
            if (_requested || _applied.Count != 0)
                Reset(memory);
            return;
        }

        var solo = memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
            GameProfile.MatchesBuild(memory) &&
            memory.TryRead(world + GameProfile.WorldNetDriver, out ulong netDriver) && netDriver == 0;
        if (_requested)
        {
            if (_applied.Count != 0 && (!solo || world != _world || !SameSphereTable(memory) || !SameWorldOptions(memory)))
                Status = Restore(memory) ? "O mundo mudou. Reative Captura garantida." : "Reinicie o jogo para restaurar a captura.";
            return;
        }

        if (!Restore(memory))
        {
            Status = "Não foi possível restaurar o bônus de captura anterior.";
            return;
        }
        _requested = true;
        if (!solo)
        {
            Status = "Captura garantida só está disponível em mundo solo.";
            return;
        }

        if (!TryLocate(memory, world, out var edits) ||
            !memory.TryRead(worldStorage, out ulong currentWorld) || currentWorld != world ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out netDriver) || netDriver != 0)
        {
            Status = "Não foi possível validar as configurações de captura.";
            return;
        }

        foreach (var edit in edits)
        {
            if (edit.Original == edit.Boost)
                continue;

            if (!IsSameField(memory, edit) || !memory.TryRead(edit.Address, out int current) ||
                current != edit.Original || !memory.TryWrite(edit.Address, edit.Boost))
            {
                Status = Restore(memory) ? "Não foi possível ativar Captura garantida." :
                    "Reinicie o jogo para restaurar a captura.";
                return;
            }

            _applied.Add(edit);
            if (!memory.TryRead(edit.Address, out int applied) || applied != edit.Boost)
            {
                Status = Restore(memory) ? "O jogo não confirmou o bônus de captura." :
                    "Reinicie o jogo para restaurar a captura.";
                return;
            }
        }

        Status = "Bônus de captura aplicado às 10 esferas.";
    }

    public void Reset(MemoryReader memory)
    {
        if (memory.HasExited)
        {
            _applied.Clear();
            Status = null;
        }
        else
        {
            Status = Restore(memory) ? null : "Reinicie o jogo para restaurar a captura.";
        }
        _requested = false;
    }

    private bool TryLocate(MemoryReader memory, ulong world, out List<Edit> edits)
    {
        edits = [];
        if (!memory.TryRead(world + GameProfile.WorldGameInstance, out ulong instance) || !Addressing.IsPlausible(instance) ||
            !memory.TryRead(instance + GameInstanceSetting, out _settings) || !HasVtable(memory, _settings, GameSettingVtable) ||
            !GameObjectRegistry.TryFind(memory, WorldOptionVtable, 0, out var candidates, out _))
            return false;

        var currentOptions = candidates.Where(candidate =>
            memory.TryRead(candidate + 0x20, out ulong owner) && owner == world).ToArray();
        if (currentOptions.Length != 1)
            return false;

        _world = world;
        _options = currentOptions[0];
        if (!memory.TryRead(_settings + SphereLevelMap, out _sphereEntries) || !SameSphereTable(memory) ||
            !TryAddRate(memory, _options + ActiveCaptureRate, edits) ||
            !TryAddRate(memory, _options + CachedCaptureRate, edits))
            return false;

        var seen = new HashSet<byte>();
        for (var i = 0; i < SphereTierCount; i++)
        {
            var entry = _sphereEntries + (ulong)i * 16;
            if (!memory.TryRead(entry, out byte tier) || tier is < 1 or > SphereTierCount || !seen.Add(tier) ||
                !memory.TryRead(entry + 4, out int power) || power is < 1 or > 10000)
                return false;

            edits.Add(new Edit(entry + 4, power, Math.Max(power, BoostedSpherePower), tier));
        }

        return true;
    }

    private static bool TryAddRate(MemoryReader memory, ulong address, List<Edit> edits)
    {
        if (!memory.TryRead(address, out float rate) || !float.IsFinite(rate) || rate <= 0f || rate > 10000f)
            return false;

        var original = BitConverter.SingleToInt32Bits(rate);
        edits.Add(new Edit(address, original, rate >= 100f ? original : BoostedRate));
        return true;
    }

    private bool Restore(MemoryReader memory)
    {
        for (var i = _applied.Count - 1; i >= 0; i--)
        {
            var edit = _applied[i];
            if (!IsSameField(memory, edit) || !memory.TryRead(edit.Address, out int current) ||
                (current == edit.Boost && !memory.TryWrite(edit.Address, edit.Original)))
                continue;
            _applied.RemoveAt(i);
        }

        return _applied.Count == 0;
    }

    private bool IsSameField(MemoryReader memory, Edit edit) => edit.Tier == 0
        ? SameWorldOptions(memory)
        : SameSphereTable(memory) && memory.TryRead(edit.Address - 4, out byte tier) && tier == edit.Tier;

    private bool SameWorldOptions(MemoryReader memory) =>
        HasVtable(memory, _options, WorldOptionVtable) &&
        memory.TryRead(_options + 0x20, out ulong owner) && owner == _world;

    private bool SameSphereTable(MemoryReader memory)
    {
        var map = _settings + SphereLevelMap;
        return HasVtable(memory, _settings, GameSettingVtable) &&
            Addressing.IsPlausible(_sphereEntries) &&
            memory.TryRead(map, out ulong data) && data == _sphereEntries &&
            memory.TryRead(map + 8, out int slots) && slots == SphereTierCount &&
            memory.TryRead(map + 0x34, out int holes) && holes == 0;
    }

    private static bool HasVtable(MemoryReader memory, ulong address, ulong offset) =>
        Addressing.IsPlausible(address) && memory.TryRead(address, out ulong actual) &&
        actual == memory.ModuleBase + offset;
}
