using UnityEngine;

// Follow, orbit, composition, clearance and impact spring adapted from
// finale/throne-room-20261206 / ThroneRoomPrototype/Assets/Scripts/ThroneRoomCamera.cs.
// The chapter supplies its own actors and dialogue; its map is not constrained to that prototype's square room.
[RequireComponent(typeof(Camera))]
public sealed class Room06Camera : MonoBehaviour
{
    public Transform target;
    public Room06Chapter chapter;
    [Header("Throne room third person camera")]
    public float explorationDistance=4.8f;
    public float duelDistance=5.4f;
    public float shoulderOffset=1.35f;
    public float orbitPitch=12f;
    public float orbitSensitivity=2.5f;
    public float smooth=6f;
    public float impactScale=1f;

    // Compatibility with the chapter's scene builder and existing screenshot tools.
    public float distance { get => explorationDistance; set => explorationDistance=Mathf.Clamp(value,3.8f,7f); }
    public float pitch { get => orbitPitch; set => orbitPitch=Mathf.Clamp(value,6f,32f); }
    public float yaw { get => orbitYaw; set { orbitYaw=value;movementYawOffset=0; } }
    public bool IsLocked => lockEnabled && IsDuel;
    public Transform LockedTarget => IsLocked ? Opponent : null;
    public Vector3 LastImpactOffset { get; private set; }
    public float ImpactFovOffset => fovKick;
    public bool CinematicActive => cinematicActive;
    public bool CinematicReturning => cinematicActive && cinematicReturning;
    public Vector3 CinematicFocus => cinematicFocus;

    Camera view;
    bool lockEnabled=true,wasDuel,initialized,hasFocus=true;
    float orbitYaw,movementYawOffset,lockAimYaw,stableFov,fovKick,parryFraming;
    float inputResumeAt,deflectionCloseUntil=float.NegativeInfinity;
    float bloodLockBreakTime=float.NegativeInfinity;
    Vector3 followedPosition,stablePosition,kick,kickVelocity,deflectionPoint,brokenSealPoint;
    Quaternion stableRotation;
    const float MinimumFollowClearance=2.2f;
    static readonly float[] ClearanceAngles={30f,-30f,60f,-60f,90f,-90f,120f,-120f,180f};
    static readonly float[] CinematicClearanceAngles={-22f,22f,-45f,45f,-75f,75f,-110f,110f,180f};
    Object cinematicOwner;
    Transform cinematicSubject;
    bool cinematicActive,cinematicReturning,savedLock;
    float savedYaw,savedPitch,savedExplorationDistance,savedDuelDistance,savedMovementYaw;
    float cinematicFov,returnElapsed,returnDuration,returnFov;
    Vector3 cinematicEye,cinematicFocus,returnPosition;
    Quaternion returnRotation;

    Transform Opponent => chapter && chapter.Combat ? chapter.Combat.CameraTarget : null;
    bool IsDuel => chapter && chapter.Combat && chapter.Combat.CameraEncounterActive && Opponent;
    bool InputAvailable => !cinematicActive && hasFocus && Time.unscaledTime>=inputResumeAt &&
        (!chapter || (!chapter.Overlay && (!chapter.Combat || !chapter.Combat.InputBlocked)));
    Vector3 PlayerAnchor => target.position+Vector3.up*1.30f;

    void Start()
    {
        view=GetComponent<Camera>();
        // The reference uses a free pointer and drag gestures, not a captured FPS cursor.
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        if(target)SnapToTarget();
    }

    public void SnapToTarget()
    {
        if(!target)return;
        if(!view)view=GetComponent<Camera>();
        followedPosition=target.position;
        kick=kickVelocity=Vector3.zero;
        fovKick=parryFraming=lockAimYaw=0;
        DesiredView(out var position,out var focus,out var fov);
        stablePosition=position;
        stableRotation=Quaternion.LookRotation(focus-position);
        stableFov=fov;
        transform.SetPositionAndRotation(stablePosition,stableRotation);
        view.fieldOfView=fov;
        initialized=true;
    }

    public void SetLock(bool enabled) => lockEnabled=enabled;

    // One owner submits a pose; this component remains the only writer of the
    // gameplay camera. Dialogue code never disables/re-enables the follow rig.
    public bool BeginCinematic(Object owner)
    {
        if(!owner || !target || (cinematicActive && cinematicOwner!=owner))return false;
        if(!view)view=GetComponent<Camera>();
        if(!initialized)SnapToTarget();
        if(!cinematicActive)
        {
            savedYaw=orbitYaw;savedPitch=orbitPitch;savedLock=lockEnabled;
            savedExplorationDistance=explorationDistance;savedDuelDistance=duelDistance;
            savedMovementYaw=movementYawOffset;
            cinematicEye=transform.position;cinematicFocus=PlayerAnchor;cinematicFov=view.fieldOfView;
        }
        cinematicOwner=owner;cinematicActive=true;cinematicReturning=false;
        kick=kickVelocity=Vector3.zero;fovKick=parryFraming=0;
        deflectionCloseUntil=bloodLockBreakTime=float.NegativeInfinity;
        return true;
    }

    public void SetCinematicPose(Object owner,Vector3 eye,Vector3 focus,float fov,Transform subject=null)
    {
        if(!cinematicActive || cinematicOwner!=owner)return;
        cinematicEye=eye;cinematicFocus=focus;cinematicFov=Mathf.Clamp(fov,30f,70f);
        cinematicSubject=subject;cinematicReturning=false;
    }

    public void EndCinematic(Object owner,float seconds=.45f)
    {
        if(!cinematicActive || cinematicOwner!=owner)return;
        RestoreOrbitSettings();
        if(seconds<=0 || !target){FinishCinematic();return;}
        if(cinematicReturning)return;
        cinematicReturning=true;returnElapsed=0;returnDuration=Mathf.Max(.05f,seconds);
        returnPosition=transform.position;returnRotation=transform.rotation;returnFov=view.fieldOfView;
    }

    void RestoreOrbitSettings()
    {
        orbitYaw=savedYaw;orbitPitch=savedPitch;lockEnabled=savedLock;
        explorationDistance=savedExplorationDistance;duelDistance=savedDuelDistance;
        movementYawOffset=savedMovementYaw;
    }

    void FinishCinematic()
    {
        if(!cinematicActive)return;
        RestoreOrbitSettings();
        cinematicActive=cinematicReturning=false;cinematicOwner=null;cinematicSubject=null;
        inputResumeAt=Time.unscaledTime+.08f;
        if(target)
        {
            SnapToTarget();
            if(chapter && chapter.World)chapter.World.UpdateCameraCutaway(transform.position,target.position);
        }
    }

    bool TickCinematic(float dt)
    {
        if(!cinematicActive)return false;
        if(!cinematicOwner){FinishCinematic();return false;}
        if(cinematicReturning)
        {
            returnElapsed+=dt;
            float t=Mathf.SmoothStep(0,1,Mathf.Clamp01(returnElapsed/returnDuration));
            DesiredView(out var normalPosition,out var normalFocus,out var normalFov);
            var rotation=Quaternion.LookRotation(normalFocus-normalPosition);
            Vector3 position=Vector3.Lerp(returnPosition,normalPosition,t);
            position=AvoidGeometry(PlayerAnchor,position);
            if(NeedsFollowClearance(position))position=normalPosition;
            transform.SetPositionAndRotation(position,Quaternion.Slerp(returnRotation,rotation,t));
            view.fieldOfView=Mathf.Lerp(returnFov,normalFov,t);
            cinematicFocus=Vector3.Lerp(cinematicFocus,PlayerAnchor,t);
            if(chapter && chapter.World)chapter.World.UpdateCameraCutaway(position,target.position);
            if(returnElapsed>=returnDuration)FinishCinematic();
            return true;
        }
        Vector3 eye=ClearCinematicPosition(cinematicFocus,cinematicEye,cinematicSubject,cinematicFov);
        // Leave the evidence in the upper half, above the unchanged dialogue.
        float distance=Vector3.Distance(eye,cinematicFocus);
        Vector3 aim=cinematicFocus-Vector3.up*(distance*Mathf.Tan(cinematicFov*.5f*Mathf.Deg2Rad)*.24f);
        if((aim-eye).sqrMagnitude<.001f)aim=eye+transform.forward;
        transform.SetPositionAndRotation(eye,Quaternion.LookRotation(aim-eye));
        view.fieldOfView=cinematicFov;
        LastImpactOffset=Vector3.zero;
        // Restore the world as a stage. A subject such as the rose window is
        // itself registered for follow cutaway; aiming that system at the prop
        // would hide the very object this shot is meant to show.
        if(chapter && chapter.World)chapter.World.UpdateCameraCutaway(eye,eye);
        return true;
    }

    bool IgnoreCinematicCollider(Collider collider,Transform subject)
    {
        return !collider || collider.gameObject.layer==9 ||
            (target && collider.transform.IsChildOf(target)) ||
            (subject && collider.transform.IsChildOf(subject));
    }

    Vector3 CastCinematicPosition(Vector3 focus,Vector3 desired,Transform subject,float radius)
    {
        Vector3 offset=desired-focus;
        float distance=offset.magnitude;
        if(distance<.001f)return desired;
        Vector3 direction=offset/distance;
        foreach(var hit in Physics.SphereCastAll(focus,radius,direction,distance,~0,QueryTriggerInteraction.Ignore))
        {
            if(IgnoreCinematicCollider(hit.collider,subject))continue;
            distance=Mathf.Min(distance,Mathf.Max(.08f,hit.distance-.08f));
        }
        return focus+direction*distance;
    }

    bool CinematicLensClear(Vector3 point,Transform subject,float radius)
    {
        foreach(var collider in Physics.OverlapSphere(point,radius,~0,QueryTriggerInteraction.Ignore))
            if(!IgnoreCinematicCollider(collider,subject))return false;
        return true;
    }

    Vector3 ClearCinematicPosition(Vector3 focus,Vector3 desired,Transform subject,float fov)
    {
        float radius=Mathf.Clamp(view.nearClipPlane*Mathf.Tan(fov*.5f*Mathf.Deg2Rad)*Mathf.Max(1,view.aspect),.20f,.38f);
        Vector3 offset=desired-focus;
        float ideal=offset.magnitude;
        Vector3 best=CastCinematicPosition(focus,desired,subject,radius);
        float bestDistance=Vector3.Distance(best,focus);
        bool bestClear=CinematicLensClear(best,subject,radius);
        if(bestClear && bestDistance>=Mathf.Min(1.1f,ideal*.52f))return best;
        float bestScore=bestClear ? bestDistance : -1000;
        foreach(float angle in CinematicClearanceAngles)
        {
            Vector3 candidate=CastCinematicPosition(focus,focus+Quaternion.AngleAxis(angle,Vector3.up)*offset,subject,radius);
            if(!CinematicLensClear(candidate,subject,radius))continue;
            float score=Vector3.Distance(candidate,focus)-Mathf.Abs(angle)*.004f;
            if(score<=bestScore)continue;
            best=candidate;bestScore=score;bestClear=true;
        }
        if(bestClear)return best;
        // A marker can be authored within a plinth. Try a raised ray rather than
        // place the near plane inside that solid when all horizontal rays fail.
        for(int i=1;i<=4;i++)
        {
            Vector3 raised=CastCinematicPosition(focus+Vector3.up*i*.35f,desired+Vector3.up*i*.35f,subject,radius);
            if(CinematicLensClear(raised,subject,radius))return raised;
        }
        return target ? ClearFollowPosition(desired) : best;
    }

    public void AlignMovementToView()
    {
        var rotation=initialized ? stableRotation : transform.rotation;
        Vector3 forward=Vector3.ProjectOnPlane(rotation*Vector3.forward,Vector3.up);
        if(forward.sqrMagnitude>.001f)
            movementYawOffset=Mathf.DeltaAngle(orbitYaw,Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg);
    }

    public Vector3 MovementDirection(Vector3 input)
    {
        // Camera clearance and impact do not turn held movement input. A new manual direction
        // explicitly aligns to the visible camera, as in the reference ThroneRoomPlayer.
        return Quaternion.Euler(0,orbitYaw+movementYawOffset,0)*Vector3.ClampMagnitude(input,1);
    }

    public void Pulse(Vector3 contact,float strength=.6f,float fov=-2f)
    {
        if(!IsDuel || !InputAvailable || impactScale<=0)return;
        Vector3 direction=transform.InverseTransformDirection(contact-transform.position).normalized;
        float side=direction.x>=0 ? 1 : -1;
        kickVelocity+=new Vector3(-side*.70f,.30f,-1.60f)*strength*impactScale;
        kickVelocity=Vector3.ClampMagnitude(kickVelocity,5);
        fovKick=Mathf.Clamp(fov*impactScale*.55f,-3,3.5f);
    }

    public void Pulse(float legacyStrength)
    {
        Vector3 contact=Opponent ? Opponent.position+Vector3.up :
            target ? target.position+target.forward+Vector3.up : transform.position+transform.forward;
        Pulse(contact,Mathf.Clamp(legacyStrength*10f,.08f,.8f),-1.5f);
    }

    public void FrameDeflection(Vector3 point)
    {
        if(!IsDuel)return;
        deflectionPoint=point;
        deflectionCloseUntil=Time.unscaledTime+.095f;
        Pulse(point,.87f,-2.15f);
    }

    public void FrameBloodLockBreak(Vector3 point)
    {
        brokenSealPoint=point;
        bloodLockBreakTime=Time.unscaledTime;
        Pulse(point,.8f,0);
    }

    void AdjustZoom(float scroll)
    {
        if(scroll==0)return;
        if(IsLocked)duelDistance=Mathf.Clamp(duelDistance-scroll*1.6f,4.3f,8.2f);
        else explorationDistance=Mathf.Clamp(explorationDistance-scroll*2f,3.8f,7f);
    }

    void UpdateLockAim(Vector3 cameraPosition,Vector3 playerFocus,float dt)
    {
        float desiredYaw=0;
        if(IsLocked)
        {
            Vector3 towardPlayer=Vector3.ProjectOnPlane(playerFocus-cameraPosition,Vector3.up);
            Vector3 towardOpponent=Vector3.ProjectOnPlane(Opponent.position-cameraPosition,Vector3.up);
            float angle=Vector3.SignedAngle(towardPlayer,towardOpponent,Vector3.up);
            float visibleSide=1-Mathf.InverseLerp(55,105,Mathf.Abs(angle));
            desiredYaw=Mathf.Clamp(angle*.32f,-11,11)*visibleSide;
        }
        lockAimYaw=Mathf.Lerp(lockAimYaw,desiredYaw,1-Mathf.Exp(-7*dt));
    }

    void DesiredView(out Vector3 position,out Vector3 focus,out float fov)
    {
        bool locked=IsLocked;
        Vector3 forward=Quaternion.Euler(0,orbitYaw,0)*Vector3.forward;
        Vector3 anchor=PlayerAnchor;
        float reach=locked ? duelDistance : explorationDistance;
        float angle=orbitPitch+(locked ? 3 : 0);
        float rise=Mathf.Tan(angle*Mathf.Deg2Rad)*reach;
        float shoulder=locked ? shoulderOffset*1.5f : shoulderOffset;
        fov=locked ? 62 : 58;
        focus=anchor+forward*(locked ? .9f : .55f);
        position=anchor-forward*(reach-.55f)+Vector3.Cross(Vector3.up,forward)*shoulder+Vector3.up*rise;
        // The original +/-16.8 metre single-room clamp cannot cover Room06's connected courts and wings.
        position.y=Mathf.Max(position.y,target.position.y+.75f);
        Vector3 clear=ClearFollowPosition(position);
        if(locked)
        {
            float desiredDistance=Vector3.Distance(anchor,position);
            float availableDistance=Vector3.Distance(anchor,clear);
            if(desiredDistance>.01f)
                fov+=4*Mathf.InverseLerp(.85f,.40f,availableDistance/desiredDistance);
        }
        position=clear;
    }

    bool NeedsFollowClearance(Vector3 position) =>
        (position-PlayerAnchor).sqrMagnitude<MinimumFollowClearance*MinimumFollowClearance;

    Vector3 ClearFollowPosition(Vector3 desired)
    {
        Vector3 anchor=PlayerAnchor;
        Vector3 proposed=AvoidGeometry(anchor,desired);
        if(!NeedsFollowClearance(proposed))return proposed;
        Vector3 offset=desired-anchor;
        Vector3 furthest=proposed;
        foreach(float angle in ClearanceAngles)
        {
            Vector3 candidate=AvoidGeometry(anchor,anchor+Quaternion.AngleAxis(angle,Vector3.up)*offset);
            if(!NeedsFollowClearance(candidate))return candidate;
            if((candidate-anchor).sqrMagnitude>(furthest-anchor).sqrMagnitude)furthest=candidate;
        }
        return furthest;
    }

    Vector3 AvoidGeometry(Vector3 focus,Vector3 desired)
    {
        Vector3 delta=desired-focus;
        float length=delta.magnitude;
        if(length<.01f)return desired;
        float clear=length;
        Transform opponent=Opponent;
        foreach(var hit in Physics.SphereCastAll(focus,.22f,delta/length,length,~0,QueryTriggerInteraction.Ignore))
        {
            Transform item=hit.collider.transform;
            // The prototype has one opponent; Room06 has several fighter colliders on layer 9.
            if(item.IsChildOf(target) || (opponent && item.IsChildOf(opponent)) || hit.collider.gameObject.layer==9)continue;
            clear=Mathf.Min(clear,Mathf.Max(.4f,hit.distance-.12f));
        }
        return focus+delta/length*clear;
    }

    void LateUpdate()
    {
        if(!target)return;
        if(TickCinematic(Mathf.Min(Time.unscaledDeltaTime,.1f)))return;
        if(!initialized || Vector3.Distance(followedPosition,target.position)>12)SnapToTarget();
        bool duel=IsDuel;
        if(duel && !wasDuel)lockEnabled=true;
        wasDuel=duel;
        bool drag=false;
        if(InputAvailable)
        {
            if(Input.GetKeyDown(KeyCode.Tab))SetLock(!lockEnabled);
            drag=Input.GetMouseButton(1) || ((Input.GetKey(KeyCode.LeftAlt)||Input.GetKey(KeyCode.RightAlt)) && Input.GetMouseButton(0));
            if(drag)
            {
                orbitYaw+=Input.GetAxis("Mouse X")*orbitSensitivity;
                orbitPitch=Mathf.Clamp(orbitPitch-Input.GetAxis("Mouse Y")*orbitSensitivity,6,32);
            }
            if(Input.touchCount>=2)
            {
                Vector2 delta=(Input.GetTouch(0).deltaPosition+Input.GetTouch(1).deltaPosition)*.5f;
                orbitYaw+=delta.x*.12f;
                orbitPitch=Mathf.Clamp(orbitPitch-delta.y*.1f,6,32);
            }
            AdjustZoom(Input.GetAxis("Mouse ScrollWheel"));
        }
        float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
        DesiredView(out var desired,out var focus,out var baseFov);
        bool parryBeat=duel && Time.unscaledTime<deflectionCloseUntil;
        parryFraming=Mathf.MoveTowards(parryFraming,parryBeat ? 1 : 0,dt*(parryBeat ? 9 : 5.4f));
        Transform opponent=Opponent;
        if(parryFraming>0 && opponent)
        {
            Vector3 centre=(target.position+opponent.position)*.5f+Vector3.up*1.25f;
            if(parryBeat)centre=Vector3.Lerp(centre,deflectionPoint,.45f);
            Vector3 axis=Vector3.ProjectOnPlane(opponent.position-target.position,Vector3.up).normalized;
            Vector3 side=Vector3.Cross(Vector3.up,axis);
            if(Vector3.Dot(desired-centre,side)<0)side=-side;
            Vector3 close=centre+side*2.9f-axis*2+Vector3.up*.53f;
            desired=Vector3.Lerp(desired,AvoidGeometry(centre,close),parryFraming);
            focus=Vector3.Lerp(focus,centre,parryFraming);
            baseFov=Mathf.Lerp(baseFov,42,parryFraming);
        }
        float blend=1-Mathf.Exp(-(IsLocked ? smooth+1.5f : smooth)*dt);
        stablePosition+=target.position-followedPosition;
        followedPosition=target.position;
        stablePosition=Vector3.Lerp(stablePosition,desired,blend);
        stablePosition=AvoidGeometry(PlayerAnchor,stablePosition);
        if(NeedsFollowClearance(stablePosition))stablePosition=ClearFollowPosition(desired);
        UpdateLockAim(stablePosition,focus,dt);
        Quaternion rotation=Quaternion.AngleAxis(lockAimYaw,Vector3.up)*Quaternion.LookRotation(focus-stablePosition);
        stableRotation=Quaternion.Slerp(stableRotation,rotation,1-Mathf.Exp(-10*dt));
        float remaining=dt;
        while(remaining>0)
        {
            float sub=Mathf.Min(remaining,.008f);
            kickVelocity+=(-kick*240-kickVelocity*25)*sub;
            kick+=kickVelocity*sub;remaining-=sub;
        }
        kick=Vector3.ClampMagnitude(kick,.25f);
        fovKick*=Mathf.Exp(-11*dt);
        LastImpactOffset=kick;
        stableFov=Mathf.Lerp(stableFov,baseFov,blend);
        Vector3 renderedPosition=stablePosition+stableRotation*kick;
        Quaternion renderedRotation=stableRotation*Quaternion.Euler(kick.y*4,0,-kick.x*5);
        float renderedFov=stableFov+fovKick;
        if(IsLocked && !drag && !parryBeat)
            ComposeBloodLockBreak(focus,ref renderedPosition,ref renderedRotation,ref renderedFov);
        Vector3 clearPosition=AvoidGeometry(PlayerAnchor,renderedPosition);
        if(NeedsFollowClearance(clearPosition))clearPosition=stablePosition;
        transform.SetPositionAndRotation(clearPosition,renderedRotation);
        view.fieldOfView=Mathf.Clamp(renderedFov,52-12*parryFraming,75);
        if(chapter && chapter.World)chapter.World.UpdateCameraCutaway(transform.position,target.position);
    }

    void ComposeBloodLockBreak(Vector3 followFocus,ref Vector3 position,ref Quaternion rotation,ref float fov)
    {
        float age=Time.unscaledTime-bloodLockBreakTime;
        if(age>=.57f)return;
        float strength=Mathf.SmoothStep(0,1,age/.12f)*
            (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.22f,.57f,age)));
        Vector3 back=Vector3.ProjectOnPlane(stablePosition-PlayerAnchor,Vector3.up).normalized;
        position+=(back*.91f+Vector3.up*.43f)*strength;
        Vector3 aim=Vector3.Lerp(followFocus,brokenSealPoint+Vector3.up*.24f,.25f);
        rotation=Quaternion.Slerp(rotation,Quaternion.LookRotation(aim-position),strength);
        fov+=3.4f*strength;
    }

    void OnApplicationFocus(bool focused)
    {
        hasFocus=focused;
        if(focused)inputResumeAt=Time.unscaledTime+.08f;
    }

    void OnDisable()
    {
        if(cinematicActive)FinishCinematic();
        Cursor.lockState=CursorLockMode.None;
        Cursor.visible=true;
        if(chapter && chapter.World && target)
            chapter.World.UpdateCameraCutaway(target.position+Vector3.up*1.15f,target.position);
    }
}
