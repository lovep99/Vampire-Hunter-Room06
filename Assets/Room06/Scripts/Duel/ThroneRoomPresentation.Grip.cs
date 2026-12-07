// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public partial class ThroneRoomPresentation
{
    Transform gripFingers, gripFingertips, gripThumb;
    Quaternion looseFingers, looseFingertips, looseThumb;

    void CacheGripBones()
    {
        gripFingers = rightHand.Find("Right Grip Fingers");
        if (gripFingers == null) return;
        gripFingertips = gripFingers.Find("Right Grip Fingertips");
        gripThumb = rightHand.Find("Right Grip Thumb");
        looseFingers = gripFingers.localRotation;
        if (gripFingertips != null) looseFingertips = gripFingertips.localRotation;
        if (gripThumb != null) looseThumb = gripThumb.localRotation;
    }

    void SetDaggerGripClosed(bool closed)
    {
        if (gripFingers == null) return;
        gripFingers.localRotation = looseFingers * Quaternion.AngleAxis(closed ? -54f : 0f, Vector3.right);
        if (gripFingertips != null)
            gripFingertips.localRotation = looseFingertips * Quaternion.AngleAxis(closed ? -50f : 0f, Vector3.right);
        if (gripThumb != null)
            gripThumb.localRotation = closed ? looseThumb * Quaternion.Euler(-23f, 0f, 24f) : looseThumb;
    }

    Quaternion PactBladeRotation(Quaternion fallback)
    {
        Vector3 edge = transform.TransformDirection(new Vector3(0.28f, 0.91f, 0.30f)).normalized;
        if (rightForearm == null) return fallback;
        Vector3 fingers = Vector3.ProjectOnPlane(rightHand.position - rightForearm.position, edge);
        if (fingers.sqrMagnitude < 0.0001f) return fallback;
        return Quaternion.LookRotation(Vector3.Cross(fingers.normalized, edge), edge);
    }
}

}
