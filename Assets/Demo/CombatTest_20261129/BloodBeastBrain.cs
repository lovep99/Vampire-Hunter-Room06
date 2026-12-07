using System.Linq;
using UnityEngine;
namespace VampireCombatTest {
// R80 / F10 prototype: an independent distance decision policy, shared combat transactions.
public sealed class BloodBeastBrain : MonoBehaviour {
public CombatFighter fighter;
public bool autonomous=true;
public float MoveSpeed {get;private set;}=1.6f;
public string Intent {get;private set;}="Lurking";
public float PounceDistance {get;private set;}
float decisionAt,ambientAt=3,pounceAt,previousTravel;
int sequence;
bool alerted,preparing;
Vector3 committedDirection;
public string Locomotion(float speed)=>speed>.12f ? (MoveSpeed>1.2f?"Walk2_Action":"Walk1_Action") : Time.time<decisionAt?"Idle2_Action":"Idle1_Action";
public void AttackBegan(AttackDefinition a){
if(a.id=="beast-pounce"){
 var delta=fighter.target?fighter.target.transform.position-transform.position:transform.forward*3;delta.y=0;
 committedDirection=delta.sqrMagnitude>.01f?delta.normalized:transform.forward;
 PounceDistance=Mathf.Clamp(delta.magnitude-.85f,.2f,4.4f);previousTravel=0;pounceAt=Time.time+5.5f;
 Intent="Committed pounce";
}else Intent=a.id=="beast-claws"?"Double claw":"Bite";
}
public void AttackFinished(AttackDefinition a){decisionAt=Time.time+(a.id=="beast-pounce"?1.25f:.7f);Intent="Breathing / punish window";}
public void TickMotion(float dt){
 if(fighter.State!=CombatState.Attack || fighter.Attack==null || fighter.Attack.id!="beast-pounce")return;
 float travel=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.34f,.72f,fighter.motion.Phase))*PounceDistance;
 if(fighter.body && fighter.body.enabled)fighter.body.Move(committedDirection*(travel-previousTravel));
 previousTravel=travel;
}
public void Think(){
 if(!autonomous)return;
 var arena=fighter.arena;fighter.target=arena.hero;
 if(fighter.State!=CombatState.Free){fighter.moveInput=Vector3.zero;return;}
 var delta=arena.hero.transform.position-transform.position;delta.y=0;float distance=delta.magnitude;
 if(!arena.hero.Alive){fighter.moveInput=Vector3.zero;if(Time.time>ambientAt){Intent="Feeding";fighter.Gesture("Eating_Action",.35f);ambientAt=Time.time+7;}return;}
 if(!arena.Visible(fighter,arena.hero) || distance>11){fighter.moveInput=Vector3.zero;if(Time.time>ambientAt){var key=sequence++%3==0?"Sniff_Action":sequence%2==0?"Crouch_Action":"Eating_Action";fighter.Gesture(key,.35f);ambientAt=Time.time+8;}Intent="Lurking / scenting";return;}
 if(!alerted){alerted=true;Intent="Threat display";fighter.Gesture("Roar_Action",.22f,0,1,1.6f);decisionAt=Time.time+2.9f;return;}
 if(Time.time<decisionAt){fighter.moveInput=Vector3.zero;return;}
 if(preparing){preparing=false;if(distance<6 && arena.Visible(fighter,arena.hero))fighter.BeginAttack(fighter.attacks.Single(a=>a.id=="beast-pounce"));else decisionAt=Time.time+.3f;return;}
 if(arena.OtherAttacking(fighter)){fighter.moveInput=distance>3?delta.normalized*.5f:Vector3.zero;MoveSpeed=.9f;Intent="Circling / waiting turn";return;}
 if(distance>=2.2f && distance<=5.2f && Time.time>=pounceAt && arena.TryAttackTurn(fighter)){
 preparing=true;fighter.moveInput=Vector3.zero;transform.rotation=Quaternion.LookRotation(delta.normalized);
 fighter.Gesture("Crouch_Action",.25f,0,.135f);decisionAt=Time.time+.68f;Intent="Crouched wind-up";fighter.Tell("POUNCE WIND-UP");return;}
 if(distance<=1.65f && arena.TryAttackTurn(fighter)){
 fighter.moveInput=Vector3.zero;var key=sequence++%2==0?"beast-claws":"beast-bite";fighter.BeginAttack(fighter.attacks.Single(a=>a.id==key));return;}
 fighter.moveInput=distance>1.25f?delta.normalized:Vector3.zero;MoveSpeed=distance>3?1.7f:.85f;Intent="Stalking";
 if(fighter.moveInput.sqrMagnitude>0 && Physics.SphereCast(transform.position+Vector3.up*.7f,.34f,fighter.moveInput,out var obstacle,.8f,1<<8))fighter.moveInput=Vector3.Cross(Vector3.up,obstacle.normal).normalized;
}
}}
