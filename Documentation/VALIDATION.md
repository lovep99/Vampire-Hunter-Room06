# Room06 validation scope

The release uses Unity 6000.6.2f1, URP 17.6.0, Windows and Direct3D 11.

- Core engine regression: **PASS 190 assertions**, no runtime errors, exceptions or failed assertions. The raw result is [ThirdPerson-PlayMode.txt](ThirdPerson-PlayMode.txt).
- Exercises native movement/animation/physics, camera orbit and collision, actual melee/projectile contacts, directional deflection, dodge expiry, jump/landing, 3m mist/seal crossing, burst resource costs, four mandatory encounters, two-phase keeper locks, chapter interactions and persistence.
- The driver explicitly labels scripted route damage and accelerated phase advancement. This is not an unassisted human playthrough, a performance benchmark or a final difficulty assessment.
- Windows manual checks covered menus, language switching, map, click movement, J contact/BP gain, enemy HP damage and death recovery. A final UI-only change suppressed E prompts under H help, then the game/package were rebuilt and that layout was manually verified in both languages. The full 190-check sequence was not rerun after this UI-only change.
- Final dependency package: 392 entries matched the source project; 56 extracted C# scripts compiled. Package SHA-256: `f28453300d1572fee73ed1d371cd90861dee2427e08447443b46273816c51b4d`.
- Final Windows delivery: 176 files, 239121600 bytes, SHA-256 checked against the build. It was restarted from the delivered directory and exited normally.
- Unity 2022, other platforms, an empty-project package import and adjacent chapters have not been run.

The actual QA sources are in `Assets/Room06QA`. For the provided scene, launch the matching Unity editor with `-batchmode -force-d3d11 -projectPath <this-project> -executeMethod Room06ThirdPersonGate.Run` and do not add `-quit`. The gate owns termination, creates an isolated random save directory, and uses a 600-second timeout. It writes output under `../.room06-update/thirdperson-20261207/qa-output`, outside this project. Existing player progress is not reset.
