using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using VampireCombatTest;
using Room06Duel;

// Persistent chapter encounters surround the native Throne Room player and presentation.
[DefaultExecutionOrder(-25)]
public sealed class Room06Combat : MonoBehaviour
{
    enum ActionState { Free, Drink, Regenerate, Absorb, Dead }
    public Room06CombatSkills skills;
    public GameObject keeperPrefab;
    public ThroneRoomDirector Context { get; private set; }
    public Room06Story Story => story;
    public bool ChannelActive => action != ActionState.Free;
    public Transform CameraTarget => Target ? Target.transform : null;
    public bool CameraEncounterActive => story && story.State.combatInProgress && foes.Any(e => e && e.Alive);
    public float RangedCooldown => Motion ? Motion.RangedCooldown : 0;
    public float ParryCooldown => Motion ? Motion.ParryCooldown : 0;
    public bool CanParry => Motion && Motion.CanParry;
    public int CounterCharges => Motion ? Motion.CounterCharges : 0;
    public event Action<Vector3, Vector3> OnMistCrossing;
    public Func<RaycastHit, bool> InteractClick;
    public Func<bool> PointerBlocked;
    public bool InputBlocked { get; set; }
    public event Action<string, Vector3> Feedback;
    public CombatFighter Fighter { get; private set; }
    public Room06Motion Motion { get; private set; }
    public CombatFighter Target => Motion && Motion.Target && Motion.Target.Alive ? Motion.Target :
        foes.Where(e => e && e.Alive).OrderBy(e => (e.transform.position - hunter.position).sqrMagnitude).FirstOrDefault();
    public IReadOnlyList<CombatFighter> Enemies => foes;
    public int EnemiesRemaining => foes.Count(e => e && e.Alive);
    public int EncounterId => story ? story.State.activeEncounter : 0;
    public int Wave { get; private set; }
    public Room06EliteBrain Elite { get; private set; }
    public bool IsEliteEncounter => EncounterId == 4;
    public bool EncounterGateClosed { get; private set; }
    public string EncounterStatus => Elite && Elite.Fighter.Alive ? Elite.Intent :
        EncounterId == 4 ? (Wave == 1 ? L("Sanctuary sentries · wave 1 / 2", "圣所门卫 · 第 1 / 2 波") :
            L("The Crimson Keeper awakens · wave 2 / 2", "赤血守卫苏醒 · 第 2 / 2 波")) :
        EncounterId > 0 ? story.EncounterTitle : "";
    public bool Busy => action != ActionState.Free || (Motion && Motion.NativeBusy);
    public float Stamina => 100;
    public float RegenerationCooldown => Mathf.Max(0, regenReady - Time.time);
    public bool IsGuarding => Motion && Motion.ParryRaised;
    public bool IsEquipped => true;
    public float ComboCooldown => RangedCooldown;
    public float CooldownA => Motion ? Motion.BurstCooldown : 0;
    public float CooldownB => 0;
    public int EnemyHP => Target ? Mathf.CeilToInt(Target.health) : 0;
    public int EnemyMaxHP => Target ? Mathf.CeilToInt(Target.maxHealth) : 0;
    public string EnemyName => Target ? Target.label : L("Chapel encounter", "教堂遭遇战");
    public bool EnemyWindingUp => Target && Target.State == CombatState.Attack;
    public float ChannelProgress => action == ActionState.Free ? 0 : Mathf.InverseLerp(actionStart, actionEnd, Time.time);
    public float AbsorbHoldProgress => Mathf.Clamp01(essenceHold / .25f);
    public string ActionLabel
    {
        get
        {
            switch (action)
            {
                case ActionState.Drink: return L("Drinking tincture", "饮用药剂");
                case ActionState.Regenerate: return L("Blood regeneration", "血能再生");
                case ActionState.Absorb: return L("Absorbing essence", "吸收精华");
                case ActionState.Dead: return L("Returning to the chapel", "返回教堂");
                default: return "";
            }
        }
    }

    Room06Story story;
    Room06World world;
    CombatArena arena;
    Transform hunter;
    GameObject walkerPrefab, beastPrefab, essence;
    Material bloodBlade;
    ActionState action;
    Vector3 dashStart, dashEnd;
    float regenReady, actionStart, actionEnd, essenceHold;
    float nextWaveAt;
    Vector3 eliteSpawn;
    bool canCrossSeal, ownsSkills;
    readonly List<CombatFighter> foes = new List<CombatFighter>();
    static readonly Color Blood = new Color(1f, .12f, .28f);
    static readonly Color Silver = new Color(.65f, .9f, 1f);
    static readonly Color Gold = new Color(1f, .75f, .33f);
    static string L(string en, string zh) => Room06Localization.Pick(en, zh);

    public void Bind(Transform hunter, Room06Story story, Room06World world,
        GameObject enemyPrefab = null, GameObject beastPrefab = null)
    {
        this.hunter = hunter;
        this.story = story;
        this.world = world;
        walkerPrefab = enemyPrefab;
        this.beastPrefab = beastPrefab;
        if (!skills) { skills = ScriptableObject.CreateInstance<Room06CombatSkills>(); ownsSkills = true; }
        Fighter = hunter.GetComponent<CombatFighter>();
        if (!Fighter) throw new InvalidOperationException("Room06 requires the imported HoodedHunter combat prefab.");
        arena = gameObject.AddComponent<CombatArena>();
        arena.enabled = false;
        arena.automated = true;
        arena.hero = Fighter;
        arena.enemies = Array.Empty<CombatFighter>();
        arena.view = Camera.main;
        Fighter.arena = arena;
        Fighter.enabled = false;
        if (Fighter.motion) Fighter.motion.enabled = false;
        if (Fighter.weapon) Fighter.weapon.enabled = false;
        Fighter.Damaged += ReceiveDamage;
        Fighter.Defeated += PlayerDied;
        Fighter.maxHealth = story.MaxHP;
        Fighter.health = story.State.hp;
        Context = gameObject.AddComponent<ThroneRoomDirector>();
        Context.Combat = this; Context.Story = story;
        Motion = hunter.GetComponent<Room06Motion>();
        if (!Motion) Motion = hunter.gameObject.AddComponent<Room06Motion>();
        Motion.Bind(Fighter, arena, arena.view, this, story);
        Motion.InputBlocked = () => InputBlocked || action != ActionState.Free;
        Motion.PointerBlocked = () => PointerBlocked != null && PointerBlocked();
        Motion.InteractClick = HandleClick;
        var bloodShader = Shader.Find("Universal Render Pipeline/Lit");
        bloodBlade = new Material(bloodShader) { name = "Blood essence", color = Blood };
        bloodBlade.EnableKeyword("_EMISSION"); bloodBlade.SetColor("_EmissionColor", Blood * 1.8f);
        // Upstream line-of-sight and enemy avoidance use its established scenery layer.
        foreach (var collider in world.GetComponentsInChildren<Collider>(true)) collider.gameObject.layer = 8;
        var seal = world.Seal;
        if (seal)
        {
            var obstacle = seal.GetComponent<NavMeshObstacle>();
            if (!obstacle) obstacle = seal.gameObject.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = seal.center;
            obstacle.size = seal.size;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = false;
        }
        world.SetSealOpen(story.State.sealBroken);
        ConfigureObstacle(world.EncounterGate);
        world.SetEncounterGate(false);
        if (story.State.essencePresent && !story.State.essenceConsumed) SpawnEssence(story.State.essencePosition);
    }

    static void ConfigureObstacle(BoxCollider collider)
    {
        if (!collider) return;
        var obstacle = collider.GetComponent<NavMeshObstacle>();
        if (!obstacle) obstacle = collider.gameObject.AddComponent<NavMeshObstacle>();
        obstacle.shape = NavMeshObstacleShape.Box;
        obstacle.center = collider.center;
        obstacle.size = collider.size;
        obstacle.carving = true;
        obstacle.carveOnlyStationary = false;
    }

    bool HandleClick(RaycastHit hit)
    {
        if (essence && hit.collider.gameObject == essence)
        {
            Approach(essence.transform.position);
            story.Notify(L("Approach the essence, then hold E to absorb it.", "靠近精华后，长按 E 吸收。"));
            return true;
        }
        return InteractClick != null && InteractClick(hit);
    }

    public bool Approach(Vector3 point)
    {
        if (!Motion || Busy || InputBlocked) return false;
        bool complete = Motion.Approach(point);
        if (!complete) story.Notify(L("The way is blocked.", "前方道路受阻。"));
        return complete;
    }

    void Update()
    {
        if (!Fighter || !story) return;
        Fighter.maxHealth = story.MaxHP;
        if (action != ActionState.Dead) Fighter.health = story.State.hp;
        foreach (var foe in foes) if (foe) foe.hasControl = !InputBlocked && action != ActionState.Dead && !foe.ChapterAction;
        if (InputBlocked || Time.timeScale == 0) { essenceHold = 0; return; }
        TickEncounter();
        if (action != ActionState.Free)
        { if (Time.time >= actionEnd) FinishAction(); return; }
        UpdateAbsorbHold(Input.GetKey(KeyCode.E), Time.deltaTime);
    }

    Vector3 MouseAim()
    {
        var ray = arena.view.ScreenPointToRay(Input.mousePosition);
        if (Physics.Raycast(ray, out var hit, 200f, 1 << 9, QueryTriggerInteraction.Ignore))
        {
            var foe = hit.collider.GetComponentInParent<CombatFighter>();
            if (foe && !foe.player && foe.Alive) return foe.transform.position;
        }
        var floor = new Plane(Vector3.up, hunter.position);
        return floor.Raycast(ray, out float distance) ? ray.GetPoint(distance) : hunter.position + hunter.forward;
    }

    bool Available => Fighter && Fighter.Alive && action == ActionState.Free && !InputBlocked && Motion && !Motion.NativeBusy;
    public bool TrySkillA(Vector3 point) => Motion && Motion.TryBloodBurst();
    public bool TrySkillB(Vector3 point) => Motion && Motion.TryBloodMist(Flat(point - hunter.position));

    bool StartAction(ActionState next, float duration, string animation)
    {
        if (!Available) return false;
        Motion.SuspendForAltar(); Motion.Stop();
        action = next; actionStart = Time.time; actionEnd = actionStart + duration;
        if (Motion.Presentation) Motion.Presentation.PrepareGuard(duration);
        return true;
    }

    void FinishAction()
    {
        ActionState completed = action;
        action = ActionState.Free;
        switch (completed)
        {
            case ActionState.Drink:
                story.State.potions--;
                Heal(25);
                story.Notify(L("Tincture consumed. The infection weakens its effect.", "已饮用药剂，感染削弱了药效。"));
                break;
            case ActionState.Regenerate:
                regenReady = Time.time + 5f;
                Heal(story.Fallen ? 32 : 26, 9, 3);
                story.Notify(L("Blood regeneration complete.", "血能再生完成。"));
                break;
            case ActionState.Absorb:
                if (CanAbsorb())
                {
                    story.State.essencePresent = false;
                    story.State.essenceConsumed = true;
                    story.State.bp = Mathf.Min(story.MaxBP, story.State.bp + 5);
                    Destroy(essence);
                    Heal(30);
                    story.Notify(L("The essence restored vitality and blood.", "精华恢复了生命与血能。"));
                }
                break;
            case ActionState.Dead:
                ClearEncounter();
                story.Respawn();
                Vector3 spawn = story.CheckpointPosition;
                if (NavMesh.SamplePosition(spawn, out var safe, 2f, NavMesh.AllAreas)) spawn = safe.position;
                Fighter.ReviveExternal(spawn, story.State.hp, story.MaxHP);
                Motion.ResetForRetry();
                Motion.Stop(true);
                regenReady = 0;
                Room06CombatEffect.Ring(hunter.position, 1.2f, Gold);
                break;
        }
        if (Motion.Presentation) Motion.Presentation.CancelAttack();
    }

    void Pay(int bp, int corruption)
    {
        story.State.bp = Mathf.Max(0, story.State.bp - bp);
        if (corruption > 0) story.AddCorruption(corruption);
    }

    public float ScalePlayerDamage(float basic)
    {
        float multiplier = story.State.altar == 2 ? 1.25f : story.State.altar == 1 ?
            (story.State.permanentFallen ? 1.05f : 1.1f) : 1f;
        if (story.Fallen) multiplier *= 1.15f;
        return Mathf.RoundToInt(basic * multiplier);
    }

    bool PlanDash(Vector3 direction)
    {
        dashStart = hunter.position;
        float distance = Motion.bloodDashDistance;
        var origin = dashStart + Vector3.up * .72f;
        foreach (var hit in Physics.SphereCastAll(origin, .3f, direction, distance,
                     Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            var actor = hit.collider.GetComponentInParent<CombatFighter>();
            if (actor || hit.collider == world.Seal) continue;
            distance = Mathf.Min(distance, Mathf.Max(0, hit.distance - .06f));
        }
        if (distance < .3f) return false;
        var requested = dashStart + direction * distance;
        canCrossSeal = FullSealCrossing(dashStart, requested);
        if (!canCrossSeal && NavMesh.Raycast(dashStart, requested, out var edge, NavMesh.AllAreas))
            requested = edge.position - direction * .08f;
        if (!NavMesh.SamplePosition(requested, out var landing, .55f, NavMesh.AllAreas)) return false;
        dashEnd = landing.position;
        if (canCrossSeal && !FullSealCrossing(dashStart, dashEnd)) return false;
        return Vector3.Dot(dashEnd - dashStart, direction) > .25f;
    }

    bool FullSealCrossing(Vector3 from, Vector3 to)
    {
        var seal = world.Seal;
        if (!seal || !seal.enabled || !seal.gameObject.activeInHierarchy || story.State.sealBroken) return false;
        Bounds bounds = seal.bounds;
        bool crosses = (from.z < bounds.min.z && to.z > bounds.max.z + .1f) ||
                       (from.z > bounds.max.z && to.z < bounds.min.z - .1f);
        if (!crosses) return false;
        float x = Mathf.Lerp(from.x, to.x, (bounds.center.z - from.z) / (to.z - from.z));
        return x > bounds.min.x + .3f && x < bounds.max.x - .3f;
    }

    public bool ResolveBloodMist(Vector3 direction)
    {
        if (!Fighter || !Fighter.Alive || !Fighter.body.enabled || InputBlocked || ChannelActive) return false;
        if (!story.State.mistUnlocked) { story.Notify(L("Study the training rack to learn Blood Mist Dash.", "先研习训练架，学会血雾冲刺。")); return false; }
        if (story.State.bp < story.BloodMistCost) { story.Notify(L("Not enough BP for Blood Mist Dash.", "血能不足，无法施放血雾冲刺。")); return false; }
        if (!PlanDash(direction)) { story.Notify(L("No room to dash there.", "前方没有足够的冲刺空间。")); return false; }
        Vector3 start = hunter.position;
        var ignored = new List<Collider>();
        if (world.Seal && world.Seal.enabled) ignored.Add(world.Seal);
        foreach (var foe in foes) if (foe && foe.body && foe.body.enabled) ignored.Add(foe.body);
        foreach (var collider in ignored) Physics.IgnoreCollision(Fighter.body, collider, true);
        try { Fighter.body.Move(dashEnd - start); }
        finally { foreach (var collider in ignored) if (collider) Physics.IgnoreCollision(Fighter.body, collider, false); }
        if (Flat(hunter.position - start).magnitude < .2f) return false;
        Pay(story.BloodMistCost, story.BloodMistCorruption);
        if (canCrossSeal && FullSealCrossing(start, hunter.position) && story.BreakSeal()) world.SetSealOpen(true);
        ThroneRoomDuelBurst.BloodDash(start, hunter.position);
        OnMistCrossing?.Invoke(start, hunter.position);
        foreach (var foe in foes) if (foe && foe.Alive)
        { var target = foe.GetComponent<Room06DuelTarget>(); if (target) target.TryBreakBloodLock(start, hunter.position); }
        Feedback?.Invoke("blood", hunter.position);
        return true;
    }

    public bool VisibleBetween(Vector3 from, Vector3 to) => LineClear(from, to, false);
    public void EmitFeedback(string type, Vector3 position) => Feedback?.Invoke(type, position);
    public void CommitPlayerDamage(int hp, CombatFighter attacker = null)
    {
        if (action == ActionState.Dead) return;
        story.State.hp = Mathf.Clamp(hp, 0, story.MaxHP);
        Fighter.CommitExternalHealth(story.State.hp, attacker);
    }

    static Vector3 Flat(Vector3 vector) => new Vector3(vector.x, 0, vector.z);
    static float SegmentDistance(Vector3 target, Vector3 start, Vector3 end)
    {
        Vector3 step = Flat(end - start);
        float t = Mathf.Clamp01(Vector3.Dot(Flat(target - start), step) / Mathf.Max(.00001f, step.sqrMagnitude));
        return Flat(target - start - step * t).magnitude;
    }
    bool LineClear(Vector3 from, Vector3 to, bool ignoreSeal)
    {
        Vector3 delta = Flat(to - from);
        if (delta.sqrMagnitude < .0001f) return true;
        foreach (var hit in Physics.RaycastAll(from + Vector3.up * .65f, delta.normalized,
                     delta.magnitude, 1 << 8, QueryTriggerInteraction.Ignore))
            if (!(ignoreSeal && hit.collider == world.Seal)) return false;
        return true;
    }

    public bool TryHeal(bool regeneration)
    {
        if (!Available || story.State.hp >= story.MaxHP) return false;
        if (regeneration && (Time.time < regenReady || story.State.bp < 9))
        { story.Notify(L("Blood regeneration requires 9 BP and a ready skill.", "血能再生需要 9 点血能，且技能冷却已结束。")); return false; }
        if (!regeneration && (story.Fallen || story.State.potions < 1))
        { story.Notify(story.Fallen ? L("Fallen blood rejects tinctures.", "堕落之血排斥药剂。") : L("No tinctures remain.", "药剂已用尽。")); return false; }
        float duration = regeneration ? 1.2f : .9f;
        if (!StartAction(regeneration ? ActionState.Regenerate : ActionState.Drink, duration, "Sword Block")) return false;
        Room06CombatEffect.Ring(hunter.position, .7f, regeneration ? Blood : Gold, duration);
        return true;
    }
    void Heal(int amount, int bp = 0, int corruption = 0)
    {
        story.State.hp = Mathf.Min(story.MaxHP, story.State.hp + amount);
        Fighter.health = story.State.hp;
        if (corruption > 0) Pay(bp, corruption);
        else story.Save();
        Room06CombatEffect.Ring(hunter.position, .8f, Gold);
        Feedback?.Invoke("holy", hunter.position);
    }
    void ReceiveDamage(CombatFighter attacker, float amount)
    {
        story.State.hp = Mathf.CeilToInt(Fighter.health);
        action = ActionState.Free;
        Motion.Stop();
        Room06CombatEffect.Ring(hunter.position, .7f, Blood, .22f);
        Feedback?.Invoke("hurt", hunter.position);
    }
    void PlayerDied(CombatFighter victim)
    {
        story.State.hp = 0;
        action = ActionState.Dead;
        actionStart = Time.time;
        actionEnd = Time.time + 1.8f;
        Motion.SuspendForAltar();
        Motion.Stop(true);
        if (Motion.Presentation) Motion.Presentation.PlayChapterDeath();
        Feedback?.Invoke("death", hunter.position);
    }
    void PlayerAttack(AttackDefinition definition)
    {
        Feedback?.Invoke("swing", hunter.position);
    }
    void BladeHit(CombatFighter foe)
    {
        story.State.bp = Mathf.Min(story.MaxBP, story.State.bp + 3);
        Room06CombatEffect.Ring(foe.transform.position, .45f, story.Fallen ? Blood : Gold, .2f);
        Feedback?.Invoke("hit", foe.transform.position);
    }

    public bool BeginTrial()
    {
        return BeginEncounter(4);
    }

    public bool BeginEncounter(int id)
    {
        if (!Fighter || !Fighter.Alive || Busy || InputBlocked || !walkerPrefab || !story.CanStartEncounter(id)) return false;
        if (id == 3 && !beastPrefab) return false;
        if (id == 4 && !keeperPrefab) return false;
        Vector3[] requested;
        switch (id)
        {
            case 1: requested = new[] { new Vector3(-4,0,-31), new Vector3(4,0,-31), new Vector3(0,0,-26) }; break;
            case 2: requested = new[] { new Vector3(-20,0,-5), new Vector3(-24,0,2) }; break;
            case 3: requested = new[] { new Vector3(20,0,-5), new Vector3(24,0,2), new Vector3(25,0,-7) }; break;
            case 4: requested = new[] { new Vector3(-1.4f,0,12), new Vector3(1.4f,0,14.5f), new Vector3(0,0,28.5f) }; break;
            default: return false;
        }
        var positions = new Vector3[requested.Length];
        // Validate every wave before opening the saved encounter transaction.
        for (int i = 0; i < requested.Length; i++)
        {
            if (!NavMesh.SamplePosition(requested[i], out var surface, 1.8f, NavMesh.AllAreas)) return false;
            positions[i] = surface.position;
        }
        if (!story.BeginEncounter(id)) return false;
        ClearEncounter();
        if (essence)
        {
            Destroy(essence);
            story.Notify(L("The previous essence fades as a new fight begins.", "新的战斗开始，先前未吸收的精华已消散。"));
        }
        story.State.essencePresent = false;
        story.State.essenceConsumed = false;
        story.State.essenceExpired = false;
        story.State.essenceEncounter = id;
        Wave = 1;
        int walkers = id == 1 ? 3 : 2;
        float health = id == 1 ? 64 : id == 2 ? 76 : id == 3 ? 70 : 78;
        for (int i = 0; i < walkers; ++i)
        {
            string label = id == 1 ? L("Starved blood thrall", "饥饿血仆") : id == 2 ? L("Archive blood thrall", "档案室血仆") :
                id == 3 ? L("Reliquary blood thrall", "圣器室血仆") : L("Sanctuary sentry", "圣所门卫");
            var foe = SpawnFoe(walkerPrefab, positions[i], label, health);
            foe.OutgoingDamage = damage => Mathf.Round(damage * (id == 1 ? .67f : .8f));
        }
        if (id == 3)
        {
            var beast = SpawnFoe(beastPrefab, positions[2], L("Young blood beast", "幼生血兽"), 95);
            beast.OutgoingDamage = damage => Mathf.Round(damage * .75f);
        }
        if (id == 4) eliteSpawn = positions[2];
        arena.enemies = foes.ToArray();
        Motion.Stop(true);
        story.Save();
        story.Notify(id == 4 ? L("Defeat the two sentries, then enter the northern sanctuary. The keeper bars the way out.",
            "击败两名门卫，再进入北侧圣所。赤血守卫封住了出口。") :
            L("Blood thralls awaken. J attacks, K throws silver, F deflects, Space dodges.",
            "血仆苏醒了。J 近战，K 银刃，F 招架，空格闪避。"));
        return true;
    }

    CombatFighter SpawnFoe(GameObject prefab, Vector3 position, string label, float hp, bool standaloneBoss = false)
    {
        var root = Instantiate(prefab, position, Quaternion.identity);
        var foe = root.GetComponent<CombatFighter>();
        if (!foe) throw new InvalidOperationException("Trial enemy requires the upstream CombatFighter.");
        foe.arena = arena;
        foe.player = false;
        foe.maxHealth = hp;
        foe.health = hp;
        foe.label = label;
        var target = root.GetComponent<Room06DuelTarget>();
        if (!target) target = root.AddComponent<Room06DuelTarget>();
        target.Bind(this, foe);
        Room06EnemyNavigator navigator = null;
        if (!standaloneBoss)
        {
            navigator = root.AddComponent<Room06EnemyNavigator>();
            navigator.Bind(this, foe);
        }
        var presentation = root.GetComponent<ThroneRoomPresentation>();
        if (presentation) { if (navigator) navigator.enabled = false; foe.enabled = false; presentation.BindChapter(Context, true); }
        foe.Defeated += EnemyDefeated;
        foe.AttackStarted += attack =>
        {
            if (!foe.motion || attack.windows == null || attack.windows.Length == 0) return;
            float warning = Mathf.Max(.25f, foe.motion.Duration * attack.windows[0].from);
            Room06CombatEffect.Ring(foe.transform.position, attack.reach,
                attack.unblockable ? new Color(1,.25f,.05f) : Blood, warning);
        };
        foes.Add(foe);
        Room06CombatEffect.Ring(position, 1.4f, Blood, .8f);
        return foe;
    }

    void TickEncounter()
    {
        if (!Fighter.Alive || !story.State.combatInProgress) return;
        if (EncounterId == 4 && Wave == 2 && Elite && Elite.Fighter.Alive && !EncounterGateClosed && hunter.position.z > 18f)
        {
            EncounterGateClosed = true;
            world.SetEncounterGate(true);
            story.Notify(L("The sanctuary seals behind you. Defeat its keeper to open the exit.", "圣所入口已封闭。击败赤血守卫，才能打开出口。"));
        }
        if (nextWaveAt <= 0 || Time.time < nextWaveAt) return;
        nextWaveAt = 0;
        Wave = 2;
        var boss = SpawnFoe(keeperPrefab, eliteSpawn, L("Crimson Keeper · Bell Warden", "赤血守卫 · 执钟者"), 246, true);
        Elite = boss.gameObject.AddComponent<Room06EliteBrain>();
        Elite.Bind(this, boss, boss.GetComponent<Room06EnemyNavigator>(), story.Notify);
        arena.enemies = foes.ToArray();
        story.Notify(L("The Bell Warden rises. Deflect his sweeps; jump the amber shockwave. Punish his recovery to break his stance.",
            "执钟者起身。横扫可招架，橙色地波请跳跃躲避；趁收招反击，打破他的架势。"));
    }
    void EnemyDefeated(CombatFighter fallen)
    {
        Feedback?.Invoke("hit", fallen.transform.position);
        if (!story.State.combatInProgress || foes.Any(e => e && e.Alive)) return;
        if (EncounterId == 4 && Wave == 1)
        {
            nextWaveAt = Time.time + 2.2f;
            story.Notify(L("The sentries fall. A roar echoes from the northern sanctuary...", "门卫倒下了。北侧圣所传来一声咆哮……"));
            return;
        }
        int completed = EncounterId;
        story.State.essenceEncounter = completed;
        story.State.essencePresent = true;
        story.State.essenceConsumed = false;
        story.State.essenceExpired = false;
        story.State.essencePosition = fallen.transform.position;
        SpawnEssence(story.State.essencePosition);
        story.WinCombat();
        EncounterGateClosed = false;
        world.SetEncounterGate(false);
        story.Notify(completed == 4 ? L("The Crimson Keeper is defeated. The northern exit is open. Hold E beside the essence to recover.",
            "赤血守卫已被击败，北侧出口开启。靠近精华长按 E 可恢复状态。") :
            L("The room is cleared: +12 HP, +8 BP. Hold E beside the essence to recover more.",
            "区域已清理：恢复 12 生命、8 血能。靠近精华长按 E 可继续恢复。"));
    }
    void ClearEncounter()
    {
        foreach (var foe in foes) if (foe) Destroy(foe.gameObject);
        foes.Clear();
        Elite = null;
        nextWaveAt = 0;
        Wave = 0;
        EncounterGateClosed = false;
        if (world) world.SetEncounterGate(false);
        if (arena) arena.enemies = Array.Empty<CombatFighter>();
    }
    void SpawnEssence(Vector3 position)
    {
        if (essence) Destroy(essence);
        essence = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        essence.name = "Blood essence";
        essence.transform.position = position + Vector3.up * .5f;
        essence.transform.localScale = new Vector3(.3f, .5f, .3f);
        essence.GetComponent<Collider>().isTrigger = true;
        if (bloodBlade) essence.GetComponent<Renderer>().sharedMaterial = bloodBlade;
        var glow = essence.AddComponent<Light>();
        glow.type = LightType.Point;
        glow.range = 2.5f;
        glow.intensity = 1.5f;
        glow.color = Blood;
    }
    public bool UpdateAbsorbHold(bool held, float deltaTime)
    {
        if (!held || !Available || !CanAbsorb())
        {
            essenceHold = 0;
            return false;
        }
        essenceHold += Mathf.Max(0, deltaTime);
        if (essenceHold < .25f) return false;
        return TryAbsorb();
    }
    public bool TryAbsorb()
    {
        if (!Available || !CanAbsorb()) return false;
        essenceHold = 0;
        return StartAction(ActionState.Absorb, 1.15f, "Sword Block");
    }
    public bool CanAbsorb() => essence && story.State.essencePresent && !story.State.essenceConsumed &&
        Flat(hunter.position - essence.transform.position).magnitude <= 1.8f &&
        LineClear(hunter.position, essence.transform.position, false);
    void OnDestroy()
    {
        ClearEncounter();
        if (essence) Destroy(essence);
        if (ownsSkills) Destroy(skills);
        if (bloodBlade) Destroy(bloodBlade);
    }
}
