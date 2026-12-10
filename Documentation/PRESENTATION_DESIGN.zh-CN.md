# Room06 呈现设计

参考固定为上游 [72f8ddbc](https://github.com/JeremiahTaorong/Vampire-Hunter/tree/72f8ddbc94a56de29afcca459f2499a2733851c2/VampireHunter_Project/Assets)。序章 `PrologueHud` 提供顶栏、罗盘与技能卡；`DemoCamera.Conversation` 有双人建立镜头及说话人切镜。庭院 `CourtyardPresentation` 使用章节标题与物证预览。藏书厅 `CourtyardLibraryArrival` 使用 `ChapterHudRenderer`、`StoryUi`；`CourtyardLibraryReveal` 展示东桥／藏书厅外观后回到猎人，独立 `LibraryHallCamera` 则是受房间边界约束的斜俯跟随。

[HUD](../Assets/Room06/Scripts/Room06HUD.cs) 读取原剧情和选项；[UiStyle](../Assets/Room06/Scripts/Room06UiStyle.cs) 负责黑金框、手札、Georgia／中文回退字体。[导演](../Assets/Room06/Scripts/Room06CinematicDirector.cs) 根据 Story 的 context、page、revision 编排本章镜头，由 [Camera](../Assets/Room06/Scripts/Room06Camera.cs) 执行构图、遮挡处理与归位。地图、文本、选择和战斗规则保留。

| 本章 context | 实际镜头职责 |
| --- | --- |
| `arrival` | 玫瑰窗→祭坛→猎人，配章节标题 |
| `checkpoint`、`font`、`altar` | 各自交互物近景 |
| `archive`、`vestry`、`cacheWest`、`cacheSouth` | 线索／补给观察 |
| `record`，page 0／1／2 | 记录→划改日期→猎人反应与记录 |
| `training` | 训练架；后续页转向血印 |
| `bell`、`throne`、`return` | 对应出口构图 |

Space 只快进运镜；Esc 关闭当前页并归还操作镜头。翻页由原选项决定，单选可按 E／回车，多选按数字；三页记录仍显示原页码。重复访问缩短运镜，结束约半秒归位；日志、地图和暂停不播放剧情镜头。

独立版保留 J／K／F 攻击、银刃、反制，Q／R 血术，T／G 回复，I 日志。正式补丁沿用左／右键战斗、C／Q 血术、1／2 回复、R 连招、J 共享日志与跨章存档。完整操作以 H 面板为准。
