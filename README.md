# Vampire Hunter — Room 06 · Broken Faith

吸血鬼与猎人主题课程项目的第六章「破败礼拜堂」。本仓库保存可编辑的完整 Unity 工程：第三人称自由镜头、近战与银刃、弹反、闪避、跃斩、血雾穿封印，以及中英文剧情、双翼探索和四场必打遭遇。

v1.2.0 将界面统一为正式工程序章、01 庭院和 02 藏书大厅的视觉规范：顶部资源与罗盘、黑金对话面板、右下技能卡和双页调查手札。入场、证物调查、三页忏悔、血雾学习及离场对话都有对应镜头；空格只快进运镜，剧情选择仍由玩家决定。

北殿精英沿用 v1.1.0 的独立「赤血守卫·执钟者」：封闭重甲、原创钟槌、单血条 246、延迟回扫、环状地波与锁向冲撞。招架和攻击收招破绽可积累破势。最终 Boss 的人物模型与战斗阶段不在本战出现。

![祭坛剧情镜头与统一对话界面](Documentation/Screenshots/presentation-altar.png)

## 下载与运行

- **直接试玩**：到 [Releases](https://github.com/lovep99/Vampire-Hunter-Room06/releases) 下载 Windows 版，解压整个文件夹后运行 `BrokenFaith.exe`。
- **Unity 编辑**：使用 **Unity 6000.6.2f1 / URP 17.6.0**。在 Unity Hub 中添加本仓库根目录，打开 `Assets/Room06/Scenes/Room06_RuinedChapel.unity`，点击 Play。
- **最新团队工程接入**：使用 v1.2.0 的 `Room06-Team-Presentation-v1.2.0.zip`，按包内说明先检查再应用。它针对上游 `72f8ddbc` 保留正式战斗操作、统一日志及跨章存档；本机尚未在 Unity 2022 中运行该整合补丁。

模型、贴图、音频及字体使用 **Git LFS**。请通过 Git 克隆并拉取 LFS；普通 Code → Download ZIP 可能不包含完整大文件。

```sh
git lfs install
git clone https://github.com/lovep99/Vampire-Hunter-Room06.git
cd Vampire-Hunter-Room06
git lfs pull
```

首次导入会由 Unity 重建 Library 缓存。工程已包含 `Assets`、所有 `.meta`、`Packages` 与 `ProjectSettings`；本地缓存、玩家存档、个人编辑器配置和备份不入库。

## 操作

| 操作 | 按键 |
| --- | --- |
| 移动 | WASD，或左键地面寻路 |
| 镜头 / 锁定 | 右键拖动、滚轮缩放 / Tab |
| 近战 / 银刃 / 弹反 | J / K / F |
| 闪避 / 跳跃 / 跃斩 | Space / Shift / 空中 J |
| 血雾 / 血爆 | 学会后 Q 短冲刺约3米 / R |
| 调查 / 吸收精华 | E / 长按 E |
| 药剂 / 再生 | T / G |
| 操作提示 / 日志 / 技能 / 地图 | H / I / L / M |
| 暂停与语言 | Esc；菜单中切换简体中文或 English |
| 剧情运镜 | Space 快进当前镜头；E / 数字键选择；Esc 关闭当前阅读 |

完整流程、费用、成长和存档规则见 [试玩与接入指南](Documentation/PLAY_GUIDE.zh-CN.md)。已有通关存档会保留；完整重玩可使用 Esc → 重新开始本章，这会重置章节进度。

镜头参考与脚本职责见 [演出设计说明](Documentation/PRESENTATION_DESIGN.zh-CN.md)；最新正式工程的补丁安装见 [团队接入说明](Documentation/TEAM_INTEGRATION.zh-CN.md)。

## 验证

2026-12-10 在 Unity 6000.6.2f1、Windows、Direct3D 11 环境中通过 **397 项 UI／剧情镜头检查**及 **262 项动作／章节回归**，两次 Unity 进程均以 0 退出。覆盖多分辨率、真实技能状态、运镜和返回、选择／跳过／暂停、墙体避让，以及原有执钟者招式与死亡重试。测试范围与限制见 [验证说明](Documentation/VALIDATION.md)；原始结果见 [演出检查](Documentation/Presentation-PlayMode.txt) 和 [动作回归](Documentation/ThirdPerson-PlayMode.txt)。

自动流程中有明确标注的脚本清怪和阶段推进，不等同完整无辅助人工通关。未验证 Unity 2022、其他操作系统、相邻章节端到端或长期性能基准。本仓库是 Room06 独立章节，相邻章节出口提供交接界面。

## 来源

基础资产与工程来自 [JeremiahTaorong/Vampire-Hunter](https://github.com/JeremiahTaorong/Vampire-Hunter)。玩家动作与自由战斗镜头参考 [FANSHU-0826/Vampire-Hunter 的王座厅原型](https://github.com/FANSHU-0826/Vampire-Hunter/tree/finale/throne-room-20261206)，提交 `4393f58d4506e08fc0bea1d6588b824172a99db1`，并保留 Room06 的地图与剧情。

界面与剧情镜头以正式工程提交 [`72f8ddbc`](https://github.com/JeremiahTaorong/Vampire-Hunter/tree/72f8ddbc94a56de29afcca459f2499a2733851c2) 的序章、庭院、藏书大厅和墓穴演出为参考。

第三方资产各自保留原有权利及许可；本仓库没有把全部资源统一重许可。详见 [第三方署名](THIRD_PARTY_NOTICES.md) 和 [章节资产来源记录](Assets/Room06/Documentation/ASSET_PROVENANCE.md)。
