namespace TrainerMenuExternal;

internal static class LocalPlayer
{
    internal static bool TryGetComponents(MemoryReader? memory, ulong storage,
        out ulong pawn, out ulong parameters, out ulong individual, out ulong movement, out ulong controllerAddress)
    {
        pawn = parameters = individual = movement = controllerAddress = 0;
        if (memory is null || !memory.TryRead(storage, out ulong world) || !Addressing.IsPlausible(world) ||
            !memory.TryRead(world + GameProfile.WorldNetDriver, out ulong driver) || driver != 0 ||
            !memory.TryRead(world + GameProfile.WorldGameInstance, out ulong gameInstance) || !Addressing.IsPlausible(gameInstance))
        {
            return false;
        }

        var localPlayers = gameInstance + GameProfile.GameInstanceLocalPlayers;
        if (!memory.TryRead(localPlayers, out ulong data) || !Addressing.IsPlausible(data) ||
            !memory.TryRead(localPlayers + sizeof(ulong), out int count) || count < 1 || count > 4)
        {
            return false;
        }

        for (var index = 0; index < count; index++)
        {
            var slot = data + (ulong)index * sizeof(ulong);
            if (!memory.TryRead(slot, out ulong localPlayer) || !Addressing.IsPlausible(localPlayer) ||
                !memory.TryRead(localPlayer + GameProfile.LocalPlayerController, out ulong controller) || !Addressing.IsPlausible(controller) ||
                !memory.TryRead(controller + GameProfile.ControllerAcknowledgedPawn, out ulong candidatePawn) || !Addressing.IsPlausible(candidatePawn))
            {
                continue;
            }

            if (!memory.TryRead(candidatePawn + GameProfile.CharacterParameterComponent, out ulong candidateParameters) || !Addressing.IsPlausible(candidateParameters) ||
                !memory.TryRead(candidateParameters + GameProfile.ParameterIndividualParameter, out ulong candidateIndividual) || !Addressing.IsPlausible(candidateIndividual) ||
                !memory.TryRead(candidateIndividual + GameProfile.IndividualSaveParameter + GameProfile.SaveIsPlayer, out byte isPlayer) || isPlayer != 1 ||
                !memory.TryRead(candidatePawn + GameProfile.CharacterMovement, out ulong candidateMovement) || !Addressing.IsPlausible(candidateMovement))
            {
                continue;
            }

            controllerAddress = controller;
            pawn = candidatePawn;
            parameters = candidateParameters;
            individual = candidateIndividual;
            movement = candidateMovement;
            return true;
        }

        return false;
    }
}
