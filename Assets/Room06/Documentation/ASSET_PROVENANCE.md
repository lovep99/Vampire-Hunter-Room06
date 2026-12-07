# Room 06 asset provenance · 2026-12-05

## December 7 third-person action revision

The active player, human Crimson Keeper, animation presentation, camera and combat HUD now derive from [FANSHU-0826/Vampire-Hunter, finale/throne-room-20261206](https://github.com/FANSHU-0826/Vampire-Hunter/tree/finale/throne-room-20261206), commit `4393f58d4506e08fc0bea1d6588b824172a99db1`, `ThroneRoomPrototype`. The supplied video matches this separate prototype, not its older main-branch CombatLab.

The copied `Demo/Characters/{Hunter,LatestRogue,MentorVampire}` and `Resources/{Combat,Sfx,Typography}` live in `Assets/Room06/ReferenceAssets`. Their GUIDs are remapped to isolate model import settings from other chapters. Source LFS content was verified by SHA-256 before import; the manifest is `.room06-update/thirdperson-20261207/reference-assets.json`. Standard materials are adapted to URP; the rig, clips, grip importers, dagger, procedural pose layers, trails, impact effects and sound cues originate in the reference. Code is namespaced under `Room06Duel`, with chapter adapters for multi-enemy encounters, navigation and persistent story state. Blood dash is intentionally shortened to 3 m at the user's request. Room 08's plot, voice dialogue, ending controller and throne-room map were not imported into Room 06.

The upstream README credits KayKit Adventurers and Character Animations plus Quaternius Universal Animation Library as CC0 animation sources. Models and sounds retain the upstream provenance and associated team license records. Crimson Text SemiBold includes its SIL OFL in `ReferenceAssets/Resources/Typography/OFL.txt`; Chinese continues to use Noto Sans SC below. No additional Sketchfab download was necessary.

The reference's handheld Viking Village torch and its dependencies are copied separately into `ReferenceAssets/VikingTorch`, with remapped GUIDs. `viking-torch-manifest.json` records their source SHA-256 values. Smoke, sparks and held colliders are removed as in the reference; isolated URP materials and a small additive particle shader adapt the existing fire texture to this project's renderer. No shared Viking Village material is overwritten.

Earlier sections below describe the previous implementation. Ordinary zombie/blood-beast animation dependencies and the chapel environment remain in use; the former beast-shaped keeper, overhead camera, held guard, C combo and old skill-slot HUD have been superseded.

This chapter update reuses the user-provided [Vampire-Hunter repository](https://github.com/JeremiahTaorong/Vampire-Hunter) at commit `03741ed73c16193057a36b09813604dc133231d5`. The earlier chapter was based on `91645b1f5d9a39ef0f33136c56cf2aec0f59a013`. No repository push is part of this delivery.

## Upstream material reused

- `Assets/Demo/CombatTest_20261129`: original playable motion graph, contact-based melee, alternating cuts, held guard, dodge, combo, enemy decision logic and source test scene. Room 06 extracts separate prefabs and adds chapter hooks with neutral defaults to `CombatFighter`. Original README is retained beside these scripts.
- `Assets/Demo/Characters/HoodedRogueReview`: hooded hunter, sword, motion clips and imported animation libraries from the repository, including its Mixamo motion imports. These are not newly licensed by this update.
- Repository zombie and Creep Horror Creature models and motion libraries: reused by the forecourt, archive, vestry, sentries and Crimson Keeper encounters. The December 7 expansion replaces the former optional trial.
- `Assets/Chapters/LibraryHall`: Monastery PBR floor, ashlar and carved stone materials, gothic columns, open book and existing material dependencies. Original source notes are in the upstream LibraryHall README.
- `Assets/Chapters/Courtyard/ThirdParty`: hooded figure statue, gothic arch, stone pillar and ivy. The upstream change log identifies these as assets supplied to the project. A separate license text was not present for some of these files; retain the original provenance and project licenses when sharing the project.
- `Assets/Demo/CathedralTest`: altar, chandelier, windows, buttress and carved door meshes/materials. The imported `Source/SigilsVault_LICENSE.txt` is retained (CC0).
- The earlier chapter's Viking Village footsteps, material dependencies and authored hunter badge remain available.

Paths and files above inherit their original licenses. This chapter does not relicense third-party content as a whole. Use the team's original asset receipts and license records when distributing outside the course.

## Fonts added in this update

- [Cinzel](https://github.com/google/fonts/tree/main/ofl/cinzel), from Google Fonts, SIL Open Font License 1.1. License: `Resources/Fonts/Cinzel-OFL.txt`.
- [Barlow](https://github.com/google/fonts/tree/main/ofl/barlow), from Google Fonts, SIL Open Font License 1.1. License: `Resources/Fonts/Barlow-OFL.txt`.
- [Noto Sans SC](https://github.com/notofonts/noto-cjk/tree/main/Sans/SubsetOTF/SC), regular static OpenType font from the Noto CJK project, added December 7 for portable Simplified Chinese text. Source: `Sans/SubsetOTF/SC/NotoSansSC-Regular.otf`; SIL Open Font License 1.1 retained as `Resources/Fonts/NotoSansSC-OFL.txt`. Font data is bundled, so the game does not rely on a font installed on the player's computer.

## Chapter implementation

The chapter camera, presentation, generated chapel layout, lighting arrangement, dust/mist shader, HUD, chapter story integration, single-chapter persistence, synthesized chapel music/feedback and adapters are local implementation. Added environmental details use the repository assets listed above. No external game/environment asset pack was needed.

## December 7 expansion

Connected forecourt, archive, vestry and northern sanctum geometry reuses this same chapel kit. The upstream `LibraryHall` README specifies a 42 × 30 m room; the upstream Courtyard builder/config uses 64 × 72 m. The new chapel uses approximately 2,550 m² of connected floor plates, with four persisted encounters and two evidence routes. Navigation-aware enemy decisions and the guardian's blood-mark/enrage mechanics are chapter code; imported animation clips and contact damage are retained. Chinese and English translations and the chapter map are local additions. No new environment model pack was downloaded.
