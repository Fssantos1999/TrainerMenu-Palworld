namespace TrainerMenuExternal;

internal static class GameWorld
{
    internal static bool IsSolo(MemoryReader memory, ulong worldStorage) =>
        memory.TryRead(worldStorage, out ulong world) && Addressing.IsPlausible(world) &&
        memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) && driver == 0;
}
