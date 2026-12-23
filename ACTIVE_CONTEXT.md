# Active context

Current source version is 1.5.4-preview.8, Steam build 27199634, Windows x64, solo.
The maintainer confirmed gameplay/UI validation on 2026-12-17 and authorized GitHub publication.

Changed areas: BuildOverlap four placement callers, attack catalog with 406 current IDs and legacy migration, PalSkillSync, simplified attack UI, ue4ss/TrainerSkillSync.

The Lua module synchronizes on the game thread and monitors registered Pals. Requires UE4SS and enabled.txt. Reapply after world/mod restart. Species-specific animations remain a compatibility limitation.

Release compilation passed without warnings/errors. Six slots across two Mossandas were directly checked. Subsequent automatic monitoring and UI validation were reported by the maintainer.

Do not publish scratch tools/OverlapAudit or generated artifacts. Existing binary release remains 1.5.3; this publication updates source and documentation.

Current release: PalTrainer 1.5.4-preview.10. Main project is src/TrainerMenu/PalTrainer.csproj and assembly/executable name is PalTrainer. Preserve internal namespaces, legacy local data paths, EXP IPC names, and TrainerSkillSync. README and workflow use the renamed project. Gameplay of the renamed binary is not yet validated. Build completed with NU1900 audit service availability warnings. Repository URL remains TrainerMenu-Palworld.

Local update 1.5.5-preview.1 targets Steam 27405241, game v1.1.1.106792. PE timestamp 6B20E3DB and image size 9C95000. New dump generated from running UE4SS; shared property offsets unchanged. GWorld and 333586 registry objects read successfully. Registry RVA and overlap signatures unchanged. Native EXP bridge rebuilt. Gameplay validation pending. No GitHub publication for this update yet.

Publishing 1.5.5-preview.2 with README, compatibility notes and CHANGELOG. Missing-altitude teleport uses current player height, without terrain tracing. Gameplay validation remains pending. Exclude scratch tools/OverlapAudit and local dumps from commit.
