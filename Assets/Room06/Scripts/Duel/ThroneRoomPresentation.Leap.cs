// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public partial class ThroneRoomPresentation
{
    enum LeapPhase { Ground, Push, Flight, Land }
    const float LeapGravity = 18f;
    LeapPhase leapPhase;
    float leapClock, liftSpeed, verticalSpeed, takeoffHeight, targetHeight;
    Vector3 leapTravel;

    public bool InLeap => leapPhase != LeapPhase.Ground;
    public bool Airborne => leapPhase == LeapPhase.Flight;
    float LeapAcceleration => mentor ? 24f : LeapGravity;
    float AirTime => 2f * liftSpeed / LeapAcceleration;
    float PushDuration => mentor ? 0.17f : 0.10f;
    float LandingDuration => mentor ? 0.32f : 0.19f;
    public bool WaitingForLeapCut => leapPhase == LeapPhase.Push ||
        (Airborne && leapClock < AirTime - MentorContact - 0.035f);
    public bool PlaysMentorJumpChop => mentor && mentorJumpChopAvailable && UsesDuelFootwork && InLeap;

    public float MentorJumpChopTime
    {
        get
        {
            // The source clip takes off at 0.16 and lands at 0.53.
            switch (leapPhase)
            {
                case LeapPhase.Push: return Mathf.Lerp(0f, 0.16f, leapClock / PushDuration);
                case LeapPhase.Flight: return Mathf.Lerp(0.16f, 0.53f, leapClock / AirTime);
                default: return Mathf.Lerp(0.53f, 1f, leapClock / LandingDuration);
            }
        }
    }

    public bool Rising => leapPhase == LeapPhase.Push || (Airborne && verticalSpeed > 0f);

    public bool BeginLeap(Vector3 horizontalTravel)
    {
        if (InLeap || !UsesDuelFootwork || controller == null || !controller.enabled) return false;
        if ((controller.Move(Vector3.down * 0.12f) & CollisionFlags.Below) == 0) return false;
        liftSpeed = mentor ? Mathf.Sqrt(2f * LeapAcceleration *
            Mathf.Lerp(0.42f, 0.64f, horizontalTravel.magnitude / 2.2f)) : 6.0f;
        leapTravel = Vector3.ProjectOnPlane(horizontalTravel, Vector3.up) / AirTime;
        leapPhase = LeapPhase.Push;
        leapClock = 0f;
        return true;
    }

    public void ResetLeap()
    {
        leapPhase = LeapPhase.Ground;
        feetPlanted = false;
        leapClock = 0f;
    }

    void AdvanceLeap()
    {
        if (!InLeap) return;
        if (controller == null || !controller.enabled) { ResetLeap(); return; }
        float dt = Time.deltaTime;
        leapClock += dt;
        if (leapPhase == LeapPhase.Push && leapClock >= PushDuration)
        {
            leapPhase = LeapPhase.Flight;
            targetHeight = takeoffHeight = transform.position.y;
            verticalSpeed = liftSpeed;
            leapClock = 0f;
        }
        if (Airborne)
        {
            float rise = verticalSpeed * dt - 0.5f * LeapAcceleration * dt * dt;
            verticalSpeed -= LeapAcceleration * dt;
            // Keep sub-millimetre displacements near the apex when the controller skips a tiny move.
            targetHeight += rise;
            CollisionFlags contacts = controller.Move(leapTravel * dt + Vector3.up * (targetHeight - transform.position.y));
            if ((contacts & CollisionFlags.Above) != 0)
            {
                verticalSpeed = Mathf.Min(0f, verticalSpeed);
                targetHeight = transform.position.y;
            }
            if (verticalSpeed < 0f && (contacts & CollisionFlags.Below) != 0)
            {
                leapPhase = LeapPhase.Land;
                leapClock = 0f;
                if (mentor)
                {
                    leftPlant = MakePlant(-1);
                    rightPlant = MakePlant(1);
                    leftPlant.position += transform.forward * 0.13f;
                    rightPlant.position -= transform.forward * 0.08f;
                    steppingFoot = 0;
                    feetPlanted = true;
                }
                else feetPlanted = false;
                if (mentor) ThroneRoomCombatImpact.Landing(transform.position, IsReacting);
                else ThroneRoomDuelBurst.GroundWave(transform.position, new Color(0.35f, 0.75f, 1f, 0.68f), 0.72f, 0.24f);
            }
        }
        else if (leapPhase == LeapPhase.Land && leapClock >= LandingDuration) leapPhase = LeapPhase.Ground;
    }

    void PoseLeap()
    {
        if (!InLeap || hips == null) return;
        if (mentor)
        {
            PoseMentorLeap();
            return;
        }
        float tuck = Airborne ? Mathf.Clamp01((transform.position.y - takeoffHeight) / 0.75f) : 0f;
        float compress = leapPhase == LeapPhase.Push ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(leapClock / 0.10f))
            : leapPhase == LeapPhase.Land ? Mathf.Sin(Mathf.PI * Mathf.Clamp01(leapClock / 0.19f)) : 0f;
        hips.position -= Vector3.up * (compress * 0.11f);
        if (chest != null) chest.rotation = Quaternion.AngleAxis(7f * compress + 6f * tuck, transform.right) * chest.rotation;
        if (!Airborne) return;
        Vector3 lead = transform.TransformDirection(new Vector3(0f,0.23f,0.20f)) * tuck;
        Vector3 trail = transform.TransformDirection(new Vector3(0f,0.13f,-0.20f)) * tuck;
        SolveLimb(rightLeg,rightShin,rightFoot,StancePosition(1) + lead,transform.forward);
        SolveLimb(leftLeg,leftShin,leftFoot,StancePosition(-1) + trail,transform.forward);
        if (!IsAttacking && rightHand != null)
            SolveLimb(rightArm,rightForearm,rightHand,Vector3.Lerp(rightHand.position,
                transform.TransformPoint(new Vector3(0.28f,1.56f,0.18f)),tuck),transform.right - Vector3.up);
    }
    void PoseMentorLeap()
    {
        float progress = Airborne ? Mathf.Clamp01(leapClock / AirTime) : 0f;
        float push = leapPhase == LeapPhase.Push ? Mathf.Clamp01(leapClock / PushDuration) : 0f;
        float land = leapPhase == LeapPhase.Land ? Mathf.Clamp01(leapClock / LandingDuration) : 0f;
        float load = Mathf.Sin(Mathf.PI * push);
        float absorb = Mathf.Sin(Mathf.PI * Mathf.Pow(land, 0.72f));
        float tuck = Mathf.Sin(Mathf.PI * progress);
        hips.position += transform.forward * (0.045f * load + 0.07f * absorb)
            - Vector3.up * (0.14f * load + 0.15f * absorb);
        if (chest != null)
            chest.rotation = Quaternion.AngleAxis(11f * load + 13f * tuck + 9f * absorb, transform.right)
                * Quaternion.AngleAxis(-8f * tuck, transform.up) * chest.rotation;

        // The left knee leads; the rear boot finishes the push and follows later.
        if (Airborne)
        {
            float leadLift = Mathf.Sin(Mathf.PI * Mathf.Pow(progress, 0.78f));
            float trailLift = Mathf.Sin(Mathf.PI * Mathf.Pow(progress, 1.35f));
            float extend = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(0.48f,0.91f,progress));
            Vector3 lead = StancePosition(-1) + transform.forward * (0.19f * leadLift + 0.13f * extend)
                + Vector3.up * (0.27f * leadLift * (1f - extend));
            Vector3 trail = StancePosition(1) - transform.forward * (0.25f * trailLift + 0.08f * extend)
                + Vector3.up * (0.17f * trailLift);
            SolveLimb(leftLeg,leftShin,leftFoot,lead,transform.forward);
            SolveLimb(rightLeg,rightShin,rightFoot,trail,transform.forward);
            if (leftHand != null && !IsReacting)
            {
                Vector3 counterweight = transform.TransformPoint(new Vector3(-0.37f,1.18f,-0.08f));
                SolveLimb(leftArm,leftForearm,leftHand,Vector3.Lerp(leftHand.position,counterweight,tuck),
                    -transform.right * 0.4f - Vector3.up);
            }
            leftFoot.rotation = Quaternion.AngleAxis(-9f * leadLift,transform.right) * transform.rotation * leftRestRotation;
            rightFoot.rotation = Quaternion.AngleAxis(22f * trailLift,transform.right) * transform.rotation * rightRestRotation;
        }
    }

}

}
