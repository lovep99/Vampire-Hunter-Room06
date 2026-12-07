using UnityEngine;
using System;
using VampireCombatTest;
using Room06Duel;
using System.Collections.Generic;

public sealed class Room06EliteBrain : MonoBehaviour
{
    public enum DuelPhase { HunterLegacy, BloodAwakening }
    enum ActionState { Idle, Windup, Strike, Recovery }
    enum AttackKind { SwordCombo, DashSlash, HeavyCleave, BloodClaw, BloodRain }

    public ThroneRoomDirector director;
    public Room06Motion player;
    public Material bloodLockMaterial;
    public Material warningMaterial;
    public Light bloodLight;
    public int firstPhaseHealth = 110;
    public int secondPhaseHealth = 136;
    public float dashTelegraph = 0.88f;
    public float recoveryDuration = 1.25f;

    int health;
    DuelPhase phase = DuelPhase.HunterLegacy;
    ActionState state = ActionState.Idle;
    CharacterController controller;
    bool combatActive;
    bool lockActive;
    float stateTimer;
    float phaseClock;
    float lockCooldown;
    float exposureTimer;
    float lockRechargeTime;
    float windupDuration;
    int attackCount;
    public const float BloodLockZ = 26f;
    const float BloodLockHalfWidth = 5.5f;
    const float BloodLockExposureDuration = 4.7f;
    const float BloodLockBreakRecovery = 0.60f;
    const float AwakenedMeleeScale = 0.88f;
    const float BloodLockRechargeDuration = 3f;
    const float BloodRainWarningRadius = 2.3f;
    const float BloodRainImpactRadius = 1.9f;
    const float BloodRainInnerRadius = BloodRainImpactRadius + 0.23f;
    const int BloodRainDamage = 16;
    GameObject bloodLock;
    ThroneRoomBloodLockVisuals bloodLockVisuals;
    GameObject warning;
    Material lineMaterial;
    LineRenderer warningOuter;
    LineRenderer warningInner;
    LineRenderer warningCharge;
    readonly Vector3[] animatedCircle = new Vector3[40];
    Vector3 bloodLightHome;
    Color bloodLightColor;
    float bloodLightRange, bloodLightIntensity;
    Vector3 attackTarget;
    bool rainAttack;
    AttackKind attackKind;
    bool comboFollowup;
    bool guardCounter;
    ThroneRoomPresentation presentation;

    public bool IsAlive => health > 0;
    public bool CombatActive => combatActive;
    public bool IsLocked => lockActive;
    public DuelPhase CurrentPhase => phase;
    public bool IsVulnerable => !lockActive && (state == ActionState.Recovery || exposureTimer > 0f);
    public bool IsAttacking => state == ActionState.Windup || state == ActionState.Strike;
    public int CurrentHealth => health;
    public int MaximumHealth => phase == DuelPhase.HunterLegacy ? firstPhaseHealth : secondPhaseHealth;
    public float BloodLockExposureRemaining => Mathf.Max(0f, exposureTimer);
    public float BloodLockExposureProgress => Mathf.Clamp01(exposureTimer / BloodLockExposureDuration);
    public float BloodLockRechargeRemaining => Mathf.Max(0f, BloodLockRechargeDuration - lockRechargeTime);
    public bool PlayerInBloodRainWarning => phase == DuelPhase.BloodAwakening && rainAttack
        && (state == ActionState.Windup || state == ActionState.Strike) && player != null
        && HorizontalDistance(player.transform.position, attackTarget) <= BloodRainWarningRadius;
    bool AcceptedPact => director != null && director.StanceChosen && director.AcceptedPower;
    float BloodClawReach => phase == DuelPhase.BloodAwakening ? 2.35f : 2.2f;
    float HeavyCleaveReach => phase == DuelPhase.BloodAwakening ? 2.5f : 2.35f;
    float DashSlashReach => phase == DuelPhase.BloodAwakening ? 2.3f : 2.05f;
    float DashLungeLimit => phase == DuelPhase.BloodAwakening ? 7f : 6.5f;

    public CombatFighter Fighter { get; private set; }
    Room06Combat combat;
    Action<string> notify;
    bool initialized;
    float awakeningUntil;
    readonly List<Vector3> marks = new List<Vector3>();
    public int Phase => phase == DuelPhase.HunterLegacy ? 1 : 2;
    public int NativeAttacks => attackCount;
    public int BloodRituals { get; private set; }
    public int BloodLocksBroken { get; private set; }
    public bool Telegraphing => state == ActionState.Windup;
    public float WarningRemaining => Telegraphing ? Mathf.Max(0f, stateTimer) : 0f;
    public float MarkRadius => BloodRainWarningRadius;
    public IReadOnlyList<Vector3> MarkPositions => marks;
    public string Intent => player && player.transform.position.z < 18f ? L("Enter the northern sanctuary", "进入北侧圣所迎战") :
        lockActive ? L("Blood lock — use Q across the red line", "血锁护盾——用 Q 穿过地面红线") :
        IsVulnerable ? L("Exposed — strike now", "破绽出现——趁机进攻") :
        state == ActionState.Windup ? (rainAttack ? L("Blood rain — leave the red circle", "血雨——离开红圈") : L("Incoming strike — deflect or dodge", "攻击将至——弹反或闪避")) :
        L("Guard raised — wait for an opening", "防御姿态——等待破绽");
    static string L(string en, string zh) => Room06Localization.Pick(en, zh);
    bool Awakening => Time.time < awakeningUntil;

    public void Bind(Room06Combat owner, CombatFighter actor, Room06EnemyNavigator navigator, Action<string> message)
    {
        combat = owner; Fighter = actor; notify = message;
        director = owner.Context; player = owner.Motion;
        if (navigator) navigator.enabled = false;
        actor.enabled = false;
        actor.ReviveExternal(transform.position, firstPhaseHealth, firstPhaseHealth);
        actor.IncomingDamageOverride = (attacker, damage, heavy, unblockable) => TakeDamage(damage);
        var target = GetComponent<Room06DuelTarget>();
        if (!target) target = gameObject.AddComponent<Room06DuelTarget>();
        target.Bind(owner, actor);
        target.ReceivePlayerHit = damage => TakeDamage(owner.ScalePlayerDamage(damage));
        target.AnticipateMelee = PrepareMeleeGuard;
        target.MistCrossed = TryBreakBloodLock;
        target.PlayerDeflected = OnPlayerDeflected;
        var glow = new GameObject("Keeper blood aura");
        glow.transform.SetParent(transform, false);
        glow.transform.localPosition = Vector3.up * 1.45f;
        bloodLight = glow.AddComponent<Light>();
        bloodLight.type = LightType.Point; bloodLight.range = 4.1f;
        bloodLight.color = new Color(1f, .12f, .24f); bloodLight.intensity = 0f;
        Initialize();
        presentation?.BindChapter(director, true);
        BeginCombat();
    }

    void Start() { Initialize(); }
    void Initialize()
    {
        if (initialized) return;
        initialized = true;
        controller = GetComponent<CharacterController>();
        presentation = GetComponent<ThroneRoomPresentation>();
        if (director == null) director = FindObjectOfType<ThroneRoomDirector>();
        if (player == null) player = FindObjectOfType<Room06Motion>();
        health = firstPhaseHealth;
        if (bloodLight != null)
        {
            bloodLightHome = bloodLight.transform.position;
            bloodLightRange = bloodLight.range;
            bloodLightColor = bloodLight.color;
            bloodLightIntensity = bloodLight.intensity;
        }
        if (player != null)
        {
            Vector3 towardPlayer = player.transform.position - transform.position;
            towardPlayer.y = 0f;
            if (towardPlayer.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(towardPlayer);
        }
        CreateWarningMarker();
    }

    public void BeginCombat()
    {
        combatActive = true;
        state = ActionState.Idle;
        stateTimer = 0.75f;
    }

    void Update()
    {
        if (!combatActive || !IsAlive || player == null || Awakening || !combat || combat.InputBlocked || !combat.Fighter.Alive || Time.deltaTime <= 0f) return;
        // Room 06's existing sanctuary threshold remains the start of the duel.
        // Do not let the imported single-room AI chase back into earlier rooms.
        if (player.transform.position.z < 18f && !combat.EncounterGateClosed) return;
        if (Fighter) Fighter.label = Phase == 1 ? L("Crimson Keeper", "赤血守卫") : L("Crimson Keeper · blood awakening", "赤血守卫 · 血之觉醒");
        if (presentation != null && presentation.IsEnteringArena) return;
        float dt = Time.deltaTime;
        phaseClock += dt;
        exposureTimer -= dt;
        stateTimer -= dt;

        if (phase == DuelPhase.BloodAwakening)
        {
            lockCooldown -= dt;
            if (!lockActive && lockCooldown <= 0f) CreateBloodLock();
            if (lockActive && player.blood < Room06Motion.BloodDashCost)
            {
                lockRechargeTime += dt;
                if (lockRechargeTime >= BloodLockRechargeDuration)
                {
                    player.GainBlood(Room06Motion.BloodDashCost - player.blood);
                    lockRechargeTime = 0f;
                }
            }
            else lockRechargeTime = 0f;
            UpdateBloodPressure(dt);
        }

        if (state == ActionState.Idle && (presentation == null || !presentation.IsGuarding))
            CirclePlayer(dt);
        if (state == ActionState.Idle && stateTimer <= 0f) ChooseAttack();
        else if (state == ActionState.Windup && stateTimer <= 0f) ExecuteAttack();
        else if (state == ActionState.Strike && stateTimer <= 0f)
        {
            if (comboFollowup)
            {
                comboFollowup = false;
                if (presentation != null) presentation.PlayHunterAttack(phase == DuelPhase.BloodAwakening);
                StartCoroutine(ResolveComboFollowup());
                stateTimer = 0.44f;
                return;
            }
            state = ActionState.Recovery;
            float refusalWindow = phase == DuelPhase.HunterLegacy && director != null && director.StanceChosen && !AcceptedPact ? 0.2f : 0f;
            stateTimer = phase == DuelPhase.BloodAwakening ? recoveryDuration * 0.84f : recoveryDuration + refusalWindow;
            if (presentation != null) presentation.PlayRecovery(stateTimer);
        }
        else if (state == ActionState.Recovery && stateTimer <= 0f)
        {
            state = ActionState.Idle;
            stateTimer = phase == DuelPhase.BloodAwakening ? 0.36f : 0.55f;
        }
    }

    void UpdateBloodPressure(float dt)
    {
        bool windingUp = state == ActionState.Windup;
        float charge = windingUp ? Mathf.Clamp01(1f - stateTimer / Mathf.Max(0.01f, windupDuration)) : 0f;
        float tension = Mathf.SmoothStep(0f, 1f, charge);
        if (bloodLight != null)
        {
            bloodLight.transform.position = transform.position + Vector3.up * 1.45f - transform.forward * 0.67f;
            bloodLight.color = new Color(1f, 0.12f, 0.24f);
            bloodLight.range = 4.1f;
            bloodLight.intensity = Mathf.Lerp(bloodLight.intensity, 0.73f + tension * 1.39f, 1f - Mathf.Exp(-12f * dt));
        }
        if (!windingUp || warningCharge == null || !warning.activeSelf) return;

        Vector3 center = new Vector3(transform.position.x, 0.067f, transform.position.z);
        AnimateCircle(warningCharge, center, Mathf.Lerp(2.12f, 0.68f, tension));
        Color crimson = new Color(0.92f, 0.19f, 0.27f, Mathf.Lerp(0.21f, 0.72f, tension));
        warningCharge.startColor = warningCharge.endColor = crimson;
        if (attackKind == AttackKind.BloodRain)
        {
            var rainCenter = new Vector3(attackTarget.x, 0.052f, attackTarget.z);
            AnimateCircle(warningInner, rainCenter, Mathf.Lerp(BloodRainInnerRadius, BloodRainImpactRadius, tension));
        }
    }

    void AnimateCircle(LineRenderer line, Vector3 center, float radius)
    {
        for (int i = 0; i < animatedCircle.Length; i++)
        {
            float angle = i * Mathf.PI * 2f / animatedCircle.Length;
            animatedCircle[i] = center + new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * radius;
        }
        line.SetPositions(animatedCircle);
    }

    void RestoreBloodLight()
    {
        if (bloodLight == null) return;
        bloodLight.transform.position = bloodLightHome;
        bloodLight.range = bloodLightRange;
        bloodLight.color = bloodLightColor;
        bloodLight.intensity = bloodLightIntensity;
    }

    void CirclePlayer(float dt)
    {
        Vector3 toward = Vector3.ProjectOnPlane(player.transform.position - transform.position, Vector3.up);
        float distance = toward.magnitude;
        if (distance < 0.01f) return;
        Vector3 forward = toward / distance;
        transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(forward), 360f * dt);
        if (controller == null || !controller.enabled || guardCounter) return;

        bool awakened = phase == DuelPhase.BloodAwakening;
        float approach = Mathf.Clamp((distance - 1.9f) * 3.2f, -0.60f, awakened ? 2.95f : 2.6f);
        float side = (attackCount % 2 == 0 ? 1f : -1f) * (1f - Mathf.InverseLerp(2.5f, 5.2f, distance));
        Vector3 sidestep = Vector3.Cross(Vector3.up, forward) * side * (awakened ? 1.4f : 1.25f);
        controller.Move((forward * approach + sidestep) * dt);
    }

    void ChooseAttack()
    {
        float distance = HorizontalDistance(transform.position, player.transform.position);
        attackTarget = player.transform.position;
        Vector3 faceTarget = attackTarget - transform.position;
        faceTarget.y = 0f;
        if (faceTarget.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(faceTarget, Vector3.up);
        int pattern = attackCount % 3;
        if (phase == DuelPhase.HunterLegacy)
            attackKind = pattern == 0 ? (AcceptedPact ? AttackKind.BloodClaw : AttackKind.SwordCombo)
                : pattern == 1 ? AttackKind.DashSlash : AttackKind.HeavyCleave;
        else
            attackKind = pattern == 0 ? AttackKind.BloodClaw : pattern == 1 ? AttackKind.BloodRain : AttackKind.DashSlash;
        if(distance>4f)attackKind=AttackKind.DashSlash;
        if(guardCounter)
        {
            attackKind=distance>4f?AttackKind.DashSlash:AttackKind.HeavyCleave;
            guardCounter=false;
        }
        rainAttack = attackKind == AttackKind.BloodRain;
        attackCount++;
        marks.Clear();
        if (rainAttack) marks.Add(attackTarget);
        float windup = attackKind == AttackKind.BloodRain ? 1.05f :
            attackKind == AttackKind.HeavyCleave ? 1.18f :
            attackKind == AttackKind.SwordCombo ? 0.72f : dashTelegraph;
        if (phase == DuelPhase.BloodAwakening) windup += 0.25f;
        if (warning != null)
        {
            warning.SetActive(true);
            bool awakened = phase == DuelPhase.BloodAwakening;
            warningCharge.enabled = awakened;
            warningOuter.startColor = warningOuter.endColor = awakened
                ? new Color(1f, 0.32f, 0.27f, 0.85f) : new Color(0.78f, 0.08f, 0.12f, 0.62f);
            warningInner.startColor = warningInner.endColor = awakened
                ? new Color(0.96f, 0.34f, 0.33f, 0.70f) : new Color(0.78f, 0.08f, 0.12f, 0.62f);
            if (attackKind == AttackKind.BloodRain)
            {
                Vector3 center = new Vector3(attackTarget.x, 0.045f, attackTarget.z);
                SetLoop(warningOuter, Circle(center, BloodRainWarningRadius, 40), 0.045f);
                SetLoop(warningInner, Circle(center + Vector3.up * 0.007f, BloodRainInnerRadius, animatedCircle.Length), 0.028f);
            }
            else if (attackKind == AttackKind.HeavyCleave || attackKind == AttackKind.BloodClaw)
            {
                Vector3 center = new Vector3(transform.position.x, 0.045f, transform.position.z);
                float arc = attackKind == AttackKind.HeavyCleave ? 58f : 72f;
                float reach = attackKind == AttackKind.HeavyCleave ? 3f : BloodClawReach;
                SetLoop(warningOuter, FanOutline(center, transform.forward, reach, arc, 24), 0.045f);
                SetLine(warningInner, new[] { center, center + transform.forward * reach }, 0.023f);
            }
            else if (attackKind == AttackKind.SwordCombo)
            {
                Vector3 center = new Vector3(attackTarget.x, 0.045f, attackTarget.z);
                SetLoop(warningOuter, Circle(center, 1.45f, 32), 0.045f);
                SetLoop(warningInner, Circle(center, 1.1f, 24), 0.022f);
            }
            else
            {
                Vector3 direction = attackTarget - transform.position;
                direction.y = 0f;
                direction = direction.sqrMagnitude > 0.01f ? direction.normalized : Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, direction) * 0.42f;
                Vector3 start = new Vector3(transform.position.x, 0.045f, transform.position.z) + direction * 0.55f;
                float trailLength = Mathf.Min(HorizontalDistance(transform.position, attackTarget), DashLungeLimit + 1.1f);
                Vector3 end = new Vector3(transform.position.x, 0.045f, transform.position.z) + direction * (trailLength + 0.65f);
                SetLine(warningOuter, new[] { start - side, end - side }, 0.045f);
                SetLine(warningInner, new[] { start + side, end + side }, 0.045f);
            }
        }
        state = ActionState.Windup;
        stateTimer = windupDuration = windup;
        if (phase == DuelPhase.BloodAwakening) UpdateBloodPressure(0f);
        if(presentation!=null)presentation.PrepareAttack(windup,attackKind==AttackKind.HeavyCleave);
    }

    void ExecuteAttack()
    {
        state=ActionState.Strike;
        stateTimer=attackKind == AttackKind.HeavyCleave ? 1.25f : 0.7f;
        StartCoroutine(ResolveAttack());
    }

    System.Collections.IEnumerator ResolveAttack()
    {
        if (warning != null) warning.SetActive(false);
        comboFollowup = false;
        if (attackKind == AttackKind.HeavyCleave && presentation != null)
        {
            Vector3 advance = Vector3.ProjectOnPlane(attackTarget - transform.position, Vector3.up);
            float distance = Mathf.Clamp(advance.magnitude - 1.32f, 0f, 2.2f);
            if (distance > 0.30f && presentation.BeginLeap(advance.normalized * distance))
            {
                while (presentation.WaitingForLeapCut && combatActive && IsAlive) yield return null;
                if (!combatActive || !IsAlive) yield break;
            }
        }
        if (attackKind == AttackKind.DashSlash)
        {
            Vector3 direction = Vector3.ProjectOnPlane(attackTarget - transform.position, Vector3.up);
            float distance = direction.magnitude;
            if (distance > 0.01f)
            {
                direction /= distance;
                float lunge = Mathf.Clamp(distance - 1.1f, 0f, DashLungeLimit);
                const float travelDuration = 0.28f;
                if (presentation != null) presentation.PlayDashApproach(travelDuration);
                float elapsed = 0f;
                while (elapsed < travelDuration && combatActive && IsAlive)
                {
                    float previous = Mathf.SmoothStep(0f, 1f, elapsed / travelDuration);
                    elapsed = Mathf.Min(travelDuration, elapsed + Time.deltaTime);
                    float advanced = Mathf.SmoothStep(0f, 1f, elapsed / travelDuration);
                    Vector3 displacement = direction * (lunge * (advanced - previous));
                    if (controller != null && controller.enabled) controller.Move(displacement);
                    else transform.position += displacement;
                    if (elapsed < travelDuration) yield return null;
                }
            }
            else yield return new WaitForSeconds(0.28f);
            if (!combatActive || !IsAlive) yield break;
        }
        if (attackKind != AttackKind.BloodRain && presentation != null)
            presentation.PlayHunterAttack(attackKind == AttackKind.BloodClaw || phase == DuelPhase.BloodAwakening);
        if (attackKind == AttackKind.BloodRain) ThroneRoomBloodRainEffect.Spawn(attackTarget, BloodRainImpactRadius);
        if (attackKind == AttackKind.BloodRain) yield return new WaitForSeconds(0.32f);
        else yield return WaitForMeleeContact();
        if(!combatActive||!IsAlive||player==null)yield break;
        if (attackKind == AttackKind.BloodRain)
        {
            rainAttack = false;
            BloodRituals++;
            marks.Clear();
            var ground = new Vector3(attackTarget.x, 0f, attackTarget.z);
            ThroneRoomDuelBurst.GroundWave(ground, new Color(1f, 0.14f, 0.26f, 0.79f), BloodRainImpactRadius, 0.33f);
            if (HorizontalDistance(player.transform.position, attackTarget) <= BloodRainImpactRadius) player.TakeDamage(BloodRainDamage, transform);
        }
        else if (attackKind == AttackKind.SwordCombo)
        {
            if (PlayerInMeleeReach(2.05f,80f))
            {
                if (ResolveMeleeContact(10)) yield break;
            }
            comboFollowup = true;
        }
        else if (attackKind == AttackKind.HeavyCleave || attackKind == AttackKind.BloodClaw)
        {
            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float reach = attackKind == AttackKind.HeavyCleave ? HeavyCleaveReach : BloodClawReach;
            float arc = attackKind == AttackKind.HeavyCleave ? 58f : 72f;
            if (toPlayer.magnitude <= reach && Vector3.Angle(transform.forward, toPlayer) <= arc)
                if (ResolveMeleeContact(attackKind == AttackKind.HeavyCleave ? 24 : 20)) yield break;
            comboFollowup = phase == DuelPhase.BloodAwakening && attackKind == AttackKind.BloodClaw && toPlayer.magnitude <= 3f;
        }
        else if (PlayerInMeleeReach(DashSlashReach, 80f))
        {
            if (ResolveMeleeContact(phase == DuelPhase.HunterLegacy ? 16 : 20)) yield break;
        }
        state = ActionState.Strike;
        stateTimer = 0.3f;
    }

    public bool ParryFocusActive { get; private set; }
    float previousTimeScale, previousFixedStep;

    System.Collections.IEnumerator WaitForMeleeContact()
    {
        float contact = Time.time + ThroneRoomPresentation.MentorContact;
        float reach = attackKind switch
        {
            AttackKind.HeavyCleave => HeavyCleaveReach,
            AttackKind.BloodClaw => BloodClawReach,
            AttackKind.DashSlash => DashSlashReach,
            _ => 2.05f
        };
        float arc = attackKind == AttackKind.HeavyCleave ? 58f : attackKind == AttackKind.BloodClaw ? 72f : 80f;
        bool shown = false;
        while (Time.time < contact && isActiveAndEnabled && combatActive && IsAlive && player != null)
        {
            bool inRange = PlayerInMeleeReach(reach, arc) && player.CanFaceToDeflect(transform);
            if (!shown && inRange && player.CanParry && !player.IsInvulnerable && Time.timeScale > 0f)
            {
                shown = true;
                previousTimeScale = Time.timeScale;
                previousFixedStep = Time.fixedDeltaTime;
                Time.timeScale *= 0.22f;
                Time.fixedDeltaTime *= 0.22f;
                ParryFocusActive = true;
            }
            if (ParryFocusActive && (!inRange || player.IsInvulnerable || (!player.CanParry && !player.ParryRaised)))
                EndParryFocus();
            yield return null;
        }
        EndParryFocus();
    }

    void EndParryFocus()
    {
        if (!ParryFocusActive) return;
        ParryFocusActive = false;
        if (Mathf.Approximately(Time.timeScale, previousTimeScale * 0.22f)) Time.timeScale = previousTimeScale;
        Time.fixedDeltaTime = previousFixedStep;
    }

    void OnDisable() { EndParryFocus(); }

    bool ResolveMeleeContact(int damage)
    {
        if (!player.DeflectMelee(transform))
        {
            player.TakeDamage(phase == DuelPhase.BloodAwakening ? Mathf.RoundToInt(damage * AwakenedMeleeScale) : damage, transform);
            return false;
        }
        return true;
    }

    void OnPlayerDeflected()
    {
        comboFollowup = guardCounter = false;
        state = ActionState.Recovery;
        stateTimer = 1.20f;
        if (presentation != null)
        {
            presentation.PlayWeaponDeflection();
            presentation.PlayRecovery(stateTimer);
        }
    }

    bool PlayerInMeleeReach(float reach,float angle)
    {
        if(player==null)return false;
        Vector3 delta=player.transform.position-transform.position;delta.y=0f;
        return delta.magnitude<=reach && Vector3.Angle(transform.forward,delta)<=angle;
    }

    System.Collections.IEnumerator ResolveComboFollowup()
    {
        yield return WaitForMeleeContact();
        bool awakened = phase == DuelPhase.BloodAwakening;
        if (combatActive && IsAlive && PlayerInMeleeReach(awakened ? BloodClawReach : 2.05f, awakened ? 72f : 85f))
            ResolveMeleeContact(awakened ? 16 : 12);
    }

    void CreateBloodLock()
    {
        lockActive = true;
        lockRechargeTime = 0f;
        lockCooldown = 14f;
        if (bloodLock == null)
        {
            bloodLock = new GameObject("Marked Blood Lock");
            // Keep the seal on the floor so it cannot cover the combatants or camera.
            CreateWorldLine(bloodLock.transform,"Blood Seal Outer Ring",Circle(new Vector3(0,0.055f,BloodLockZ),0.95f,64),true,0.025f,bloodLockMaterial);
            CreateWorldLine(bloodLock.transform,"Blood Seal Inner Ring",Circle(new Vector3(0,0.055f,BloodLockZ),0.72f,48),true,0.016f,bloodLockMaterial);
            CreateWorldLine(bloodLock.transform, "Blood Seal Crossing",
                new[] { new Vector3(-BloodLockHalfWidth, 0.055f, BloodLockZ), new Vector3(BloodLockHalfWidth, 0.055f, BloodLockZ) },
                false, 0.035f, bloodLockMaterial);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4f;
                Vector3 direction=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
                Vector3 center=new Vector3(0f,0.055f,BloodLockZ);
                CreateWorldLine(bloodLock.transform,"Seal Inscription "+i,new[]{center+direction*1.02f,center+direction*1.2f},false,0.025f,bloodLockMaterial);
            }
        }
        bloodLock.transform.position = new Vector3(0f, 0f, 0f);
        if (bloodLockVisuals == null) bloodLockVisuals = gameObject.AddComponent<ThroneRoomBloodLockVisuals>();
        ShowAwakeningWard(true);
    }

    public void ShowAwakeningWard(bool visible)
    {
        if (!lockActive || bloodLock == null) return;
        bloodLock.SetActive(visible);
        if (visible) bloodLockVisuals.ShowWard();
        else bloodLockVisuals.Clear();
    }

    public Vector3 BloodLockGuidePoint(Vector3 playerPosition)
    {
        float insideEdge = BloodLockHalfWidth - 0.6f;
        return new Vector3(Mathf.Clamp(playerPosition.x, -insideEdge, insideEdge), 0f, BloodLockZ);
    }

    public void TryBreakBloodLock(Vector3 start, Vector3 end)
    {
        if (!combatActive || phase != DuelPhase.BloodAwakening || !lockActive || Awakening) return;
        bool crossed = (start.z < BloodLockZ && end.z >= BloodLockZ) || (start.z > BloodLockZ && end.z <= BloodLockZ);
        float crossT = Mathf.Abs(end.z - start.z) < 0.001f ? 0f : (BloodLockZ - start.z) / (end.z - start.z);
        float crossX = Mathf.Lerp(start.x, end.x, Mathf.Clamp01(crossT));
        if (!crossed || Mathf.Abs(crossX) > BloodLockHalfWidth)
        {
            if (director != null) director.ShowMessage(L("Your dash missed the red line.", "血雾未穿过红线，请靠近后再试。"));
            return;
        }
        EndParryFocus();
        StopAllCoroutines();
        comboFollowup = guardCounter = rainAttack = false;
        if (presentation != null)
        {
            presentation.PlayDirectionalHit(new Vector3(crossX, transform.position.y, BloodLockZ));
            presentation.PlayRecovery(BloodLockBreakRecovery);
        }
        if(warning!=null)warning.SetActive(false);
        lockActive = false;
        BloodLocksBroken++;
        exposureTimer = BloodLockExposureDuration;
        lockCooldown = Mathf.Max(lockCooldown, exposureTimer + 5f);
        var fracturePoint = new Vector3(crossX, 0.084f, BloodLockZ);
        if (bloodLock != null) bloodLock.SetActive(false);
        if (bloodLockVisuals != null)
            bloodLockVisuals.Shatter(fracturePoint, BloodLockHalfWidth);
        state = ActionState.Recovery;
        stateTimer = BloodLockBreakRecovery;
        if(Camera.main!=null)
        {
            Room06Camera camera=Camera.main.GetComponent<Room06Camera>();
            if (camera != null) camera.FrameBloodLockBreak(fracturePoint);
        }
    }

    public void PrepareMeleeGuard(float contactDelay)
    {
        if (!combatActive || !IsAlive || lockActive || IsVulnerable || state != ActionState.Idle) return;
        if(presentation!=null)presentation.PrepareGuard(contactDelay+0.23f);
        stateTimer=Mathf.Max(stateTimer,contactDelay+0.24f);
    }

    public bool TakeDamage(float amount)
    {
        if (!combatActive || !IsAlive || Awakening) return false;
        if (phase == DuelPhase.BloodAwakening && lockActive)
        {
            if(presentation!=null)presentation.PlayHitReaction(true);
            return false;
        }
        if (!IsVulnerable)
        {
            if(state==ActionState.Idle)
            {
                if(presentation!=null)presentation.PlayHitReaction(true);
                guardCounter=true;
                stateTimer=0.28f;
            }
            return false;
        }
        // During exposure, a hit can damage Elias as he attacks. Keep his telegraph and contact animation in sync.
        if (presentation != null && (phase != DuelPhase.BloodAwakening || !IsAttacking))
            presentation.PlayDirectionalHit(player != null ? player.transform.position : transform.position + transform.forward);
        health = Mathf.Max(0, health - Mathf.RoundToInt(amount));
        if (health == 0)
        {
            if (phase == DuelPhase.HunterLegacy) StartSecondPhase();
            else
            {
                EndCombatOnDefeat();
                if (presentation != null) presentation.SetEndingPose(ThroneRoomPresentation.EndingPose.Collapse);
            }
        }
        if (Fighter) { Fighter.maxHealth = MaximumHealth; Fighter.CommitExternalHealth(health, combat ? combat.Fighter : null); }
        return true;
    }

    void StartSecondPhase()
    {
        if (presentation != null) presentation.ResetLeap();
        EndParryFocus();
        StopAllCoroutines();
        if(presentation!=null)presentation.CancelAttack();
        if(warning!=null)warning.SetActive(false);
        phase = DuelPhase.BloodAwakening;
        health = secondPhaseHealth;
        state = ActionState.Idle;
        stateTimer = 1.45f;
        phaseClock = 0f;
        exposureTimer = 0f;
        attackCount = 0;
        comboFollowup = false;
        guardCounter=false;
        if (Fighter) Fighter.Teleport(new Vector3(0f, 0f, 31.3f));
        transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
        if (player != null) player.RepositionForBloodAwakening();
        if (player != null && player.blood < Room06Motion.BloodDashCost)
            player.GainBlood(Room06Motion.BloodDashCost - player.blood);
        CreateBloodLock();
        awakeningUntil = Time.time + 1.45f;
        ThroneRoomDuelBurst.GroundWave(transform.position, new Color(1f,.12f,.25f,.8f), 3f, .6f);
        notify?.Invoke(L("The keeper awakens. Cross the red line with Q to break the blood lock, then attack during the opening.", "守卫进入血之觉醒。用 Q 穿过地面红线破除血锁，再趁暴露期进攻。"));
    }

    public void EndCombatOnDefeat()
    {
        combatActive = false;
        lockActive = false;
        marks.Clear();
        StopAllCoroutines();
        EndParryFocus();
        if (presentation != null)
        {
            presentation.CancelAttack();
            presentation.ResetLeap();
        }
        if (warning != null) warning.SetActive(false);
        if (bloodLock != null) bloodLock.SetActive(false);
        if (bloodLockVisuals != null) bloodLockVisuals.Clear();
        RestoreBloodLight();
    }

    public void ResetForRetry()
    {
        if (presentation != null) presentation.ResetChapterPose();
        EndParryFocus();
        StopAllCoroutines();
        combatActive = true;
        phase = DuelPhase.HunterLegacy;
        health = firstPhaseHealth;
        if (Fighter) Fighter.ReviveExternal(new Vector3(0f, 0f, 31.3f), health, firstPhaseHealth);
        state = ActionState.Idle;
        stateTimer = 0.8f;
        phaseClock = 0f;
        lockCooldown = 0f;
        attackCount = 0;
        comboFollowup = false;
        guardCounter=false;
        exposureTimer = 0f;
        lockActive = false;
        if (bloodLock != null) bloodLock.SetActive(false);
        if (bloodLockVisuals != null) bloodLockVisuals.Clear();
        if (warning != null) warning.SetActive(false);
        RestoreBloodLight();
        transform.SetPositionAndRotation(new Vector3(0f, 0f, 31.3f), Quaternion.LookRotation(Vector3.back));
    }

    void CreateWarningMarker()
    {
        warning = new GameObject("Attack Telegraphs");
        warning.name = "Attack Warning";
        warningOuter = CreateWorldLine(warning.transform, "Telegraph Outer", new Vector3[0], false, 0.045f, warningMaterial);
        warningInner = CreateWorldLine(warning.transform, "Telegraph Inner", new Vector3[0], false, 0.025f, warningMaterial);
        warningCharge = CreateWorldLine(warning.transform, "Gathering Blood", new Vector3[animatedCircle.Length], true, 0.044f, warningMaterial);
        warningCharge.enabled = false;
        warning.SetActive(false);
    }

    LineRenderer CreateWorldLine(Transform parent, string lineName, Vector3[] points, bool loop, float width, Material material)
    {
        GameObject go = new GameObject(lineName);
        go.transform.SetParent(parent, false);
        LineRenderer line = go.AddComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.loop = loop;
        line.positionCount = points.Length;
        if (points.Length > 0) line.SetPositions(points);
        line.startWidth = line.endWidth = width;
        line.numCapVertices = 3;
        line.numCornerVertices = 3;
        if(lineMaterial==null)lineMaterial=new Material(Shader.Find("Sprites/Default"));
        line.sharedMaterial=lineMaterial;
        line.startColor = line.endColor = new Color(0.78f, 0.08f, 0.12f, 0.62f);
        return line;
    }

    static void SetLine(LineRenderer line, Vector3[] points, float width)
    {
        line.loop = false;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.startWidth = line.endWidth = width;
    }

    static void SetLoop(LineRenderer line, Vector3[] points, float width)
    {
        line.loop = true;
        line.positionCount = points.Length;
        line.SetPositions(points);
        line.startWidth = line.endWidth = width;
    }

    void OnDestroy()
    {
        EndParryFocus();
        if (warning) Destroy(warning);
        if (bloodLock) Destroy(bloodLock);
        if (lineMaterial) Destroy(lineMaterial);
    }

    static Vector3[] Circle(Vector3 center, float radius, int count)
    {
        Vector3[] points = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            float a = i * Mathf.PI * 2f / count;
            points[i] = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
        }
        return points;
    }

    static Vector3[] FanOutline(Vector3 center, Vector3 forward, float radius, float degrees, int steps)
    {
        Vector3[] points = new Vector3[steps + 3];
        points[0] = center;
        for (int i = 0; i <= steps; i++)
        {
            float angle = Mathf.Lerp(-degrees, degrees, i / (float)steps) * Mathf.Deg2Rad;
            Vector3 direction = Quaternion.AngleAxis(angle * Mathf.Rad2Deg, Vector3.up) * forward;
            points[i + 1] = center + direction * radius;
        }
        points[points.Length - 1] = center;
        return points;
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
