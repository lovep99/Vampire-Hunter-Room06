using UnityEngine;
using Room06Duel;
using ThroneRoomBoss = Room06DuelTarget;
using ThroneRoomCamera = Room06Camera;

[RequireComponent(typeof(CharacterController))]
[DefaultExecutionOrder(-20)]
public sealed partial class Room06Motion : MonoBehaviour
{
    public float moveSpeed = 4.4f;
    public float dodgeSpeed = 8.5f;
    public float dodgeDuration = 0.28f;
    public float bloodDashDistance = 3f;
    public float attackRange = 1.9f;
    public float attackDamage = 16f;
    public int maxHealth { get => ChapterStory ? ChapterStory.MaxHP : 100;  }
    public int maxBlood { get => ChapterStory ? ChapterStory.MaxBP : 60;  }
    public int health { get => ChapterStory ? ChapterStory.State.hp : 100; set { if (ChapterStory) ChapterStory.State.hp = value; } }
    public int blood { get => ChapterStory ? ChapterStory.State.bp : 40; set { if (ChapterStory) ChapterStory.State.bp = value; } }

    public ThroneRoomDirector director;
    public ThroneRoomBoss boss => ChapterCombat && ChapterCombat.Target ? ChapterCombat.Target.GetComponent<Room06DuelTarget>() : null;
    public Transform cameraTransform;

    CharacterController controller;
    ThroneRoomPresentation presentationPose;
    Vector3 clickDestination;
    bool clickMoveActive;
    float attackCooldown;
    float rangedCooldown;
    int attackSequence;
    int lastMeleeSequence = -1, bufferedSequence = -1;
    float parryUntil = -1f, nextParry;
    float dodgeTimer;
    float dodgeCooldown;
    Vector3 dodgeDirection;
    Vector3 hitRecoilDirection;
    float hitRecoilStarted = -10f;
    float hitRecoilDistance;
    float invulnerableTimer;
    float bloodBurstCooldown;
    float counterEffectsUntil;
    int counterEffectsLeft;
    Vector3 previousManual, manualVelocity;
    Vector3 facing = Vector3.forward;
    const float DeflectArc = 75f;
    const float MeleeArc = 80f;
    Quaternion actionTurnStart, actionTurnTarget;
    float actionTurnStarted, actionTurnDuration;
    bool actionTurnUsesRealTime;
    int turningSequence = -1;
    int touchTapFingerId = -1;
    Vector2 touchTapStart;

    public bool IsInvulnerable => invulnerableTimer > 0f;
    public Vector3 Facing => facing;
    public bool IsDodging => dodgeTimer>0;
    ThroneRoomCamera duelCamera;

    void Awake()
    {
        controller = GetComponent<CharacterController>();
        presentationPose=GetComponent<ThroneRoomPresentation>();
    }

    void Start()
    {
        if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        if (cameraTransform != null) duelCamera = cameraTransform.GetComponent<Room06Camera>();
        AttachHeldTorchToHand();
    }

    void AttachHeldTorchToHand()
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        Transform torch = null;
        foreach (Transform child in children)
        {
            if (child.name == "Hunter Handheld Torch") torch = child;
        }

        if (torch == null) return;

        // This imported rig's hand bone is offset from its rendered model and
        // has a very large scale. Follow the player root at the authored hand
        // position so the torch stays beside the hand instead of flying away.
        torch.SetParent(transform, false);
        torch.localScale = Vector3.one;
        torch.localPosition = new Vector3(-0.38f, 0.98f, 0.16f);
        torch.localRotation = Quaternion.Euler(0f, 0f, -12f);

        foreach (ParticleSystem particles in torch.GetComponentsInChildren<ParticleSystem>(true))
        {
            string effectName = particles.gameObject.name.ToLowerInvariant();
            if (effectName.Contains("smoke") || effectName.Contains("spark"))
            {
                particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                particles.gameObject.SetActive(false);
                continue;
            }

            ParticleSystem.MainModule main = particles.main;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.prewarm = false;
            main.startDelay = 0f;
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            particles.Play(true);
        }
    }

    void Update()
    {
        if (!ChapterCombat || health <= 0 || Time.deltaTime <= 0 || (InputBlocked != null && InputBlocked()) || (director != null && director.InteractionLocksPlayer)) { manualVelocity = Vector3.zero; return; }
        float dt = Time.deltaTime;
        attackCooldown -= dt;
        rangedCooldown -= dt;
        bloodBurstCooldown -= dt;
        dodgeCooldown -= dt;
        invulnerableTimer -= dt;

        Vector3 manual = manualOverride ?? new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical"));
        bool manualMove = manual.sqrMagnitude > 0.02f;
        if (duelCamera != null && manualMove && Vector3.Dot(previousManual, manual) <= 0f)
            duelCamera.AlignMovementToView();
        previousManual = manual;
        float hitAge = Time.time - hitRecoilStarted;
        bool staggering = hitAge - dt < 0.22f;
        if (staggering || dodgeTimer > 0f) manualVelocity = Vector3.zero;
        if (staggering)
        {
            float moved = Mathf.SmoothStep(0f, 1f, hitAge / 0.22f);
            float previous = Mathf.SmoothStep(0f, 1f, (hitAge - dt) / 0.22f);
            controller.Move(hitRecoilDirection * (hitRecoilDistance * (moved - previous)));
        }
        else if ((manualMove || manualVelocity.sqrMagnitude > 0.0001f) && dodgeTimer<=0)
        {
            MoveManually(manual);
        }
        else if (dodgeTimer <= 0f) FollowChapterPath(dt);
        if (controller.enabled && (presentationPose == null || !presentationPose.InLeap)) controller.Move(Vector3.down * 8f * dt);

        UpdateFacing(dt);

        bool cameraOrbitModifier = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        bool touchActive = Input.touchCount > 0;
        if (touchActive) ProcessTouchTap();
        else if (Input.GetMouseButtonDown(0) && !cameraOrbitModifier) HandleScreenClick(Input.mousePosition);
        if (Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift)) StartLeap();
        if (Input.GetKeyDown(KeyCode.Space)) StartDodge();
        if (Input.GetKeyDown(KeyCode.F)) StartParry();
        if (Input.GetKeyDown(KeyCode.J)) MeleeAttack();
        if (bufferedSequence == attackSequence && attackCooldown <= 0f)
        {
            bufferedSequence = -1;
            MeleeAttack();
        }
        if (Input.GetKeyDown(KeyCode.K)) RangedAttack();
        if (Input.GetKeyDown(KeyCode.Q)) BloodMistDash();
        if (Input.GetKeyDown(KeyCode.R)) BloodBurst();
        if (Input.GetKeyDown(KeyCode.T)) ChapterCombat.TryHeal(false);
        if (Input.GetKeyDown(KeyCode.G)) ChapterCombat.TryHeal(true);

        if (dodgeTimer > 0f)
        {
            float previous = Mathf.SmoothStep(0f, 1f, 1f - dodgeTimer / dodgeDuration);
            dodgeTimer = Mathf.Max(0f, dodgeTimer - dt);
            float moved = Mathf.SmoothStep(0f, 1f, 1f - dodgeTimer / dodgeDuration);
            controller.Move(dodgeDirection * (dodgeSpeed * dodgeDuration * 0.74f * (moved - previous)));
        }

    }

    ThroneRoomBoss lockedTarget;

    bool HasTargetFocus => boss != null && (lockedTarget == boss ||
        (duelCamera != null && duelCamera.LockedTarget == boss.transform));

    Vector3 OpponentOffset => boss != null && boss.CombatActive && boss.IsAlive
        ? Vector3.ProjectOnPlane(boss.transform.position - transform.position, Vector3.up)
        : Vector3.zero;

    void UpdateFacing(float dt)
    {
        if (turningSequence == attackSequence)
        {
            float now = actionTurnUsesRealTime ? Time.unscaledTime : Time.time;
            float weight = Mathf.SmoothStep(0f, 1f, (now - actionTurnStarted) / actionTurnDuration);
            transform.rotation = Quaternion.Slerp(actionTurnStart, actionTurnTarget, weight);
            if (weight >= 1f) turningSequence = -1;
            return;
        }

        if (dodgeTimer > 0f || facing.sqrMagnitude < 0.01f || (presentationPose != null &&
            (presentationPose.IsAttacking || presentationPose.IsGuarding ||
             presentationPose.IsDodging || presentationPose.IsReacting))) return;

        Quaternion target = Quaternion.LookRotation(facing);
        transform.rotation = Quaternion.RotateTowards(transform.rotation, target, 780f * dt);
    }

    void TurnForAction(Vector3 direction, float duration, bool useRealTime = false)
    {
        if (direction.sqrMagnitude < 0.01f) return;
        facing = direction.normalized;
        turningSequence = attackSequence;
        actionTurnStart = transform.rotation;
        actionTurnTarget = Quaternion.LookRotation(facing);
        actionTurnDuration = duration;
        actionTurnUsesRealTime = useRealTime;
        actionTurnStarted = useRealTime ? Time.unscaledTime : Time.time;
    }

    void MoveManually(Vector3 input)
    {
        corners = null; corner = 0; pursue = false; clickMoveActive = false;
        if (!IsLocked) lockedTarget = null;
        Vector3 move = CameraRelative(Vector3.ClampMagnitude(input, 1f));
        if (move.sqrMagnitude > 0.001f) facing = move.normalized;
        float speed = presentationPose != null && presentationPose.IsAttacking ? moveSpeed * 0.32f : moveSpeed;
        if (duelCamera != null && duelCamera.IsLocked && boss != null)
        {
            Vector3 toward = Vector3.ProjectOnPlane(boss.transform.position - transform.position, Vector3.up).normalized;
            float advance = Mathf.Clamp01(Vector3.Dot(move, toward));
            speed *= Mathf.Lerp(0.67f, 1f, advance);
        }
        float acceleration = input.sqrMagnitude > 0f ? 26f : 36f;
        if (presentationPose != null && presentationPose.Airborne) acceleration *= 0.35f;
        manualVelocity = Vector3.MoveTowards(manualVelocity, move * speed, acceleration * Time.deltaTime);
        controller.Move(manualVelocity * Time.deltaTime);
    }

    Vector3 CameraRelative(Vector3 input)
    {
        if(duelCamera!=null)return duelCamera.MovementDirection(input);
        if (cameraTransform == null) return input;
        Vector3 forward = cameraTransform.forward;
        Vector3 right = cameraTransform.right;
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();
        return Vector3.ClampMagnitude(forward * input.z + right * input.x, 1f);
    }

    public void FaceMentor(Transform mentor)
    {
        Vector3 forward = -mentor.forward;
        controller.enabled = false;
        transform.position = mentor.position - forward * 3.8f;
        facing = forward;
        transform.rotation = Quaternion.LookRotation(facing);
        controller.enabled = true;
    }

    public void SuspendForAltar()
    {
        manualVelocity = Vector3.zero;
        clickMoveActive=false;lockedTarget=null;dodgeTimer=0f;attackSequence++;
        hitRecoilStarted = -10f;
        StopAllCoroutines();
        if(presentationPose!=null)presentationPose.CancelAttack();
    }

    void ProcessTouchTap()
    {
        if (Input.touchCount != 1)
        {
            touchTapFingerId = -1;
            return;
        }

        Touch touch = Input.GetTouch(0);
        if (touch.phase == TouchPhase.Began)
        {
            touchTapFingerId = touch.fingerId;
            touchTapStart = touch.position;
            return;
        }

        if (touch.fingerId != touchTapFingerId) return;
        if (touch.phase == TouchPhase.Ended)
        {
            if ((touch.position - touchTapStart).sqrMagnitude < 400f)
                HandleScreenClick(touch.position);
            touchTapFingerId = -1;
        }
        else if (touch.phase == TouchPhase.Canceled)
        {
            touchTapFingerId = -1;
        }
    }

    void HandleScreenClick(Vector2 screenPosition)
    {
        if (Camera.main == null || (PointerBlocked != null && PointerBlocked())) return;
        Ray ray = Camera.main.ScreenPointToRay(screenPosition);
        if (!Physics.Raycast(ray, out var hit, 150f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide)) return;
        var enemy = hit.collider.GetComponentInParent<VampireCombatTest.CombatFighter>();
        if (enemy && enemy != Fighter && enemy.Alive) { SelectEnemy(enemy); return; }
        if (InteractClick != null && InteractClick(hit)) return;
        if (!hit.transform.IsChildOf(transform)) Approach(hit.point);
    }

    public void StartLeap()
    {
        if (!CanStartAttack() || presentationPose == null) return;
        if (presentationPose.BeginLeap(Vector3.zero)) { clickMoveActive = false; lockedTarget = null; }
    }

    public void StartDodge()
    {
        Vector3 input=CameraRelative(new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical")));
        Vector3 fallback=boss!=null&&boss.CombatActive?(transform.position-boss.transform.position):facing;
        if (input.sqrMagnitude > 0.01f) DodgeInDirection(input);
        else BeginDodge(fallback, false);
    }

    public void DodgeInDirection(Vector3 direction) => BeginDodge(direction, true);

    void BeginDodge(Vector3 direction, bool turnIntoRoll)
    {
        if ((presentationPose != null && presentationPose.InLeap) || health<=0 || dodgeCooldown>0f || (director!=null&&director.InteractionLocksPlayer)) return;
        hitRecoilStarted = -10f;
        attackSequence++;
        ThroneRoomPresentation pose=GetComponent<ThroneRoomPresentation>();
        if(pose!=null)pose.CancelAttack();
        direction.y=0;
        dodgeDirection=direction.sqrMagnitude>0.01f?direction.normalized:-facing;
        clickMoveActive=false;
        manualVelocity = Vector3.zero;
        parryUntil = -1f;
        dodgeTimer = dodgeDuration;
        dodgeCooldown = dodgeDuration+0.24f;
        invulnerableTimer = 0.34f;
        if (pose != null) pose.PlayDodge(dodgeDirection, dodgeDuration);
        if (turnIntoRoll) TurnForAction(dodgeDirection, dodgeDuration * 0.62f);
    }

    public const int BloodDashCost = 20;
    bool UsesBloodPact => director != null && director.StanceChosen && director.AcceptedPower;

    void BloodMistDash()
    {
        Vector3 direction = CameraRelative(manualOverride ?? new Vector3(Input.GetAxisRaw("Horizontal"), 0f, Input.GetAxisRaw("Vertical")));
        if (direction.sqrMagnitude < .01f) direction = HasTargetFocus ? OpponentOffset : facing;
        TryBloodMist(direction);
    }

    void BloodBurst() { TryBloodBurst(); }

    public bool CanParry => (presentationPose == null || !presentationPose.InLeap) && CanStartAttack() && Time.time >= nextParry && boss != null && boss.CombatActive && boss.IsAlive;
    public bool ParryRaised => Time.time < parryUntil;

    public bool CanFaceToDeflect(Transform attacker)
    {
        if (!attacker) return false;
        Vector3 toward = Vector3.ProjectOnPlane(attacker.position - transform.position, Vector3.up);
        return (HasTargetFocus && attacker == boss.transform) || Vector3.Angle(transform.forward, toward) <= DeflectArc;
    }

    public void StartParry()
    {
        if (!CanParry) return;
        parryUntil = Time.time + 0.22f;
        nextParry = Time.time + 0.65f;
        attackCooldown = 0.34f;
        if (HasTargetFocus) TurnForAction(OpponentOffset, 0.11f, useRealTime: true);
        if (presentationPose != null) presentationPose.PrepareGuard(0.34f);
    }

    public bool DeflectMelee(Transform attacker)
    {
        if (Time.time >= parryUntil || IsDodging || health <= 0 || attacker == null) return false;
        Vector3 toward = Vector3.ProjectOnPlane(attacker.position - transform.position,Vector3.up);
        if (Vector3.Angle(transform.forward, toward) > DeflectArc) return false;
        parryUntil = -1f;
        attackCooldown = 0.08f;
        counterEffectsUntil = Time.time + 1.5f;
        counterEffectsLeft = 2;
        Vector3 contact = presentationPose != null ? presentationPose.GuardContactPoint : transform.position + Vector3.up;
        Vector3 edge = presentationPose != null ? presentationPose.BladeDirection : transform.right;
        var attackPose = attacker.GetComponent<ThroneRoomPresentation>();
        if (presentationPose != null && attackPose != null)
        {
            Vector3 attackingBlade = attackPose.BladePointNear(presentationPose.BladePointNear(contact));
            Vector3 guardBlade = presentationPose.BladePointNear(attackingBlade);
            if ((guardBlade - attackingBlade).sqrMagnitude < 0.36f * 0.36f)
                contact = (guardBlade + attackingBlade) * 0.5f;
        }
        ThroneRoomCombatImpact.Deflect(contact, edge);
        ThroneRoomDuelBurst.ParryRing(contact, toward);
        var deflected = attacker.GetComponent<Room06DuelTarget>();
        if (deflected) deflected.DeflectedByPlayer();
        ChapterCombat.EmitFeedback("guard", contact);
        return true;
    }

    bool CanStartAttack()
    {
        return health>0 && dodgeTimer<=0f && attackCooldown<=0f && (presentationPose==null||(!presentationPose.IsReacting&&!presentationPose.IsDodging)) && (director==null||!director.InteractionLocksPlayer) &&
            (director==null || (director.stage!=ThroneRoomDirector.ChapterStage.FinalDialogue && !director.IsEnding));
    }

    Vector3 AimAttack()
    {
        Vector3 target = HasTargetFocus ? OpponentOffset : Vector3.zero;
        Vector3 heading = target.sqrMagnitude > 0.01f ? target.normalized : facing;
        TurnForAction(heading, 0.14f);
        return heading;
    }

    public void MeleeAttack()
    {
        if (!CanStartAttack())
        {
            if (lastMeleeSequence == attackSequence && attackCooldown > 0f && attackCooldown <= 0.20f
                && presentationPose != null && presentationPose.IsAttacking && !presentationPose.IsReacting)
                bufferedSequence = attackSequence;
            return;
        }
        bufferedSequence = -1;
        attackCooldown=ThroneRoomPresentation.MeleeDuration+0.02f;
        int sequence=++attackSequence;
        lastMeleeSequence = sequence;
        Vector3 heading = AimAttack();
        bool counter = counterEffectsLeft > 0 && Time.time < counterEffectsUntil;
        if (counter) counterEffectsLeft--;
        if (presentationPose != null) presentationPose.PlayHunterAttack(blood: UsesBloodPact, counter: counter);
        ChapterCombat.EmitFeedback("swing", transform.position);
        Vector3 toward = OpponentOffset;
        float distance = toward.magnitude;
        bool aimingAtMentor = distance > 0.01f && Vector3.Angle(heading, toward) <= MeleeArc;
        if (aimingAtMentor && distance <= attackRange + 0.25f)
            boss.PrepareMeleeGuard(ThroneRoomPresentation.MeleeContact);
        Vector3 step = aimingAtMentor && distance <= attackRange + 0.15f
            ? toward.normalized * Mathf.Clamp(distance - 1.18f, 0f, 0.36f)
            : Vector3.zero;
        float turnAngle = Vector3.Angle(transform.forward, heading);
        float stepStart = Mathf.Lerp(0.055f, 0.115f, Mathf.InverseLerp(35f, 160f, turnAngle));
        StartCoroutine(ResolveMeleeStrike(sequence, counter, step, stepStart));
    }

    System.Collections.IEnumerator ResolveMeleeStrike(int sequence, bool counter, Vector3 step, float stepStart)
    {
        float started = Time.time;
        float advanced = 0f;
        do
        {
            yield return null;
            if (sequence != attackSequence || health <= 0) yield break;
            float eased = Mathf.SmoothStep(0f, 1f, (Time.time - started - stepStart) / (0.215f - stepStart));
            if (step.sqrMagnitude > 0f && eased > advanced)
                controller.Move(step * (eased - advanced));
            advanced = eased;
        } while (Time.time - started < ThroneRoomPresentation.MeleeContact);
        if(sequence!=attackSequence||health<=0||boss==null||!boss.IsAlive||!boss.CombatActive)yield break;
        Vector3 delta=boss.transform.position-transform.position;delta.y=0f;
        if(delta.magnitude>attackRange+0.15f || Vector3.Angle(transform.forward,delta)>MeleeArc || !ChapterCombat.VisibleBetween(transform.position,boss.transform.position))yield break;
        Vector3 contact = boss.transform.position + Vector3.up * 1.15f - delta.normalized * 0.38f;
        ThroneRoomPresentation defender = boss.GetComponent<ThroneRoomPresentation>();
        bool silverCounter = counter && director != null && director.StanceChosen && !UsesBloodPact;
        bool hit = boss.TakeDamage(attackDamage + (silverCounter ? 4f : 0f));
        if (!hit && defender != null) contact = defender.GuardContactPoint;
        ThroneRoomCombatImpact.Spawn(contact,hit);
        if(hit)
        {
            if (counter && presentationPose != null) presentationPose.ShowCounterImpact(contact, delta);
            GainBlood(5);
            ChapterCombat.EmitFeedback("hit", contact);
            // A clean hit can flow into the return cut during recovery.
            attackCooldown = Mathf.Min(attackCooldown, 0.29f);
        }
        else
        {
            bufferedSequence = -1;
            hitRecoilDirection = -transform.forward;
            hitRecoilStarted = Time.time;
            hitRecoilDistance = 0.16f;
            if(presentationPose!=null)presentationPose.PlayWeaponDeflection();
        }
    }

    public void RangedAttack()
    {
        if(!CanStartAttack()||rangedCooldown>0f)return;
        attackCooldown=0.56f;
        rangedCooldown=0.82f;
        int sequence=++attackSequence;
        Vector3 heading = AimAttack();
        Vector3 toward = OpponentOffset;
        bool assist = toward.sqrMagnitude > 0.01f && (HasTargetFocus || Vector3.Angle(heading, toward) <= 9f);
        if (presentationPose != null) presentationPose.PlayRangedAttack();
        StartCoroutine(ReleaseSilverBolt(sequence, assist ? boss : null));
    }

    System.Collections.IEnumerator ReleaseSilverBolt(int sequence, ThroneRoomBoss aimedTarget)
    {
        yield return new WaitForSeconds(ThroneRoomPresentation.RangedContact);
        if(sequence!=attackSequence||health<=0)yield break;
        Vector3 start=transform.position+Vector3.up*1.3f+transform.forward*0.55f+transform.right*0.2f;
        Vector3 end = aimedTarget != null && aimedTarget.CombatActive && aimedTarget.IsAlive
            ? aimedTarget.transform.position + Vector3.up * 1.15f : start + transform.forward * 18f;
        GameObject bolt = new GameObject("Silver Hunter Bolt");
        bolt.AddComponent<ThroneRoomSilverBolt>().Launch(start, end, aimedTarget, director, 10f);
    }

    public void TakeDamage(int amount, Transform attacker = null)
    {
        if (IsInvulnerable || health <= 0) return;
        counterEffectsLeft = 0;
        parryUntil = -1f;
        ThroneRoomPresentation presentation=GetComponent<ThroneRoomPresentation>();
        attackSequence++;
        if (attacker == null && boss != null) attacker = boss.transform;
        if(presentation!=null)presentation.PlayDirectionalHit(attacker!=null?attacker.position:transform.position+transform.forward);
        if (attacker != null && amount >= 10)
        {
            hitRecoilDirection = Vector3.ProjectOnPlane(transform.position - attacker.position, Vector3.up).normalized;
            if (hitRecoilDirection.sqrMagnitude < 0.01f) hitRecoilDirection = -transform.forward;
            hitRecoilStarted = Time.time;
            hitRecoilDistance = amount >= 18 ? 0.74f : 0.43f;
        }
        ThroneRoomCombatImpact.Spawn(transform.position+Vector3.up*1.1f, true,amount>=18?1.05f:0.65f);
        health = Mathf.Max(0, health - amount);
        ChapterCombat.CommitPlayerDamage(health, attacker ? attacker.GetComponent<VampireCombatTest.CombatFighter>() : null);
    }

    public void GainBlood(int amount)
    {
        blood = Mathf.Clamp(blood + amount, 0, maxBlood);
    }

    public void RefillBlood(int amount)
    {
        GainBlood(amount);
        if (director != null) director.ShowMessage(Room06Localization.Pick("Blood reserve collected · BP +", "吸收血能储备 · 血能 +") + amount);
    }

    public void ResetForRetry()
    {
        if (presentationPose != null) presentationPose.ResetChapterPose();
        StopAllCoroutines(); Stop(true); counterEffectsLeft = 0; nextParry = 0; parryUntil = -1;
        attackSequence++; attackCooldown = rangedCooldown = bloodBurstCooldown = dodgeCooldown = dodgeTimer = 0;
        invulnerableTimer = 0; hitRecoilStarted = -10; manualVelocity = Vector3.zero;
    }

    public void RepositionForBloodAwakening()
    {
        SuspendForAltar();
        if (presentationPose != null) presentationPose.ResetLeap();
        Teleport(new Vector3(0, 0, 24.5f));
        facing = Vector3.forward; transform.rotation = Quaternion.identity;
        invulnerableTimer = 1.2f;
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
