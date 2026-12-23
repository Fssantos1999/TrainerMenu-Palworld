namespace TrainerMenuExternal;

internal static class PalIdentity
{
    internal static bool TryRead(MemoryReader memory, ulong address, out Guid id, out string species, out byte level)
    {
        id = Guid.Empty;
        species = string.Empty;
        level = 0;
        var save = address + GameProfile.IndividualSaveParameter;
        return memory.TryRead(address + GameProfile.IndividualInstanceGuid, out id) && id != Guid.Empty &&
            memory.TryRead(save, out uint nameId) && FNameReader.TryReadName(memory, nameId, out species) &&
            !string.IsNullOrWhiteSpace(species) && species != "None" &&
            memory.TryRead(save + GameProfile.SaveLevel, out level) && level is >= 1 and <= 100;
    }
}
