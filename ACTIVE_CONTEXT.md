# Active context

Current source version is 1.5.4-preview.8, Steam build 27199634, Windows x64, solo.
The maintainer confirmed gameplay/UI validation on 2026-12-17 and authorized GitHub publication.

Changed areas: BuildOverlap four placement callers, attack catalog with 406 current IDs and legacy migration, PalSkillSync, simplified attack UI, ue4ss/TrainerSkillSync.

The Lua module synchronizes on the game thread and monitors registered Pals. Requires UE4SS and enabled.txt. Reapply after world/mod restart. Species-specific animations remain a compatibility limitation.

Release compilation passed without warnings/errors. Six slots across two Mossandas were directly checked. Subsequent automatic monitoring and UI validation were reported by the maintainer.

Do not publish scratch tools/OverlapAudit or generated artifacts. Existing binary release remains 1.5.3; this publication updates source and documentation.
