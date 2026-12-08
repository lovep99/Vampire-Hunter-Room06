using UnityEngine;

// Presentation adapted from the reference finale/throne-room-20261206
// ThroneRoomDirector.DuelHud / Captions / Dialogue (4393f58d4506e08f).
// The chapter retains its own story, resources, save state and map.
public sealed class Room06HUD : MonoBehaviour
{
    public Room06Chapter Chapter;
    static readonly Color Gold = new Color(.92f, .77f, .52f);
    static readonly Color Ivory = new Color(.96f, .92f, .84f);
    static readonly Color Blood = new Color(.60f, .09f, .15f);
    static readonly Color Steel = new Color(.49f, .66f, .84f);
    static readonly Color Track = new Color(.09f, .08f, .09f, .94f);
    static readonly Color CaptionGold = new Color(.91f, .75f, .50f);
    static readonly Color CaptionInk = new Color(.035f, .022f, .021f, .94f);
    Font serif, chinese;
    Texture2D edgeShade, captionShade;
    GUIStyle duelTitle, duelSubtitle, duelVitals, small;
    GUIStyle captionBody, captionSpeaker, captionButton, captionCue;
    Vector2 scroll;
    string lastPage;
    float damageShade, bossHealthTrail, trailDelay;
    int lastBossHealth;
    Object lastTarget;
    Rect controlsRect;

    void Awake()
    {
        serif = Resources.Load<Font>("Typography/CrimsonText-SemiBold");
        chinese = Resources.Load<Font>("Fonts/NotoSansSC-Regular");
        if (!serif) serif = Font.CreateDynamicFontFromOSFont("Georgia", 36);
        if (!chinese) chinese = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei", "SimHei", "Arial Unicode MS" }, 27);
        CreateShades();
    }
    void Update()
    {
        if (!Chapter || !Chapter.Combat) return;
        damageShade = Mathf.MoveTowards(damageShade, 0, 2.8f * Time.unscaledDeltaTime);
        var combat = Chapter.Combat;
        if (lastTarget != combat.Target || combat.EnemyHP > lastBossHealth)
            bossHealthTrail = combat.EnemyHP;
        else if (combat.EnemyHP < lastBossHealth) trailDelay = .22f;
        trailDelay -= Time.unscaledDeltaTime;
        if (trailDelay <= 0) bossHealthTrail = Mathf.MoveTowards(bossHealthTrail, combat.EnemyHP, 75 * Time.unscaledDeltaTime);
        lastTarget = combat.Target;
        lastBossHealth = combat.EnemyHP;
    }
    public void DamageFlash() { damageShade = .60f; }
    public bool BlocksPointer()
    {
        if (!Chapter) return false;
        if (Chapter.Overlay) return true;
        var pointer = new Vector2(Input.mousePosition.x, Screen.height - Input.mousePosition.y);
        return Chapter.ControlsOpen && controlsRect.Contains(pointer);
    }
    static string L(string en, string zh) => Room06Localization.Pick(en, zh);
    static string T(string value) => Room06Localization.Text(value);
    static float HudScale => Mathf.Max(.1f, Mathf.Min(Screen.width / 1600f, Screen.height / 900f));
    static int CaptionSize(float at900, int minimum) => Mathf.Max(minimum, Mathf.RoundToInt(at900 * HudScale));
    static float CaptionInset => Mathf.Max(13, Screen.height * .025f);
    float CaptionButtonHeight => CaptionSize(38, 31);
    float CaptionButtonWidth => Mathf.Max(235, captionButton.fontSize * 14.5f);

    void PrepareStyles()
    {
        if (duelTitle == null)
        {
            duelTitle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 31, fontStyle = FontStyle.Bold };
            duelSubtitle = new GUIStyle(duelTitle) { fontSize = 15, fontStyle = FontStyle.Normal, wordWrap = true };
            duelVitals = new GUIStyle(duelSubtitle) { alignment = TextAnchor.MiddleLeft };
            small = new GUIStyle(duelVitals) { normal = { textColor = new Color(.78f, .80f, .83f) } };
            captionBody = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, padding = new RectOffset() };
            captionSpeaker = new GUIStyle(captionBody) { wordWrap = false };
            captionCue = new GUIStyle(captionBody) { fontStyle = FontStyle.Bold };
            captionButton = new GUIStyle(captionCue);
            captionButton.normal.textColor = Ivory;
            captionButton.hover.textColor = captionButton.active.textColor = CaptionGold;
        }
        Font native = Room06Localization.Chinese ? chinese : GUI.skin.font;
        duelTitle.font = duelSubtitle.font = duelVitals.font = small.font = native;
        captionBody.font = captionSpeaker.font = Room06Localization.Chinese ? chinese : serif;
        captionCue.font = captionButton.font = native;
        captionBody.fontSize = CaptionSize(36, 27);
        captionSpeaker.fontSize = CaptionSize(25, 21);
        captionCue.fontSize = CaptionSize(23, 19);
        captionButton.fontSize = CaptionSize(19, 16);
    }
    Font FontFor(string value, Font fallback)
    {
        foreach (char ch in value) if (ch >= 0x2e80 && ch <= 0x9fff) return chinese;
        return fallback;
    }
    void ShadowLabel(Rect rect, string text, GUIStyle style, Color color)
    {
        text = T(text);
        Font old = style.font;
        Color previousColor = style.normal.textColor;
        style.font = FontFor(text, old);
        Rect shadow = rect; shadow.y += 2;
        style.normal.textColor = new Color(0, 0, 0, .94f);
        GUI.Label(shadow, text, style);
        style.normal.textColor = color;
        GUI.Label(rect, text, style);
        style.font = old;
        style.normal.textColor = previousColor;
    }
    static void Fill(Rect rect, Color color) => TintTexture(rect, Texture2D.whiteTexture, color);
    static void TintTexture(Rect rect, Texture2D texture, Color tint)
    {
        Color previous = GUI.color; GUI.color = tint;
        GUI.DrawTexture(rect, texture); GUI.color = previous;
    }
    static void DrawCombatMeter(Rect rect, float value, float maximum, Color fill, float trail = 0)
    {
        Fill(rect, Track);
        float length = rect.width * Mathf.Clamp01(value / Mathf.Max(1, maximum));
        float behind = rect.width * Mathf.Clamp01(trail / Mathf.Max(1, maximum));
        if (behind > length) Fill(new Rect(rect.x, rect.y, behind, rect.height), Gold);
        if (length > 0)
        {
            Fill(new Rect(rect.x, rect.y, length, rect.height), fill);
            Fill(new Rect(rect.x, rect.y, length, 1), Color.Lerp(fill, Ivory, .46f));
        }
        Fill(new Rect(rect.x, rect.yMax, rect.width, 1), new Color(Gold.r, Gold.g, Gold.b, .48f));
    }
    void OnGUI()
    {
        if (!Chapter || !Chapter.Hunter || !Chapter.Story || !Chapter.Combat) return;
        PrepareStyles();
        Matrix4x4 matrix = GUI.matrix;
        Color color = GUI.color;
        try
        {
            GUI.matrix = Matrix4x4.identity;
            GUI.color = Color.white;
            if (Chapter.MapOpen) DrawMap();
            else if (Chapter.Overlay) DrawChapterPage();
            else DrawGameplay();
        }
        finally { GUI.matrix = matrix; GUI.color = color; }
    }
    void DrawGameplay()
    {
        var combat = Chapter.Combat;
        var story = Chapter.Story;
        var state = story.State;
        float scale = HudScale, width = Screen.width / scale, height = Screen.height / scale;
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
        if (state.combatInProgress)
            TintTexture(new Rect(0, 0, width, height), edgeShade, new Color(.025f, .012f, .02f, .58f));
        if (damageShade > 0)
            TintTexture(new Rect(0, 0, width, height), edgeShade, new Color(.83f, .06f, .10f, damageShade));
        if (state.combatInProgress && combat.EnemyHP > 0)
        {
            float middle = width * .5f, barWidth = Mathf.Min(630, width - 80);
            var bar = new Rect(middle - barWidth * .5f, 69, barWidth, 12);
            DrawCombatMeter(bar, combat.EnemyHP, combat.EnemyMaxHP, Blood, bossHealthTrail);
            Fill(new Rect(bar.x - 4, 67, 2, 16), Gold);
            Fill(new Rect(bar.xMax + 2, 67, 2, 16), Gold);
            ShadowLabel(new Rect(middle - 230, 24, 460, 38), combat.EnemyName, duelTitle, Ivory);
            ShadowLabel(new Rect(middle - 260, 84, 520, 23), combat.EncounterStatus, duelSubtitle, Gold);
            if (combat.EncounterId == 4)
            {
                if (combat.Elite && combat.Elite.IsAlive)
                {
                    var posture = new Rect(middle - 135, 115, 270, 4);
                    Fill(posture, Track);
                    Fill(new Rect(posture.x, posture.y, posture.width * combat.Elite.PostureProgress, posture.height),
                        combat.Elite.IsStaggered ? Ivory : Gold);
                    ShadowLabel(new Rect(middle - 185, 124, 370, 22), combat.Elite.IsStaggered ?
                        L("STANCE BROKEN · ATTACK", "架势崩溃 · 趁机进攻") : L("STANCE · DEFLECT / PUNISH RECOVERY", "破势 · 招架 / 收招反击"), duelSubtitle, Gold);
                }
                else
                {
                    Fill(new Rect(middle - 11, 111, 8, 3), combat.Wave == 1 ? Gold : Track);
                    Fill(new Rect(middle + 3, 111, 8, 3), combat.Wave == 2 ? Gold : new Color(.56f, .43f, .28f, .55f));
                }
            }
            DrawReticle(scale);
        }
        float y = height - 102;
        ShadowLabel(new Rect(38, y - 27, 275, 24), "HP   " + state.hp + " / " + story.MaxHP, duelVitals, Ivory);
        DrawCombatMeter(new Rect(38, y, 252, 10), state.hp, story.MaxHP, Blood);
        DrawCombatMeter(new Rect(38, y + 16, 252, 6), state.bp, story.MaxBP, Steel);
        string corruption = L("Corruption", "腐化") + " " + Mathf.Min(100, state.committedC + story.PendingC) + "/100";
        ShadowLabel(new Rect(38, y + 25, 325, 25), "BP " + state.bp + "    ·    " + corruption, duelVitals, Ivory);
        if (!state.combatInProgress)
            ShadowLabel(new Rect(width - 330, 28, 305, 70), story.Objective, small, new Color(.78f, .8f, .83f));
        ShadowLabel(new Rect(width - 145, height - 34, 125, 22), L("H  ·  Controls", "H  ·  操作"), small, new Color(.78f, .8f, .83f));
        if (Chapter.ControlsOpen) DrawControls(width, height, scale);
        GUI.matrix = Matrix4x4.identity;
        DrawContextPrompt();
        if (Time.unscaledTime < Chapter.ToastUntil && !string.IsNullOrEmpty(Chapter.Toast))
            DrawCaption(null, Chapter.Toast, state.combatInProgress ? Mathf.Max(CaptionInset, 70 * scale) : CaptionInset);
    }
    void DrawReticle(float scale)
    {
        var combat = Chapter.Combat;
        if (!combat.Motion || !combat.Motion.IsLocked || !combat.Target || !Chapter.View) return;
        Vector3 p = Chapter.View.WorldToScreenPoint(combat.Target.transform.position + Vector3.up * 1.28f);
        if (p.z <= 0) return;
        float x = p.x / scale, y = (Screen.height - p.y) / scale;
        var cue = new Color(1, .89f, .70f, .85f);
        Fill(new Rect(x - 11, y - .75f, 5, 1.5f), cue);
        Fill(new Rect(x + 6, y - .75f, 5, 1.5f), cue);
        Fill(new Rect(x - 1, y - 1, 2, 2), cue);
    }
    void DrawControls(float width, float height, float scale)
    {
        var panel = new Rect(24, height - 316, 560, 174);
        controlsRect = new Rect(panel.x * scale, panel.y * scale, panel.width * scale, panel.height * scale);
        Fill(panel, new Color(.035f, .039f, .047f, .88f));
        string native = L("WASD · Move     J · Melee / Chain     F · Deflect\nK · Silver Bolt     Space · Dodge     Shift · Jump / J in air\nTab · Camera lock     RMB drag · Camera     Wheel · Zoom\nQ / R · Blood skills     E · Interact / Absorb essence",
            "WASD · 移动    J · 近战 / 连击    F · 反制\nK · 银刃    空格 · 闪避    Shift · 跳跃 / 空中 J\nTab · 锁定    右键拖动 · 镜头    滚轮 · 缩放\nQ / R · 血系技能    E · 交互 / 吸收精华");
        string chapter = L("\nI · Journal    L · Skills    M · Map    Esc · Pause\nT · Tincture", "\nI · 日志    L · 技能    M · 地图    Esc · 暂停\nT · 药剂") +
            " ×" + Chapter.Story.State.potions + L("    G · Blood regeneration", "    G · 血能再生");
        ShadowLabel(new Rect(panel.x + 18, panel.y + 10, panel.width - 36, panel.height - 20), native + chapter,
            small, new Color(.78f, .8f, .83f));
    }
    void DrawContextPrompt()
    {
        var combat = Chapter.Combat;
        float top = 116 * HudScale + captionCue.lineHeight * 1.4f;
        if (!string.IsNullOrEmpty(combat.ActionLabel))
        {
            var area = DrawPrompt(combat.ActionLabel, Screen.width * .5f, top, Ivory);
            if (combat.ChannelProgress > 0)
            {
                var bar = new Rect(area.x + 24, area.yMax - 3, area.width - 48, 2);
                Fill(bar, Track); bar.width *= combat.ChannelProgress; Fill(bar, CaptionGold);
            }
        }
        else if (combat.CooldownB > .05f || combat.CooldownA > .05f)
        {
            string cue = "";
            if (combat.CooldownB > .05f)
                cue = "Q  ·  " + T("Blood Mist Dash") + "  " + Mathf.CeilToInt(combat.CooldownB) + "s";
            if (combat.CooldownA > .05f)
                cue += (cue.Length == 0 ? "" : "\n") + "R  ·  " + T("Blood Burst") + "  " + Mathf.CeilToInt(combat.CooldownA) + "s";
            DrawPrompt(cue, Screen.width * .5f, top, Ivory);
        }
        if (combat.Busy || Chapter.ControlsOpen) return;
        bool essence = combat.CanAbsorb();
        if (!essence && Chapter.Nearby < 0) return;
        string text = essence ? L("Hold E  ·  Absorb essence", "按住 E  ·  吸收精华") : "E  ·  " + T(Room06Chapter.SiteNames[Chapter.Nearby]);
        Vector2 position = new Vector2(Screen.width * .5f, Screen.height * .69f);
        if (!essence && Chapter.View)
        {
            var p = Chapter.View.WorldToScreenPoint(Chapter.SitePoint(Chapter.Nearby) + Vector3.up * 1.6f);
            if (p.z > 0) position = new Vector2(Mathf.Clamp(p.x, Screen.width * .2f, Screen.width * .8f),
                Mathf.Clamp(Screen.height - p.y, Screen.height * .3f, Screen.height * .74f));
        }
        DrawPrompt(text, position.x, position.y, Ivory);
    }
    Rect DrawPrompt(string text, float centerX, float centerY, Color color)
    {
        text = T(text);
        float width = Mathf.Min(Screen.width - 20, captionCue.CalcSize(new GUIContent(text)).x + 42);
        float textWidth = width - 24;
        float height = Mathf.Ceil(captionCue.CalcHeight(new GUIContent(text), textWidth)) + 14;
        var rect = new Rect(centerX - width * .5f, centerY - height * .5f, width, height);
        TintTexture(rect, captionShade, CaptionInk);
        ShadowLabel(new Rect(rect.x + 12, rect.y + 7, textWidth, height - 14), text, captionCue, color);
        return rect;
    }
    Rect DrawCaption(string speaker, string text, float bottom, int actionRows = 0, float actionRowHeight = 0, bool scrollable = false)
    {
        speaker = T(speaker); text = T(text);
        float panelWidth = Mathf.Min(Screen.width * .92f, captionBody.fontSize * 33);
        float padding = Mathf.Clamp(panelWidth * .075f, 12, 70), lineWidth = panelWidth - 2 * padding;
        float fullHeight = Mathf.Ceil(captionBody.CalcHeight(new GUIContent(text), lineWidth - (scrollable ? 24 : 0))) + 4;
        float speakerHeight = string.IsNullOrEmpty(speaker) ? 0 : captionSpeaker.lineHeight + 5;
        float rowHeight = actionRowHeight > 0 ? actionRowHeight : CaptionButtonHeight;
        float actionHeight = actionRows == 0 ? 0 : actionRows * rowHeight + (actionRows - 1) * 7 + 13;
        float available = Mathf.Max(80, Screen.height - bottom - 76 - 30 - speakerHeight - actionHeight);
        float lineHeight = scrollable ? Mathf.Min(fullHeight, available) : fullHeight;
        float panelHeight = 30 + speakerHeight + lineHeight + actionHeight;
        var panel = new Rect((Screen.width - panelWidth) * .5f, Screen.height - bottom - panelHeight, panelWidth, panelHeight);
        TintTexture(panel, captionShade, CaptionInk);
        if (speakerHeight > 0)
        {
            var name = new Rect(panel.x + padding, panel.y + 13, lineWidth, speakerHeight);
            float halfName = captionSpeaker.CalcSize(new GUIContent(speaker)).x * .5f;
            float rule = Mathf.Clamp(lineWidth * .065f, 14, 46);
            float left = name.center.x - halfName - 12, right = name.center.x + halfName + 12;
            var softGold = new Color(CaptionGold.r, CaptionGold.g, CaptionGold.b, .57f);
            if (left - rule > name.x)
            {
                Fill(new Rect(left - rule, name.center.y, rule, 1), softGold);
                Fill(new Rect(right, name.center.y, rule, 1), softGold);
            }
            ShadowLabel(name, speaker, captionSpeaker, CaptionGold);
        }
        var body = new Rect(panel.x + padding, panel.y + 15 + speakerHeight, lineWidth, lineHeight);
        if (scrollable && fullHeight > lineHeight + .5f)
        {
            scroll = GUI.BeginScrollView(body, scroll, new Rect(0, 0, lineWidth - 24, fullHeight), false, true);
            ShadowLabel(new Rect(0, 0, lineWidth - 24, fullHeight), text, captionBody, Ivory);
            GUI.EndScrollView();
        }
        else ShadowLabel(body, text, captionBody, Ivory);
        return new Rect(body.x, body.yMax + 13, body.width, Mathf.Max(0, actionHeight - 13));
    }
    bool DrawCaptionButton(Rect rect, string label)
    {
        label = T(label);
        bool hovered = GUI.enabled && rect.Contains(Event.current.mousePosition);
        var border = new Color(CaptionGold.r, CaptionGold.g, CaptionGold.b, hovered ? .85f : .44f);
        Fill(rect, hovered ? new Color(.18f, .12f, .08f, .96f) : new Color(.04f, .027f, .023f, .83f));
        Fill(new Rect(rect.x, rect.y, rect.width, 1), border);
        Fill(new Rect(rect.x, rect.yMax - 1, rect.width, 1), border);
        Font old = captionButton.font; captionButton.font = FontFor(label, old);
        bool result = GUI.Button(rect, label, captionButton); captionButton.font = old;
        return result;
    }
    void DrawChapterPage()
    {
        var story = Chapter.Story;
        bool narrative = story.IsModal;
        string title, text;
        string[] choices;
        if (narrative) { title = story.Title; text = story.Text; choices = story.Choices; }
        else if (Chapter.Boundary != null)
        {
            bool complete = Chapter.Boundary == "throne";
            title = complete ? "Broken Faith" : Chapter.Boundary == "bell" ? "The bell tower" : "The ritual hall";
            text = complete ? "The sanctum guardian has fallen. You carry Elias's confession and the knowledge of the mist to the throne room. Your chapel progress has been saved." : "This route leads to the adjacent chapter. Your progress in the chapel has been saved.";
            choices = complete ? new[] { "Return to the chapel", "Replay chapter…" } : new[] { "Return to the chapel" };
        }
        else
        {
            title = "Hunter's field guide";
            text = L("WASD or click the floor to move. Click a foe to approach and lock on. J attacks, K throws a silver blade and F deflects. Space dodges; Shift jumps.\n\nTab locks a target. Drag right mouse to turn the camera; the wheel zooms. Q uses learned Blood Mist Dash and R releases Blood Burst.\n\nE examines relics and advances a conversation. Hold E to absorb essence. T drinks a tincture and G channels blood regeneration. I opens the journal, L opens the skill guide, and M opens the chapter map.",
                "WASD 或点击地面移动。点击敌人接近并锁定。J 攻击，K 投出银刃，F 反制。空格闪避，Shift 跳跃。\n\nTab 锁定目标，按住右键拖动镜头，滚轮缩放。Q 使用已学会的血雾冲刺，R 释放血爆。\n\nE 调查物件或继续对话，按住 E 吸收精华。T 饮用药剂，G 引导血能再生。I 打开日志，L 打开技能说明，M 打开章节地图。");
            choices = new[] { "Resume", "Chapter map", "Field journal", L("Skill guide", "技能说明"), "Restart chapter…", "Quit to desktop" };
        }
        title = T(title); text = T(text);
        string page = title + text + Room06Localization.Language;
        if (lastPage != page) { scroll = Vector2.zero; lastPage = page; }
        int columns = Screen.width < 565 || choices.Length == 1 ? 1 : 2;
        int rows = Mathf.CeilToInt(choices.Length / (float)columns);
        float panelWidth = Mathf.Min(Screen.width * .92f, captionBody.fontSize * 33);
        float available = panelWidth - 2 * Mathf.Clamp(panelWidth * .075f, 12, 70);
        float buttonWidth = Mathf.Min(CaptionButtonWidth, (available - (columns - 1) * 14) / columns);
        float buttonHeight = CaptionButtonHeight;
        var labels = new string[choices.Length];
        for (int i = 0; i < choices.Length; i++)
        {
            labels[i] = (narrative ? choices.Length == 1 ? "E  ·  " : (i + 1) + "  ·  " : "") + T(choices[i]);
            buttonHeight = Mathf.Max(buttonHeight, captionButton.CalcHeight(new GUIContent(labels[i]), buttonWidth - 12) + 12);
        }
        Rect actions = DrawCaption(title, text, CaptionInset, rows, buttonHeight, true);
        for (int i = 0; i < choices.Length; i++)
        {
            int row = i / columns, column = i % columns;
            int inRow = Mathf.Min(columns, choices.Length - row * columns);
            float rowWidth = inRow * buttonWidth + (inRow - 1) * 14;
            var rect = new Rect(actions.center.x - rowWidth * .5f + column * (buttonWidth + 14), actions.y + row * (buttonHeight + 7), buttonWidth, buttonHeight);
            if (!DrawCaptionButton(rect, labels[i])) continue;
            if (narrative) Chapter.Choose(i);
            else if (Chapter.Boundary != null) { if (i == 0) Chapter.Resume(); else Chapter.RestartPrompt(); }
            else if (i == 0) Chapter.Resume();
            else if (i == 1) Chapter.OpenMap();
            else if (i == 2) Chapter.OpenJournal();
            else if (i == 3) Chapter.OpenLoadout();
            else if (i == 4) Chapter.RestartPrompt();
            else Chapter.Quit();
            break;
        }
        DrawLanguage();
    }
    void DrawLanguage()
    {
        float h = CaptionButtonHeight, w = Mathf.Max(100, 132 * HudScale), right = Screen.width - 20;
        if (DrawCaptionButton(new Rect(right - w * 2 - 8, 15, w, h), "简体中文")) Room06Localization.SetLanguage(true);
        if (DrawCaptionButton(new Rect(right - w, 15, w, h), "English")) Room06Localization.SetLanguage(false);
    }
    void DrawMap()
    {
        float s = HudScale, w = Mathf.Min(Screen.width - 60 * s, 1080 * s), h = Mathf.Min(Screen.height - 110 * s, 740 * s);
        var panel = new Rect((Screen.width - w) * .5f, (Screen.height - h) * .5f, w, h);
        Fill(new Rect(0, 0, Screen.width, Screen.height), new Color(.015f, .019f, .025f, .80f));
        TintTexture(panel, captionShade, CaptionInk);
        ShadowLabel(new Rect(panel.x + 28 * s, panel.y + 10 * s, w - 56 * s, 44 * s), "Chapter map", captionSpeaker, CaptionGold);
        var map = new Rect(panel.x + 30 * s, panel.y + 82 * s, w * .56f, h - 140 * s);
        float unit = Mathf.Min(map.width / 64, map.height / 92);
        Vector2 Project(float x, float z) => new Vector2(map.center.x + x * unit, map.center.y - (z + 2) * unit);
        Rect Area(float x, float z, float sx, float sz) { var p = Project(x, z); return new Rect(p.x - sx * unit / 2, p.y - sz * unit / 2, sx * unit, sz * unit); }
        void Zone(float x, float z, float sx, float sz, int encounter)
        {
            var r = Area(x, z, sx, sz);
            Fill(r, Chapter.Story.IsEncounterCleared(encounter) ? new Color(.16f, .25f, .24f) : new Color(.19f, .18f, .18f));
            Fill(new Rect(r.x, r.y, r.width, 1), Gold * .6f);
            if (z != 0) ShadowLabel(new Rect(r.center.x - 14 * s, r.center.y - 14 * s, 28 * s, 28 * s), encounter.ToString(), captionButton, Gold);
        }
        Zone(0, -31, 20, 30, 1); Zone(0, 0, 16, 32, 1);
        Zone(-20, -2, 24, 18, 2); Zone(20, -2, 24, 18, 3); Zone(0, 29, 24, 26, 4);
        Fill(Area(0, 8, 6, .7f), Chapter.Story.State.sealBroken ? Steel : Blood);
        var player = Project(Chapter.Hunter.position.x, Chapter.Hunter.position.z);
        Fill(new Rect(player.x - 5 * s, player.y - 5 * s, 10 * s, 10 * s), Ivory);
        foreach (var id in new[] { "record", "training", "archive", "vestry", "checkpoint", "cacheWest", "cacheSouth" })
        {
            var target = Chapter.World.Target(id); if (!target) continue;
            var point = Project(target.position.x, target.position.z);
            Fill(new Rect(point.x - 2 * s, point.y - 2 * s, 4 * s, 4 * s), Gold);
        }
        ShadowLabel(new Rect(map.x, map.y - 25 * s, map.width, 25 * s), "North / Throne Room", captionButton, Ivory);
        float tx = panel.x + w * .64f, tw = w * .32f, ty = panel.y + 80 * s;
        var label = new GUIStyle(captionButton) { alignment = TextAnchor.UpperLeft, fontStyle = FontStyle.Normal };
        ShadowLabel(new Rect(tx, ty, tw, 90 * s), Chapter.Story.Objective, label, Ivory); ty += 104 * s;
        string[] names = { "South forecourt", "West archive", "East vestry", "Inner sanctum" };
        for (int i = 0; i < 4; i++)
        {
            bool done = Chapter.Story.IsEncounterCleared(i + 1);
            ShadowLabel(new Rect(tx, ty, tw, 28 * s), (i + 1) + "  " + T(names[i]), label, Ivory);
            ShadowLabel(new Rect(tx, ty + 29 * s, tw, 24 * s), done ? "Cleared" : "Uncleared", label, done ? Steel : Gold);
            ty += 76 * s;
        }
        ShadowLabel(new Rect(map.x, panel.yMax - 46 * s, map.width, 25 * s), "You are here", captionButton, Ivory);
        if (DrawCaptionButton(new Rect(tx, panel.yMax - 58 * s, tw, CaptionButtonHeight), "Return to game")) Chapter.Resume();
        DrawLanguage();
    }
    void CreateShades()
    {
        const int size = 96;
        edgeShade = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[size * size];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = Mathf.Abs(2f * x / (size - 1) - 1), v = Mathf.Abs(2f * y / (size - 1) - 1);
            float distance = Mathf.Sqrt(.62f * u * u + v * v);
            float alpha = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.57f, 1.22f, distance));
            pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255 * alpha));
        }
        edgeShade.SetPixels32(pixels); edgeShade.Apply(false, true);
        const int captionWidth = 96, captionHeight = 24;
        captionShade = new Texture2D(captionWidth, captionHeight, TextureFormat.RGBA32, false) { name = "Caption edge fade", wrapMode = TextureWrapMode.Clamp };
        pixels = new Color32[captionWidth * captionHeight];
        for (int y = 0; y < captionHeight; y++)
        for (int x = 0; x < captionWidth; x++)
        {
            float edgeX = Mathf.Min(x, captionWidth - x - 1f) / 15, edgeY = Mathf.Min(y, captionHeight - y - 1f) / 5;
            pixels[y * captionWidth + x] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, edgeX) * Mathf.SmoothStep(0, 1, edgeY)));
        }
        captionShade.SetPixels32(pixels); captionShade.Apply(false, true);
    }
    void OnDestroy()
    {
        if (edgeShade) Destroy(edgeShade);
        if (captionShade) Destroy(captionShade);
    }
}
