using System;
using System.IO;
using System.Text;
using UnityEngine;

[DefaultExecutionOrder(-80)]
public sealed class Room06Story : MonoBehaviour
{
    public const int FallenThreshold = 85;
    public const int CorruptionMax = 100;
    public const int MistCost = 20;
    private const int FontPurification = 18;

    public Room06StoryState State { get; private set; }
    public int PendingC { get; set; }
    public bool TemporaryFallen { get; set; }
    public bool Fallen => TemporaryFallen || State.permanentFallen;
    public int MaxHP => 100 + (State.altar == 1 ? (State.permanentFallen ? 8 : 12) : 0);
    public int MaxBP => 50 + (State.altar == 2 ? 18 : 0) + (Fallen ? 20 : 0);
    public int BloodMistCost => SkillRules ? SkillRules.bloodMist.bp : MistCost;
    public int BloodMistCorruption => SkillRules ? SkillRules.bloodMist.corruption : 8;
    public int BloodBurstCost => SkillRules ? SkillRules.bloodBurst.bp : 25;
    public int BloodBurstCorruption => SkillRules ? SkillRules.bloodBurst.corruption : 12;
    public Vector3 CheckpointPosition => State.mistUnlocked ? new Vector3(0, 0, 5) :
        State.checkpointActive ? Room06World.Checkpoint : Room06World.Spawn;
    public string EncounterTitle
    {
        get
        {
            switch (State.activeEncounter)
            {
                case 1: return Room06Localization.Pick("The forsaken forecourt", "荒弃前庭");
                case 2: return Room06Localization.Pick("The sealed archive", "封闭档案室");
                case 3: return Room06Localization.Pick("The abandoned vestry", "废弃圣器室");
                case 4: return Room06Localization.Pick("The north guardian", "北殿守卫");
                default: return Room06Localization.Pick("The ruined chapel", "残破礼拜堂");
            }
        }
    }
    public string Title { get; private set; } = "";
    public string Text { get; private set; } = "";
    public string[] Choices { get; private set; } = Array.Empty<string>();
    public bool IsModal => options.Length > 0;
    // Transient presentation cues: never serialized into chapter progress or inferred from translated text.
    public string PresentationContext { get; private set; } = "";
    public int PresentationPage { get; private set; }
    public int PresentationRevision { get; private set; }
    public event Action<string> Message;
    public event Action<string> TravelRequested;
    public event Action TrialRequested;
    public event Action Restarted;

    private struct Option
    {
        public readonly string label;
        public readonly Action run;
        public Option(string label, Action run = null)
        {
            this.label = label;
            this.run = run;
        }
    }

    private Option[] options = Array.Empty<Option>();
    private Room06StorySave storage;
    private Room06Combat combat;
    private Room06CombatSkills SkillRules => combat ? combat.skills : null;

    public string Objective
    {
        get
        {
            if (State.combatInProgress) return Room06Localization.Pick("Defeat the remaining enemies: ", "击败剩余敌人：") + EncounterTitle;
            if (!IsEncounterCleared(1)) return Room06Localization.Pick("Clear the creatures from the southern forecourt.", "肃清南侧前庭的怪物。");
            if (!State.archiveRead && !State.vestryRead)
                return Room06Localization.Pick("Explore both wings: the western archive and eastern vestry.", "探索两翼：西侧档案室与东侧圣器室。");
            if (!State.archiveRead) return Room06Localization.Pick("Find the missing page in the western archive.", "前往西侧档案室寻找缺失的书页。");
            if (!State.vestryRead) return Room06Localization.Pick("Find Elias's inventory in the eastern vestry.", "前往东侧圣器室寻找伊莱亚斯的物品清单。");
            if (!State.recordRead) return Room06Localization.Pick("Return to the central lectern and piece together Elias's confession.", "返回中央讲台，拼合伊莱亚斯的忏悔记录。");
            if (!State.mistUnlocked) return Room06Localization.Pick("Study Blood Mist Dash at the hunter's practice rack.", "在猎人训练架学习血雾冲刺。");
            if (!State.sealBroken) return Room06Localization.Pick("Send Blood Mist Dash through the red seal.", "使用血雾冲刺穿越红色封印。");
            if (!IsEncounterCleared(4)) return Room06Localization.Pick("Defeat the guardian beyond the blood seal.", "击败血之封印后的精英守卫。");
            if (!State.chapterComplete) return Room06Localization.Pick("Take the north passage to the Throne Room.", "从北侧通道前往王座厅。");
            return Room06Localization.Pick("Chapel complete. The return routes remain open.", "礼拜堂章节完成，返回路线仍然开放。");
        }
    }

    private void Awake()
    {
        combat = GetComponent<Room06Combat>();
        string saveDirectory = Environment.GetEnvironmentVariable("ROOM06_SAVE_DIRECTORY");
        storage = new Room06StorySave(string.IsNullOrWhiteSpace(saveDirectory) ? Application.persistentDataPath : saveDirectory);
        State = storage.Load();
        if (State.permanentFallen || State.committedC >= FallenThreshold) LockFallen();
        if (State.combatInProgress || State.hp == 0) Respawn();
        if (!State.combatInProgress) State.activeEncounter = 0;
        State.hp = Mathf.Clamp(State.hp, 1, MaxHP);
        State.bp = Mathf.Clamp(State.bp, 0, MaxBP);
        Save();
    }

    public void Save()
    {
        if (storage == null || State == null) return;
        try
        {
            storage.Write(State);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException ||
                                      error is NotSupportedException)
        {
            Debug.LogError("Chapel save failed. " + error.Message, this);
            Notify("Could not write the chapel save. Check available disk space.");
        }
    }

    private void OnApplicationPause(bool paused) { if (paused) Save(); }
    private void OnApplicationQuit() { Save(); }
    public void Notify(string message) { Message?.Invoke(message); }

    private void Show(string title, string body, params Option[] next)
    {
        Title = title;
        Text = body;
        options = next;
        Choices = Array.ConvertAll(next, option => option.label);
        PresentationRevision++;
    }

    private void Present(string context, int page = 0)
    {
        PresentationContext = context;
        PresentationPage = page;
    }

    public void Close()
    {
        Title = "";
        Text = "";
        options = Array.Empty<Option>();
        Choices = Array.Empty<string>();
        Present("");
        PresentationRevision++;
    }

    public void Choose(int zeroBased)
    {
        if (zeroBased < 0 || zeroBased >= options.Length) return;
        var run = options[zeroBased].run;
        Close();
        run?.Invoke();
    }

    public void OpenArrival()
    {
        if (State.arrivalSeen || IsModal) return;
        Present("arrival");
        State.arrivalSeen = true;
        Save();
        Show("Chapter VI   /   Broken Faith",
            "The stairs climb out of the ritual hall. Above them, winter light spills through a broken rose window. " +
            "Beneath the altar lies a wet coat, cut for a hunter. You know the stitch inside its collar.\n\n" +
            "Elias came here after the infection. Find out why he left.",
            new Option("Enter the chapel"));
    }

    public void Interact(string id)
    {
        if (IsModal) return;
        if (State.combatInProgress)
        {
            Notify(Room06Localization.Pick("Defeat the remaining enemies before examining the chapel.", "击败剩余敌人后才能调查礼拜堂。"));
            return;
        }
        Present(id);
        switch (id)
        {
            case "checkpoint": Checkpoint(); break;
            case "font": Font(); break;
            case "altar": Altar(); break;
            case "record": ReadRecord(0); break;
            case "archive": ReadClue(true); break;
            case "vestry": ReadClue(false); break;
            case "cacheWest": SupplyCache(true); break;
            case "cacheSouth": SupplyCache(false); break;
            case "training": Training(); break;
            case "bell": Tower(); break;
            case "throne": Throne(); break;
            case "return": ReturnRoute(); break;
        }
    }

    private void Checkpoint()
    {
        if (State.checkpointActive)
        {
            Show("Vigil lamp", State.mistUnlocked ? Room06Localization.Pick(
                    "Your vigil remains lit. Having mastered Blood Mist Dash, you will now return to the checkpoint just before the north seal.",
                    "守夜灯仍然亮着。掌握血雾冲刺后，你将在北侧封印前的检查点重生。") :
                Room06Localization.Pick("Your mark holds in the wax. This southern vigil is your chapel checkpoint.", "你的标记留在蜡中。南侧守夜点是你目前的检查点。"),
                new Option(Room06Localization.Pick("Review skills", "查看技能"), OpenLoadout), new Option("Leave"));
            return;
        }
        State.checkpointActive = true;
        int before = State.hp;
        State.hp = Mathf.Min(MaxHP, State.hp + 16);
        Save();
        Show("Vigil lamp", "You trim the wick. A thin flame settles beneath the hunter's crest.\n\n" +
            "Checkpoint secured. Health restored: " + (State.hp - before) + ".",
            new Option("Continue"), new Option(Room06Localization.Pick("Review skills", "查看技能"), OpenLoadout));
    }

    private void ReadClue(bool archive)
    {
        string title = archive ? Room06Localization.Pick("A page from the archive", "档案室的残页") :
            Room06Localization.Pick("The vestry inventory", "圣器室的清单");
        if (!IsEncounterCleared(archive ? 2 : 3))
        {
            Show(title, Room06Localization.Pick("The dead still stir in this wing. Clear the room before examining the evidence.",
                "这一侧仍有亡者游荡。肃清房间后再检查线索。"),
                new Option(Room06Localization.Pick("Leave", "离开")));
            return;
        }
        if (archive) State.archiveRead = true;
        else State.vestryRead = true;
        Save();
        string body = archive ? Room06Localization.Pick(
            "A torn page names the villagers ordered north. Its date is two nights earlier than the final entry at the central lectern.\n\nElias planned the taking before he claimed he had no choice. You keep the page to compare with his confession.",
            "残页上写着被命令送往北殿的村民姓名。日期比中央讲台上最后一则记录早了两夜。\n\n伊莱亚斯在声称别无选择之前，就已经作出了带走他们的安排。你收好残页，准备与他的忏悔对照。") :
            Room06Localization.Pick(
            "Beside a bloodstained vestment lies an inventory in Elias's hand: one vial of consecrated water, returned unopened; one silver clasp, left behind.\n\nHe knew the cure was still within reach. You take the inventory back to the central lectern.",
            "染血的祭衣旁放着伊莱亚斯亲笔写下的清单：圣水一瓶，未开封归还；银扣一枚，留置原处。\n\n他知道治愈的希望依然存在。你带走清单，准备返回中央讲台。");
        body += State.archiveRead && State.vestryRead ? Room06Localization.Pick(
            "\n\nBoth pieces of evidence are secured. Return to the central lectern.", "\n\n两处证据均已取得。返回中央讲台。") :
            Room06Localization.Pick("\n\nThe other wing may hold the missing context.", "\n\n另一侧探索翼或许保留着缺失的线索。");
        Show(title, body, new Option(Room06Localization.Pick("Keep the evidence", "收好证据")));
    }

    private void SupplyCache(bool west)
    {
        string title = west ? Room06Localization.Pick("West-wing supply chest", "西翼补给箱") :
            Room06Localization.Pick("Forecourt supply chest", "前庭补给箱");
        if (west ? State.cacheWestTaken : State.cacheSouthTaken)
        {
            Show(title, Room06Localization.Pick("The chest is empty. Its one tincture has already been taken.", "箱中已空，唯一一瓶药剂已经取走。"),
                new Option(Room06Localization.Pick("Leave", "离开")));
            return;
        }
        Show(title, Room06Localization.Pick("A sealed hunter's tincture survived the damp. This chest supplies one potion, once.",
            "一瓶封好的猎人药剂躲过了潮气侵蚀。此箱仅能领取一瓶药剂，领取后不会补充。"),
            new Option(Room06Localization.Pick("Take one tincture", "取走一瓶药剂"), () => ClaimSupply(west)),
            new Option(Room06Localization.Pick("Leave it for later", "稍后再取")));
    }

    private void ClaimSupply(bool west)
    {
        if (State.combatInProgress || (west ? State.cacheWestTaken : State.cacheSouthTaken)) return;
        if (west) State.cacheWestTaken = true;
        else State.cacheSouthTaken = true;
        if (State.potions < int.MaxValue) State.potions++;
        Save();
        Notify(Room06Localization.Pick("One tincture added. This supply chest is now empty.", "获得一瓶药剂。此补给箱已空。"));
    }

    private void Font()
    {
        if (State.fontUsed || State.permanentFallen)
        {
            string body = State.fontUsed ? "Your fingers meet cold stone. The last measure of consecrated water is gone."
                : "The water draws away from your hand. The blood has taken root beyond its reach.";
            Show("The baptismal font", body, new Option("Leave"));
            return;
        }
        Show("The baptismal font",
            "One measure of consecrated water remains. The fever in your wrist eases when you reach for it.\n\n" +
            "Purify now to remove up to 18 committed Corruption. The font can be used once.",
            new Option("Use the water", () =>
            {
                if (State.fontUsed || State.permanentFallen || State.combatInProgress) return;
                State.fontUsed = true;
                int before = State.committedC;
                AddCorruption(-FontPurification);
                Notify("Font spent. Corruption reduced by " + (before - State.committedC) + ".");
            }), new Option("Leave it for later"));
    }

    private void Altar()
    {
        if (State.altar != 0)
        {
            Show("Altar of the two vows", State.altar == 1
                ? "The silver clasp is fastened around your wrist. The chalice has turned to dust."
                : "A dark ring stains the empty chalice. Your pulse answers it once.",
                new Option("Leave"));
            return;
        }
        string blood = "The chalice grants +18 maximum Blood and +25% damage. It adds 12 Corruption.";
        if (State.permanentFallen)
        {
            Show("Altar of the two vows",
                "The silver clasp has gone cold. The chalice still answers you.\n\n" +
                "Blood vow: +18 maximum Blood and +25% damage. Your Corruption remains at its limit.",
                new Option("Take the blood vow", () => TakeVow(2)), new Option("Leave undecided"));
            return;
        }
        Show("Altar of the two vows",
            "Hunters fastened a silver clasp before the vigil. Elias left a second offering beside it.\n\n" +
            "The clasp grants +12 maximum health, +10% damage and removes up to 8 Corruption.\n" +
            blood + "\n\nYou may take only one vow.",
            new Option("Wear the silver clasp", () => TakeVow(1)),
            new Option("Drink from the chalice", () => TakeVow(2)), new Option("Leave undecided"));
    }

    private void TakeVow(int vow)
    {
        if (State.altar != 0 || State.combatInProgress || (vow == 1 && State.permanentFallen)) return;
        State.altar = vow;
        AddCorruption(vow == 1 ? -8 : 12);
        Notify(vow == 1 ? "Vigil vow recorded. Your silver clasp holds." : "Blood vow recorded. The chalice is spent.");
    }

    private static readonly string[] Pages =
    {
        "A first entry, in the small, even hand you remember.\n\n" +
        "\"The font eased the shaking again. There is time to finish the cure. Tomorrow I shall return the key to the village elder.\"",
        "The same date has been scratched out twice.\n\n" +
        "\"The fever took three more this winter. If one life buys the strength to spare a hundred, how can I refuse it?\"\n\n" +
        "Below the entry is an order for the north gate to be opened after dark.",
        "The last sheet lists villagers by name. Next to each, a time.\n\n" +
        "\"They would refuse if I asked. I shall bear the decision for them.\"\n\n" +
        "He came back to this font. He knew where the cure lay. Then he signed the order. You fold the list and put it inside your coat."
    };

    private void ReadRecord(int page)
    {
        Present("record", page);
        if (!State.archiveRead || !State.vestryRead)
        {
            Show(Room06Localization.Pick("The incomplete confession", "残缺的忏悔录"),
                Room06Localization.Pick("Pages have been torn from Elias's register. A note points to the western archive and the inventory kept in the eastern vestry.\n\nRecover both clues before judging his final entry.",
                    "伊莱亚斯的记录中有几页被撕去了。一张便条指向西侧档案室，以及保存在东侧圣器室的物品清单。\n\n找到两处线索，才能读懂他最后的记录。"),
                new Option(Room06Localization.Pick("Search the two wings", "前往两翼调查")));
            return;
        }
        if (page < Pages.Length - 1)
        {
            Show("Last vigil of Elias Voss   /   " + (page + 1) + " of 3", Pages[page],
                new Option("Turn the page", () => ReadRecord(page + 1)), new Option("Close the book"));
            return;
        }
        if (!State.recordRead)
        {
            State.recordRead = true;
            Save();
        }
        Show("Last vigil of Elias Voss   /   3 of 3", Pages[page],
            new Option("Close the book"));
    }

    private void Training()
    {
        if (!State.recordRead)
        {
            Show("Hunter's practice rack",
                "Three notches on the frame match the mark on Elias's coat. His open register rests on the lectern across the nave.",
                new Option("Leave"));
            return;
        }
        if (!State.mistUnlocked)
        {
            Show("Hunter's practice rack",
                "A strip of vellum diagrams a hunter stepping through a blood seal. You recognise the footwork, then see where Elias changed it.\n\n" +
                "Learn Blood Mist Dash. It costs " + BloodMistCost + " Blood and adds " +
                BloodMistCorruption + " Corruption on release.",
                new Option("Trace the blood mark", LearnMist), new Option("Leave"));
            return;
        }
        PrimeTraining();
        string instructions = State.sealBroken ? Room06Localization.Pick("The blood seal is open. ", "血之封印已经打开。") :
            Room06Localization.Pick("Blood Mist Dash is bound to Q after learning it. Stand close to the red seal, hold WASD toward the far side, then press Q. The rack supplies one cast if your Blood runs low until the seal opens. ",
                "学会后，血雾冲刺固定绑定在 Q。靠近红色封印，按住 WASD 朝向封印另一侧，再按 Q。封印开启前，若血能不足，训练架会补充一次穿越所需的血能。");
        instructions += IsEncounterCleared(4) ? Room06Localization.Pick("The northern guardian has fallen. The throne passage is safe.", "北殿守卫已经倒下，王座通道已畅通。") :
            Room06Localization.Pick("A guardian waits beyond the seal. The vigil before it is now your retry checkpoint.\n\nThe Crimson Keeper guards while idle. Dodge with Space or deflect with F, then strike with J during its recovery. In its second form, cross the red line on the floor with Q to break the blood lock before attacking.",
                "守卫正在封印后等待。封印前的守夜点现在是你的重试检查点。\n\n赤血守卫待机时会格挡。用空格闪避或用 F 反制，再趁其收招时按 J 进攻。进入第二形态后，先用 Q 穿过地面的红线，破除血锁后再攻击。");
        Show(Room06Localization.Pick("Hunter's practice rack", "猎人训练架"), instructions,
            new Option(Room06Localization.Pick("Review skills", "查看技能"), OpenLoadout),
            new Option(Room06Localization.Pick("Leave", "离开")));
    }

    private void LearnMist()
    {
        if (State.mistUnlocked || !State.recordRead || State.combatInProgress) return;
        Present("training", 1);
        State.mistUnlocked = true;
        State.bloodB = true;
        PrimeTraining();
        Save();
        Show("Blood Mist Dash",
            Room06Localization.Pick("Blood Mist Dash is now available on Q. Stand close to the red seal, hold WASD toward the far side, then press Q.\n\n" +
                "Mist moves you through the marked blood barrier without dealing direct damage. The first instant protects you. Your ordinary Space dodge offers longer protection. " +
                "Solid stone stops both movements. Only the marked blood seal yields to mist.",
                "现在可按 Q 使用血雾冲刺。靠近红色封印，按住 WASD 朝向封印另一侧，再按 Q。\n\n" +
                "血雾让你穿过标记的血之屏障，不造成直接伤害。起步瞬间会保护你，普通的空格闪避提供更长的保护。" +
                "坚实的石墙会阻挡这两种移动。只有标记过的血之封印会让血雾穿过。") +
            Room06Localization.Pick("\n\nThe vigil before the seal is now your checkpoint. Defeat the guardian beyond it to reach the north exit.",
                "\n\n封印前的守夜点已成为检查点。击败封印后的守卫，才能前往北侧出口。"),
            new Option("Try the seal"));
    }

    private void PrimeTraining()
    {
        if (State.sealBroken || State.bp >= BloodMistCost || !State.mistUnlocked) return;
        State.bp = Mathf.Min(MaxBP, BloodMistCost);
        Save();
        Notify("Practice rack: Blood restored to " + State.bp + " for one seal crossing.");
    }

    public bool BreakSeal()
    {
        if (!State.mistUnlocked || State.sealBroken) return false;
        State.sealBroken = true;
        Save();
        Notify(Room06Localization.Pick("Blood seal broken. The northern guardian bars the final passage.", "血之封印已破，北殿守卫仍挡在最终通道前。"));
        return true;
    }

    private void Tower()
    {
        if (!State.towerDiscovered)
        {
            State.towerDiscovered = true;
            Save();
        }
        Show("The bell stair",
            "Someone has cut the shape of a medicine vial into the newel post. Above it, Elias wrote: " +
            "\"Read the marks on the clock before you ring.\"\n\nA lead on another antidote fragment. The bell tower is optional.",
            new Option("Take the bell stair", () => Travel("bell")), new Option("Stay in the chapel"));
    }

    private void ReturnRoute()
    {
        Show("The crypt stair",
            "The stair descends to the Blood Ritual Hall. From there you can retrace your steps to the Library and its sealed archive.",
            new Option("Descend to the crypt", () => Travel("return")), new Option("Stay in the chapel"));
    }

    private void Throne()
    {
        if (!State.sealBroken)
        {
            Notify("The north seal holds. Learn Blood Mist Dash at the practice rack.");
            return;
        }
        if (!IsEncounterCleared(4))
        {
            Notify(Room06Localization.Pick("The northern guardian still holds this passage. Defeat it before entering the Throne Room.",
                "北殿守卫仍占据着通道。击败它后才能进入王座厅。"));
            return;
        }
        Show("The throne passage",
            "A draft carries the smell of iron from the upper hall. The list of names weighs against your chest.\n\n" +
            "Continue toward Elias. You can still return to the bell stair or the Library before committing to the final confrontation.",
            new Option("Continue to the Throne Room", () =>
            {
                if (State.combatInProgress || !IsEncounterCleared(4)) return;
                State.chapterComplete = true;
                Travel("throne");
            }), new Option("Stay in the chapel"));
    }

    private void Travel(string destination)
    {
        Save();
        TravelRequested?.Invoke(destination);
    }

    public void OpenJournal()
    {
        if (State.combatInProgress) { Notify(Room06Localization.Pick("Read your journal after the encounter.", "战斗结束后再查看日志。")); return; }
        Present("journal");
        var entries = new StringBuilder();
        entries.Append("The Blood Ritual Hall yielded one piece of Elias's antidote. His old study in the Library may hold another.\n\n");
        if (State.archiveRead)
            entries.Append(Room06Localization.Pick("Archive evidence: Elias ordered the villagers taken before writing that he had no choice.\n\n", "档案证据：伊莱亚斯先下令带走村民，随后才声称自己别无选择。\n\n"));
        if (State.vestryRead)
            entries.Append(Room06Localization.Pick("Vestry evidence: he returned the consecrated water unopened and left the silver clasp behind.\n\n", "圣器室证据：他归还了未开封的圣水，并留下了银扣。\n\n"));
        if (State.recordRead)
            entries.Append("Elias's register: he had time for the cure. He chose to take villagers, then claimed the choice was his alone.\n\n");
        if (State.mistUnlocked)
            entries.Append(Room06Localization.Pick("Practice rack: learned Blood Mist Dash is always on Q. Hold WASD toward the far side of the red seal, then press Q. H shows controls; I opens this journal, L opens equipment, and M opens the chapter map.\n\n",
                "训练架：学会血雾冲刺后始终按 Q 使用。按住 WASD 朝向红色封印的另一侧，再按 Q。H 查看操作，I 打开日志，L 打开装备，M 打开章节地图。\n\n"));
        if (State.sealBroken) entries.Append("The north seal has opened.\n\n");
        if (IsEncounterCleared(4))
            entries.Append(Room06Localization.Pick("The northern guardian has fallen. The throne passage is clear.\n\n", "北殿守卫已经倒下，王座通道已畅通。\n\n"));
        if (State.towerDiscovered || State.recordRead)
            entries.Append("Optional lead: a vial carved by the west stair points to the Bell Tower. Check the clock marks there.\n\n");
        entries.Append("Current objective: ").Append(Objective);
        if (State.recordRead)
            Show("Field journal", entries.ToString(), new Option("Read Elias's register", () => ReadRecord(0)), new Option("Close"));
        else
            Show("Field journal", entries.ToString(), new Option("Close"));
    }

    public void OpenLoadout()
    {
        if (State.combatInProgress) { Notify(Room06Localization.Pick("Review the skill guide after the encounter.", "战斗结束后再查看技能说明。")); return; }
        Present("loadout");
        string activeMist = State.mistUnlocked ? "Blood Mist Dash (" + BloodMistCost + " BP, +" +
            (Fallen ? 0 : BloodMistCorruption) + " C)" : "Blood Mist Dash (unlearned)";
        string activeBurst = "Blood Burst (" + BloodBurstCost + " BP, +" +
            (Fallen ? 0 : State.altar == 2 ? 15 : BloodBurstCorruption) + " C)";
        string body = Room06Localization.Pick("Fixed controls:\n", "固定操作：\n") +
            "Q   " + activeMist + "\nR   " + activeBurst + "\n\n" +
            Room06Localization.Pick("Q always uses learned Blood Mist Dash and R releases Blood Burst. Hold WASD to direct the dash; with no direction input it uses your locked target or current facing. Mist crosses marked blood barriers without dealing direct damage.\n\nJ: melee / chain. K: silver blade. F: deflect. Space: dodge. Shift: jump. Tab: target lock. T: tincture. G: blood regeneration. I: journal. L: equipment. M: map. H: controls.",
                "学会后，Q 始终使用血雾冲刺，R 释放血爆。按住 WASD 指定冲刺方向；未按方向键时朝向锁定目标或当前朝向。血雾穿过标记的血之屏障，不造成直接伤害。\n\nJ：近战 / 连击。K：银刃。F：反制。空格：闪避。Shift：跳跃。Tab：锁定。T：药剂。G：血能再生。I：日志。L：装备。M：地图。H：操作说明。");
        if (!State.mistUnlocked)
            body += Room06Localization.Pick("\n\nLearn Blood Mist Dash at the practice rack.", "\n\n请在训练架学习血雾冲刺。");
        if (Fallen)
            body += Room06Localization.Pick("\n\nFallen form: Corruption is capped.", "\n\n堕落形态：腐化值已封顶。");
        Show("Hunter's equipment", body, new Option("Close"));
    }

    public void OpenRestart()
    {
        Present("restart");
        Show("Start a fresh chapter?",
            Room06Localization.Pick("This replaces your chapel save, including all four encounters, clues, supplies, altar vow and seal. You will start again at the southern forecourt.",
                "这将替换礼拜堂存档，包括四场遭遇、线索、补给、祭坛誓约和封印进度。你将从南侧前庭重新开始。"),
            new Option("Keep playing"), new Option("Replace save and restart", () =>
            {
                State = new Room06StoryState();
                PendingC = 0;
                TemporaryFallen = false;
                Save();
                Restarted?.Invoke();
            }));
    }

    public void AddCorruption(int amount)
    {
        if (!State.permanentFallen)
        {
            if (State.combatInProgress)
            {
                if (!TemporaryFallen && amount > 0)
                {
                    PendingC = Mathf.Min(CorruptionMax - State.committedC, PendingC + amount);
                    TemporaryFallen = State.committedC + PendingC >= FallenThreshold;
                    if (TemporaryFallen) Notify("Temporary Fallen. Victory will bind this form.");
                }
            }
            else
            {
                State.committedC = Mathf.Clamp(State.committedC + amount, 0, CorruptionMax);
                if (State.committedC >= FallenThreshold) LockFallen();
            }
        }
        Save();
    }

    private void LockFallen()
    {
        bool first = !State.permanentFallen;
        State.permanentFallen = true;
        State.committedC = CorruptionMax;
        State.bloodA = true;
        State.bloodB = true;
        State.hp = Mathf.Min(State.hp, MaxHP);
        if (first) Notify("Permanent Fallen. The chapel's holy rites are closed to you.");
    }

    public bool IsEncounterCleared(int id) => State != null && id >= 1 && id <= 4 &&
        (State.clearedEncounters & (1 << (id - 1))) != 0;

    public bool CanStartEncounter(int id)
    {
        if (State == null || id < 1 || id > 4 || State.combatInProgress || IsModal || IsEncounterCleared(id)) return false;
        if (id > 1 && !IsEncounterCleared(1)) return false;
        return id != 4 || (State.mistUnlocked && State.sealBroken);
    }

    public bool BeginEncounter(int id)
    {
        if (!CanStartEncounter(id)) return false;
        Close();
        State.activeEncounter = id;
        State.combatInProgress = true;
        TemporaryFallen = false;
        PendingC = 0;
        Save();
        return true;
    }

    // Compatibility for integrations that used the former single trial entry.
    // Chapter triggers should always supply their explicit stable encounter ID.
    public bool BeginCombat()
    {
        for (int id = 1; id <= 4; id++)
            if (CanStartEncounter(id)) return BeginEncounter(id);
        return false;
    }

    public void WinCombat()
    {
        if (!State.combatInProgress || State.activeEncounter < 1 || State.activeEncounter > 4) return;
        int id = State.activeEncounter;
        if (IsEncounterCleared(id)) return;
        State.committedC = Mathf.Min(CorruptionMax, State.committedC + PendingC);
        State.clearedEncounters |= 1 << (id - 1);
        State.combatInProgress = false;
        State.activeEncounter = 0;
        State.combatCleared = IsEncounterCleared(4);
        PendingC = 0;
        TemporaryFallen = false;
        if (State.committedC >= FallenThreshold) LockFallen();
        if (id != 4)
        {
            State.hp = Mathf.Min(MaxHP, State.hp + 12);
            State.bp = Mathf.Min(MaxBP, State.bp + 8);
        }
        Save();
    }

    public void Respawn()
    {
        State.combatInProgress = false;
        State.activeEncounter = 0;
        PendingC = 0;
        TemporaryFallen = false;
        State.hp = MaxHP;
        State.bp = Mathf.RoundToInt(MaxBP * .2f);
        // An essence from a previously won encounter remains settled loot.
        // The combat owner expires it only when a new encounter actually starts.
        Close();
        Save();
    }
}

