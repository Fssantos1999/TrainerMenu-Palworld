# Active context

PalTrainer 1.6.0-preview.9 — Dark Amber. Windows x64, Steam build 27405241, solo.
The Windows Forms UI shares DarkAmber and AmberFilter. UI smoke coverage includes nine pages, catalog filters, selection, formatting, profile migration and undo.
TrainerSkillSync handles registered solo Pals and checks cooldowns after common attacks. Skill execution depends on target and species.
TrainerWorldTime uses a renewable pause with automatic release. Resume the cycle before restarting UE4SS.
The release ZIP requires .NET Desktop Runtime 10 x64 and ships the EXP bridge and both UE4SS modules. The generator is excluded.
Set ATTACK_PREVIEW to a writable PNG path before running UiSmoke to exercise repeated attack selection and check contrast. Local smoke tests passed. Full gameplay regression for the visual update remains outstanding.
