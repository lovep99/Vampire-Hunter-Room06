#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Reflection;
using UnityEngine;

// Posed/camera-directed review only. Not a gameplay pass/fail fixture.
public sealed class Room06WardenReviewDriver : MonoBehaviour
{
    public static bool Finished;
    Room06Chapter chapter;
    Room06EliteBrain boss;
    Camera view;
    string output;
    IEnumerator Start()
    {
        output=Environment.GetEnvironmentVariable("ROOM06_WARDEN_REVIEW_OUTPUT");
        yield return new WaitForSecondsRealtime(2);
        chapter=FindFirstObjectByType<Room06Chapter>();chapter.Story.Close();chapter.Resume();
        var s=chapter.Story.State;s.arrivalSeen=true;s.clearedEncounters=7;s.archiveRead=s.vestryRead=s.recordRead=s.mistUnlocked=s.sealBroken=s.bloodB=true;
        s.hp=chapter.Story.MaxHP;s.bp=chapter.Story.MaxBP;
        chapter.Combat.Motion.Teleport(new Vector3(0,0,20));yield return null;
        if(!s.combatInProgress)chapter.Combat.BeginEncounter(4);
        while(!s.combatInProgress || chapter.Combat.Enemies.Count==0)yield return null;
        Debug.Log("WARDEN_REVIEW sentries spawned");
        foreach(var foe in chapter.Combat.Enemies.ToArray())if(foe && foe.Alive)foe.Receive(chapter.Combat.Fighter,10000,true,true);
        while(!chapter.Combat.Elite)yield return null;
        Debug.Log("WARDEN_REVIEW keeper spawned");
        boss=chapter.Combat.Elite;view=chapter.View;view.GetComponent<Room06Camera>().enabled=false;
        yield return new WaitForSeconds(.1f);
        boss.ResetForRetry();boss.enabled=false;
        chapter.enabled=false;chapter.GetComponent<Room06HUD>().enabled=false;chapter.Combat.enabled=false;
        chapter.Hunter.gameObject.SetActive(false);
        Frame(new Vector3(2.8f,1.85f,-4.1f));
        // Warm every material in a real rendered view before capturing, avoiding
        // the editor's temporary cyan async-shader placeholders.
        yield return new WaitForSeconds(7);
        yield return Capture("01-warden-front");
        Frame(new Vector3(-3.2f,1.65f,-2.8f));yield return new WaitForSeconds(.4f);
        yield return Capture("02-warden-side");
        Frame(new Vector3(2.2f,1.75f,3.8f));yield return new WaitForSeconds(.4f);
        yield return Capture("03-warden-back");
        chapter.Hunter.gameObject.SetActive(true);chapter.Combat.enabled=true;chapter.enabled=true;
        boss.enabled=true;
        foreach(var kind in new[]{Room06EliteBrain.AttackKind.DoubleSweep,Room06EliteBrain.AttackKind.BellSlam,Room06EliteBrain.AttackKind.BellRush})
        {
            boss.ResetForRetry();chapter.Combat.Motion.ResetForRetry();
            chapter.Combat.Motion.Teleport(new Vector3(0,0,26.7f));chapter.Story.State.hp=chapter.Story.MaxHP;chapter.Combat.Fighter.health=chapter.Story.MaxHP;
            Frame(new Vector3(3.8f,2.2f,-4.6f));
            typeof(Room06EliteBrain).GetMethod("BeginAttack",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(boss,new object[]{kind});
            while(boss.State!=Room06EliteBrain.ActionState.Windup || boss.AttackProgress<.75f)yield return null;
            yield return Capture(kind+"-windup");
            while(boss.State!=Room06EliteBrain.ActionState.Strike)yield return null;
            yield return new WaitForSeconds(kind==Room06EliteBrain.AttackKind.BellSlam?.15f:.12f);
            yield return Capture(kind+"-contact");
            while(boss.State!=Room06EliteBrain.ActionState.Recovery)yield return null;
            yield return Capture(kind+"-recovery");
        }
        Debug.Log("ROOM06_WARDEN_VISUAL_REVIEW_CAPTURED");Finished=true;
    }
    void Frame(Vector3 offset)
    {
        view.fieldOfView=43;view.transform.position=boss.transform.position+offset;
        view.transform.LookAt(boss.transform.position+Vector3.up*1.15f);
    }
    IEnumerator Capture(string name)
    {
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(Path.Combine(output,name+".png"));
        yield return new WaitForSeconds(.12f);
    }
}
#endif
