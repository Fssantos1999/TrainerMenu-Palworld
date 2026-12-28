using System.Globalization;
using System.Reflection;
using System.Text.Json;

namespace TrainerMenuExternal;

internal sealed record ActiveSkillPal(ulong Address, Guid InstanceId, string Species, byte Level)
{
    public override string ToString() => $"{PalSpeciesNames.GetDisplayName(Species)} · Nv. {Level}";
}

internal sealed record ActiveSkill(ushort Value, string Name)
{
    public override string ToString() => Name;
}

internal sealed record ActiveSkillSnapshot(ulong Data, int Capacity, ActiveSkill[] Current);

internal sealed record ActiveSkillProfile(string Name, Guid PalInstanceId, string Species, ushort[] Skills,
    DateTime SavedAt, int CatalogVersion = 0)
{
    public override string ToString() => Name;
}

internal static class PalWazaCatalog
{
    private static readonly Dictionary<ushort, ushort> Legacy = [];
    private static readonly Dictionary<ushort, string> Unique = [];
    private static readonly HashSet<ushort> Selectable = [];
    private static readonly ActiveSkill[] Catalog = Load();
    private static readonly IReadOnlyDictionary<ushort, ActiveSkill> ById =
        Catalog.ToDictionary(skill => skill.Value);

    public static IReadOnlyList<ActiveSkill> GetCatalog() => Catalog;

    // Os IDs indisponíveis continuam legíveis para permitir o reparo de slots e perfis antigos.
    public static bool CanEquip(ushort id) => Selectable.Contains(id);

    public static bool TryGetName(ushort value, out string name)
    {
        if (ById.TryGetValue(value, out var skill))
        {
            name = skill.Name;
            return true;
        }
        name = string.Empty;
        return false;
    }

    private static ActiveSkill[] Load()
    {
        using var stream = typeof(PalWazaCatalog).Assembly
            .GetManifestResourceStream("TrainerMenuExternal.PalWazaCatalog.tsv")!;
        using var reader = new StreamReader(stream);
        var result = new List<ActiveSkill>();
        _ = reader.ReadLine();
        while (reader.ReadLine() is { } line)
        {
            var columns = line.Split('\t', 4);
            if (columns.Length == 4 && ushort.TryParse(columns[0], NumberStyles.None,
                    CultureInfo.InvariantCulture, out var value))
            {
                result.Add(new ActiveSkill(value, FormatName(columns[1])));
                if (columns[3] == "ok")
                    Selectable.Add(value);
                if (ushort.TryParse(columns[2], out var old) && old != 0)
                    Legacy.Add(old, value);
                if (columns[1].StartsWith("Unique_", StringComparison.Ordinal))
                    Unique.Add(value, columns[1][7..]);
            }
        }
        return result.OrderBy(skill => skill.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public static ActiveSkillProfile ResolveProfile(ActiveSkillProfile profile) =>
        profile.CatalogVersion == 0 ? profile with
        {
            Skills = profile.Skills.Select(id => Legacy.GetValueOrDefault(id, id)).ToArray(),
            CatalogVersion = 1
        } : profile;

    public static bool NeedsReview(ushort id, string species)
    {
        if (!Unique.TryGetValue(id, out var key)) return false;
        var owner = PalSpeciesNames.SkillOwner(key);
        return owner == null || !string.Equals(owner, species, StringComparison.OrdinalIgnoreCase);
    }

    private static string FormatName(string name)
    {
        if (name.StartsWith("Unique_", StringComparison.Ordinal))
            name = name[7..];
        return name.Replace('_', ' ');
    }
}

internal sealed class PalActiveSkillEditor
{
    private const ulong EquipWazaOffset = GameProfile.IndividualSaveParameter + 0x58;
    private const ulong InstanceIdOffset = GameProfile.IndividualInstanceGuid;
    private const int MaximumSkills = 3;
    private const int MaximumProfilesPerPal = 24;
    private const int MaximumArrayCapacity = 64;
    private static readonly string ProfilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "TrainerMenu", "PalActiveSkillProfiles.json");
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    private readonly PalCare _party = new();

    public string Status { get; internal set; } = "Conecte em um mundo solo e atualize a equipe.";

    internal Task<string> SyncResult { get; private set; } = Task.FromResult(string.Empty);

    public bool TryList(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        out ActiveSkillPal[] pals)
    {
        pals = [];
        if (!GameWorld.IsSolo(memory, worldStorage))
        {
            Status = "Perfis de ataques disponíveis somente em mundo solo.";
            return false;
        }
        if (!GameObjectRegistry.IsSupportedExecutable(memory))
        {
            Status = "O perfil de ataques não reconheceu esta versão do jogo.";
            return false;
        }
        if (!_party.TryGetPartyAddresses(memory, controller, individual, out var addresses, out var status))
        {
            Status = status;
            return false;
        }

        var team = new List<ActiveSkillPal>();
        foreach (var address in addresses)
        {
            if (TryIdentify(memory, address, out var pal))
                team.Add(pal);
        }
        pals = team.ToArray();
        Status = pals.Length == 0 ? "Nenhum Pal da equipe pôde ser identificado." :
            $"{pals.Length} Pal(s) na equipe.";
        return pals.Length > 0;
    }

    public bool TryRead(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        ActiveSkillPal pal, out ActiveSkillSnapshot snapshot)
    {
        snapshot = null!;
        if (!TryValidate(memory, worldStorage, controller, individual, pal))
            return false;
        if (!TryReadSlots(memory, pal.Address, out snapshot))
        {
            Status = "Não foi possível ler os ataques ativos deste Pal.";
            return false;
        }
        Status = snapshot.Current.Length == 0 ? "Este Pal não tem ataques ativos equipados." :
            snapshot.Current.Any(skill => !PalWazaCatalog.CanEquip(skill.Value)) ?
                "Substitua o ataque indisponível e clique em Aplicar ataques." :
            $"{snapshot.Current.Length} ataque(s) ativo(s) lido(s).";
        return true;
    }

    public IReadOnlyList<ActiveSkillProfile> GetProfiles(ActiveSkillPal pal)
    {
        if (!TryLoadProfiles(out var profiles))
            return [];
        return profiles.Where(profile => profile.PalInstanceId == pal.InstanceId &&
                string.Equals(profile.Species, pal.Species, StringComparison.OrdinalIgnoreCase))
            .OrderBy(profile => profile.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }

    public bool TrySaveProfile(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        ActiveSkillPal pal, ActiveSkillSnapshot original, IReadOnlyList<ushort> selectedSkills, string profileName)
    {
        var name = profileName.Trim();
        if (name.Length is < 1 or > 40 || name.Any(char.IsControl))
        {
            Status = "Dê ao perfil um nome de 1 a 40 caracteres.";
            return false;
        }
        if (original.Current.Length is < 1 or > MaximumSkills || selectedSkills.Count != original.Current.Length ||
            selectedSkills.Distinct().Count() != selectedSkills.Count ||
            selectedSkills.Any(skill => !PalWazaCatalog.CanEquip(skill)))
        {
            Status = "Escolha ataques diferentes para cada slot ativo antes de salvar.";
            return false;
        }
        if (!TryRead(memory, worldStorage, controller, individual, pal, out var latest) ||
            latest.Data != original.Data || latest.Capacity != original.Capacity ||
            !latest.Current.SequenceEqual(original.Current))
        {
            Status = "Os ataques mudaram. Atualize a leitura antes de salvar o perfil.";
            return false;
        }
        if (!TryLoadProfiles(out var profiles))
            return false;

        var existing = profiles.FindIndex(profile => profile.PalInstanceId == pal.InstanceId &&
            string.Equals(profile.Name, name, StringComparison.OrdinalIgnoreCase));
        if (existing < 0 && profiles.Count(profile => profile.PalInstanceId == pal.InstanceId) >= MaximumProfilesPerPal)
        {
            Status = $"Este Pal já tem o limite de {MaximumProfilesPerPal} perfis.";
            return false;
        }

        var profile = new ActiveSkillProfile(name, pal.InstanceId, pal.Species,
            selectedSkills.ToArray(), DateTime.UtcNow, CatalogVersion: 1);
        if (existing >= 0)
            profiles[existing] = profile;
        else
            profiles.Add(profile);

        if (!TryWriteProfiles(profiles))
            return false;
        Status = existing >= 0 ? $"Perfil “{name}” atualizado." : $"Perfil “{name}” salvo para este Pal.";
        return true;
    }

    public bool TryApplyProfile(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        ActiveSkillPal pal, ActiveSkillSnapshot original, ActiveSkillProfile profile,
        out ActiveSkillSnapshot updated)
    {
        updated = null!;
        if (profile.PalInstanceId != pal.InstanceId ||
            !string.Equals(profile.Species, pal.Species, StringComparison.OrdinalIgnoreCase))
        {
            Status = "Este perfil pertence a outro Pal.";
            return false;
        }
        if (profile.Skills is null || profile.Skills.Length is < 1 or > MaximumSkills ||
            profile.Skills.Distinct().Count() != profile.Skills.Length ||
            profile.Skills.Any(skill => !PalWazaCatalog.CanEquip(skill)))
        {
            Status = "O perfil contém ataques indisponíveis. Use Editar cópia para substituí-los.";
            return false;
        }
        return TryApplySkills(memory, worldStorage, controller, individual, pal, original, profile.Skills,
            $"Perfil “{profile.Name}”", out updated);
    }

    public bool TryApplySelection(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        ActiveSkillPal pal, ActiveSkillSnapshot original, IReadOnlyList<ushort> selectedSkills,
        out ActiveSkillSnapshot updated) =>
        TryApplySkills(memory, worldStorage, controller, individual, pal, original, selectedSkills,
            "Ataques escolhidos", out updated);

    private bool TryApplySkills(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        ActiveSkillPal pal, ActiveSkillSnapshot original, IReadOnlyList<ushort> selectedSkills, string source,
        out ActiveSkillSnapshot updated)
    {
        updated = null!;
        if (selectedSkills.Count is < 1 or > MaximumSkills ||
            selectedSkills.Distinct().Count() != selectedSkills.Count ||
            selectedSkills.Any(skill => !PalWazaCatalog.CanEquip(skill)))
        {
            Status = "Escolha ataques válidos e diferentes para cada slot ativo.";
            return false;
        }
        if (!TryRead(memory, worldStorage, controller, individual, pal, out var latest))
            return false;
        if (latest.Data != original.Data || latest.Capacity != original.Capacity ||
            !latest.Current.SequenceEqual(original.Current))
        {
            Status = "Os ataques mudaram. Atualize a leitura antes de aplicar.";
            return false;
        }
        if (selectedSkills.Count != latest.Current.Length)
        {
            Status = "A lista atual tem outra quantidade de ataques. Os slots não foram alterados.";
            return false;
        }

        if (latest.Current.Select(s => s.Value).SequenceEqual(selectedSkills))
        {
            updated = latest;
            Status = "Ataques mantidos.";
            SyncResult = PalSkillSync.RefreshAsync(memory, worldStorage, pal, selectedSkills);
            return true;
        }

        var array = pal.Address + EquipWazaOffset;
        var header = new byte[16];
        if (!memory.TryReadBlock(array, header) ||
            !HeaderMatches(header, latest.Data, latest.Current.Length, latest.Capacity))
        {
            Status = "A lista de ataques mudou antes da gravação. Atualize a leitura.";
            return false;
        }
        var oldBytes = Encode(latest.Current.Select(skill => skill.Value).ToArray());
        var targetBytes = Encode(selectedSkills);
        var currentBytes = new byte[oldBytes.Length];
        if (!memory.TryReadBlock(latest.Data, currentBytes) || !currentBytes.AsSpan().SequenceEqual(oldBytes))
        {
            Status = "A lista de ataques mudou antes da gravação. Atualize a leitura.";
            return false;
        }
        if (!TryValidate(memory, worldStorage, controller, individual, pal))
            return false;
        if (!memory.TryWriteBlock(latest.Data, targetBytes))
        {
            if (TryRestoreUnambiguous(memory, array, latest.Data, header, oldBytes, targetBytes))
                Status = "A gravação falhou. Os ataques anteriores foram restaurados.";
            else
                Status = "A gravação falhou e a lista mudou durante a operação. Recarregue a equipe.";
            return false;
        }

        if (TryReadSlots(memory, pal.Address, out var verification) &&
            verification.Data == latest.Data && verification.Capacity == latest.Capacity &&
            verification.Current.Select(skill => skill.Value).SequenceEqual(selectedSkills))
        {
            updated = verification;
            Status = $"{source} equipados.";
            SyncResult = PalSkillSync.RefreshAsync(memory, worldStorage, pal, selectedSkills);
            return true;
        }

        if (TryRestoreUnambiguous(memory, array, latest.Data, header, oldBytes, targetBytes))
        {
            Status = "A confirmação falhou. Os ataques anteriores foram restaurados.";
            return false;
        }

        Status = "Não foi possível confirmar a alteração. Recarregue a equipe antes de tentar novamente.";
        return false;
    }

    public bool TryDeleteProfile(ActiveSkillPal pal, ActiveSkillProfile profile)
    {
        if (profile.PalInstanceId != pal.InstanceId || !TryLoadProfiles(out var profiles))
            return false;
        var index = profiles.FindIndex(item => item.PalInstanceId == pal.InstanceId &&
            string.Equals(item.Name, profile.Name, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            Status = "O perfil selecionado já não existe.";
            return false;
        }
        profiles.RemoveAt(index);
        if (!TryWriteProfiles(profiles))
            return false;
        Status = $"Perfil “{profile.Name}” excluído.";
        return true;
    }

    private bool TryValidate(MemoryReader memory, ulong worldStorage, ulong controller, ulong individual,
        ActiveSkillPal pal)
    {
        if (GameWorld.IsSolo(memory, worldStorage) && GameObjectRegistry.IsSupportedExecutable(memory) &&
            _party.IsCurrentPartyMember(memory, controller, individual, pal.Address) &&
            TryIdentify(memory, pal.Address, out var current) && current.InstanceId == pal.InstanceId &&
            string.Equals(current.Species, pal.Species, StringComparison.OrdinalIgnoreCase))
            return true;

        Status = "A seleção expirou. Atualize a equipe em um mundo solo.";
        return false;
    }

    private static bool TryIdentify(MemoryReader memory, ulong address, out ActiveSkillPal pal)
    {
        pal = null!;
        if (!PalIdentity.TryRead(memory, address, out var id, out var species, out var level))
            return false;
        pal = new(address, id, species, level);
        return true;
    }

    private static bool TryReadSlots(MemoryReader memory, ulong address, out ActiveSkillSnapshot snapshot)
    {
        snapshot = null!;
        var array = address + EquipWazaOffset;
        var header = new byte[16];
        if (!memory.TryReadBlock(array, header))
            return false;
        var data = BitConverter.ToUInt64(header);
        var count = BitConverter.ToInt32(header, 8);
        var capacity = BitConverter.ToInt32(header, 12);
        if (count is < 0 or > MaximumSkills || capacity < count || capacity > MaximumArrayCapacity ||
            (capacity > 0 && !Addressing.IsPlausible(data)) || (count > 0 && capacity == 0))
            return false;

        var values = new ushort[count];
        if (count > 0)
        {
            var bytes = new byte[count * sizeof(ushort)];
            if (!memory.TryReadBlock(data, bytes))
                return false;
            for (var i = 0; i < count; i++)
            {
                values[i] = BitConverter.ToUInt16(bytes, i * sizeof(ushort));
                if (!PalWazaCatalog.TryGetName(values[i], out _))
                    return false;
            }
            if (values.Distinct().Count() != values.Length)
                return false;
        }

        var recheck = new byte[header.Length];
        if (!memory.TryReadBlock(array, recheck) || !recheck.AsSpan().SequenceEqual(header))
            return false;
        var current = values.Select(value =>
        {
            PalWazaCatalog.TryGetName(value, out var name);
            return new ActiveSkill(value, name);
        }).ToArray();
        snapshot = new(data, capacity, current);
        return true;
    }

    private bool TryLoadProfiles(out List<ActiveSkillProfile> profiles)
    {
        profiles = [];
        try
        {
            if (!File.Exists(ProfilePath))
                return true;
            var loaded = JsonSerializer.Deserialize<List<ActiveSkillProfile?>>(File.ReadAllText(ProfilePath), JsonOptions) ?? [];
            profiles = loaded.Where(profile => profile is not null).Select(profile => profile!)
                .Where(profile => profile.PalInstanceId != Guid.Empty &&
                    !string.IsNullOrWhiteSpace(profile.Species) && !string.IsNullOrWhiteSpace(profile.Name) &&
                    profile.Skills is { Length: > 0 and <= MaximumSkills } &&
                    profile.Skills.Distinct().Count() == profile.Skills.Length)
                .Select(PalWazaCatalog.ResolveProfile)
                .Where(profile => profile.Skills.Distinct().Count() == profile.Skills.Length &&
                    profile.Skills.All(skill => PalWazaCatalog.TryGetName(skill, out _))).ToList();
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or JsonException)
        {
            Status = $"Não foi possível ler os perfis salvos: {exception.Message}";
            return false;
        }
    }

    private bool TryWriteProfiles(List<ActiveSkillProfile> profiles)
    {
        try
        {
            var directory = Path.GetDirectoryName(ProfilePath)!;
            Directory.CreateDirectory(directory);
            var temporary = ProfilePath + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(profiles, JsonOptions));
            File.Move(temporary, ProfilePath, true);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Status = $"Não foi possível salvar os perfis: {exception.Message}";
            return false;
        }
    }

    private static byte[] Encode(IReadOnlyList<ushort> values)
    {
        var bytes = new byte[values.Count * sizeof(ushort)];
        for (var i = 0; i < values.Count; i++)
            BitConverter.TryWriteBytes(bytes.AsSpan(i * sizeof(ushort), sizeof(ushort)), values[i]);
        return bytes;
    }

    private static bool HeaderMatches(byte[] header, ulong data, int count, int capacity) =>
        BitConverter.ToUInt64(header) == data && BitConverter.ToInt32(header, 8) == count &&
        BitConverter.ToInt32(header, 12) == capacity;

    private static bool TryRestoreUnambiguous(MemoryReader memory, ulong array, ulong data, byte[] expectedHeader,
        byte[] original, byte[] target)
    {
        var header = new byte[expectedHeader.Length];
        var current = new byte[original.Length];
        if (!memory.TryReadBlock(array, header) || !header.AsSpan().SequenceEqual(expectedHeader) ||
            !memory.TryReadBlock(data, current))
            return false;
        for (var i = 0; i < current.Length; i++)
            if (current[i] != original[i] && current[i] != target[i])
                return false;
        if (!memory.TryWriteBlock(data, original))
            return false;
        var restored = new byte[original.Length];
        return memory.TryReadBlock(array, header) && header.AsSpan().SequenceEqual(expectedHeader) &&
            memory.TryReadBlock(data, restored) && restored.AsSpan().SequenceEqual(original);
    }


}
