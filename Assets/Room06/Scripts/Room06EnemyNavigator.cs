using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using VampireCombatTest;

// Chapter rooms require paths around walls. Only the Free state is owned here;
// the imported fighter still owns every strike, hit reaction, guard and death.
[DefaultExecutionOrder(-10)]
public sealed class Room06EnemyNavigator : MonoBehaviour
{
    public CombatFighter Fighter { get; private set; }
    public bool OwnDecisions { get; set; }
    public Vector3 Destination { get; set; }
    public bool HoldPosition { get; set; }
    public bool HasPath => corners != null && corner < corners.Length;
    public float Speed = 2.65f;
    public float StopDistance = 1.02f;
    Room06Combat combat;
    Vector3[] corners;
    int corner, sequence;
    float repathAt, decisionAt, windupAt, recoverAt;
    AttackDefinition prepared;
    NavMeshPath path;
    Vector3 travelVelocity, recoil;
    float recoilUntil;
    readonly Dictionary<string, float> cooldowns = new Dictionary<string, float>();

    void Awake()
    {
        // NavMeshPath allocates an engine-side object, so Unity forbids creating
        // it in a MonoBehaviour field initializer / constructor.
        path = new NavMeshPath();
    }

    public void Bind(Room06Combat owner, CombatFighter actor)
    {
        if (path == null) path = new NavMeshPath();
        combat = owner;
        Fighter = actor;
        Destination = actor.transform.position;
        decisionAt = Time.time + .55f;
        Speed = actor.beast ? 2.9f : 2.65f;
        StopDistance = actor.beast ? 1.02f : .8f;
        if (actor.beast) actor.beast.autonomous = false;
        actor.AttackStarted += OnAttack;
        actor.Damaged += OnDamaged;
    }

    void OnDamaged(CombatFighter attacker, float damage)
    {
        if (!attacker || !Fighter || !Fighter.Alive) return;
        recoil = Flat(transform.position - attacker.transform.position).normalized;
        recoilUntil = Time.time + .13f;
        travelVelocity = Vector3.zero;
        // Preserve the source hit clip while orienting its backward flinch to the actual blow.
        if (recoil.sqrMagnitude > .01f && !Fighter.beast)
            transform.rotation = Quaternion.LookRotation(-recoil);
    }

    void OnAttack(AttackDefinition attack)
    {
        // A readable pause remains after the imported contact animation ends.
        recoverAt = Time.time + Fighter.motion.Duration + (Fighter.beast ? .42f : .28f);
    }

    public bool BeginAttack(AttackDefinition attack)
    {
        if (!Fighter || !Fighter.Alive || combat.InputBlocked || !combat.Fighter.Alive ||
            Time.time < Fighter.ChapterStunUntil || Fighter.State != CombatState.Free) return false;
        prepared = null;
        Fighter.hasControl = true;
        Fighter.moveInput = Vector3.zero;
        Fighter.target = combat.Fighter;
        Fighter.BeginAttack(attack);
        return true;
    }

    void Update()
    {
        if (!Fighter || !combat) return;
        if (!Fighter.Alive || !combat.Fighter.Alive || combat.InputBlocked || Time.deltaTime <= 0)
        { Fighter.moveInput = Vector3.zero; return; }
        if (Time.time < recoilUntil && Fighter.body && Fighter.body.enabled)
            Fighter.body.Move(recoil * (1.25f * Time.deltaTime));
        if (Time.time < Fighter.ChapterStunUntil)
        {
            prepared = null;
            decisionAt = Mathf.Max(decisionAt, Fighter.ChapterStunUntil + .18f);
            return;
        }
        if (Fighter.State != CombatState.Free)
        { prepared = null; return; }
        // Combat.Update enables actors before this component. Skip only the
        // upstream straight-line idle policy, without freezing its animation graph.
        Fighter.hasControl = false;
        Fighter.target = combat.Fighter;
        if (!OwnDecisions) Think();
        if (Fighter.State != CombatState.Free) return;
        MoveAlongPath();
    }

    void Think()
    {
        var hero = combat.Fighter;
        Vector3 offset = Flat(hero.transform.position - transform.position);
        float distance = offset.magnitude;
        var arena = Fighter.arena;
        bool visible = arena.Visible(Fighter, hero);
        bool otherAttacking = arena.OtherAttacking(Fighter);
        HoldPosition = Time.time < recoverAt;
        Destination = hero.transform.position;
        if (otherAttacking)
        {
            // Separated approach points prevent a wall of actors in doorways.
            float angle = (sequence + transform.GetSiblingIndex() * 2.4f) * 2.39f;
            Destination += new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * 2.35f;
        }
        if (prepared != null)
        {
            HoldPosition = true;
            Face(offset);
            if (Time.time < windupAt) return;
            var chosen = prepared;
            prepared = null;
            if (visible && distance <= chosen.reach + .22f && !otherAttacking)
            {
                cooldowns[chosen.id] = Time.time + chosen.cooldown;
                BeginAttack(chosen);
            }
            else decisionAt = Time.time + .22f;
            return;
        }
        if (HoldPosition || !visible || otherAttacking || Time.time < decisionAt) return;
        AttackDefinition selected = null;
        for (int i = 0; i < Fighter.attacks.Length; ++i)
        {
            var candidate = Fighter.attacks[(i + sequence) % Fighter.attacks.Length];
            // The thrall's authored 1.1m reach is an AI envelope, not guaranteed
            // fist contact. Commit our stationary anticipation inside that range
            // so the unmodified bone sweep reaches a stationary hunter. A hunter
            // moving away during the wind-up can still make the strike miss.
            float engageRange = Fighter.beast ? candidate.reach : Mathf.Min(candidate.reach, .85f);
            if (distance <= engageRange &&
                (!cooldowns.TryGetValue(candidate.id, out float until) || Time.time >= until))
            { selected = candidate; break; }
        }
        if (selected == null || !arena.TryAttackTurn(Fighter)) return;
        sequence++;
        // Original thrall attack 0 contacts early; this extra anticipation is
        // independent of that source clip and leaves beginners time to respond.
        prepared = selected;
        windupAt = Time.time + (selected.id == "beast-pounce" ? .65f : .32f);
        decisionAt = windupAt + .55f;
        HoldPosition = true;
        Room06CombatEffect.Ring(transform.position, selected.reach,
            new Color(1f, .35f, .12f), windupAt - Time.time);
        Face(offset);
    }

    void MoveAlongPath()
    {
        Vector3 direction = Vector3.zero;
        float remaining = Flat(Destination - transform.position).magnitude;
        bool visible = Fighter.arena.Visible(Fighter, combat.Fighter);
        if (!HoldPosition && (remaining > StopDistance || !visible))
        {
            if (Time.time >= repathAt)
            {
                repathAt = Time.time + .24f;
                corners = null;
                if (path != null && NavMesh.SamplePosition(transform.position, out var start, 1f, NavMesh.AllAreas) &&
                    NavMesh.SamplePosition(Destination, out var end, 1.5f, NavMesh.AllAreas) &&
                    NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path) &&
                    path.status != NavMeshPathStatus.PathInvalid)
                { corners = path.corners; corner = 1; }
            }
            while (HasPath && Flat(corners[corner] - transform.position).magnitude < .24f) corner++;
            if (HasPath) direction = Flat(corners[corner] - transform.position).normalized;
        }
        Fighter.moveInput = direction;
        if (direction.sqrMagnitude > .01f) Face(direction);
        travelVelocity = Vector3.MoveTowards(travelVelocity, direction * Speed, 22f * Time.deltaTime);
        if (HoldPosition) travelVelocity = Vector3.zero;
        if (Fighter.body && Fighter.body.enabled)
            Fighter.body.Move((travelVelocity + Vector3.down * 8f) * Time.deltaTime);
        string clip = direction.sqrMagnitude > .01f ? Fighter.walk : Fighter.idle;
        if (!Fighter.beast && direction.sqrMagnitude > .01f && remaining > 3f) clip = Fighter.run;
        if (Fighter.beast) clip = direction.sqrMagnitude > .01f ? "Walk2_Action" : "Idle1_Action";
        // Repath corners / moving targets can alternate walking and idle every
        // frame near StopDistance. Starting another fade before the previous one
        // settles keeps all old mixer slots alive. Coalesce those visual requests
        // into the latest intent; movement itself remains responsive every frame.
        if (Fighter.motion.Key != clip && !Fighter.motion.IsBlending)
            Fighter.motion.Play(clip, .2f);
    }

    void Face(Vector3 direction)
    {
        if (direction.sqrMagnitude > .001f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(direction), 720f * Time.deltaTime);
    }
    static Vector3 Flat(Vector3 value) => new Vector3(value.x, 0, value.z);
}
