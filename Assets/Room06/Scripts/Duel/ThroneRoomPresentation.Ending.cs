// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public partial class ThroneRoomPresentation
{
    public enum EndingPose { Standing, Collapse, Seated, Inspect, Drink }

    EndingPose endingPose;
    float endingPoseWeight;
    Vector3 endingSeatAnchor;
    bool endingBootsPlanted;
    Quaternion endingLeftBoot, endingRightBoot;
    float endingLeftAnkleHeight, endingRightAnkleHeight;
    float chapterDeathStarted = -1f;
    public bool IsChapterDeathPose => chapterDeathStarted >= 0f;

    // Reuse the reference collapse pose, with a short fall instead of an instant
    // pose snap. The same Animator continues to own the skeleton during death.
    public void PlayChapterDeath()
    {
        chapterDeathStarted = Time.time;
        if (Physics.Raycast(transform.position + Vector3.up * .4f, Vector3.down, out var ground, 3f, 1 << 8, QueryTriggerInteraction.Ignore))
            transform.position = new Vector3(transform.position.x, ground.point.y, transform.position.z);
        SetEndingPose(EndingPose.Collapse, 0);
    }

    void AdvanceChapterDeath()
    {
        if (chapterDeathStarted >= 0f)
            endingPoseWeight = Mathf.SmoothStep(0f, 1f, (Time.time - chapterDeathStarted) / .78f);
    }

    public void ResetChapterPose()
    {
        RestoreBasePose();
        chapterDeathStarted = -1f; HasEndingPose = false; endingPose = EndingPose.Standing;
        endingPoseWeight = 0; endingBootsPlanted = false;
        CancelAttack(); ResetLeap();
        hitStarted = deflectedStarted = guardUntil = dodgeStarted = -10f;
        feetPlanted = false; lastAction = -1; transitionPelvis = Vector3.zero;
        if (animatorFrozen && animator != null) animator.speed = savedAnimatorSpeed;
        animatorFrozen = false;
        if (torch != null) torch.gameObject.SetActive(true);
        if (torchRim != null) torchRim.enabled = true;
        if (heldDagger != null) heldDagger.gameObject.SetActive(true);
    }

    public bool HasEndingPose { get; private set; }
    internal bool IsTakingEndingSeat => HasEndingPose && endingPose == EndingPose.Seated;
    public Transform EndingHand => rightHand;
    public Transform EndingForearm => rightForearm;
    public Vector3 EndingGrip => seatedRightPalm.middle == null ? rightHand.position
        : Vector3.Lerp(rightHand.position, seatedRightPalm.middle.position, 0.73f);
    public Vector3 EndingMouth
    {
        get
        {
            Transform head = animator.GetBoneTransform(HumanBodyBones.Head);
            return (head == null ? neck.position : head.position) + transform.forward * 0.12f + Vector3.up * 0.028f;
        }
    }

    public void SetEndingPose(EndingPose pose, float weight = 1f)
    {
        if (!HasEndingPose)
        {
            CancelAttack();
            ResetLeap();
            if (controller != null) controller.enabled = false;
            if (heldDagger != null) heldDagger.gameObject.SetActive(false);
            SetDaggerGripClosed(false);
            HideBloodPactVisuals();
            if (daggerGripSkin != null) daggerGripSkin.SetBlendShapeWeight(daggerGripShape, 0f);
            if (torch != null) torch.gameObject.SetActive(false);
            if (torchRim != null) torchRim.enabled = false;
            if (bladeRibbon != null) bladeRibbon.Clear();
        }
        HasEndingPose = true;
        endingPose = pose;
        endingPoseWeight = Mathf.Clamp01(weight);
        if (pose != EndingPose.Seated) endingBootsPlanted = false;
    }

    internal void SetEndingSeatAnchor(Vector3 anchor) => endingSeatAnchor = anchor;

    void ApplyEndingPose()
    {
        if (hips == null) return;
        float weight = endingPoseWeight;
        switch (endingPose)
        {
            case EndingPose.Collapse:
                ApplyEndingCollapse(weight);
                break;
            case EndingPose.Seated:
                if (weight > 0f) PoseEndingSeat(weight);
                break;
            case EndingPose.Inspect:
            case EndingPose.Drink:
                ApplyEndingHandPose(weight, endingPose == EndingPose.Drink);
                break;
        }
    }

    void PoseEndingSeat(float weight)
    {
        if (!endingBootsPlanted && leftFoot != null && rightFoot != null)
        {
            Quaternion inverseHeading = Quaternion.Inverse(transform.rotation);
            endingLeftBoot = inverseHeading * leftFoot.rotation;
            endingRightBoot = inverseHeading * rightFoot.rotation;
            endingLeftAnkleHeight = leftFoot.position.y - transform.position.y;
            endingRightAnkleHeight = rightFoot.position.y - transform.position.y;
            endingBootsPlanted = true;
        }

        float breath = Mathf.Sin(Time.unscaledTime * 1.7f);
        hips.position = Vector3.Lerp(hips.position, SeatedPoint(-0.012f, 0.82f, 0.36f), weight);
        if (chest != null)
            chest.rotation = Quaternion.AngleAxis((7f + breath * 1.6f) * weight, transform.right) * chest.rotation;
        if (neck != null)
            neck.rotation = Quaternion.AngleAxis(-4f * weight, transform.right) * neck.rotation;

        // Plant the boots relative to the dais while the pelvis travels back into the chair.
        float plant = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(weight / 0.18f));
        Vector3 leftAnkle = endingSeatAnchor - transform.right * 0.22f + Vector3.up * endingLeftAnkleHeight + transform.forward * 0.54f;
        Vector3 rightAnkle = endingSeatAnchor + transform.right * 0.21f + Vector3.up * endingRightAnkleHeight + transform.forward * 0.58f;
        SeatLimb(leftLeg, leftShin, leftFoot, leftAnkle, transform.forward - transform.right * 0.19f, plant);
        SeatLimb(rightLeg, rightShin, rightFoot, rightAnkle, transform.forward + transform.right * 0.19f, plant);
        PoseSeatedFoot(leftFoot, endingLeftBoot, 0f, plant);
        PoseSeatedFoot(rightFoot, endingRightBoot, 0f, plant);

        SeatLimb(leftArm, leftForearm, leftHand, SeatedPoint(-0.21f, 0.93f, 0.67f),
            Vector3.down - transform.right * 0.65f, weight);
        SeatLimb(rightArm, rightForearm, rightHand, SeatedPoint(0.205f, 0.94f, 0.68f),
            Vector3.down + transform.right * 0.65f, weight);
        OrientSeatedPalm(leftHand, seatedLeftPalm, transform.forward, transform.up, 1f, weight);
        OrientSeatedPalm(rightHand, seatedRightPalm, transform.forward, transform.up, -1f, weight);
    }

    void ApplyEndingCollapse(float weight)
    {
        hips.position = Vector3.Lerp(hips.position, SeatedPoint(-0.115f, 0.47f, 0.17f), weight);
        if (chest != null)
            chest.rotation = Quaternion.AngleAxis(57f * weight, transform.right)
                * Quaternion.AngleAxis(-14f * weight, transform.forward) * chest.rotation;
        if (neck != null) neck.rotation = Quaternion.AngleAxis(20f * weight, transform.right) * neck.rotation;
        SeatLimb(leftLeg, leftShin, leftFoot, SeatedPoint(-0.18f, 0.11f, -0.52f), transform.forward - transform.right * 0.18f, weight);
        SeatLimb(rightLeg, rightShin, rightFoot, SeatedPoint(0.29f, 0.105f, 0.42f), transform.forward + transform.right * 0.22f, weight);
        PoseSeatedFoot(rightFoot, rightRestRotation, 11f, weight);
        SeatLimb(leftArm, leftForearm, leftHand, SeatedPoint(-0.29f, 0.11f, 0.58f), Vector3.down - transform.right * 0.5f, weight);
        SeatLimb(rightArm, rightForearm, rightHand, SeatedPoint(0.25f, 0.47f, 0.48f), Vector3.down + transform.right * 0.5f, weight);
    }

    void ApplyEndingHandPose(float weight, bool drinking)
    {
        if (drinking && poseHandler != null)
        {
            poseHandler.GetHumanPose(ref handPose);
            foreach (int index in curlMuscles) handPose.muscles[index] = -0.64f;
            poseHandler.SetHumanPose(ref handPose);
        }
        if (neck != null)
            neck.rotation = Quaternion.AngleAxis((drinking ? -6f : 17f) * weight, transform.right)
                * Quaternion.AngleAxis(6f * weight, transform.up) * neck.rotation;
        Vector3 goal = drinking && neck != null
            ? EndingMouth + transform.forward * 0.195f + transform.right * 0.061f - Vector3.up * 0.083f
            : SeatedPoint(0.19f, 1.23f, 0.46f);
        SeatLimb(rightArm, rightForearm, rightHand, goal, Vector3.down + transform.right * 0.55f, weight);
        if (rightHand != null && rightForearm != null)
        {
            Vector3 toward = (rightHand.position - rightForearm.position).normalized;
            OrientSeatedPalm(rightHand, seatedRightPalm, toward + Vector3.up * 0.14f,
                drinking ? transform.right : transform.up, -1f, weight);
        }
    }
}

}
