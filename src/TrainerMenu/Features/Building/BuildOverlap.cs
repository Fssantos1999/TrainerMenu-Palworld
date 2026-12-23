namespace TrainerMenuExternal;

internal sealed class BuildOverlap
{
    // Steam 27405241. Four callers of the placement query at RVA 0x311E680
    // conditionally select FailOverlap (30). CMP AL, AL sets ZF like an empty query.
    private static readonly Site[] Sites =
    [
        new(0x310F42A, 5, [0xE8, 0x51, 0xF2, 0x00, 0x00, 0x84, 0xC0, 0x74, 0x03, 0x40, 0xB7, 0x1E, 0x33, 0xF6, 0x0F, 0xB6, 0x8D, 0x80, 0x01, 0x00, 0x00, 0x85, 0xC9]),
        new(0x310F566, 14, [0xE8, 0x15, 0xF1, 0x00, 0x00, 0x40, 0x0F, 0xB6, 0xFF, 0xB9, 0x1E, 0x00, 0x00, 0x00, 0x84, 0xC0, 0x0F, 0x45, 0xF9, 0xE9, 0xBA, 0xFE, 0xFF]),
        new(0x3114FBC, 10, [0xE8, 0xBF, 0x96, 0x00, 0x00, 0x48, 0x8B, 0x5C, 0x24, 0x60, 0x84, 0xC0, 0x74, 0x73, 0x40, 0xB6, 0x1E, 0xEB, 0x6E, 0x0F, 0xB6, 0x12, 0x84]),
        new(0x311502A, 5, [0xE8, 0x51, 0x96, 0x00, 0x00, 0x84, 0xC0, 0x40, 0x0F, 0xB6, 0xF6, 0xB9, 0x1E, 0x00, 0x00, 0x00, 0x0F, 0x45, 0xF1, 0x0F, 0xB6, 0x0F, 0x85])
    ];
    private const byte Original = 0x84;
    private const byte Enabled = 0x38;
    private readonly HashSet<Site> _owned = [];
    private ulong _world;
    private bool _attempted;
    private MemoryReader? _session;

    public string? Status { get; private set; }

    public void Update(MemoryReader memory, ulong worldStorage, bool requested)
    {
        if (!ReferenceEquals(_session, memory))
        {
            _owned.Clear();
            _attempted = false;
            _session = memory;
        }

        if (!requested)
        {
            Reset(memory);
            return;
        }

        if (!memory.TryRead(worldStorage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0 ||
            (_owned.Count != 0 && _world != world))
        {
            Reset(memory);
            _attempted = true;
            Status ??= "Sobreposição requer mundo solo. Reative a opção no mundo desejado.";
            return;
        }

        if (_attempted)
            return;

        _attempted = true;
        if (!GameObjectRegistry.IsSupportedExecutable(memory) ||
            !Sites.All(site => Matches(memory, site, Original)))
        {
            Status = "Código de sobreposição não reconhecido. Nenhuma alteração aplicada.";
            return;
        }

        _world = world;
        foreach (var site in Sites)
        {
            if (Matches(memory, site, Original))
            {
                _owned.Add(site);
                if (memory.TryWriteGameInstructionByte(Address(memory, site), Original, Enabled))
                    continue;
            }

            Reset(memory);
            _attempted = true;
            Status ??= "Não foi possível ativar a opção de sobreposição.";
            return;
        }

        Status = "Ignorar sobreposição está ativo.";
    }

    public void Reset(MemoryReader memory)
    {
        _attempted = false;
        if (memory.HasExited)
            _owned.Clear();

        foreach (var site in _owned.ToArray())
        {
            if (Matches(memory, site, Original) ||
                (Matches(memory, site, Enabled) &&
                    memory.TryWriteGameInstructionByte(Address(memory, site), Enabled, Original)))
                _owned.Remove(site);
        }

        Status = _owned.Count == 0 ? null : "Não foi possível restaurar a sobreposição. Reinicie o Palworld.";
    }

    private static ulong Address(MemoryReader memory, Site site) => memory.ModuleBase + site.Rva + (ulong)site.Opcode;

    private static bool Matches(MemoryReader memory, Site site, byte opcode)
    {
        var bytes = new byte[site.Context.Length];
        if (!memory.TryReadBlock(memory.ModuleBase + site.Rva, bytes) || bytes[site.Opcode] != opcode)
            return false;

        bytes[site.Opcode] = Original;
        return bytes.AsSpan().SequenceEqual(site.Context);
    }

    private sealed record Site(ulong Rva, int Opcode, byte[] Context);
}
