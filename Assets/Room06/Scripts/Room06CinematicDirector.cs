using System.Collections.Generic;
using UnityEngine;

// Chapter-owned framing adapted from the upstream courtyard/crypt reveals and
// DemoCamera.Conversation (main 72f8ddbc). Story retains every word, option and
// transaction. This component never moves actors or changes the game clock.
[DefaultExecutionOrder(30), DisallowMultipleComponent]
public sealed class Room06CinematicDirector : MonoBehaviour
{
    public bool Active { get; private set; }
    public bool IsReturning => returning;
    public bool BlocksInput => Active || returning || Time.frameCount<=releasedThroughFrame;
    public string ContextId { get; private set; }="";
    public int PageRevision { get; private set; }=-1;
    public string CurrentShot { get; private set; }="";
    public float ShotProgress => duration>0 ? Mathf.Clamp01(elapsed/duration) : 0;
    public Vector3 FocusPoint { get; private set; }
    public Transform SubjectTransform { get; private set; }
    public float Letterbox { get; private set; }
    public float TitleAlpha => Active && ContextId=="arrival" && !repeatVisit ? ArrivalTitle(elapsed) : 0;
    public float Fade { get; private set; }

    struct Shot
    {
        public string name;
        public Vector3 from,to,focus,endFocus;
        public float seconds,fov,endFov;
        public Transform subject;
    }
    struct ParticleClock
    {
        public ParticleSystem particle;
        public bool unscaled;
    }

    Room06Chapter chapter;
    Room06Camera rig;
    Animator actorAnimator;
    AnimatorUpdateMode animatorMode;
    float animatorSpeed;
    bool animatorOwned,performanceOwned,returning,repeatVisit,hasFocus=true;
    int observedRevision=-1,suppressedRevision=-1,releasedThroughFrame=-1,currentPage=-1;
    float elapsed,duration,returnElapsed,returnLetterbox;
    Light bounce;
    readonly List<Shot> shots=new List<Shot>();
    readonly List<ParticleClock> particleClocks=new List<ParticleClock>();
    readonly HashSet<string> visited=new HashSet<string>();
    const float ReturnSeconds=.5f;

    public void Bind(Room06Chapter owner)
    {
        if(chapter && chapter!=owner)Cancel(true);
        chapter=owner;
        rig=owner && owner.View ? owner.View.GetComponent<Room06Camera>() : null;
        observedRevision=suppressedRevision=-1;
    }

    void Update()
    {
        if(!chapter || !chapter.Story || !chapter.Hunter || !rig)
        {
            if(Active || returning)Cancel(true);
            return;
        }
        var story=chapter.Story;
#if ROOM06_FORMAL_PROJECT
        // The formal project owns a shared, animated field journal. Its opening
        // and closing also reserve input, so it must never conceal a live shot.
        if(FieldNotesJournal.BlocksInput)
        {
            if(Active || returning)Cancel(true);
            return;
        }
#endif
        if(!hasFocus || chapter.Paused || chapter.MapOpen || chapter.Boundary!=null ||
            story.State==null || story.State.hp<=0 || story.State.combatInProgress)
        {
            if(Active || returning)Cancel(true);
            return;
        }

        // Chapter has already handled this frame's choice. Reading the final
        // revision coalesces Choose's Close -> Show without a one-frame return.
        int revision=story.PresentationRevision;
        if(revision!=observedRevision)
        {
            observedRevision=revision;PageRevision=revision;
            string context=story.PresentationContext??"";
            if(!story.IsModal)
            {
                if(Active)Cancel();
            }
            else if(!Eligible(context))
            {
                if(Active || returning)Cancel(true);
            }
            else if(revision!=suppressedRevision &&
                    (!Active || context!=ContextId || currentPage!=story.PresentationPage))
                Begin(context,story.PresentationPage);
        }

        float dt=Mathf.Min(Time.unscaledDeltaTime,.1f);
        if(Active)
        {
            if(!story.IsModal){Cancel();return;}
            elapsed=Mathf.Min(duration,elapsed+dt);
            Letterbox=Mathf.MoveTowards(Letterbox,1,dt/ .32f);
            Sample();
        }
        else if(returning)
        {
            returnElapsed+=dt;
            float progress=Mathf.Clamp01(returnElapsed/ReturnSeconds);
            Letterbox=returnLetterbox*(1-Mathf.SmoothStep(0,1,progress));
            Fade=0;
            if(!rig.CinematicActive || returnElapsed>ReturnSeconds+.15f)
            {
                if(rig.CinematicActive)rig.EndCinematic(this,0);
                returning=false;Letterbox=Fade=0;ContextId=CurrentShot="";SubjectTransform=null;
                releasedThroughFrame=Time.frameCount+1;
            }
        }
    }

    static bool Eligible(string context)
    {
        switch(context)
        {
            case "arrival":case "checkpoint":case "font":case "altar":case "record":
            case "training":case "bell":case "throne":case "return":case "archive":
            case "vestry":case "cacheWest":case "cacheSouth":return true;
            default:return false;
        }
    }

    void Begin(string context,int page)
    {
        Transform station=chapter.World ? chapter.World.Target(context) : null;
        if(context!="arrival" && (!station || Vector3.Distance(station.position,chapter.Hunter.position)>9f))
        {
            // Journal replay can open a record while the hunter is across the
            // map. Keep the normal view rather than fly to an unrelated room.
            Cancel(true);CurrentShot="remote-context/no-takeover";
            return;
        }
        if(!rig.BeginCinematic(this))return;
        if(chapter.Combat && chapter.Combat.Motion)chapter.Combat.Motion.Stop(false);
        Active=true;returning=false;ContextId=context;currentPage=page;
        PageRevision=chapter.Story.PresentationRevision;
        string visitKey=context+"/"+page;
        repeatVisit=!visited.Add(visitKey);
        elapsed=duration=0;Fade=0;shots.Clear();
        BuildShots(context,page);
        if(repeatVisit)
        {
            // A repeat gets one brief settling shot, keeping the actual page
            // immediately usable. It does not replay a multi-shot reveal.
            Shot final=shots[shots.Count-1];
            final.from=Vector3.Lerp(final.from,final.to,.65f);final.seconds=.7f;
            shots.Clear();shots.Add(final);
        }
        foreach(var shot in shots)duration+=shot.seconds;
        PreparePerformance();
        Sample();
    }

    Vector3 Anchor(string id)
    {
        var point=chapter.World ? chapter.World.Target(id) : null;
        return point ? point.position : chapter.Hunter.position;
    }
    Vector3 WorldPoint(Vector3 point) => chapter.World ? chapter.World.transform.TransformPoint(point) : point;

    void Add(string name,string site,Vector3 from,Vector3 to,Vector3 focus,float seconds,float fov,
        float endFov=0,Vector3? endFocus=null,Transform subject=null)
    {
        shots.Add(new Shot {name=name,from=from,to=to,focus=focus,endFocus=endFocus??focus,
            seconds=seconds,fov=fov,endFov=endFov>0 ? endFov : fov,
            subject=subject ? subject : chapter.World ? chapter.World.Target(site) : null});
    }

    void Evidence(string site,Vector3 focusOffset,Vector3 eyeOffset,float fov=42,float seconds=2.5f)
    {
        Vector3 anchor=Anchor(site),focus=anchor+focusOffset;
        Vector3 from=anchor+eyeOffset;
        Add(site+".evidence",site,from,Vector3.Lerp(from,focus,.12f),focus,seconds,fov,fov-2);
    }

    void HunterReaction(string name,float seconds=1.6f)
    {
        var hunter=chapter.Hunter;
        Vector3 forward=Vector3.ProjectOnPlane(hunter.forward,Vector3.up).normalized;
        if(forward.sqrMagnitude<.1f)forward=Vector3.forward;
        Vector3 side=Vector3.Cross(Vector3.up,forward);
        Vector3 focus=hunter.position+Vector3.up*1.34f;
        Vector3 eye=hunter.position+forward*3.0f+side*1.55f+Vector3.up*1.9f;
        Add(name,"",eye,eye-forward*.22f-side*.12f,focus,seconds,43,42,null,hunter);
    }

    void BuildShots(string context,int page)
    {
        switch(context)
        {
            case "arrival":
                Add("arrival.rose-window","throne",WorldPoint(new Vector3(2.5f,6.2f,33.8f)),
                    WorldPoint(new Vector3(1.1f,5.8f,35f)),WorldPoint(new Vector3(0,6.8f,40.1f)),1.75f,52,48);
                Evidence("altar",new Vector3(0,1.46f,0),new Vector3(-3.2f,2.5f,-3.2f),45,1.85f);
                HunterReaction("arrival.hunter",1.6f);
                break;
            case "checkpoint":
                Evidence(context,new Vector3(-1.02f,1.43f,0),new Vector3(1.7f,2.1f,-2.5f),44,1.6f);break;
            case "font":
                Evidence(context,new Vector3(0,1.12f,0),new Vector3(2.2f,2.1f,-2.2f),42);break;
            case "altar":
                Evidence(context,new Vector3(0,1.48f,0),new Vector3(-2.8f,2.4f,-2.4f),44,3.2f);break;
            case "archive":
                Evidence(context,new Vector3(-.2f,1.23f,-.05f),new Vector3(2.3f,2.5f,-2.6f),40,3.2f);break;
            case "vestry":
                Evidence(context,new Vector3(0,1.25f,0),new Vector3(-2.5f,2.3f,-2.4f),42,3.2f);break;
            case "record":
                if(page==0)
                    Evidence(context,new Vector3(0,1.2f,0),new Vector3(2.1f,2.3f,-2.1f),43,3.2f);
                else if(page==1)
                {
                    Vector3 center=Anchor(context);
                    Add("record.crossed-date",context,center+new Vector3(1.5f,2.65f,-1.5f),
                        center+new Vector3(.95f,2.4f,-1.5f),center+new Vector3(0,1.22f,0),3.2f,38,36);
                }
                else
                {
                    HunterReaction("record.hunter-reaction",1.5f);
                    Evidence(context,new Vector3(0,1.2f,0),new Vector3(-1.8f,2.2f,-2.1f),41,2.1f);
                }
                break;
            case "training":
                Evidence(context,new Vector3(0,1.45f,0),new Vector3(-2.5f,2.2f,-2.3f),45,page>0 ? 1.15f : 2.5f);
                if(page>0)
                {
                    Vector3 barrier=Anchor("barrier");
                    Add("training.blood-seal","barrier",barrier+new Vector3(2.0f,2.4f,-3.4f),
                        barrier+new Vector3(1.25f,2.1f,-3.0f),barrier+Vector3.up*1.6f,2.1f,44,40);
                }
                break;
            case "bell":
                Evidence(context,new Vector3(-.68f,2.5f,.22f),new Vector3(2.8f,2.4f,-1.7f),43);break;
            case "throne":
                Evidence(context,new Vector3(0,2.0f,1.0f),new Vector3(3.0f,2.6f,-3.5f),47,3.2f);break;
            case "return":
                Evidence(context,new Vector3(0,.6f,-.2f),new Vector3(2.0f,2.0f,2.6f),46,2.0f);break;
            default:
                Evidence(context,new Vector3(0,.75f,0),new Vector3(2.0f,2.1f,-2.2f),43,1.6f);break;
        }
    }

    void Sample()
    {
        if(shots.Count==0)return;
        float cursor=0;
        int selected=shots.Count-1;
        float local=1;
        Fade=0;
        for(int i=0;i<shots.Count;i++)
        {
            float end=cursor+shots[i].seconds;
            if(i<shots.Count-1)Fade=Mathf.Max(Fade,1-Mathf.SmoothStep(0,1,Mathf.Abs(elapsed-end)/.16f));
            if(elapsed<=end || i==shots.Count-1)
            {
                selected=i;local=Mathf.Clamp01((elapsed-cursor)/Mathf.Max(.001f,shots[i].seconds));
                break;
            }
            cursor=end;
        }
        Shot shot=shots[selected];
        float t=Mathf.SmoothStep(0,1,local);
        FocusPoint=Vector3.Lerp(shot.focus,shot.endFocus,t);SubjectTransform=shot.subject;
        CurrentShot=shot.name;
        rig.SetCinematicPose(this,Vector3.Lerp(shot.from,shot.to,t),FocusPoint,Mathf.Lerp(shot.fov,shot.endFov,t),SubjectTransform);
        if(bounce)
        {
            bounce.transform.position=FocusPoint+Vector3.up*.5f+(chapter.Hunter.position-FocusPoint).normalized*.8f;
            bounce.intensity=ContextId=="arrival" && selected==0 ? .25f : .8f;
            bounce.color=ContextId=="font" ? new Color(.57f,.78f,.85f) : new Color(1,.78f,.57f);
        }
    }

    void PreparePerformance()
    {
        if(!performanceOwned)
        {
            performanceOwned=true;
            foreach(var animator in chapter.Hunter.GetComponentsInChildren<Animator>())
                if(animator.isHuman && animator.avatar && animator.avatar.isValid){actorAnimator=animator;break;}
            if(actorAnimator)
            {
                animatorMode=actorAnimator.updateMode;animatorSpeed=actorAnimator.speed;
                actorAnimator.updateMode=AnimatorUpdateMode.UnscaledTime;animatorOwned=true;
            }
            foreach(var particle in chapter.Hunter.GetComponentsInChildren<ParticleSystem>())
            {
                var main=particle.main;
                particleClocks.Add(new ParticleClock {particle=particle,unscaled=main.useUnscaledTime});
                main.useUnscaledTime=true;
            }
        }
        if(!bounce)
        {
            bounce=new GameObject("Room06 narrative bounce").AddComponent<Light>();
            bounce.transform.SetParent(transform,false);bounce.type=LightType.Point;
            bounce.range=3.8f;bounce.intensity=.8f;bounce.shadows=LightShadows.None;
        }
        bounce.enabled=true;
    }

    void RestorePerformance()
    {
        if(animatorOwned && actorAnimator)
        {
            actorAnimator.updateMode=animatorMode;actorAnimator.speed=animatorSpeed;
        }
        animatorOwned=performanceOwned=false;actorAnimator=null;
        foreach(var item in particleClocks)
            if(item.particle){var main=item.particle.main;main.useUnscaledTime=item.unscaled;}
        particleClocks.Clear();
        if(bounce){bounce.enabled=false;Destroy(bounce.gameObject);bounce=null;}
    }

    public void SkipMotion()
    {
        if(Active){elapsed=duration;Sample();}
        else if(returning)Cancel(true);
    }

    public void Cancel(bool immediate=false)
    {
        if(chapter && chapter.Story)suppressedRevision=chapter.Story.PresentationRevision;
        if(!Active && !returning)return;
        Active=false;RestorePerformance();
        if(rig)rig.EndCinematic(this,immediate ? 0 : ReturnSeconds);
        if(immediate || !rig || !rig.CinematicActive)
        {
            returning=false;Letterbox=Fade=0;ContextId=CurrentShot="";
            SubjectTransform=null;releasedThroughFrame=Time.frameCount+1;
        }
        else if(!returning)
        {
            returning=true;returnElapsed=0;returnLetterbox=Letterbox;
        }
    }

    static float ArrivalTitle(float seconds)
    {
        if(seconds<.6f || seconds>=5.2f)return 0;
        if(seconds<1.8f)return Mathf.SmoothStep(0,1,(seconds-.6f)/1.2f);
        return seconds<4 ? 1 : 1-Mathf.SmoothStep(0,1,(seconds-4)/1.2f);
    }
    void OnApplicationFocus(bool focused){hasFocus=focused;if(!focused)Cancel(true);}
    void OnDisable(){Cancel(true);RestorePerformance();}
    void OnDestroy(){Cancel(true);RestorePerformance();}
}
