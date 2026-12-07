// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public partial class ThroneRoomPresentation
{
    struct FootPlant
    {
        public Vector3 position, origin, destination;
        public Quaternion heading, originHeading, relativeRotation;
    }

    FootPlant leftPlant, rightPlant;
    Vector3 footworkRoot, footworkVelocity;
    float stepStarted, stepDuration;
    bool feetPlanted;
    int steppingFoot, dodgeLeadSide;
    Vector3 dodgeStartLeft, dodgeStartRight, dodgeFootDirection;
    Quaternion leftRestRotation, rightRestRotation;
    bool animatedFootingCached;
    bool leadFootLanded;

    void SampleFootworkMotion()
    {
        Vector3 root = transform.position;
        Vector3 movement = Vector3.ProjectOnPlane(root - footworkRoot, Vector3.up);
        footworkRoot = root;
        if (!UsesDuelFootwork || leftFoot == null || rightFoot == null)
        {
            feetPlanted = false;
            footworkVelocity = Vector3.zero;
            return;
        }

        if (!feetPlanted || movement.sqrMagnitude > 0.95f * 0.95f)
        {
            leftPlant = MakePlant(-1);
            rightPlant = MakePlant(1);
            feetPlanted = true;
            steppingFoot = 0;
            footworkVelocity = Vector3.zero;
        }
        else if (Time.deltaTime > 0f)
        {
            float dt = Time.deltaTime;
            footworkVelocity = Vector3.Lerp(footworkVelocity, movement / dt, 1f - Mathf.Exp(-24f * dt));
        }
    }

    void PrepareFootstep()
    {
        if (!feetPlanted || IsDodging || Airborne)
            return;
        Vector3 leftRest = StancePosition(-1);
        Vector3 rightRest = StancePosition(1);
        if (steppingFoot != 0 && Time.time - stepStarted >= stepDuration)
        {
            ref FootPlant landed = ref (steppingFoot < 0 ? ref leftPlant : ref rightPlant);
            landed.position = landed.destination;
            landed.heading = transform.rotation;
            steppingFoot = 0;
        }

        bool absorbingLanding = mentor && leapPhase == LeapPhase.Land && leapClock < 0.12f;
        if (steppingFoot == 0 && !absorbingLanding)
        {
            float leftError = FootPlacementError(leftRest, leftPlant);
            float rightError = FootPlacementError(rightRest, rightPlant);
            float tolerance = footworkVelocity.sqrMagnitude < 0.04f ? 0.055f : 0.17f;
            if (Mathf.Max(leftError, rightError) > tolerance * tolerance)
            {
                float lateral = Vector3.Dot(footworkVelocity, transform.right);
                if (Mathf.Abs(leftError - rightError) < 0.012f && Mathf.Abs(lateral) > 0.3f)
                    steppingFoot = lateral < 0f ? -1 : 1;
                else steppingFoot = leftError > rightError ? -1 : 1;
                ref FootPlant foot = ref (steppingFoot < 0 ? ref leftPlant : ref rightPlant);
                foot.origin = foot.position;
                foot.originHeading = foot.heading;
                stepStarted = Time.time;
                stepDuration = Mathf.Lerp(0.235f, 0.115f, Mathf.InverseLerp(0.9f, 5.0f, footworkVelocity.magnitude));
                foot.destination = PredictStep(steppingFoot);
            }
        }
    }

    void PoseFootwork()
    {
        if (!feetPlanted) return;
        if (IsDodging)
        {
            // Carry the feet through the hop instead of solving toward old world-space footprints.
            float travel = (Time.time - dodgeStarted) / Mathf.Max(0.01f, dodgePoseDuration - 0.14f);
            PoseDodgeFoot(ref leftPlant, -1, dodgeLeadSide, travel, leftLeg, leftShin, leftFoot);
            PoseDodgeFoot(ref rightPlant, 1, dodgeLeadSide, travel, rightLeg, rightShin, rightFoot);
            steppingFoot = 0;
            return;
        }
        ApplyFootPlant(ref leftPlant, -1, leftLeg, leftShin, leftFoot);
        ApplyFootPlant(ref rightPlant, 1, rightLeg, rightShin, rightFoot);
    }

    void PoseDodgeFoot(ref FootPlant plant, int side, int lead, float travel,
        Transform leg, Transform shin, Transform foot)
    {
        bool leading = side == lead;
        float liftOff = leading ? 0f : 0.19f;
        float touchDown = leading ? 0.83f : 1.28f;
        float phase = Mathf.InverseLerp(liftOff, touchDown, travel);
        float arc = Mathf.Sin(Mathf.PI * phase);
        Vector3 start = side < 0 ? dodgeStartLeft : dodgeStartRight;
        Vector3 rest = StancePosition(side);
        Vector3 goal;
        if (leading && leadFootLanded)
            goal = plant.position;
        else
        {
            // The trailing boot stays at takeoff, then comes underneath the advancing hip.
            float release = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(liftOff, liftOff + 0.24f, travel));
            float reach = leading ? 0.12f * arc : -0.16f * arc;
            goal = Vector3.Lerp(start, rest + dodgeFootDirection * reach, release);
            goal.y += arc * (leading ? 0.085f : 0.105f);
            if (leading && travel >= touchDown) leadFootLanded = true;
        }
        Vector3 knee = transform.forward + transform.right * (side * 0.10f);
        SolveLimb(leg, shin, foot, goal, knee);
        float pitch = arc * (leading ? -6f : 12f);
        foot.rotation = Quaternion.AngleAxis(pitch, transform.right) * transform.rotation * plant.relativeRotation;
        plant.position = goal;
        plant.heading = transform.rotation;
    }

    FootPlant MakePlant(int side)
    {
        return new FootPlant
        {
            position = StancePosition(side),
            heading = transform.rotation,
            relativeRotation = side < 0 ? leftRestRotation : rightRestRotation
        };
    }

    Vector3 StancePosition(int side)
    {
        bool leading = mentor ? side < 0 : side > 0;
        float ankleHeight = animatedFootingCached ? 0.145f : 0.115f;
        return transform.TransformPoint(new Vector3(side * 0.17f, ankleHeight, leading ? 0.054f : -0.046f));
    }

    float FootPlacementError(Vector3 rest, FootPlant plant)
    {
        // A planted boot also needs to step around when the fighter pivots in place.
        float turn = Quaternion.Angle(plant.heading, transform.rotation) * Mathf.Deg2Rad * 0.33f;
        return (rest - plant.position).sqrMagnitude + turn * turn;
    }

    Vector3 PredictStep(int side)
    {
        Vector3 lead = Vector3.ClampMagnitude(footworkVelocity * (stepDuration + 0.035f), 0.49f);
        Vector3 relative = transform.InverseTransformPoint(StancePosition(side) + lead);
        relative.x = side * Mathf.Clamp(side * relative.x, 0.09f, 0.46f);
        return transform.TransformPoint(relative);
    }

    void ApplyFootPlant(ref FootPlant plant, int side, Transform leg, Transform shin, Transform foot)
    {
        Vector3 position = plant.position;
        Quaternion heading = plant.heading;
        if (steppingFoot == side)
        {
            float progress = Mathf.Clamp01((Time.time - stepStarted) / stepDuration);
            if (progress < 0.63f)
                plant.destination = Vector3.Lerp(plant.destination, PredictStep(side), 1f - Mathf.Exp(-20f * Time.deltaTime));
            float ease = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1f, progress));
            float lift = Mathf.Lerp(0.055f, 0.14f, Mathf.InverseLerp(1f, 7f, footworkVelocity.magnitude));
            position = Vector3.Lerp(plant.origin, plant.destination, ease) + Vector3.up * (Mathf.Sin(ease * Mathf.PI) * lift);
            heading = Quaternion.Slerp(plant.originHeading, transform.rotation, ease);
            float forwardStep = Vector3.Dot(plant.destination - plant.origin, transform.forward);
            float rock = 12f * Mathf.Clamp(forwardStep / 0.38f, -1f, 1f) * Mathf.Sin(2f * Mathf.PI * ease);
            heading *= Quaternion.AngleAxis(rock, Vector3.right);
        }
        SolveLimb(leg, shin, foot, position, transform.forward + transform.right * (side * 0.13f));
        foot.rotation = heading * plant.relativeRotation;
    }
}

}
