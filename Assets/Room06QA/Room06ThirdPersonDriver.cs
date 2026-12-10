#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VampireCombatTest;

public sealed partial class Room06ThirdPersonDriver : MonoBehaviour
{
    public static bool Finished,Passed;
    Room06Chapter chapter;
    Room06Story story;
    Room06Combat combat;
    Room06Motion motion;
    Room06Camera rig;
    CombatFighter hero;
    Camera view;
    string output,log,saveDirectory;
    int checks,errors;

    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);
        output=Environment.GetEnvironmentVariable("ROOM06_THIRDPERSON_QA_OUTPUT");
        saveDirectory=Environment.GetEnvironmentVariable("ROOM06_SAVE_DIRECTORY");
        Directory.CreateDirectory(output);
        // Each attempt is archived by the runner. An earlier failed attempt's
        // screenshot must not appear to belong to a later successful run.
        string previousFailure=Path.Combine(output,"failure.png");
        if(File.Exists(previousFailure))File.Delete(previousFailure);
        log=Path.Combine(output,"ThirdPerson-PlayMode.txt");
        File.WriteAllText(log,"Independent bell warden + third-person chapter regression / Unity "+Application.unityVersion+"\n");
        Record("Scope: real Unity Play Mode, physics, renderers and native action methods. Manual movement uses the same native movement path through SetManualInput. OS keyboard/mouse events are not synthesized by this driver.");
        Record("Route clearing is labelled SCRIPTED ROUTE. Ordinary enemies receive scripted damage; warden attack fixtures explicitly reset both actors between isolated cases; route settlement uses scripted TakeDamage against the single health pool. These checks are not an unassisted playthrough.");
        Application.logMessageReceived+=RuntimeLog;
        var stack=new Stack<IEnumerator>();stack.Push(Test());
        while(true)
        {
            object next;
            try
            {
                if(stack.Count==0)
                {
                    Check(errors==0,"No runtime errors, exceptions or failed assertions occurred.");
                    Passed=Finished=true;Record("PASS "+checks+" assertions");yield break;
                }
                var current=stack.Peek();
                if(!current.MoveNext()){stack.Pop();continue;}
                next=current.Current;
                if(next is IEnumerator nested){stack.Push(nested);continue;}
            }
            catch(Exception error)
            {
                Record("FAIL "+error);ScreenCapture.CaptureScreenshot(Path.Combine(output,"failure.png"));
                Finished=true;yield break;
            }
            yield return next;
        }
    }

    void RuntimeLog(string message,string trace,LogType type)
    {
        if(type!=LogType.Exception && type!=LogType.Error && type!=LogType.Assert)return;
        errors++;
        File.AppendAllText(Path.Combine(output,"RuntimeErrors.txt"),type+": "+message+"\n"+trace+"\n");
    }
    void OnDestroy(){Application.logMessageReceived-=RuntimeLog;}
    void Record(string text){File.AppendAllText(log,text+"\n");Debug.Log("ROOM06_THIRDPERSON_QA "+text);}
    void Check(bool condition,string label)
    {if(!condition)throw new InvalidOperationException(label);checks++;Record(label);}
    IEnumerator Await(Func<bool> condition,float seconds,string label)
    {
        float deadline=Time.realtimeSinceStartup+seconds;
        while(!condition() && Time.realtimeSinceStartup<deadline)yield return null;
        Check(condition(),label);
    }
    void Bind()
    {
        chapter=FindFirstObjectByType<Room06Chapter>();story=chapter.Story;combat=chapter.Combat;
        hero=combat.Fighter;motion=combat.Motion;view=chapter.View;rig=view.GetComponent<Room06Camera>();
    }
    void Warp(Vector3 point)
    {
        if(!NavMesh.SamplePosition(point,out var surface,1.5f,NavMesh.AllAreas))
            throw new InvalidOperationException("No navigation surface near "+point);
        motion.Teleport(surface.position);Physics.SyncTransforms();
    }
    static void Place(CombatFighter actor,Vector3 point,float yaw=180)
    {actor.Teleport(point);actor.transform.rotation=Quaternion.Euler(0,yaw,0);Physics.SyncTransforms();}
    IEnumerator Quiet()
    {
        story.Close();chapter.Resume();motion.Stop(true);motion.SetManualInput(null);
        yield return Await(()=>!chapter.Overlay && !combat.InputBlocked && !combat.Busy && (!chapter.Cinematics || (!chapter.Cinematics.Active && !chapter.Cinematics.IsReturning)),7,
            "Control returns after dialogue or the native action.");
    }
    IEnumerator Picture(string name,bool chinese=true,int width=1600,int height=900,float settle=.6f)
    {
        Room06Localization.SetLanguage(chinese);Room06QualityDriver.SetResolution(width,height);
        yield return new WaitForSecondsRealtime(settle);
        Check(Screen.width==width && Screen.height==height,name+" renders at "+width+" x "+height+".");
        ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
        yield return new WaitForSecondsRealtime(.25f);
    }
    static bool ChineseText(string value)=>value.Any(c=>c>=0x2e80 && c<=0x9fff);
    static bool PoseFlag(Component owner,string name)
    {
        var pose=owner.GetComponents<MonoBehaviour>().FirstOrDefault(c=>c && c.GetType().Name.Contains("Presentation"));
        var property=pose ? pose.GetType().GetProperty(name,BindingFlags.Public|BindingFlags.Instance) : null;
        if(property==null)throw new MissingMemberException("Native presentation property "+name);
        return (bool)property.GetValue(pose);
    }
    bool Framed(Transform actor)
    {
        Vector3 body=view.WorldToViewportPoint(actor.position+Vector3.up);
        Vector3 head=view.WorldToViewportPoint(actor.position+Vector3.up*1.8f);
        return body.z>.2f && body.x>.04f && body.x<.96f && body.y>.06f && body.y<.94f && head.y<.99f;
    }

    IEnumerator Test()
    {
        yield return null;yield return null;Bind();
        float until=Time.realtimeSinceStartup+40;
        do{yield return new WaitForSecondsRealtime(.25f);}while(UnityEditor.ShaderUtil.anythingCompiling && Time.realtimeSinceStartup<until);
        Check(hero && motion && rig && view,"Real hunter, native motion and third-person camera are bound.");
        TorchFixture();
        Check(Room06Localization.Chinese,"A new isolated settings directory starts in Chinese.");
        var font=Resources.Load<Font>("Fonts/NotoSansSC-Regular");
        Check(font,"Chinese font is present in the project.");
        const string glyphs="吸血鬼猎人血雾档案弹反圣所";
        font.RequestCharactersInTexture(glyphs,24);
        Check(glyphs.All(font.HasCharacter),"Chinese action and chapter glyphs exist in the real font.");
        string page=story.Text;
        Check(ChineseText(Room06Localization.Text(page)),"Open arrival dialogue renders Chinese.");
        Room06Localization.SetLanguage(false);
        Check(!ChineseText(Room06Localization.Text(page)),"The same dialogue switches to English without changing progress.");
        yield return Picture("00-arrival-cn-1366",true,1366,768);
        yield return Quiet();
        yield return CameraAndLayoutFixture();
        yield return ChapterUIFixture();
        yield return ChapterRoute();
    }

    void TorchFixture()
    {
        Record("SOURCE TORCH — active imported prop, supported real materials, safe effects and source rim light.");
        var torch=hero.GetComponentsInChildren<Transform>(true).FirstOrDefault(t=>t.name=="Hunter Handheld Torch");
        Check(torch && torch.gameObject.activeInHierarchy &&
            hero.transform.InverseTransformPoint(torch.position).x<0 && Vector3.Distance(torch.position,hero.transform.position)<2.5f,
            "The real source handheld torch is active beside the hunter's left hand.");
        Check(torch.GetComponentsInChildren<Collider>(true).Length==0 && torch.GetComponentsInChildren<Rigidbody>(true).Length==0,
            "The held torch adds no colliders or rigidbodies that could interfere with native movement and attacks.");
        var renderers=torch.GetComponentsInChildren<Renderer>(true).Where(r=>r.enabled && r.gameObject.activeInHierarchy).ToArray();
        Check(renderers.Any(r=>!(r is ParticleSystemRenderer)) && renderers.All(r=>r.sharedMaterials.Length>0 &&
            r.sharedMaterials.All(m=>m && m.shader && m.shader.isSupported && m.shader.name!="Hidden/InternalErrorShader")),
            "The actual torch body and active fire renderers use nonmissing, supported shaders instead of the magenta error shader.");
        Check(!torch.GetComponentsInChildren<Transform>(true).Any(t=>t.gameObject.activeInHierarchy &&
            (t.name.ToLowerInvariant().Contains("smoke") || t.name.ToLowerInvariant().Contains("spark"))),
            "No held-torch smoke or spark object is active around the player or camera.");
        var rim=hero.GetComponentsInChildren<Light>(true).FirstOrDefault(l=>l.name==hero.name+" Torch Rim Light");
        Check(rim && rim.enabled && rim.gameObject.activeInHierarchy && rim.type==LightType.Point && rim.intensity>0 && rim.range>1,
            "The original hunter torch rim light is active and supplies a positive local light contribution.");
    }

    IEnumerator ChapterUIFixture()
    {
        Record("CHAPTER UI — dialogue, map and free cursor lifecycle.");
        string before=JsonUtility.ToJson(story.State);
        chapter.OpenMap();yield return null;yield return null;
        Check(chapter.MapOpen && chapter.Overlay && Time.timeScale==0 && Cursor.lockState==CursorLockMode.None,
            "The map pauses gameplay and leaves a free visible pointer.");
        yield return Picture("06-map-cn",true);
        chapter.Resume();yield return null;yield return null;
        Check(Time.timeScale==1 && !chapter.Overlay && Cursor.lockState==CursorLockMode.None,
            "Closing the map restores game time without introducing cursor capture.");
        Check(JsonUtility.ToJson(story.State)==before,"Opening and closing the map preserves all chapter progress.");
        chapter.OpenJournal();yield return null;
        Check(story.IsModal && chapter.Overlay,"The journal opens independently of the native J attack binding.");
        yield return Picture("07-journal-cn-1366",true,1366,768);
        yield return Quiet();
        chapter.OpenLoadout();yield return null;
        Check(story.IsModal && chapter.Overlay,"The skill page opens independently of the native Tab camera lock.");
        yield return Picture("08-loadout-en-1366",false,1366,768);
        yield return Quiet();Room06Localization.SetLanguage(true);
    }

    IEnumerator CameraAndLayoutFixture()
    {
        Record("CAMERA — authored Throne follow, orbit, zoom and real room collision.");
        string state=JsonUtility.ToJson(story.State);Vector3 start=hero.transform.position;
        story.State.clearedEncounters=15;story.State.sealBroken=true;chapter.World.SetSealOpen(true);
        string[] names={"01-forecourt-thirdperson","02-central-thirdperson","03-archive-thirdperson","04-vestry-thirdperson","05-sanctum-thirdperson"};
        Vector3[] points={new Vector3(0,0,-40),new Vector3(0,0,-4),new Vector3(-21,0,-3),new Vector3(21,0,-3),new Vector3(0,0,28)};
        for(int i=0;i<points.Length;i++)
        {
            Warp(points[i]);rig.yaw=0;rig.SnapToTarget();
            yield return Picture(names[i],i!=3);
            Check(Framed(hero.transform),"Hunter remains framed in "+names[i]+".");
        }
        Warp(new Vector3(0,0,-28));rig.yaw=0;rig.SetLock(false);rig.SnapToTarget();yield return new WaitForSeconds(.2f);
        var feet=view.WorldToViewportPoint(hero.transform.position);
        var head=view.WorldToViewportPoint(hero.transform.position+Vector3.up*1.8f);
        Check(!view.orthographic && view.transform.position.y-hero.transform.position.y<4 &&
            Mathf.Abs(view.fieldOfView-58)<.2f && head.y-feet.y>.15f && head.y-feet.y<.47f,
            "Default exploration uses a low shoulder view with a readable full-height hunter, not the former isometric framing.");
        Quaternion initial=view.transform.rotation;Vector3 hunterPosition=hero.transform.position;
        rig.yaw+=90;yield return new WaitForSeconds(.8f);
        Check(Quaternion.Angle(initial,view.transform.rotation)>55 && Vector3.Distance(hunterPosition,hero.transform.position)<.03f,
            "A ninety-degree orbit rotates the view without rotating or moving the player root.");
        rig.AlignMovementToView();Vector3 forward=rig.MovementDirection(Vector3.forward),right=rig.MovementDirection(Vector3.right);
        var viewForward=Vector3.ProjectOnPlane(view.transform.forward,Vector3.up).normalized;
        Check(Mathf.Abs(Vector3.Dot(forward,right))<.01f && Vector3.Dot(forward,viewForward)>.97f,
            "New movement intent aligns to the visible view and keeps perpendicular axes.");
        float wide=Vector3.Distance(view.transform.position,hero.transform.position);
        rig.SendMessage("AdjustZoom",.45f);yield return new WaitForSeconds(.8f);
        Check(Vector3.Distance(view.transform.position,hero.transform.position)<wide-.45f && Framed(hero.transform),
            "Native zoom brings the shoulder camera closer without losing the hunter.");
        rig.explorationDistance=4.8f;rig.yaw=0;rig.SnapToTarget();

        var obstacle=GameObject.CreatePrimitive(PrimitiveType.Cube);obstacle.name="QA temporary camera obstruction";obstacle.layer=8;
        Vector3 anchor=hero.transform.position+Vector3.up*1.3f;
        Vector3 unobstructedCamera=view.transform.position;
        obstacle.transform.position=Vector3.Lerp(anchor,view.transform.position,.7f);
        obstacle.transform.rotation=Quaternion.LookRotation(view.transform.position-anchor);
        obstacle.transform.localScale=new Vector3(3,4,.5f);Physics.SyncTransforms();
        yield return new WaitForSeconds(.8f);
        var obstacleCollider=obstacle.GetComponent<Collider>();
        Vector3 cameraPosition=view.transform.position;
        float wallClearance=Vector3.Distance(cameraPosition,obstacleCollider.ClosestPoint(cameraPosition));
        Vector3 cameraRay=cameraPosition-anchor;float cameraDistance=cameraRay.magnitude;
        bool blocked=Physics.SphereCastAll(anchor,.22f,cameraRay.normalized,cameraDistance,1<<8,QueryTriggerInteraction.Ignore)
            .Any(hit=>hit.collider==obstacleCollider && hit.distance<cameraDistance-.01f);
        Record("Collision measurement: camera="+cameraPosition.ToString("F3")+", actual collider clearance="+wallClearance.ToString("F3")+
            ", anchor distance="+cameraDistance.ToString("F3")+", sphere path blocked="+blocked+
            ", coarse world AABB contains camera="+obstacleCollider.bounds.Contains(cameraPosition)+".");
        // A rotated thin wall has a much larger world-axis bounding box than its
        // collider. Test the actual collider and the full camera sphere/path.
        Check(wallClearance>=.21f && !blocked && cameraDistance>.6f && Vector3.Distance(cameraPosition,unobstructedCamera)>.25f,
            "A solid obstruction causes camera clearance rather than clipping through the wall or hunter.");
        Destroy(obstacle);yield return null;
        Warp(new Vector3(-28.4f,0,-3));rig.yaw=90;rig.SnapToTarget();yield return new WaitForSeconds(.5f);
        Check(!Physics.CheckSphere(view.transform.position,.15f,1<<8,QueryTriggerInteraction.Ignore) && Framed(hero.transform),
            "The actual western archive wall and shelves do not contain the orbit camera.");
        yield return Picture("05b-archive-wall-clearance");

        Warp(start);JsonUtility.FromJsonOverwrite(state,story.State);chapter.World.SetSealOpen(story.State.sealBroken);
        rig.explorationDistance=4.8f;rig.duelDistance=5.4f;rig.yaw=0;rig.SnapToTarget();
        yield return null;yield return null;
        Check(story.State.clearedEncounters==0 && !story.State.sealBroken && !story.State.combatInProgress,
            "Camera/art setup restores fresh chapter state before the behavioral route.");
    }
}
#endif
