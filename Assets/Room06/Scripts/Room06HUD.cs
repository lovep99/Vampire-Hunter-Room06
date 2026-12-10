using System;
using System.Collections.Generic;
using UnityEngine;
using S = Room06UiStyle;

// Read-only screen-space snapshot captured from the very rectangles used to draw.
// QA never needs to duplicate layout formulas or infer hitboxes from screenshots.
public sealed class Room06HudLayout
{
    public string Mode { get; }
    public Vector2 ScreenSize { get; }
    public int Revision { get; }
    public string DisplayTitle { get; }
    public string DisplayBody { get; }
    public Rect DialoguePanel { get; }
    public Rect BodyViewport { get; }
    public float BodyContentHeight { get; }
    public float BodyFontSizePixels { get; }
    public bool HasScrollableBody { get; }
    public IReadOnlyList<Rect> ChoiceRects { get; }
    public IReadOnlyList<string> ChoiceLabels { get; }
    public IReadOnlyList<Rect> SkillRects { get; }
    public IReadOnlyList<string> SkillLabels { get; }
    public IReadOnlyList<string> SkillStatuses { get; }
    public IReadOnlyList<bool> SkillAvailable { get; }
    public IReadOnlyList<float> SkillCooldowns { get; }
    public Rect BottomHintRect { get; }
    public Rect MapLegendRect { get; }
    public Rect MapObjectiveRect { get; }
    public Rect JournalButton { get; }
    public Rect Compass { get; }
    public Rect BossPanel { get; }
    public Rect Vitals { get; }
    public Rect Objective { get; }
    public Rect LanguageChinese { get; }
    public Rect LanguageEnglish { get; }
    public Rect CloseButton { get; }
    public Rect CodexPanel { get; }
    public Rect ControlsPanel { get; }
    public Rect LetterboxTop { get; }
    public Rect LetterboxBottom { get; }
    public Rect TitleRect { get; }
    internal Room06HudLayout(Room06HudLayoutDraft d)
    {
        Mode=d.mode;ScreenSize=new Vector2(Screen.width,Screen.height);Revision=d.revision;
        DisplayTitle=d.title;DisplayBody=d.body;DialoguePanel=d.panel;BodyViewport=d.bodyViewport;
        BodyContentHeight=d.bodyHeight;BodyFontSizePixels=d.fontPixels;HasScrollableBody=d.scrollable;
        ChoiceRects=Array.AsReadOnly(d.choices.ToArray());ChoiceLabels=Array.AsReadOnly(d.labels.ToArray());
        SkillRects=Array.AsReadOnly(d.skills.ToArray());SkillLabels=Array.AsReadOnly(d.skillLabels.ToArray());
        SkillStatuses=Array.AsReadOnly(d.skillStatuses.ToArray());SkillAvailable=Array.AsReadOnly(d.skillAvailable.ToArray());
        SkillCooldowns=Array.AsReadOnly(d.skillCooldowns.ToArray());BottomHintRect=d.bottomHint;
        MapLegendRect=d.mapLegend;MapObjectiveRect=d.mapObjective;
        JournalButton=d.journal;Compass=d.compass;BossPanel=d.boss;Vitals=d.vitals;Objective=d.objective;
        LanguageChinese=d.zh;LanguageEnglish=d.en;CloseButton=d.close;CodexPanel=d.codex;ControlsPanel=d.controls;
        LetterboxTop=d.letterTop;LetterboxBottom=d.letterBottom;TitleRect=d.titleRect;
    }
}
internal sealed class Room06HudLayoutDraft
{
    internal string mode="",title="",body="";
    internal int revision;
    internal float bodyHeight,fontPixels;
    internal bool scrollable;
    internal Rect panel,bodyViewport,journal,compass,boss,vitals,objective,zh,en,close,codex,controls,letterTop,letterBottom,titleRect,bottomHint,mapLegend,mapObjective;
    internal readonly List<Rect> choices=new List<Rect>(),skills=new List<Rect>();
    internal readonly List<string> labels=new List<string>(),skillLabels=new List<string>(),skillStatuses=new List<string>();
    internal readonly List<bool> skillAvailable=new List<bool>();
    internal readonly List<float> skillCooldowns=new List<float>();
}

// ChapterHudRenderer / StoryUi / FieldNotesJournal presentation port, upstream 72f8ddbc.
// Room 06 retains its story transactions, native controls, map and encounter data.
public sealed class Room06HUD : MonoBehaviour
{
    public Room06Chapter Chapter;
    public Room06HudLayout Layout { get; private set; }
    Room06UiStyle ui;
    Room06HudLayoutDraft draft;
    Vector2 scroll;
    string lastPage;
    float damageShade,bossHealthTrail,trailDelay;
    int lastBossHealth;
    UnityEngine.Object lastTarget;
    static string L(string en,string zh)=>Room06Localization.Pick(en,zh);
    static string T(string text)=>Room06Localization.Text(text??"");

    // Team integration can adapt this single binding table to FormalCombat.
    // The standalone chapter intentionally keeps its accepted J/K/F/Q/R inputs.
    public static string ControlBinding(string action)
    {
#if ROOM06_FORMAL_PROJECT
        switch(action)
        {
            case "attack":return L("LMB","左键");case "deflect":return L("RMB","右键");
            case "mist":return "C";case "burst":return "Q";case "journal":return "J";
            case "potion":return "1";case "regen":return "2";case "jump":return "X";case "combo":return "R";
            case "lock":return L("MMB","中键");case "camera":return L("Mouse","鼠标");
        }
#endif
        switch(action)
        {
            case "attack":return "J";case "silver":return "K";case "deflect":return "F";
            case "mist":return "Q";case "burst":return "R";case "journal":return "I";
            case "skills":return "L";case "map":return "M";case "controls":return "H";
            case "interact":return "E";case "potion":return "T";case "regen":return "G";
            case "dodge":return L("Space","空格");case "jump":return "Shift";
            case "lock":return "Tab";case "pause":return "Esc";case "move":return "WASD";
            case "camera":return L("RMB drag","右键拖动");case "zoom":return L("Wheel","滚轮");
            default:return action;
        }
    }
    public static string ControlsText(bool detailed)
    {
#if ROOM06_FORMAL_PROJECT
        return detailed ? L(
            "WASD Move · Shift Sprint · Mouse Look · Tab Toggle mouse capture\nLMB Attack · RMB Deflect / Hold Guard · Space Roll · X Leap attack · MMB Target lock\nF Sword · T Torch · R Sword Combo · K Silver Bolt\nQ Blood Burst · C Mist Dash · 1 Tincture · 2 Blood Regeneration\nE Interact / Hold to absorb · J Journal · L Skills · M Map · Esc Pause",
            "WASD 移动 · Shift 疾跑 · 鼠标 转镜头 · Tab 捕获／释放鼠标\n左键 攻击 · 右键 弹反／长按格挡 · 空格 翻滚 · X 跃击 · 中键 锁敌\nF 收拔剑 · T 火把 · R 剑术连招 · K 银弩箭\nQ 血爆 · C 血雾冲刺 · 1 药剂 · 2 血能再生\nE 交互／长按吸收精华 · J 调查日志 · L 技能 · M 地图 · Esc 暂停") : L(
            "WASD Move · E Interact · H Controls · J Notes",
            "WASD 移动 · E 交互 · H 操作 · J 日志");
#else
        if(!detailed)return ControlBinding("move")+L(" Move · "," 移动 · ")+ControlBinding("interact")+L(" Interact · "," 交互 · ")+
            ControlBinding("controls")+L(" Controls · "," 操作 · ")+ControlBinding("journal")+L(" Notes"," 日志");
        return ControlBinding("move")+L(" / click · Move     Click a foe · Approach / lock\n"," / 点击 · 移动    点击敌人 · 接近 / 锁定\n")+
            ControlBinding("attack")+L(" · Melee / chain     "," · 近战 / 连击    ")+ControlBinding("silver")+L(" · Silver blade     "," · 银刃    ")+ControlBinding("deflect")+L(" · Deflect\n"," · 反制\n")+
            ControlBinding("dodge")+L(" · Dodge     "," · 闪避    ")+ControlBinding("jump")+L(" · Jump / "," · 跳跃 / 空中 ")+ControlBinding("attack")+(Room06Localization.Chinese?"\n":" in air\n")+
            ControlBinding("lock")+L(" · Lock     "," · 锁定    ")+ControlBinding("camera")+L(" · Look     "," · 镜头    ")+ControlBinding("zoom")+L(" · Zoom\n"," · 缩放\n")+
            ControlBinding("mist")+L(" · Blood Mist Dash     "," · 血雾冲刺    ")+ControlBinding("burst")+L(" · Blood Burst\n"," · 血爆\n")+
            ControlBinding("interact")+L(" · Examine / continue     Hold E · Absorb essence\n"," · 调查 / 继续    按住 E · 吸收精华\n")+
            ControlBinding("potion")+L(" · Tincture     "," · 药剂    ")+ControlBinding("regen")+L(" · Blood regeneration\n"," · 血能再生\n")+
            ControlBinding("journal")+L(" · Journal     "," · 日志    ")+ControlBinding("skills")+L(" · Skills     "," · 技能    ")+ControlBinding("map")+L(" · Map"," · 地图");
#endif
    }
    void Awake(){ui=new Room06UiStyle();Layout=new Room06HudLayout(new Room06HudLayoutDraft());}
    void Update()
    {
        if(!Chapter||!Chapter.Combat)return;
        damageShade=Mathf.MoveTowards(damageShade,0,2.8f*Time.unscaledDeltaTime);
        var c=Chapter.Combat;
        if(lastTarget!=c.Target||c.EnemyHP>lastBossHealth)bossHealthTrail=c.EnemyHP;
        else if(c.EnemyHP<lastBossHealth)trailDelay=.22f;
        trailDelay-=Time.unscaledDeltaTime;
        if(trailDelay<=0)bossHealthTrail=Mathf.MoveTowards(bossHealthTrail,c.EnemyHP,75*Time.unscaledDeltaTime);
        lastTarget=c.Target;lastBossHealth=c.EnemyHP;
    }
    public void DamageFlash(){damageShade=.6f;}
    public Rect GetChoiceRect(int index)=>Layout!=null&&index>=0&&index<Layout.ChoiceRects.Count?Layout.ChoiceRects[index]:default;
    public bool BlocksPointer()
    {
#if ROOM06_FORMAL_PROJECT
        if(FieldNotesJournal.IsOpen||FieldNotesJournal.IsClosing)return true;
#endif
        if(!Chapter)return false;
        if(Chapter.Overlay||(Chapter.Cinematics&&Chapter.Cinematics.BlocksInput))return true;
        var p=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y);
        return Layout!=null&&(Layout.JournalButton.Contains(p)||(Chapter.ControlsOpen&&Layout.ControlsPanel.Contains(p)));
    }
    static Rect ScreenRect(Rect r)
    {
        Vector3 a=GUI.matrix.MultiplyPoint3x4(new Vector3(r.x,r.y,0)),b=GUI.matrix.MultiplyPoint3x4(new Vector3(r.xMax,r.yMax,0));
        return Rect.MinMaxRect(Mathf.Min(a.x,b.x),Mathf.Min(a.y,b.y),Mathf.Max(a.x,b.x),Mathf.Max(a.y,b.y));
    }
    static float FontPixels(GUIStyle style)=>style.fontSize*GUI.matrix.MultiplyVector(Vector3.up).magnitude;
    static float Scale=>Mathf.Max(.1f,Screen.width/2048f);
    void SetCanvas(float width=2048,float height=0)
    {
        float s=height>0?Mathf.Min(Screen.width/width,Screen.height/height):Screen.width/width;
        GUI.matrix=Matrix4x4.TRS(height>0?new Vector3((Screen.width-width*s)*.5f,(Screen.height-height*s)*.5f,0):Vector3.zero,Quaternion.identity,new Vector3(s,s,1));
    }
    void OnGUI()
    {
#if ROOM06_FORMAL_PROJECT
        if(FieldNotesJournal.IsOpen||FieldNotesJournal.IsClosing)return;
#endif
        if(!Chapter||!Chapter.Hunter||!Chapter.Story||!Chapter.Combat)return;
        var matrix=GUI.matrix;var color=GUI.color;int depth=GUI.depth;
        draft=new Room06HudLayoutDraft{revision=Chapter.Story.PresentationRevision};
        try
        {
            GUI.matrix=Matrix4x4.identity;GUI.color=Color.white;GUI.depth=-20;
            DrawCinemaBackdrop();
            if(Chapter.MapOpen)DrawCodex("map");
            else if(Chapter.Story.IsModal)
            {
                string context=Chapter.Story.PresentationContext;
                if(context=="journal"||context=="loadout")DrawCodex(context);else DrawDialogue(true);
            }
            else if(Chapter.Paused)DrawPause();
            else if(Chapter.Boundary!=null)DrawDialogue(false);
            else if(Chapter.Cinematics&&Chapter.Cinematics.IsReturning)draft.mode="returning";
            else DrawGameplay();
            GUI.matrix=Matrix4x4.identity;
            DrawCinematicTitle();
            if(draft.mode!="gameplay"&&draft.mode!="returning")DrawLanguage();
        }
        finally
        {
            Layout=new Room06HudLayout(draft);
            GUI.matrix=matrix;GUI.color=color;GUI.depth=depth;
        }
    }
    void DrawCinemaBackdrop()
    {
        var cine=Chapter.Cinematics;if(!cine)return;
        if(cine.Fade>0)S.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,Mathf.Clamp01(cine.Fade)));
        float h=Screen.height*.068f*Mathf.Clamp01(cine.Letterbox);
        if(h<=.01f)return;
        draft.letterTop=new Rect(0,0,Screen.width,h);draft.letterBottom=new Rect(0,Screen.height-h,Screen.width,h);
        S.Fill(draft.letterTop,Color.black);S.Fill(draft.letterBottom,Color.black);
    }
    void DrawCinematicTitle()
    {
        var cine=Chapter.Cinematics;if(!cine||!cine.Active)return;
        if(cine.TitleAlpha>.001f&&!string.IsNullOrEmpty(Chapter.Story.Title))
        {
            var c=GUI.color;GUI.color*=new Color(1,1,1,cine.TitleAlpha);
            Rect r=new Rect(Screen.width*.15f,Screen.height*.27f,Screen.width*.7f,Mathf.Max(70,Screen.height*.10f));
            draft.titleRect=r;
            ui.Label(r,T(Chapter.Story.Title),ui.Text(Mathf.RoundToInt(Mathf.Clamp(Screen.height*.073f,34,84)),S.Paper,TextAnchor.MiddleCenter,false,false,true),true);
            GUI.color=c;
        }
        if(!cine.IsReturning&&cine.ShotProgress<.99f)
        {
            var r=new Rect(Screen.width-360,Screen.height-35,340,24);
            ui.Label(r,L("Space · Skip camera motion","空格 · 快进运镜"),ui.Text(14,S.Muted,TextAnchor.MiddleRight));
        }
    }
    void DrawGameplay()
    {
        draft.mode="gameplay";SetCanvas();float vh=Screen.height/Scale;
        var c=Chapter.Combat;var story=Chapter.Story;var state=story.State;
        ui.TopShade();if(damageShade>0)ui.DamageShade(new Rect(0,0,2048,vh),damageShade);
        draft.vitals=ScreenRect(new Rect(50,28,555,62));
        S.Fill(new Rect(59,41,23,4),S.Ivory);S.Fill(new Rect(68.5f,31.5f,4,23),S.Ivory);
        ui.Label(new Rect(97,30,180,28),L("HP ","生命 ")+state.hp+" / "+story.MaxHP,ui.Text(20,S.Ivory));
        Meter(new Rect(234,41,170,5),state.hp,story.MaxHP,new Color(.55f,.12f,.15f),new Color(.19f,.07f,.08f));
        Resource(new Rect(59,63,246,24),L("BLOOD ","血能 ")+state.bp+" / "+story.MaxBP,state.bp/(float)story.MaxBP,new Color(.46f,.12f,.17f));
        int corruption=Mathf.Min(100,state.committedC+story.PendingC);
        Resource(new Rect(329,63,246,24),L("CORRUPTION ","腐化 ")+corruption,corruption/100f,new Color(.48f,.35f,.57f));
        draft.objective=ScreenRect(new Rect(56,104,655,100));
        S.Fill(new Rect(56,104,2,53),S.Gold);
        ui.Label(new Rect(81,107,300,24),L("O B J E C T I V E","当 前 目 标"),ui.Text(15,S.Muted));
        ui.Label(new Rect(81,132,630,72),T(story.Objective),ui.Text(20,S.Ivory),true);
        DrawCompass();
        ui.BookIcon(1823,33);
        ui.Label(new Rect(1866,30,175,30),L("Field Notes [","调查日志 [")+ControlBinding("journal")+"]",ui.Text(20,S.Ivory));
        Rect journal=new Rect(1812,20,218,48);draft.journal=ScreenRect(journal);
        if(GUI.Button(journal,GUIContent.none,GUIStyle.none))Chapter.OpenJournal();
        if(state.combatInProgress&&c.EnemyHP>0)DrawBoss();
        DrawWorldPrompt();
        float cardsLeft=DrawSkillCards(vh);
        Rect hint=new Rect(58,vh-42,Mathf.Max(0,cardsLeft-86),28);draft.bottomHint=ScreenRect(hint);
        ui.Label(hint,ControlsText(false),ui.Text(15,S.Muted,TextAnchor.MiddleLeft,false));
        if(Time.unscaledTime<Chapter.ToastUntil&&!string.IsNullOrEmpty(Chapter.Toast))
            ui.Label(new Rect(324,vh-151,1400,66),T(Chapter.Toast),ui.Text(22,S.Ivory,TextAnchor.MiddleCenter),true);
        if(!string.IsNullOrEmpty(c.ActionLabel))
        {
            Rect r=new Rect(764,vh-208,520,40);ui.Label(r,T(c.ActionLabel),ui.Text(23,S.Ivory,TextAnchor.MiddleCenter),true);
            if(c.ChannelProgress>0)Meter(new Rect(834,r.yMax+4,380,3),c.ChannelProgress,1,S.BrightGold,new Color(.1f,.08f,.05f,.85f));
        }
        if(Chapter.ControlsOpen)DrawControls(vh);
    }
    void Resource(Rect r,string text,float fraction,Color color)
    {
        ui.Label(new Rect(r.x,r.y,138,22),text,ui.Text(15,S.Muted));
        Meter(new Rect(r.x+138,r.y+10,108,4),fraction,1,color,new Color(.12f,.10f,.09f,.85f));
    }
    static void Meter(Rect r,float value,float max,Color fill,Color track,float trail=0)
    {
        S.Fill(r,track);float n=Mathf.Clamp01(value/Mathf.Max(.001f,max)),t=Mathf.Clamp01(trail/Mathf.Max(.001f,max));
        if(t>n)S.Fill(new Rect(r.x,r.y,r.width*t,r.height),S.Gold);
        S.Fill(new Rect(r.x,r.y,r.width*n,r.height),fill);
    }
    void DrawCompass()
    {
        draft.compass=ScreenRect(new Rect(747,27,554,33));
        float heading=Chapter.View?Chapter.View.transform.eulerAngles.y:0;
        S.Fill(new Rect(747,51,554,1),new Color(.57f,.51f,.38f,.65f));
        string[] labels=Room06Localization.Chinese?new[]{"北","东北","东","东南","南","西南","西","西北"}:new[]{"N","NE","E","SE","S","SW","W","NW"};
        for(int i=0;i<32;i++)
        {
            float delta=Mathf.DeltaAngle(heading,i*11.25f);if(Mathf.Abs(delta)>115)continue;
            float x=1026+delta*(424f/180f);bool major=i%4==0;
            S.Fill(new Rect(x,major?44:46,1,major?8:6),new Color(.66f,.60f,.47f,.65f));
            if(major)ui.Label(new Rect(x-25,27,50,24),labels[i/4],ui.Text(16,S.Muted,TextAnchor.UpperCenter));
        }
    }
    void DrawBoss()
    {
        var c=Chapter.Combat;Rect r=new Rect(770,94,508,c.Elite?142:105);draft.boss=ScreenRect(r);
        ui.Label(new Rect(r.x,r.y,r.width,32),T(c.EnemyName),ui.Text(25,S.Ivory,TextAnchor.MiddleCenter),true);
        Meter(new Rect(r.x+10,r.y+38,r.width-20,6),c.EnemyHP,c.EnemyMaxHP,new Color(.55f,.12f,.15f),new Color(.12f,.06f,.06f,.8f),bossHealthTrail);
        ui.Label(new Rect(r.x,r.y+51,r.width,44),T(c.EncounterStatus),ui.Text(17,S.BrightGold,TextAnchor.UpperCenter),true);
        if(c.Elite&&c.Elite.IsAlive)
        {
            Meter(new Rect(r.x+100,r.y+104,r.width-200,4),c.Elite.PostureProgress,1,c.Elite.IsStaggered?S.Ivory:S.BrightGold,new Color(.12f,.1f,.06f,.85f));
            ui.Label(new Rect(r.x,r.y+115,r.width,24),c.Elite.IsStaggered?L("STANCE BROKEN · ATTACK","架势崩溃 · 趁机进攻"):L("STANCE · DEFLECT / PUNISH RECOVERY","破势 · 招架 / 收招反击"),ui.Text(14,S.Gold,TextAnchor.UpperCenter));
        }
        if(c.Motion&&c.Motion.IsLocked&&c.Target&&Chapter.View)
        {
            Vector3 p=Chapter.View.WorldToScreenPoint(c.Target.transform.position+Vector3.up*1.28f);
            if(p.z>0){float x=p.x/Scale,y=(Screen.height-p.y)/Scale;S.Fill(new Rect(x-11,y-.75f,5,1.5f),S.BrightGold);S.Fill(new Rect(x+6,y-.75f,5,1.5f),S.BrightGold);}
        }
    }
    float DrawSkillCards(float vh)
    {
        var c=Chapter.Combat;var story=Chapter.Story;var state=story.State;
        const float width=228,gap=14;int count=4;float mistMax=0;
#if ROOM06_FORMAL_PROJECT
        count=5;mistMax=3;
#endif
        float first=2048-58-count*width-(count-1)*gap,x=first;
        DrawSkill(new Rect(x,vh-86,width,56),ControlBinding("mist")+L(" · BLOOD MIST DASH"," · 血雾冲刺"),c.CooldownB,mistMax,
            state.mistUnlocked&&state.bp>=story.BloodMistCost,
            !state.mistUnlocked?L("UNLEARNED","尚未学会"):BloodCostText(state.bp,story.BloodMistCost));x+=width+gap;
        DrawSkill(new Rect(x,vh-86,width,56),ControlBinding("burst")+L(" · BLOOD BURST"," · 血爆"),c.CooldownA,4.5f,
            c.CameraEncounterActive&&state.bp>=story.BloodBurstCost,
            !c.CameraEncounterActive?L("IN COMBAT","战斗中使用"):BloodCostText(state.bp,story.BloodBurstCost));x+=width+gap;
        bool injured=state.hp<story.MaxHP;
        DrawSkill(new Rect(x,vh-86,width,56),ControlBinding("potion")+L(" · TINCTURE ×"," · 药剂 ×")+state.potions,0,1,
            !story.Fallen&&state.potions>0&&injured,
            story.Fallen?L("FALLEN · UNUSABLE","堕落 · 无法饮用"):state.potions<=0?L("DEPLETED","已用尽"):
            !injured?L("FULL HP","生命已满"):L("READY · +25 HP","就绪 · 恢复 25 生命"));x+=width+gap;
        DrawSkill(new Rect(x,vh-86,width,56),ControlBinding("regen")+L(" · BLOOD REGEN"," · 血能再生"),c.RegenerationCooldown,5,
            injured&&state.bp>=9,!injured?L("FULL HP","生命已满"):BloodCostText(state.bp,9));
#if ROOM06_FORMAL_PROJECT
        x+=width+gap;var fighter=c.Motion?c.Motion.Fighter:null;
        DrawSkill(new Rect(x,vh-86,width,56),ControlBinding("combo")+L(" · SWORD COMBO"," · 剑术连招"),fighter?fighter.SpecialRemaining:0,5,
            fighter&&fighter.stamina>=36f,fighter&&fighter.stamina>=36f?L("READY · 36 STAMINA","就绪 · 36 体力"):L("NEEDS 36 STAMINA","需要 36 体力"));
#endif
        return first;
    }
    static string BloodCostText(int current,int cost)=>(current>=cost?L("READY · ","就绪 · "):L("NEEDS ","需要 "))+cost+L(" BP"," 血能");
    void DrawSkill(Rect r,string label,float cd,float max,bool available,string readyText)
    {
        draft.skills.Add(ScreenRect(r));draft.skillLabels.Add(label);
        bool ready=available&&cd<=.01f;string status=cd>.01f?cd.ToString("0.0")+" s":readyText;
        draft.skillStatuses.Add(status);draft.skillAvailable.Add(ready);draft.skillCooldowns.Add(Mathf.Max(0,cd));
        S.Fill(r,new Color(.012f,.010f,.008f,.86f));
        S.Frame(r,ready?new Color(.66f,.58f,.39f,.85f):new Color(.32f,.29f,.23f,.65f));
        S.Fill(new Rect(r.x+1,r.y+8,3,r.height-16),ready?S.BrightGold:new Color(.36f,.33f,.27f));
        if(cd>.01f&&max>.01f)S.Fill(new Rect(r.x+1,r.yMax-4,(r.width-2)*(1-Mathf.Clamp01(cd/max)),3),S.Gold);
        ui.Label(new Rect(r.x+14,r.y+7,r.width-20,22),label,ui.Text(15,ready?S.Ivory:new Color(.62f,.60f,.55f)));
        ui.Label(new Rect(r.x+14,r.y+30,r.width-20,20),status,ui.Text(14,ready?S.BrightGold:S.Muted));
    }
    void DrawControls(float vh)
    {
        Rect r=new Rect(48,vh-405,800,315);draft.controls=ScreenRect(r);ui.Panel(r);
        ui.Label(new Rect(r.x+24,r.y+17,r.width-48,25),L("HUNTER'S FIELD GUIDE","猎人操作手册")+"  ["+ControlBinding("controls")+"]",ui.Text(20,S.StoryGold));
        ui.GoldRule(new Rect(r.x+24,r.y+49,r.width-48,6));
        ui.Label(new Rect(r.x+24,r.y+65,r.width-48,224),ControlsText(true)+L("\nTinctures remaining: ","\n剩余药剂：")+Chapter.Story.State.potions,ui.Text(20,S.Paper));
    }
    void DrawWorldPrompt()
    {
        var c=Chapter.Combat;if(c.Busy||Chapter.ControlsOpen)return;
        bool essence=c.CanAbsorb();if(!essence&&Chapter.Nearby<0)return;
        string label=essence?L("[ Hold E ] Absorb essence","[ 按住 E ] 吸收精华"):"[ "+ControlBinding("interact")+" ]  "+T(Room06Chapter.SiteNames[Chapter.Nearby]);
        Vector2 p=new Vector2(1024,Screen.height/Scale*.65f);
        if(!essence&&Chapter.View)
        {
            Vector3 sp=Chapter.View.WorldToScreenPoint(Chapter.SitePoint(Chapter.Nearby)+Vector3.up*.85f);
            if(sp.z>0)p=new Vector2(sp.x/Scale,(Screen.height-sp.y)/Scale);
        }
        var style=ui.Text(21,S.Paper);float width=Mathf.Clamp(style.CalcSize(new GUIContent(label)).x+30,230,480);
        float height=Mathf.Max(44,style.CalcHeight(new GUIContent(label),width-24)+16);
        Rect r=new Rect(Mathf.Clamp(p.x+35,20,2028-width),Mathf.Clamp(p.y-85,245,Screen.height/Scale-180-height),width,height);
        ui.Panel(r);ui.Label(new Rect(r.x+12,r.y+8,r.width-24,r.height-16),label,style);
        S.Line(new Vector2(r.x-24,r.yMax-4),new Vector2(r.x,r.yMax-4),S.Gold);S.Line(new Vector2(r.x-24,r.yMax-4),new Vector2(r.x-24,r.yMax+32),S.Gold);
    }
    void TrackPage(string mode,string title,string body)
    {
        draft.mode=mode;draft.title=T(title);draft.body=T(body);
        string key=mode+"|"+draft.revision+"|"+Room06Localization.Language+"|"+title+"|"+body;
        if(lastPage!=key){scroll=Vector2.zero;lastPage=key;}
    }
    void DrawBody(Rect r,string text,GUIStyle style)
    {
        float full=Mathf.Ceil(style.CalcHeight(new GUIContent(text),r.width-24))+4;
        draft.bodyViewport=ScreenRect(r);draft.bodyHeight=full*GUI.matrix.MultiplyVector(Vector3.up).magnitude;
        draft.fontPixels=FontPixels(style);draft.scrollable=full>r.height+.5f;
        if(draft.scrollable)
        {
            scroll=GUI.BeginScrollView(r,scroll,new Rect(0,0,r.width-24,full),false,true);
            ui.Label(new Rect(0,0,r.width-24,full),text,style);GUI.EndScrollView();
        }
        else ui.Label(new Rect(r.x,r.y,r.width-24,r.height),text,style);
    }
    string ChoiceLabel(string label,int index,int count,bool narrative)=>
        (narrative?(count==1?"[ "+ControlBinding("interact")+" ]  ":(index+1)+"   "):"")+T(label);
    bool Choice(Rect r,string label,int size,bool primary=false,bool parchment=false)
    {
        draft.choices.Add(ScreenRect(r));draft.labels.Add(label);
        return ui.Choice(r,label,size,primary,parchment);
    }
    void ClosePage(){Chapter.Story.Close();Chapter.Resume();}
    void DrawDialogue(bool narrative)
    {
        var story=Chapter.Story;string title,text;string[] choices;
        if(narrative){title=story.Title;text=story.Text;choices=story.Choices;}
        else
        {
            bool complete=Chapter.Boundary=="throne";
            title=complete?"Broken Faith":Chapter.Boundary=="bell"?"The bell tower":"The ritual hall";
            text=complete?"The sanctum guardian has fallen. You carry Elias's confession and the knowledge of the mist to the throne room. Your chapel progress has been saved.":"This route leads to the adjacent chapter. Your progress in the chapel has been saved.";
            choices=complete?new[]{"Return to the chapel","Replay chapter…"}:new[]{"Return to the chapel"};
        }
        TrackPage(narrative?"dialogue":"boundary",title,text);SetCanvas();float vh=Screen.height/Scale;
        var body=ui.Text(31,S.Paper);var choiceStyle=ui.Text(24,S.Paper);
        float[] heights=new float[choices.Length];string[] labels=new string[choices.Length];float optionsHeight=0;
        for(int i=0;i<choices.Length;i++){labels[i]=ChoiceLabel(choices[i],i,choices.Length,narrative);heights[i]=Mathf.Max(46,choiceStyle.CalcHeight(new GUIContent(labels[i]),506)+18);optionsHeight+=heights[i]+7;}
        float bodyHeight=body.CalcHeight(new GUIContent(draft.body),983)+4;
        float panelHeight=Mathf.Min(vh-180,Mathf.Max(204,Mathf.Max(optionsHeight+38,Mathf.Min(bodyHeight,330)+94)));
        Rect panel=new Rect(170,vh-62-panelHeight,1708,panelHeight);draft.panel=ScreenRect(panel);
        ui.Panel(panel);ui.GoldRule(new Rect(panel.x+34,panel.y,panel.width-68,3));
        float tx=panel.x+36,ox=panel.xMax-610,tw=ox-tx-55;
        ui.Label(new Rect(tx,panel.y+23,tw,28),draft.title,ui.Text(20,S.StoryGold));
        S.Fill(new Rect(tx,panel.y+54,125,1),new Color(.40f,.36f,.27f,.55f));
        DrawBody(new Rect(tx,panel.y+66,tw,panel.height-86),draft.body,body);
        S.Fill(new Rect(ox-25,panel.y+23,1,panel.height-46),new Color(.40f,.36f,.27f,.55f));
        float y=panel.y+19;
        for(int i=0;i<choices.Length;i++)
        {
            Rect r=new Rect(ox,y,550,heights[i]);
            if(Choice(r,labels[i],24,i==0))
            {
                if(narrative)Chapter.Choose(i);else if(i==0)Chapter.Resume();else Chapter.RestartPrompt();
                break;
            }
            y+=heights[i]+7;
        }
        Rect close=new Rect(panel.xMax-43,panel.y+8,30,30);draft.close=ScreenRect(close);
        if(GUI.Button(close,"×",ui.Text(27,S.Paper,TextAnchor.MiddleCenter,false)))ClosePage();
    }
    void OpenCodex(string page)
    {
        Chapter.Story.Close();Chapter.Resume();
        if(page=="map")Chapter.OpenMap();else if(page=="journal")Chapter.OpenJournal();else Chapter.OpenLoadout();
    }
    void DrawCodex(string page)
    {
        var story=Chapter.Story;
        string title=page=="map"?T("Chapter map"):T(story.Title);
        string body=page=="map"?MapDescription():T(story.Text);
        TrackPage(page,title,body);
        GUI.matrix=Matrix4x4.identity;S.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.012f,.009f,.007f,.78f));
        SetCanvas(1600,985);ui.Book();draft.codex=ScreenRect(S.BookOuter);draft.panel=draft.codex;
        Rect left=S.LeftPage,right=S.RightPage;
        ui.Label(new Rect(left.x+42,left.y+34,400,22),L("CODEX · ELIAS VOSS","猎人手札 · Elias Voss"),ui.Text(12,S.InkFaded));
        ui.Label(new Rect(left.xMax-170,left.y+34,128,24),L("Folio VI","卷六"),ui.Text(15,S.InkFaded,TextAnchor.UpperRight));
        S.Fill(new Rect(left.x+42,left.y+60,left.width-84,1.2f),new Color(.35f,.24f,.14f,.55f));
        ui.Label(new Rect(left.x+42,left.y+80,left.width-84,42),L("The Ruined Chapel","残破礼拜堂"),ui.Text(30,S.InkDark));
        Rect map=new Rect(left.x+45,left.y+143,left.width-90,350);
        DrawChapelMap(map);
        Rect mapObjective=new Rect(left.x+42,left.y+542,left.width-84,72);draft.mapObjective=ScreenRect(mapObjective);
        ui.Label(mapObjective,T(story.Objective),ui.Text(19,S.InkSepia));
        string[] pages={"journal","loadout","map"};
        string[] names={L("Field journal","调查日志"),L("Hunter's craft","猎人技艺"),L("Chapel map","礼拜堂地图")};
        for(int i=0;i<3;i++)
        {
            Rect r=new Rect(left.x+42,left.y+631+i*40,left.width-84,33);
            S.Fill(r,page==pages[i]?new Color(.52f,.10f,.09f,.12f):new Color(.35f,.24f,.14f,.06f));
            ui.Label(new Rect(r.x+16,r.y+5,r.width-32,r.height-8),(page==pages[i]?"›  ":"")+names[i],ui.Text(18,page==pages[i]?S.InkCrimson:S.InkDark));
            if(GUI.Button(r,GUIContent.none,GUIStyle.none)){OpenCodex(pages[i]);break;}
        }
        ui.Label(new Rect(right.x+42,right.y+34,right.width-84,22),L("CHAPTER VI · BROKEN FAITH","第六章 · 破碎信仰"),ui.Text(12,S.InkFaded));
        S.Fill(new Rect(right.x+42,right.y+60,right.width-84,1.2f),new Color(.35f,.24f,.14f,.55f));
        ui.Label(new Rect(right.x+42,right.y+82,right.width-84,54),draft.title,ui.Text(30,S.InkDark));
        string[] choices=page=="map"?new[]{"Return to game"}:story.Choices;
        int count=choices.Length;float actionHeight=count*57;
        Rect bodyRect=new Rect(right.x+42,right.y+148,right.width-84,right.height-180-actionHeight);
        DrawBody(bodyRect,draft.body,ui.Text(22,S.InkDark));
        float y=right.yMax-28-actionHeight;
        for(int i=0;i<count;i++)
        {
            Rect r=new Rect(right.x+42,y+i*57,right.width-84,48);
            string label=ChoiceLabel(choices[i],i,count,page!="map");
            if(Choice(r,label,19,i==0,true)){if(page=="map")Chapter.Resume();else Chapter.Choose(i);break;}
        }
        string footer=L("Scroll Wheel · Read Page    ","滚轮 · 上下阅读    ")+ControlBinding("journal")+L(" · Journal    "," · 日志    ")+ControlBinding("skills")+L(" · Skills    "," · 技能    ")+ControlBinding("map")+L(" · Map"," · 地图");
        ui.Label(new Rect(S.BookOuter.x,S.BookOuter.yMax+16,850,26),footer,ui.Text(13,new Color(.78f,.72f,.59f,.9f)));
        Rect close=new Rect(S.BookOuter.xMax-190,S.BookOuter.yMax+12,190,30);draft.close=ScreenRect(close);
        ui.Label(close,L("[ Esc ] Close Tome","[ Esc ] 合上手札"),ui.Text(15,new Color(.84f,.76f,.58f,.95f),TextAnchor.MiddleRight));
        if(GUI.Button(close,GUIContent.none,GUIStyle.none))ClosePage();
    }
    string MapDescription()
    {
        string s=T(Chapter.Story.Objective)+"\n\n";
        string[] names={"South forecourt","West archive","East vestry","Inner sanctum"};
        for(int i=0;i<4;i++)s+=(i+1)+"  "+T(names[i])+"\n"+T(Chapter.Story.IsEncounterCleared(i+1)?"Cleared":"Uncleared")+"\n\n";
        return s+L("The pale marker is your position. The small ochre marks show records, training and supplies. The northern seal changes colour after it opens.","浅色标记为你的位置；小型赭色标记表示记录、训练架和补给。北侧封印开启后会改变颜色。");
    }
    void DrawChapelMap(Rect map)
    {
        float unit=Mathf.Min(map.width/66,map.height/92);
        Vector2 Project(float x,float z)=>new Vector2(map.center.x+x*unit,map.center.y-(z+2)*unit);
        Rect Area(float x,float z,float sx,float sz){var p=Project(x,z);return new Rect(p.x-sx*unit/2,p.y-sz*unit/2,sx*unit,sz*unit);}
        void Zone(float x,float z,float sx,float sz,int id)
        {
            Rect r=Area(x,z,sx,sz);bool done=Chapter.Story.IsEncounterCleared(id);
            S.Fill(r,done?new Color(.25f,.34f,.20f,.16f):new Color(.35f,.24f,.14f,.07f));S.Frame(r,new Color(.32f,.22f,.13f,.5f),1.2f);
            if(z!=0)ui.Label(new Rect(r.center.x-14,r.center.y-13,28,26),id.ToString(),ui.Text(18,done?new Color(.20f,.29f,.16f):S.InkCrimson,TextAnchor.MiddleCenter));
        }
        Zone(0,-31,20,30,1);Zone(0,0,16,32,1);Zone(-20,-2,24,18,2);Zone(20,-2,24,18,3);Zone(0,29,24,26,4);
        S.Fill(Area(0,8,6,.7f),Chapter.Story.State.sealBroken?S.InkGold:S.InkCrimson);
        if(Chapter.World)
        foreach(string id in new[]{"record","training","archive","vestry","checkpoint","cacheWest","cacheSouth"})
        {
            var t=Chapter.World.Target(id);if(!t)continue;var p=Project(t.position.x,t.position.z);S.Fill(new Rect(p.x-2,p.y-2,4,4),S.InkGold);
        }
        var hunter=Project(Chapter.Hunter.position.x,Chapter.Hunter.position.z);
        S.Fill(new Rect(hunter.x-5,hunter.y-5,10,10),S.Paper);S.Frame(new Rect(hunter.x-5,hunter.y-5,10,10),S.InkDark);
        ui.Label(new Rect(map.x,map.y-23,map.width,23),T("North / Throne Room"),ui.Text(15,S.InkSepia,TextAnchor.MiddleCenter));
        Rect legend=new Rect(map.x,map.yMax+10,map.width,25);draft.mapLegend=ScreenRect(legend);
        ui.Label(legend,"◇  "+T("You are here"),ui.Text(16,S.InkSepia,TextAnchor.MiddleCenter));
    }
    void DrawPause()
    {
        TrackPage("pause",L("Paused","游戏暂停"),ControlsText(true));
        GUI.matrix=Matrix4x4.identity;S.Fill(new Rect(0,0,Screen.width,Screen.height),new Color(.016f,.012f,.01f,.73f));
        float scale=Mathf.Min(1.55f,Mathf.Min(Screen.width/640f,Screen.height/800f));
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-440*scale)*.5f,(Screen.height-700*scale)*.5f,0),Quaternion.identity,new Vector3(scale,scale,1));
        Rect panel=new Rect(0,0,440,700);draft.panel=ScreenRect(panel);ui.Panel(panel);
        ui.Label(new Rect(24,27,392,52),draft.title,ui.Text(38,S.StoryGold,TextAnchor.MiddleCenter));ui.GoldRule(new Rect(174,83,92,8));
        string[] labels={"Resume","Chapter map","Field journal",L("Skill guide","技能说明"),"Restart chapter…","Quit to desktop"};
        for(int i=0;i<labels.Length;i++)
        {
            Rect r=new Rect(39,106+i*57,362,48);
            if(Choice(r,T(labels[i]),22,i==0))
            {
                if(i==0)Chapter.Resume();else if(i==1)Chapter.OpenMap();else if(i==2)Chapter.OpenJournal();else if(i==3)Chapter.OpenLoadout();else if(i==4)Chapter.RestartPrompt();else Chapter.Quit();break;
            }
        }
        DrawBody(new Rect(34,466,372,180),draft.body,ui.Text(17,S.Muted));
        ui.Label(new Rect(34,660,372,25),L("Esc · Resume","Esc · 继续游戏"),ui.Text(17,S.Gold,TextAnchor.MiddleCenter));
        draft.close=ScreenRect(new Rect(39,106,362,48));
    }
    void DrawLanguage()
    {
        GUI.matrix=Matrix4x4.identity;float h=Mathf.Clamp(Screen.height*.04f,28,38),w=Mathf.Clamp(Screen.width*.08f,100,146),gap=8;
        Rect zh=new Rect(Screen.width-20-2*w-gap,15,w,h),en=new Rect(Screen.width-20-w,15,w,h);
        draft.zh=zh;draft.en=en;
        if(ui.CompactChoice(zh,"简体中文",16,Room06Localization.Chinese))Room06Localization.SetLanguage(true);
        if(ui.CompactChoice(en,"English",16,!Room06Localization.Chinese))Room06Localization.SetLanguage(false);
    }
    void OnDestroy(){ui?.Dispose();}
}
