#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

// Real rendered Play Mode verification. This is deliberately separate from the
// combat/route regression; no result from an earlier run is counted here.
public sealed class Room06PresentationDriver : MonoBehaviour
{
    public static bool Finished, Passed;
    Room06Chapter chapter;
    Room06Story story;
    Room06Combat combat;
    Room06Motion motion;
    Room06Camera rig;
    Room06CinematicDirector cine;
    Room06HUD hud;
    Camera view;
    string output, log;
    int checks, errors, cameraCount, listenerCount;

    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        output = Environment.GetEnvironmentVariable("ROOM06_PRESENTATION_QA_OUTPUT");
        Directory.CreateDirectory(output);
        log = Path.Combine(output, "Presentation-PlayMode.txt");
        File.WriteAllText(log, "Room 06 UI / cinematic integration · Unity " + Application.unityVersion + "\n");
        Record("Scope: actual Unity rendering, transforms, world collision and shared gameplay/menu methods. OS key/mouse events are not synthesized. UI layout assertions use the rectangles/text captured by the actual draw calls; appearance is reviewed separately from screenshots.");
        Record("Story fixtures explicitly set cleared-room/evidence state to isolate presentation. They are not a route playthrough. The legacy combat regression is run and reported separately.");
        Application.logMessageReceived += RuntimeLog;
        var stack = new Stack<IEnumerator>(); stack.Push(Test());
        while (true)
        {
            object next;
            try
            {
                if (stack.Count == 0)
                {
                    Check(errors == 0, "No runtime errors, exceptions or failed assertions occurred.");
                    Passed = Finished = true; Record("PASS " + checks + " assertions"); yield break;
                }
                var current = stack.Peek();
                if (!current.MoveNext()) { stack.Pop(); continue; }
                next = current.Current;
                if (next is IEnumerator nested) { stack.Push(nested); continue; }
            }
            catch (Exception error)
            {
                Record("FAIL " + error);
                ScreenCapture.CaptureScreenshot(Path.Combine(output, "failure.png"));
                Finished = true; yield break;
            }
            yield return next;
        }
    }
    void RuntimeLog(string text, string trace, LogType kind)
    {
        if (kind != LogType.Error && kind != LogType.Exception && kind != LogType.Assert) return;
        errors++; File.AppendAllText(Path.Combine(output, "RuntimeErrors.txt"), kind + ": " + text + "\n" + trace + "\n");
    }
    void OnDestroy() { Application.logMessageReceived -= RuntimeLog; }
    void Record(string text) { File.AppendAllText(log, text + "\n"); Debug.Log("ROOM06_PRESENTATION_QA " + text); }
    void Check(bool value, string label) { if (!value) throw new InvalidOperationException(label); checks++; Record(label); }
    IEnumerator Await(Func<bool> condition, float seconds, string label)
    {
        float until = Time.realtimeSinceStartup + seconds;
        while (!condition() && Time.realtimeSinceStartup < until) yield return null;
        Check(condition(), label);
    }
    void Bind()
    {
        chapter = FindFirstObjectByType<Room06Chapter>(); story = chapter.Story; combat = chapter.Combat;
        motion = combat.Motion; view = chapter.View; rig = view.GetComponent<Room06Camera>();
        cine = chapter.Cinematics; hud = chapter.GetComponent<Room06HUD>();
    }
    string StateJson => JsonUtility.ToJson(story.State);
    static int SceneCameras => FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(c => c.gameObject.scene.IsValid());
    static int SceneListeners => FindObjectsByType<AudioListener>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(c => c.gameObject.scene.IsValid());
    static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0, value.z);
    void Warp(Vector3 point)
    {
        if (!NavMesh.SamplePosition(point, out var surface, 1.6f, NavMesh.AllAreas)) throw new InvalidOperationException("No NavMesh at " + point);
        motion.Teleport(surface.position); Physics.SyncTransforms();
    }
    void Near(string site)
    {
        var subject = chapter.World.Target(site); if (!subject) throw new InvalidOperationException("Missing station " + site);
        for (int i = 0; i < 16; i++)
        {
            Vector3 sample = Flat(subject.position) + Quaternion.Euler(0, i * 22.5f, 0) * Vector3.back * 1.9f;
            if (!NavMesh.SamplePosition(sample, out var hit, .5f, NavMesh.AllAreas)) continue;
            Warp(hit.position); rig.yaw = 31; rig.pitch = 16; rig.distance = 5.1f; rig.SetLock(false); rig.SnapToTarget(); return;
        }
        throw new InvalidOperationException("No nearby station viewpoint for " + site);
    }
    IEnumerator FreeCamera()
    {
        story.Close(); chapter.Resume(); cine.Cancel(); motion.Stop(true); motion.SetManualInput(null);
        yield return Await(() => !cine.Active && !cine.IsReturning && !rig.CinematicActive && !chapter.Overlay && !combat.InputBlocked && Time.timeScale == 1,
            4, "Closing presentation restores the free camera, gameplay input and normal time.");
    }
    IEnumerator Picture(string name, bool chinese = true, int width = 1600, int height = 900)
    {
        Room06Localization.SetLanguage(chinese); Room06QualityDriver.SetResolution(width, height);
        yield return new WaitForSecondsRealtime(.2f); yield return new WaitForEndOfFrame();
        Check(Screen.width == width && Screen.height == height, name + " renders at " + width + " × " + height + ".");
        ScreenCapture.CaptureScreenshot(Path.Combine(output, name + ".png"));
        yield return new WaitForSecondsRealtime(.12f);
    }
    bool Inside(Rect rect) => rect.width > 0 && rect.height > 0 && !float.IsNaN(rect.x) && !float.IsNaN(rect.y) &&
        rect.x >= -1 && rect.y >= -1 && rect.xMax <= Screen.width + 1 && rect.yMax <= Screen.height + 1;
    void CheckLanguageControls(string context)
    {
        // Measure the HUD's real cached CompactChoice font, including Label's
        // Chinese fallback, against its actual screen-space button rectangles.
        // No duplicate UI or substitute font is drawn by this fixture.
        var skin = (Room06UiStyle)typeof(Room06HUD).GetField("ui", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(hud);
        var label = new GUIStyle(skin.Text(16, Room06UiStyle.Paper, TextAnchor.MiddleCenter, false));
        Font chinese = (Font)typeof(Room06UiStyle).GetField("chinese", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(skin);
        Rect[] buttons = { hud.Layout.LanguageChinese, hud.Layout.LanguageEnglish };
        string[] captions = { "简体中文", "English" };
        Font current = label.font;
        for (int i = 0; i < captions.Length; i++)
        {
            label.font = i == 0 ? chinese : current;
            Vector2 size = label.CalcSize(new GUIContent(captions[i]));
            Check(Inside(buttons[i]) && !label.wordWrap && size.x <= buttons[i].width - 16 + .5f &&
                size.y <= buttons[i].height - 4 + .5f,
                context + " fits the actual " + captions[i] + " font within CompactChoice's padded single-line label.");
        }
        Check(!buttons[0].Overlaps(buttons[1]), context + " keeps the language selectors separate.");
    }
    void CheckChoices(string context)
    {
        var layout = hud.Layout;
        Check(layout.ChoiceRects.Count == story.Choices.Length && layout.ChoiceLabels.Count == story.Choices.Length,
            context + " renders exactly the current story choices.");
        Check(layout.ChoiceRects.All(Inside), context + " keeps every choice inside the visible screen.");
        for (int i = 0; i < layout.ChoiceRects.Count; i++)
        {
            Check(layout.ChoiceLabels[i].Contains(Room06Localization.Text(story.Choices[i])), context + " choice " + (i + 1) + " retains its localized label.");
            for (int j = i + 1; j < layout.ChoiceRects.Count; j++)
                Check(!layout.ChoiceRects[i].Overlaps(layout.ChoiceRects[j]), context + " choices " + (i + 1) + " and " + (j + 1) + " do not overlap.");
        }
        Check(layout.DisplayBody == Room06Localization.Text(story.Text) && layout.DisplayTitle == Room06Localization.Text(story.Title),
            context + " displays the exact current localized story page rather than a stale cinematic caption.");
        Check(Inside(layout.BodyViewport) && layout.BodyFontSizePixels >= 13 &&
            (layout.BodyContentHeight <= layout.BodyViewport.height + 2 || layout.HasScrollableBody),
            context + " keeps readable text in a bounded viewport with scrolling when content is taller.");
    }
    void CheckSceneClearance(string label)
    {
        Vector3 focus = cine.FocusPoint;
        Vector3 screen = view.WorldToViewportPoint(focus);
        Check(screen.z > view.nearClipPlane && screen.x > .035f && screen.x < .965f && screen.y > .20f && screen.y < .94f,
            label + " keeps its actual focus point visible above the caption area.");
        Vector2 pixel = new Vector2(screen.x * Screen.width, (1 - screen.y) * Screen.height);
        Check(!hud.Layout.BodyViewport.Contains(pixel), label + " keeps the story subject out of the rendered reading-text viewport.");
        Check(!Physics.CheckSphere(view.transform.position, .12f, 1 << 8, QueryTriggerInteraction.Ignore),
            label + " keeps the rendered camera outside solid chapel geometry.");
        Vector3 delta = focus - view.transform.position;
        var blockers = Physics.RaycastAll(view.transform.position, delta.normalized, Mathf.Max(0, delta.magnitude - .25f), 1 << 8, QueryTriggerInteraction.Ignore);
        bool wall = blockers.Any(hit => !(cine.SubjectTransform && hit.transform.IsChildOf(cine.SubjectTransform)) &&
            (hit.collider.bounds.size.x > 3 || hit.collider.bounds.size.z > 3) && hit.collider.bounds.size.y > 1.4f);
        Check(!wall, label + " does not hide the story focus behind a full wall.");
    }
    IEnumerator OpenStation(string context)
    {
        yield return FreeCamera(); Near(context); yield return null;
        story.Interact(context);
        yield return Await(() => story.IsModal && cine.Active && cine.ContextId == context, 3,
            "Inspecting nearby " + context + " starts its authored story camera.");
        yield return new WaitForSecondsRealtime(.45f); yield return new WaitForEndOfFrame();
        CheckChoices(context); CheckSceneClearance(context);
    }

    IEnumerator Test()
    {
        yield return null; yield return null; Bind();
        Check(cine && hud && rig, "The live chapter binds its cinematic director, unified HUD and existing third-person rig.");
        ProtectedStoryFixture();
        cameraCount = SceneCameras; listenerCount = SceneListeners;
        yield return Await(() => cine.Active && cine.ContextId == "arrival" && story.IsModal, 4,
            "The real fresh-save arrival opens its story page and chapter reveal.");
        var start = view.transform.position; var rotation = view.transform.rotation; float fov = view.fieldOfView;
        string arrival = StateJson, text = story.Text;
        Vector3 hunter = chapter.Hunter.position;
        motion.SetManualInput(Vector3.right); motion.MeleeAttack();
        yield return new WaitForSecondsRealtime(.7f); motion.SetManualInput(null);
        Check(Vector3.Distance(view.transform.position, start) > .04f || Quaternion.Angle(rotation, view.transform.rotation) > .8f || Mathf.Abs(view.fieldOfView - fov) > .2f,
            "The arrival performs real camera movement while the story pauses gameplay.");
        Check(Time.timeScale == 0 && combat.InputBlocked && Vector3.Distance(hunter, chapter.Hunter.position) < .03f && !motion.Presentation.IsAttacking,
            "Arrival movement and attack inputs are blocked while the cinematic advances on unscaled time.");
        yield return new WaitForEndOfFrame(); CheckChoices("arrival");
        CheckSceneClearance("arrival"); yield return Picture("01-arrival-cn");
        cine.SkipMotion(); yield return null; yield return null;
        Check(story.IsModal && story.Text == text && StateJson == arrival,
            "Skipping camera motion preserves the arrival text, open choice and saved story state.");
        chapter.HandleEscape();
        yield return Await(() => !cine.Active && !cine.IsReturning && !rig.CinematicActive && Time.timeScale == 1, 4,
            "The same escape handler used by real input cancels the reveal and returns camera ownership.");

        Record("ISOLATED STORY SETUP: mark encounters clear for station-only presentation checks; retain all original callbacks/text.");
        story.State.clearedEncounters = 15; story.State.combatCleared = true; story.State.sealBroken = true;
        chapter.World.SetSealOpen(true); story.State.archiveRead = story.State.vestryRead = true;
        story.State.recordRead = false; story.State.altar = 0; story.State.fontUsed = false;
        yield return LayoutFixture();
        yield return ChoiceAndPageFixture();
        yield return ObstructionFixture();
        yield return MenuFixture();
        yield return LanguageRoundTripFixture();
        yield return RepeatAndRemoteFixture();
        yield return CombatAndReloadFixture();
        ProtectedStoryFixture();
    }

    void ProtectedStoryFixture()
    {
        string source = Path.Combine(Application.dataPath, "Room06/Scripts/Room06StoryState.cs");
        using (var digest = SHA256.Create())
        {
            string actual = BitConverter.ToString(digest.ComputeHash(File.ReadAllBytes(source))).Replace("-", "").ToLowerInvariant();
            Check(actual == "7aae2ea00f065f8614ad7d7bbba8a42dc84a5634cc3357c19051cd5ae1a939ba" && Room06StoryState.CurrentVersion == 2,
                "The original save-state source and schema remain byte-for-byte unchanged.");
        }
        var pages = (string[])typeof(Room06Story).GetField("Pages", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        string[] original = {
            "A first entry, in the small, even hand you remember.\n\n\"The font eased the shaking again. There is time to finish the cure. Tomorrow I shall return the key to the village elder.\"",
            "The same date has been scratched out twice.\n\n\"The fever took three more this winter. If one life buys the strength to spare a hundred, how can I refuse it?\"\n\nBelow the entry is an order for the north gate to be opened after dark.",
            "The last sheet lists villagers by name. Next to each, a time.\n\n\"They would refuse if I asked. I shall bear the decision for them.\"\n\nHe came back to this font. He knew where the cure lay. Then he signed the order. You fold the list and put it inside your coat."
        };
        Check(pages.SequenceEqual(original), "All three original confession pages remain unchanged.");
    }

    IEnumerator LayoutFixture()
    {
        yield return FreeCamera(); Warp(new Vector3(0, 0, -39)); rig.SnapToTarget();
        foreach (var size in new[] { new Vector2Int(1600, 900), new Vector2Int(1366, 768), new Vector2Int(1280, 720) })
        {
            yield return Picture("02-gameplay-" + size.x, size.x != 1366, size.x, size.y);
            var layout = hud.Layout;
            Check(layout.Mode == "gameplay" && Inside(layout.Vitals) && Inside(layout.Objective) && Inside(layout.Compass) && Inside(layout.JournalButton),
                size.x + " gameplay draws bounded vitals, objective, compass and journal regions.");
            Check(layout.Vitals.xMin < Screen.width * .12f && layout.Vitals.yMax < Screen.height * .25f &&
                layout.Objective.xMin < Screen.width * .15f && layout.Objective.yMax < Screen.height * .38f,
                size.x + " places health and the objective in the upstream Prologue/Courtyard upper-left hierarchy.");
            Check(Mathf.Abs(layout.Compass.center.x - Screen.width * .5f) < Screen.width * .12f && layout.Compass.yMax < Screen.height * .20f &&
                layout.JournalButton.center.x > Screen.width * .75f && layout.JournalButton.yMax < Screen.height * .20f,
                size.x + " uses the upstream top-centre compass and upper-right journal placement.");
            Check(layout.SkillRects.Count == 4 && layout.SkillLabels.Count == 4 && layout.SkillStatuses.Count == 4 &&
                layout.SkillAvailable.Count == 4 && layout.SkillCooldowns.Count == 4 &&
                layout.SkillRects.All(r => Inside(r) && r.center.x > Screen.width * .50f && r.yMin > Screen.height * .65f),
                size.x + " draws all four real Q/R/T/G skill cards and their state inside the lower-right HUD.");
            Check(new[] { "Q", "R", "T", "G" }.All(key => layout.SkillLabels.Count(label => label.StartsWith(key + " ", StringComparison.Ordinal)) == 1) &&
                layout.SkillRects.All(r => !r.Overlaps(layout.BottomHintRect)),
                size.x + " shows each skill binding once without covering the bottom control hint.");
            for (int i = 0; i < layout.SkillRects.Count; i++)
                for (int j = i + 1; j < layout.SkillRects.Count; j++)
                    Check(!layout.SkillRects[i].Overlaps(layout.SkillRects[j]), size.x + " skill cards " + (i + 1) + " and " + (j + 1) + " remain separate click/read regions.");
            Check(layout.SkillLabels.Any(label => label.Contains(Room06HUD.ControlBinding("burst"))) &&
                Room06HUD.ControlBinding("attack") == "J" && Room06HUD.ControlBinding("deflect") == "F" &&
                Room06HUD.ControlBinding("mist") == "Q" && Room06HUD.ControlBinding("journal") == "I",
                size.x + " presents this chapter's accepted action bindings instead of replacing them with the upstream chapter controls.");
        }
        Room06QualityDriver.SetResolution(1600, 900); Room06Localization.SetLanguage(true); yield return null;
        yield return SkillResourceFixture();
    }

    int SkillIndex(string key) => Enumerable.Range(0, hud.Layout.SkillLabels.Count)
        .Single(i => hud.Layout.SkillLabels[i].StartsWith(key + " ", StringComparison.Ordinal));

    IEnumerator DrawnSkillFrame()
    {
        yield return null; yield return new WaitForEndOfFrame();
    }

    IEnumerator SkillResourceFixture()
    {
        Record("ISOLATED SKILL-CARD FIXTURE: change only test-save resources, then exercise the actual Q/T/G action entries and observe rendered card updates.");
        string original = StateJson;
        bool fallen = story.TemporaryFallen;
        story.TemporaryFallen = false;
        story.State.hp = 20; story.State.bp = 0; story.State.potions = 0; story.State.mistUnlocked = false;
        motion.ResetForRetry();
        yield return DrawnSkillFrame();
        int q = SkillIndex("Q"), r = SkillIndex("R"), t = SkillIndex("T"), g = SkillIndex("G");
        string lockedMist = hud.Layout.SkillStatuses[q];
        Check(!hud.Layout.SkillAvailable[q] && !hud.Layout.SkillAvailable[r] && !hud.Layout.SkillAvailable[t] && !hud.Layout.SkillAvailable[g] &&
            hud.Layout.SkillStatuses.All(status => !string.IsNullOrWhiteSpace(status)),
            "Unlearned blood mist and empty BP/potion reserves produce explicit unavailable card states.");
        Check(!combat.TryHeal(false) && story.State.potions == 0,
            "The empty tincture card agrees with the real healing action rejecting an empty inventory.");
        story.State.mistUnlocked = story.State.bloodB = true;
        yield return DrawnSkillFrame();
        Check(!hud.Layout.SkillAvailable[q] && hud.Layout.SkillStatuses[q] != lockedMist,
            "Learning Q changes its locked explanation to the current insufficient-blood state.");
        story.State.bp = story.BloodMistCost;
        yield return DrawnSkillFrame();
        Check(hud.Layout.SkillAvailable[q], "Supplying exactly the real blood-mist cost enables its rendered Q card.");
        Check(motion.TryBloodMist(Vector3.right), "The enabled Q card corresponds to a real accepted blood-mist cast.");
        yield return DrawnSkillFrame();
        Check(story.State.bp == 0 && !hud.Layout.SkillAvailable[q],
            "The actual mist cast consumes its blood cost and immediately makes the Q card unavailable.");
        story.State.potions = 2;
        yield return DrawnSkillFrame();
        string twoPotions = hud.Layout.SkillLabels[t];
        Check(hud.Layout.SkillAvailable[t] && twoPotions.Contains("×2"),
            "The T card reports the actual two-item inventory and becomes usable while the hunter is injured.");
        int hp = story.State.hp;
        Check(combat.TryHeal(false), "The real T action begins drinking the available tincture.");
        yield return Await(() => !combat.ChannelActive && story.State.potions == 1, 3,
            "Completing the actual tincture channel consumes exactly one stored item.");
        yield return DrawnSkillFrame();
        Check(story.State.hp > hp && hud.Layout.SkillLabels[t].Contains("×1") && hud.Layout.SkillLabels[t] != twoPotions,
            "The completed drink heals the hunter and refreshes the rendered inventory from two to one.");
        story.TemporaryFallen = true; story.State.bp = 9;
        yield return DrawnSkillFrame();
        Check(!hud.Layout.SkillAvailable[t] && hud.Layout.SkillAvailable[g] && !combat.TryHeal(false),
            "Fallen state blocks the tincture card/action while leaving blood regeneration available at its actual nine-BP cost.");
        story.TemporaryFallen = false;
        yield return DrawnSkillFrame();
        hp = story.State.hp;
        Check(combat.TryHeal(true), "The real G action accepts nine BP and begins blood regeneration.");
        yield return Await(() => !combat.ChannelActive && story.State.hp > hp, 4,
            "The actual blood-regeneration channel finishes and heals the hunter.");
        yield return DrawnSkillFrame();
        Check(story.State.bp == 0 && hud.Layout.SkillCooldowns[g] > 0 && !hud.Layout.SkillAvailable[g],
            "Regeneration spends exactly nine BP and its card shows the resulting real cooldown.");
        story.State.bp = story.MaxBP;
        yield return DrawnSkillFrame();
        Check(!hud.Layout.SkillAvailable[g] && hud.Layout.SkillCooldowns[g] > 0,
            "Refilling BP does not falsely mark regeneration ready before its gameplay cooldown expires.");
        yield return Await(() => hud.Layout.SkillCooldowns[g] <= .01f && hud.Layout.SkillAvailable[g], 7,
            "The G card returns to ready when the actual cooldown expires with enough blood and missing health.");
        yield return Picture("02b-four-skill-resource-states-cn", true);
        JsonUtility.FromJsonOverwrite(original, story.State); story.TemporaryFallen = fallen;
        combat.Fighter.health = story.State.hp; motion.ResetForRetry(); story.Save();
        yield return DrawnSkillFrame();
        Check(StateJson == original, "Skill-card resource fixtures restore the original isolated story state before narrative checks.");
    }

    IEnumerator ChoiceAndPageFixture()
    {
        yield return OpenStation("altar");
        string before = StateJson;
        float yaw = rig.yaw, pitch = rig.pitch, zoom = rig.distance, duelZoom = rig.duelDistance;
        var lockField = typeof(Room06Camera).GetField("lockEnabled", BindingFlags.Instance | BindingFlags.NonPublic);
        bool lockState = (bool)lockField.GetValue(rig);
        cine.SkipMotion(); yield return null; yield return null;
        Check(StateJson == before && story.State.altar == 0 && story.Choices.Length == 3,
            "Fast-forwarding a vow shot neither selects a vow nor removes any of the three choices.");
        yield return Picture("03-altar-choice-cn");
        Room06Localization.SetLanguage(false); yield return null; yield return new WaitForEndOfFrame();
        CheckChoices("altar English"); Check(StateJson == before, "Changing dialogue language preserves the current choice transaction.");
        yield return Picture("04-altar-choice-en-1366", false, 1366, 768);
        chapter.HandleEscape(); yield return FreeCamera();
        Check(story.State.altar == 0 && Mathf.Abs(rig.yaw - yaw) < .01f && Mathf.Abs(rig.pitch - pitch) < .01f &&
            Mathf.Abs(rig.distance - zoom) < .01f && Mathf.Abs(rig.duelDistance - duelZoom) < .01f && (bool)lockField.GetValue(rig) == lockState,
            "Escape leaves the vow undecided and restores the original yaw, pitch, exploration/combat zoom and target-lock preference.");
        yield return OpenStation("altar"); chapter.Choose(0); yield return FreeCamera();
        Check(story.State.altar == 1, "Selecting the actual first choice still commits the original silver vow exactly once.");
        before = StateJson; yield return OpenStation("altar"); chapter.Choose(0); yield return FreeCamera();
        Check(StateJson == before, "Revisiting the spent altar does not duplicate its persistent reward.");

        yield return OpenStation("record");
        string first = story.Text; int revision = story.PresentationRevision;
        chapter.Choose(0); yield return null; yield return new WaitForEndOfFrame();
        Check(cine.Active && !cine.IsReturning && rig.CinematicActive && story.PresentationContext == "record" && story.PresentationPage == 1 &&
            story.PresentationRevision > revision && story.Text != first && !story.State.recordRead,
            "Turning the first page updates the same cinematic without a close-to-follow flash or premature completion.");
        CheckChoices("record page two");
        chapter.Choose(0); yield return null; yield return new WaitForEndOfFrame();
        Check(story.PresentationPage == 2 && story.State.recordRead && story.Choices.Length == 1 && cine.PageRevision == story.PresentationRevision,
            "The final original page synchronizes its shot/caption revision and retains the original record-read commit timing.");
        CheckChoices("record page three");
        yield return Picture("05-confession-third-page-cn", true);
        before = StateJson; revision = story.PresentationRevision;
        cine.SkipMotion(); cine.SkipMotion(); yield return null;
        Check(StateJson == before && revision == story.PresentationRevision && story.IsModal,
            "Repeated fast skips settle the shot without auto-closing or rewriting the final confession.");
        yield return FreeCamera();
        foreach (string station in new[] { "archive", "vestry", "training", "checkpoint", "bell" })
        {
            yield return OpenStation(station);
            yield return Picture("06-station-" + station, true);
            chapter.HandleEscape(); yield return FreeCamera();
        }
    }

    IEnumerator ObstructionFixture()
    {
        yield return OpenStation("font"); cine.SkipMotion(); yield return new WaitForSecondsRealtime(.2f);
        Vector3 focus = cine.FocusPoint, original = view.transform.position;
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube); wall.name = "QA temporary cinematic obstruction"; wall.layer = 8;
        wall.transform.position = Vector3.Lerp(focus, original, .62f);
        wall.transform.rotation = Quaternion.LookRotation(original - focus);
        wall.transform.localScale = new Vector3(2.8f, 3.4f, .35f); Physics.SyncTransforms();
        yield return new WaitForSecondsRealtime(.8f);
        var collider = wall.GetComponent<Collider>(); Vector3 eye = view.transform.position, ray = eye - cine.FocusPoint;
        bool blocked = Physics.SphereCastAll(cine.FocusPoint, .12f, ray.normalized, ray.magnitude, 1 << 8, QueryTriggerInteraction.Ignore)
            .Any(hit => hit.collider == collider && hit.distance < ray.magnitude - .03f);
        Check(!blocked && Vector3.Distance(eye, collider.ClosestPoint(eye)) >= .11f && Vector3.Distance(original, eye) > .15f,
            "A real inserted wall makes the cinematic camera find clearance instead of clipping or leaving its subject hidden.");
        yield return Picture("07-cinematic-obstruction-clearance");
        Destroy(wall); yield return null; yield return FreeCamera();
    }

    IEnumerator MenuFixture()
    {
        yield return OpenStation("font");
        string before = StateJson;
        chapter.OpenMap(); yield return null; yield return new WaitForEndOfFrame();
        Check(chapter.MapOpen && Time.timeScale == 0 && !cine.Active && !rig.CinematicActive && hud.Layout.Mode == "map",
            "Opening the real map releases the story camera while preserving gameplay pause.");
        Check(Inside(hud.Layout.MapLegendRect) && Inside(hud.Layout.MapObjectiveRect) &&
            !hud.Layout.MapLegendRect.Overlaps(hud.Layout.MapObjectiveRect),
            "The codex map legend and wrapped objective occupy separate visible reading regions.");
        yield return Picture("08-map-cn-1366", true, 1366, 768);
        Check(!hud.Layout.MapLegendRect.Overlaps(hud.Layout.MapObjectiveRect),
            "Resizing the open codex to 1366 pixels preserves the map legend/objective separation.");
        CheckLanguageControls("Chinese map at 1366 pixels");
        chapter.HandleEscape(); yield return FreeCamera();
        Check(StateJson == before, "Map/escape transitions preserve an unchosen purification transaction.");
        chapter.OpenJournal(); yield return null; yield return new WaitForEndOfFrame();
        Check(!cine.Active && !rig.CinematicActive && hud.Layout.Mode == "journal", "The field journal uses its codex layout without claiming a story camera.");
        CheckChoices("journal"); yield return Picture("09-journal-cn-1280", true, 1280, 720);
        CheckLanguageControls("Chinese journal at 1280 pixels");
        yield return FreeCamera(); chapter.OpenLoadout(); yield return null; yield return new WaitForEndOfFrame();
        Check(!cine.Active && hud.Layout.Mode == "loadout", "The real skill guide uses the matching codex layout without a cinematic.");
        CheckChoices("loadout"); yield return Picture("10-skills-en-1366", false, 1366, 768);
        CheckLanguageControls("English skill guide at 1366 pixels");
        yield return FreeCamera();
        chapter.Pause(); yield return null; yield return new WaitForEndOfFrame();
        Check(chapter.Paused && Time.timeScale == 0 && hud.Layout.Mode == "pause" && !cine.Active && !rig.CinematicActive,
            "The shared real pause entry suspends play and displays settings without a story-camera owner.");
        Check(hud.Layout.ChoiceRects.All(Inside) && Inside(hud.Layout.LanguageChinese) && Inside(hud.Layout.LanguageEnglish),
            "Pause actions and both language buttons remain inside the visible screen.");
        CheckLanguageControls("English pause menu at 1366 pixels");
        yield return Picture("11-pause-cn", true);
        CheckLanguageControls("Chinese pause menu at 1600 pixels");
        chapter.HandleEscape(); yield return FreeCamera();
    }

    IEnumerator LanguageRoundTripFixture()
    {
        yield return FreeCamera();
        string before = StateJson;
        Room06Localization.SetLanguage(true);
        string chineseControls = Room06HUD.ControlsText(true);
        Check(chineseControls.Contains("跳跃") && chineseControls.Contains("\n"),
            "The regression first builds the actual Chinese multi-line control guide and its registered translations.");
        Room06Localization.SetLanguage(false);
        string[] untouchedEnglish = {
            "First line.\nSecond line.\n\nThird line.",
            "North passage\r\nQuiet chamber\r\n\r\nA final note\n"
        };
        foreach (string sample in untouchedEnglish)
            Check(Room06Localization.Text(sample) == sample,
                "Switching from the Chinese control guide preserves arbitrary English line breaks and paragraphs exactly.");

        chapter.OpenMap(); yield return null; yield return new WaitForEndOfFrame();
        Check(chapter.MapOpen && hud.Layout.Mode == "map" && hud.Layout.DisplayBody.Contains("South forecourt") &&
            hud.Layout.DisplayBody.Count(c => c == '\n') >= 6 && !hud.Layout.DisplayBody.Contains("in air"),
            "The actual English map retains its multi-line route descriptions without inserting an air-attack suffix at newlines.");
        yield return Picture("08b-map-en-after-chinese-controls", false, 1366, 768);
        CheckLanguageControls("English map after reading Chinese controls");
        chapter.HandleEscape(); yield return FreeCamera();

        chapter.Pause(); yield return null; yield return new WaitForEndOfFrame();
        string expectedControls = Room06HUD.ControlsText(true);
        Check(chapter.Paused && hud.Layout.Mode == "pause" && hud.Layout.DisplayBody == expectedControls &&
            hud.Layout.DisplayBody.Split(new[] { "in air" }, StringSplitOptions.None).Length - 1 == 1,
            "The actual English pause body preserves the control guide exactly and mentions the intended air attack only once.");
        yield return Picture("11b-pause-en-after-chinese-controls", false, 1366, 768);
        chapter.HandleEscape(); yield return FreeCamera();
        Check(StateJson == before, "The Chinese-to-English guide, map and pause round trip leaves chapter progress unchanged.");
    }

    IEnumerator RepeatAndRemoteFixture()
    {
        for (int i = 0; i < 3; i++)
        {
            yield return OpenStation("record");
            chapter.Choose(0); chapter.Choose(0);
            yield return null; yield return new WaitForEndOfFrame();
            Check(cine.Active && !cine.IsReturning && story.PresentationPage == 2 && cine.PageRevision == story.PresentationRevision,
                "Rapid repeat visit " + (i + 1) + " presents the final chosen page without a stale intermediate camera owner.");
            chapter.HandleEscape(); yield return FreeCamera();
        }
        Check(SceneCameras == cameraCount && SceneListeners == listenerCount,
            "Repeated dialogue and codex visits leak neither scene cameras nor audio listeners.");
        Check(!FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(light => light.name == "Room06 narrative bounce") &&
            chapter.Hunter.GetComponentInChildren<Animator>().updateMode == AnimatorUpdateMode.Normal,
            "Closing repeated cinematic visits removes their temporary fill light and restores the hunter's normal animator clock.");
        Warp(new Vector3(0, 0, -40)); rig.SnapToTarget(); Vector3 eye = view.transform.position;
        chapter.OpenJournal(); yield return null; chapter.Choose(0);
        yield return new WaitForSecondsRealtime(.7f);
        Check(story.IsModal && story.PresentationContext == "record" && !cine.Active && !rig.CinematicActive &&
            Vector3.Distance(view.transform.position, chapter.Hunter.position) < 12 && Vector3.Distance(eye, view.transform.position) < 1.5f,
            "Reading the confession through the distant journal shows its page without flying the camera across the map.");
        yield return new WaitForEndOfFrame(); CheckChoices("remote confession"); yield return FreeCamera();
    }

    IEnumerator CombatAndReloadFixture()
    {
        Record("ISOLATED COMBAT/RELOAD SETUP: create a real forecourt encounter solely to check presentation ownership and death cleanup.");
        story.State.clearedEncounters = 14; story.State.combatCleared = true;
        story.State.hp = story.MaxHP; combat.Fighter.health = story.MaxHP;
        Warp(new Vector3(0, 0, -34));
        yield return Await(() => story.State.combatInProgress && combat.EnemiesRemaining > 0, 4, "The physical threshold starts a real encounter for camera-ownership checks.");
        foreach (var foe in combat.Enemies) if (foe) foe.ChapterStunUntil = Time.time + 20;
        string title = story.Title; story.Interact("altar");
        yield return null; yield return new WaitForEndOfFrame();
        Check(!story.IsModal && !cine.Active && !rig.CinematicActive && story.Title == title,
            "Story inspection cannot take the camera or display dialogue during a live combat transaction.");
        Check(Inside(hud.Layout.BossPanel) && hud.Layout.Mode == "gameplay", "The unified combat HUD presents the live enemy bar inside the viewport.");
        yield return Picture("12-combat-unified-cn", true);
        int r = SkillIndex("R"); story.State.bp = 0;
        yield return DrawnSkillFrame();
        Check(!hud.Layout.SkillAvailable[r] && !motion.TryBloodBurst(),
            "The combat R card and actual blood-burst action both reject an empty blood reserve.");
        story.State.bp = story.MaxBP; motion.ResetForRetry();
        yield return DrawnSkillFrame();
        int bloodBefore = story.State.bp;
        Check(hud.Layout.SkillAvailable[r] && motion.TryBloodBurst(),
            "Restoring enough blood in a real encounter enables the R card and the actual blood-burst cast.");
        yield return DrawnSkillFrame();
        Check(story.State.bp == bloodBefore - story.BloodBurstCost && hud.Layout.SkillCooldowns[r] > 0 && !hud.Layout.SkillAvailable[r],
            "A real blood burst spends the displayed skill cost and updates its card to the real remaining cooldown.");
        motion.TakeDamage(10000, combat.Enemies.First(e => e && e.Alive).transform);
        yield return Await(() => combat.Fighter.Alive && !story.State.combatInProgress, 10, "Real lethal damage restores the hunter at the normal checkpoint.");
        yield return null; yield return null;
        Check(!cine.Active && !cine.IsReturning && !rig.CinematicActive && Time.timeScale == 1,
            "Death and respawn leave no cinematic owner, paused clock or blocked free-look camera.");
        yield return FreeCamera();
        story.State.clearedEncounters = 15; story.Save();
        string state = StateJson;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name); yield return null; yield return null; Bind();
        yield return Await(() => chapter && !cine.Active && !cine.IsReturning && !story.IsModal, 4,
            "Reloading an already-seen chapter does not replay or strand the arrival reveal.");
        Check(StateJson == state && SceneCameras == cameraCount && SceneListeners == listenerCount,
            "A real scene reload preserves saved story progress and leaves one replacement set of camera/listener objects.");
    }
}
#endif
