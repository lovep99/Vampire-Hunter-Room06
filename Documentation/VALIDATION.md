# Room06 validation scope — v1.2.0 presentation update

This revision uses Unity 6000.6.2f1, URP, Windows and Direct3D 11. It adapts the upstream chapter HUD, dialogue panels and field journal, and adds contextual story-camera shots. The independent Bell Warden, chapter world, original story content and accepted player controls are preserved.

## Current engine verification

Both suites ran in actual Unity Play Mode. The final presentation suite ran after the English-menu newline fix. The 262-check gameplay regression passed before that final HUD-only string-formatting fix; combat code did not change afterwards, but that suite was not rerun after the fix. Each reported gate recorded `PASS`, `exitCode: 0`, `runtimeError: false`, and its Windows editor process independently exited with code **0**.

| Suite | Actual result | Raw report |
| --- | --- | --- |
| Presentation, UI and cinematic integration, after the final HUD fix | **397 assertions passed** | [Presentation-PlayMode.txt](Presentation-PlayMode.txt) |
| Existing movement, combat, chapter and Warden regression, before the final HUD fix | **262 assertions passed** | [ThirdPerson-PlayMode.txt](ThirdPerson-PlayMode.txt) |

The presentation suite verifies rendered layouts at 1600×900, 1366×768 and 1280×720; the four Q/R/T/G skill cards, actual costs, healing, potion quantities and regeneration cooldown; Chinese/English text and choices; language-button font fit; map legend/objective separation; journal, skill guide and pause behavior. Cinematic checks exercise the actual camera transforms, framing and physical clearance, a temporary real wall, page/subtitle synchronization, skipping motion without selecting a choice, Escape, pause, repeat visits, remote journal reading, combat/death protection, save reloads and restoration of the free camera without leaking cameras, listeners or temporary lights. Captured renderer output includes [arrival](Screenshots/presentation-arrival.png), [altar choices](Screenshots/presentation-altar.png) and [journal](Screenshots/presentation-journal.png).

Interactive Windows testing exposed an English-menu defect missed by the earlier presentation runs: constructing the Chinese control guide registered a bare newline as a reverse translation for the air-attack suffix. Switching to English then inserted `in air` at unrelated line breaks. The fix changes only the HUD's language-specific newline concatenation, leaving the localization engine and combat unchanged. The complete 397-check suite was rerun in a fresh editor process, including Chinese-controls → English LF/CRLF/blank-paragraph preservation, the real English map body, the real English pause body with exactly one intended air-attack hint, and renderer screenshots of both menus.

The 262-check regression retains its previous assertions and waits for the new camera-return transition where required. It covers native movement/animation/physics, camera orbit and wall clearance, J/K attacks, directional F deflection, Space invulnerability, Shift jumping, the 3 m Q dash and seal, R costs, four mandatory encounters, story interactions, language, death recovery and save reloads. Warden checks cover the independent model/avatar/controller, weapon, actual attack damage, delayed double sweep and its range boundary, locked attack direction, F interruption, posture break, jump/dodge/mist avoidance of the ground wave, short rush and wall stopping, single health pool, defeat settlement and player-death cancellation.

These are engine-driven automated checks, not OS keyboard/mouse playback or an unassisted human chapter clear. The presentation driver explicitly identifies isolated story/resource fixtures; the combat driver identifies `SCRIPTED ROUTE` and `ISOLATED WARDEN FIXTURE`. The latter clears ordinary enemies with scripted damage, resets actor state between isolated cases and forces selected attacks through the real state machine. Screenshots establish captured appearance; assertion counts do not establish final difficulty, performance or every camera composition.

## Content preservation and team integration

`content-preservation-final.json` verifies the original source archive against its 60-entry SHA-256 manifest. **19 protected source files are byte-identical**, including world construction, player motion, Warden behavior/presentation and the save-state schema. **283 tracked assets** in the prefab, reference-asset, Warden and scene trees have no changes relative to baseline `a28b5af`.

Removing only the explicitly enumerated transient presentation hooks and the chapter-title correction makes the complete `Room06Story.cs` source equal to the baseline, after BOM/newline normalization. Original story bodies, choice labels, transaction conditions and ordering are therefore retained. The translation catalog changes only its existing arrival-title entry: `Chapter V` → `Chapter VI`, and `第五章` → `第六章`. `Room06Combat.cs` is not byte-identical: its sole addition is the read-only `RegenerationCooldown` getter used by the HUD; removing that line restores the baseline source. The earlier preliminary preservation report predates that getter and is superseded by the final report.

The separate team-integration patch for upstream `72f8ddbc94a56de29afcca459f2499a2733851c2` passed **12 installer-fixture tests** and **24 source-preservation checks**. Installer fixtures use exact upstream Git blobs in synthetic project folders; they test read-only checking, backups, payload integrity, refusal of unknown changes, repeat application, open-project locks and path/link guards. They did not modify the actual formal project. Formal HUD symbol/member inspection is a static audit, not a C# compile or Unity run. **The team project in Unity 2022, adjacent chapters and the formal five-card HUD have not been run.** The actual Unity 6 tests above exercise this standalone chapter's four-card HUD.

## Current Windows and package validation

The final v1.2.0 Windows build succeeded after the English-menu fix; `unity-build-final.log` records `ROOM06_WINDOWS_READY`, and the editor process exited with code 0. The root Windows delivery contains **176 files / 236100678 bytes**. Its complete file collection and every file's SHA-256 match that final build (`root-delivery-prepublication.json`).

On December 11 the delivered executable was launched with a new isolated save. The actual opening scene visibly showed the cinematic hunter close-up, letterbox, complete Chinese story body and Enter Chapel choice. Further input was aborted before dispatch, so the final manual keyboard/menu tour was not completed; the task-owned test process was then terminated. This is an opening-screen smoke check, not a manual chapter clear or a claim of normal interactive shutdown. The final bilingual menu coverage comes from the 397-check rendered engine run, including [the English map](Screenshots/presentation-map-en.png).

The original player save was unchanged during the resumed check: before/after SHA-256 `b3406e16368c022c9ccdd2ae8530b2cdec64427752d624bea91bccc341c0ba3f`. `manual-player-20261211.log` contains no runtime exception, but retains warnings for unused stripped/unsupported URP post-processing passes. The observation and save checks are recorded in `manual-check-20261211.json`.

The team patch is **139428 bytes / 31 ZIP entries**, including 10 manifest-listed payload files, all verified against their SHA-256 values. The root copy matches the final patch byte-for-byte: `8e1dbc6f246b26918c4a532fe3e273ae421861c0b9a8917b6adef1dd72ec821b`. It ships its guarded installer, manifest, instructions and review records together. This release does not export a new full standalone `.unitypackage` over the formal team project; the historical v1.1.0 package remains a separate artifact. Unity 2022 runtime verification remains outstanding.

## Reproducing the current engine checks

QA sources are in `Assets/Room06QA` in the standalone repository; the formal-team patch does not include them. Launch the matching editor with `-batchmode -force-d3d11 -projectPath <this-project> -executeMethod Room06PresentationGate.Run` for presentation, or `-executeMethod Room06ThirdPersonGate.Run` for the gameplay regression. Do not add `-quit`; each gate owns termination, creates an isolated random save directory and has a 600-second timeout. Existing player progress is not reset.

Current local evidence is under `../.room06-update/presentation-20261210`: `presentation-final-03.log`, `qa-output`, `legacy-regression.log`, `legacy-regression`, `content-preservation-final.json`, and `team-integration/review`. The two output directories contain `gate-result.json`, which persists the gate's PASS/FAIL decision, assertion count and requested exit code before the editor terminates. The process exit code was also checked independently for the reported runs. The initial 324-check and subsequent 383-check presentation runs are superseded by the final 397-check run.

## Historical v1.1.0 results — December 8

This revision introduced the independent armored Bell Warden. These build, manual-player and package results belong to v1.1.0, not the current presentation revision.

### Historical engine regression

The historical `qa-03.log` run passed **262 assertions**, exited with code 0 and recorded no runtime errors, exceptions or failed assertions. A captured attack is shown in [Bell Warden ground wave](Screenshots/bell-warden.png). Its archived raw evidence remains under `.room06-update/warden-20261208/qa-output`; the report linked above is the new v1.2.0 rerun.

The checks exercise native movement, animation and physics; camera orbit and real collider clearance; J/K contacts, directional F deflection, Space invulnerability and Shift jumping; the 3 m Q dash and original chapter seal; R resource costs; all four mandatory encounters, chapter interactions, language, death recovery and save reloads. The new elite checks include its separate mesh/avatar/controller/presentation, supported materials, bell weapon, autonomous footwork and actual damage to the player, delayed double sweep, locked attack direction, telegraph range boundaries, F interruption, posture break, ground-wave jump/dodge/mist avoidance, short rush and wall stopping, single health pool, defeat settlement and cancellation on player death.

The Boss was verified through this real-engine automated run and screenshots. The driver explicitly labels `SCRIPTED ROUTE` and `ISOLATED WARDEN FIXTURE`: it clears ordinary enemies through scripted damage, forces selected attacks through the real state machine, resets actor health/positions/cooldowns between isolated cases, and uses scripted damage to settle the route. It does not synthesize OS keyboard/mouse events. These results are not an unassisted human clear or a final difficulty/performance assessment.

### Historical Windows manual checks

The new Windows build completed successfully and was launched interactively. Two manual attempts exercised the entry/sentry fight, J/K/R/Tab, mouse navigation and combat targeting, HP/BP changes, death and respawn, Esc settings, Chinese/English switching and exit. Neither attempt cleared the entry fight. **The new Boss was not reached, seen or fought during these Windows manual checks.** Boss coverage above comes from Unity automation and captured frames.

`manual-player-visible.log` shows normal shutdown and no runtime exception. It retains warnings about stripped or unsupported shaders for unused URP depth-of-field, motion-blur and Panini passes; this is not a claim of a completely warning-free player log. The original player save was preserved: its before/after SHA-256 is `33534cb7e81fc0dc82dfefe5104464eae22dc7d7d1326ee099c5aeb6e7ae7075`.

The delivered Windows folder contains **176 files / 236024197 bytes**, each SHA-256-matched against the new build. `BrokenFaith.exe` SHA-256 is `af88b840e599661ac63fc10ae27ac77dd97cd46b44df8a7ce60eb0dcfacfc99e`. The root-delivery package also matches the verified build package below; these checks are recorded in `root-delivery-check.json`.

### Historical package verification

The v1.1.0 package contains **418 asset entries / 418 files**. Every asset and `.meta` was compared byte-for-byte with the current Unity project, and entry GUIDs matched. All **58 C# scripts** were extracted. The source project compiled in the actual Unity build; a separate package-only C# compiler run is not claimed.

The required Warden code, independent controller/materials, `ForgedBell.asset`, original `BellImpact.wav` and `DuelKeeper.prefab` are present. The keeper's serialized GUID dependency closure contains no MentorVampire model/avatar/controller or `ThroneRoomPresentation` component. Unused historical reference assets may remain elsewhere in the package. QA and Packages content is excluded. Package SHA-256: `f2a8ac7fd8c819675404326ea7c0aca3b30b9972154fe473b17b84f4280b01f8`.

The check report was generated after the final package export. Local evidence is under `.room06-update/warden-20261208`, including `qa-03.log`, `qa-output`, `unity-build.log`, `manual-player-visible.log`, `manual-check.json` and `package-check.json`. Unity 2022, other platforms, an empty-project package import and adjacent chapters have not been run. A complete manual chapter/Boss clear has not been performed for v1.1.0.

## Historical v1.0.0 results — December 7

These results belong to the previous two-phase, blood-lock elite and do not certify the current Bell Warden:

- Core engine regression: 190 assertions passed, with no runtime errors, exceptions or failed assertions. It covered the previous native actions, camera, chapter route and two-phase keeper locks. Scripted route damage and accelerated phase advancement were explicitly labelled.
- Windows manual checks covered menus, language switching, map, click movement, J contact/BP gain, enemy HP damage and death recovery. A final UI-only change suppressed E prompts under H help; the rebuilt layout was manually checked in both languages, but the full 190-check sequence was not rerun after that UI change.
- The old dependency package had 392 entries matching its source project, and 56 extracted C# scripts compiled. Its SHA-256 was `f28453300d1572fee73ed1d371cd90861dee2427e08447443b46273816c51b4d`.
- The old Windows delivery contained 176 files / 239121600 bytes, checked against its build by SHA-256. It was restarted from the delivered directory and exited normally.
- The earlier 154-assertion expansion run used the older action controller and is also historical. None of these earlier results represents an unassisted human chapter clear or Unity 2022 verification.
