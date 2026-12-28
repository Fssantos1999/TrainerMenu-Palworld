# Active context

PalTrainer 1.6.0 — Dark Amber. Windows x64, Steam build 27405241, solo.
The Windows Forms UI shares DarkAmber and AmberFilter. UI smoke coverage includes nine pages, catalog filters, selection, formatting, profile migration and undo.
TrainerSkillSync handles registered solo Pals and checks cooldowns after common attacks. Skill execution depends on target and species.
TrainerWorldTime uses a renewable pause with automatic release. Resume the cycle before restarting UE4SS.
Set ATTACK_PREVIEW to a writable PNG path before running UiSmoke to exercise repeated attack selection and check contrast. Local smoke tests passed. Full gameplay regression for the visual update remains outstanding.

The framework-dependent x64 ZIP requires .NET Desktop Runtime 10 x64. Build the Native AOT EXP bridge first. Ship TrainerSkillSync, TrainerWorldTime, TrainerNoClip v3 and TrainerWildPal v6, including species.txt. Keep the module and app versions together.
Release build and offline UiSmoke passed. NoClip uses a renewable lease with Shift turbo 1–50x. Check streaming at high speed in gameplay. Only 342 of 406 attack IDs are selectable in this build. Passive IDs are checked against the loaded table.
Wild encounters are experimental. The v5 solo test created one unowned level 10 Lamball, but timed out in the UI. It remained loaded over 1 km away. The v6 confirmation passed offline with valid and invalid group simulations. Live confirmation, initial distance and encounter lifetime remain unverified. Do not reuse older prototypes.
