namespace TrainerMenuExternal;

internal sealed record PassivePal(ulong Address, Guid InstanceId, string Species, byte Level)
{
    public override string ToString() => $"{Species} · Nv. {Level}";
}

internal sealed record PalPassive(ulong Value, string Name)
{
    private static readonly Dictionary<string, (string Label, string Effect)> Entries = LoadCatalog();

    public static readonly string[] CatalogIds = Entries.Keys.ToArray();
    internal bool IsCatalogued => Entries.ContainsKey(Name);
    internal bool IsInvalid { get; init; }
    public string Label => Entries.TryGetValue(Name, out var entry) ? entry.Label : Name;
    public string Effect => Entries.TryGetValue(Name, out var entry) ? entry.Effect : "Efeito ainda não catalogado.";
    public override string ToString() => Label;

    private static Dictionary<string, (string Label, string Effect)> LoadCatalog()
    {
        using var stream = typeof(PalPassive).Assembly.GetManifestResourceStream("TrainerMenuExternal.PalPassiveCatalog.tsv")!;
        using var reader = new StreamReader(stream);
        var result = new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase);
        while (reader.ReadLine() is { } line)
        {
            var fields = line.Split('\t');
            result.Add(fields[0], (fields[1], fields[2]));
        }
        return result;
    }
}

internal sealed record PalPassiveSnapshot(ulong Data, int Capacity, PalPassive[] Current, PalPassive[] Catalog);

internal sealed class PalPassiveMemoryEditor
{
    private const ulong PassiveArrayOffset = GameProfile.IndividualSaveParameter + 0x90;
    private const ulong InstanceIdOffset = GameProfile.IndividualInstanceGuid;
    private const int PassiveSlots = 4;
    private readonly PalCare _party = new();

    public string Status { get; internal set; } = "Conecte em um mundo solo e atualize a equipe.";

    public bool TryList(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        out PassivePal[] pals)
    {
        pals = [];
        if (!GameWorld.IsSolo(memory, worldStorage))
        {
            Status = "O editor de passivas está disponível somente em mundo solo.";
            return false;
        }
        if (!GameObjectRegistry.IsSupportedExecutable(memory))
        {
            Status = "O perfil de passivas não reconheceu esta versão do jogo.";
            return false;
        }
        if (!_party.TryGetPartyAddresses(memory, controller, individual, out var addresses, out var status))
        {
            Status = status;
            return false;
        }

        var team = new List<PassivePal>();
        foreach (var address in addresses)
        {
            if (TryIdentify(memory, address, out var pal))
                team.Add(pal);
        }
        pals = team.ToArray();
        Status = pals.Length == 0 ? "Nenhum Pal da equipe pôde ser identificado." : $"{pals.Length} Pal(s) na equipe.";
        return pals.Length > 0;
    }

    public bool TryRead(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        PassivePal pal, out PalPassiveSnapshot snapshot)
    {
        snapshot = null!;
        if (!TryValidate(memory, worldStorage, controller, individual, pal))
            return false;
        if (!PassiveSkillTable.TryLoad(memory, worldStorage, out var table))
        {
            Status = "Não foi possível validar a tabela de passivas do jogo. Atualize a equipe.";
            return false;
        }
        if (!TryReadSlots(memory, pal.Address, table, out var data, out var capacity, out var current))
        {
            Status = "Não foi possível ler a lista de passivas deste Pal.";
            return false;
        }

        snapshot = new(data, capacity, current, table.Catalog());
        Status = current.Length == 0 ? "Este Pal não tem passivas para substituir." :
            snapshot.Catalog.Length == 0 ? "Passivas lidas. Nenhuma opção de substituição foi localizada neste processo." :
            current.Any(p => p.IsInvalid) ? "Selecione a passiva inválida e escolha uma substituta." :
            "Selecione uma passiva atual e a substituta.";
        return true;
    }

    public bool TryReplace(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        PassivePal pal, PalPassiveSnapshot original, PalPassive old, PalPassive replacement,
        out PalPassiveSnapshot updated)
    {
        updated = null!;
        if (!TryRead(memory, worldStorage, controller, individual, pal, out var latest))
            return false;

        var index = Array.IndexOf(latest.Current, old);
        if (latest.Data != original.Data || latest.Capacity != original.Capacity ||
            !latest.Current.SequenceEqual(original.Current) || index < 0)
        {
            Status = "As passivas mudaram. Selecione o Pal novamente.";
            return false;
        }
        if (!latest.Catalog.Contains(replacement) || latest.Current.Any(passive => passive.Value == replacement.Value))
        {
            Status = "Escolha uma passiva disponível que o Pal ainda não tenha.";
            return false;
        }

        var slot = latest.Data + (ulong)(index * sizeof(ulong));
        if (!SlotMatches(latest, old))
        {
            Status = "A seleção mudou. Atualize a equipe antes de substituir.";
            return false;
        }
        if (!memory.TryWrite(slot, replacement.Value))
        {
            Status = "A gravação da passiva falhou. Atualize a leitura antes de tentar novamente.";
            return false;
        }

        var expected = (PalPassive[])latest.Current.Clone();
        expected[index] = replacement;
        if (TryRead(memory, worldStorage, controller, individual, pal, out var verification) &&
            verification.Data == latest.Data && verification.Capacity == latest.Capacity &&
            verification.Current.SequenceEqual(expected))
        {
            updated = verification;
            Status = "Passiva substituída e confirmada na memória.";
            return true;
        }

        if (!old.IsInvalid && verification is not null && verification.Data == latest.Data && verification.Capacity == latest.Capacity &&
            verification.Current.Length == expected.Length && verification.Current[index] == replacement &&
            SlotMatches(verification, replacement) && memory.TryWrite(slot, old.Value) &&
            memory.TryRead(slot, out ulong restored) && restored == old.Value)
        {
            Status = "A verificação falhou. A passiva anterior foi restaurada.";
            return false;
        }

        Status = "A alteração não pôde ser confirmada. Recarregue as passivas antes de tentar novamente.";
        return false;

        bool SlotMatches(PalPassiveSnapshot snapshot, PalPassive expectedSlot)
        {
            var header = new byte[16];
            return TryValidate(memory, worldStorage, controller, individual, pal) &&
                memory.TryReadBlock(pal.Address + PassiveArrayOffset, header) &&
                BitConverter.ToUInt64(header) == snapshot.Data &&
                BitConverter.ToInt32(header, 8) == snapshot.Current.Length &&
                BitConverter.ToInt32(header, 12) == snapshot.Capacity &&
                memory.TryRead(slot, out ulong actual) && actual == expectedSlot.Value;
        }
    }

    private bool TryValidate(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual, PassivePal pal)
    {
        if (GameWorld.IsSolo(memory, worldStorage) && GameObjectRegistry.IsSupportedExecutable(memory) &&
            _party.IsCurrentPartyMember(memory, controller, individual, pal.Address) &&
            TryIdentify(memory, pal.Address, out var current) &&
            current.InstanceId == pal.InstanceId && current.Species == pal.Species)
            return true;

        Status = "A seleção expirou. Atualize a equipe em um mundo solo.";
        return false;
    }

    private static bool TryIdentify(MemoryReader memory, ulong address, out PassivePal pal)
    {
        pal = null!;
        if (!PalIdentity.TryRead(memory, address, out var id, out var species, out var level))
            return false;
        pal = new(address, id, species, level);
        return true;
    }

    private static bool TryReadSlots(MemoryReader memory, ulong address, PassiveSkillTable table, out ulong data, out int capacity,
        out PalPassive[] current)
    {
        current = [];
        capacity = 0;
        var array = address + PassiveArrayOffset;
        var header = new byte[16];
        data = 0;
        if (!memory.TryReadBlock(array, header))
            return false;
        data = BitConverter.ToUInt64(header);
        var count = BitConverter.ToInt32(header, 8);
        capacity = BitConverter.ToInt32(header, 12);
        if (count is < 0 or > PassiveSlots || capacity < count || capacity > 64 ||
            (capacity != 0 && !Addressing.IsPlausible(data)))
            return false;
        if (count == 0)
            return true;

        var bytes = new byte[count * sizeof(ulong)];
        var recheck = new byte[header.Length];
        if (!memory.TryReadBlock(data, bytes) || !memory.TryReadBlock(array, recheck) ||
            !recheck.AsSpan().SequenceEqual(header))
            return false;

        var result = new PalPassive[count];
        for (var i = 0; i < count; i++)
        {
            var value = BitConverter.ToUInt64(bytes, i * sizeof(ulong));
            result[i] = table.Resolve(value, i);
        }
        current = result;
        return true;
    }
}
