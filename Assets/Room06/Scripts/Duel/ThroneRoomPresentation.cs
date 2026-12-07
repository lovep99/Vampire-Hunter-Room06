// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using System.Collections.Generic;
using UnityEngine;

// Apply small presentation poses after the imported humanoid animation has evaluated.
// Props follow world-space wrist poses and never inherit the imported bone's scale.
[DefaultExecutionOrder(200)]
public partial class ThroneRoomPresentation : MonoBehaviour
{
    public bool mentor;
    bool chapterBound;
    public void BindChapter(ThroneRoomDirector context, bool isMentor)
    {
        director = context; mentor = isMentor; chapterBound = true; readyForCombat = isMentor;
    }
    public const float MeleeDuration = 0.72f;
    public const float MeleeContact = 0.26f;
    public const float MentorContact = 0.14f;
    public const float RangedContact = 0.19f;
    public bool PlaysGroundSlash => !rangedSwing && !heavySwing && !InLeap && !IsGuarding
        && Time.time - swordSwingStarted < MeleeDuration && !IsReacting
        && !IsDodging && UsesDuelFootwork && groundSlashAvailable;
    bool groundSlashAvailable, mentorBlockAvailable, mentorCleaveAvailable, mentorJumpChopAvailable;

    bool InHeavyWindup => Time.time < windupEnd || (WaitingForLeapCut && swordSwingStarted < windupStart);

    public bool PlaysMentorBlock => mentor && mentorBlockAvailable && UsesDuelFootwork && IsGuarding && !InLeap;

    public bool PlaysMentorCleave => mentor && mentorCleaveAvailable && UsesDuelFootwork && heavySwing && !IsGuarding
        && !IsReacting && !IsDodging && (InHeavyWindup || Time.time - swordSwingStarted < MeleeDuration);

    public float MentorBlockTime => Mathf.InverseLerp(guardStarted, guardUntil, Time.time);

    public float MentorCleaveTime
    {
        get
        {
            if (InHeavyWindup)
                return Mathf.Lerp(0.015f, 0.10f, Mathf.InverseLerp(windupStart, windupEnd, Time.time));

            // Use the first downward cut of the three-hit source animation.
            float age = Time.time - swordSwingStarted - (MeleeContact - MentorContact);
            return age < MentorContact
                ? Mathf.Lerp(0.10f, 0.18f, age / MentorContact)
                : Mathf.Lerp(0.18f, 0.32f, (age - MentorContact) / (MeleeDuration - MeleeContact));
        }
    }
    public bool IsEnteringArena => mentor && !readyForCombat;
    Animator animator;
    ThroneRoomDirector director;
    CharacterController controller;
    ThroneRoomBoss duelOpponent;
    Transform chest, spine, neck;
    float hitStarted=-10f;
    bool parrying;
    float windupStart=-10f, windupEnd=-10f;
    float dashPoseStarted = -10f, dashPoseDuration;
    float recoveryStarted = -10f, recoveryEnd = -10f;
    bool rangedSwing;
    int swingSide;
    Vector3 lastGripLocal, swingStartGrip;
    Quaternion lastBladeLocal, swingStartBlade;
    bool sampledGrip;
    public bool IsAttacking => Time.time<windupEnd || Time.time - swordSwingStarted < (rangedSwing ? 0.56f : MeleeDuration);
    public bool IsGuarding => Time.time < guardUntil;
    public bool IsDodging => Time.time - dodgeStarted < dodgePoseDuration;
    public bool IsReacting => Time.time - hitStarted < 0.34f || Time.time - deflectedStarted < 0.28f;
    public bool UsesDuelFootwork => director != null && director.stage == ThroneRoomDirector.ChapterStage.BossFight
        && duelOpponent != null && duelOpponent.IsAlive && (!mentor || readyForCombat);
    public Vector3 WeaponContactPoint => heldDagger != null ? heldDagger.position + heldDagger.up * 0.38f : transform.TransformPoint(new Vector3(0,1.25f,0.55f));
    public Vector3 GuardContactPoint => transform.TransformPoint(new Vector3(0.08f,1.30f,0.54f));
    public Vector3 BladeDirection => heldDagger != null && heldDagger.gameObject.activeInHierarchy ? heldDagger.up : transform.right;

    public Vector3 BladePointNear(Vector3 point)
    {
        if (heldDagger == null || !heldDagger.gameObject.activeInHierarchy) return point;
        Vector3 blade = heldDagger.up;
        float distance = Mathf.Clamp(Vector3.Dot(point - heldDagger.position, blade), 0.08f, 0.57f);
        return heldDagger.position + blade * distance;
    }
    float guardStarted=-10f,guardUntil=-10f;
    float dodgeStarted=-10f,dodgePoseDuration=0.42f;
    Vector3 dodgeLocalDirection, hitLocalDirection=Vector3.back;
    float deflectedStarted=-10f, freezeUntil=-10f;
    float savedAnimatorSpeed=1f;
    bool animatorFrozen;
    Transform[] layeredBones;
    Vector3[] basePositions;
    Quaternion[] baseRotations;
    bool layerCaptured;
    Quaternion[] displayedRotations, transitionOffsets;
    Vector3 displayedPelvis, transitionPelvis;
    int lastAction = -1;
    float transitionAge;
    const float TransitionDuration = 0.095f;
    Transform hips, leftArm, leftForearm, leftHand, rightArm, rightForearm, rightHand;
    Transform leftLeg, leftShin, leftFoot, rightLeg, rightShin, rightFoot, torch;
    ThroneRoomBladeRibbon bladeRibbon;
    Transform heldDagger;
    Quaternion daggerHandOffset;
    Transform daggerGrip;
    SkinnedMeshRenderer daggerGripSkin;
    int daggerGripShape;
    LineRenderer swordArc;
    float swordSwingStarted = -10f;
    bool bloodSwing;
    bool heavySwing;
    bool releasedSweep, soundedSwing, counterSwing;
    HumanPoseHandler poseHandler;
    HumanPose handPose;
    readonly List<int> curlMuscles = new List<int>();
    readonly List<int> torchGripMuscles = new List<int>();
    Light torchRim;
    bool readyForCombat;
    public bool InDuelLocomotion => UsesDuelFootwork && !InLeap && !IsAttacking && !IsGuarding && !IsDodging && !IsReacting;
    float entranceTime = -1f;
    readonly Vector3 seatRoot = new Vector3(0f, 0.72f, 11.5f);
    readonly Vector3 arenaRoot = new Vector3(0f, 0f, 5.3f);

    SkinnedMeshRenderer[] dodgeSkins;
    Shader echoShader;
    Vector3 lastEchoPosition;
    int echoesLeft;

    void Start()
    {
        var visual = GetComponent<ThroneRoomVisualAnimator>();
        animator = visual != null && visual.animator != null ? visual.animator : GetComponentInChildren<Animator>();
        groundSlashAvailable = animator != null && animator.HasState(0, ThroneRoomVisualAnimator.GroundSlashState);
        mentorBlockAvailable = animator != null && animator.HasState(0, ThroneRoomVisualAnimator.MentorBlockState);
        mentorCleaveAvailable = animator != null && animator.HasState(0, ThroneRoomVisualAnimator.MentorCleaveState);
        mentorJumpChopAvailable = animator != null && animator.HasState(0, ThroneRoomVisualAnimator.MentorJumpChopState);
        dodgeSkins = GetComponentsInChildren<SkinnedMeshRenderer>();
        echoShader = Resources.Load<Shader>("Combat/DodgeEcho");
        if (director == null) director = FindObjectOfType<ThroneRoomDirector>();
        if (director != null) duelOpponent = director.boss;
        controller = GetComponent<CharacterController>();
        if (animator != null)
        {
            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (animator.isHuman && animator.avatar != null && animator.avatar.isValid)
            {
                hips=animator.GetBoneTransform(HumanBodyBones.Hips);
                spine = animator.GetBoneTransform(HumanBodyBones.Spine);
                neck = animator.GetBoneTransform(HumanBodyBones.Neck);
                if (neck == null) neck = animator.GetBoneTransform(HumanBodyBones.Head);
                chest = animator.GetBoneTransform(HumanBodyBones.Chest);
                if (chest == null) chest = spine;
                leftArm=animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);leftForearm=animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);leftHand=animator.GetBoneTransform(HumanBodyBones.LeftHand);
                rightArm=animator.GetBoneTransform(HumanBodyBones.RightUpperArm);rightForearm=animator.GetBoneTransform(HumanBodyBones.RightLowerArm);rightHand=animator.GetBoneTransform(HumanBodyBones.RightHand);
                leftLeg=animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);leftShin=animator.GetBoneTransform(HumanBodyBones.LeftLowerLeg);leftFoot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
                rightLeg=animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);rightShin=animator.GetBoneTransform(HumanBodyBones.RightLowerLeg);rightFoot=animator.GetBoneTransform(HumanBodyBones.RightFoot);
                CacheSeatedHands();
                if (leftFoot != null && rightFoot != null)
                {
                    leftRestRotation = Quaternion.Inverse(transform.rotation) * leftFoot.rotation;
                    rightRestRotation = Quaternion.Inverse(transform.rotation) * rightFoot.rotation;
                }
                layeredBones=new Transform[(int)HumanBodyBones.LastBone];
                displayedRotations = new Quaternion[layeredBones.Length];
                transitionOffsets = new Quaternion[layeredBones.Length];
                basePositions=new Vector3[layeredBones.Length];baseRotations=new Quaternion[layeredBones.Length];
                for(int i=0;i<layeredBones.Length;i++)layeredBones[i]=animator.GetBoneTransform((HumanBodyBones)i);
                {
                    poseHandler = new HumanPoseHandler(animator.avatar, animator.transform);
                    string[] names = HumanTrait.MuscleName;
                    for (int i = 0; i < names.Length; i++)
                    {
                        if (!names[i].Contains("Stretched")) continue;
                        if (names[i].StartsWith("Right")) curlMuscles.Add(i);
                        else if (!mentor && names[i].StartsWith("Left")) torchGripMuscles.Add(i);
                    }
                }
            }
        }
        foreach(Transform child in GetComponentsInChildren<Transform>(true))
        {
            if(child.name=="Hunter Handheld Torch")torch=child;
            if (!mentor && child.name == gameObject.name + " Torch Rim Light")
                torchRim = child.GetComponent<Light>();
        }
        {
            GameObject arcObject=new GameObject("Hunter Silver Slash Arc");
            arcObject.transform.SetParent(transform,false);
            swordArc=arcObject.AddComponent<LineRenderer>();
            swordArc.useWorldSpace=true;swordArc.positionCount=18;swordArc.numCapVertices=4;swordArc.numCornerVertices=4;
            swordArc.sharedMaterial=new Material(Shader.Find("Sprites/Default"));
            swordArc.enabled=false;
        }
        ConfigureTorch();
        Mesh blade=Resources.Load<Mesh>("Combat/HunterDagger");
        Material steel=Resources.Load<Material>("Combat/HunterSteel");
        if(blade!=null && rightHand!=null)
        {
            GameObject weapon=new GameObject("Held Imported Steel Dagger");
            weapon.transform.SetParent(transform,false);
            weapon.AddComponent<MeshFilter>().sharedMesh=blade;
            weapon.AddComponent<MeshRenderer>().sharedMaterial=steel;
            heldDagger=weapon.transform;
            bladeRibbon = ThroneRoomBladeRibbon.Create(transform);
            daggerHandOffset=Quaternion.Inverse(rightHand.rotation)*transform.rotation*Quaternion.Euler(0,0,-15f);
            daggerGrip = rightHand.Find("Dagger Grip");
            CacheGripBones();
            if (daggerGrip != null)
            {
                daggerHandOffset = daggerGrip.localRotation;
                foreach (var skin in dodgeSkins)
                {
                    if (skin.sharedMesh == null) continue;
                    daggerGripShape = skin.sharedMesh.GetBlendShapeIndex("Close Dagger Grip");
                    if (daggerGripShape < 0) continue;
                    daggerGripSkin = skin;
                    break;
                }
            }
        }
        if(!chapterBound && mentor && director != null && director.stage != ThroneRoomDirector.ChapterStage.BossFight)
        {
            if(controller!=null)controller.enabled=false;
            transform.SetPositionAndRotation(seatRoot,Quaternion.LookRotation(Vector3.back));
        }
        else readyForCombat=mentor;
    }

    // Remove last frame's additive layer before the Animator evaluates again.
    // This also prevents pose offsets accumulating during the brief contact hold.
    void Update(){ if (director != null) duelOpponent = director.boss; RestoreBasePose(); AdvanceChapterDeath(); AdvanceLeap(); }

    void RestoreBasePose()
    {
        if(!layerCaptured)return;
        for(int i=0;i<layeredBones.Length;i++)if(layeredBones[i]!=null)
        {layeredBones[i].localPosition=basePositions[i];layeredBones[i].localRotation=baseRotations[i];}
        layerCaptured=false;
    }

    void BlendActionTransition()
    {
        if (!UsesDuelFootwork || layeredBones == null || hips == null)
        {
            lastAction = -1;
            transitionPelvis = Vector3.zero;
            return;
        }
        int action = IsDodging ? 1 : IsReacting ? 2 : IsGuarding ? 3 :
            Time.time < windupEnd ? 4 : IsAttacking ? (rangedSwing ? 7 : 5 + swingSide) : 0;
        action = action * 4 + (int)leapPhase;
        bool changed = lastAction >= 0 && action != lastAction;
        transitionAge = lastAction < 0 ? TransitionDuration : changed ? Time.deltaTime : transitionAge + Time.deltaTime;
        float remaining =
            1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(transitionAge / TransitionDuration));
        if (changed) transitionPelvis = displayedPelvis - hips.localPosition;
        hips.localPosition += transitionPelvis * remaining;
        displayedPelvis = hips.localPosition;
        for (int i = 0; i < layeredBones.Length; i++)
        {
            Transform bone = layeredBones[i];
            if (bone == null) continue;
            Quaternion target = bone.localRotation;
            if (changed) transitionOffsets[i] = Quaternion.Inverse(target) * displayedRotations[i];
            if (remaining > 0f)
                bone.localRotation = target * Quaternion.Slerp(Quaternion.identity, transitionOffsets[i], remaining);
            displayedRotations[i] = bone.localRotation;
        }
        lastAction = action;
    }

    bool CarryTorch => director == null || (director.stage == ThroneRoomDirector.ChapterStage.Preparation || director.stage == ThroneRoomDirector.ChapterStage.FinalDialogue);

    void LateUpdate()
    {
        if(layeredBones!=null)
        {
            for(int i=0;i<layeredBones.Length;i++)if(layeredBones[i]!=null)
            {basePositions[i]=layeredBones[i].localPosition;baseRotations[i]=layeredBones[i].localRotation;}
            layerCaptured=true;
        }
        if(animatorFrozen && Time.time>=freezeUntil)
        {
            if(animator!=null)animator.speed=savedAnimatorSpeed;
            animatorFrozen=false;
        }
        if (HasEndingPose)
        {
            ApplyEndingPose();
            return;
        }
        if (mentor && !animatedFootingCached && daggerGrip != null && leftFoot != null && rightFoot != null
            && animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"))
        {
            // The vampire's source feet are posed. Use the retargeted idle as the planted baseline.
            Quaternion inverseHeading = Quaternion.Inverse(transform.rotation);
            leftRestRotation = inverseHeading * leftFoot.rotation;
            rightRestRotation = inverseHeading * rightFoot.rotation;
            animatedFootingCached = true;
        }
        if(poseHandler!=null)
        {
            poseHandler.GetHumanPose(ref handPose);
            foreach (int index in curlMuscles) handPose.muscles[index] = mentor && !readyForCombat ? -0.15f : -0.92f;
            if (!mentor && CarryTorch)
                foreach (int index in torchGripMuscles) handPose.muscles[index] = -0.92f;
            poseHandler.SetHumanPose(ref handPose);
        }
        if(mentor)PoseMentor();
        SampleFootworkMotion();
        bool followClip = InDuelLocomotion;
        bool authoredGuard = PlaysMentorBlock;
        bool authoredLeap = PlaysMentorJumpChop;
        bool authoredSlash = PlaysGroundSlash || PlaysMentorCleave || authoredLeap;
        bool authoredWeaponPose = authoredSlash || authoredGuard;
        if ((followClip || (authoredWeaponPose && !InLeap)) && feetPlanted)
        {
            // A cancel or strike starts with the boots where the full-body clip left them.
            leftPlant.position = leftFoot.position;
            rightPlant.position = rightFoot.position;
            leftPlant.heading = rightPlant.heading = transform.rotation;
            steppingFoot = 0;
        }
        else PrepareFootstep();
        if (mentor && UsesDuelFootwork)
        {
            if (!authoredWeaponPose)
            {
                PoseMentorTorso();
                PoseMentorMovement();
            }
            BlendMentorReadyPose(followClip);
        }
        if (!authoredSlash) PoseHunterAttack();
        if (!authoredGuard) PoseGuard();
        PoseDodge();
        PoseHitReaction();
        if (!authoredLeap) PoseLeap();
        if (!authoredLeap && !Airborne && !followClip && (!authoredWeaponPose || InLeap)) PoseFootwork();
        if (UsesDuelFootwork && IsDodging) PoseCombatRoll();
        if (mentor || !authoredSlash) BlendActionTransition();
        else lastAction = -1;
        if(!mentor)PoseTorchBearer();
        float pactPose = BloodPactPoseWeight;
        PoseBloodPactTransfer(pactPose);
        PoseAwakening();
        if(heldDagger!=null && rightHand!=null)
        {
            // Follow world wrist pose without inheriting the imported rig's very large scale.
            bool safe=(!mentor || readyForCombat) && (rightHand.position-transform.position).sqrMagnitude<9f;
            heldDagger.gameObject.SetActive(safe);
            SetDaggerGripClosed(safe);
            if (daggerGripSkin != null) daggerGripSkin.SetBlendShapeWeight(daggerGripShape, safe ? 100f : 0f);
            if(safe)
            {
                Quaternion rotation=rightHand.rotation*daggerHandOffset;
                float age=Time.time-swordSwingStarted;
                if(!authoredSlash && !rangedSwing && age>=0f && age<MeleeDuration)
                {
                    float phase=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.17f,0.34f,age));
                    float side=swingSide==0?1f:-1f;
                    Vector3 bladeDirection=Vector3.Slerp(new Vector3(side*0.45f,0.82f,-0.15f),new Vector3(-side*0.64f,-0.20f,0.75f),phase);
                    if(heavySwing)bladeDirection=Vector3.Slerp(new Vector3(0.08f,0.98f,-0.18f),new Vector3(0.10f,-0.45f,0.89f),phase);
                    Quaternion attacking=transform.rotation*Quaternion.FromToRotation(Vector3.up,bladeDirection.normalized);
                    float blend=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.43f,MeleeDuration,age));
                    float draw = Mathf.SmoothStep(0f,1f,Mathf.Clamp01(age / 0.13f));
                    Quaternion startBlade = sampledGrip ? transform.rotation * swingStartBlade : rotation;
                    Quaternion stroke = Quaternion.Slerp(startBlade,attacking,draw);
                    rotation=Quaternion.Slerp(rotation,stroke,blend);
                }
                if(!authoredGuard && (IsGuarding || (parrying && Time.time-hitStarted<0.24f)))
                {
                    float brace = parrying && Time.time-hitStarted < 0.24f ? 1f :
                        Mathf.SmoothStep(0f, 1f, Mathf.Min((Time.time-guardStarted)/0.09f,(guardUntil-Time.time)/0.09f));
                    rotation = Quaternion.Slerp(rotation, transform.rotation * Quaternion.FromToRotation(Vector3.up,
                        new Vector3(-0.62f,0.72f,0.31f).normalized), brace);
                }
                if (IsDodging && UsesDuelFootwork)
                    rotation = rightHand.rotation * daggerHandOffset;
                if (pactPose > 0f)
                {
                    Quaternion heldUp = PactBladeRotation(rotation);
                    rotation = Quaternion.Slerp(rotation, heldUp, pactPose);
                }
                if (awakeningKneel > 0f)
                {
                    Vector3 blade = new Vector3(0.71f, 0.31f, 0.63f).normalized;
                    Quaternion bracedBlade = transform.rotation * Quaternion.FromToRotation(Vector3.up, blade);
                    rotation = Quaternion.Slerp(rotation, bracedBlade, awakeningKneel);
                }
                // Turn the wrist with the blade rather than rotating steel independently of the grip.
                if (!authoredWeaponPose) rightHand.rotation = rotation * Quaternion.Inverse(daggerHandOffset);
                Transform knuckle=animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal);
                Vector3 palm=knuckle!=null?(knuckle.position-rightHand.position).normalized:Vector3.zero;
                if (authoredWeaponPose && rightForearm != null && daggerGrip == null)
                {
                    Vector3 forearm = rightHand.position - rightForearm.position;
                    Vector3 thumb = rightHand.TransformDirection(new Vector3(0.88f, 0f, 0.48f));
                    if (mentor)
                    {
                        var thumbBone = animator.GetBoneTransform(HumanBodyBones.RightThumbProximal);
                        if (thumbBone != null) thumb = thumbBone.position - rightHand.position;
                    }
                    Vector3 blade = Vector3.ProjectOnPlane(thumb, forearm);
                    if (blade.sqrMagnitude > 0.0001f)
                        rotation = Quaternion.LookRotation(forearm, blade);
                }
                Vector3 gripPosition = daggerGrip != null ? daggerGrip.position : rightHand.position + palm * 0.055f;
                heldDagger.SetPositionAndRotation(gripPosition, rotation);
                if (daggerGrip == null && !authoredWeaponPose && (!IsDodging || !UsesDuelFootwork))
                    PoseWeaponGrip(heldDagger.position, rotation);
                lastGripLocal = transform.InverseTransformPoint(rightHand.position);
                lastBladeLocal = Quaternion.Inverse(transform.rotation) * rotation;
                sampledGrip = true;
                heldDagger.localScale=Vector3.one;
                float strikeAge=Time.time-swordSwingStarted;
                bool heroReturnCut = !mentor && swingSide == 0;
                float trailEnd = heroReturnCut || counterSwing ? 0.43f : 0.36f;
                bool cutting = !rangedSwing && strikeAge >= 0.145f && strikeAge < trailEnd && !IsDodging;
                if (cutting && !IsReacting && !soundedSwing && UsesDuelFootwork)
                {
                    soundedSwing = true;
                    ThroneRoomSound.Swing(heldDagger.position, heavySwing);
                }
                if (bladeRibbon != null) bladeRibbon.Sample(heldDagger, cutting, heavySwing, bloodSwing, mentor, heroReturnCut, counterSwing);
                if (cutting && strikeAge >= 0.20f && !releasedSweep && UsesDuelFootwork)
                {
                    releasedSweep = true;
                    if (bladeRibbon == null)
                        ThroneRoomDuelBurst.SweepingCut(transform, swingSide == 0 ? -1f : 1f, heavySwing, bloodSwing);
                }
            }
            else if (bladeRibbon != null) bladeRibbon.Clear();
        }
        UpdateBloodPactVisuals();
        if (echoesLeft > 0 && IsDodging && UsesDuelFootwork &&
            (transform.position - lastEchoPosition).sqrMagnitude >= 0.34f * 0.34f)
        {
            if (echoesLeft == 2) ThroneRoomDuelBurst.DodgeWake(lastEchoPosition, transform.position - lastEchoPosition);
            if (mentor) ThroneRoomDodgeEcho.Capture(dodgeSkins, echoShader);
            else if (echoesLeft == 1) ThroneRoomDuelBurst.DodgeWake(lastEchoPosition, transform.position - lastEchoPosition, 0.53f);
            echoesLeft--;
            lastEchoPosition = transform.position;
        }
    }

    public void PlayHitReaction(bool parry=false)
    {
        hitStarted=Time.time;parrying=parry;
        if(parry)PrepareGuard(0.26f);
        FreezePose(parry?0.035f:0.045f);
    }

    void PoseWeaponGrip(Vector3 grip,Quaternion weaponRotation)
    {
        // The imported hunter uses index/middle/thumb bones for its mitten-shaped hand.
        // Close the two finger chains around the actual grip after the wrist has turned.
        Vector3 bend=weaponRotation*Vector3.forward;
        SolveLimb(animator.GetBoneTransform(HumanBodyBones.RightIndexProximal),
            animator.GetBoneTransform(HumanBodyBones.RightIndexIntermediate),animator.GetBoneTransform(HumanBodyBones.RightIndexDistal),
            grip+weaponRotation*new Vector3(0,0.035f,-0.025f),bend);
        SolveLimb(animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal),
            animator.GetBoneTransform(HumanBodyBones.RightMiddleIntermediate),animator.GetBoneTransform(HumanBodyBones.RightMiddleDistal),
            grip+weaponRotation*new Vector3(0,-0.005f,-0.025f),bend);
    }

    public void PlayDirectionalHit(Vector3 source)
    {
        Vector3 away=transform.position-source;away.y=0;
        hitLocalDirection=transform.InverseTransformDirection(away.sqrMagnitude>0.001f?away.normalized:-transform.forward);
        CancelAttack();
        PlayHitReaction();
    }

    public void PlayWeaponDeflection()
    {
        CancelAttack();deflectedStarted=Time.time;
        FreezePose(0.035f);
    }

    void FreezePose(float duration)
    {
        if(animator==null)return;
        if(!animatorFrozen)savedAnimatorSpeed=animator.speed;
        animatorFrozen=true;freezeUntil=Time.time+duration;animator.speed=0;
    }

    public void PrepareGuard(float duration)
    {
        if(!IsGuarding)guardStarted=Time.time;
        guardUntil=Mathf.Max(guardUntil,Time.time+duration);
    }

    public void PlayDodge(Vector3 direction,float travelDuration)
    {
        CancelAttack();guardUntil=-10;
        lastEchoPosition = transform.position;
        echoesLeft = 2;
        dodgeFootDirection = Vector3.ProjectOnPlane(direction, Vector3.up).normalized;
        dodgeStartLeft = leftFoot != null ? leftFoot.position : StancePosition(-1);
        dodgeStartRight = rightFoot != null ? rightFoot.position : StancePosition(1);
        leadFootLanded = false;
        dodgeStarted=Time.time;dodgePoseDuration=travelDuration+0.14f;
        dodgeLocalDirection = transform.InverseTransformDirection(dodgeFootDirection);
        dodgeLeadSide = Mathf.Abs(dodgeLocalDirection.x) > 0.35f
            ? (dodgeLocalDirection.x > 0f ? 1 : -1)
            : (dodgeLocalDirection.z > 0f ? 1 : -1);
    }

    void PoseHitReaction()
    {
        float deflect=(Time.time-deflectedStarted)/0.28f;
        if(deflect>=0 && deflect<1)
        {
            float recoil=Mathf.Sin(deflect*Mathf.PI);
            ApplyWeight(new Vector3(0,-0.045f,-0.07f)*recoil,-12f*recoil,0);
            if(chest!=null)chest.localRotation*=Quaternion.Euler(-7f*recoil,-16f*recoil,4f*recoil);
            SolveLimb(rightArm,rightForearm,rightHand,
                Vector3.Lerp(rightHand.position,transform.TransformPoint(new Vector3(0.43f,1.48f,0.16f)),recoil),transform.right-Vector3.up*0.6f);
        }
        float t=(Time.time-hitStarted)/0.34f;
        if(t<0f||t>1f)return;
        float hit=Mathf.Sin(Mathf.Min(t*2,1)*Mathf.PI*0.5f)*(1-t);
        if(parrying)
        {
            ApplyWeight(new Vector3(0,-0.035f,-0.045f)*hit,6f*hit,0);
            return;
        }
        ApplyWeight((hitLocalDirection*0.23f+Vector3.down*0.15f)*hit,hitLocalDirection.x*20f*hit,0);
        if (chest != null)
        {
            float pitch = -hitLocalDirection.z * 27f * hit;
            if (mentor)
            {
                chest.rotation = Quaternion.AngleAxis(hitLocalDirection.z * 10f * hit, transform.right) * chest.rotation;
                pitch = 0f;
            }
            chest.localRotation *= Quaternion.Euler(pitch, -16f * hit, -hitLocalDirection.x * 24f * hit);
        }
        if(rightHand!=null)SolveLimb(rightArm,rightForearm,rightHand,
            Vector3.Lerp(rightHand.position, transform.TransformPoint(new Vector3(0.55f,1.03f,0.05f)), hit),
            transform.right-Vector3.up*0.5f);
    }

    void PoseGuard()
    {
        if(!IsGuarding || rightHand==null)return;
        float weight=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.time-guardStarted)/0.10f))*Mathf.Clamp01((guardUntil-Time.time)/0.10f);
        ApplyWeight(new Vector3(0,-0.055f,-0.065f)*weight,-13f*weight,0);
        if(chest!=null)chest.localRotation*=Quaternion.Euler((mentor ? 1f : 5f) * weight, -16f * weight, 0f);
        SolveLimb(rightArm,rightForearm,rightHand,Vector3.Lerp(rightHand.position,GuardContactPoint,weight),transform.right-Vector3.up*0.6f);
        if(mentor && leftHand!=null)SolveLimb(leftArm,leftForearm,leftHand,Vector3.Lerp(leftHand.position,transform.TransformPoint(new Vector3(-0.25f,1.20f,0.35f)),weight),-transform.right-Vector3.up*0.3f);
    }

    void PoseDodge()
    {
        float t=(Time.time-dodgeStarted)/dodgePoseDuration;
        if(t<0 || t>=1)return;
        dodgeLocalDirection = transform.InverseTransformDirection(dodgeFootDirection);
        float crouch=Mathf.Sin(t*Mathf.PI);
        float travel = (Time.time - dodgeStarted) / Mathf.Max(0.01f, dodgePoseDuration - 0.14f);
        float push = Mathf.Sin(Mathf.PI * Mathf.Clamp01(travel / 0.35f));
        float flight = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.20f, 0.83f, travel));
        float absorb = Mathf.Sin(Mathf.PI * Mathf.InverseLerp(0.74f, 1.42f, travel));
        float height = -0.055f * push + 0.035f * flight - 0.07f * absorb;
        ApplyWeight(Vector3.up * height + dodgeLocalDirection * (0.045f * crouch),0,0);
        if(chest!=null)chest.localRotation*=Quaternion.Euler(24f*dodgeLocalDirection.z*crouch,0,-16f*dodgeLocalDirection.x*crouch);
        if (!UsesDuelFootwork)
        {
            if (rightHand != null) SolveLimb(rightArm, rightForearm, rightHand,
                Vector3.Lerp(rightHand.position, transform.TransformPoint(new Vector3(0.32f,1.03f,0.24f)),crouch),
                transform.right - Vector3.up);
            return;
        }
        PoseDodgeArm(rightArm, rightForearm, rightHand, HumanBodyBones.RightMiddleProximal, 1f, crouch);
        PoseDodgeArm(leftArm, leftForearm, leftHand, HumanBodyBones.LeftMiddleProximal, -1f, crouch);
    }

    void PoseCombatRoll()
    {
        if (hips == null || dodgeFootDirection.sqrMagnitude < 0.5f) return;
        float phase = Mathf.Clamp01((Time.time - dodgeStarted) / dodgePoseDuration);
        float tuck = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.23f, phase))
            * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.66f, 1f, phase)));
        float turn = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, 0.90f, phase));
        hips.position -= Vector3.up * (0.26f * tuck);
        if (chest != null)
            chest.rotation = Quaternion.AngleAxis(34f * tuck, transform.right) * chest.rotation;
        TuckRollingLeg(leftLeg, leftShin, leftFoot, -1f, tuck);
        TuckRollingLeg(rightLeg, rightShin, rightFoot, 1f, tuck);
        // Rotate the folded skeleton around its centre, keeping the gameplay root level.
        Vector3 pivot = hips.position + Vector3.up * 0.10f;
        Vector3 axis = Vector3.Cross(Vector3.up, dodgeFootDirection);
        hips.RotateAround(pivot, axis, 360f * turn);
    }

    void TuckRollingLeg(Transform thigh, Transform shin, Transform ankle, float side, float tuck)
    {
        if (ankle == null || thigh == null) return;
        Vector3 target = thigh.position + transform.TransformDirection(new Vector3(side * 0.07f, -0.26f, -0.18f));
        SolveLimb(thigh, shin, ankle, Vector3.Lerp(ankle.position, target, tuck),
            transform.forward + transform.right * (side * 0.18f));
    }

    void PoseDodgeArm(Transform upper, Transform forearm, Transform hand, HumanBodyBones middle, float side, float crouch)
    {
        if (upper == null || forearm == null || hand == null) return;
        // Keep each wrist in front of its own shoulder as the torso dips and turns.
        float lead = side * dodgeLocalDirection.x;
        Vector3 offset = new Vector3(side * (0.075f + 0.045f * lead), -0.32f, 0.27f - 0.065f * lead);
        float armLength = Vector3.Distance(upper.position, forearm.position) + Vector3.Distance(forearm.position, hand.position);
        float reach = side > 0f ? 0.76f : 0.81f;
        Vector3 goal = upper.position + transform.TransformDirection(offset.normalized) * (armLength * reach);
        Vector3 pole = transform.TransformDirection(new Vector3(side * 0.42f, -0.82f, -0.62f));
        Quaternion shoulderBefore = upper.rotation;
        Quaternion elbowBefore = forearm.localRotation;
        Vector3 oldAxis = Vector3.Cross(forearm.position - upper.position, hand.position - forearm.position);
        SolveLimb(upper, forearm, hand, goal, pole);
        // Rotate the upper arm about its length so the elbow closes on its original hinge.
        Vector3 newAxis = Vector3.Cross(forearm.position - upper.position, hand.position - forearm.position);
        if (oldAxis.sqrMagnitude > 0.000001f && newAxis.sqrMagnitude > 0.000001f)
        {
            Vector3 carriedAxis = upper.rotation * Quaternion.Inverse(shoulderBefore) * oldAxis;
            Vector3 humerus = (forearm.position - upper.position).normalized;
            Vector3 wrist = hand.position;
            upper.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(carriedAxis, newAxis, humerus), humerus) * upper.rotation;
            forearm.localRotation = elbowBefore;
            forearm.rotation = Quaternion.FromToRotation(hand.position - forearm.position, wrist - forearm.position) * forearm.rotation;
        }
        Transform knuckle = animator.GetBoneTransform(middle);
        if (knuckle != null)
        {
            Vector3 palm = knuckle.position - hand.position;
            Vector3 forearmDirection = hand.position - forearm.position;
            hand.rotation = Quaternion.FromToRotation(palm, forearmDirection) * hand.rotation;
        }
        // Blend bone rotations, including the bend plane, at takeoff and landing.
        Quaternion elbowTarget = forearm.localRotation;
        upper.rotation = Quaternion.Slerp(shoulderBefore, upper.rotation, crouch);
        forearm.localRotation = Quaternion.Slerp(elbowBefore, elbowTarget, crouch);
    }

    void ApplyWeight(Vector3 offset,float yaw,float leadStep)
    {
        if(hips==null)return;
        Vector3 left=leftFoot!=null?leftFoot.position:Vector3.zero;
        Vector3 right=rightFoot!=null?rightFoot.position:Vector3.zero;
        hips.position+=transform.TransformDirection(offset);
        hips.rotation=Quaternion.AngleAxis(yaw,transform.up)*hips.rotation;
        if (UsesDuelFootwork) return; // World-space footprints are solved after all torso layers.
        SolveLimb(leftLeg,leftShin,leftFoot,left+transform.forward*leadStep,transform.forward);
        SolveLimb(rightLeg,rightShin,rightFoot,right,transform.forward);
    }

    public void CancelAttack()
    {
        windupEnd=-10f;swordSwingStarted=-10f;
        dashPoseStarted = recoveryEnd = -10f;
        if (bladeRibbon != null) bladeRibbon.Clear();
        if(swordArc!=null)swordArc.enabled=false;
    }

    public void PrepareAttack(float duration,bool heavy=false) { windupStart=Time.time; windupEnd=Time.time+duration;heavySwing=heavy; }

    public void PlayDashApproach(float duration)
    {
        dashPoseStarted = Time.time;
        dashPoseDuration = duration;
    }

    public void PlayRecovery(float duration)
    {
        recoveryStarted = Time.time;
        recoveryEnd = Time.time + duration;
    }

    void PoseMentorTorso()
    {
        if (spine == null || neck == null || hips == null) return;
        Vector3 torso = transform.InverseTransformDirection(neck.position - hips.position);
        float pitch = Mathf.Atan2(torso.z, torso.y) * Mathf.Rad2Deg;
        float forwardSpeed = Vector3.Dot(footworkVelocity, transform.forward);
        float comfortableLean = Mathf.Lerp(5f, 12f, Mathf.InverseLerp(0f, 3f, forwardSpeed));
        float excess = Mathf.Clamp(pitch - comfortableLean, 0f, 30f);
        spine.rotation = Quaternion.AngleAxis(-excess * 0.9f, transform.right) * spine.rotation;
    }

    float mentorReadyWeight;

    void BlendMentorReadyPose(bool locomotion)
    {
        float idle = 1f - Mathf.InverseLerp(0.16f, 0.72f, footworkVelocity.magnitude);
        float target = locomotion ? idle : 0f;
        mentorReadyWeight = Mathf.MoveTowards(mentorReadyWeight, target, Time.deltaTime * 8f);
        if (!locomotion || mentorReadyWeight <= 0f || hips == null || leftFoot == null || rightFoot == null) return;

        float transfer = Mathf.Sin(Time.time * 1.8f);
        Vector3 leftBoot = leftFoot.position;
        Vector3 rightBoot = rightFoot.position;
        Quaternion leftHeading = leftFoot.rotation;
        Quaternion rightHeading = rightFoot.rotation;
        float weight = mentorReadyWeight;

        // Keep both feet under the standing clip while the hips settle between them.
        hips.position += transform.TransformDirection(new Vector3(0.032f * transfer, -0.025f, 0.024f)) * weight;
        SolveLimb(leftLeg, leftShin, leftFoot, leftBoot, transform.forward - transform.right * 0.16f);
        SolveLimb(rightLeg, rightShin, rightFoot, rightBoot, transform.forward + transform.right * 0.16f);
        leftFoot.rotation = leftHeading;
        rightFoot.rotation = rightHeading;

        if (chest != null)
            chest.rotation = Quaternion.AngleAxis(-4f * transfer * weight, transform.up) * chest.rotation;
        if (rightHand != null)
        {
            Vector3 grip = transform.TransformPoint(new Vector3(0.32f, 1.12f, 0.20f - 0.031f * transfer));
            SolveLimb(rightArm, rightForearm, rightHand, Vector3.Lerp(rightHand.position, grip, weight),
                transform.right * 0.4f - Vector3.up);
        }
        if (leftHand != null)
        {
            Vector3 offHand = transform.TransformPoint(new Vector3(-0.29f, 1.05f, 0.10f + 0.026f * transfer));
            SolveLimb(leftArm, leftForearm, leftHand, Vector3.Lerp(leftHand.position, offHand, weight),
                -transform.right * 0.4f - Vector3.up);
        }
    }

    void PoseMentorMovement()
    {
        if (IsReacting || IsGuarding || InLeap) return;

        float dash = Time.time - dashPoseStarted;
        if (dash >= 0f && dash < dashPoseDuration)
        {
            float drive = Mathf.Sin(Mathf.PI * dash / dashPoseDuration);
            ApplyWeight(new Vector3(0.025f, -0.085f, 0.09f) * drive, 9f * drive, 0f);
            if (spine != null)
                spine.rotation = Quaternion.AngleAxis(12f * drive, transform.right) * spine.rotation;
            return;
        }

        if (IsAttacking || Time.time >= recoveryEnd) return;
        float recovery = Mathf.SmoothStep(0f, 1f, (Time.time - recoveryStarted) / 0.18f)
            * Mathf.SmoothStep(0f, 1f, (recoveryEnd - Time.time) / 0.24f);
        if (rightHand != null)
        {
            Vector3 guard = transform.TransformPoint(new Vector3(0.37f, 1.13f, 0.22f));
            SolveLimb(rightArm, rightForearm, rightHand,
                Vector3.Lerp(rightHand.position, guard, recovery * 0.68f), transform.right - Vector3.up);
        }
    }

    bool loadedStrike;

    public void PlayHunterAttack(bool blood = false, bool counter = false)
    {
        loadedStrike = mentor && windupEnd >= 0f;
        windupEnd=-10f;
        swordSwingStarted=Time.time-(mentor?MeleeContact-MentorContact:0f);
        guardUntil=-10f;
        swingStartGrip = lastGripLocal;
        swingStartBlade = sampledGrip ? lastBladeLocal : Quaternion.identity;
        bloodSwing=blood;
        counterSwing = counter;
        releasedSweep = soundedSwing = false;
        heavySwing = Airborne || (loadedStrike && heavySwing);
        rangedSwing=false;
        swingSide=1-swingSide;
        if (bladeRibbon != null) bladeRibbon.Clear();
    }

    public float GroundSlashTime
    {
        get
        {
            float lead = mentor ? MeleeContact - MentorContact : 0f;
            float age = Time.time - swordSwingStarted - lead;
            float contactTime = MeleeContact - lead;
            // Source frames follow the existing contact schedule in both directions.
            const float contact = 0.268f;
            bool returningCut = swingSide == 0;
            // Skip the tail of the downstroke recovery on the rising cut.
            float start = returningCut ? (mentor ? 0.52f : 0.67f) : (mentor ? 0.10f : 0f);
            float end = returningCut ? 0f : 1f;
            if (age < contactTime)
                return Mathf.Lerp(start, contact, age / contactTime);
            return Mathf.Lerp(contact, end, (age - contactTime) / (MeleeDuration - MeleeContact));
        }
    }

    public void ShowCounterImpact(Vector3 contact, Vector3 incoming)
    {
        Vector3 edge = heldDagger != null ? heldDagger.up : transform.up;
        ThroneRoomDuelBurst.CounterImpact(contact, incoming, edge, swingSide == 0);
    }

    public void PlayRangedAttack()
    {
        if (bladeRibbon != null) bladeRibbon.Clear();
        windupEnd=-10f;
        swordSwingStarted=Time.time;
        loadedStrike=false;
        counterSwing = false;
        rangedSwing=true;
    }

    void PoseHunterAttack()
    {
        if(swordArc!=null)swordArc.enabled=false;
        if((Time.time<windupEnd || (mentor && WaitingForLeapCut && swordSwingStarted < windupStart)) && rightArm!=null)
        {
            float tension=Mathf.SmoothStep(0f,1f,Mathf.Clamp01((Time.time-windupStart)/Mathf.Max(0.01f,windupEnd-windupStart)));
            float coil = mentor && Airborne ? 1f - Mathf.SmoothStep(0f, 0.85f, leapClock / 0.18f) : 1f;
            ApplyWeight(new Vector3(0.085f,-0.08f,-0.10f)*tension*coil,-18f*tension*coil,0);
            if(chest!=null)chest.localRotation*=Quaternion.Euler(-12f*tension,-34f*tension,8f*tension);
            if(rightHand!=null)SolveLimb(rightArm,rightForearm,rightHand,
                Vector3.Lerp(rightHand.position,transform.TransformPoint(heavySwing?new Vector3(0.19f,1.85f,0.03f):new Vector3(0.45f,1.43f,-0.06f)),tension),transform.right-Vector3.up*0.8f);
            return;
        }
        float elapsed=Time.time-swordSwingStarted;
        float duration=rangedSwing?0.56f:MeleeDuration;
        if(swordArc!=null)swordArc.enabled=false;
        if(elapsed<0f||elapsed>=duration||rightArm==null)return;
        float t=elapsed/duration;
        // Wind up, accelerate through contact, then settle back to the base animation.
        float wind=Mathf.SmoothStep(0f,1f,Mathf.Clamp01(elapsed/0.16f));
        float cut=Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.17f,0.34f,elapsed));
        float settle=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.43f,duration,elapsed));
        float side=swingSide==0?1f:-1f;
        Vector3 windHand=swingSide==0?new Vector3(0.16f,1.42f,0.10f):new Vector3(0.49f,1.48f,-0.06f);
        Vector3 cutHand=Vector3.Lerp(windHand,swingSide==0?new Vector3(0.55f,1.02f,0.50f):new Vector3(-0.20f,1.02f,0.62f),cut);
        if (!rangedSwing && !heavySwing)
        {
            float arc = Mathf.Sin(Mathf.PI * cut);
            cutHand += new Vector3(0f, 0.09f * side, 0.19f) * arc;
            if (sampledGrip) cutHand = Vector3.Lerp(swingStartGrip, cutHand, wind);
        }
        if(heavySwing)cutHand=Vector3.Lerp(new Vector3(0.19f,1.85f,0.03f),new Vector3(0.13f,1.0f,0.69f),cut);
        if(rangedSwing)cutHand=new Vector3(0.28f,1.3f,0.62f);
        if (loadedStrike && sampledGrip)
            cutHand = Vector3.Lerp(swingStartGrip, cutHand, cut);
        float weight = loadedStrike ? settle : wind * settle;
        float hipTurn = rangedSwing ? cut : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.31f, elapsed));
        ApplyWeight(new Vector3(side*Mathf.Lerp(0.085f,-0.045f,cut),mentor ? -0.07f : -0.13f,Mathf.Lerp(-0.11f,0.20f,cut))*weight,
            Mathf.Lerp(-17f,27f,hipTurn)*side*weight,0.16f*cut*settle);
        if(chest!=null)chest.localRotation*=Quaternion.Euler(rangedSwing?-4f*weight:Mathf.Sin(cut*Mathf.PI)*(mentor ? 5f : 10f)*weight,
            rangedSwing?8f*weight:Mathf.Lerp(-24f,29f,cut)*side*weight,-side*3f*weight);
        if(heavySwing&&chest!=null)chest.localRotation*=Quaternion.Euler(Mathf.Lerp(-10f,mentor ? 7f : 14f,cut)*weight,0,0);
        float reachWeight = !rangedSwing && !heavySwing && sampledGrip ? settle : weight;
        Vector3 goal=Vector3.Lerp(rightHand.position, transform.TransformPoint(cutHand),reachWeight);
        SolveLimb(rightArm,rightForearm,rightHand,goal,transform.right-Vector3.up*0.8f);
        if (!rangedSwing && leftHand != null)
        {
            Vector3 counterbalance = Vector3.Lerp(new Vector3(-0.19f,1.24f,0.28f),
                new Vector3(-0.44f,1.05f,-0.13f),cut);
            SolveLimb(leftArm,leftForearm,leftHand,Vector3.Lerp(leftHand.position,
                transform.TransformPoint(counterbalance),weight),-transform.right - Vector3.up);
        }
        if(bladeRibbon!=null||rangedSwing||swordArc==null||t<0.29f||t>0.6f)return;
        float sweep=Mathf.Clamp01((t-0.29f)/0.31f);
        float fade=Mathf.Sin(sweep*Mathf.PI);
        swordArc.enabled=true;
        Vector3 center=transform.position+Vector3.up*1.15f;
        float tipAngle=Mathf.Lerp(-85f,85f,sweep)*side;
        for(int i=0;i<swordArc.positionCount;i++)
        {
            float u=i/(float)(swordArc.positionCount-1);
            float angle=(tipAngle-Mathf.Lerp(55f,0f,u)*side)*Mathf.Deg2Rad;
            Vector3 radial=transform.forward*Mathf.Cos(angle)+transform.right*Mathf.Sin(angle);
            swordArc.SetPosition(i,center+radial*(mentor?1.6f:1.18f)+Vector3.up*(Mathf.Sin(angle)*0.25f));
        }
        swordArc.widthCurve=new AnimationCurve(new Keyframe(0f,0f),new Keyframe(0.7f,0.055f*fade),new Keyframe(1f,0.008f));
        swordArc.widthMultiplier=1f;
        Color color=bloodSwing?new Color(1f,0.16f,0.22f,fade*0.78f):new Color(1f,0.82f,0.57f,fade*0.7f);
        swordArc.startColor=new Color(color.r,color.g,color.b,0f);
        swordArc.endColor=color;
    }

    public void StandInArena()
    {
        if (controller != null) controller.enabled = false;
        transform.SetPositionAndRotation(arenaRoot, Quaternion.LookRotation(Vector3.back));
        if (controller != null) controller.enabled = true;
        readyForCombat = true;
    }

    void PoseMentor()
    {
        if(director==null||readyForCombat)return;
        bool startDuel=director.stage==ThroneRoomDirector.ChapterStage.BossFight;
        if(startDuel&&entranceTime<0f)entranceTime=Time.time;
        float elapsed=entranceTime<0f?0f:Time.time-entranceTime;
        float seated=startDuel?1f-Mathf.SmoothStep(0,1,Mathf.Clamp01(elapsed/0.9f)):1f;
        if(startDuel&&elapsed>0.9f)
        {
            if(controller!=null&&!controller.enabled)controller.enabled=true;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01((elapsed-0.9f)/1.9f));
            Vector3 desired=Vector3.Lerp(seatRoot,arenaRoot,t);
            if(controller!=null&&controller.enabled)controller.Move(desired-transform.position);
            else transform.position=desired;
            if(t>=1f){readyForCombat=true;return;}
        }
        if(seated<0.001f||hips==null)return;
        PoseSeatedMentor(seated);
    }

    Vector3 previousFlameTip;
    ParticleSystem torchFlame, torchEmbers;
    bool sampledFlame;
    float emberCarry;

    void ConfigureTorch()
    {
        if (torch == null) return;
        foreach (var effect in torch.GetComponentsInChildren<ParticleSystem>(true))
        {
            if (effect.name == "fx_fire") torchFlame = effect;
            if (effect.name != "fx_sparks") continue;
            torchEmbers = effect;
            effect.gameObject.SetActive(true);
            effect.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = effect.main;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = effect.emission;
            emission.enabled = false;
            effect.Play(false);
        }
    }

    void PoseTorchBearer()
    {
        if (torchRim != null) torchRim.enabled = CarryTorch;
        if(torch==null)return;
        if (torch.gameObject.activeSelf != CarryTorch) torch.gameObject.SetActive(CarryTorch);
        if (!CarryTorch) return;
        Vector3 target=transform.TransformPoint(new Vector3(-0.31f,1.27f,0.35f));
        bool safe=leftHand!=null&&(leftHand.position-transform.position).sqrMagnitude<9f;
        if(safe)
        {
            SolveLimb(leftArm,leftForearm,leftHand,target,transform.TransformDirection(new Vector3(-1f,-0.4f,-0.3f)));
            target=leftHand.position;
        }
        Quaternion rotation=transform.rotation*Quaternion.Euler(0f, 0f, -6f);
        torch.SetPositionAndRotation(target-rotation*new Vector3(0,0.12f,0),rotation);
        torch.localScale=Vector3.one*0.85f;
        UpdateTorchFire();
    }

    void UpdateTorchFire()
    {
        if (torchFlame == null) return;
        Vector3 tip = torchFlame.transform.position;
        Vector3 delta = tip - previousFlameTip;
        previousFlameTip = tip;
        float dt = Time.deltaTime;
        bool continuous = sampledFlame && dt > 0f && delta.magnitude < 12f * dt;
        sampledFlame = true;
        Vector3 velocity = continuous && UsesDuelFootwork ? delta / dt : Vector3.zero;
        var force = torchFlame.forceOverLifetime;
        force.enabled = true;
        force.space = ParticleSystemSimulationSpace.World;
        force.x = Mathf.Clamp(-velocity.x * 2f, -10f, 10f);
        force.z = Mathf.Clamp(-velocity.z * 2f, -10f, 10f);
        if (torchEmbers == null) return;
        emberCarry += Mathf.Max(0f, velocity.magnitude - 1.7f) * dt * 7f;
        int count = Mathf.Min(6, Mathf.FloorToInt(emberCarry));
        emberCarry -= Mathf.Floor(emberCarry);
        for (int i = 0; i < count; i++)
        {
            var ember = new ParticleSystem.EmitParams {
                position = tip - delta * Random.value,
                velocity = Vector3.up * Random.Range(0.6f, 1.4f) - velocity * 0.16f + Random.insideUnitSphere * 0.45f,
                startSize = Random.Range(0.018f, 0.038f),
                startLifetime = Random.Range(0.20f, 0.45f),
                startColor = new Color(1f, 0.67f, 0.24f)
            };
            torchEmbers.Emit(ember, 1);
        }
    }

    static void SolveLimb(Transform upper,Transform lower,Transform end,Vector3 goal,Vector3 bendHint)
    {
        if(upper==null||lower==null||end==null)return;
        Vector3 start=upper.position;
        float a=Vector3.Distance(start,lower.position),b=Vector3.Distance(lower.position,end.position);
        if(a<0.02f||b<0.02f||a+b>2.5f)return;
        Vector3 direction=goal-start;
        float distance=Mathf.Clamp(direction.magnitude,Mathf.Abs(a-b)+0.001f,a+b-0.001f);
        direction=direction.sqrMagnitude>0.0001f?direction.normalized:Vector3.down;
        Vector3 bend=Vector3.ProjectOnPlane(bendHint,direction).normalized;
        if(bend.sqrMagnitude<0.1f)bend=Vector3.Cross(direction,Vector3.right).normalized;
        float along=(a*a-b*b+distance*distance)/(2f*distance);
        float height=Mathf.Sqrt(Mathf.Max(0,a*a-along*along));
        Vector3 joint=start+direction*along+bend*height;
        upper.rotation=Quaternion.FromToRotation(lower.position-start,joint-start)*upper.rotation;
        Vector3 reachable=start+direction*distance;
        lower.rotation=Quaternion.FromToRotation(end.position-lower.position,reachable-lower.position)*lower.rotation;
    }

    void OnDisable(){lastAction=-1;transitionPelvis=Vector3.zero;RestoreBasePose();if(bladeRibbon!=null)bladeRibbon.Clear();if(animatorFrozen&&animator!=null)animator.speed=savedAnimatorSpeed;animatorFrozen=false;}
    void OnDestroy()
    {
        if (poseHandler != null) poseHandler.Dispose();
        if (swordArc != null && swordArc.sharedMaterial != null) Destroy(swordArc.sharedMaterial);
        if (bloodPactMaterial != null) Destroy(bloodPactMaterial);
    }
}

}
