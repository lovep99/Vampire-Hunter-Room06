// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public partial class ThroneRoomPresentation
{
    float awakeningKneel, awakeningSurge, awakeningGaze;

    internal Vector3 AwakeningChest
    {
        get
        {
            Vector3 center = chest != null ? chest.position : transform.position + Vector3.up * 1.2f;
            return center + transform.forward * 0.16f;
        }
    }

    internal void SetAwakeningPose(float kneel, float surge, float gaze = 0f)
    {
        awakeningKneel = kneel;
        awakeningSurge = surge;
        awakeningGaze = gaze;
    }

    void PoseAwakening()
    {
        if (awakeningKneel > 0f && hips != null)
        {
            float weight = awakeningKneel;
            hips.position = Vector3.Lerp(hips.position, SeatedPoint(-0.12f, 0.54f, 0.14f), weight);
            if (chest != null)
                chest.rotation = Quaternion.AngleAxis((36f - 12f * awakeningGaze) * weight, transform.right) * chest.rotation;
            if (neck != null)
                neck.rotation = Quaternion.AngleAxis((12f - 36f * awakeningGaze) * weight, transform.right) * neck.rotation;

            SeatLimb(leftLeg, leftShin, leftFoot, SeatedPoint(-0.25f, 0.13f, -0.42f), transform.forward - transform.right * 0.27f, weight);
            SeatLimb(rightLeg, rightShin, rightFoot, SeatedPoint(0.32f, 0.105f, 0.43f), transform.forward + transform.right * 0.24f, weight);
            PoseSeatedFoot(rightFoot, rightRestRotation, 0f, weight);
            SeatLimb(leftArm, leftForearm, leftHand, SeatedPoint(-0.34f, 0.33f, 0.46f), Vector3.down - transform.right * 0.5f, weight);
            SeatLimb(rightArm, rightForearm, rightHand, SeatedPoint(0.28f, 0.58f, 0.46f), Vector3.down + transform.right * 0.5f, weight);
        }
        if (awakeningSurge <= 0f) return;

        if (chest != null)
            chest.rotation = Quaternion.AngleAxis(-13f * awakeningSurge, transform.right) * chest.rotation;
        if (neck != null)
            neck.rotation = Quaternion.AngleAxis(-16f * awakeningSurge, transform.right) * neck.rotation;
        Vector3 claw = transform.TransformPoint(new Vector3(-0.54f, 1.13f, 0.31f));
        SeatLimb(leftArm, leftForearm, leftHand, claw, Vector3.down - transform.right * 0.64f, awakeningSurge);
    }
}

}
