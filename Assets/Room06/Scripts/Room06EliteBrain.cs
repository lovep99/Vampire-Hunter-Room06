using System;
using UnityEngine;
using UnityEngine.AI;
using VampireCombatTest;

// The chapel bell warden owns its movement and attacks; CombatFighter is only
// the chapter's health/target proxy. No throne-room boss behaviours are reused.
[DefaultExecutionOrder(-5)]
public sealed class Room06EliteBrain : MonoBehaviour
{
    public enum AttackKind { None, DoubleSweep, BellSlam, BellRush }
    public enum ActionState { Idle, Windup, Strike, Recovery, Staggered, Dead }
    public const int WardenHealth = 246;
    public const float SweepReach = 2.35f, SlamCoreRadius = 2f;
    public const float WaveMaximumRadius = 6.5f, WaveHalfWidth = .34f;
    public const float RushMaximumDistance = 4.5f, StaggerDuration = 2.4f;
    const float SweepStrikeDuration = .34f, SweepContact = SweepStrikeDuration * .4f;
    const float SlamContact = .14f, WaveDuration = 1.05f, RushSpeed = 8f;

    public CombatFighter Fighter { get; private set; }
    public AttackKind CurrentAttack { get; private set; }
    public ActionState State { get; private set; } = ActionState.Idle;
    public int CurrentHealth => health;
    public int MaximumHealth => WardenHealth;
    public bool IsAlive => health > 0;
    public bool CombatActive => combatActive && IsAlive;
    public bool ParryFocusActive => false;
    public bool IsVulnerable => State == ActionState.Recovery || State == ActionState.Staggered;
    public bool IsStaggered => State == ActionState.Staggered;
    public bool IsAttacking => CombatActive && (State == ActionState.Windup || State == ActionState.Strike);
    public bool Telegraphing => CombatActive && State == ActionState.Windup;
    public float AttackProgress => stateDuration > 0 ? Mathf.Clamp01(stateElapsed / stateDuration) : 0;
    public float RecoveryRemaining => IsVulnerable ? Mathf.Max(0, stateDuration - stateElapsed) : 0;
    public float WarningRemaining => Telegraphing ? Mathf.Max(0, stateDuration - stateElapsed) : 0;
    public float PostureProgress => Mathf.Clamp01(posture / 100f);
    public int SweepStage { get; private set; }
    public Vector3 AttackDirection { get; private set; } = Vector3.back;
    public Vector3 AttackOrigin { get; private set; }
    public Vector3 SlamCenter => AttackOrigin + AttackDirection * 1.1f;
    public Vector3 Velocity { get; private set; }
    public bool WaveActive => CombatActive && State == ActionState.Strike && CurrentAttack == AttackKind.BellSlam &&
        stateElapsed >= SlamContact && stateElapsed <= SlamContact + WaveDuration;
    public float WaveRadius => CurrentAttack == AttackKind.BellSlam && State == ActionState.Strike ?
        Mathf.Clamp01((stateElapsed - SlamContact) / WaveDuration) * WaveMaximumRadius : 0;
    public int NativeAttacks { get; private set; }
    public int ImpactCount { get; private set; }
    public int Deflections { get; private set; }
    public Vector3 LastImpactPoint { get; private set; }
    public string Intent
    {
        get
        {
            if (!IsAlive) return L("The bell falls silent", "钟声止息");
            if (combat && !combat.EncounterGateClosed) return L("Enter the sanctuary to face the bell warden", "进入圣所，迎战执钟者");
            if (IsStaggered) return L("Posture broken — strike now", "架势崩溃——趁机进攻");
            if (State == ActionState.Recovery) return L("Recovering — attack to break his posture", "收招破绽——攻击可积累破势");
            if (IsAttacking)
            {
                if (CurrentAttack == AttackKind.DoubleSweep)
                    return SweepStage == 0 ? L("Bell sweep — deflect or dodge; a return swing follows", "钟槌横扫——可招架或闪避，随后还有回扫") :
                        L("Delayed return sweep — deflect or dodge", "延迟回扫——招架或闪避");
                if (CurrentAttack == AttackKind.BellSlam)
                    return L("Ground wave — jump, dodge or mist through; cannot deflect", "环状地波——跳跃、闪避或血雾穿越；不可招架");
                return L("Bell rush — leave the marked lane; cannot deflect", "钟槌冲撞——离开标记路径；不可招架");
            }
            return health <= WardenHealth * .4f ? L("The wounded warden presses forward", "受创的执钟者加快了攻势") :
                L("Armoured — punish his recovery or deflect to break posture", "重甲守卫——攻击收招破绽或招架可破势");
        }
    }

    Room06Combat combat;
    Room06Motion player;
    CharacterController controller;
    Room06DuelTarget target;
    NavMeshPath path;
    Vector3[] corners;
    int corner, health = WardenHealth, sequence;
    float stateElapsed, stateDuration, posture, lastPostureAt, repathAt;
    float rushTravel, previousWaveRadius, previousPlayerRadius;
    bool combatActive, contactReleased, attackResolved;
    Vector3 spawnPosition;
    Quaternion spawnRotation;
    Action<string> notify;
    GameObject telegraphs;
    LineRenderer warning, wave;
    Material lineMaterial;
    readonly Vector3[] ringPoints = new Vector3[65];
    static readonly Color SweepColor = new Color(.94f, .7f, .23f, .85f);
    static readonly Color HeavyColor = new Color(1f, .31f, .07f, .9f);

    void Awake()
    {
        // NavMeshPath is an engine allocation and cannot be made in a field initializer.
        path = new NavMeshPath();
        controller = GetComponent<CharacterController>();
    }

    public void Bind(Room06Combat owner, CombatFighter actor, Room06EnemyNavigator navigator, Action<string> message)
    {
        combat = owner; player = owner.Motion; Fighter = actor; notify = message;
        if (navigator) navigator.enabled = false;
        actor.enabled = false;
        if (actor.motion) actor.motion.enabled = false;
        controller = GetComponent<CharacterController>();
        spawnPosition = transform.position;
        Vector3 arrival = Flat(player.transform.position - spawnPosition);
        spawnRotation = arrival.sqrMagnitude > .01f ? Quaternion.LookRotation(arrival) : transform.rotation;
        transform.rotation = spawnRotation;
        health = WardenHealth;
        actor.ReviveExternal(spawnPosition, health, WardenHealth);
        actor.IncomingDamageOverride = (attacker, damage, heavy, unblockable) => TakeDamage(damage);
        target = GetComponent<Room06DuelTarget>();
        if (!target) target = gameObject.AddComponent<Room06DuelTarget>();
        target.Bind(owner, actor);
        target.ReceivePlayerHit = damage => TakeDamage(owner.ScalePlayerDamage(damage));
        target.PlayerDeflected = OnPlayerDeflected;
        target.AnticipateMelee = null;
        target.MistCrossed = null;
        CreateTelegraphs();
        BeginCombat();
    }

    public void BeginCombat()
    {
        combatActive = IsAlive;
        CurrentAttack = AttackKind.None;
        SetState(ActionState.Idle, 1.1f);
    }

    void Update()
    {
        Velocity = Vector3.zero;
        if (State == ActionState.Dead && combat && !combat.InputBlocked)
            stateElapsed = Mathf.Min(stateDuration, stateElapsed + Time.deltaTime);
        if (!CombatActive || !combat || !player) { HideTelegraphs(); return; }
        if (!combat.Fighter || !combat.Fighter.Alive)
        {
            CancelAttack(); combatActive = false; CurrentAttack = AttackKind.None;
            SetState(ActionState.Idle, 0);
            return;
        }
        if (combat.InputBlocked || Time.deltaTime <= 0)
        {
            // Pause freezes the exact attack clock; there are no strike coroutines
            // and this component never changes timeScale or fixedDeltaTime.
            HideTelegraphs(); return;
        }
        if (!combat.EncounterGateClosed) { HideTelegraphs(); return; }
        float dt = Time.deltaTime;
        stateElapsed += dt;
        if (!IsStaggered && Time.time > lastPostureAt + 5f) posture = Mathf.Max(0, posture - 7f * dt);
        if (controller && controller.enabled) controller.Move(Vector3.down * (8f * dt));
        switch (State)
        {
            case ActionState.Idle:
                Chase(dt); ChooseAttack(); break;
            case ActionState.Windup:
                FaceLocked();
                if (stateElapsed >= stateDuration) StartStrike();
                break;
            case ActionState.Strike:
                FaceLocked(); AdvanceStrike(dt); break;
            case ActionState.Recovery:
                FaceLocked();
                if (stateElapsed >= stateDuration) FinishRecovery();
                break;
            case ActionState.Staggered:
                if (stateElapsed >= stateDuration) { posture = 0; FinishRecovery(); }
                break;
        }
        DrawTelegraphs();
    }

    void Chase(float dt)
    {
        Vector3 toward = Flat(player.transform.position - transform.position);
        if (toward.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(toward), 560f * dt);
        if (toward.magnitude <= 2.1f && HasLineToPlayer()) return;
        if (Time.time >= repathAt)
        {
            repathAt = Time.time + .2f; corners = null;
            Vector3 destination = InSanctuary(player.transform.position);
            if (NavMesh.SamplePosition(transform.position, out var from, .7f, NavMesh.AllAreas) &&
                NavMesh.SamplePosition(destination, out var to, 1f, NavMesh.AllAreas) &&
                NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path) &&
                path.status != NavMeshPathStatus.PathInvalid)
            { corners = path.corners; corner = 1; }
        }
        while (corners != null && corner < corners.Length && Flat(corners[corner] - transform.position).magnitude < .18f) corner++;
        if (corners == null || corner >= corners.Length) return;
        Vector3 direction = Flat(corners[corner] - transform.position).normalized;
        MoveSafely(direction * (3.15f * dt), dt);
    }

    void ChooseAttack()
    {
        if (stateElapsed < stateDuration || !HasLineToPlayer()) return;
        float distance = Flat(player.transform.position - transform.position).magnitude;
        if (distance > 7f) return;
        AttackKind kind;
        if (distance > 3.3f) kind = sequence % 2 == 0 ? AttackKind.BellRush : AttackKind.BellSlam;
        else kind = sequence % 3 == 0 ? AttackKind.DoubleSweep : sequence % 3 == 1 ? AttackKind.BellSlam : AttackKind.BellRush;
        BeginAttack(kind);
    }

    // QA can invoke this actual gameplay entry through reflection. It keeps
    // the same combat/arena/state guards used by autonomous attack selection.
    bool BeginAttack(AttackKind kind)
    {
        if (kind == AttackKind.None || !CombatActive || !combat || combat.InputBlocked ||
            !combat.EncounterGateClosed || !player || player.health <= 0 ||
            (State != ActionState.Idle && State != ActionState.Recovery)) return false;
        CurrentAttack = kind;
        AttackOrigin = transform.position;
        Vector3 direction = Flat(player.transform.position - AttackOrigin);
        AttackDirection = direction.sqrMagnitude > .001f ? direction.normalized : transform.forward;
        SweepStage = 0; rushTravel = 0;
        attackResolved = contactReleased = false;
        previousWaveRadius = 0;
        previousPlayerRadius = Flat(player.transform.position - SlamCenter).magnitude;
        sequence++; NativeAttacks++;
        FaceLocked();
        SetState(ActionState.Windup, kind == AttackKind.DoubleSweep ? .8f : kind == AttackKind.BellSlam ? 1.1f : .9f);
        return true;
    }

    void StartStrike()
    {
        contactReleased = attackResolved = false;
        SetState(ActionState.Strike, CurrentAttack == AttackKind.DoubleSweep ? SweepStrikeDuration :
            CurrentAttack == AttackKind.BellSlam ? 1.3f : RushMaximumDistance / RushSpeed);
    }

    void AdvanceStrike(float dt)
    {
        if (CurrentAttack == AttackKind.DoubleSweep)
        {
            if (!contactReleased && stateElapsed >= SweepContact)
            {
                contactReleased = true;
                RecordImpact(transform.position + AttackDirection * 1.8f);
                Vector3 offset = Flat(player.transform.position - transform.position);
                if (offset.magnitude <= SweepReach && Vector3.Angle(AttackDirection, offset) <= 105f && HasLineToPlayer())
                {
                    if (player.DeflectMelee(transform)) return;
                    player.TakeDamage(14, transform);
                }
            }
            if (State != ActionState.Strike || stateElapsed < stateDuration) return;
            if (SweepStage == 0) { SweepStage = 1; SetState(ActionState.Windup, .62f); }
            else Recover(1.15f);
        }
        else if (CurrentAttack == AttackKind.BellSlam)
        {
            if (!contactReleased && stateElapsed >= SlamContact)
            {
                contactReleased = true;
                RecordImpact(SlamCenter);
                previousPlayerRadius = Flat(player.transform.position - SlamCenter).magnitude;
                if (previousPlayerRadius <= SlamCoreRadius && HasLineFrom(SlamCenter)) ResolveGroundHit();
            }
            if (contactReleased && !attackResolved && (WaveActive || previousWaveRadius < WaveMaximumRadius))
            {
                float radius = WaveRadius;
                float distance = Flat(player.transform.position - SlamCenter).magnitude;
                float previousOffset = previousPlayerRadius - previousWaveRadius;
                float currentOffset = distance - radius;
                bool crossed = previousOffset * currentOffset <= 0;
                if ((Mathf.Abs(currentOffset) <= WaveHalfWidth || crossed) && distance <= WaveMaximumRadius + WaveHalfWidth && HasLineFrom(SlamCenter))
                    ResolveGroundHit();
                previousPlayerRadius = distance; previousWaveRadius = radius;
            }
            if (stateElapsed >= stateDuration) Recover(1.5f);
        }
        else if (CurrentAttack == AttackKind.BellRush)
        {
            Vector3 before = transform.position;
            float requested = Mathf.Min(RushSpeed * dt, RushMaximumDistance - rushTravel);
            float moved = MoveSafely(AttackDirection * requested, dt);
            rushTravel += moved;
            if (!attackResolved && SegmentDistance(player.transform.position, before, transform.position + AttackDirection * .75f) <= .9f && HasLineToPlayer())
            {
                attackResolved = true; RecordImpact(player.transform.position);
                player.TakeDamage(20, transform);
            }
            if (stateElapsed >= stateDuration || rushTravel >= RushMaximumDistance - .025f || moved < requested * .2f)
                Recover(1.6f);
        }
    }

    void ResolveGroundHit()
    {
        // The core and ring share one contact. A successful jump/dodge consumes
        // it too, so the same slam cannot punish a completed evasive action later.
        attackResolved = true;
        if (!player.IsAirborne && !player.IsInvulnerable) player.TakeDamage(22, transform);
    }

    void OnPlayerDeflected()
    {
        if (!CombatActive || CurrentAttack != AttackKind.DoubleSweep || State != ActionState.Strike) return;
        Deflections++;
        AddPosture(45f);
        if (!IsStaggered) Recover(1.35f);
    }

    public bool TakeDamage(float amount)
    {
        if (!CombatActive || amount <= 0 || !combat || combat.InputBlocked || !combat.Fighter.Alive) return false;
        bool exposed = IsVulnerable;
        int actual = Mathf.Max(1, Mathf.RoundToInt(amount * (exposed ? 1f : .7f)));
        health = Mathf.Max(0, health - actual);
        if (health == 0) EndCombatOnDefeat();
        else if (exposed && !IsStaggered) AddPosture(actual * 1.3f);
        // CommitExternalHealth emits the one chapter-owned defeat event. Do not
        // set Fighter.health to zero first, or the alive-to-dead edge is lost.
        Fighter.CommitExternalHealth(health, combat.Fighter);
        return true;
    }

    void AddPosture(float amount)
    {
        if (IsStaggered || !IsAlive) return;
        lastPostureAt = Time.time;
        posture = Mathf.Min(100, posture + amount);
        if (posture < 100) return;
        CancelAttack();
        SetState(ActionState.Staggered, StaggerDuration);
        notify?.Invoke(L("The bell warden's posture breaks. Attack while he kneels!", "执钟者架势崩溃，趁跪地时进攻！"));
    }

    void Recover(float duration)
    {
        HideTelegraphs(); Velocity = Vector3.zero;
        SetState(ActionState.Recovery, duration);
    }
    void FinishRecovery()
    {
        CurrentAttack = AttackKind.None;
        SetState(ActionState.Idle, health <= WardenHealth * .4f ? .45f : .8f);
        repathAt = 0;
    }
    void SetState(ActionState next, float duration) { State = next; stateElapsed = 0; stateDuration = duration; }
    void CancelAttack()
    {
        contactReleased = attackResolved = true; Velocity = Vector3.zero;
        corners = null; HideTelegraphs();
    }
    public void EndCombatOnDefeat()
    {
        combatActive = false; CancelAttack();
        SetState(ActionState.Dead, 1.3f);
        // Pause remains chapter-owned; this brain never changes either global clock.
    }
    public void ResetForRetry()
    {
        CancelAttack(); health = WardenHealth; posture = 0; sequence = 0;
        NativeAttacks = ImpactCount = Deflections = 0;
        rushTravel = previousWaveRadius = 0; SweepStage = 0; repathAt = 0;
        if (Fighter) Fighter.ReviveExternal(spawnPosition, health, WardenHealth);
        transform.rotation = spawnRotation;
        BeginCombat();
    }

    void FaceLocked() => transform.rotation = Quaternion.LookRotation(AttackDirection, Vector3.up);
    bool HasLineToPlayer() => combat.VisibleBetween(transform.position, player.transform.position);
    bool HasLineFrom(Vector3 origin) => combat.VisibleBetween(origin, player.transform.position);
    float MoveSafely(Vector3 step, float dt)
    {
        if (!controller || !controller.enabled || step.sqrMagnitude < .000001f) return 0;
        Vector3 start = transform.position, desired = InSanctuary(start + step);
        if (!NavMesh.SamplePosition(start, out var from, .5f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(desired, out var to, .45f, NavMesh.AllAreas)) return 0;
        // Sampling alone can land beyond a wall. Clip the connected NavMesh
        // segment first, then let CharacterController stop against solid scenery.
        Vector3 destination = to.position;
        if (NavMesh.Raycast(from.position, to.position, out var edge, NavMesh.AllAreas))
            destination = edge.position - Flat(step).normalized * .08f;
        Vector3 delta = Flat(destination - start);
        if (Vector3.Dot(delta, step) <= 0) return 0;
        delta = Vector3.ClampMagnitude(delta, step.magnitude);
        controller.Move(delta);
        Vector3 actual = Flat(transform.position - start);
        Velocity = actual / Mathf.Max(.0001f, dt);
        return actual.magnitude;
    }
    static Vector3 InSanctuary(Vector3 point) => new Vector3(Mathf.Clamp(point.x, -10.5f, 10.5f), point.y, Mathf.Clamp(point.z, 18.25f, 38f));
    static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0, value.z);
    static float SegmentDistance(Vector3 point, Vector3 start, Vector3 end)
    {
        Vector3 delta = Flat(end - start);
        float t = Mathf.Clamp01(Vector3.Dot(Flat(point - start), delta) / Mathf.Max(.00001f, delta.sqrMagnitude));
        return Flat(point - start - delta * t).magnitude;
    }
    static string L(string en, string zh) => Room06Localization.Pick(en, zh);
    void RecordImpact(Vector3 point) { ImpactCount++; LastImpactPoint = point; combat.EmitFeedback("swing", point); }

    void CreateTelegraphs()
    {
        if (telegraphs) return;
        telegraphs = new GameObject("Bell Warden Attack Telegraphs");
        lineMaterial = new Material(Shader.Find("Sprites/Default"));
        warning = CreateLine("Locked attack footprint", .06f);
        wave = CreateLine("Expanding ground wave", .12f);
        HideTelegraphs();
    }
    LineRenderer CreateLine(string label, float width)
    {
        var root = new GameObject(label); root.transform.SetParent(telegraphs.transform, false);
        var line = root.AddComponent<LineRenderer>();
        line.sharedMaterial = lineMaterial; line.useWorldSpace = true;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = HeavyColor;
        line.numCapVertices = 3; line.numCornerVertices = 3;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        return line;
    }
    void DrawTelegraphs()
    {
        if (!warning || !wave) return;
        warning.enabled = State == ActionState.Windup; wave.enabled = WaveActive;
        if (warning.enabled)
        {
            Color color = CurrentAttack == AttackKind.DoubleSweep ? SweepColor : HeavyColor;
            color.a = .4f + .55f * AttackProgress;
            warning.startColor = warning.endColor = color;
            if (CurrentAttack == AttackKind.BellSlam) DrawCircle(warning, SlamCenter, WaveMaximumRadius);
            else if (CurrentAttack == AttackKind.BellRush)
            {
                Vector3 side = Vector3.Cross(Vector3.up, AttackDirection) * .9f;
                Vector3 end = AttackOrigin + AttackDirection * RushMaximumDistance;
                warning.loop = true; warning.positionCount = 4;
                warning.SetPositions(new[] { Ground(AttackOrigin-side), Ground(end-side), Ground(end+side), Ground(AttackOrigin+side) });
            }
            else
            {
                warning.loop = true; warning.positionCount = 34;
                warning.SetPosition(0, Ground(AttackOrigin));
                for (int i = 0; i <= 32; i++)
                    warning.SetPosition(i+1, Ground(AttackOrigin + Quaternion.AngleAxis(-105f + i*210f/32f, Vector3.up) * AttackDirection * SweepReach));
            }
        }
        if (wave.enabled) DrawCircle(wave, SlamCenter, WaveRadius);
    }
    void DrawCircle(LineRenderer line, Vector3 center, float radius)
    {
        line.loop = true; line.positionCount = ringPoints.Length;
        for (int i = 0; i < ringPoints.Length; i++)
        {
            float angle = i * Mathf.PI * 2 / ringPoints.Length;
            ringPoints[i] = Ground(center + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius);
        }
        line.SetPositions(ringPoints);
    }
    static Vector3 Ground(Vector3 point) => new Vector3(point.x, .08f, point.z);
    void HideTelegraphs() { if (warning) warning.enabled = false; if (wave) wave.enabled = false; }
    void OnDisable() { CancelAttack(); combatActive = false; }
    void OnDestroy()
    {
        if (telegraphs) Destroy(telegraphs);
        if (lineMaterial) Destroy(lineMaterial);
    }
}
