#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VampireCombatTest;

public sealed class Room06QualityDriver : MonoBehaviour
{
    public static bool Finished, Passed;
    Room06Chapter chapter;
    Room06Story story;
    Room06Combat combat;
    Room06Motion movement;
    CombatFighter fighter;
    int checks;
    string output;
    string log;
    bool runtimeException;

    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        output = Environment.GetEnvironmentVariable("ROOM06_QA_OUTPUT");
        log = Path.Combine(output, "PlayMode.txt");
        File.WriteAllText(log, "Room 06 quality regression / Unity " + Application.unityVersion + "\n");
        Application.logMessageReceived += LogRuntimeFailure;
        var routines = new Stack<IEnumerator>();
        routines.Push(Test());
        while (true)
        {
            object wait;
            try
            {
                if (routines.Count == 0)
                {
                    Check(!runtimeException, "No runtime exceptions were emitted by chapter scripts.");
                    Passed = Finished = true;
                    Record("PASS " + checks + " assertions");
                    yield break;
                }
                var routine = routines.Peek();
                if (!routine.MoveNext()) { routines.Pop(); continue; }
                wait = routine.Current;
                if (wait is IEnumerator nested) { routines.Push(nested); continue; }
            }
            catch (Exception error)
            {
                Record("FAIL " + error);
                Finished = true;
                yield break;
            }
            yield return wait;
        }
    }

    void LogRuntimeFailure(string message, string stack, LogType type)
    {
        if (type == LogType.Exception && !stack.Contains("UnityEditor.")) runtimeException = true;
    }

    void OnDestroy() { Application.logMessageReceived -= LogRuntimeFailure; }
    void Record(string value) { Debug.Log("ROOM06_QA " + value); File.AppendAllText(log, value + "\n"); }
    void Check(bool ok, string label)
    {
        if (!ok) throw new InvalidOperationException(label);
        checks++;
        Record(label);
    }

    void Bind()
    {
        chapter = FindFirstObjectByType<Room06Chapter>();
        story = chapter.Story;
        combat = chapter.Combat;
        movement = combat.Motion;
        fighter = combat.Fighter;
    }

    void Warp(Vector3 point)
    {
        if (!NavMesh.SamplePosition(point, out var sample, 1.6f, NavMesh.AllAreas))
            throw new InvalidOperationException("No walkable QA placement at " + point);
        movement.Teleport(sample.position);
        movement.SelectEnemy(null);
    }

    void Capture(string name)
    {
        if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
        ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
    }

    public static void SetResolution(int width, int height)
    {
        var asm = typeof(UnityEditor.Editor).Assembly;
        var sizesType = asm.GetType("UnityEditor.GameViewSizes");
        var singleton = typeof(UnityEditor.ScriptableSingleton<>).MakeGenericType(sizesType);
        var sizes = singleton.GetProperty("instance").GetValue(null);
        var groupEnum = asm.GetType("UnityEditor.GameViewSizeGroupType");
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new[] { Enum.Parse(groupEnum, "Standalone") });
        var sizeType = asm.GetType("UnityEditor.GameViewSize");
        var typeEnum = asm.GetType("UnityEditor.GameViewSizeType");
        var constructor = sizeType.GetConstructor(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance,
            null, new[] { typeEnum, typeof(int), typeof(int), typeof(string) }, null);
        var size = constructor.Invoke(new object[] { Enum.Parse(typeEnum, "FixedResolution"), width, height, "Room06 QA" });
        group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        int index = (int)group.GetType().GetMethod("GetTotalCount").Invoke(group, null) - 1;
        var viewType = asm.GetType("UnityEditor.GameView");
        var window = UnityEditor.EditorWindow.GetWindow(viewType);
        viewType.GetProperty("selectedSizeIndex", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance)
            .SetValue(window, index);
        window.Repaint();
    }

    IEnumerator Picture(string name, int width = 1600, int height = 900)
    {
        SetResolution(width, height);
        yield return new WaitForSecondsRealtime(1.5f);
        Check(Screen.width == width && Screen.height == height, name + " renders at " + width + " x " + height + ".");
        Capture(name);
        yield return new WaitForSecondsRealtime(.2f);
    }

    IEnumerator ActionFixture(CombatFighter enemy)
    {
        // The first trial is deliberately lost later. Isolate this fixture from
        // enemy decision making while retaining real animation/contact updates.
        Warp(new Vector3(0, 0, 1));
        foreach (var foe in combat.Enemies) foe.ChapterStunUntil = Time.time + 35;
        enemy.Teleport(fighter.transform.position + Vector3.forward * 1.25f);
        enemy.maxHealth = enemy.health = 1000;
        fighter.stamina = 100;
        movement.SelectEnemy(enemy, false);
        movement.enabled = false;
        fighter.transform.rotation = Quaternion.identity;
        fighter.SetGuardHeld(true);
        float deadline = Time.realtimeSinceStartup + 4;
        while (!fighter.GuardActive && Time.realtimeSinceStartup < deadline) yield return null;
        float hp = fighter.health;
        float stamina = fighter.stamina;
        int blocks = fighter.Blocks;
        Check(fighter.GuardActive && !fighter.Receive(enemy, 15, false, false) && fighter.health == hp &&
            fighter.Blocks == blocks + 1 && fighter.stamina <= stamina - CombatFighter.GuardImpactCost + .1f,
            "Held guard blocks a frontal strike and spends its authored stamina impact cost.");
        fighter.SetGuardHeld(false);
        deadline = Time.realtimeSinceStartup + 4;
        while (!fighter.ReadyForChapterAction && Time.realtimeSinceStartup < deadline) yield return null;
        Check(!fighter.GuardActive && fighter.ReadyForChapterAction, "Releasing guard restores normal movement and combat control.");
        var sequence = new List<string>();
        Action<AttackDefinition> capture = definition => sequence.Add(definition.id);
        fighter.AttackStarted += capture;
        int hits = fighter.HitsDealt;
        Check(fighter.Request(CombatCommand.Light), "The imported sword accepts its first normal attack.");
        deadline = Time.realtimeSinceStartup + 6;
        while (sequence.Count < 2 && Time.realtimeSinceStartup < deadline)
        {
            fighter.Request(CombatCommand.Light);
            yield return null;
        }
        deadline = Time.realtimeSinceStartup + 4;
        while (fighter.HitsDealt < hits + 2 && Time.realtimeSinceStartup < deadline) yield return null;
        fighter.AttackStarted -= capture;
        Check(sequence.Count >= 2 && sequence[0] == "light0" && sequence[1] == "light1" && fighter.HitsDealt >= hits + 2,
            "Buffered normal attacks alternate their two imported cuts and each blade sweep hits the target.");
        deadline = Time.realtimeSinceStartup + 4;
        while (!fighter.ReadyForChapterAction && Time.realtimeSinceStartup < deadline) yield return null;
        fighter.stamina = 100;
        hits = fighter.HitsDealt;
        Check(fighter.Request(CombatCommand.Special), "The imported sword combo accepts its dedicated command.");
        deadline = Time.realtimeSinceStartup + 5;
        while (fighter.HitsDealt == hits && Time.realtimeSinceStartup < deadline) yield return null;
        Check(fighter.HitsDealt > hits && combat.ComboCooldown > 0,
            "The new combo produces a real weapon contact and starts its cooldown.");
        movement.enabled = true;
    }

    void StorageCompatibility()
    {
        string directory = Path.Combine(output, "legacy-save");
        Directory.CreateDirectory(directory);
        // Exact fields supported by the shipped November schema. No new field is required.
        const string legacy = "{\"schemaVersion\":1,\"chapter\":\"ruined-chapel\",\"hp\":61,\"bp\":17,\"committedC\":24,\"potions\":1," +
            "\"permanentFallen\":false,\"bloodA\":true,\"bloodB\":true,\"arrivalSeen\":true,\"checkpointActive\":true,\"fontUsed\":true," +
            "\"altar\":1,\"recordRead\":true,\"mistUnlocked\":true,\"sealBroken\":true,\"towerDiscovered\":true,\"chapterComplete\":true," +
            "\"combatInProgress\":false,\"combatCleared\":true,\"killRewardTaken\":true,\"essencePresent\":false,\"essenceConsumed\":true,\"essenceExpired\":false}";
        string path = Path.Combine(directory, "room06-chapel.json");
        File.WriteAllText(path, legacy);
        var store = new Room06StorySave(directory);
        var old = store.Load();
        Check(old.hp == 61 && old.bp == 17 && old.committedC == 24 && old.altar == 1 &&
            old.chapterComplete && old.essenceConsumed && old.combatCleared,
            "November schema-1 save retains player resources, vow, cleared combat and consumed essence.");
        store.Write(old);
        old.hp = 62;
        store.Write(old);
        File.WriteAllText(path, "{\"schemaVersion\":1,");
        var recovery = new Room06StorySave(directory);
        var restored = recovery.Load();
        Check(restored.hp == 61 && restored.chapterComplete, "Invalid primary JSON recovers its previous complete backup.");
        recovery.Write(restored);
        Check(new Room06StorySave(directory).Load().hp == 61, "Recovered backup can be safely saved and loaded again.");
    }

    void CheckNavigation()
    {
        var path = new NavMeshPath();
        foreach (string id in Room06Chapter.Sites)
        {
            if (id == "throne" && !story.State.sealBroken) continue;
            var point = chapter.World.Target(id).position;
            bool reachable = false;
            for (int step = 0; step < 24; step++)
            {
                float angle = step * Mathf.PI / 12;
                var offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 1.65f;
                if (NavMesh.SamplePosition(point + offset, out var landing, .55f, NavMesh.AllAreas) &&
                    (landing.position - point).sqrMagnitude < 2.3f * 2.3f &&
                    NavMesh.CalculatePath(chapter.Hunter.position, landing.position, NavMesh.AllAreas, path) &&
                    path.status == NavMeshPathStatus.PathComplete)
                {
                    reachable = true;
                    break;
                }
            }
            Check(reachable, "Safe navigation reaches the " + id + " station.");
        }
    }

    IEnumerator CheckInteractionPrompts()
    {
        Vector3 original = chapter.Hunter.position;
        var path = new NavMeshPath();
        for (int index = 0; index < Room06Chapter.Sites.Length; index++)
        {
            string id = Room06Chapter.Sites[index];
            if (id == "throne" && !story.State.sealBroken) continue;
            Vector3 center = chapter.SitePoint(index);
            bool offered = false;
            for (int step = 0; step < 24 && !offered; step++)
            {
                float angle = step * Mathf.PI / 12;
                Vector3 point = center + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 1.65f;
                if (!NavMesh.SamplePosition(point, out var landing, .5f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(original, landing.position, NavMesh.AllAreas, path) ||
                    path.status != NavMeshPathStatus.PathComplete) continue;
                Warp(landing.position);
                yield return null;
                yield return null;
                offered = chapter.Nearby == index;
            }
            Check(offered, "The live E prompt is reachable with clear line of sight at " + id + ".");
        }
        Warp(original);
        yield return null;
    }

    IEnumerator Test()
    {
        yield return null;
        Bind();
        float shaderDeadline = Time.realtimeSinceStartup + 40;
        do { yield return new WaitForSecondsRealtime(.5f); }
        while (UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup < shaderDeadline);
        yield return new WaitForSecondsRealtime(1.5f);
        StorageCompatibility();
        Check(story.State.arrivalSeen && NavMesh.SamplePosition(chapter.Hunter.position, out _, 1f, NavMesh.AllAreas),
            "Fresh chapter opens with hunter on the baked walkable surface.");
        Check(FindObjectsByType<AudioListener>(FindObjectsSortMode.None).Count(item => item.enabled) == 1,
            "Exactly one enabled audio listener exists.");
        Check(fighter.motion.Ready && fighter.motion.actor.avatar && fighter.motion.actor.avatar.isHuman,
            "The hunter has the new motion graph and a valid Humanoid avatar.");
        yield return Picture("01-arrival-dialog-1366", 1366, 768);
        story.Close();
        yield return null;
        yield return null;
        yield return Picture("02-south-entry");
        CheckNavigation();
        yield return CheckInteractionPrompts();
        Check(combat.Approach(new Vector3(0, 0, -10)), "Public navigation accepts a reachable aisle point.");
        float timeout = Time.realtimeSinceStartup + 8;
        while (chapter.Hunter.position.z < -11 && Time.realtimeSinceStartup < timeout) yield return null;
        Check(chapter.Hunter.position.z >= -11, "The shared motion controller carries the hunter along the path.");
        movement.Stop();
        Vector3 beforeRoll = chapter.Hunter.position;
        fighter.transform.rotation = Quaternion.LookRotation(Vector3.forward);
        Check(fighter.Request(CombatCommand.Roll), "The new fighter accepts its defensive roll command.");
        timeout = Time.realtimeSinceStartup + 2;
        while (!fighter.RollingInvulnerable && Time.realtimeSinceStartup < timeout) yield return null;
        float rollHP = fighter.health;
        Check(fighter.RollingInvulnerable && !fighter.Receive(fighter, 1, false, false) &&
            fighter.health == rollHP, "Incoming damage is rejected during the new roll's invulnerability window.");
        yield return new WaitForSeconds(1f);
        Check(Vector3.Distance(beforeRoll, chapter.Hunter.position) > .5f && fighter.State != CombatState.Roll,
            "The full-body roll moves the CharacterController and returns control.");
        movement.Stop(true);
        bool previouslyEquipped = combat.IsEquipped;
        Check(movement.Request(CombatCommand.Equip), "The weapon draw/sheathe control accepts a safe-area command.");
        timeout = Time.realtimeSinceStartup + 4;
        while (combat.IsEquipped == previouslyEquipped && Time.realtimeSinceStartup < timeout) yield return null;
        Check(combat.IsEquipped != previouslyEquipped, "The sword changes attachment during its authored draw/sheathe animation.");
        while (fighter.State != CombatState.Free && Time.realtimeSinceStartup < timeout) yield return null;
        if (!combat.IsEquipped)
        {
            Check(movement.Request(CombatCommand.Equip), "Drawing the weapon restores the armed stance.");
            timeout = Time.realtimeSinceStartup + 4;
            while ((!combat.IsEquipped || fighter.State != CombatState.Free) && Time.realtimeSinceStartup < timeout) yield return null;
        }
        story.Interact("checkpoint");
        story.Close();
        int checkpointHP = story.State.hp;
        story.Interact("checkpoint");
        story.Close();
        Check(story.State.checkpointActive && story.State.hp == checkpointHP, "A revisited checkpoint never grants repeated health.");
        int corruption = story.State.committedC;
        story.Interact("font");
        story.Choose(0);
        Check(story.State.fontUsed && story.State.committedC == corruption - 18, "The main font removes 18 committed corruption once.");
        story.Interact("font");
        story.Choose(0);
        Check(story.State.committedC == corruption - 18, "The spent font cannot be harvested again.");
        story.Interact("altar");
        story.Choose(0);
        Check(story.State.altar == 1 && story.MaxHP == 112, "Vigil choice grants permanent holy growth.");
        story.Close();
        Warp(new Vector3(0, 0, -4));
        yield return Picture("03-middle-nave");
        story.Interact("record");
        story.Choose(0);
        story.Choose(0);
        yield return Picture("04-elias-record-1366", 1366, 768);
        story.Choose(0);
        Check(story.State.recordRead, "All three confession pages are available and record the narrative milestone.");
        Warp(new Vector3(0, 0, 6));
        yield return null;
        yield return Picture("05-north-seal");
        var north = new Vector3(0, 0, 13);
        var route = new NavMeshPath();
        NavMesh.CalculatePath(chapter.Hunter.position, north, NavMesh.AllAreas, route);
        Check(route.status != NavMeshPathStatus.PathComplete, "The intact blood gate blocks ordinary navigation.");
        Check(combat.TrySkillB(north), "Silver Dash starts at a legal approach to the gate.");
        yield return new WaitForSeconds(combat.skills.silverDash.windup + .65f);
        Check(!story.State.sealBroken && chapter.Hunter.position.z < 8, "Silver Dash cannot pass the blood gate.");
        // Varying the authored cost catches training text/low-BP guarantees drifting from combat configuration.
        var originalRules = combat.skills;
        combat.skills = Instantiate(originalRules);
        int authoredCost = combat.skills.bloodMist.bp;
        combat.skills.bloodMist.bp = authoredCost + 3;
        story.State.bp = 0;
        story.Interact("training");
        story.Choose(0);
        Check(story.State.mistUnlocked && story.State.bloodB && story.State.bp == authoredCost + 3,
            "Learning mist equips it and supplies the actual configured one-cast Blood cost.");
        story.Choose(0);
        combat.skills.bloodMist.bp = authoredCost;
        Destroy(combat.skills);
        combat.skills = originalRules;
        yield return new WaitForSeconds(combat.skills.silverDash.cooldown + .1f);
        Warp(new Vector3(0, 0, 6));
        corruption = story.State.committedC;
        int blood = story.State.bp;
        Check(combat.TrySkillB(north), "Blood Mist windup starts toward the authored gate.");
        fighter.Receive(fighter, 1, false, false);
        yield return new WaitForSeconds(.3f);
        timeout = Time.realtimeSinceStartup + 4;
        while (!fighter.ReadyForChapterAction && Time.realtimeSinceStartup < timeout) yield return null;
        Check(story.State.bp == blood && story.State.committedC == corruption && combat.CooldownB <= 0 && !story.State.sealBroken,
            "A pre-release hit interrupts mist with zero Blood cost, corruption and cooldown.");
        Check(combat.TrySkillB(north), "Blood Mist can be retried after interruption.");
        yield return new WaitForSeconds(combat.skills.bloodMist.windup + .75f);
        Check(story.State.sealBroken && chapter.Hunter.position.z > 8.5f &&
            story.State.bp == blood - combat.skills.bloodMist.bp &&
            story.State.committedC == corruption + combat.skills.bloodMist.corruption,
            "Mist crosses the marked gate and settles its resource costs exactly once.");
        yield return Picture("06-open-gate");
        NavMesh.CalculatePath(chapter.Hunter.position, new Vector3(0, 0, 5), NavMesh.AllAreas, route);
        Check(route.status == NavMeshPathStatus.PathComplete, "The opened blood gate supports ordinary return navigation.");
        CheckNavigation();
        yield return CheckInteractionPrompts();
        Warp(new Vector3(-.4f, 0, 1));
        story.State.bp = story.MaxBP;
        corruption = story.State.committedC;
        Check(combat.BeginTrial(), "Optional combat starts through its public chapter entry.");
        yield return null;
        var enemy = FindObjectsByType<CombatFighter>(FindObjectsSortMode.None).FirstOrDefault(item => !item.player && item.Alive);
        Check(enemy && enemy.GetComponentInChildren<Animator>(), "Trial uses a rendered, animated enemy.");
        Check(combat.EnemiesRemaining == 2 && combat.Enemies.Any(item => item.beast),
            "The live trial contains the updated thrall and blood beast controllers.");
        foreach (var foe in combat.Enemies) foe.ChapterStunUntil = Time.time + 5f;
        Check(combat.TrySkillA(enemy.transform.position), "Blood Burst can target the live enemy.");
        yield return new WaitForSeconds(combat.skills.bloodBurst.windup + .2f);
        Check(enemy.health < enemy.maxHealth && story.PendingC == combat.skills.bloodBurst.corruption &&
            story.State.committedC == corruption, "A successful blood hit keeps trial corruption provisional.");
        yield return Picture("07-combat");
        yield return ActionFixture(enemy);
        fighter.Receive(enemy, 999, false, true);
        timeout = Time.realtimeSinceStartup + 8;
        while (story.State.combatInProgress && Time.realtimeSinceStartup < timeout) yield return null;
        Check(!story.State.combatInProgress && !story.State.combatCleared && story.PendingC == 0 &&
            story.State.committedC == corruption && story.State.hp == story.MaxHP && chapter.Hunter.position.z < -9,
            "Defeat returns to the checkpoint, restores HP, and rolls back only trial corruption.");
        story.OpenLoadout();
        story.Choose(0);
        story.Close();
        Warp(new Vector3(-.4f, 0, 1));
        Check(!story.State.bloodA && combat.BeginTrial(), "Skills can be changed between attempts and the failed trial can restart.");
        yield return null;
        enemy = FindObjectsByType<CombatFighter>(FindObjectsSortMode.None).FirstOrDefault(item => !item.player && item.Alive);
        foreach (var foe in combat.Enemies) foe.ChapterStunUntil = Time.time + 1f;
        Check(combat.TrySkillA(enemy.transform.position), "Holy Water starts on the retry.");
        yield return new WaitForSeconds(combat.skills.holyWater.windup + .25f);
        Check(enemy.health < enemy.maxHealth && story.PendingC == 0, "Holy Water deals damage without increasing corruption.");
        movement.SelectEnemy(enemy);
        timeout = Time.realtimeSinceStartup + 60;
        int hitsBefore = fighter.HitsDealt;
        while (!story.State.combatCleared && story.State.combatInProgress && Time.realtimeSinceStartup < timeout)
        {
            enemy = combat.Enemies.Where(item => item && item.Alive)
                .OrderBy(item => (item.transform.position - fighter.transform.position).sqrMagnitude).FirstOrDefault();
            if (enemy && movement.Target != enemy) movement.SelectEnemy(enemy);
            if (story.State.hp < 60 && story.State.potions > 0) combat.TryHeal(false);
            else if (enemy && combat.CooldownA <= 0) combat.TrySkillA(enemy.transform.position);
            yield return null;
        }
        Check(story.State.combatCleared && story.State.killRewardTaken && story.State.essencePresent,
            "Targeted basic attacks defeat the enemy, commit the room, and generate one essence.");
        Check(fighter.HitsDealt > hitsBefore, "The imported sword sweep registered real basic-attack contacts.");
        Warp(story.State.essencePosition);
        timeout = Time.realtimeSinceStartup + 5;
        while ((!fighter.ReadyForChapterAction || combat.Busy) && Time.realtimeSinceStartup < timeout) yield return null;
        Check(combat.CanAbsorb(), "Essence is reachable through the live proximity and line-of-sight checks.");
        int hpBeforeAbsorb = story.State.hp, bpBeforeAbsorb = story.State.bp;
        // Supply the same held-input function used by Update, with only keyboard
        // sampling disabled during this short deterministic threshold fixture.
        combat.enabled = false;
        Check(!combat.UpdateAbsorbHold(true, .1f) && combat.AbsorbHoldProgress > 0 &&
            !combat.Busy, "A short E press only prepares absorption and cannot start the healing channel.");
        yield return null;
        combat.UpdateAbsorbHold(false, .02f);
        Check(combat.AbsorbHoldProgress == 0 && story.State.hp == hpBeforeAbsorb &&
            story.State.bp == bpBeforeAbsorb && story.State.essencePresent,
            "Releasing E before the hold threshold resets preparation without spending the essence.");
        Check(!combat.UpdateAbsorbHold(true, .1f), "A fresh E hold restarts its full preparation threshold.");
        yield return null;
        Check(combat.UpdateAbsorbHold(true, .16f) && combat.Busy,
            "Holding E for the authored threshold starts the real nearby essence channel.");
        combat.UpdateAbsorbHold(false, .02f);
        combat.enabled = true;
        Check(combat.Busy, "Releasing E after channel initiation does not actively cancel healing (GDD R44).");
        yield return new WaitForSeconds(1.6f);
        Check(story.State.essenceConsumed && !story.State.essencePresent &&
            story.State.hp == Mathf.Min(story.MaxHP, hpBeforeAbsorb + 30) &&
            story.State.bp == Mathf.Min(story.MaxBP, bpBeforeAbsorb + 5) &&
            !combat.TryAbsorb() && !combat.BeginTrial(),
            "Cleared trial and consumed essence cannot generate another reward.");
        story.Interact("bell");
        story.Close();
        story.Interact("throne");
        yield return Picture("08-throne-choice-1600");
        yield return Picture("09-throne-choice-1366", 1366, 768);
        story.Choose(0);
        Check(story.State.chapterComplete && story.State.towerDiscovered, "Optional bell lead and main chapter exit remain available.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
        Bind();
        Check(story.State.sealBroken && story.State.combatCleared && story.State.fontUsed &&
            story.State.essenceConsumed && story.State.chapterComplete && !chapter.World.Seal.gameObject.activeSelf,
            "Reload restores the open route, completed story, spent purification, and consumed rewards.");
        story.State.committedC = 81;
        story.State.combatCleared = false;
        story.State.hp = 50;
        story.State.potions = 0;
        story.Save();
        Check(story.BeginCombat(), "Failed-combat recovery fixture starts a transaction.");
        story.AddCorruption(10);
        Check(story.TemporaryFallen && !story.State.permanentFallen, "Crossing the threshold with pending corruption creates temporary Fallen.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
        Bind();
        Check(!story.State.combatInProgress && !story.Fallen && story.PendingC == 0 &&
            story.State.committedC == 81 && story.State.potions == 0 && story.State.hp == story.MaxHP,
            "Loading an interrupted trial preserves permanent consumption and rolls back pending Fallen.");
        story.State.permanentFallen = true;
        story.State.committedC = 20;
        story.Save();
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
        Bind();
        Check(story.State.permanentFallen && story.State.committedC == Room06Story.CorruptionMax,
            "A legacy Permanent Fallen flag always restores the locked corruption cap.");
        File.Copy(Path.Combine(output, "legacy-save/room06-chapel.json"),
            Path.Combine(Environment.GetEnvironmentVariable("ROOM06_SAVE_DIRECTORY"), "room06-chapel.json"), true);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        yield return null;
        yield return null;
        Bind();
        Check(story.State.hp == 61 && story.State.bp == 17 && story.State.altar == 1 &&
            story.State.chapterComplete && story.State.essenceConsumed && !chapter.World.Seal.gameObject.activeSelf,
            "The actual chapter scene resumes a November save with its old resources and completed route.");
    }
}
#endif
