# Active context

Current local source/package: PalTrainer 1.5.5-preview.5, Windows x64, .NET 10, solo.
Supported profile: Palworld v1.1.1.106792, Steam build 27405241; timestamp 6B20E3DB, image size 9C95000.
Latest prior published release: 1.5.5-preview.2. Source publication to GitHub main authorized by maintainer; binary release remains preview.2.

Objective: consolidate the structural refactor and generate a test package while preserving behavior.
MainForm split by feature; custom controls extracted. TrainerSession split into Inventory/Pals/Travel partials.
GameWorld and PalIdentity share existing checks. OwnedFunctionResolver centralizes byte-identical life/stamina function lookup.
Active skill UI shares snapshot/application result handling.
Preserve internal namespaces, legacy local storage, EXP IPC, TrainerSkillSync and all game profile/memory guards.

Validation: Roslyn syntax inventory covers 62 src files / 509 methods; moved method tokens compared.
Release app build/publish passed; Native AOT EXP publish passed.
tools/UiSmoke tests nine-page navigation, legacy skill migration, valid selections and duplicate/invalid rejection.
NU1900 remains due unavailable NuGet audit endpoint.
No gameplay regression performed. No claim of exhaustive manual line-by-line audit.
See REFATORACAO.md and REVISAO-ESTRUTURAL.md for scope and limits.

Test package: ../PalTrainer-1.5.5-preview.5.zip; framework-dependent .NET Desktop Runtime 10 x64.
Contains Assets, native EXP DLL and ue4ss/Mods/TrainerSkillSync.
Exclude scratch tools/OverlapAudit and local dumps from publication.
Build and UiSmoke rerun successfully before source publication. Next step: maintainer gameplay regression; publish a new binary release only when requested.
