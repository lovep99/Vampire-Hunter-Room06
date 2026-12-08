using UnityEngine;
using VampireCombatTest;
using Room06Duel;

// Original Room 06 bell-weapon choreography. No final-boss animator or pose layer.
[DefaultExecutionOrder(110)]
public sealed class Room06WardenPresentation : MonoBehaviour
{
    public Animator animator;
    public Transform weapon, weaponHead;
    public Animator Animator => animator;
    public Transform Weapon => weapon;
    public Transform WeaponHead => weaponHead;
    Room06EliteBrain brain;
    CombatFighter fighter;
    Transform spine, chest, head, hips, rightArm, rightForearm, rightHand, leftArm, leftForearm, leftHand;
    Transform rightThigh,rightShin,rightFoot,leftThigh,leftShin,leftFoot;
    TrailRenderer trail;
    Vector3 previousPosition;
    float hitUntil, gait, moveWeight;
    string baseState = "";
    int lastImpact;
    bool subscribed;
    Room06EliteBrain.ActionState previousAction;
    float deathStarted=-1;
    Vector3 droppedPosition;
    Quaternion droppedRotation;
    AudioSource bellVoice;

    struct Pose
    {
        public Vector3 grip, shaft, torso;
        public float crouch;
        public static Pose Mix(Pose a, Pose b, float t) => new Pose
        {
            grip = Vector3.Lerp(a.grip,b.grip,t), shaft = Vector3.Slerp(a.shaft,b.shaft,t).normalized,
            torso = Vector3.Lerp(a.torso,b.torso,t), crouch = Mathf.Lerp(a.crouch,b.crouch,t)
        };
    }

    void Start()
    {
        if (!animator) animator = GetComponentInChildren<Animator>();
        if (!animator || !animator.isHuman) { enabled = false; return; }
        hips=Bone(HumanBodyBones.Hips); spine=Bone(HumanBodyBones.Spine);
        chest=Bone(HumanBodyBones.Chest); if(!chest) chest=spine;
        head=Bone(HumanBodyBones.Head);
        rightArm=Bone(HumanBodyBones.RightUpperArm); rightForearm=Bone(HumanBodyBones.RightLowerArm); rightHand=Bone(HumanBodyBones.RightHand);
        leftArm=Bone(HumanBodyBones.LeftUpperArm); leftForearm=Bone(HumanBodyBones.LeftLowerArm); leftHand=Bone(HumanBodyBones.LeftHand);
        rightThigh=Bone(HumanBodyBones.RightUpperLeg);rightShin=Bone(HumanBodyBones.RightLowerLeg);rightFoot=Bone(HumanBodyBones.RightFoot);
        leftThigh=Bone(HumanBodyBones.LeftUpperLeg);leftShin=Bone(HumanBodyBones.LeftLowerLeg);leftFoot=Bone(HumanBodyBones.LeftFoot);
        previousPosition=transform.position;
        fighter=GetComponent<CombatFighter>();
        if(fighter) { fighter.Damaged+=OnDamaged; subscribed=true; }
        if(weaponHead) trail=weaponHead.GetComponent<TrailRenderer>();
        bellVoice=gameObject.AddComponent<AudioSource>();bellVoice.playOnAwake=false;
        bellVoice.spatialBlend=.65f;bellVoice.minDistance=3f;bellVoice.maxDistance=24f;bellVoice.dopplerLevel=0;
        bellVoice.clip=Resources.Load<AudioClip>("Warden/BellImpact");
    }
    Transform Bone(HumanBodyBones bone) => animator.GetBoneTransform(bone);

    void Update()
    {
        if(!brain) brain=GetComponent<Room06EliteBrain>();
        if(!animator || !brain || Time.deltaTime<=0) return;
        if(brain.State==Room06EliteBrain.ActionState.Strike && previousAction!=brain.State)
            ThroneRoomSound.Swing(transform.position,true);
        previousAction=brain.State;
        float speed=Vector3.ProjectOnPlane(transform.position-previousPosition,Vector3.up).magnitude / Mathf.Max(.001f,Time.deltaTime);
        previousPosition=transform.position;
        moveWeight=Mathf.MoveTowards(moveWeight,brain.State==Room06EliteBrain.ActionState.Idle ? Mathf.Clamp01(speed/2f):0,Time.deltaTime*8);
        gait+=Time.deltaTime*Mathf.Lerp(1.6f,7f,moveWeight);
        string next=brain.State==Room06EliteBrain.ActionState.Dead ? "Death" :
            brain.State==Room06EliteBrain.ActionState.Staggered ? "Kneel" :
            brain.State==Room06EliteBrain.ActionState.Strike && brain.CurrentAttack==Room06EliteBrain.AttackKind.BellRush ? "Charge" :
            moveWeight>.15f ? "Walk" : "Idle";
        if(next!=baseState)
        {
            baseState=next;
            animator.CrossFadeInFixedTime(next,.12f);
        }
        animator.speed=next=="Walk" ? Mathf.Clamp(speed/1.7f,.65f,1.5f):next=="Charge"?1.65f:1f;
    }

    void LateUpdate()
    {
        if(!brain || !animator || !rightHand || !leftHand || Time.deltaTime<=0) return;
        bool dead=brain.State==Room06EliteBrain.ActionState.Dead;
        if(trail) trail.emitting=!dead && brain.State==Room06EliteBrain.ActionState.Strike &&
            (brain.CurrentAttack==Room06EliteBrain.AttackKind.DoubleSweep ||
             brain.CurrentAttack==Room06EliteBrain.AttackKind.BellSlam && brain.AttackProgress<.16f);
        if(dead)
        {
            if(deathStarted<0) { deathStarted=Time.time; if(weapon){droppedPosition=weapon.position;droppedRotation=weapon.rotation;} }
            if(weapon)
            {
                float t=Mathf.Clamp01((Time.time-deathStarted)/.7f);
                weapon.position=Vector3.Lerp(droppedPosition,transform.TransformPoint(new Vector3(.4f,.35f,.55f)),Smooth(t));
                weapon.rotation=Quaternion.Slerp(droppedRotation,transform.rotation*Quaternion.Euler(0,25,87),Smooth(t));
            }
            return;
        }
        deathStarted=-1;
        Pose p=Choreography();
        Vector3 rightPlant=rightFoot ? rightFoot.position:Vector3.zero, leftPlant=leftFoot ? leftFoot.position:Vector3.zero;
        Quaternion rightFootRotation=rightFoot ? rightFoot.rotation:Quaternion.identity,leftFootRotation=leftFoot ? leftFoot.rotation:Quaternion.identity;
        float breath=Mathf.Sin(Time.time*2.2f)*.012f;
        if(hips) hips.position+=transform.up*(-p.crouch+breath);
        if(p.crouch>.01f)
        {
            SolveArm(rightThigh,rightShin,rightFoot,rightPlant,transform.forward);
            SolveArm(leftThigh,leftShin,leftFoot,leftPlant,transform.forward);
            if(rightFoot) rightFoot.rotation=rightFootRotation;
            if(leftFoot) leftFoot.rotation=leftFootRotation;
        }
        Vector3 torso=p.torso;
        if(Time.time<hitUntil) torso.x-=Mathf.Sin((hitUntil-Time.time)/.22f*Mathf.PI)*9;
        if(spine) spine.rotation=Quaternion.AngleAxis(torso.y,transform.up)*Quaternion.AngleAxis(torso.x,transform.right)*spine.rotation;
        if(chest && chest!=spine) chest.rotation=Quaternion.AngleAxis(torso.z,transform.forward)*chest.rotation;
        if(head && brain.CombatActive && brain.State==Room06EliteBrain.ActionState.Idle)
            head.rotation=Quaternion.AngleAxis(Mathf.Sin(gait*.5f)*3,transform.up)*head.rotation;
        Vector3 grip=transform.TransformPoint(p.grip);
        Vector3 shaft=transform.TransformDirection(p.shaft).normalized;
        // The weapon is a rigid two-handed prop. Both hand targets follow its handle.
        // Solve elbow bend analytically; this works with any valid Humanoid avatar.
        SolveArm(rightArm,rightForearm,rightHand,grip,transform.TransformDirection(new Vector3(1,-.35f,-.35f)));
        SolveArm(leftArm,leftForearm,leftHand,grip+shaft*.28f,transform.TransformDirection(new Vector3(-1,-.3f,-.25f)));
        if(weapon)
        {
            weapon.position=rightHand.position;
            Vector3 side=Vector3.Cross(shaft,transform.right);
            if(side.sqrMagnitude<.01f) side=transform.forward;
            weapon.rotation=Quaternion.LookRotation(side.normalized,shaft);
        }
        if(brain.ImpactCount!=lastImpact)
        {
            lastImpact=brain.ImpactCount;
            if(brain.CurrentAttack==Room06EliteBrain.AttackKind.BellSlam)
            {
                ThroneRoomCombatImpact.Landing(brain.LastImpactPoint,false);
                if(bellVoice && bellVoice.clip){bellVoice.pitch=.9f;bellVoice.volume=.48f;bellVoice.Play();}
                if(Camera.main) { var camera=Camera.main.GetComponent<Room06Camera>(); if(camera) camera.Pulse(brain.LastImpactPoint,.75f,-1.4f); }
            }
        }
    }

    Pose Rest => new Pose{grip=new Vector3(.05f,.95f,.34f),shaft=new Vector3(.60f,.80f,.08f).normalized,torso=new Vector3(4,0,-3)};
    Pose SweepBack(int side) => new Pose{grip=new Vector3(.30f*side,1.24f,.12f),shaft=new Vector3(.91f*side,.08f,-.40f).normalized,torso=new Vector3(8,-38f*side,-8f*side),crouch=.06f};
    Pose SweepEnd(int side) => new Pose{grip=new Vector3(-.24f*side,1.08f,.44f),shaft=new Vector3(-.90f*side,-.06f,.43f).normalized,torso=new Vector3(14,42f*side,8f*side),crouch=.10f};
    Pose Raised => new Pose{grip=new Vector3(.16f,1.91f,.16f),shaft=new Vector3(.04f,.97f,-.23f).normalized,torso=new Vector3(-13,0,0),crouch=.04f};
    Pose Slammed => new Pose{grip=new Vector3(.13f,.79f,.63f),shaft=new Vector3(-.08f,-.47f,.88f).normalized,torso=new Vector3(39,0,2),crouch=.20f};
    Pose Braced => new Pose{grip=new Vector3(.45f,1.09f,.42f),shaft=new Vector3(-.85f,.20f,.49f).normalized,torso=new Vector3(24,-16,-9),crouch=.14f};

    Pose Choreography()
    {
        float t=brain.AttackProgress;
        var state=brain.State;
        if(state==Room06EliteBrain.ActionState.Staggered)
            return new Pose{grip=new Vector3(.30f,.54f,.40f),shaft=new Vector3(.65f,-.15f,.74f).normalized,torso=new Vector3(32,4,8),crouch=.35f};
        if(state==Room06EliteBrain.ActionState.Idle)
        {
            var p=Rest; p.grip+=new Vector3(0,Mathf.Sin(gait*2)*.018f*moveWeight,0); return p;
        }
        bool windup=state==Room06EliteBrain.ActionState.Windup;
        bool recovery=state==Room06EliteBrain.ActionState.Recovery;
        switch(brain.CurrentAttack)
        {
            case Room06EliteBrain.AttackKind.DoubleSweep:
                int side=brain.SweepStage==0 ? 1:-1;
                if(windup) return Pose.Mix(brain.SweepStage==0 ? Rest:SweepEnd(1),SweepBack(side),Smooth(t));
                if(recovery) return Pose.Mix(SweepEnd(-1),Rest,Smooth(t));
                // Hammer crosses the forward hit arc at 40% of the strike, matching brain contact.
                float swing=Smooth(Mathf.Clamp01(t/.80f));
                var sweep=Pose.Mix(SweepBack(side),SweepEnd(side),swing);
                // Explicit signed arc avoids the unstable shortest path between opposite shafts.
                float angle=Mathf.Lerp(110f,-105f,swing)*side*Mathf.Deg2Rad;
                sweep.shaft=new Vector3(Mathf.Sin(angle),Mathf.Lerp(.08f,-.06f,swing),Mathf.Cos(angle)).normalized;
                return sweep;
            case Room06EliteBrain.AttackKind.BellSlam:
                if(windup) return Pose.Mix(Rest,Raised,Smooth(t));
                if(recovery) return Pose.Mix(Slammed,Rest,Smooth(t));
                return Pose.Mix(Raised,Slammed,Smooth(Mathf.Clamp01(t/.108f)));
            case Room06EliteBrain.AttackKind.BellRush:
                if(windup) return Pose.Mix(Rest,Braced,Smooth(t));
                if(recovery) return Pose.Mix(Braced,Rest,Smooth(t));
                var rush=Braced; rush.grip.y+=Mathf.Sin(gait*3)*.025f; return rush;
            default: return Rest;
        }
    }
    static float Smooth(float t)=>Mathf.SmoothStep(0,1,t);

    static void SolveArm(Transform upper,Transform forearm,Transform hand,Vector3 target,Vector3 hint)
    {
        if(!upper||!forearm||!hand) return;
        Vector3 shoulder=upper.position;
        float a=Vector3.Distance(shoulder,forearm.position), b=Vector3.Distance(forearm.position,hand.position);
        Vector3 ray=target-shoulder;
        float distance=Mathf.Clamp(ray.magnitude,Mathf.Abs(a-b)+.001f,a+b-.001f);
        if(a<.001f||b<.001f||ray.sqrMagnitude<.0001f) return;
        Vector3 direction=ray.normalized;
        Vector3 bend=Vector3.ProjectOnPlane(hint,direction).normalized;
        if(bend.sqrMagnitude<.01f) bend=Vector3.Cross(direction,Vector3.up).normalized;
        float along=(a*a+distance*distance-b*b)/(2*distance);
        Vector3 elbow=shoulder+direction*along+bend*Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        upper.rotation=Quaternion.FromToRotation(forearm.position-shoulder,elbow-shoulder)*upper.rotation;
        forearm.rotation=Quaternion.FromToRotation(hand.position-forearm.position,shoulder+direction*distance-forearm.position)*forearm.rotation;
    }
    void OnDamaged(CombatFighter attacker,float amount) { hitUntil=Time.time+.22f; }
    void OnDisable(){ if(trail) trail.emitting=false; }
    void OnDestroy(){ if(subscribed && fighter) fighter.Damaged-=OnDamaged; }
}
