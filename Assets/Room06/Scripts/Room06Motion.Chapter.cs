using System;
using UnityEngine;
using UnityEngine.AI;
using VampireCombatTest;
using Room06Duel;

public sealed partial class Room06Motion
{
    public Room06Combat ChapterCombat { get; private set; }
    public Room06Story ChapterStory { get; private set; }
    public CombatFighter Fighter { get; private set; }
    public CombatFighter Target => lockedTarget && lockedTarget.IsAlive ? lockedTarget.Fighter : null;
    public bool IsLocked => duelCamera && duelCamera.IsLocked;
    public bool HasPath => corners != null && corner < corners.Length;
    public Vector3 AimPoint => transform.position + facing * 3f;
    public Func<RaycastHit, bool> InteractClick;
    public Func<bool> InputBlocked, PointerBlocked;
    public ThroneRoomPresentation Presentation => presentationPose;
    public bool IsAirborne => presentationPose != null && presentationPose.Airborne;
    public float RangedCooldown => Mathf.Max(0, rangedCooldown);
    public float ParryCooldown => Mathf.Max(0, nextParry - Time.time);
    public float BurstCooldown => Mathf.Max(0, bloodBurstCooldown);
    public int CounterCharges => Time.time < counterEffectsUntil ? counterEffectsLeft : 0;
    public bool NativeBusy => IsDodging || (presentationPose && (presentationPose.IsReacting || presentationPose.IsAttacking || presentationPose.InLeap));
    Vector3? manualOverride;
    Vector3[] corners;
    int corner;
    float pathRebuildAt;
    bool pursue;
    NavMeshPath chapterPath;

    public void Bind(CombatFighter hero, CombatArena arena, Camera camera, Room06Combat combat, Room06Story story)
    {
        Fighter = hero; ChapterCombat = combat; ChapterStory = story;
        director = combat.Context;
        cameraTransform = camera ? camera.transform : null;
        duelCamera = camera ? camera.GetComponent<Room06Camera>() : null;
        controller = GetComponent<CharacterController>();
        presentationPose = GetComponent<ThroneRoomPresentation>();
        if (presentationPose) presentationPose.BindChapter(director, false);
        chapterPath = new NavMeshPath();
        Fighter.enabled = false;
        if (Fighter.motion) Fighter.motion.enabled = false;
        if (Fighter.weapon) Fighter.weapon.enabled = false;
        Fighter.IncomingDamageOverride = ReceiveAttack;
    }

    // Test and accessibility entry uses exactly the same camera-relative movement pipeline.
    public void SetManualInput(Vector3? input) { manualOverride = input; }
    public void Stop(bool clearTarget = false)
    {
        corners = null; corner = 0; clickMoveActive = false; pursue = false; manualVelocity = Vector3.zero;
        if (clearTarget) { lockedTarget = null; if (Fighter) Fighter.target = null; }
    }
    public void Teleport(Vector3 position)
    {
        Stop(true);
        bool active = controller && controller.enabled;
        if (active) controller.enabled = false;
        transform.position = position;
        if (active) controller.enabled = true;
        Physics.SyncTransforms();
    }
    public bool Approach(Vector3 point)
    {
        if (!Fighter || !Fighter.Alive || NativeBusy || (InputBlocked != null && InputBlocked())) return false;
        Stop(true); return Route(point);
    }
    bool Route(Vector3 point)
    {
        if (chapterPath == null) chapterPath = new NavMeshPath();
        if (!NavMesh.SamplePosition(transform.position, out var start, 1f, NavMesh.AllAreas) ||
            !NavMesh.SamplePosition(point, out var end, 1.5f, NavMesh.AllAreas) ||
            !NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, chapterPath) ||
            chapterPath.status == NavMeshPathStatus.PathInvalid) return false;
        corners = chapterPath.corners; corner = 1; clickMoveActive = true;
        return chapterPath.status == NavMeshPathStatus.PathComplete;
    }
    public void SelectEnemy(CombatFighter selected, bool chase = true)
    {
        Stop(); lockedTarget = selected && selected.Alive ? selected.GetComponent<Room06DuelTarget>() : null;
        Fighter.target = selected; pursue = chase && lockedTarget;
        if (lockedTarget) { facing = Vector3.ProjectOnPlane(lockedTarget.transform.position - transform.position, Vector3.up).normalized; pathRebuildAt = 0; }
    }
    void FollowChapterPath(float dt)
    {
        if (pursue && lockedTarget && lockedTarget.IsAlive)
        {
            Vector3 offset = Vector3.ProjectOnPlane(lockedTarget.transform.position - transform.position, Vector3.up);
            if (offset.magnitude < attackRange * .8f && ChapterCombat.VisibleBetween(transform.position, lockedTarget.transform.position))
            { corners = null; facing = offset.normalized; return; }
            if (Time.time >= pathRebuildAt)
            { Route(lockedTarget.transform.position - offset.normalized * 1.15f); pathRebuildAt = Time.time + .3f; }
        }
        while (HasPath && Vector3.ProjectOnPlane(corners[corner] - transform.position, Vector3.up).magnitude < .2f) corner++;
        if (!HasPath) return;
        Vector3 step = Vector3.ProjectOnPlane(corners[corner] - transform.position, Vector3.up);
        facing = step.normalized;
        float speed = moveSpeed * (presentationPose && presentationPose.IsAttacking ? .32f : 1f);
        controller.Move(Vector3.ClampMagnitude(step, speed * dt));
    }
    public bool Request(CombatCommand command)
    {
        if (!CanStartAttack()) return false;
        switch (command)
        {
            case CombatCommand.Light: MeleeAttack(); return true;
            case CombatCommand.Special: RangedAttack(); return true;
            case CombatCommand.Guard: StartParry(); return ParryRaised;
            case CombatCommand.Roll: StartDodge(); return IsDodging;
            default: return false;
        }
    }
    bool ReceiveAttack(CombatFighter attacker, float amount, bool heavy, bool unblockable)
    {
        if (IsInvulnerable || health <= 0 || ChapterCombat.InputBlocked) return false;
        if (!unblockable && attacker && DeflectMelee(attacker.transform)) return false;
        TakeDamage(Mathf.CeilToInt(amount), attacker ? attacker.transform : null);
        return true;
    }
    public bool TryBloodMist(Vector3 direction)
    {
        if (!ChapterCombat || health <= 0 || IsDodging || (director != null && director.InteractionLocksPlayer) ||
            (presentationPose && (presentationPose.IsReacting || presentationPose.InLeap))) return false;
        direction.y = 0; if (direction.sqrMagnitude < .01f) direction = facing;
        if (!ChapterCombat.ResolveBloodMist(direction.normalized)) return false;
        attackSequence++; bufferedSequence = -1; parryUntil = -1; Stop();
        if (presentationPose) presentationPose.CancelAttack();
        facing = direction.normalized; invulnerableTimer = .16f;
        return true;
    }
    public bool TryBloodBurst()
    {
        if (!ChapterCombat || !ChapterCombat.CameraEncounterActive || !CanStartAttack() ||
            (presentationPose && presentationPose.IsAttacking) || bloodBurstCooldown > 0) return false;
        int cost = ChapterStory.BloodBurstCost;
        if (blood < cost) { director.ShowMessage(Room06Localization.Pick("Not enough BP for Blood Burst.", "血能不足，无法施放血潮。")); return false; }
        bool empowered = UsesBloodPact;
        blood -= cost; bloodBurstCooldown = 4.5f;
        int corruption = empowered ? 15 : 12;
        director.AddPendingCorruption(corruption);
        ThroneRoomDuelBurst.GroundWave(transform.position, new Color(1f,.09f,.28f,1.55f), 6.8f,.39f);
        if (empowered) ThroneRoomDuelBurst.GroundWave(transform.position,new Color(1f,.48f,.24f,1.14f),4.4f,.29f);
        foreach (var enemy in ChapterCombat.Enemies)
        {
            if (!enemy || !enemy.Alive || HorizontalDistance(transform.position, enemy.transform.position) > 7f ||
                !ChapterCombat.VisibleBetween(transform.position, enemy.transform.position)) continue;
            var target = enemy.GetComponent<Room06DuelTarget>();
            if (target) target.TakeDamage(empowered ? 42f : 34f);
        }
        ChapterCombat.EmitFeedback("blood", transform.position);
        director.ShowMessage(Room06Localization.Pick("Blood Burst · BP −25", "血潮 · 血能 −25"));
        return true;
    }
}
