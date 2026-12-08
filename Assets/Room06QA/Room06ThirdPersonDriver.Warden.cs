#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEditor;
using WardenAttack = Room06EliteBrain.AttackKind;
using WardenState = Room06EliteBrain.ActionState;

public sealed partial class Room06ThirdPersonDriver
{
    static readonly Vector3 WardenTestOrigin = new Vector3(0, 0, 28.5f);

    // These fixtures choose the attack through the real state-machine entry.
    // They do not inject player damage or call a contact routine directly.
    void BeginWardenAttack(Room06EliteBrain warden, WardenAttack kind)
    {
        var method = typeof(Room06EliteBrain).GetMethod("BeginAttack", BindingFlags.Instance | BindingFlags.NonPublic);
        if (method == null) throw new MissingMethodException("Room06EliteBrain.BeginAttack");
        method.Invoke(warden, new object[] { kind });
        Check(warden.CurrentAttack == kind && warden.State == WardenState.Windup,
            kind + " begins through the real state machine with a readable windup.");
    }

    IEnumerator ResetWardenFixture(Room06EliteBrain warden, Vector3 hunterPosition)
    {
        Record("ISOLATED WARDEN FIXTURE: reset both actors, health and cooldowns before selecting an authored attack.");
        chapter.Resume(); story.Close();
        motion.ResetForRetry(); motion.SetManualInput(null);
        story.State.hp = story.MaxHP; hero.health = story.MaxHP;
        warden.ResetForRetry();
        Place(warden.Fighter, WardenTestOrigin);
        Warp(hunterPosition);
        motion.SelectEnemy(warden.Fighter, false); rig.SetLock(true);
        hero.transform.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(warden.transform.position - hero.transform.position, Vector3.up));
        yield return null; yield return null;
        Check(warden.State == WardenState.Idle && warden.CurrentHealth == warden.MaximumHealth && warden.MaximumHealth == 246,
            "The isolated keeper fixture starts from its single 246-point pool and an idle state.");
    }

    IEnumerator WardenAttackFinished(Room06EliteBrain warden, string label)
    {
        yield return Await(() => warden.State == WardenState.Recovery && !warden.WaveActive, 6, label);
    }

    IEnumerator WardenEliteFixture()
    {
        var warden = combat.Elite;
        Warp(new Vector3(0, 0, 20));
        yield return Await(() => combat.EncounterGateClosed, 3,
            "Entering the sanctuary closes the physical gate for the mandatory new keeper.");
        Check(warden.CurrentHealth == 246 && warden.MaximumHealth == 246 && combat.EnemyMaxHP == 246,
            "The independent keeper exposes one 246-point health bar to gameplay and the HUD.");
        Check(!warden.GetComponent<Room06Duel.ThroneRoomPresentation>(),
            "The keeper has no final-boss presentation component or inherited mentor attack controller.");
        var pose = warden.GetComponent<Room06WardenPresentation>();
        Check(pose && pose.Animator && pose.Animator.isHuman && pose.Animator.avatar && pose.Animator.avatar.isValid,
            "The replacement keeper uses its own presentation and a valid animated humanoid skeleton.");
        var skins = warden.GetComponentsInChildren<SkinnedMeshRenderer>();
        Check(skins.Length > 0 && skins.All(s => s.sharedMesh && !AssetDatabase.GetAssetPath(s.sharedMesh).Contains("MentorVampire") &&
              !AssetDatabase.GetAssetPath(s.sharedMesh).Contains("vampire-rigged")),
            "Every rendered keeper skin comes from a replacement model instead of the reserved final-vampire FBX.");
        Check(skins.All(s => s.sharedMaterials.Length > 0 && s.sharedMaterials.All(m => m && m.shader && m.shader.isSupported &&
              m.shader.name != "Hidden/InternalErrorShader" && !m.name.Contains("Elias"))),
            "The replacement body uses supported independent materials without missing or Elias vampire surfaces.");
        Check(pose.Weapon && pose.WeaponHead && pose.Weapon.name == "Bell Hammer" &&
              Vector3.Distance(pose.Weapon.position, pose.Animator.GetBoneTransform(HumanBodyBones.RightHand).position) < 1.6f &&
              Vector3.Distance(pose.WeaponHead.position, warden.transform.position) < 4.5f,
            "The independent bell hammer is present at a plausible hand grip and character scale.");

        Record("LIVE WARDEN AI: observe autonomous footwork and actual incoming damage before any fixture reset.");
        var foot = pose.Animator.GetBoneTransform(HumanBodyBones.LeftFoot);
        Vector3 begin = warden.transform.position;
        Vector3 footBegin = warden.transform.InverseTransformPoint(foot.position);
        float footTravel = 0, deadline = Time.time + 12;
        story.State.hp = story.MaxHP; hero.health = story.MaxHP;
        int initialHP = story.State.hp;
        while (Time.time < deadline && story.State.hp == initialHP)
        {
            footTravel = Mathf.Max(footTravel, Vector3.Distance(footBegin, warden.transform.InverseTransformPoint(foot.position)));
            yield return null;
        }
        Check(Vector3.Distance(begin, warden.transform.position) > .5f && footTravel > .02f,
            "The live keeper approaches with moving foot bones rather than sliding a frozen model.");
        Check(warden.NativeAttacks > 0 && story.State.hp < initialHP,
            "An autonomous keeper attack reaches and damages the physical hunter through the normal damage path.");
        Check(!story.IsEncounterCleared(4) && !story.State.chapterComplete,
            "Encounter participation and damage do not prematurely complete the chapter.");

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 2);
        int armorHP = warden.CurrentHealth;
        Check(!warden.IsVulnerable && warden.TakeDamage(10) && warden.CurrentHealth < armorHP,
            "The new armored keeper remains damageable while idle; it no longer rejects every attack outside a final-boss opening.");
        Check(warden.CurrentHealth > armorHP - 10 && warden.MaximumHealth == 246,
            "Armor reduces ordinary damage without creating a second health pool or an invulnerable blood lock.");

        yield return WardenSweepFixture(warden, pose);
        yield return WardenSlamFixture(warden);
        yield return WardenRushFixture(warden);
        yield return WardenPauseFixture(warden);

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 8.5f);
        BeginWardenAttack(warden, WardenAttack.BellSlam);
        yield return WardenAttackFinished(warden, "The keeper's final attack exposes an actual recovery window.");
        Check(warden.IsVulnerable && warden.MaximumHealth == 246,
            "The final opening still belongs to the same single health bar.");
        Record("SCRIPTED ROUTE SETTLEMENT: apply lethal legal TakeDamage during recovery; this is not an unassisted boss clear.");
        Check(warden.TakeDamage(warden.CurrentHealth + 1), "A legal damage transaction depletes the keeper's only health pool.");
        Check(!warden.IsAlive && warden.CurrentHealth == 0 && !warden.CombatActive && !warden.WaveActive && !warden.ParryFocusActive,
            "Depletion ends the keeper immediately and clears its attack/wave state without resurrection, transformation or slow motion.");
        yield return Await(() => story.IsEncounterCleared(4) && !story.State.combatInProgress, 4,
            "The single keeper defeat persists the fourth completion bit and settles the mandatory encounter.");
        yield return Picture("17-warden-defeated-cn", true, 1600, 900, .15f);
    }

    IEnumerator WardenSweepFixture(Room06EliteBrain warden, Room06WardenPresentation pose)
    {
        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 1.8f);
        int hp = story.State.hp;
        Vector3 headBefore = warden.transform.InverseTransformPoint(pose.WeaponHead.position);
        BeginWardenAttack(warden, WardenAttack.DoubleSweep);
        yield return new WaitForSeconds(.28f);
        Check(story.State.hp == hp && warden.State == WardenState.Windup,
            "The wide sweep has a visible preparation interval before any damage occurs.");
        Check(Vector3.Distance(headBefore, warden.transform.InverseTransformPoint(pose.WeaponHead.position)) > .08f,
            "The hammer head physically moves into the independent sweep windup pose.");
        yield return Picture("11-warden-sweep-cn", true, 1600, 900, .03f);
        yield return Await(() => story.State.hp < hp, 2, "The first sweep applies a real timed hammer contact.");
        int firstHitHP = story.State.hp;
        yield return Await(() => warden.SweepStage == 1 && warden.State == WardenState.Windup, 2,
            "The first sweep leads into a separately telegraphed delayed backswing.");
        yield return new WaitForSeconds(.2f);
        Check(story.State.hp == firstHitHP, "The backswing delay does not damage the hunter before its contact frame.");
        yield return WardenAttackFinished(warden, "The two-swing combination ends in a punishable recovery.");
        Check(hp - story.State.hp >= 14 && hp - story.State.hp <= 28,
            "The complete double sweep causes at most one damage transaction per swing.");

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * (Room06EliteBrain.SweepReach + .55f));
        // Place after the reset frames so autonomous idle footwork cannot shorten
        // the intended clearance before the locked attack begins.
        Warp(warden.transform.position + Vector3.back * (Room06EliteBrain.SweepReach + .55f));
        hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.DoubleSweep);
        yield return WardenAttackFinished(warden, "A complete double sweep finishes with the hunter beyond its authored warning radius.");
        Check(story.State.hp == hp,
            "Standing 0.55 metres outside the shared sweep/telegraph radius avoids both real hammer contacts.");

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 1.8f);
        hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.DoubleSweep);
        Vector3 heading = warden.AttackDirection;
        Warp(WardenTestOrigin + Vector3.forward * 2.8f);
        yield return WardenAttackFinished(warden, "A missed sweep still commits to its recovery.");
        Check(story.State.hp == hp && Vector3.Angle(heading, warden.AttackDirection) < 1,
            "Moving behind the locked sweep leaves its damage arc without a last-moment homing turn.");

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 1.8f);
        hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.DoubleSweep);
        yield return Await(() => warden.State == WardenState.Windup && warden.AttackProgress >= .95f, 2,
            "The deflection fixture reaches the end of a real sweep windup.");
        motion.StartParry();
        Check(motion.ParryRaised, "F raises the normal timed guard immediately before the hammer contact.");
        yield return Await(() => warden.State == WardenState.Recovery && warden.PostureProgress > .3f, 2,
            "An actual hammer contact is deflected into keeper recovery and adds posture damage.");
        Check(story.State.hp == hp && motion.CounterCharges == 2 && Time.timeScale == 1,
            "The successful timed guard avoids damage, grants the existing counter charges and leaves normal game speed.");
        int keeperHP = warden.CurrentHealth;
        Check(warden.TakeDamage(45) && warden.CurrentHealth == keeperHP - 45,
            "The real post-deflection recovery accepts full damage without its ordinary armor reduction.");
        Check(warden.IsStaggered && warden.PostureProgress >= .99f && warden.RecoveryRemaining >= 2f,
            "Deflection followed by a recovery punish fills posture and produces a sustained kneeling opening.");
        yield return Picture("12-warden-stagger-cn", true, 1600, 900, .06f);
        yield return Await(() => !warden.IsStaggered, 4, "The keeper recovers from its finite posture break.");
        Check(warden.CurrentHealth == keeperHP - 45 && warden.MaximumHealth == 246,
            "Recovering posture restores neither health nor a hidden second boss phase.");
    }

    IEnumerator WardenSlamFixture(Room06EliteBrain warden)
    {
        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 1.7f);
        int hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.BellSlam);
        yield return Await(() => warden.State == WardenState.Windup && warden.AttackProgress >= .96f, 2,
            "The ground-slam fixture reaches its telegraphed impact.");
        motion.StartParry();
        Check(motion.ParryRaised, "The normal F guard is active when testing the unblockable slam.");
        yield return Await(() => story.State.hp < hp, 2, "The orange slam deals actual contact damage through an attempted F guard.");
        yield return WardenAttackFinished(warden, "The core slam and its expanding wave finish before the next attack.");
        Check(hp - story.State.hp == 22 && motion.CounterCharges == 0,
            "Core impact and the outgoing ring share one hit allowance and cannot double-hit the standing hunter.");

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 8.5f);
        hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.BellSlam);
        yield return WardenAttackFinished(warden, "An out-of-range ground slam completes normally.");
        Check(story.State.hp == hp, "The ground wave does not damage a hunter outside its visible outer range.");

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 4f);
        hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.BellSlam);
        yield return Await(() => warden.WaveActive && warden.WaveRadius > 1.25f, 3,
            "The actual expanding ring reaches the jump timing cue.");
        motion.StartLeap();
        yield return Await(() => motion.IsAirborne && hero.transform.position.y > .2f, 1,
            "Shift physically lifts the hunter into the air before the ground ring arrives.");
        yield return Await(() => warden.WaveRadius > 4.65f || !warden.WaveActive, 2,
            "The moving ground ring passes the airborne hunter's radial position.");
        Check(story.State.hp == hp, "A correctly timed physical jump avoids the real ground-wave hit test.");
        yield return Picture("13-warden-groundwave-cn", true, 1600, 900, .02f);
        yield return WardenAttackFinished(warden, "The jump fixture ends after the wave dissipates.");

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 4f);
        hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.BellSlam);
        float dodgeRadius = Vector3.ProjectOnPlane(hero.transform.position - warden.SlamCenter, Vector3.up).magnitude;
        yield return Await(() => warden.WaveActive && warden.WaveRadius > dodgeRadius - 1.2f, 3,
            "The actual wave approaches close enough for a short invulnerable dodge.");
        motion.DodgeInDirection(Vector3.forward);
        Check(motion.IsInvulnerable, "The native short dodge opens its actual invulnerability window.");
        yield return WardenAttackFinished(warden, "The dodged wave dissipates without being cancelled by the fixture.");
        Check(story.State.hp == hp, "Dodging through the real outgoing wave avoids damage without needing the removed blood lock.");
    }

    IEnumerator WardenRushFixture(Room06EliteBrain warden)
    {
        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 4.2f);
        int hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.BellRush);
        Vector3 origin = warden.transform.position, heading = warden.AttackDirection;
        Warp(WardenTestOrigin + new Vector3(3, 0, -1));
        yield return WardenAttackFinished(warden, "The committed short rush ends in its own recovery.");
        Check(story.State.hp == hp && Vector3.Angle(heading, warden.AttackDirection) < 1 &&
              Vector3.Distance(origin, warden.transform.position) <= 4.7f && Mathf.Abs(warden.transform.position.x - origin.x) < .15f,
            "Sidestepping the telegraphed rush avoids it; the keeper follows the locked lane for at most about 4.5 metres.");
        yield return Picture("14-warden-rush-recovery-cn", true, 1600, 900, .03f);

        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 4.2f);
        var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = "QA temporary warden collision wall"; wall.layer = 8;
        wall.transform.position = WardenTestOrigin + new Vector3(0, 1.6f, -1.6f);
        wall.transform.localScale = new Vector3(3, 3.2f, .4f);
        Physics.SyncTransforms();
        hp = story.State.hp;
        BeginWardenAttack(warden, WardenAttack.BellRush);
        yield return WardenAttackFinished(warden, "A rush into a solid physical obstruction stops and recovers.");
        Check(warden.transform.position.z > wall.transform.position.z + .2f && story.State.hp == hp,
            "The short rush cannot carry the boss or its hit through a solid wall to the hunter.");
        Destroy(wall); yield return null;
    }

    IEnumerator WardenPauseFixture(Room06EliteBrain warden)
    {
        yield return ResetWardenFixture(warden, WardenTestOrigin + Vector3.back * 4f);
        BeginWardenAttack(warden, WardenAttack.BellSlam);
        yield return new WaitForSeconds(.25f);
        chapter.OpenMap(); yield return null; yield return null;
        float progress = warden.AttackProgress;
        Vector3 point = warden.transform.position;
        int hp = story.State.hp;
        yield return new WaitForSecondsRealtime(.4f);
        Check(Time.timeScale == 0 && Mathf.Abs(warden.AttackProgress - progress) < .001f &&
              Vector3.Distance(warden.transform.position, point) < .001f && story.State.hp == hp,
            "Opening the chapter map freezes the keeper windup, movement and all damage in real time.");
        chapter.Resume(); yield return null; yield return null;
        yield return new WaitForSeconds(.12f);
        Check(Time.timeScale == 1 && warden.AttackProgress > progress,
            "Closing the map resumes the same telegraph at normal speed without a skipped impact.");
        Warp(WardenTestOrigin + Vector3.back * 8.5f);
        yield return WardenAttackFinished(warden, "The resumed attack completes normally after its paused telegraph.");
    }
}
#endif
