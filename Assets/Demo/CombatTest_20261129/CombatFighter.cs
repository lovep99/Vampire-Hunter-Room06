using System;
using System.Collections.Generic;
using UnityEngine;

namespace VampireCombatTest
{
    [Serializable] public sealed class StrikeWindow
    {
        [Range(0,1)] public float from = .25f, to = .55f;
        public HumanBodyBones limb = HumanBodyBones.RightHand;
        public Transform contact; // Generic skeleton contact, otherwise Humanoid limb.
    }
    [Serializable] public sealed class AttackDefinition
    {
        public string id, motion;
        [Range(0,1)] public float from, to = 1;
        public float speed = 1, cost = 10, damage = 15, recovery = .75f, cooldown;
        public bool heavy, unblockable;
        public float reach = 1.7f;
        public StrikeWindow[] windows = { new StrikeWindow() };
        public Vector2[] cancelWindows = new Vector2[0];
    }
    public enum CombatState { Free, Draw, Sheathe, Attack, Recovery, Guard, Roll, Hurt, Dead, Intro }
    public enum CombatCommand { None=0, Light=1, Special=3, Guard=4, Roll=5, Equip=6 }
    public enum GuardStyle { Held, LegacyTimed }
    public enum GuardStage { None, Raise, Hold, Push, Return, Lower }

    public sealed class CombatFighter : MonoBehaviour
    {
        public bool player;
        [Range(0,2)] public int kind;
        public string label;
        public CombatMotion motion;
        public CombatWeapon weapon;
        public CharacterController body;
        public AttackDefinition[] attacks;
        public string idle = "zombie idle", walk = "walking", run = "zombie running";
        public string hit = "zombie reaction hit", stagger = "zombie stumbling", death = "Death";
        public string intro;
        public float maxHealth = 70, health, stamina = 100;
        public CombatArena arena;
        public CombatState State { get; private set; }
        public AttackDefinition Attack { get; private set; }
        public Vector3 moveInput;
        public bool sprint;
        public CombatFighter target;
        public int HitsDealt { get; private set; }
        public int Blocks { get; private set; }
        public int ActionsStarted { get; private set; }
        public float LastDamageAt { get; private set; } = -100;
        public string Notice { get; private set; }
        public float NoticeUntil { get; private set; }
        public bool Alive => State != CombatState.Dead && health > 0;
        public bool RollingInvulnerable => State == CombatState.Roll && motion.Phase >= .15f && motion.Phase <= .62f;
        public const float GuardDuration = .60f;
        public const float RollPlaybackSpeed = 1.25f;
        public GuardStyle guardStyle = GuardStyle.Held;
        public GuardStage GuardPhase { get; private set; }
        public bool GuardHeld { get; private set; }
        public bool GuardExhausted { get; private set; }
        public const float GuardDrain = 5f, GuardImpactCost = 18f, GuardMoveSpeed = 1.15f;
        public const float GuardReadySource = .36f, GuardPushSource = .62f;
        public bool GuardActive => State == CombatState.Guard && (guardStyle == GuardStyle.LegacyTimed
            ? guardCharge && clock >= .10f && clock <= .40f
            : GuardHeld && stamina > 0 && (GuardPhase == GuardStage.Hold || GuardPhase == GuardStage.Push || GuardPhase == GuardStage.Return));
        Vector3 guardMoveVelocity;
        public float GuardMovementSpeed => guardMoveVelocity.magnitude;
        public float SpecialRemaining => Mathf.Max(0, specialUntil - Time.time);
        public float AttackPhase => motion.Phase;
        public bool SteeringAttack => player && State == CombatState.Attack && Attack != null && (IsNormal(Attack) || Attack.id == "special");
        public bool SteeringCombo => SteeringAttack && Attack.id == "special";
        public const float AttackTurnSpeed = 480f;
        public const float ComboTurnSpeed = AttackTurnSpeed;
        public const float AttackMoveSpeed = .92f; // 40% of walking, shared cap for walk/run attacks.
        Vector3 attackMoveVelocity;
        public float AttackMovementSpeed => attackMoveVelocity.magnitude;
        CombatCommand queued;
        float queuedUntil, clock, lastSpend = -100, guardUntil, dodgeUntil, specialUntil;
        float velocity, hurtLockUntil, nextDecision, previousPhase, retreatUntil;
        Vector3 desiredFacing, rollDirection, oldBase, oldTip, travelDirection;
        bool guardCharge, hasTrace;
        float corpseFloor;
        static readonly HumanBodyBones[] GroundBones = { HumanBodyBones.Head, HumanBodyBones.Hips,
            HumanBodyBones.LeftHand, HumanBodyBones.RightHand, HumanBodyBones.LeftFoot, HumanBodyBones.RightFoot,
            HumanBodyBones.LeftLowerLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.LeftUpperArm, HumanBodyBones.RightUpperArm };
        int windowIndex = -1, attackEpoch;
        int normalNext;
        float normalUntil;
        readonly HashSet<CombatFighter> struck = new HashSet<CombatFighter>();
        readonly Dictionary<string,float> enemyCooldowns = new Dictionary<string,float>();
        public bool hasControl = true;
        public BloodBeastBrain beast;
        // Optional chapter integration. The combat lab leaves these callbacks unset.
        public Func<bool> IgnoreIncomingDamage;
        public Func<CombatFighter, float, bool, bool, bool> IncomingDamageOverride;
        public Func<float, float> OutgoingDamage;
        public event Action<CombatFighter, float> Damaged;
        public event Action<CombatFighter> Defeated;
        public event Action<CombatFighter> HitConfirmed;
        public event Action<AttackDefinition> AttackStarted;
        public event Action RollStarted;
        public bool ChapterAction { get; private set; }
        public float ChapterStunUntil;
        // External Animator ownership: these data-only operations never start a Playable.
        public void CommitExternalHealth(float hp, CombatFighter attacker = null)
        {
            bool wasAlive = Alive;
            float previous = health;
            health = Mathf.Clamp(hp, 0, maxHealth);
            if (health < previous) { LastDamageAt = Time.time; Damaged?.Invoke(attacker, previous - health); }
            if (wasAlive && health <= 0)
            {
                State = CombatState.Dead; ChapterAction = false; hasControl = false;
                if (body) body.enabled = false;
                Defeated?.Invoke(this);
            }
        }
        public void ReviveExternal(Vector3 position, float hp, float maximum)
        {
            maxHealth = maximum; health = hp; State = CombatState.Free;
            ChapterAction = false; hasControl = true; ChapterStunUntil = 0;
            Teleport(position); if (body) body.enabled = true;
        }
        public bool ReadyForChapterAction => Alive && !ChapterAction && !GuardHeld &&
            (State == CombatState.Free || State == CombatState.Recovery || CanCancel());

        public bool BeginChapterAction(string animation, float duration)
        {
            if (!ReadyForChapterAction) return false;
            Interrupt(); queued = CombatCommand.None; moveInput = Vector3.zero;
            ChapterAction = true; hasControl = false; State = CombatState.Intro;
            motion.Play(animation, .09f, 0, 1, motion.Length(animation) / Mathf.Max(.08f, duration), false);
            return true;
        }

        public void EndChapterAction()
        {
            ChapterAction = false; hasControl = true;
            if (Alive) SetFree();
        }

        public void ContinueChapterAction()
        {
            if (!Alive) return;
            ChapterAction = true; hasControl = false; moveInput = Vector3.zero;
        }

        public void Teleport(Vector3 position)
        {
            bool active = body && body.enabled;
            if (active) body.enabled = false;
            transform.position = position;
            if (active) body.enabled = true;
        }

        public void MoveChapter(Vector3 position, bool passActors)
        {
            if (!ChapterAction) return;
            if (passActors) Teleport(position);
            else if (body && body.enabled) body.Move(position - transform.position);
        }

        public void Revive(Vector3 position, float hp, float maximum)
        {
            maxHealth = maximum; health = Mathf.Clamp(hp, 1, maximum); stamina = 100;
            ChapterAction = false; hasControl = true; ChapterStunUntil = 0;
            queued = CombatCommand.None; GuardHeld = GuardExhausted = false;
            dodgeUntil = specialUntil = guardUntil = hurtLockUntil = nextDecision = 0;
            moveInput = Vector3.zero; SetFree();
            if (body) body.enabled = true;
            Teleport(position);
        }

        public void Gesture(string key, float blend=.22f, float from=0, float to=1, float rate=1)
        {
            if(!Alive)return; Interrupt(); queued=CombatCommand.None; State=CombatState.Intro; clock=0; moveInput=Vector3.zero;
            motion.Play(key,blend,from,to,rate,false);
        }

        void Start()
        {
            health = maxHealth;
            motion.Initialize();
            if (!string.IsNullOrEmpty(intro))
            {
                State = CombatState.Intro; motion.Play(intro, .05f);
            }
            else SetFree();
        }

        public void Tell(string message)
        { Notice = message; NoticeUntil = Time.time + 1.2f; }

        public bool Request(CombatCommand command)
        {
            if (!Alive || !hasControl || State == CombatState.Intro) return false;
            if (guardStyle == GuardStyle.Held && GuardHeld &&
                (command == CombatCommand.Light || command == CombatCommand.Special || command == CombatCommand.Equip)) return false;
            if (command == CombatCommand.Guard && guardStyle == GuardStyle.Held && (!GuardHeld || GuardExhausted)) return false;
            if (ReadyFor(command))
            {
                queued = CombatCommand.None;
                return StartCommand(command);
            }
            queued = command;
            float buffer = command == CombatCommand.Light && IsNormal(Attack) ? Mathf.Max(.65f,motion.Duration*(1-motion.Phase)+.1f) : .25f;
            if(command==CombatCommand.Light && State==CombatState.Recovery)
                buffer=Mathf.Max(buffer,motion.Duration*(1-motion.Phase)+.1f);
            queuedUntil = Time.time + buffer;
            return false;
        }

        static bool IsNormal(AttackDefinition definition) => definition!=null && (definition.id=="light0" || definition.id=="light1");
        bool ReadyFor(CombatCommand command)
        {
            if (State == CombatState.Guard && guardStyle == GuardStyle.Held) return command == CombatCommand.Roll;
            if(State==CombatState.Free)return true;
            if(State==CombatState.Recovery)return command!=CombatCommand.Light || Time.time<=normalUntil;
            if(command==CombatCommand.Light && IsNormal(Attack))return motion.Finished;
            return CanCancel();
        }

        public bool CanCancel()
        {
            if (State != CombatState.Attack || Attack == null) return false;
            foreach (var strike in Attack.windows)
                if (motion.Phase >= strike.from && motion.Phase <= strike.to) return false;
            foreach (var w in Attack.cancelWindows)
                if (motion.Phase >= w.x && motion.Phase <= w.y) return true;
            return motion.Phase >= Attack.recovery;
        }

        bool Spend(float cost)
        {
            if (!player) return true;
            if (stamina + .001f < cost) { Tell("Not enough stamina"); return false; }
            stamina -= cost; lastSpend = Time.time; return true;
        }

        bool StartCommand(CombatCommand command)
        {
            if (player && weapon && !weapon.equipped && command != CombatCommand.Equip && command != CombatCommand.Roll)
            {
                State = CombatState.Draw; clock = 0;
                motion.Play("Mixamo Draw Sword"); queued = command;
                queuedUntil = Time.time + motion.Duration + .3f; return true;
            }
            if (command == CombatCommand.Equip)
            {
                if (!weapon) return false;
                if (weapon.equipped && arena.HasThreat(7)) { Tell("Enemies nearby"); return false; }
                Interrupt(); clock = 0;
                State = weapon.equipped ? CombatState.Sheathe : CombatState.Draw;
                motion.Play(weapon.equipped ? "Mixamo Sheathe Sword" : "Mixamo Draw Sword");
                ActionsStarted++; return true;
            }
            if (command == CombatCommand.Guard)
            {
                if (guardStyle == GuardStyle.Held) return BeginHeldGuard();
                if (Time.time < guardUntil || !Spend(8)) return false;
                Interrupt(); State = CombatState.Guard; clock = 0; guardCharge = true;
                guardUntil = Time.time + .78f; FaceTarget();
                motion.Play("Sword Block", .07f, 0, 1, motion.Length("Sword Block") / GuardDuration); ActionsStarted++; return true;
            }
            if (command == CombatCommand.Roll)
            {
                if (Time.time < dodgeUntil || !Spend(20)) return false;
                rollDirection = moveInput.sqrMagnitude > .01f ? moveInput.normalized : -transform.forward;
                Interrupt(); State = CombatState.Roll; clock = 0; dodgeUntil = Time.time + .85f;
                // The existing roll is a forward roll. Face its actual travel direction.
                desiredFacing = rollDirection;
                motion.Play("Roll", .09f, 0, 1, RollPlaybackSpeed); ActionsStarted++; RollStarted?.Invoke(); return true;
            }
            if (command != CombatCommand.Light && command != CombatCommand.Special) return false;
            if(command==CombatCommand.Light && Time.time>normalUntil)normalNext=0;
            string id = command == CombatCommand.Light ? "light"+normalNext : "special";
            var definition = Array.Find(attacks, a => a.id == id);
            if (definition == null) definition = Array.Find(attacks, a => a.id == "light0");
            if (definition == null) return false;
            if (command == CombatCommand.Special && Time.time < specialUntil) return false;
            if (!Spend(definition.cost)) return false;
            if (command == CombatCommand.Special) specialUntil = Time.time + definition.cooldown;
            BeginAttack(definition);
            return true;
        }

        public void BeginAttack(AttackDefinition definition)
        {
            bool normal=player && IsNormal(definition);
            bool continuingAim=SteeringAttack;
            Vector3 carriedMove = State==CombatState.Attack ? attackMoveVelocity : travelDirection*velocity;
            Interrupt(normal);
            if(player)attackMoveVelocity=carriedMove; Attack = definition; State = CombatState.Attack; clock = 0;
            // Both normal cuts and R follow the mouse. A queued cut retains the current aim.
            if(player && (normal || definition.id=="special"))
                desiredFacing=continuingAim ? arena.ComboAimDirection : arena.BeginComboAim();
            else FaceTarget();
            motion.Play(definition.motion, .08f, definition.from, definition.to, definition.speed);
            if(normal){normalNext=definition.id=="light0"?1:0;normalUntil=Time.time+motion.Duration+.65f;}
            previousPhase = 0; ActionsStarted++;
            if(beast)beast.AttackBegan(definition);
            AttackStarted?.Invoke(definition);
        }

        void FaceTarget()
        {
            var focus = target && target.Alive ? target : arena ? arena.Assist(this) : null;
            Vector3 direction = focus ? focus.transform.position - transform.position : transform.forward;
            direction.y = 0;
            desiredFacing = direction.sqrMagnitude > .01f ? direction.normalized : transform.forward;
        }

        void Interrupt(bool preserveNormal=false)
        {
            if(!preserveNormal){normalNext=0;normalUntil=0;}
            velocity = 0; attackMoveVelocity=Vector3.zero; attackEpoch++; Attack = null; hasTrace = false; windowIndex = -1;
            struck.Clear(); guardCharge = false;
            GuardPhase = GuardStage.None; guardMoveVelocity = Vector3.zero;
            if (motion) motion.ClearGuardLocomotion();
        }

        public void SetGuardHeld(bool held)
        {
            GuardHeld = held;
            if (!held)
            {
                GuardExhausted = false;
                if (queued == CombatCommand.Guard) queued = CombatCommand.None;
            }
        }

        bool BeginHeldGuard()
        {
            if (!GuardHeld || GuardExhausted || stamina <= 0) return false;
            var carried = State == CombatState.Attack ? attackMoveVelocity : travelDirection * velocity;
            Interrupt(); queued = CombatCommand.None; State = CombatState.Guard; clock = 0;
            guardMoveVelocity = Vector3.ClampMagnitude(carried, GuardMoveSpeed);
            GuardPhase = GuardStage.Raise; lastSpend = Time.time; ActionsStarted++;
            PlayGuardRange(0, GuardReadySource, .18f, .07f);
            return true;
        }

        void PlayGuardRange(float from, float to, float duration, float blend = .045f)
        { motion.Play("Sword Block", blend, from, to, motion.Length("Sword Block") * Mathf.Abs(to-from) / duration, false); }

        void HoldGuard()
        { GuardPhase = GuardStage.Hold; motion.Hold("Sword Block", GuardReadySource, .045f); }

        void LowerGuard(bool exhausted = false)
        {
            if (GuardPhase == GuardStage.Lower) return;
            if (exhausted) { GuardExhausted = true; Tell("Guard exhausted"); }
            float from = motion.SourcePhase;
            GuardPhase = GuardStage.Lower;
            if (from < .008f) FinishHeldGuard();
            else PlayGuardRange(from, 0, .20f, .06f);
        }

        void FinishHeldGuard()
        {
            var carried = guardMoveVelocity; SetFree(); velocity = carried.magnitude;
            if (velocity > .01f) travelDirection = carried.normalized;
        }

        void TickHeldGuard()
        {
            lastSpend = Time.time;
            if (GuardPhase != GuardStage.Lower)
            {
                stamina = Mathf.Max(0, stamina - GuardDrain * Time.deltaTime);
                if (!GuardHeld || stamina <= 0) LowerGuard(stamina <= 0);
            }
            if (State != CombatState.Guard) return;
            var goal = Vector3.ClampMagnitude(moveInput, 1) * GuardMoveSpeed;
            guardMoveVelocity = Vector3.MoveTowards(guardMoveVelocity, goal, 12 * Time.deltaTime);
            Move(guardMoveVelocity);
            var direction = target && target.Alive ? target.transform.position-transform.position : arena.ComboAimDirection;
            Turn(direction, 480);
            motion.GuardLocomotion(guardMoveVelocity.magnitude, Vector3.Dot(guardMoveVelocity, transform.forward), Time.deltaTime);
            if (!motion.Finished) return;
            if (GuardPhase == GuardStage.Raise || GuardPhase == GuardStage.Return) HoldGuard();
            else if (GuardPhase == GuardStage.Push)
            { GuardPhase = GuardStage.Return; PlayGuardRange(GuardPushSource, GuardReadySource, .17f); }
            else if (GuardPhase == GuardStage.Lower) FinishHeldGuard();
        }
        void SetFree(bool preserveNormal=false)
        {
            Interrupt(preserveNormal); State = CombatState.Free; clock = 0;
            string key = player ? weapon.equipped ? "Sword Stance" : "Idle" : beast ? beast.Locomotion(0) : idle;
            if (motion.Key != key) motion.Play(key, .15f);
        }

        void Update()
        {
            if (!arena || arena.Paused || !hasControl || Time.deltaTime <= 0) return;
            clock += Time.deltaTime;
            if (!Alive) return;
            if (Time.time < ChapterStunUntil) { moveInput = Vector3.zero; return; }
            if (player && !(State == CombatState.Guard && guardStyle == GuardStyle.Held) && Time.time - lastSpend >= .7f)
                stamina = Mathf.Min(100, stamina + 25 * Time.deltaTime);
            if (!player) { if(beast)beast.Think(); else Think(); }
            if(beast)beast.TickMotion(Time.deltaTime);
            if (player && guardStyle == GuardStyle.Held && GuardHeld && !GuardExhausted && stamina > 0 &&
                State != CombatState.Guard && ReadyFor(CombatCommand.Guard)) Request(CombatCommand.Guard);
            if (queued != CombatCommand.None && Time.time > queuedUntil) queued = CombatCommand.None;
            if (queued != CombatCommand.None && ReadyFor(queued))
            {
                var command = queued; queued = CombatCommand.None;
                Request(command);
            }
            if (State == CombatState.Draw || State == CombatState.Sheathe)
            {
                if (motion.Finished)
                { weapon.equipped = State == CombatState.Draw; SetFree(); }
            }
            else if (State == CombatState.Guard)
            {
                if (guardStyle == GuardStyle.Held) TickHeldGuard();
                else
                {
                    Turn(desiredFacing, 700);
                    if (clock >= GuardDuration && motion.Finished) SetFree();
                }
            }
            else if (State == CombatState.Roll)
            {
                Turn(desiredFacing, 1000);
                float phase = motion.Phase;
                if (phase > .08f && phase < .78f) Move(rollDirection * (2.2f / Mathf.Max(.1f, motion.Duration * .7f)));
                if (motion.Finished) SetFree();
            }
            else if (State == CombatState.Attack)
            {
                if(player)
                {
                    Vector3 goal=Vector3.ClampMagnitude(moveInput,1)*AttackMoveSpeed;
                    float acceleration=attackMoveVelocity.magnitude>goal.magnitude?24f:12f;
                    attackMoveVelocity=Vector3.MoveTowards(attackMoveVelocity,goal,acceleration*Time.deltaTime);
                    Move(attackMoveVelocity);
                }
                if (SteeringAttack)
                { desiredFacing=arena.ComboAimDirection; Turn(desiredFacing, AttackTurnSpeed); }
                else if (motion.Phase < .18f) Turn(desiredFacing, 420);
                if (motion.Finished) FinishAttack();
            }
            else if (State == CombatState.Hurt || State == CombatState.Intro)
            {
                if (motion.Finished) SetFree();
            }
            else if (State == CombatState.Recovery)
            {
                if (motion.Finished) { SetFree(player && normalNext==1 && Time.time<=normalUntil); }
            }
            else if (State == CombatState.Free)
            {
                float goal = moveInput.magnitude * (player ? sprint && stamina > 1 ? 4.5f : 2.3f : beast ? beast.MoveSpeed : kind == 1 ? 3.4f : kind == 2 ? 1.15f : 1.65f);
                velocity = Mathf.MoveTowards(velocity, goal, Time.deltaTime * 10);
                if(moveInput.sqrMagnitude > .01f) travelDirection=moveInput.normalized;
                if (velocity > .05f && travelDirection.sqrMagnitude > .01f)
                {
                    if (player && sprint && stamina > 1) { stamina = Mathf.Max(0, stamina - 8 * Time.deltaTime); lastSpend = Time.time; }
                    Turn(travelDirection, 620); Move(travelDirection * velocity);
                }
                string next = velocity > 2.7f ? player ? "Run" : run : velocity > .15f ? player ? "Walk" : walk : player ? weapon.equipped ? "Sword Stance" : "Idle" : idle;
                if(beast)next=beast.Locomotion(velocity);
                if (motion.Key != next) motion.Play(next, beast ? .22f : .16f);
                if (player && !weapon.equipped && arena.HasThreat(5)) Request(CombatCommand.Equip);
            }
            // Gravity is owned by the same controller as combat movement.
            if (body && body.enabled) body.Move(Vector3.down * 8 * Time.deltaTime);
        }

        void FinishAttack()
        {
            // Both normal clips are complete; the next clip begins at the exact ending source pose.
            if(beast)beast.AttackFinished(Attack);
            bool rememberSecond=player && Attack.id=="light0";
            Vector3 carriedMove=attackMoveVelocity;
            SetFree(rememberSecond);
            if(player){velocity=carriedMove.magnitude;if(velocity>.01f)travelDirection=carriedMove.normalized;}
        }

        void Turn(Vector3 direction, float speed)
        {
            direction.y = 0;
            if (direction.sqrMagnitude > .01f)
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(direction), speed * Time.deltaTime);
        }
        void Move(Vector3 speed)
        {
            if (body && body.enabled) body.Move(speed * Time.deltaTime);
        }

        void Think()
        {
            target = arena.hero;
            if (!target || !target.Alive) { moveInput = Vector3.zero; return; }
            if (State != CombatState.Free) { moveInput = Vector3.zero; return; }
            Vector3 delta = target.transform.position - transform.position; delta.y = 0;
            float distance = delta.magnitude;
            if (distance > 16) { moveInput = Vector3.zero; return; }
            if (Time.time < retreatUntil)
            { moveInput = distance < 2.8f ? -delta.normalized * .65f : Vector3.zero; return; }
            bool attackingOther = arena.OtherAttacking(this);
            float wanted = attackingOther ? 2.8f : 1.0f;
            Vector3 destination = target.transform.position;
            if (attackingOther)
            {
                float angle = (CombatArena.StableId(this) % 7) * 51 * Mathf.Deg2Rad;
                destination += new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle)) * wanted;
            }
            Vector3 path = destination - transform.position; path.y = 0;
            moveInput = path.magnitude > .25f && (distance > wanted || attackingOther) ? path.normalized : Vector3.zero;
            if (Physics.SphereCast(transform.position + Vector3.up * .8f, .33f, moveInput, out var obstacle, .9f, 1 << 8))
                moveInput = Vector3.Cross(Vector3.up, obstacle.normal).normalized;
            if (distance > 2.0f || Time.time < nextDecision || attackingOther || !arena.Visible(this, target)) return;
            if (!arena.TryAttackTurn(this)) return;
            AttackDefinition chosen = null;
            for (int i = 0; i < attacks.Length; i++)
            {
                var candidate = attacks[(i + ActionsStarted) % attacks.Length];
                if (distance <= candidate.reach && (!enemyCooldowns.TryGetValue(candidate.id,out float until) || Time.time >= until))
                { chosen = candidate; break; }
            }
            if (chosen == null) { nextDecision = Time.time + .2f; return; }
            moveInput = Vector3.zero;
            enemyCooldowns[chosen.id] = Time.time + chosen.cooldown;
            nextDecision = Time.time + 1.1f;
            BeginAttack(chosen);
        }

        void LateUpdate()
        {
            if (!arena || arena.Paused || Time.deltaTime <= 0) return;
            EvaluateVisual(Time.deltaTime);
            if (!hasControl) return;
            if (State != CombatState.Attack || Attack == null) { hasTrace = false; return; }
            int epoch = attackEpoch;
            float phase = motion.Phase;
            for (int i = 0; i < Attack.windows.Length; i++)
            {
                var window = Attack.windows[i];
                if (phase < window.from || previousPhase > window.to) continue;
                if (windowIndex != i) { windowIndex = i; struck.Clear(); hasTrace = false; }
                Vector3 start, end;
                if (player) { start = weapon.BladeBase; end = weapon.BladeTip; }
                else
                {
                    var limb = window.contact ? window.contact : motion.actor.GetBoneTransform(window.limb);
                    if(!limb)continue;
                    start = limb.position; end = limb.position + transform.forward * .16f;
                }
                Physics.SyncTransforms();
                Sweep(start, end);
                if (hasTrace)
                {
                    float travel = Mathf.Max(Vector3.Distance(oldBase,start), Vector3.Distance(oldTip,end));
                    if (travel < 2.5f)
                        for (int j=1, steps=Mathf.Clamp(Mathf.CeilToInt(travel/.1f),1,24); j<steps; j++)
                            Sweep(Vector3.Lerp(oldBase,start,(float)j/steps), Vector3.Lerp(oldTip,end,(float)j/steps));
                }
                oldBase = start; oldTip = end; hasTrace = true;
                if (epoch != attackEpoch) return;
            }
            previousPhase = phase;
        }

        public void EvaluateVisual(float dt)
        {
            motion.Tick(dt);
            if (State == CombatState.Dead && motion.actor.isHuman)
            {
                // In-place Humanoid death clips discard their downward root travel.
                // Keep the lowest body joint on the sampled floor as the body falls.
                float lowest = float.PositiveInfinity;
                foreach (var bone in GroundBones)
                {
                    var joint = motion.actor.GetBoneTransform(bone);
                    if(joint) lowest = Mathf.Min(lowest, joint.position.y);
                }
                if (!float.IsInfinity(lowest))
                {
                    float correction = corpseFloor + .08f - lowest;
                    transform.position += Vector3.up * Mathf.Clamp(correction, -4 * dt, 4 * dt);
                }
            }
            if (weapon) weapon.Align(dt);
        }

        void Sweep(Vector3 start, Vector3 end)
        {
            if (Attack == null) return;
            var definition = Attack;
            foreach (var collider in Physics.OverlapCapsule(start,end,player ? .17f : .24f,1 << 9,QueryTriggerInteraction.Ignore))
            {
                var other = collider.GetComponentInParent<CombatFighter>();
                if (!other || other == this || !other.Alive || other.player == player || struck.Contains(other)) continue;
                if (Mathf.Abs(other.transform.position.y-transform.position.y) > 1.1f || !arena.Visible(this,other)) continue;
                struck.Add(other);
                float damage = OutgoingDamage != null ? OutgoingDamage(definition.damage) : definition.damage;
                bool damaged = other.Receive(this, damage, definition.heavy, definition.unblockable);
                if (damaged) { HitsDealt++; HitConfirmed?.Invoke(other); }
                if (Attack != definition) break;
            }
        }

        public bool Receive(CombatFighter attacker, float damage, bool heavy, bool unblockable)
        {
            if (IncomingDamageOverride != null) return IncomingDamageOverride(attacker, damage, heavy, unblockable);
            if (!Alive || RollingInvulnerable || (IgnoreIncomingDamage != null && IgnoreIncomingDamage())) return false;
            Vector3 direction = attacker.transform.position - transform.position; direction.y = 0;
            bool front = direction.sqrMagnitude > .001f && Vector3.Dot(transform.forward,direction.normalized) >= .34f;
            if (!unblockable && front && GuardActive)
            {
                if (guardStyle == GuardStyle.LegacyTimed)
                {
                    guardCharge = false; Blocks++; Tell("PARRY");
                    attacker.Stagger(true); arena.Feedback(transform.position + Vector3.up, true); return false;
                }
                if (stamina + .001f >= GuardImpactCost)
                {
                    stamina = Mathf.Max(0, stamina-GuardImpactCost); lastSpend = Time.time; Blocks++; Tell("BLOCK");
                    if (GuardPhase != GuardStage.Push && motion.SourcePhase < GuardPushSource - .01f)
                    {
                        float source = motion.SourcePhase; GuardPhase = GuardStage.Push;
                        PlayGuardRange(source, GuardPushSource, .18f, .035f);
                    }
                    attacker.Stagger(true); arena.Feedback(transform.position + Vector3.up, true);
                    if (stamina <= 0) LowerGuard(true);
                    return false;
                }
                stamina = 0; lastSpend = Time.time; LowerGuard(true);
            }
            health = Mathf.Max(0, health - damage); LastDamageAt = Time.time;
            ChapterAction = false; hasControl = true;
            Damaged?.Invoke(attacker, damage);
            arena.Feedback(transform.position + Vector3.up, false);
            if (health <= 0)
            {
                Interrupt(); queued = CombatCommand.None; State = CombatState.Dead; clock = 0;
                motion.Play(death,.07f); moveInput = Vector3.zero;
                corpseFloor = transform.position.y;
                if (Physics.Raycast(transform.position + Vector3.up * .5f, Vector3.down, out var floor, 3, 1 << 8))
                    corpseFloor = floor.point.y;
                if (body) body.enabled = false;
                arena.Killed(this); Defeated?.Invoke(this); return true;
            }
            if (player || heavy || (kind != 2 && Time.time >= hurtLockUntil)) Stagger(false);
            return true;
        }

        public void Stagger(bool parry)
        {
            if (!Alive) return;
            Interrupt(); queued = CombatCommand.None;
            State = CombatState.Hurt; clock = 0; moveInput = Vector3.zero;
            hurtLockUntil = Time.time + .65f;
            nextDecision = Time.time + (parry ? 1.1f : .6f);
            retreatUntil = nextDecision;
            string key = parry && kind != 2 ? stagger : hit;
            motion.Play(key,beast ? .12f : .07f,0,1,parry && kind == 2 ? 1.3f : 1);
        }

        public bool TryHeal()
        {
            if (!Alive || State != CombatState.Free || health >= maxHealth) return false;
            health = Mathf.Min(maxHealth,health+35); Tell("Recovered 35 HP"); return true;
        }
    }
}
