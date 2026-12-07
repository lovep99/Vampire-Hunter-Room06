using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VampireCombatTest
{
    [DefaultExecutionOrder(-100)]
    public sealed class CombatArena : MonoBehaviour
    {
        public CombatFighter hero;
        public CombatFighter[] enemies;
        public Camera view;
        public bool Paused { get; private set; }
        public bool automated;
        public int healingCharges = 2;
        public float yaw = 0, pitch = 22, distance = 5;
        float nextAttackAt, lastTurn, lockOccluded;
        float lookResumeAt,nextWheelSwitch,wheelAccumulator;
        int lastWheelDirection;
        readonly CombatCameraRig cameraRig=new CombatCameraRig();
        public CombatCameraRig CameraRig => cameraRig;
        public float CameraYaw => cameraRig.Initialized ? cameraRig.Yaw : yaw;
        public Vector3 ComboAimDirection => Quaternion.Euler(0,yaw,0)*Vector3.forward;
        public Vector3 BeginComboAim()
        {
            yaw=CameraYaw; // Begin at the visible heading; never restore a stale pre-lock yaw.
            cameraRig.StopOrbit();
            return ComboAimDirection;
        }
        float feedbackUntil;
        Vector3 feedbackPosition;
        bool parryFeedback, victory;
        CombatFighter locked;
        readonly List<string> actionLog = new List<string>();
        AudioSource sound;
        AudioClip hitTone, guardTone;
        Texture2D lockDot;
        GUIStyle title, text, small, center;
        float uiScale = 1;
        bool inspecting;
        int inspectActor;
        Vector2 inspectScroll;
        public CombatFighter Locked => locked;
        public void SetChapterTarget(CombatFighter value) { SetLocked(value); }
        internal static int StableId(UnityEngine.Object value)
        {
#if UNITY_6000_6_OR_NEWER
            return value.GetEntityId().GetHashCode();
#else
            return value.GetInstanceID();
#endif
        }

        public bool TryGetLockMarker(out Vector3 viewport)
        {
            viewport=Vector3.zero;
            if(!locked || !locked.Alive || !hero.Alive || !view || inspecting)return false;
            viewport=view.WorldToViewportPoint(locked.transform.position+Vector3.up*1.25f);
            return viewport.z>view.nearClipPlane && viewport.x>=0 && viewport.x<=1 && viewport.y>=0 && viewport.y<=1;
        }

        void Start()
        {
            sound = gameObject.AddComponent<AudioSource>();
            hitTone = Tone("Blade impact",150,.07f);
            guardTone = Tone("Guard impact",720,.11f);
            foreach (var fighter in enemies.Concat(new[]{hero}))
                fighter.motion.Transition += (before,after) => Log(fighter.label+": "+before+" > "+after);
            Capture(false);
        }
        AudioClip Tone(string label,float hz,float duration)
        {
            const int frequency=22050;
            var data = new float[(int)(duration*frequency)];
            for(int i=0;i<data.Length;i++)
                data[i]=Mathf.Sin(i*2*Mathf.PI*hz/frequency)*.12f*(1-(float)i/data.Length);
            var clip=AudioClip.Create(label,data.Length,1,frequency,false);clip.SetData(data,0);return clip;
        }
        void Log(string value)
        { actionLog.Add(value);if(actionLog.Count>6) actionLog.RemoveAt(0); }
        void Capture(bool captured)
        {
            if(captured && Cursor.lockState!=CursorLockMode.Locked)lookResumeAt=Time.unscaledTime+.08f;
            Cursor.lockState=captured?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!captured;
        }

        void Update()
        {
            if(!Paused)ValidateLock(Time.deltaTime);
            if(automated) return;
            if(Input.GetKeyDown(KeyCode.Escape))
            { SetPause(!Paused);return; }
            if(Paused) return;
            if(Input.GetKeyDown(KeyCode.F8))
            {
                if(inspecting) { Restart();return; }
                inspecting=true;SetLocked(null);Capture(false);
                foreach(var fighter in enemies.Concat(new[]{hero})) fighter.hasControl=false;
                hero.moveInput=Vector3.zero;
            }
            if(inspecting)
            {
                if(Input.GetMouseButton(1))
                {ApplyLook(new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y")));}
                distance=Mathf.Clamp(distance-Input.mouseScrollDelta.y*.35f,1.5f,8);
                return;
            }
            if(Input.GetKeyDown(KeyCode.Tab)) Capture(Cursor.lockState!=CursorLockMode.Locked);
            if(!hero.Alive)
            { if(Input.GetKeyDown(KeyCode.Return)) Restart();return; }
            if(Input.GetKeyDown(KeyCode.V)) yaw=hero.transform.eulerAngles.y;
            if(Cursor.lockState==CursorLockMode.Locked)
            {
                ApplyLook(new Vector2(Input.GetAxis("Mouse X"),Input.GetAxis("Mouse Y")));
            }
            Vector3 input=new Vector3(Input.GetAxisRaw("Horizontal"),0,Input.GetAxisRaw("Vertical"));
            hero.moveInput=Quaternion.Euler(0,CameraYaw,0)*Vector3.ClampMagnitude(input,1);
            hero.sprint=Input.GetKey(KeyCode.LeftShift);
            if(Input.GetMouseButtonDown(2) && !OverPanel())
            { ToggleTargetLock();if(locked)Capture(true); }
            float wheel=Input.mouseScrollDelta.y;
            if(Mathf.Abs(wheel)>.01f)ScrollTargets(wheel);
            hero.target=locked;
            if(hero.guardStyle==GuardStyle.Held)
                hero.SetGuardHeld(Cursor.lockState==CursorLockMode.Locked && !OverPanel() && Input.GetMouseButton(1));
            bool captureClick=Cursor.lockState!=CursorLockMode.Locked && Input.GetMouseButtonDown(0);
            if(captureClick && !OverPanel()) Capture(true);
            if(Cursor.lockState==CursorLockMode.Locked && !captureClick)
            {
                if(Input.GetMouseButtonDown(0)) hero.Request(CombatCommand.Light);
                if(hero.guardStyle==GuardStyle.LegacyTimed && Input.GetMouseButtonDown(1)) hero.Request(CombatCommand.Guard);
                if(Input.GetKeyDown(KeyCode.R)) hero.Request(CombatCommand.Special);
                if(Input.GetKeyDown(KeyCode.Space)) hero.Request(CombatCommand.Roll);
                if(Input.GetKeyDown(KeyCode.F)) hero.Request(CombatCommand.Equip);
                if(Input.GetKeyDown(KeyCode.H) && healingCharges>0 && hero.TryHeal()) healingCharges--;
            }
        }
        public void ApplyLook(Vector2 delta)
        {
            if(Paused || Time.unscaledTime<lookResumeAt)return;
            delta.x=Mathf.Clamp(delta.x,-12,12);delta.y=Mathf.Clamp(delta.y,-12,12);
            if((!locked || hero.SteeringAttack) && Mathf.Abs(delta.x)>.006f)yaw+=delta.x*1.7f;
            if(Mathf.Abs(delta.y)>.006f)pitch=Mathf.Clamp(pitch-delta.y*1.2f,12,55);
        }
        public bool ToggleTargetLock()
        {
            if(Paused || inspecting || !hero || !hero.Alive)return false;
            SetLocked(locked ? null : FindLock());
            return locked;
        }
        void SetLocked(CombatFighter next)
        {
            if(next==locked)return;
            if(!next && cameraRig.Initialized){yaw=cameraRig.Yaw;pitch=cameraRig.Pitch;cameraRig.StopOrbit();}
            locked=next;hero.target=next;lockOccluded=0;wheelAccumulator=0;
            nextWheelSwitch=0;lastWheelDirection=0;
        }
        void ValidateLock(float dt)
        {
            if(!locked)return;
            if(!hero.Alive || !locked.Alive || Vector3.Distance(hero.transform.position,locked.transform.position)>14)
            {SetLocked(null);return;}
            lockOccluded=Visible(hero,locked)?0:lockOccluded+dt;
            if(lockOccluded>1)SetLocked(null);
        }
        public void ScrollTargets(float wheel)
        {
            if(Paused || inspecting || !hero.Alive || Mathf.Abs(wheel)<.01f)return;
            if(!locked){distance=Mathf.Clamp(distance-wheel*.35f,3,8);return;}
            int direction=wheel>0?1:-1;
            if(direction==lastWheelDirection && Time.unscaledTime<nextWheelSwitch)return;
            if(wheelAccumulator*wheel<0)wheelAccumulator=0;
            wheelAccumulator+=wheel;
            if(Mathf.Abs(wheelAccumulator)<.25f)return;
            CycleLock(direction);wheelAccumulator=0;lastWheelDirection=direction;nextWheelSwitch=Time.unscaledTime+.18f;
        }
        bool OverPanel()
        {
            Vector2 p=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/uiScale;
            return new Rect(18,18,360,220).Contains(p) || new Rect(18,Screen.height/uiScale-95,630,85).Contains(p);
        }
        void LateUpdate()
        {
            if(!hero || !view || Paused)return;
            Transform subject=inspecting ? new[]{hero}.Concat(enemies).ToArray()[inspectActor].transform : hero.transform;
            cameraRig.Tick(view,subject,!inspecting && !hero.SteeringAttack && locked && locked.Alive ? locked.transform : null,
                yaw,pitch,distance,Time.unscaledDeltaTime);
        }
        public CombatFighter Assist(CombatFighter source)
        {
            if(!source.player) return hero;
            return enemies.Where(e=>e.Alive && Vector3.Distance(source.transform.position,e.transform.position)<2.7f &&
                Vector3.Dot(source.transform.forward,(e.transform.position-source.transform.position).normalized)>.72f && Visible(source,e))
                .OrderBy(e=>(e.transform.position-source.transform.position).sqrMagnitude).FirstOrDefault();
        }
        IEnumerable<CombatFighter> LockCandidates()
        {return enemies.Where(e=>e && e.Alive && (hero.transform.position-e.transform.position).sqrMagnitude<=144 && Visible(hero,e));}
        CombatFighter FindLock()
        {
            return LockCandidates().OrderBy(e=>(hero.transform.position-e.transform.position).sqrMagnitude)
                .ThenBy(e=>StableId(e)).FirstOrDefault();
        }
        void CycleLock(int direction)
        {
            var list=LockCandidates().OrderBy(e=>Mathf.Atan2((e.transform.position-hero.transform.position).x,
                (e.transform.position-hero.transform.position).z)).ThenBy(e=>StableId(e)).ToList();
            if(list.Count==0){SetLocked(null);return;}
            int index=list.IndexOf(locked);
            if(index<0)index=direction>0?-1:0;
            SetLocked(list[(index+direction+list.Count)%list.Count]);
        }
        public bool Visible(CombatFighter from,CombatFighter to)
        {
            Vector3 a=from.transform.position+Vector3.up*.95f,b=to.transform.position+Vector3.up*.95f;
            return !Physics.Linecast(a,b,1<<8,QueryTriggerInteraction.Ignore);
        }
        public bool HasThreat(float range) => enemies.Any(e=>e.Alive && Vector3.Distance(hero.transform.position,e.transform.position)<range);
        public bool OtherAttacking(CombatFighter except) => enemies.Any(e=>e!=except && e.Alive && e.State==CombatState.Attack);
        public bool TryAttackTurn(CombatFighter candidate)
        {
            if(Time.time<nextAttackAt || OtherAttacking(candidate)) return false;
            // Nearer visible enemies get the opportunity; avoids distant actors reserving the turn.
            var nearest=enemies.Where(e=>e.Alive && e.State==CombatState.Free && Visible(e,hero))
                .OrderBy(e=>(e.transform.position-hero.transform.position).sqrMagnitude).FirstOrDefault();
            if(nearest!=candidate && Time.time-lastTurn<2.2f) return false;
            nextAttackAt=Time.time+.65f;lastTurn=Time.time;return true;
        }
        public void Feedback(Vector3 position,bool parry)
        {
            feedbackPosition=position;feedbackUntil=Time.time+.18f;parryFeedback=parry;
            if(sound) sound.PlayOneShot(parry?guardTone:hitTone);
        }
        public void Killed(CombatFighter fighter)
        {
            if(locked==fighter || fighter==hero)SetLocked(null);
            victory=enemies.All(e=>!e.Alive);
            Log(fighter.label+" defeated");
            if(fighter==hero) Capture(false);
        }
        public void SetPause(bool value)
        {
            Paused=value;Time.timeScale=value?0:1;
            hero.moveInput=Vector3.zero;Capture(!value);
        }
        void OnApplicationFocus(bool focused)
        {
            if (!focused && !automated && hero)
            { hero.SetGuardHeld(false); hero.moveInput=Vector3.zero; hero.sprint=false; }
        }
        public void Restart()
        {
            Time.timeScale=1;
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(SceneManager.GetActiveScene().path,new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
#endif
        }
        void OnDestroy()
        {Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;if(hitTone)Destroy(hitTone);if(guardTone)Destroy(guardTone);if(lockDot)Destroy(lockDot);}
        void Styles()
        {
            title=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(.85f,.92f,1);
            text=new GUIStyle(GUI.skin.label){fontSize=14};text.normal.textColor=new Color(.8f,.86f,.9f);
            small=new GUIStyle(text){fontSize=12};center=new GUIStyle(text){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            lockDot=new Texture2D(32,32,TextureFormat.RGBA32,false){name="Lock dot",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            for(int y=0;y<32;y++)for(int x=0;x<32;x++)
            {
                float radius=new Vector2((x-15.5f)/15.5f,(y-15.5f)/15.5f).magnitude;
                lockDot.SetPixel(x,y,new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.78f,1,radius))));
            }
            lockDot.Apply();
        }
        void Bar(Rect rect,float percent,Color color,string label)
        {
            Color previous=GUI.color;GUI.color=new Color(.08f,.10f,.14f,.95f);GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color=color;GUI.DrawTexture(new Rect(rect.x,rect.y,rect.width*Mathf.Clamp01(percent),rect.height),Texture2D.whiteTexture);
            GUI.color=previous;GUI.Label(rect,label,center);
        }
        void OnGUI()
        {
            if(!hero) return;if(title==null) Styles();
            uiScale=Mathf.Clamp(Screen.height/900f,.75f,1.5f);
            GUI.matrix=Matrix4x4.Scale(Vector3.one*uiScale);
            float width=Screen.width/uiScale,height=Screen.height/uiScale;
            GUI.Box(new Rect(18,18,360,220),GUIContent.none);
            GUI.Label(new Rect(34,28,330,32),"VAMPIRE HUNTER / COMBAT LAB",title);
            Bar(new Rect(34,70,326,24),hero.health/hero.maxHealth,new Color(.65f,.15f,.22f),"HP  "+Mathf.CeilToInt(hero.health)+" / "+hero.maxHealth);
            Bar(new Rect(34,104,326,20),hero.stamina/100,new Color(.22f,.63f,.42f),"STAMINA  "+Mathf.CeilToInt(hero.stamina));
            GUI.Label(new Rect(34,136,326,22),"State: "+hero.State+"    Healing: "+healingCharges,text);
            GUI.Label(new Rect(34,159,326,22),hero.SpecialRemaining>0?"Sword combo: "+hero.SpecialRemaining.ToString("F1")+"s":"Sword combo: READY",text);
            GUI.Label(new Rect(34,182,326,22),"Remaining: "+enemies.Count(e=>e.Alive)+"    Parried: "+hero.Blocks,text);
            if(Time.time<hero.NoticeUntil) GUI.Label(new Rect(34,206,326,24),hero.Notice,text);
            GUI.Box(new Rect(18,height-95,630,78),GUIContent.none);
            GUI.Label(new Rect(32,height-88,610,22),"WASD move  /  Shift sprint  /  LMB attack  /  R combo",text);
            GUI.Label(new Rect(32,height-64,710,22),"Hold RMB guard + move  /  Space dodge  /  MMB lock  /  Wheel target",text);
            GUI.Label(new Rect(32,height-40,610,22),"F draw / sheathe  /  H heal  /  Tab cursor  /  Esc pause  /  V recenter",small);
            foreach(var enemy in enemies)
            {
                if(!enemy.Alive) continue;
                var screen=view.WorldToScreenPoint(enemy.transform.position+Vector3.up*2.05f);if(screen.z<=0) continue;
                float x=screen.x/uiScale,y=(Screen.height-screen.y)/uiScale;
                Bar(new Rect(x-55,y,110,8),enemy.health/enemy.maxHealth,new Color(.7f,.2f,.23f),"");
                string warning=enemy.Attack!=null && enemy.Attack.unblockable?" ! UNBLOCKABLE":"";
                GUI.Label(new Rect(x-100,y-24,200,22),enemy.label+warning,center);
            }
            if(TryGetLockMarker(out var marker))
            {
                float x=marker.x*width,y=(1-marker.y)*height;
                Color previous=GUI.color;
                GUI.color=new Color(0,0,0,.65f);GUI.DrawTexture(new Rect(x-6,y-6,12,12),lockDot);
                GUI.color=Color.white;GUI.DrawTexture(new Rect(x-4.5f,y-4.5f,9,9),lockDot);
                GUI.color=previous;
            }
            if(Time.time<feedbackUntil)
            {
                var p=view.WorldToScreenPoint(feedbackPosition);
                if(p.z>0) GUI.Label(new Rect(p.x/uiScale-60,(Screen.height-p.y)/uiScale-20,120,40),parryFeedback?"PARRY":"HIT",center);
            }
            if(Cursor.lockState!=CursorLockMode.Locked && !Paused && hero.Alive)
                GUI.Label(new Rect(width/2-210,height/2-22,420,44),"Click arena to capture mouse. Tab releases cursor.",center);
            if(victory && hero.Alive) GUI.Label(new Rect(width/2-180,40,360,40),"ENCOUNTER CLEARED",title);
            if(Paused || !hero.Alive)
            {
                Rect box=new Rect(width/2-170,height/2-100,340,210);GUI.Box(box,GUIContent.none);
                GUI.Label(new Rect(box.x+30,box.y+18,300,35),Paused?"PAUSED":"YOU DIED",title);
                if(Paused && GUI.Button(new Rect(box.x+30,box.y+70,280,38),"Resume")) SetPause(false);
                if(GUI.Button(new Rect(box.x+30,box.y+120,280,38),"Restart encounter")) Restart();
            }
            if(inspecting)
            {
                var fighters=new[]{hero}.Concat(enemies).ToArray();
                GUILayout.BeginArea(new Rect(width-385,18,365,height-40),GUI.skin.box);
                GUILayout.Label("ANIMATION INSPECTION / F8 restarts",title);
                inspectActor=GUILayout.SelectionGrid(inspectActor,fighters.Select(f=>f.label).ToArray(),3);
                var selected=fighters[inspectActor];
                GUILayout.Label("Pose playback only. Combat disabled.",small);
                GUILayout.BeginHorizontal();
                if(GUILayout.Button("0.25x"))Time.timeScale=.25f;
                if(GUILayout.Button("1x"))Time.timeScale=1;
                GUILayout.EndHorizontal();
                inspectScroll=GUILayout.BeginScrollView(inspectScroll);
                foreach(var entry in selected.motion.library)
                    if(GUILayout.Button(entry.key))selected.motion.Play(entry.key,.14f);
                GUILayout.EndScrollView();
                GUILayout.EndArea();
            }
            GUI.matrix=Matrix4x4.identity;
        }
    }
}
