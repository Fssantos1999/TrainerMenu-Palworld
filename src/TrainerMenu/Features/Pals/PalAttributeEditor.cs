using System.Globalization;

namespace TrainerMenuExternal;

internal readonly record struct PalAttributeValues(byte Level, long Experience, byte Hp, byte Melee, byte Shot, byte Defense, byte? Stars);

internal sealed class PalAttributeEditor
{
    internal const int MaximumPalLevel = 100;
    internal const int MaximumStars = 4;
    private const int MaximumTalent = 100;
    private readonly PalCare _partyScanner = new();

    public string Status { get; internal set; } = "Conecte o jogo para carregar a equipe.";

    public bool TryRead(MemoryReader memory, ulong worldStorage, ulong controller, ulong playerIndividual,
        WorkSuitabilityPal selected, out PalAttributeValues values)
    {
        values = default;
        if (!TryValidateTarget(memory, worldStorage, controller, playerIndividual, selected,
                out _, out var save, out var status))
        {
            Status = status;
            return false;
        }

        if (!TryReadValues(memory, save, out values))
        {
            Status = "Não foi possível ler os atributos deste Pal com segurança.";
            return false;
        }

        Status = "Atributos lidos do Pal selecionado.";
        return true;
    }

    public bool Apply(MemoryReader memory, ulong worldStorage, ulong controller, ulong playerIndividual,
        WorkSuitabilityPal selected, PalAttributeValues target)
    {
        if (target.Level is < 1 or > MaximumPalLevel || target.Experience < 0 ||
            target.Hp > MaximumTalent || target.Melee > MaximumTalent || target.Shot > MaximumTalent || target.Defense > MaximumTalent)
        {
            Status = $"Nível deve ficar entre 1 e {MaximumPalLevel}; EXP não pode ser negativa; potenciais devem ficar entre 0 e 100.";
            return false;
        }

        if (target.Stars > MaximumStars)
        {
            Status = $"As estrelas do condensador devem estar entre 0 e {MaximumStars}.";
            return false;
        }

        if (!TryValidateTarget(memory, worldStorage, controller, playerIndividual, selected,
                out _, out var save, out var status))
        {
            Status = status;
            return false;
        }

        if (!TryReadValues(memory, save, out var original))
        {
            Status = "Não foi possível validar os atributos atuais. Nenhuma alteração foi feita.";
            return false;
        }

        if (target.Stars is not null && original.Stars is null)
        {
            Status = "O rank atual não pôde ser validado. Atualize a equipe.";
            return false;
        }

        target = target with { Stars = target.Stars ?? original.Stars };

        if (original == target)
        {
            Status = "Os atributos já estão com esses valores.";
            return true;
        }

        var oldFields = GetFields(original);
        var newFields = GetFields(target);
        var attempted = new List<(ulong Offset, long Value)>();
        for (var index = 0; index < newFields.Length; index++)
        {
            if (newFields[index].Value == oldFields[index].Value)
                continue;

            attempted.Add(oldFields[index]);
            var (offset, value) = newFields[index];
            if (TryWriteField(memory, save, offset, value))
                continue;

            var restored = Restore(memory, save, original, attempted);
            Status = restored
                ? "A gravação falhou; os valores anteriores foram restaurados."
                : "A gravação falhou e a restauração não foi confirmada. Feche o jogo sem salvar e reinicie o trainer.";
            return false;
        }

        if (TryReadValues(memory, save, out var verified) && verified == target)
        {
            Status = "Atributos aplicados e confirmados na memória.";
            return true;
        }

        var restoredAfterVerification = Restore(memory, save, original, attempted);
        Status = restoredAfterVerification
            ? "O jogo não confirmou os novos valores; os dados anteriores foram restaurados."
            : "A verificação falhou e a restauração não foi confirmada. Feche o jogo sem salvar e reinicie o trainer.";
        return false;
    }

    private bool TryValidateTarget(MemoryReader memory, ulong worldStorage, ulong controller, ulong playerIndividual,
        WorkSuitabilityPal selected, out ulong address, out ulong save, out string status)
    {
        address = save = 0;
        if (!IsSoloWorld(memory, worldStorage))
        {
            status = "O editor de atributos está disponível somente em mundo solo.";
            return false;
        }

        if (!ulong.TryParse(selected.Address, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out address) ||
            !Addressing.IsPlausible(address))
        {
            status = "A seleção deste Pal expirou. Atualize a lista da equipe.";
            return false;
        }

        if (!_partyScanner.TryGetPartyAddresses(memory, controller, playerIndividual, out var party, out status) ||
            !party.Contains(address))
        {
            status = "Este Pal não está mais no grupo. Atualize a lista antes de aplicar.";
            return false;
        }

        save = address + GameProfile.IndividualSaveParameter;
        if (!memory.TryRead(save, out uint characterIdIndex) ||
            !FNameReader.TryReadName(memory, characterIdIndex, out var characterId) ||
            !string.Equals(characterId, selected.CharacterId, StringComparison.OrdinalIgnoreCase))
        {
            status = "O Pal mudou desde a leitura da equipe. Atualize a lista.";
            return false;
        }

        status = string.Empty;
        return true;
    }

    private static bool TryReadValues(MemoryReader memory, ulong save, out PalAttributeValues values)
    {
        values = default;
        if (!memory.TryRead(save + GameProfile.SaveLevel, out byte level) || level is < 1 or > MaximumPalLevel ||
            !memory.TryRead(save + GameProfile.SaveExperience, out long experience) || experience < 0 ||
            !memory.TryRead(save + GameProfile.SaveTalentHp, out byte hp) || hp > MaximumTalent ||
            !memory.TryRead(save + GameProfile.SaveTalentMelee, out byte melee) || melee > MaximumTalent ||
            !memory.TryRead(save + GameProfile.SaveTalentShot, out byte shot) || shot > MaximumTalent ||
            !memory.TryRead(save + GameProfile.SaveTalentDefense, out byte defense) || defense > MaximumTalent)
            return false;

        byte? stars = memory.TryRead(save + GameProfile.SaveCondenserRank, out byte rank) &&
            rank is >= 1 and <= MaximumStars + 1 ? (byte)(rank - 1) : null;
        values = new PalAttributeValues(level, experience, hp, melee, shot, defense, stars);
        return true;
    }

    private static (ulong Offset, long Value)[] GetFields(PalAttributeValues values) =>
    [
        (GameProfile.SaveLevel, values.Level),
        (GameProfile.SaveExperience, values.Experience),
        (GameProfile.SaveTalentHp, values.Hp),
        (GameProfile.SaveTalentMelee, values.Melee),
        (GameProfile.SaveTalentShot, values.Shot),
        (GameProfile.SaveTalentDefense, values.Defense),
        (GameProfile.SaveCondenserRank, values.Stars is { } stars ? stars + 1 : 0)
    ];

    private static bool TryWriteField(MemoryReader memory, ulong save, ulong offset, long value) =>
        offset == GameProfile.SaveExperience
            ? memory.TryWrite(save + offset, value)
            : memory.TryWrite(save + offset, (byte)value);

    private static bool Restore(MemoryReader memory, ulong save, PalAttributeValues original,
        List<(ulong Offset, long Value)> attempted)
    {
        var restored = true;
        for (var index = attempted.Count - 1; index >= 0; index--)
        {
            var (offset, value) = attempted[index];
            restored &= TryWriteField(memory, save, offset, value);
        }
        return restored && TryReadValues(memory, save, out var verified) && verified == original;
    }

    private static bool IsSoloWorld(MemoryReader memory, ulong worldStorage) =>
        memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
        memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) && driver == 0;
}
