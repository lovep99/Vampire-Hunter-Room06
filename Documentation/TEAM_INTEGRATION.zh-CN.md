# Room06 正式团队工程演出补丁 v1.2.0

此补丁面向 `JeremiahTaorong/Vampire-Hunter` 的正式 `VampireHunter_Project`，基准提交为 `72f8ddbc94a56de29afcca459f2499a2733851c2`，目标编辑器为 **Unity 2022.3.62f3**。它加入 Room06 剧情分镜、证物特写、统一章节 HUD、技能与消耗品状态卡、双语菜单和阅读界面。

保留正式版现有剧情正文与选项、地图、守卫战、存档格式、正式战斗输入和上下章交接。已有章节标题的 `V / 第五章` 更正为 `VI / 第六章`。这不是整章资源包，请保留完整解压目录，通过其中的 `apply_update.py` 安装，**不要只复制 `files` 文件夹**。

## 安装前检查

1. 关闭目标工程的 Unity 编辑器。保留自己的工程备份，并确认使用上述基准版本。
2. 将整个 ZIP 解压到项目外，例如 `D:\Patches\Room06-Team-Presentation-v1.2.0`。需要 Python 3.8 或以上，无第三方依赖。
3. 把以下命令中的第二个路径换成正式 Unity 项目目录，即同时包含 `Assets` 和 `ProjectSettings` 的 `VampireHunter_Project`，不是外层 Git 仓库目录：

```powershell
py -3 "D:\Patches\Room06-Team-Presentation-v1.2.0\apply_update.py" "D:\Vampire-Hunter\VampireHunter_Project" --check
```

省略 `--check` 也只执行检查，不会改动项目。检查包括：10 个补丁文件的新 SHA-256、91 个目标旧文件的 SHA-256、Room06 脚本目录 89 个文件的完整清单、新文件必须不存在，以及符号链接、Windows junction、路径逃逸和打开中的 Unity 工程。

旧哈希以基准提交中的原始字节计算。额外修改、缺失文件、未知脚本、已有新脚本／GUID，甚至不同换行字节都会导致拒绝；不自动覆盖或“忽略哈希”。若检查失败，请先人工比较，或基于团队的新提交重新合并。不要通过删文件、改 manifest 哈希来绕过检查。

## 安装

确认检查通过且已审阅 `review` 中的差异后，显式执行：

```powershell
py -3 "D:\Patches\Room06-Team-Presentation-v1.2.0\apply_update.py" "D:\Vampire-Hunter\VampireHunter_Project" --apply
```

安装器先完成所有预检，将 6 个将被覆盖的原文件备份至目标工程的 `Backups/Room06Presentation-20261210-时间-随机标识/`，逐项核验备份，再次预检，最后逐文件以临时文件加 `os.replace` 原子替换并检查新哈希。4 个新增文件不覆盖任何已有文件。不会删除目标文件，不执行 Git、联网或启动 Unity，也不替换已有 `.meta`。

每个备份目录的 `receipt.json` 记录原哈希、新文件清单、已写文件及完成状态。单文件写入是原子的，整个批次不承诺跨文件事务；若进程中断，请依据 receipt 和原文件备份人工检查恢复，不要直接重复覆盖未知状态。

## 合并范围

| 文件 | 处理方式 |
| --- | --- |
| `Room06Chapter.cs` | 三方合并；保留 `FormalCombat/Hunter`、跃击绑定、`FieldNotesJournal`、`DemoChapterRun` 出入章与状态交接，加入导演生命周期和镜头输入锁。 |
| `Room06Story.cs` | 三方合并；只加入临时演出上下文／页码／版本号与章节标题修正。正式 `SaveProgress`、到达存档、`Elias Voss` 和正式按键文本保持。 |
| `Room06Combat.cs` | 在正式原文件中仅增加只读 `RegenerationCooldown` 属性；不修改能力或冷却数值。 |
| `Room06Camera.cs` | 基准与祖先相同，在原相机上加入显式接管、碰撞避让及返回接口。 |
| `Room06HUD.cs` | 新界面；文件首行的 `ROOM06_FORMAL_PROJECT` 使用正式按键、共享日志和正式血能再生状态。 |
| `Room06CinematicDirector.cs`、`Room06UiStyle.cs` | 新文件，附各自新 `.meta`；导演的正式分支在共享日志占用输入时立即归还相机。 |
| `Room06Translations.json` | 从最新上游原 JSON 修改两条已有章节标题，其他所有条目和格式保留。 |

未携带或覆盖世界几何、模型、预制体、场景、Boss、动作控制器、存档类、旧脚本 `.meta`、Packages、ProjectSettings、QA 或字体。正式工程已有 `Resources/ChapterReveal/BebasNeue-Regular`，不重复导入。HUD 和导演的条件符号只定义在导出文件首行，不需要更改 Player Settings 的全局宏。

## 验证范围与导入后检查

独立 Room06 工程在修复 HUD 操作说明的纯换行翻译映射污染后，已完成 Unity 6.0 `6000.6.2f1` 最终真实播放演出自动检查，397 项通过，实际 Unity 进程退出码为 0，`runtimeError=false`；包含主体构图、实体墙避让、暂停时镜头推进、同帧换页、跳过、关闭、菜单、死亡恢复及翻译回归。这仅是独立 Unity 6 版本的自动检查，不是正式团队工程或人工完整通关验证。本补丁另有三方合并保留项检查和重新运行的安装器临时项目测试，详情在 `review/preservation-check.json`、`review/installer-selftest.json`。

已静态核对正式宏分支中 110 个项目成员引用及其公开声明，包括实际 `CombatFighter.SpecialRemaining`、体力字段、`FieldNotesJournal.IsClosing / BlocksInput` 和新增再生冷却属性，结果见 `review/formal-api-check.json`。这是源码接口检查，不等同于 C# 编译或正式运行验证。

**正式 Unity 2022.3.62f3 工程尚未启动或运行；不能把独立版测试当作正式整合验收。** 应在正式编辑器编译通过后检查：入场与档案／圣器／忏悔三页镜头；空格只跳过镜头不提交选项；Esc 返回原视角；J 共享日志打开及关闭时不残留镜头；暂停、地图、L 技能页、死亡恢复；正式左／右键、C 血雾与 Q 血爆；旧存档、从前章进入及向第五／第八章交接。剧情正文、任务引导和存档结果应与安装前保持一致。

`review/*.diff` 是对最新上游的可审阅差异，`*.three-way.txt` 留存原始合并冲突证据，不能当作源代码导入。`manifest.json` 标明上游提交、祖先、每个目标旧／新哈希和完整检查清单。
