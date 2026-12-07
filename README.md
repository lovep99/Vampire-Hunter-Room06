# Vampire Hunter — Room 06 · Broken Faith

吸血鬼与猎人主题课程项目的第六章「破败礼拜堂」。本仓库保存可编辑的完整 Unity 工程：第三人称自由镜头、近战与银刃、弹反、闪避、跃斩、血雾穿封印、两阶段精英，以及中英文剧情、双翼探索和四场必打遭遇。

![第三人称战斗与礼拜堂](Documentation/Screenshots/forecourt.png)

## 下载与运行

- **直接试玩**：到 [Releases](https://github.com/lovep99/Vampire-Hunter-Room06/releases) 下载 Windows 版，解压整个文件夹后运行 `BrokenFaith.exe`。
- **Unity 编辑**：使用 **Unity 6000.6.2f1 / URP 17.6.0**。在 Unity Hub 中添加本仓库根目录，打开 `Assets/Room06/Scenes/Room06_RuinedChapel.unity`，点击 Play。
- **资源包接入**：Release 中的 `Room06-BrokenFaith.unitypackage` 包含章节和依赖，目标工程需要提供 URP。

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

完整流程、费用、成长和存档规则见 [试玩与接入指南](Documentation/PLAY_GUIDE.zh-CN.md)。已有通关存档会保留；完整重玩可使用 Esc → 重新开始本章，这会重置章节进度。

## 验证

2026-12-07 在 Unity 6000.6.2f1、Windows、Direct3D 11 环境中通过 **190 项核心 Play Mode 检查**，并构建和实际操作了 Windows 版。最后的 H/E 提示重叠修复在重新构建后单独做了界面复核。测试范围和限制见 [验证说明](Documentation/VALIDATION.md) 与 [原始结果](Documentation/ThirdPerson-PlayMode.txt)。

自动流程中有明确标注的脚本清怪和阶段推进，不等同完整无辅助人工通关。未验证 Unity 2022、其他操作系统、相邻章节端到端或长期性能基准。本仓库是 Room06 独立章节，相邻章节出口提供交接界面。

## 来源

基础资产与工程来自 [JeremiahTaorong/Vampire-Hunter](https://github.com/JeremiahTaorong/Vampire-Hunter)。本次动作、镜头和HUD参考 [FANSHU-0826/Vampire-Hunter 的王座厅原型](https://github.com/FANSHU-0826/Vampire-Hunter/tree/finale/throne-room-20261206)，提交 `4393f58d4506e08fc0bea1d6588b824172a99db1`，并保留 Room06 的地图与剧情。

第三方资产各自保留原有权利及许可；本仓库没有把全部资源统一重许可。详见 [第三方署名](THIRD_PARTY_NOTICES.md) 和 [章节资产来源记录](Assets/Room06/Documentation/ASSET_PROVENANCE.md)。
