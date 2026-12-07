// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public partial class ThroneRoomPresentation
{
    struct Palm
    {
        public Transform middle, index, little;
    }

    Palm seatedLeftPalm, seatedRightPalm;
    int lastSeatedCue = -1;
    float seatedCueStarted;
    float seatedYaw, seatedPitch, seatedGesture;

    void CacheSeatedHands()
    {
        seatedLeftPalm = new Palm
        {
            middle = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal),
            index = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal),
            little = animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal)
        };
        seatedRightPalm = new Palm
        {
            middle = animator.GetBoneTransform(HumanBodyBones.RightMiddleProximal),
            index = animator.GetBoneTransform(HumanBodyBones.RightIndexProximal),
            little = animator.GetBoneTransform(HumanBodyBones.RightLittleProximal)
        };
    }

    void PoseSeatedMentor(float weight)
    {
        float now = Time.time;
        int cue = director.EliasDialogueCue;
        if (cue != lastSeatedCue)
        {
            lastSeatedCue = cue;
            seatedCueStarted = now;
        }

        float lineAge = now - seatedCueStarted;
        float gestureTarget = cue < 0 ? 0f : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.57f, lineAge))
            * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.95f, 1.75f, lineAge)));
        seatedGesture = Mathf.Lerp(seatedGesture, gestureTarget, 1f - Mathf.Exp(-9f * Time.deltaTime));
        float gesture = seatedGesture;
        float inhale = Mathf.Sin(now * 1.75f);
        float sway = Mathf.Sin(now * 0.54f);

        // Let the pelvis settle into the seat while the upper body moves over it.
        Vector3 seat = SeatedPoint(-0.035f + sway * 0.009f, 0.85f + inhale * 0.006f, 0.40f + gesture * 0.042f);
        hips.position = Vector3.Lerp(hips.position, seat, weight);
        hips.rotation = Quaternion.AngleAxis((3f + sway) * weight, transform.forward) * hips.rotation;
        if (chest != null)
        {
            Quaternion lean = Quaternion.AngleAxis((4f + gesture * 6f + inhale * 1.55f) * weight, transform.right);
            Quaternion turn = Quaternion.AngleAxis((3f - gesture * 7f + sway * 2f) * weight, transform.up);
            chest.rotation = turn * lean * chest.rotation;
        }

        // Stagger the feet and hold their positions as the torso breathes.
        Quaternion leftBoot = leftFoot != null ? leftFoot.rotation : Quaternion.identity;
        Quaternion rightBoot = rightFoot != null ? rightFoot.rotation : Quaternion.identity;
        SeatLimb(leftLeg, leftShin, leftFoot, SeatedPoint(-0.23f, 0.135f, 0.57f),
            transform.forward - transform.right * 0.26f, weight);
        SeatLimb(rightLeg, rightShin, rightFoot, SeatedPoint(0.22f, 0.138f, 0.64f),
            transform.forward + transform.right * 0.32f, weight);
        if (leftFoot != null) leftFoot.rotation = Quaternion.Slerp(leftFoot.rotation, leftBoot, weight);
        if (rightFoot != null) rightFoot.rotation = Quaternion.Slerp(rightFoot.rotation, rightBoot, weight);

        Vector3 leftThigh = SeatedPoint(-0.19f, 0.83f, 0.58f);
        Vector3 rightThigh = SeatedPoint(0.19f, 0.84f, 0.57f);
        Vector3 speakingHand = SeatedPoint(0.20f, 1.17f + 0.03f * inhale, 0.74f);
        SeatLimb(leftArm, leftForearm, leftHand, leftThigh, Vector3.down - transform.right * 0.7f, weight);
        SeatLimb(rightArm, rightForearm, rightHand, Vector3.Lerp(rightThigh, speakingHand, gesture),
            Vector3.down + transform.right * 0.58f, weight);
        if (daggerGrip != null)
        {
            AimPalm(leftHand, new Vector3(0.616f, 0f, 0.788f), transform.forward - transform.up * 0.4f, transform.up, weight);
            AimPalm(rightHand, -(daggerGrip.localRotation * Vector3.forward), transform.forward + transform.up * (gesture * 0.55f - 0.4f),
                Vector3.Slerp(transform.up, -transform.right, gesture * 0.45f), weight);
        }
        OrientSeatedPalm(leftHand, seatedLeftPalm, transform.forward + transform.right * 0.16f,
            transform.up, 1f, weight);
        OrientSeatedPalm(rightHand, seatedRightPalm, transform.forward - transform.right * 0.21f + transform.up * (gesture * 0.24f),
            Vector3.Slerp(transform.up, -transform.right, gesture * 0.38f), -1f, weight);
        PoseSeatedGaze(weight, gesture, inhale);
    }

    static void AimPalm(Transform hand, Vector3 localBack, Vector3 fingers, Vector3 back, float weight)
    {
        Quaternion pose = Quaternion.LookRotation(fingers, back)
            * Quaternion.Inverse(Quaternion.LookRotation(Vector3.up, localBack));
        hand.rotation = Quaternion.Slerp(hand.rotation, pose, weight);
    }

    Vector3 SeatedPoint(float right, float height, float forward)
    {
        return transform.position + transform.right * right + Vector3.up * height + transform.forward * forward;
    }

    void PoseSeatedFoot(Transform foot, Quaternion rest, float turn, float weight)
    {
        if (foot == null) return;
        Quaternion planted = Quaternion.AngleAxis(turn, Vector3.up) * transform.rotation * rest;
        foot.rotation = Quaternion.Slerp(foot.rotation, planted, weight);
    }

    void PoseSeatedGaze(float weight, float gesture, float inhale)
    {
        if (neck == null || director.player == null) return;
        Vector3 listener = director.player.transform.position + Vector3.up * 1.57f;
        Vector3 direction = transform.InverseTransformDirection(listener - neck.position);
        float yaw = Mathf.Clamp(Mathf.Atan2(direction.x, Mathf.Max(0.2f, direction.z)) * Mathf.Rad2Deg, -19f, 19f);
        float pitch = Mathf.Clamp(Mathf.Atan2(-direction.y, Mathf.Max(0.8f, direction.z)) * Mathf.Rad2Deg, -6f, 8f);
        float settle = 1f - Mathf.Exp(-5f * Time.deltaTime);
        seatedYaw = Mathf.Lerp(seatedYaw, yaw - 2.5f * gesture, settle);
        seatedPitch = Mathf.Lerp(seatedPitch, pitch + 3.5f * gesture, settle);
        neck.rotation = Quaternion.AngleAxis(seatedYaw * weight, transform.up)
            * Quaternion.AngleAxis((seatedPitch - 2f + inhale * 0.75f) * weight, transform.right) * neck.rotation;
    }

    static void OrientSeatedPalm(Transform hand, Palm palm, Vector3 toward, Vector3 back, float handedness, float weight)
    {
        if (hand == null || palm.middle == null || palm.index == null || palm.little == null) return;
        Vector3 fingers = palm.middle.position - hand.position;
        Vector3 normal = Vector3.Cross(fingers, palm.index.position - palm.little.position) * handedness;
        if (normal.sqrMagnitude < 0.000000001f) return;

        Quaternion rotation = Quaternion.LookRotation(toward, back)
            * Quaternion.Inverse(Quaternion.LookRotation(fingers, normal)) * hand.rotation;
        hand.rotation = Quaternion.Slerp(hand.rotation, rotation, weight * 0.84f);
    }

    static void SeatLimb(Transform upper, Transform lower, Transform end, Vector3 contact, Vector3 bend, float weight)
    {
        if (end != null) SolveLimb(upper, lower, end, Vector3.Lerp(end.position, contact, weight), bend);
    }
}

}
