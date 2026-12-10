# Third-party notices / 第三方来源与署名

本文件记录 Room 06 随工程提供的第三方内容及已核实的来源，不是整个工程的统一许可证，也不改变原作者的许可。核查依据是随附许可文本、项目已有来源记录和上游 README；未找到明确授权文本的项目在末尾单独说明。

## 上游工程与代码

- [JeremiahTaorong/Vampire-Hunter](https://github.com/JeremiahTaorong/Vampire-Hunter)，本章基础版本 `03741ed73c16193057a36b09813604dc133231d5`：普通敌人、动作资源、既有地图素材及工程模块。保留原有代码和资源署名。
- [FANSHU-0826/Vampire-Hunter — finale/throne-room-20261206](https://github.com/FANSHU-0826/Vampire-Hunter/tree/4393f58d4506e08fc0bea1d6588b824172a99db1/ThroneRoomPrototype)，提交 `4393f58d4506e08fc0bea1d6588b824172a99db1`：当前玩家动作、人物表现、镜头、界面和技能特效来自 `ThroneRoomPrototype`。Room 06 进行了命名空间隔离、章节状态与多敌人适配、URP 适配，并按本章要求缩短血雾位移。12 月 7 日旧精英曾使用其 Boss 与血锁/觉醒代码；当前执钟者的战斗逻辑和武器表现已独立重做，原参考文件的来源署名仍保留。

上述本地来源没有提供适用于整个仓库的统一 LICENSE，因此这里不将其代码或全部素材重新标为 MIT、CC0 或其他统一许可。更详细的实现来源见 [ASSET_PROVENANCE.md](Assets/Room06/Documentation/ASSET_PROVENANCE.md) 与 [COMBAT_INTEGRATION.md](Assets/Room06/Documentation/COMBAT_INTEGRATION.md)。

## 音效

以下署名依据[参考工程的音频来源说明](https://github.com/FANSHU-0826/Vampire-Hunter/blob/4393f58d4506e08fc0bea1d6588b824172a99db1/ThroneRoomPrototype/README.md#chapter-audio-credits)。资源位于 `Assets/Room06/ReferenceAssets/Resources/Sfx`。原声音在参考工程中经过剪辑、组合或分层；Room 06 复用这些处理后的文件，并改变触发、音量及空间播放方式。

| 内容 | 作者与原作品 | 原许可 | 使用和改编情况 |
|---|---|---|---|
| 刀刃挥动，`Blade/Swing*.wav` | artisticdude — [Swishes Sound Pack](https://opengameart.org/content/swishes-sound-pack) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 参考工程选取的挥动录音；本章按实际挥刀时机播放。 |
| 金属交击及门声来源 | StarNinjas — [Sword attacks and clashes](https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes)、[4 Door Closes](https://opengameart.org/content/4-door-closes) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 用于参考工程的交击与门声处理；本章保留其 `Steel` 与相关声音资源。 |
| 受击、落地、反制及门声中的木材和金属层 | rubberduck — [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 参考工程将原录音组合成受击、落地和反制等效果；本章复用处理结果。 |
| `AwakeningImpact.wav`、`AwakeningRiser.wav`、`BloodPact.wav` 的来源音效 | **JC Sounds — [Fantasy SFX Pack Vol 1](https://opengameart.org/content/jc-sounds-fantasy-sfx-pack-vol-1)** | **[Creative Commons Attribution 4.0 International / CC BY 4.0](https://creativecommons.org/licenses/by/4.0/)** | 参考工程对原声音进行了改编和分层，用于觉醒与血誓；Room 06 随工程保留这些衍生声音并适配其播放。作品、作者、许可与改编署名在此保留。 |
| `EndingAmbience.wav` | SkyleTheFrench — [Dark Place](https://opengameart.org/content/dark-place-loop) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 参考工程截取并淡入淡出后的片段；本章资源目录保留该文件。保留文件不表示 Room 06 移植了参考工程的结局剧情。 |

本章未导入参考工程的角色语音目录；其语音生成模型的说明不用于给本章其他音频授予许可。

执钟者新增的 `Assets/Room06/Resources/Warden/BellImpact.wav` 为本章原创加法合成音效：由六组衰减正弦分音和短促的滤波噪声敲击声组成，使用本轮 `generate_bell.py` 生成，未使用外部录音或采样。该钟声不属于上述第三方声音作品，其他保留音效的署名继续适用。

## 动画

依据参考工程 README 的 *Duel motion revision*，下列动作来源为 CC0：

| 作者 / 项目 | 来源 | 原许可 | 本章使用 |
|---|---|---|---|
| Kay Lousberg / KayKit | [KayKit Character Pack — Adventurers](https://github.com/KayKit-Game-Assets/KayKit-Character-Pack-Adventures-1.0) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 前进、后退及侧向移动片段；经参考工程导入、Humanoid 重定向和控制器混合，本章复用。 |
| Kay Lousberg / KayKit | [KayKit Character Animations](https://kaylousberg.itch.io/kaykit-character-animations) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | `Melee_1H_Attack_Jump_Chop` 空中下劈；经参考工程整理后曾用于旧人形精英，文件及来源继续保留。当前执钟者采用单独编写的钟槌攻击姿态。 |
| Quaternius | [Universal Animation Library](https://quaternius.itch.io/universal-animation-library) / [作者页面](https://quaternius.com/packs/universalanimationlibrary.html) | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) | 剑待机等源动作；本章保留参考工程的重定向、混合与程序化姿态层。团队来源中另保留 `Assets/Demo/ThirdParty/QuaterniusHunterAnimations/License.txt`。 |

此处 CC0 说明仅对应这些明确列出的动画来源，不包含工程中的全部模型、Mixamo 文件或其他动画。

## 字体

字体数据未在本章中修改；本章仅配置字号、排版与中英字体选择。每款字体的原 SIL Open Font License 1.1 文本已随资源保留。

| 字体与作者 | 来源 | 随工程保留的许可 |
|---|---|---|
| Crimson Text — Copyright 2010 The Crimson Text Project Authors | [Crimson 项目](https://github.com/googlefonts/Crimson) | [OFL.txt](Assets/Room06/ReferenceAssets/Resources/Typography/OFL.txt) |
| Cinzel — Copyright 2020 The Cinzel Project Authors | [Cinzel 项目](https://github.com/NDISCOVER/Cinzel) | [Cinzel-OFL.txt](Assets/Room06/Resources/Fonts/Cinzel-OFL.txt) |
| Barlow — Copyright 2017 The Barlow Project Authors | [Barlow 项目](https://github.com/jpt/barlow) | [Barlow-OFL.txt](Assets/Room06/Resources/Fonts/Barlow-OFL.txt) |
| Noto Sans SC — Noto CJK 项目贡献者 | [Noto CJK / 简体中文静态字体](https://github.com/notofonts/noto-cjk/tree/main/Sans/SubsetOTF/SC) | [NotoSansSC-OFL.txt](Assets/Room06/Resources/Fonts/NotoSansSC-OFL.txt) |

## 已附明确许可的教堂素材

**Modular Cathedral Kit V1.0**，由 **SigilsVault / Kevin Barany** 创作。[作者页面](https://sigilsvault.itch.io/)，原许可 **CC0**。本章复用原教堂构件并调整材质及摆放。原许可文本保留于 [SigilsVault_LICENSE.txt](Assets/Demo/CathedralTest/Source/SigilsVault_LICENSE.txt)。

## 其他继承素材及许可记录范围

2026-12-08 新的「赤血守卫·执钟者 / Crimson Keeper · Bell Warden」重组工程已有的 SopaDopa 模块化角色和 Humanoid 骨架：`Hunter_Modular_Armored.prefab` / `Constructor_2_1.fbx`，选用封闭头盔、胸甲和重型肩甲，并沿用现有基础移动/死亡动画。角色基础的原许可继续适用。新战斗逻辑、双手钟槌攻击表现和程序生成的钟槌几何为本章实现；本次没有引入新的外部角色包，也未使用 Elias / Mentor Vampire 作为当前小 Boss 外观。

- Hooded Rogue、Mentor Vampire、Creep Horror Creature、Shirtless Zombie、Mixamo 文件，以及旧演示中的人物和武器：继承自提供的团队工程。本地来源记录不能为这些资源确认一个统一的再分发许可，不能从上面的 CC0 动画署名推导出模型也属于 CC0。
- `Assets/SopaDopa/URP_Medieval_Fantasy`：团队人物集成记录将其来源记为 Unity Asset Store 的 *Character Constructor: Medieval Fantasy armor / Modular Prototype*（the disaster artist）。本地工程没有随该目录附上可在此重新授予的统一授权文本；原取得渠道的许可及购买记录仍适用。
- Viking Village 火把及既有环境素材、LibraryHall / Courtyard 的石材、雕像、拱门、书籍、植物和其他环境依赖：继承团队资源与来源记录。本章对火把副本重映射 GUID、适配 URP，并移除手持物的烟雾、火星与碰撞体，没有将原素材重新声明为 CC0。

上述列表说明来源和核查边界，不补授未取得的权利。公开仓库也不等于其中每个第三方资源都提供了独立的开源或原始素材再分发许可；需要进一步使用或再分发时，应依据对应原作者许可与项目保留的授权记录。

## December 10 UI and presentation

Room06 adapts the shared ChapterHudRenderer/StoryUi/FieldNotesJournal procedural visuals from JeremiahTaorong/Vampire-Hunter commit 72f8ddbc94a56de29afcca459f2499a2733851c2. The new shot design uses the existing chapel and actors. Bebas Neue Regular is reused from the upstream ChapterReveal resources under SIL OFL 1.1; its license and source note are preserved under Assets/Room06/Resources/Presentation. The original chapter audio and other third-party credits remain applicable.
