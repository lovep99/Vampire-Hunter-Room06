# Room06 validation scope — v1.1.0 Bell Warden

The December 8, 2026 revision uses Unity 6000.6.2f1, URP, Windows and Direct3D 11. It replaces the northern elite with the independent armored Bell Warden while preserving the chapter map, story and player controls.

## Current engine regression

**PASS 262 assertions** in actual Unity Play Mode. The final `qa-03.log` run exited with code 0, and the gate recorded no runtime errors, exceptions or failed assertions. The raw result is [ThirdPerson-PlayMode.txt](ThirdPerson-PlayMode.txt); a captured attack is shown in [Bell Warden ground wave](Screenshots/bell-warden.png).

The checks exercise native movement, animation and physics; camera orbit and real collider clearance; J/K contacts, directional F deflection, Space invulnerability and Shift jumping; the 3 m Q dash and original chapter seal; R resource costs; all four mandatory encounters, chapter interactions, language, death recovery and save reloads. The new elite checks include its separate mesh/avatar/controller/presentation, supported materials, bell weapon, autonomous footwork and actual damage to the player, delayed double sweep, locked attack direction, telegraph range boundaries, F interruption, posture break, ground-wave jump/dodge/mist avoidance, short rush and wall stopping, single health pool, defeat settlement and cancellation on player death.

The Boss was verified through this real-engine automated run and screenshots. The driver explicitly labels `SCRIPTED ROUTE` and `ISOLATED WARDEN FIXTURE`: it clears ordinary enemies through scripted damage, forces selected attacks through the real state machine, resets actor health/positions/cooldowns between isolated cases, and uses scripted damage to settle the route. It does not synthesize OS keyboard/mouse events. These results are not an unassisted human clear or a final difficulty/performance assessment.

## Current Windows manual checks

The new Windows build completed successfully and was launched interactively. Two manual attempts exercised the entry/sentry fight, J/K/R/Tab, mouse navigation and combat targeting, HP/BP changes, death and respawn, Esc settings, Chinese/English switching and exit. Neither attempt cleared the entry fight. **The new Boss was not reached, seen or fought during these Windows manual checks.** Boss coverage above comes from Unity automation and captured frames.

`manual-player-visible.log` shows normal shutdown and no runtime exception. It retains warnings about stripped or unsupported shaders for unused URP depth-of-field, motion-blur and Panini passes; this is not a claim of a completely warning-free player log. The original player save was preserved: its before/after SHA-256 is `33534cb7e81fc0dc82dfefe5104464eae22dc7d7d1326ee099c5aeb6e7ae7075`.

The delivered Windows folder contains **176 files / 236024197 bytes**, each SHA-256-matched against the new build. `BrokenFaith.exe` SHA-256 is `af88b840e599661ac63fc10ae27ac77dd97cd46b44df8a7ce60eb0dcfacfc99e`. The root-delivery package also matches the verified build package below; these checks are recorded in `root-delivery-check.json`.

## Current package verification

The v1.1.0 package contains **418 asset entries / 418 files**. Every asset and `.meta` was compared byte-for-byte with the current Unity project, and entry GUIDs matched. All **58 C# scripts** were extracted. The source project compiled in the actual Unity build; a separate package-only C# compiler run is not claimed.

The required Warden code, independent controller/materials, `ForgedBell.asset`, original `BellImpact.wav` and `DuelKeeper.prefab` are present. The keeper's serialized GUID dependency closure contains no MentorVampire model/avatar/controller or `ThroneRoomPresentation` component. Unused historical reference assets may remain elsewhere in the package. QA and Packages content is excluded. Package SHA-256: `f2a8ac7fd8c819675404326ea7c0aca3b30b9972154fe473b17b84f4280b01f8`.

The check report was generated after the final package export. Local evidence is under `.room06-update/warden-20261208`, including `qa-03.log`, `qa-output`, `unity-build.log`, `manual-player-visible.log`, `manual-check.json` and `package-check.json`. Unity 2022, other platforms, an empty-project package import and adjacent chapters have not been run. A complete manual chapter/Boss clear has not been performed for v1.1.0.

## Reproducing the engine check

The QA sources are in `Assets/Room06QA` in the source repository, and are deliberately excluded from the dependency package. For the provided scene, launch the matching Unity editor with `-batchmode -force-d3d11 -projectPath <this-project> -executeMethod Room06ThirdPersonGate.Run` and do not add `-quit`. The gate owns termination, creates an isolated random save directory, and uses a 600-second timeout. It writes output under `../.room06-update/warden-20261208/qa-output`, outside this project. Existing player progress is not reset.

## Historical v1.0.0 results — December 7

These results belong to the previous two-phase, blood-lock elite and do not certify the current Bell Warden:

- Core engine regression: 190 assertions passed, with no runtime errors, exceptions or failed assertions. It covered the previous native actions, camera, chapter route and two-phase keeper locks. Scripted route damage and accelerated phase advancement were explicitly labelled.
- Windows manual checks covered menus, language switching, map, click movement, J contact/BP gain, enemy HP damage and death recovery. A final UI-only change suppressed E prompts under H help; the rebuilt layout was manually checked in both languages, but the full 190-check sequence was not rerun after that UI change.
- The old dependency package had 392 entries matching its source project, and 56 extracted C# scripts compiled. Its SHA-256 was `f28453300d1572fee73ed1d371cd90861dee2427e08447443b46273816c51b4d`.
- The old Windows delivery contained 176 files / 239121600 bytes, checked against its build by SHA-256. It was restarted from the delivered directory and exited normally.
- The earlier 154-assertion expansion run used the older action controller and is also historical. None of these earlier results represents an unassisted human chapter clear or Unity 2022 verification.
