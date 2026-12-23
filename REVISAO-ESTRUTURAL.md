# Inventário da revisão estrutural

Todos os arquivos C# de src foram analisados pelo parser. Isso verifica sintaxe e duplicações exatas, sem substituir testes em execução.

| Arquivo | Linhas | Métodos |
| --- | ---: | ---: |
| src/TrainerExpBridge/TrainerExpBridge.cs | 434 | 25 |
| src/TrainerMenu/UI/FeatureSwitch.cs | 153 | 11 |
| src/TrainerMenu/UI/GraphicsExtensions.cs | 33 | 2 |
| src/TrainerMenu/UI/InventoryNames.cs | 34 | 3 |
| src/TrainerMenu/UI/MainForm.Attributes.cs | 323 | 9 |
| src/TrainerMenu/UI/MainForm.cs | 1278 | 29 |
| src/TrainerMenu/UI/MainForm.Experience.cs | 88 | 3 |
| src/TrainerMenu/UI/MainForm.Inventory.cs | 353 | 10 |
| src/TrainerMenu/UI/MainForm.InventoryLayout.cs | 416 | 8 |
| src/TrainerMenu/UI/MainForm.Map.cs | 453 | 7 |
| src/TrainerMenu/UI/MainForm.PalActiveSkills.Appearance.cs | 61 | 2 |
| src/TrainerMenu/UI/MainForm.PalActiveSkills.cs | 585 | 17 |
| src/TrainerMenu/UI/MainForm.PalPassives.cs | 253 | 9 |
| src/TrainerMenu/UI/MainForm.Theme.cs | 100 | 7 |
| src/TrainerMenu/UI/MainForm.Travel.cs | 312 | 8 |
| src/TrainerMenu/UI/MainForm.Work.cs | 222 | 4 |
| src/TrainerMenu/UI/NumberStepper.cs | 139 | 6 |
| src/TrainerMenu/UI/PremiumButton.cs | 145 | 2 |
| src/TrainerMenu/UI/Program.cs | 13 | 1 |
| src/TrainerMenu/UI/RoundedPanel.cs | 46 | 2 |
| src/TrainerMenu/Core/Bridges/ExperienceMultiplierBridge.cs | 186 | 8 |
| src/TrainerMenu/Core/Game/GameObjectRegistry.cs | 74 | 3 |
| src/TrainerMenu/Core/Game/GameProfile.cs | 146 | 2 |
| src/TrainerMenu/Core/Game/GameWorld.cs | 9 | 1 |
| src/TrainerMenu/Core/Game/NamePoolLocator.cs | 116 | 5 |
| src/TrainerMenu/Core/Game/NativeFunctionLookup.cs | 54 | 2 |
| src/TrainerMenu/Core/Game/OwnedFunctionResolver.cs | 61 | 1 |
| src/TrainerMenu/Core/Memory/MemoryReader.cs | 510 | 29 |
| src/TrainerMenu/Core/Session/TrainerSession.cs | 438 | 14 |
| src/TrainerMenu/Core/Session/TrainerSession.Inventory.cs | 38 | 3 |
| src/TrainerMenu/Core/Session/TrainerSession.Pals.cs | 118 | 15 |
| src/TrainerMenu/Core/Session/TrainerSession.Travel.cs | 75 | 9 |
| src/TrainerMenu/Data/Catalogs/PalItemCatalog.cs | 54 | 2 |
| src/TrainerMenu/Data/Catalogs/PalSpeciesNames.cs | 45 | 3 |
| src/TrainerMenu/Features/Building/BuildMaterials.cs | 290 | 10 |
| src/TrainerMenu/Features/Building/BuildObjectLocator.cs | 44 | 2 |
| src/TrainerMenu/Features/Building/BuildOverlap.cs | 109 | 4 |
| src/TrainerMenu/Features/Crafting/FreeCrafting.cs | 257 | 9 |
| src/TrainerMenu/Features/Crafting/InstantCrafting.cs | 233 | 9 |
| src/TrainerMenu/Features/Inventory/InventoryItemEditor.cs | 485 | 13 |
| src/TrainerMenu/Features/Map/FastTravelEditor.cs | 283 | 12 |
| src/TrainerMenu/Features/Map/MapReveal.cs | 191 | 7 |
| src/TrainerMenu/Features/Map/MinimapPoiCatalog.cs | 86 | 4 |
| src/TrainerMenu/Features/Map/MinimapSurface.cs | 407 | 21 |
| src/TrainerMenu/Features/Pals/CaptureChance.cs | 183 | 9 |
| src/TrainerMenu/Features/Pals/PalActiveSkillEditor.cs | 474 | 25 |
| src/TrainerMenu/Features/Pals/PalAttributeEditor.cs | 197 | 7 |
| src/TrainerMenu/Features/Pals/PalCare.cs | 311 | 10 |
| src/TrainerMenu/Features/Pals/PalIdentity.cs | 16 | 1 |
| src/TrainerMenu/Features/Pals/PalPassiveMemoryEditor.cs | 221 | 9 |
| src/TrainerMenu/Features/Pals/PalReviveEditor.cs | 153 | 4 |
| src/TrainerMenu/Features/Pals/PalSkillSync.cs | 76 | 3 |
| src/TrainerMenu/Features/Pals/PalTravelEditor.cs | 373 | 13 |
| src/TrainerMenu/Features/Pals/WorkSuitabilityBridge.cs | 676 | 20 |
| src/TrainerMenu/Features/Player/MovementMultiplier.cs | 47 | 3 |
| src/TrainerMenu/Features/Player/NoWeightLimit.cs | 171 | 5 |
| src/TrainerMenu/Features/Player/PlayerNeedsEditor.cs | 228 | 8 |
| src/TrainerMenu/Features/Player/StaminaEditor.cs | 159 | 4 |
| src/TrainerMenu/Features/Player/TechnologyPointsEditor.cs | 111 | 4 |
| src/TrainerMenu/Features/World/ChestOverlay.cs | 175 | 9 |
| src/TrainerMenu/Features/World/WorldChests.cs | 314 | 11 |
| src/TrainerMenu/Features/World/WorldEspLocator.cs | 388 | 11 |

## Corpos repetidos com mais de 40 tokens
- PalActiveSkillEditor.cs.TryIdentify, PalPassiveMemoryEditor.cs.TryIdentify
