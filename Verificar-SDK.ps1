param([Parameter(Mandatory)][string]$Sdk)
$ErrorActionPreference = "Stop"
$root = Join-Path $Sdk "src/UE4SS_SDK/Script"
$profile = Get-Content "$PSScriptRoot/src/TrainerMenu/Core/Game/GameProfile.cs" -Raw
$fields = @"
WorldGameInstance Engine/World OwningGameInstance
WorldNetDriver Engine/World NetDriver
GameInstanceLocalPlayers Engine/GameInstance LocalPlayers
PalGameInstanceCharacterDatabase Pal/PalGameInstance DatabaseCharacterParameter
LocalPlayerController Engine/Player PlayerController
ControllerAcknowledgedPawn Engine/PlayerController AcknowledgedPawn
CharacterMovement Engine/Character CharacterMovement
CharacterParameterComponent Pal/PalCharacter CharacterParameterComponent
ParameterIndividualParameter Pal/PalCharacterParameterComponent IndividualParameter
ParameterInvulnerable Pal/PalCharacterParameterComponent bIsEnableMuteki
ParameterInfiniteStamina Pal/PalCharacterParameterComponent bIsInfinitySP
IndividualSaveParameter Pal/PalIndividualCharacterParameter SaveParameter
IndividualActor Pal/PalIndividualCharacterParameter IndividualActor
IndividualInstanceGuid Pal/PalIndividualCharacterParameter IndividualId Pal/PalInstanceID InstanceId
MovementMaxWalkSpeed Engine/CharacterMovementComponent MaxWalkSpeed
MovementJumpZVelocity Engine/CharacterMovementComponent JumpZVelocity
CaptureSphereLevelMap Pal/PalGameSetting CaptureSphereLevelMap
SaveLevel Save Level
SaveCondenserRank Save Rank
SaveExperience Save Exp
SaveTalentHp Save Talent_HP
SaveTalentMelee Save Talent_Melee
SaveTalentShot Save Talent_Shot
SaveTalentDefense Save Talent_Defense
SaveFullStomach Save FullStomach
SaveMaxFullStomach Save MaxFullStomach
SaveAddedRanks Save GotWorkSuitabilityAddRankList
SaveIsPlayer Save IsPlayer
ControllerPlayerState Engine/Controller PlayerState
PlayerStateOtomoData Pal/PalPlayerState OtomoData
PlayerStateInventoryData Pal/PalPlayerState InventoryData
PlayerStateTechnologyData Pal/PalPlayerState TechnologyData
PlayerInventoryCurrentWeight Pal/PalPlayerInventoryData NowItemWeight
PlayerInventoryMaximumWeight Pal/PalPlayerInventoryData MaxInventoryWeight
PlayerInventoryCachedMaximumWeight Pal/PalPlayerInventoryData MaxInventoryWeight_Cached
TechnologyPoint Pal/PalTechnologyData TechnologyPoint
AncientTechnologyPoint Pal/PalTechnologyData bossTechnologyPoint
PalGameInstanceMasterDataTables Pal/PalGameInstance MasterDataTables
PalMasterDataTablesItemRecipeAccess Pal/PalMasterDataTables Access_ItemRecipeDataTable
PalMasterDataTablesItemRecipeData Pal/PalMasterDataTables ItemRecipeDataTable
PalMasterDataTableAccessDataTable Pal/PalMasterDataTableAccessBase DataTable
PalMapObjectManagerBuildOperator Pal/PalMapObjectManager BuildOperator
PalBuildOperatorDataMap Pal/PalBuildOperator DataMap
BuildObjectDataMapRows Pal/PalBuildObjectDataMap BuildObjectDataIdMap
BuildObjectRequiredWork Pal/PalBuildObjectData RequiredBuildWorkAmount
BuildObjectMaterial1Count Pal/PalBuildObjectData Material1_Count
BuildObjectMaterial2Count Pal/PalBuildObjectData Material2_Count
BuildObjectMaterial3Count Pal/PalBuildObjectData Material3_Count
BuildObjectMaterial4Count Pal/PalBuildObjectData Material4_Count
RecipeWorkAmount Pal/PalItemRecipe WorkAmount
RecipeMaterials Pal/PalItemRecipe Material1_Id
DataTableRowStruct Engine/DataTable RowStruct
CompositeDataTableParents Engine/CompositeDataTable ParentTables
"@
function Get-FieldOffset($type,$field) {
    if($type -eq "Save"){$type="Pal/PalIndividualCharacterSaveParameter"}
    $header=Get-Content "$root/$type.hpp" -Raw
    if($header -cnotmatch "\s$field\{\};\s*// (0x[0-9A-Fa-f]+)") {throw "$type.$field ausente"}
    return [int]$Matches[1]
}
$count=0
foreach($line in $fields.Split([char]10)){
    $key,$type,$field,$inner,$member=$line.Trim().Split(" ")
    $actual=Get-FieldOffset $type $field
    if($inner){$actual+=Get-FieldOffset $inner $member}
    if($profile -cnotmatch "const ulong $key = (0x[0-9A-F]+)(?: \+ (0x[0-9A-F]+))?;"){throw "$key ausente"}
    $expected=[int]$Matches[1]+[int]$Matches[2]
    if($actual -ne $expected){throw "$key diverge do SDK"}
    $count++
}
if($count -ne [regex]::Matches($profile,'public const ulong ').Count){throw "Perfil incompleto"}
"$count constantes conferidas"
