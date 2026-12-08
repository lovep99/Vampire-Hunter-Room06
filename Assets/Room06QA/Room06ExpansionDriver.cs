// Historical expansion-only harness, retained with its original result files.
// Its removed blood-ritual boss API belongs to the pre-duel implementation.
// Run Room06ThirdPersonGate for the current independent warden and full route.
#if ROOM06_LEGACY_EXPANSION_20261205
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VampireCombatTest;

public sealed class Room06ExpansionDriver : MonoBehaviour
{
    public static bool Finished, Passed;
    Room06Chapter chapter;
    Room06Story story;
    Room06Combat combat;
    CombatFighter hero;
    string output, log, saveDirectory;
    int checks;
    bool runtimeException;
    const string Legacy = "{\"schemaVersion\":1,\"chapter\":\"ruined-chapel\",\"hp\":61,\"bp\":17,\"committedC\":24,\"potions\":1," +
        "\"bloodA\":true,\"bloodB\":true,\"arrivalSeen\":true,\"checkpointActive\":true,\"fontUsed\":true,\"altar\":1," +
        "\"recordRead\":true,\"mistUnlocked\":true,\"sealBroken\":true,\"towerDiscovered\":true,\"chapterComplete\":true," +
        "\"combatCleared\":true,\"killRewardTaken\":true,\"essenceConsumed\":true}";

    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        output = Environment.GetEnvironmentVariable("ROOM06_EXPANSION_QA_OUTPUT");
        saveDirectory = Environment.GetEnvironmentVariable("ROOM06_SAVE_DIRECTORY");
        log = Path.Combine(output, "Expansion-PlayMode.txt");
        File.WriteAllText(log, "Expanded chapel / Unity " + Application.unityVersion + "\n");
        Record("Scope: automatic room entry and public gameplay APIs. Route clearing uses documented scripted damage; this is not an unassisted full-combat playthrough. Blade/skill contacts and elite rituals are tested separately.");
        Application.logMessageReceived += RuntimeLog;
        var stack = new Stack<IEnumerator>(); stack.Push(Test());
        while (true)
        {
            object wait;
            try
            {
                if (stack.Count == 0)
                {
                    Check(!runtimeException, "No game runtime exceptions occurred.");
                    Passed = Finished = true; Record("PASS " + checks + " assertions"); yield break;
                }
                var current = stack.Peek();
                if (!current.MoveNext()) { stack.Pop(); continue; }
                wait = current.Current;
                if (wait is IEnumerator nested) { stack.Push(nested); continue; }
            }
            catch (Exception error) { Record("FAIL " + error); Finished = true; yield break; }
            yield return wait;
        }
    }
    void RuntimeLog(string message, string trace, LogType type)
    { if (type == LogType.Exception && !trace.Contains("UnityEditor.")) runtimeException = true; }
    void OnDestroy() { Application.logMessageReceived -= RuntimeLog; }
    void Record(string value) { File.AppendAllText(log, value + "\n"); Debug.Log("ROOM06_EXPANSION_QA " + value); }
    void Check(bool condition, string label)
    { if (!condition) throw new InvalidOperationException(label); checks++; Record(label); }
    IEnumerator Await(Func<bool> condition, float seconds, string label)
    {
        float deadline = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < deadline) yield return null;
        Check(condition(), label);
    }
    void Bind()
    { chapter = FindFirstObjectByType<Room06Chapter>(); story = chapter.Story; combat = chapter.Combat; hero = combat.Fighter; }
    void Warp(Vector3 point)
    {
        if (!NavMesh.SamplePosition(point, out var surface, 1.6f, NavMesh.AllAreas))
            throw new InvalidOperationException("No walkable placement at " + point);
        combat.Motion.Teleport(surface.position);
    }
    IEnumerator Quiet()
    {
        story.Close(); chapter.Resume(); combat.Motion.Stop(true);
        yield return Await(() => !chapter.Overlay && !combat.Busy && hero.ReadyForChapterAction && !combat.InputBlocked,
            6, "Gameplay control returns after the current action/dialogue.");
    }
    IEnumerator Picture(string name, bool chinese, int width = 1600, int height = 900)
    {
        Room06Localization.SetLanguage(chinese);
        Room06QualityDriver.SetResolution(width, height);
        yield return new WaitForSecondsRealtime(1.6f);
        Check(Screen.width == width && Screen.height == height, name + " renders at " + width + " x " + height + ".");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
        yield return new WaitForSecondsRealtime(.2f);
    }
    static bool ChineseText(string text) => text.Any(ch => ch >= 0x2e80 && ch <= 0x9fff);

    void MigrationFixture()
    {
        string directory = Path.Combine(output, "migration"); Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, "room06-chapel.json"); File.WriteAllText(file, Legacy);
        var storage = new Room06StorySave(directory); var migrated = storage.Load();
        Check(migrated.schemaVersion == 2 && migrated.hp == 61 && migrated.bp == 17 && migrated.committedC == 24 &&
            migrated.potions == 1 && migrated.altar == 1 && migrated.fontUsed && migrated.recordRead && migrated.sealBroken,
            "Schema 1 migration retains resources, vows, spent relics and learned story/traversal.");
        Check(migrated.clearedEncounters == 7 && migrated.archiveRead && migrated.vestryRead && migrated.legacyChapterComplete &&
            !migrated.chapterComplete && !migrated.combatCleared && migrated.activeEncounter == 0,
            "The old optional win never awards the new elite or bypasses its mandatory exit gate.");
        storage.Write(migrated); migrated.hp = 62; storage.Write(migrated);
        File.WriteAllText(file, "{\"schemaVersion\":2,");
        var recovered = new Room06StorySave(directory).Load();
        Check(recovered.hp == 61 && recovered.clearedEncounters == 7, "An invalid schema 2 primary recovers its complete previous backup.");
    }

    IEnumerator EarlyVisuals()
    {
        // Temporarily suppress automatic encounters only for art review. Restore
        // every state field and the entry position before any behavioral test.
        string original = JsonUtility.ToJson(story.State); Vector3 position = hero.transform.position;
        story.State.clearedEncounters = 15; story.State.sealBroken = true;
        chapter.World.SetSealOpen(true);
        string[] names = { "01-forecourt-cn", "02-central-nave-cn", "03-west-archive-cn", "04-east-vestry-en", "05-north-sanctum-cn" };
        Vector3[] places = { Room06World.Spawn, new Vector3(0,0,-4), new Vector3(-21,0,-3), new Vector3(21,0,-3), new Vector3(0,0,28) };
        for (int i = 0; i < places.Length; i++) { Warp(places[i]); yield return Picture(names[i], i != 3); }
        Warp(position); JsonUtility.FromJsonOverwrite(original, story.State); chapter.World.SetSealOpen(story.State.sealBroken);
        Room06Localization.SetLanguage(true); yield return null; yield return null;
        Check(story.State.clearedEncounters == 0 && !story.State.sealBroken && !story.State.combatInProgress,
            "Art-only setup was fully restored before the fresh behavioral route.");
    }

    void FreezeCurrentFoes()
    { foreach (var foe in combat.Enemies) if (foe && foe.Alive) foe.ChapterStunUntil = Time.time + 30; }
    void DamageRemainingWave()
    {
        combat.Motion.Stop(true);
        foreach (var foe in combat.Enemies.ToArray()) if (foe && foe.Alive) foe.Receive(hero, foe.health + 1000, true, true);
    }
    IEnumerator Enter(int id, Vector3 point, int count)
    {
        yield return Quiet(); Warp(point);
        yield return Await(() => story.State.combatInProgress && combat.EncounterId == id, 4,
            "Crossing the room threshold automatically starts encounter " + id + ".");
        Check(combat.EnemiesRemaining == count && !story.IsEncounterCleared(id), "Encounter " + id + " spawns its authored live roster.");
    }
    IEnumerator ClearOrdinary(int id)
    {
        int hp = story.State.hp, bp = story.State.bp, corruption = story.State.committedC, pending = story.PendingC;
        DamageRemainingWave();
        yield return Await(() => story.IsEncounterCleared(id) && !story.State.combatInProgress, 3, "Encounter " + id + " settles its persistent completion bit.");
        Check(story.State.hp == Mathf.Min(story.MaxHP, hp + 12) && story.State.bp == Mathf.Min(story.MaxBP, bp + 8) &&
            story.State.committedC == Mathf.Min(100, corruption + pending) && story.PendingC == 0,
            "Ordinary first victory grants exactly +12 HP/+8 BP and commits only its pending corruption.");
        hp = story.State.hp; bp = story.State.bp; story.WinCombat();
        Check(!combat.BeginEncounter(id) && story.State.hp == hp && story.State.bp == bp,
            "A completed encounter cannot restart or grant its first-win resources again.");
    }
    void TakeCache(string id, Func<bool> taken)
    {
        int potions = story.State.potions; story.Interact(id); story.Choose(0);
        Check(taken() && story.State.potions == potions + 1, id + " grants one potion and persists its taken flag.");
        story.Interact(id); story.Choose(0);
        Check(story.State.potions == potions + 1, id + " cannot be collected twice.");
    }

    IEnumerator RealContactFixture()
    {
        FreezeCurrentFoes(); var target = combat.Enemies.First(foe => foe && foe.Alive);
        Warp(target.transform.position + Vector3.back * 1.25f);
        int contacts = hero.HitsDealt; combat.Motion.SelectEnemy(target);
        yield return Await(() => hero.HitsDealt > contacts, 8, "The imported weapon sweep registers an actual normal-attack contact.");
        combat.Motion.Stop(true);
        yield return Await(() => !combat.Busy && hero.ReadyForChapterAction, 5, "The normal attack returns control before a skill.");
        target = combat.Enemies.First(foe => foe && foe.Alive);
        float hp = target.health; int pending = story.PendingC;
        Check(combat.TrySkillA(target.transform.position), "The real Blood Burst release starts on a live forecourt enemy.");
        yield return new WaitForSeconds(combat.skills.bloodBurst.windup + .25f);
        Check(target.health < hp && story.PendingC == pending + combat.skills.bloodBurst.corruption,
            "The real skill damages its target and records provisional encounter corruption.");
    }

    IEnumerator NativeEnemyApproachFixture()
    {
        // No stun, damage injection or disabled enemy component in this fixture.
        var foes = combat.Enemies.Where(foe => foe && foe.Alive).ToArray();
        var starts = foes.Select(foe => foe.transform.position).ToArray();
        var path = new NavMeshPath();
        Check(foes.All(foe => NavMesh.CalculatePath(foe.transform.position, hero.transform.position,
            NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete),
            "Each forecourt enemy has a complete navigation route to the actual player.");
        int attacks = 0; Action<AttackDefinition> countAttack = _ => attacks++;
        foreach (var foe in foes) foe.AttackStarted += countAttack;
        bool sawPath = false;
        float began = Time.time;
        yield return Await(() =>
        {
            sawPath |= foes.Any(foe => foe.GetComponent<Room06EnemyNavigator>().HasPath);
            return foes.Where((foe, i) => Vector3.Distance(foe.transform.position, starts[i]) > 1.2f)
                .Any(foe => Vector3.Distance(foe.transform.position, hero.transform.position) < 3);
        }, 6, "An unfrozen forecourt enemy follows its path and closes to within three metres of the player.");
        Check(sawPath && !combat.InputBlocked, "Live enemy navigation ran with enabled components and unblocked combat input.");
        yield return Await(() => attacks > 0 && hero.LastDamageAt >= began, 10,
            "The approaching enemy starts an imported attack and its real contact damages the hunter.");
        foreach (var foe in foes) if (foe) foe.AttackStarted -= countAttack;
    }

    IEnumerator NativeLocomotionStressFixture()
    {
        // Reproduce the standalone stop/start mixer overflow without replacing
        // animation ticks, movement, collision or attack execution. Only the
        // destinations and stop intent are controlled during the stress window.
        var foes = combat.Enemies.Where(foe => foe && foe.Alive).ToArray();
        var navigators = foes.Select(foe => foe.GetComponent<Room06EnemyNavigator>()).ToArray();
        Warp(new Vector3(0, 0, -40));
        foreach (var navigator in navigators)
        {
            navigator.OwnDecisions = true;
            navigator.HoldPosition = false;
            navigator.Destination = new Vector3(0, 0, -23);
        }
        yield return Await(() => foes.All(foe => foe.State == CombatState.Free), 5,
            "The stop/start fixture reaches Free state with real enemy components enabled.");
        yield return Await(() => foes.Any(foe => !foe.hasControl && foe.motion.Key == foe.walk), 3,
            "Navigator-owned movement selects the imported walk clip while hasControl is false.");
        var probe = foes.First(foe => !foe.hasControl && foe.motion.Key == foe.walk);
        float lastPhase = probe.motion.Phase, phaseDeadline = Time.time + .45f;
        int advancingFrames = 0;
        while (Time.time < phaseDeadline)
        {
            yield return null;
            if (!probe.hasControl && probe.State == CombatState.Free && probe.motion.Key == probe.walk &&
                Mathf.Abs(probe.motion.Phase - lastPhase) > .00001f) advancingFrames++;
            lastPhase = probe.motion.Phase;
        }
        Check(advancingFrames >= 2, "The real manual animation graph advances across Free-state frames despite hasControl=false.");

        var transitions = new int[foes.Length];
        var observers = new Action<string, string>[foes.Length];
        var starts = foes.Select(foe => foe.transform.position).ToArray();
        for (int i = 0; i < foes.Length; i++)
        {
            int index = i;
            observers[i] = (before, after) => transitions[index]++;
            foes[i].motion.Transition += observers[i];
        }
        int frames = 0;
        float began = Time.time;
        while (Time.time - began < 8)
        {
            foreach (var navigator in navigators) navigator.HoldPosition = (frames & 1) == 0;
            frames++;
            yield return null;
        }
        float duration = Time.time - began;
        for (int i = 0; i < foes.Length; i++) foes[i].motion.Transition -= observers[i];
        Record("Locomotion stress: " + frames + " stop/start intent frames in " + duration.ToString("F2") +
            " seconds; per-fighter actual transitions=" + string.Join(",", transitions) +
            "; phase-advancing Free frames=" + advancingFrames + ".");
        Check(frames >= 20 && transitions.All(count => count >= 6),
            "Every ordinary enemy executes repeated real walk/idle transitions under sustained alternating intent.");
        Check(transitions.All(count => count <= Mathf.CeilToInt(duration / .2f) + 3),
            "Locomotion transition requests are coalesced until the preceding fade can finish.");
        Check(foes.Where((foe, i) => Vector3.Distance(starts[i], foe.transform.position) > .5f).Count() == foes.Length,
            "All stressed enemies keep physically moving while their visual requests are coalesced.");
        Check(!runtimeException && foes.All(foe => foe.Alive && foe.motion.Ready),
            "Sustained stop/start requests leave every animation graph alive without game exceptions.");

        foreach (var navigator in navigators) { navigator.OwnDecisions = false; navigator.HoldPosition = false; }
        int attacks = 0; Action<AttackDefinition> countAttack = _ => attacks++;
        foreach (var foe in foes) foe.AttackStarted += countAttack;
        Warp(foes[0].transform.position + Vector3.back * 3.8f);
        float resumed = Time.time;
        float deadline = Time.realtimeSinceStartup + 12, nextSnapshot = 0;
        while (!(attacks > 0 && hero.LastDamageAt >= resumed) && Time.realtimeSinceStartup < deadline)
        {
            if (Time.realtimeSinceStartup >= nextSnapshot)
            {
                NativeSnapshot("Restored AI +" + (Time.time - resumed).ToString("F2") + "s; attack events=" + attacks, foes);
                nextSnapshot = Time.realtimeSinceStartup + 2;
            }
            yield return null;
        }
        NativeSnapshot("Restored AI final; attack events=" + attacks, foes);
        if (!(attacks > 0 && hero.LastDamageAt >= resumed))
        {
            ScreenCapture.CaptureScreenshot(Path.Combine(output, "stress-restored-ai-failure.png"));
            yield return new WaitForSecondsRealtime(.2f);
        }
        Check(attacks > 0 && hero.LastDamageAt >= resumed,
            "After stop/start stress, restored native AI pursues and lands another imported attack.");
        foreach (var foe in foes) if (foe) foe.AttackStarted -= countAttack;
    }

    static string PrivateDiagnostic(object instance, string field)
    {
        var member = instance.GetType().GetField(field,
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return member == null ? "unavailable" : Convert.ToString(member.GetValue(instance), System.Globalization.CultureInfo.InvariantCulture);
    }
    void NativeSnapshot(string label, CombatFighter[] foes)
    {
        var arena = hero.arena;
        Record(label + "; time=" + Time.time.ToString("F2") + "; scale=" + Time.timeScale +
            "; hero=" + hero.transform.position.ToString("F3") + "; HP=" + hero.health + "; state=" + hero.State +
            "; guardHeld=" + hero.GuardHeld + "; guardActive=" + hero.GuardActive + "; rollInvulnerable=" + hero.RollingInvulnerable +
            "; lastDamageAt=" + hero.LastDamageAt + "; blocked=" + combat.InputBlocked + "; action=" + combat.ActionLabel +
            "; overlay=" + chapter.Overlay + "; arenaPaused=" + arena.Paused +
            "; nextAttackAt=" + PrivateDiagnostic(arena, "nextAttackAt") + "; lastTurn=" + PrivateDiagnostic(arena, "lastTurn"));
        foreach (var foe in foes)
        {
            var navigator = foe.GetComponent<Room06EnemyNavigator>();
            var path = new NavMeshPath();
            bool route = NavMesh.CalculatePath(foe.transform.position, hero.transform.position, NavMesh.AllAreas, path);
            Record("  " + foe.label + "; pos=" + foe.transform.position.ToString("F3") + "; HP=" + foe.health +
                "; state=" + foe.State + "; control=" + foe.hasControl + "; motion=" + foe.motion.Key + ":" + foe.motion.Phase +
                "; actionsStarted=" + foe.ActionsStarted + "; facing=" + foe.transform.forward.ToString("F3") +
                "; blending=" + foe.motion.IsBlending + "; attack=" + (foe.Attack == null ? "none" : foe.Attack.id) +
                "; distance=" + Vector3.Distance(foe.transform.position, hero.transform.position).ToString("F3") +
                "; visible=" + arena.Visible(foe, hero) + "; otherAttacking=" + arena.OtherAttacking(foe) +
                "; nav=" + navigator.enabled + "; own=" + navigator.OwnDecisions + "; hold=" + navigator.HoldPosition +
                "; destination=" + navigator.Destination.ToString("F3") + "; hasPath=" + navigator.HasPath +
                "; calculatedRoute=" + route + ":" + path.status + "; stunnedUntil=" + foe.ChapterStunUntil +
                "; routeCorners=" + string.Join("/", path.corners.Select(corner => corner.ToString("F3"))) +
                "; decisionAt=" + PrivateDiagnostic(navigator, "decisionAt") + "; recoverAt=" + PrivateDiagnostic(navigator, "recoverAt") +
                "; prepared=" + PrivateDiagnostic(navigator, "prepared"));
        }
    }

    IEnumerator ReachAllPrompts()
    {
        var path = new NavMeshPath(); Vector3 original = hero.transform.position;
        for (int i = 0; i < Room06Chapter.Sites.Length; i++)
        {
            var marker = chapter.World.Target(Room06Chapter.Sites[i]); Check(marker, "World marker exists: " + Room06Chapter.Sites[i]);
            bool found = false;
            for (int step = 0; step < 24 && !found; step++)
            {
                float angle = step * Mathf.PI / 12;
                var probe = marker.position + new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 1.65f;
                if (!NavMesh.SamplePosition(probe, out var landing, .55f, NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(original, landing.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete) continue;
                Warp(landing.position); yield return null; yield return null;
                found = chapter.Nearby == i;
            }
            Check(found, "A complete path and unobstructed live E prompt reach " + Room06Chapter.Sites[i] + ".");
        }
        Warp(original); yield return null;
    }

    IEnumerator EliteRitualFixture()
    {
        var elite = combat.Elite; var boss = elite.Fighter;
        Warp(new Vector3(0,0,32));
        yield return Await(() => combat.EncounterGateClosed, 3, "The sanctuary gate closes only for the live elite wave after entry.");
        yield return Picture("08-elite-sanctum-cn", true);
        yield return Await(() => elite.MarkPositions.Count == 1 && elite.WarningRemaining > .2f, 15,
            "Phase 1 telegraphs one real ground blood mark before releasing damage.");
        int before = story.State.hp, releases = elite.BloodRituals;
        Warp(elite.MarkPositions[0]);
        ScreenCapture.CaptureScreenshot(Path.Combine(output, "09-elite-blood-warning.png"));
        yield return Await(() => elite.BloodRituals > releases, 4, "The telegraphed blood ritual reaches its timed release.");
        Check(story.State.hp == before - 22, "Standing inside the first blood circle causes exactly 22 real damage.");

        // Range placement isolates circle timing from the independent melee AI.
        story.State.hp = story.MaxHP; Warp(new Vector3(0,0,35));
        yield return Await(() => elite.MarkPositions.Count > 0 && elite.WarningRemaining > .4f, 16,
            "The elite schedules another blood ritual after its recovery.");
        before = story.State.hp; releases = elite.BloodRituals;
        var mark = elite.MarkPositions[0];
        Vector3 safe = mark + (mark.x > 0 ? Vector3.left : Vector3.right) * 4.5f;
        Check(combat.Approach(safe), "A public movement path can leave the telegraphed circle.");
        yield return Await(() => elite.BloodRituals > releases, 4, "The second blood mark releases after its dodge window.");
        Check(story.State.hp == before, "Leaving the circle before release avoids its damage."); combat.Motion.Stop(true);

        story.State.hp = story.MaxHP;
        boss.Receive(hero, Mathf.Max(1, boss.health - boss.maxHealth * .45f), true, true);
        Warp(new Vector3(0,0,32));
        yield return Await(() => elite.Phase == 2, 3, "Crossing half health changes the elite to its blood-frenzy phase.");
        yield return Await(() => elite.MarkPositions.Count == 2 && elite.WarningRemaining > .3f, 16,
            "The enraged elite telegraphs two distinct blood circles.");
        Vector3 overlap = (elite.MarkPositions[0] + elite.MarkPositions[1]) * .5f;
        Check(Vector3.Distance(elite.MarkPositions[0], elite.MarkPositions[1]) >= 3,
            "Frenzy marks are separated enough to leave readable escape routes.");
        Warp(overlap); before = story.State.hp; releases = elite.BloodRituals;
        yield return Await(() => elite.BloodRituals > releases, 4, "The frenzy blood marks finish their timed release.");
        Check(story.State.hp == before - 26, "Overlapping frenzy circles settle a single 26-damage transaction.");
    }

    IEnumerator Test()
    {
        yield return null; Bind();
        float warmup = Time.realtimeSinceStartup + 40;
        do { yield return new WaitForSecondsRealtime(.5f); } while (UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup < warmup);
        MigrationFixture();
        Check(Room06Localization.Chinese, "A fresh settings directory defaults to Chinese.");
        var font = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
        Check(font, "The packaged Noto Sans SC font is available.");
        const string glyphs = "吸血鬼猎人圣所档案守卫血雾药剂";
        font.RequestCharactersInTexture(glyphs, 24);
        Check(glyphs.All(font.HasCharacter), "The real font contains representative Chinese gameplay glyphs.");
        string opened = story.Text;
        Check(ChineseText(Room06Localization.Text(opened)), "The already-open arrival dialogue renders in Chinese.");
        Room06Localization.SetLanguage(false);
        Check(!ChineseText(Room06Localization.Text(opened)), "The same open dialogue switches immediately to English.");
        yield return Picture("00-arrival-cn-1366", true, 1366, 768);
        yield return Quiet(); yield return EarlyVisuals();
        chapter.OpenMap(); yield return null; yield return null;
        Check(chapter.MapOpen && chapter.Overlay && Time.timeScale == 0, "The chapter map pauses gameplay without changing progress.");
        yield return Picture("05b-chapter-map-cn", true);
        chapter.Resume(); yield return null; yield return null;
        Check(!chapter.MapOpen && Time.timeScale == 1, "Closing the map restores gameplay time.");

        string dynamic = Room06Localization.Pick("Verification marker 17", "验证标记17"); story.Notify(dynamic);
        Room06Localization.SetLanguage(false);
        Check(Room06Localization.Text(chapter.Toast) == "Verification marker 17", "A previously emitted dynamic toast switches language without being recreated.");
        Room06Localization.ReloadSetting(); Check(!Room06Localization.Chinese, "The independent language setting survives reload from disk.");
        Room06Localization.SetLanguage(true);
        story.Interact("archive"); story.Close(); story.Interact("vestry"); story.Close(); story.Interact("record"); story.Close();
        Check(!story.State.archiveRead && !story.State.vestryRead && !story.State.recordRead, "Uncleared wings and missing evidence cannot complete the confession.");
        TakeCache("cacheSouth", () => story.State.cacheSouthTaken);
        story.Interact("checkpoint"); story.Close();
        Check(story.CheckpointPosition == Room06World.Checkpoint, "The lit initial vigil becomes the pre-mist checkpoint.");
        yield return Enter(1, new Vector3(0,0,-34), 3);
        story.Interact("archive"); Check(!story.State.archiveRead && !story.IsModal, "Active combat blocks clue interaction.");
        yield return NativeEnemyApproachFixture();
        yield return NativeLocomotionStressFixture();
        yield return RealContactFixture(); yield return ClearOrdinary(1); yield return Quiet();

        Warp(new Vector3(0,0,-4)); story.Interact("font"); story.Choose(0);
        int purified = story.State.committedC; story.Interact("font"); story.Choose(0);
        Check(story.State.fontUsed && story.State.committedC == purified, "The expanded route retains one-use purification.");
        story.Interact("altar"); story.Choose(0); Check(story.State.altar == 1, "The central altar still records the selected vow.");
        yield return Enter(2, new Vector3(-14,0,-3), 2); FreezeCurrentFoes(); yield return ClearOrdinary(2); yield return Quiet();
        story.Interact("archive"); Check(story.State.archiveRead && !story.State.vestryRead, "The cleared archive gives only its own clue.");
        string clue = story.Text; Room06Localization.SetLanguage(false);
        Check(!ChineseText(Room06Localization.Text(clue)), "New Chinese clue prose converts immediately to English while open.");
        yield return Picture("06-archive-clue-en-1366", false, 1366, 768); story.Close();
        story.Interact("record"); story.Close(); Check(!story.State.recordRead, "One clue alone cannot unlock the complete central record.");
        TakeCache("cacheWest", () => story.State.cacheWestTaken);
        yield return Enter(3, new Vector3(14,0,-3), 3);
        Check(combat.Enemies.Any(foe => foe && foe.Alive && foe.beast), "The eastern wing includes its authored blood beast.");
        FreezeCurrentFoes(); yield return ClearOrdinary(3); yield return Quiet();
        story.Interact("vestry"); story.Close(); Check(story.State.archiveRead && story.State.vestryRead, "Both separately guarded evidence items are now secured.");
        story.Interact("record"); story.Choose(0); story.Choose(0); story.Choose(0);
        Check(story.State.recordRead, "Both clues allow all three confession pages to record the main story milestone.");
        bool trialRequested = false; story.TrialRequested += () => trialRequested = true;
        story.Interact("training"); story.Choose(0); story.Close(); story.Interact("training");
        Check(story.State.mistUnlocked && story.State.bloodB && story.Choices.Length == 2 && !trialRequested,
            "Training teaches mist and offers loadout/leave only; it has no optional combat entry."); story.Close();
        Check(story.CheckpointPosition == new Vector3(0,0,5), "Learning mist advances the retry checkpoint to the seal approach.");
        yield return Quiet(); Warp(new Vector3(0,0,6)); yield return Picture("07-blood-seal-cn", true);
        Check(combat.TrySkillB(new Vector3(0,0,14)), "Real Blood Mist Dash starts toward the authored blood seal.");
        yield return Await(() => story.State.sealBroken && combat.EncounterId == 4, 5, "Mist opens the seal and crossing it automatically begins the mandatory northern encounter.");
        Check(combat.Wave == 1 && combat.EnemiesRemaining == 2 && !story.IsEncounterCleared(4), "The northern encounter starts with two sentries, not an already-cleared boss.");
        FreezeCurrentFoes(); yield return Await(() => hero.ReadyForChapterAction && !combat.Busy, 5, "Mist movement finishes before northern combat actions.");
        int baseC = story.State.committedC;
        var sentry = combat.Enemies.First(foe => foe && foe.Alive);
        story.State.bp = story.MaxBP;
        Record("Northern cast setup: CD=" + combat.CooldownA + ", BP=" + story.State.bp + ", blocked=" + combat.InputBlocked +
            ", fighter=" + hero.State + ", action=" + combat.ActionLabel + ", hero=" + hero.transform.position +
            ", sentry=" + sentry.transform.position + ", toast=" + chapter.Toast);
        yield return Await(() => combat.CooldownA <= 0 && !combat.InputBlocked && !combat.Busy && hero.ReadyForChapterAction,
            10, "The previously used skill has genuinely finished cooling down before the northern fixture.");
        bool northernCast = combat.TrySkillA(sentry.transform.position);
        if (!northernCast) Record("Northern cast rejected: CD=" + combat.CooldownA + ", BP=" + story.State.bp +
            ", blocked=" + combat.InputBlocked + ", fighter=" + hero.State + ", action=" + combat.ActionLabel +
            ", hero=" + hero.transform.position + ", sentry=" + sentry.transform.position + ", toast=" + chapter.Toast);
        Check(northernCast, "A blood skill starts a pending northern corruption transaction.");
        yield return new WaitForSeconds(combat.skills.bloodBurst.windup + .3f);
        Check(story.PendingC > 0 && story.State.committedC == baseC, "Northern combat corruption remains provisional before the elite is defeated.");
        yield return Await(() => hero.ReadyForChapterAction && !combat.Busy, 5, "The blood cast returns control for a real healing channel.");
        story.State.hp = 40; yield return null; int potions = story.State.potions;
        Check(combat.TryHeal(false), "The actual potion channel starts during the first elite attempt.");
        yield return new WaitForSeconds(1.7f);
        Check(story.State.potions == potions - 1 && story.State.hp > 40, "The completed potion channel consumes one durable potion.");
        DamageRemainingWave();
        Check(story.State.combatInProgress && !story.IsEncounterCleared(4) && story.State.committedC == baseC,
            "Defeating the sentries does not settle corruption or prematurely clear encounter 4.");
        yield return Await(() => combat.Wave == 2 && combat.Elite && combat.Elite.Fighter.Alive, 5, "The second wave spawns the live Crimson Keeper.");
        story.Interact("throne"); Check(!story.State.chapterComplete, "A living mandatory elite blocks the northern exit.");
        Warp(new Vector3(0,0,20)); yield return null; yield return null;
        Check(combat.EncounterGateClosed, "The elite encounter closes its sanctuary gate behind entry.");
        hero.Receive(combat.Elite.Fighter, 10000, true, true);
        yield return Await(() => !story.State.combatInProgress && hero.Alive, 9, "Defeat restores a playable hunter at the advanced checkpoint.");
        Check(story.State.clearedEncounters == 7 && story.PendingC == 0 && story.State.committedC == baseC &&
            story.State.potions == potions - 1 && story.State.cacheWestTaken && story.State.cacheSouthTaken &&
            Vector3.Distance(hero.transform.position, new Vector3(0,0,5)) < 2 && !combat.EncounterGateClosed,
            "Elite defeat rolls back pending corruption only, preserving won rooms and spent supplies/potions, and reopens the gate.");

        yield return Enter(4, new Vector3(0,0,10), 2); FreezeCurrentFoes(); DamageRemainingWave();
        yield return Await(() => combat.Wave == 2 && combat.Elite, 5, "The failed elite encounter can restart with both waves intact.");
        yield return EliteRitualFixture();
        combat.Elite.Fighter.Receive(hero, 10000, true, true);
        yield return Await(() => story.IsEncounterCleared(4) && !story.State.combatInProgress, 3, "Only defeating the elite records the fourth completion bit.");
        Check(story.State.clearedEncounters == 15 && story.State.essenceEncounter == 4 && story.State.essencePresent &&
            !combat.EncounterGateClosed, "Elite victory creates one correctly identified essence and opens the sanctuary route.");
        yield return Quiet(); Warp(story.State.essencePosition); yield return Quiet();
        Check(combat.CanAbsorb() && combat.TryAbsorb(), "The victorious elite essence is genuinely reachable and accepts absorption.");
        yield return new WaitForSeconds(1.6f);
        Check(story.State.essenceConsumed && !combat.TryAbsorb() && !combat.BeginEncounter(4), "Consumed elite essence and the cleared encounter cannot farm repeated rewards.");
        yield return Quiet(); yield return ReachAllPrompts();
        story.Interact("throne"); yield return Picture("10-north-exit-cn-1366", true, 1366, 768); story.Choose(0);
        Check(story.State.chapterComplete, "The northern exit completes the chapter only after the elite victory.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); yield return null; yield return null; Bind();
        Check(story.State.clearedEncounters == 15 && story.State.chapterComplete && story.State.essenceConsumed &&
            story.State.cacheWestTaken && story.State.cacheSouthTaken && story.State.archiveRead && story.State.vestryRead,
            "A real scene reload restores all four encounters, both clues, both spent caches and the consumed elite reward.");

        // Simulate closing the application during an uncommitted elite retry.
        story.State.clearedEncounters = 7; story.State.combatCleared = false; story.State.chapterComplete = false;
        story.State.committedC = 81; story.State.hp = 40; story.State.potions = 0;
        Check(story.BeginEncounter(4), "The interrupted-save fixture opens a valid elite transaction.");
        story.AddCorruption(10); Check(story.TemporaryFallen, "Pending northern corruption can cause temporary Fallen.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); yield return null; yield return null; Bind();
        Check(story.State.clearedEncounters == 7 && story.State.activeEncounter == 0 && !story.State.combatInProgress &&
            !story.Fallen && story.PendingC == 0 && story.State.committedC == 81 && story.State.potions == 0 && story.State.hp == story.MaxHP,
            "Loading a battle interrupted by closing the game rolls back pending Fallen without refunding durable consumption.");
        File.WriteAllText(Path.Combine(saveDirectory, "room06-chapel.json"), Legacy);
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); yield return null; yield return null; Bind();
        Check(story.State.hp == 61 && story.State.bp == 17 && story.State.potions == 1 && story.State.clearedEncounters == 7 &&
            !story.IsEncounterCleared(4) && !story.State.chapterComplete, "The actual scene resumes a schema 1 completed save without skipping the new elite.");
        story.Interact("throne"); Check(!story.State.chapterComplete && !story.IsModal, "Even a migrated old completion cannot enter the throne passage before the new elite.");
        Room06Localization.SetLanguage(false); story.OpenRestart(); story.Choose(1);
        yield return null; yield return null; Bind();
        Room06Localization.ReloadSetting();
        Check(!Room06Localization.Chinese && story.State.clearedEncounters == 0 && !story.State.cacheWestTaken && !story.State.archiveRead,
            "Restarting chapter progress resets encounters and supplies while preserving the separately saved language preference.");
        yield return Picture("11-restarted-arrival-en", false);
    }
}
#endif

#endif
