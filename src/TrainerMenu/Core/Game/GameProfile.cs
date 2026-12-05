namespace TrainerMenuExternal;

internal static class GameProfile
{
    // Offsets copied from the UE4SS SDK generated from the user's Palworld build.
    public const ulong WorldGameInstance = 0x1B8;          // Script/Engine/World.hpp
    public const ulong GameInstanceLocalPlayers = 0x38;    // Script/Pal/GameInstance.hpp
    public const ulong PalGameInstanceCharacterDatabase = 0x5A0; // Script/Pal/PalGameInstance.hpp
    public const ulong LocalPlayerController = 0x30;       // Script/Engine/Player.hpp
    public const ulong ControllerAcknowledgedPawn = 0x338; // Script/Engine/PlayerController.hpp
    public const ulong CharacterMovement = 0x320;          // Script/Engine/Character.hpp
    public const ulong CharacterParameterComponent = 0x630;// Script/Pal/PalCharacter.hpp
    public const ulong ParameterIndividualParameter = 0x178; // Script/Pal/PalCharacterParameterComponent.hpp
    public const ulong IndividualSaveParameter = 0x3D0;       // Script/Pal/PalIndividualCharacterParameter.hpp
    public const ulong SaveLevel = 0x20;                      // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveCondenserRank = 0x21;              // Rank, 1 for a Pal with zero stars
    public const ulong SaveExperience = 0x28;                  // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveTalentHp = 0x80;                    // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveTalentMelee = 0x81;                  // Talent_Melee
    public const ulong SaveTalentShot = 0x82;                   // Talent_Shot
    public const ulong SaveTalentDefense = 0x83;               // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveFullStomach = 0x84;                // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveMaxFullStomach = 0x16C;            // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong MovementMaxWalkSpeed = 0x1F8;       // Script/Engine/CharacterMovementComponent.hpp
    public const ulong MovementJumpZVelocity = 0x17C;      // Script/Engine/CharacterMovementComponent.hpp
    public const ulong ParameterInvulnerable = 0xA2;       // Script/Pal/PalCharacterParameterComponent.hpp
    public const ulong ParameterInfiniteStamina = 0xC8;    // Script/Pal/PalCharacterParameterComponent.hpp
    public const ulong WorldNetDriver = 0x38; // Script/Engine/World.hpp

    // Candidate signature for the Steam 1.0.5 / Build 25246127 profile.
    // The runtime scanner requires exactly one match before enabling controls.
    public static readonly int?[] GWorldSignature =
    [
        0x48, 0x8B, 0x05, null, null, null, null, 0xEB, 0x05
    ];

    public const int GWorldDisplacementOffset = 3;
    public const int GWorldInstructionSize = 7;
}

internal static class GWorldResolver
{
    public static bool TryResolve(MemoryReader memory, out ulong storageAddress, out string status)
    {
        storageAddress = 0;
        if (!memory.TryReadModule(out var image) || image is null)
        {
            status = "Nao foi possivel ler o modulo do jogo para procurar GWorld.";
            return false;
        }

        var matches = new List<int>(1);
        var signature = GameProfile.GWorldSignature;
        for (var i = 0; i <= image.Length - signature.Length; i++)
        {
            var found = true;
            for (var j = 0; j < signature.Length; j++)
            {
                if (signature[j] is int expected && image[i + j] != expected)
                {
                    found = false;
                    break;
                }
            }

            if (found)
            {
                matches.Add(i);
                if (matches.Count > 1)
                {
                    status = "Assinatura GWorld ambigua; perfil bloqueado.";
                    return false;
                }
            }
        }

        if (matches.Count != 1)
        {
            status = "Assinatura GWorld nao encontrada; este build precisa de um perfil atualizado.";
            return false;
        }

        var instructionOffset = matches[0];
        var displacement = BitConverter.ToInt32(image, instructionOffset + GameProfile.GWorldDisplacementOffset);
        var resolved = unchecked((long)memory.ModuleBase + instructionOffset + GameProfile.GWorldInstructionSize + displacement);
        if (resolved <= 0 || !Addressing.IsPlausible((ulong)resolved))
        {
            status = "Referencia GWorld fora do intervalo esperado.";
            return false;
        }

        var candidateStorage = (ulong)resolved;
        if (!memory.TryRead(candidateStorage, out ulong world) || !Addressing.IsPlausible(world))
        {
            status = "A assinatura foi encontrada, mas GWorld nao passou na validacao.";
            return false;
        }

        storageAddress = candidateStorage;
        status = "Perfil encontrado; aguardando personagem local...";
        return true;
    }
}
