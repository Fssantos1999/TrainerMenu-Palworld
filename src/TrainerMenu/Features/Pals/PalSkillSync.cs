namespace TrainerMenuExternal;

// Steam 27405241. UE4SS runs the notification on the game thread.
// Only count a match when the live AI map agrees with every equipped slot.
internal static class PalSkillSync
{
    public static async Task<string> RefreshAsync(MemoryReader memory, ulong storage, ActiveSkillPal pal, IReadOnlyList<ushort> expected)
    {
        const string pending = "IA não confirmada. Invoque o Pal e clique em Reaplicar.";
        if (!memory.TryRead(storage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0 ||
            !Resolve(memory, pal, out var slot))
            return pending;


        var folder = Path.GetDirectoryName(memory.ExecutablePath);
        if (string.IsNullOrEmpty(folder)) return pending;
        var dir = Path.Combine(folder, "ue4ss", "Mods", "TrainerSkillSync");
        if (!File.Exists(Path.Combine(dir, "Scripts", "main.lua")))
            return "Instale o módulo TrainerSkillSync do pacote no UE4SS para atualizar a IA.";
        try
        {
            var path = Path.Combine(dir, "request.txt");
            var expires = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 2;
            File.WriteAllText(path + ".tmp", FormattableString.Invariant($"{world} {pal.Address} {slot} {expires} {Guid.NewGuid()}"));
            File.Move(path + ".tmp", path, true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return "Falha ao enviar o pedido de sincronização ao UE4SS. Confira o acesso à pasta do módulo.";
        }

        for (int i = 0; i <= 18; i++)
        {
            if (i > 0) await Task.Delay(40);
            if (!memory.IsOpen || !memory.TryRead(storage, out ulong now) || now != world ||
                !memory.TryRead(world + GameProfile.WorldNetDriver, out driver) || driver != 0 ||
                !Resolve(memory, pal, out var current) || current != slot) return pending;
            if (Matches(memory, slot, expected)) return "IA sincronizada com os ataques equipados.";
    
        }
        return "IA não confirmada. Verifique o UE4SS, invoque o Pal e tente sincronizar novamente.";
    }

    private static bool Resolve(MemoryReader m, ActiveSkillPal pal, out ulong slot)
    {
        slot = 0;
        return m.TryRead(pal.Address + GameProfile.IndividualInstanceGuid, out Guid id) && id == pal.InstanceId &&
            m.TryRead(pal.Address + GameProfile.IndividualActor, out ulong actor) && Addressing.IsPlausible(actor) &&
            m.TryRead(actor + 0x2C8, out ulong controller) && Addressing.IsPlausible(controller) &&
            m.TryRead(controller + 0x400, out slot) && Addressing.IsPlausible(slot) &&
            m.TryRead(slot + 0x28, out ulong owner) && owner == actor &&
            m.TryRead(slot + 0xD0, out byte ready) && ready == 1;
    }

    private static bool Matches(MemoryReader m, ulong slot, IReadOnlyList<ushort> expected)
    {
        // TMap<int32, UPalActiveSkill*> uses a sparse array with inline allocation bits.
        var map = slot + 0x30;
        if (!m.TryRead(map, out ulong data) || !Addressing.IsPlausible(data) ||
            !m.TryRead(map + 8, out int n) || n is < 1 or > 32 ||
            !m.TryRead(map + 0x20, out ulong secondary) || secondary != 0 ||
            !m.TryRead(map + 16, out uint bits)) return false;
        int seen = 0;
        for (int i = 0; i < n; i++)
        {
            if ((bits & (1u << i)) == 0) continue;
            var pair = data + (ulong)i * 24;
            if (!m.TryRead(pair, out int index) || index < 0 || index >= expected.Count ||
                !m.TryRead(pair + 8, out ulong skill) || !Addressing.IsPlausible(skill) ||
                !m.TryRead(skill + 0x58, out ushort id) || id != expected[index]) return false;
            seen |= 1 << index;
        }
        return seen == (1 << expected.Count) - 1 &&
            m.TryRead(map, out ulong after) && after == data && m.TryRead(map + 16, out uint mask) && mask == bits;
    }
}