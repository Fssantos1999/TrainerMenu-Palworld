namespace TrainerMenuExternal;

internal static class GameProfile
{
    // Offsets copied from the UE4SS SDK generated from the user's Palworld build.
    public const ulong WorldGameInstance = 0x1B8;          // Script/Engine/World.hpp
    public const ulong GameInstanceLocalPlayers = 0x38;    // Script/Engine/GameInstance.hpp
    public const ulong PalGameInstanceCharacterDatabase = 0x5A0; // Script/Pal/PalGameInstance.hpp
    public const ulong LocalPlayerController = 0x30;       // Script/Engine/Player.hpp
    public const ulong ControllerAcknowledgedPawn = 0x338; // Script/Engine/PlayerController.hpp
    public const ulong CharacterMovement = 0x320;          // Script/Engine/Character.hpp
    public const ulong CharacterParameterComponent = 0x638;// Script/Pal/PalCharacter.hpp
    public const ulong ParameterIndividualParameter = 0x178; // Script/Pal/PalCharacterParameterComponent.hpp
    public const ulong IndividualSaveParameter = 0x3E0;       // Script/Pal/PalIndividualCharacterParameter.hpp
    public const ulong SaveIsPlayer = 0xB0;
    public const ulong SaveLevel = 0x20;                      // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveCondenserRank = 0x21;              // Rank, 1 for a Pal with zero stars
    public const ulong SaveExperience = 0x28;                  // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveTalentHp = 0x80;                    // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveTalentMelee = 0x81;                  // Talent_Melee
    public const ulong SaveTalentShot = 0x82;                   // Talent_Shot
    public const ulong SaveTalentDefense = 0x83;               // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveFullStomach = 0x84;                // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong SaveHungerType = 0x128;                // EPalStatusHungerType (uint8)
    public const ulong SaveMaxFullStomach = 0x16C;            // Script/Pal/PalIndividualCharacterSaveParameter.hpp
    public const ulong MovementMaxWalkSpeed = 0x1F8;       // Script/Engine/CharacterMovementComponent.hpp
    public const ulong MovementJumpZVelocity = 0x17C;      // Script/Engine/CharacterMovementComponent.hpp
    public const ulong ParameterInvulnerable = 0xA2;       // Script/Pal/PalCharacterParameterComponent.hpp
    public const ulong ParameterInfiniteStamina = 0xC8;    // Script/Pal/PalCharacterParameterComponent.hpp
    public const ulong WorldNetDriver = 0x38; // Script/Engine/World.hpp
    public const ulong ControllerPlayerState = 0x298; // Script/Engine/Controller.hpp
    public const ulong PlayerStateOtomoData = 0x628; // Script/Pal/PalPlayerState.hpp
    public const ulong PlayerStateInventoryData = 0x638; // Script/Pal/PalPlayerState.hpp
    public const ulong PlayerStateUserId = 0x598; // PalPlayerState.PlayerUId
    public const ulong PlayerInventoryOwnerId = 0x1AC; // PalPlayerInventoryData.OwnerPlayerUId
    public const ulong PlayerStateTechnologyData = 0x648; // Script/Pal/PalPlayerState.hpp
    public const ulong PlayerInventoryCurrentWeight = 0x184; // Script/Pal/PalPlayerInventoryData.hpp
    public const ulong PlayerInventoryMaximumWeight = 0x188; // Script/Pal/PalPlayerInventoryData.hpp
    public const ulong PlayerInventoryCachedMaximumWeight = 0x18C; // Script/Pal/PalPlayerInventoryData.hpp
    public const ulong TechnologyPoint = 0x150; // Script/Pal/PalTechnologyData.hpp
    public const ulong AncientTechnologyPoint = 0x154; // Script/Pal/PalTechnologyData.hpp
    public const ulong PalGameInstanceMasterDataTables = 0x4C8; // Script/Pal/PalGameInstance.hpp
    public const ulong PalGameInstancePassiveSkillManager = 0x5D0; // Script/Pal/PalGameInstance.hpp
    public const ulong PassiveSkillDataTable = 0x28; // Script/Pal/PalPassiveSkillManager.hpp
    public const ulong PalMasterDataTablesItemRecipeAccess = 0x40; // Script/Pal/PalMasterDataTables.hpp
    public const ulong PalMasterDataTablesItemRecipeData = 0x38; // Script/Pal/PalMasterDataTables.hpp
    public const ulong PalMasterDataTableAccessDataTable = 0x28; // Script/Pal/PalMasterDataTableAccessBase.hpp
    public const ulong PalMapObjectManagerBuildOperator = 0x2B0; // Script/Pal/PalMapObjectManager.hpp
    public const ulong PalBuildOperatorDataMap = 0xA8; // Script/Pal/PalBuildOperator.hpp
    public const ulong BuildObjectDataMapRows = 0x28; // Script/Pal/PalBuildObjectDataMap.hpp
    public const ulong BuildObjectRequiredWork = 0x24; // Script/Pal/PalBuildObjectData.hpp
    public const ulong BuildObjectMaterial1Count = 0x3C; // Script/Pal/PalBuildObjectData.hpp
    public const ulong BuildObjectMaterial2Count = 0x48; // Script/Pal/PalBuildObjectData.hpp
    public const ulong BuildObjectMaterial3Count = 0x54; // Script/Pal/PalBuildObjectData.hpp
    public const ulong BuildObjectMaterial4Count = 0x60; // Script/Pal/PalBuildObjectData.hpp
    public const ulong RecipeWorkAmount = 0x14; // Script/Pal/PalItemRecipe.hpp
    public const ulong RecipeMaterials = 0x24; // Script/Pal/PalItemRecipe.hpp
    public const ulong DataTableRowStruct = 0x28; // Script/Engine/DataTable.hpp
    public const ulong CompositeDataTableParents = 0xB0; // Script/Engine/CompositeDataTable.hpp

    public const ulong IndividualInstanceGuid = 0x330 + 0x10; // IndividualId.InstanceId
    public const ulong IndividualActor = 0x328;
    public const ulong SaveAddedRanks = 0x2E0;
    public const ulong CaptureSphereLevelMap = 0x14D0;

    // Steam 27405241. PE metadata from the installed Shipping executable.
    public static bool MatchesBuild(MemoryReader memory) =>
        memory.ModuleSize == 0x9C95000 &&
        memory.TryRead(memory.ModuleBase + 0x3C, out int pe) && pe is >= 0x40 and <= 0x1000 &&
        memory.TryRead(memory.ModuleBase + (ulong)pe, out uint signature) && signature == 0x4550 &&
        memory.TryRead(memory.ModuleBase + (ulong)pe + 8, out uint stamp) && stamp == 0x6B20E3DB;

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
        if (!GameProfile.MatchesBuild(memory))
        {
            status = "Este perfil exige Palworld Steam build 27405241.";
            return false;
        }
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
        var offset = (long)instructionOffset + GameProfile.GWorldInstructionSize + displacement;
        if (offset < 0 || offset > image.Length - sizeof(ulong))
        {
            status = "Referencia GWorld fora do intervalo esperado.";
            return false;
        }

        var candidateStorage = checked(memory.ModuleBase + (ulong)offset);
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
