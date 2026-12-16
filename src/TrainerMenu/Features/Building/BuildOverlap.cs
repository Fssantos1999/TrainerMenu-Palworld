namespace TrainerMenuExternal;

internal sealed class BuildOverlap
{
    // Steam 1.0.5.102999: IsEnableBuild -> InstallChecker -> shared placement validation.
    // The preview and placement paths consume the overlap query result before returning FailOverlap (0x1C).
    // CMP AL, AL sets ZF, taking the same continuation as an empty overlap query.
    private static readonly Site[] Sites =
    [
        new(0x30614E4, 10, [0xE8, 0x77, 0x9B, 0x00, 0x00, 0x48, 0x8B, 0x5C, 0x24, 0x60,
            0x84, 0xC0, 0x0F, 0x85, 0x91, 0x00, 0x00, 0x00]),
        new(0x306157A, 5, [0xE8, 0xE1, 0x9A, 0x00, 0x00, 0x84, 0xC0, 0x0F, 0x84,
            0x6F, 0xFF, 0xFF, 0xFF, 0xB0, 0x1C]),
        new(0x305ADDD, 5, [0xE8, 0x7E, 0x02, 0x01, 0x00, 0x84, 0xC0, 0x74, 0x41,
            0xB0, 0x1C, 0xEB, 0x6B])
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
        if (GameProfile.MatchesBuild(memory))
        {
            Status = "Ignorar sobreposição está indisponível: o ponto de código ainda não foi validado nesta build.";
            return;
        }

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
