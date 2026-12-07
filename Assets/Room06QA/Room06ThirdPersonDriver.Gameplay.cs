#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using VampireCombatTest;

public sealed partial class Room06ThirdPersonDriver
{
    void FreezeFoes()
    { foreach(var foe in combat.Enemies) if(foe && foe.Alive) foe.ChapterStunUntil=Time.time+180; }
    void ScriptedWaveClear()
    {
        Record("SCRIPTED ROUTE: ordinary wave clear through CombatFighter.Receive; not measured player attack damage.");
        motion.Stop(true);
        foreach(var foe in combat.Enemies.ToArray()) if(foe && foe.Alive) foe.Receive(hero,foe.health+1000,true,true);
    }
    IEnumerator EnterRoom(int id,Vector3 point,int count)
    {
        yield return Quiet();Warp(point);
        yield return Await(()=>story.State.combatInProgress && combat.EncounterId==id,4,"Physical room threshold starts encounter "+id+".");
        Check(combat.EnemiesRemaining==count && !story.IsEncounterCleared(id),"Encounter "+id+" begins with its live authored roster.");
    }
    IEnumerator ClearRoom(int id)
    {
        ScriptedWaveClear();
        yield return Await(()=>story.IsEncounterCleared(id) && !story.State.combatInProgress,4,"Encounter "+id+" persists only after its final opponent is defeated.");
        int hp=story.State.hp,bp=story.State.bp;
        Check(!combat.BeginEncounter(id) && story.State.hp==hp && story.State.bp==bp,"Completed room "+id+" cannot repeat its first victory reward.");
        yield return Quiet();
    }
    void Cache(string id,Func<bool> taken)
    {
        int before=story.State.potions;story.Interact(id);story.Choose(0);
        Check(taken() && story.State.potions==before+1,id+" gives one durable potion.");
        story.Interact(id);story.Choose(0);story.Close();
        Check(story.State.potions==before+1,id+" cannot be collected twice.");
    }

    IEnumerator LiveEnemyFixture()
    {
        Record("LIVE AI: no stun, disabled components or injected damage until real enemy movement and contact have been observed.");
        var foes=combat.Enemies.Where(e=>e && e.Alive).ToArray();
        var starts=foes.Select(e=>e.transform.position).ToArray();
        var path=new NavMeshPath();
        Check(foes.All(e=>NavMesh.CalculatePath(e.transform.position,hero.transform.position,NavMesh.AllAreas,path) && path.status==NavMeshPathStatus.PathComplete),
            "All live forecourt enemies have complete physical paths to the hunter.");
        int attacks=0;Action<AttackDefinition> observer=_=>attacks++;
        foreach(var foe in foes)foe.AttackStarted+=observer;
        float began=Time.time;int hp=story.State.hp;
        yield return Await(()=>foes.Where((e,i)=>Vector3.Distance(e.transform.position,starts[i])>1.2f)
            .Any(e=>Vector3.Distance(e.transform.position,hero.transform.position)<3),10,"A real unfrozen enemy walks into striking range.");
        yield return Await(()=>attacks>0 && story.State.hp<hp && hero.LastDamageAt>=began,12,
            "A moving native enemy starts an imported attack and its real contact damages the hunter.");
        foreach(var foe in foes)if(foe)foe.AttackStarted-=observer;
        FreezeFoes();yield return Quiet();
        Record("FIXTURE RESOURCE RESET: heal after the observed enemy hit to isolate subsequent action checks.");
        story.State.hp=story.MaxHP;yield return null;
    }

    IEnumerator NativeActionFixture()
    {
        Record("NATIVE ACTIONS: J/K/F/Space/Shift entry methods, real presentation and collision; ordinary AI is stunned only for isolation.");
        var foes=combat.Enemies.Where(e=>e && e.Alive).ToArray();
        for(int i=0;i<foes.Length;i++)Place(foes[i],new Vector3(-5+i*4,0,-22));
        var target=foes[0];Place(target,new Vector3(0,0,-28));Warp(new Vector3(0,0,-29.6f));
        motion.SelectEnemy(target,false);rig.SetLock(true);yield return new WaitForSeconds(.8f);
        Check(rig.IsLocked && rig.LockedTarget==target.transform,"Encounter targeting binds the native camera to a living selected foe.");
        float hp=target.health;
        yield return new WaitForSeconds(.9f);
        Check(target.health==hp,"Selecting an enemy does not automatically repeat melee attacks.");
        motion.MeleeAttack();
        Check(motion.Presentation && motion.Presentation.IsAttacking,"J starts the imported hunter attack pose.");
        yield return Await(()=>target.health<hp,2,"One native J swing applies a real timed melee contact.");
        yield return Quiet();hp=target.health;yield return new WaitForSeconds(.9f);
        Check(target.health==hp,"A single melee request produces no further swing after its recovery.");

        motion.SelectEnemy(target,false);hp=target.health;motion.MeleeAttack();
        yield return new WaitForSeconds(.07f);motion.TakeDamage(1,target.transform);
        Check(motion.Presentation.IsReacting,"A real incoming hit switches the native presentation into directional hurt.");
        yield return new WaitForSeconds(.75f);
        Check(target.health==hp,"An incoming hit cancels the pending J contact before it can damage the enemy.");
        yield return Quiet();

        Warp(new Vector3(0,0,-33));motion.SelectEnemy(target,false);rig.SetLock(true);yield return new WaitForSeconds(.25f);
        hp=target.health;motion.RangedAttack();
        yield return Await(()=>target.health<hp,3,"K releases a real silver bolt that reaches the selected opponent.");
        yield return Quiet();

        Warp(new Vector3(0,0,-29.6f));motion.SelectEnemy(target,false);hero.transform.rotation=Quaternion.identity;
        yield return Await(()=>motion.CanParry,3,"The native timed F deflect becomes available against a live opponent.");
        motion.StartParry();int heroHP=story.State.hp;
        Check(motion.ParryRaised,"F opens its short source deflection window.");
        hero.Receive(target,12,false,false);
        Check(story.State.hp==heroHP && motion.CounterCharges==2,"An injected frontal contact uses the real receive/deflect path and grants two counters.");
        yield return new WaitForSeconds(.8f);yield return Quiet();
        motion.SelectEnemy(target,false);hero.transform.rotation=Quaternion.Euler(0,180,0);motion.StartParry();heroHP=story.State.hp;
        hero.Receive(target,7,false,false);
        Check(story.State.hp<heroHP,"The same timed deflect does not protect against a contact outside its facing arc.");
        yield return Quiet();

        Warp(new Vector3(0,0,-34));Vector3 start=hero.transform.position;heroHP=story.State.hp;
        motion.DodgeInDirection(Vector3.right);yield return new WaitForSeconds(.08f);
        Check(motion.IsDodging && motion.IsInvulnerable,"Space's native directional dodge enters movement and its invulnerability window.");
        motion.TakeDamage(10,target.transform);
        Check(story.State.hp==heroHP,"Damage received within the actual dodge window is rejected.");
        yield return new WaitForSeconds(.65f);
        Check(Vector3.Distance(start,hero.transform.position)>.8f && Vector3.Distance(start,hero.transform.position)<3,
            "The native dodge physically travels a short controlled distance.");
        motion.TakeDamage(1,target.transform);Check(story.State.hp<heroHP,"Damage applies again after dodge invulnerability ends.");
        yield return Quiet();

        Warp(new Vector3(0,0,-34));float ground=hero.transform.position.y,peak=ground;
        motion.StartLeap();Check(motion.Presentation.InLeap,"Shift begins the source jump sequence.");
        float deadline=Time.time+2.5f;
        while(Time.time<deadline && motion.Presentation.InLeap)
        {peak=Mathf.Max(peak,hero.transform.position.y);yield return null;}
        Check(peak-ground>.25f && !motion.Presentation.InLeap && Mathf.Abs(hero.transform.position.y-ground)<.2f,
            "The native leap moves the physical hunter above the floor and lands back on it.");
        yield return Quiet();

        var animator=hero.GetComponentInChildren<Animator>();
        Check(animator && animator.isHuman,"The playable hunter retains a real humanoid skeleton for footwork.");
        var foot=animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Check(foot,"The left-foot bone exists on the native player presentation.");
        Vector3 footStart=hero.transform.InverseTransformPoint(foot.position);start=hero.transform.position;float footChange=0;
        rig.SetLock(false);rig.yaw=0;rig.SnapToTarget();motion.SetManualInput(Vector3.right);
        deadline=Time.time+.8f;
        while(Time.time<deadline)
        {footChange=Mathf.Max(footChange,Vector3.Distance(footStart,hero.transform.InverseTransformPoint(foot.position)));yield return null;}
        motion.SetManualInput(null);motion.Stop();
        Check(Vector3.Distance(start,hero.transform.position)>1 && footChange>.015f,
            "Camera-relative manual movement advances the root and the real foot bones rather than sliding a frozen pose.");
        yield return Quiet();motion.SelectEnemy(target,false);rig.SetLock(true);yield return new WaitForSeconds(.2f);
        Vector3 axis=rig.MovementDirection(Vector3.forward);rig.Pulse(target.transform.position+Vector3.up,.6f,-2);
        yield return null;yield return null;
        Check(rig.LastImpactOffset.magnitude<=.3f && Vector3.Dot(axis,rig.MovementDirection(Vector3.forward))>.995f,
            "Native impact displacement stays bounded and does not rotate held movement intent.");
        yield return Picture("09-native-combat-cn");

        yield return Quiet();story.State.bp=story.MaxBP;Warp(new Vector3(0,0,-29.6f));motion.SelectEnemy(target,false);
        hp=target.health;int pending=story.PendingC;
        Check(motion.TryBloodBurst(),"R starts the native blood burst against a live nearby opponent.");
        Check(target.health<hp && story.PendingC>pending,"Native blood burst deals actual radial damage and adds provisional corruption.");
    }

    IEnumerator ShortMistFixture()
    {
        yield return Quiet();story.State.bp=story.MaxBP;Warp(new Vector3(0,0,0));
        Vector3 from=hero.transform.position;
        Check(motion.TryBloodMist(Vector3.right),"Learned Q Blood Mist accepts a free direction.");
        float distance=Vector3.ProjectOnPlane(hero.transform.position-from,Vector3.up).magnitude;
        Check(distance>2.7f && distance<3.2f,"The user-requested short blood dash travels approximately three metres (actual "+distance.ToString("F2")+").");
        yield return new WaitForSeconds(.25f);Warp(new Vector3(-6.6f,0,-12));from=hero.transform.position;story.State.bp=story.MaxBP;
        bool moved=motion.TryBloodMist(Vector3.left);
        Check(hero.transform.position.x>-7.9f && (!moved || Vector3.Distance(from,hero.transform.position)<1.5f),
            "Blood mist respects the real chapel stone wall instead of passing through arbitrary scenery.");
        yield return new WaitForSeconds(.25f);yield return Quiet();
    }

    IEnumerator NativeEliteFixture()
    {
        var elite=combat.Elite;Warp(new Vector3(0,0,20));
        yield return Await(()=>combat.EncounterGateClosed,3,"The mandatory elite closes the physical sanctuary gate only after the hunter enters.");
        int guardedHP=elite.CurrentHealth;
        Check(!elite.IsVulnerable && !elite.TakeDamage(10) && elite.CurrentHealth==guardedHP,
            "The native elite rejects damage outside recovery or an earned exposure window.");
        story.State.hp=story.MaxHP;int heroHP=story.State.hp;
        Vector3 bossStart=elite.transform.position;
        yield return Await(()=>elite.NativeAttacks>0 && Vector3.Distance(bossStart,elite.transform.position)>.2f,12,
            "The native elite physically approaches and begins its own attack sequence.");
        yield return Await(()=>story.State.hp<heroHP,15,"A real elite attack reaches the hunter through the native damage path.");
        Check(!story.State.chapterComplete && !story.IsEncounterCleared(4),"Taking part in the elite battle does not prematurely award victory.");
        yield return Picture("11-elite-phase-one-cn");
        yield return Await(()=>elite.IsVulnerable && !combat.Busy,10,"A completed elite attack opens the real phase-one recovery window.");
        Record("SCRIPTED ROUTE: advance phase one with legal TakeDamage while IsVulnerable; this is not an unassisted boss clear.");
        Check(elite.TakeDamage(elite.CurrentHealth+1),"The scripted phase advance is accepted only inside the native vulnerability window.");
        yield return Await(()=>elite.Phase==2 && elite.IsLocked,3,"Depleting phase one refills the distinct second health bar and raises the blood lock.");
        yield return new WaitForSeconds(1.65f);yield return Quiet();
        Check(elite.CurrentHealth==elite.MaximumHealth && elite.MaximumHealth>guardedHP,
            "Phase two starts with its authored full second health pool.");
        int shieldHP=elite.CurrentHealth;
        Check(!elite.TakeDamage(15) && elite.CurrentHealth==shieldHP,"Ordinary damage cannot bypass the active native blood lock.");
        Check(hero.transform.position.z<Room06EliteBrain.BloodLockZ,"Awakening positions the hunter on the near side of the breakable blood line.");
        yield return Picture("12-elite-blood-lock-cn");
        story.State.bp=story.MaxBP;Vector3 before=hero.transform.position;int broken=elite.BloodLocksBroken;
        Check(motion.TryBloodMist(Vector3.forward),"The actual short Q dash executes toward the elite blood line.");
        Check(before.z<Room06EliteBrain.BloodLockZ && hero.transform.position.z>Room06EliteBrain.BloodLockZ &&
            elite.BloodLocksBroken==broken+1 && !elite.IsLocked && elite.BloodLockExposureRemaining>0,
            "A real three-metre blood-mist crossing breaks the shield and opens its timed exposure.");
        yield return new WaitForSeconds(.22f);motion.SelectEnemy(elite.Fighter,false);rig.SetLock(true);
        shieldHP=elite.CurrentHealth;motion.RangedAttack();
        yield return Await(()=>elite.CurrentHealth<shieldHP,3,"A real K silver bolt damages the elite during the earned post-mist opening.");
        yield return Picture("13-elite-exposed-cn",true,1600,900,.1f);
        Check(elite.IsVulnerable,"The scripted final route settlement still occurs within the actual exposure window.");
        Record("SCRIPTED ROUTE: finish remaining phase-two health via legal TakeDamage during the earned Q exposure.");
        Check(elite.TakeDamage(elite.CurrentHealth+1),"The final legal damage transaction defeats phase two.");
        yield return Await(()=>story.IsEncounterCleared(4) && !story.State.combatInProgress,4,
            "Only second-phase elite defeat persists the mandatory fourth completion bit.");
    }

    IEnumerator ReachPrompts()
    {
        var path=new NavMeshPath();Vector3 original=hero.transform.position;
        for(int i=0;i<Room06Chapter.Sites.Length;i++)
        {
            string id=Room06Chapter.Sites[i];var marker=chapter.World.Target(id);Check(marker,"World retains interaction marker "+id+".");
            bool found=false;
            for(int step=0;step<24 && !found;step++)
            {
                float angle=step*Mathf.PI/12;
                Vector3 point=marker.position+new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle))*1.65f;
                if(!NavMesh.SamplePosition(point,out var landing,.55f,NavMesh.AllAreas) ||
                    !NavMesh.CalculatePath(original,landing.position,NavMesh.AllAreas,path) || path.status!=NavMeshPathStatus.PathComplete)continue;
                Warp(landing.position);yield return null;yield return null;found=chapter.Nearby==i;
            }
            Check(found,"Real navigation and an unobstructed E prompt reach "+id+" with the new player controller.");
        }
        Warp(original);yield return null;
    }

    IEnumerator ChapterRoute()
    {
        story.Interact("archive");story.Close();story.Interact("vestry");story.Close();story.Interact("record");story.Close();
        Check(!story.State.archiveRead && !story.State.vestryRead && !story.State.recordRead,"Uncleared wings cannot grant their clues or the main confession.");
        Cache("cacheSouth",()=>story.State.cacheSouthTaken);story.Interact("checkpoint");story.Close();
        Check(story.CheckpointPosition==Room06World.Checkpoint,"The forecourt vigil remains the initial checkpoint.");
        yield return EnterRoom(1,new Vector3(0,0,-34),3);
        story.Interact("archive");Check(!story.State.archiveRead && !story.IsModal,"Active native combat blocks story interaction.");
        yield return LiveEnemyFixture();yield return NativeActionFixture();yield return ClearRoom(1);
        Warp(new Vector3(0,0,-4));story.Interact("font");story.Choose(0);int purified=story.State.committedC;
        story.Interact("font");story.Choose(0);
        Check(story.State.fontUsed && story.State.committedC==purified,"The original holy font still purifies only once.");
        story.Interact("altar");story.Choose(0);Check(story.State.altar==1,"The existing vow selection persists unchanged.");
        yield return EnterRoom(2,new Vector3(-14,0,-3),2);FreezeFoes();yield return ClearRoom(2);
        story.Interact("archive");Check(story.State.archiveRead && !story.State.vestryRead,"The west archive grants only its own preserved clue.");
        yield return Picture("10-archive-clue-cn-1366",true,1366,768);story.Close();
        story.Interact("record");story.Close();Check(!story.State.recordRead,"One clue does not replace the two-wing investigation requirement.");
        Cache("cacheWest",()=>story.State.cacheWestTaken);
        yield return EnterRoom(3,new Vector3(14,0,-3),3);
        Check(combat.Enemies.Any(e=>e && e.Alive && e.beast),"The eastern roster retains its live blood beast.");
        FreezeFoes();yield return ClearRoom(3);story.Interact("vestry");story.Close();
        Check(story.State.archiveRead && story.State.vestryRead,"Both separately guarded evidence items are now secured.");
        story.Interact("record");story.Choose(0);story.Choose(0);story.Choose(0);
        Check(story.State.recordRead,"Both clues unlock all original confession pages.");
        story.Interact("training");story.Choose(0);story.Close();
        Check(story.State.mistUnlocked && story.State.bloodB && story.CheckpointPosition==new Vector3(0,0,5),
            "Training teaches Q blood mist and advances the existing checkpoint to the seal.");
        yield return ShortMistFixture();story.State.bp=story.MaxBP;story.State.bloodB=false;Warp(new Vector3(0,0,6));
        Check(motion.TryBloodMist(Vector3.forward),"Native short Q blood mist starts through the original chapel seal.");
        yield return Await(()=>story.State.sealBroken && combat.EncounterId==4,4,
            "Learned Q breaks the original seal even in a legacy save with bloodB=false, then starts the mandatory northern encounter.");
        Check(combat.Wave==1 && combat.EnemiesRemaining==2,"The final encounter begins with the original two sentries.");
        FreezeFoes();yield return new WaitForSeconds(.25f);ScriptedWaveClear();
        yield return Await(()=>combat.Wave==2 && combat.Elite && combat.Elite.IsAlive,5,"Clearing sentries spawns the live native elite without recording victory.");
        story.Interact("throne");Check(!story.State.chapterComplete,"The living elite still blocks the chapter exit.");
        Warp(new Vector3(0,0,20));yield return null;yield return null;
        Check(combat.EncounterGateClosed,"The first elite attempt closes its real gate behind the hunter.");
        yield return new WaitForSeconds(.25f);motion.TakeDamage(10000,combat.Elite.transform);yield return null;
        Check(motion.Presentation.IsChapterDeathPose,"Lethal native damage starts the imported collapse presentation.");
        yield return Await(()=>hero.Alive && !story.State.combatInProgress,10,"Death restores a live hunter at the advanced checkpoint.");
        Check(!motion.Presentation.IsChapterDeathPose && hero.body.enabled && !combat.EncounterGateClosed &&
            story.State.clearedEncounters==7 && story.PendingC==0 && Vector3.Distance(hero.transform.position,new Vector3(0,0,5))<2,
            "Retry restores the controller and pose, reopens the gate and preserves cleared wings without awarding the elite.");
        yield return EnterRoom(4,new Vector3(0,0,10),2);FreezeFoes();ScriptedWaveClear();
        yield return Await(()=>combat.Wave==2 && combat.Elite && combat.Elite.IsAlive,5,"The failed elite battle restarts with both waves intact.");
        yield return NativeEliteFixture();
        Check(story.State.clearedEncounters==15 && story.State.essencePresent && !combat.EncounterGateClosed,
            "All four encounters are settled, the earned essence exists, and the sanctuary gate reopens.");
        yield return Quiet();Warp(story.State.essencePosition);yield return Quiet();
        Check(combat.CanAbsorb() && combat.TryAbsorb(),"The elite essence accepts the existing absorption channel.");
        yield return new WaitForSeconds(1.6f);
        Check(story.State.essenceConsumed && !combat.TryAbsorb() && !combat.BeginEncounter(4),"The completed native elite and absorbed essence cannot farm repeat rewards.");
        yield return Quiet();yield return ReachPrompts();
        story.Interact("throne");yield return Picture("14-chapter-exit-cn-1366",true,1366,768);story.Choose(0);
        Check(story.State.chapterComplete,"The preserved northern dialogue completes the chapter after the mandatory native elite.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);yield return null;yield return null;Bind();
        Check(story.State.clearedEncounters==15 && story.State.chapterComplete && story.State.essenceConsumed &&
            story.State.archiveRead && story.State.vestryRead && story.State.cacheWestTaken && story.State.cacheSouthTaken,
            "A real scene reload restores all encounters, clues, caches and the consumed elite reward.");
        yield return Quiet();
        story.State.clearedEncounters=7;story.State.combatCleared=false;story.State.chapterComplete=false;
        story.State.committedC=81;story.State.hp=40;story.State.potions=0;
        Check(story.BeginEncounter(4),"The isolated interrupted-save fixture opens an unfinished elite transaction.");
        story.AddCorruption(10);Check(story.TemporaryFallen,"Provisional corruption can still enter temporary Fallen during a battle.");
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);yield return null;yield return null;Bind();
        Check(story.State.clearedEncounters==7 && !story.State.combatInProgress && story.PendingC==0 && !story.Fallen &&
            story.State.committedC==81 && story.State.potions==0 && story.State.hp==story.MaxHP && !combat.EncounterGateClosed,
            "Reloading an interrupted native battle rolls back provisional corruption, preserves spent supplies and releases the gate.");
    }
}
#endif
