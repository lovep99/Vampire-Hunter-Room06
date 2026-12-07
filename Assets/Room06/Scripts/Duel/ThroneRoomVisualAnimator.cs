// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public class ThroneRoomVisualAnimator : MonoBehaviour
{
    internal static readonly int GroundSlashState = Animator.StringToHash("Base Layer.Ground Slash");
    internal static readonly int MentorBlockState = Animator.StringToHash("Base Layer.Mentor Block");
    internal static readonly int MentorCleaveState = Animator.StringToHash("Base Layer.Mentor Cleave");
    internal static readonly int MentorJumpChopState = Animator.StringToHash("Base Layer.Mentor Jump Chop");
    static readonly int SlashTimeParameter = Animator.StringToHash("GroundSlashTime");
    public Animator animator;
    Vector3 previous;
    ThroneRoomPresentation presentation;
    string state = "Idle";
    float speed;
    float stridePhase;
    int weaponState;

    void Start()
    {
        previous = transform.position;
        presentation = GetComponent<ThroneRoomPresentation>();
    }

    void LateUpdate()
    {
        Vector3 delta = Vector3.ProjectOnPlane(transform.position - previous, Vector3.up);
        previous = transform.position;
        if (animator == null || Time.deltaTime <= 0f) return;
        float measured = delta.sqrMagnitude < 0.95f * 0.95f ? delta.magnitude / Time.deltaTime : 0f;
        speed = Mathf.Lerp(speed, measured, 1f - Mathf.Exp(-20f * Time.deltaTime));
        bool offStride = presentation != null && (presentation.IsDodging || presentation.InLeap || presentation.IsTakingEndingSeat);
        string next = "Idle";
        if (!offStride && speed > (state == "Idle" ? 0.26f : 0.14f))
            next = presentation != null && (presentation.mentor || presentation.UsesDuelFootwork || presentation.HasEndingPose) ? "Walk" : "Run";
        if (presentation != null && presentation.UsesDuelFootwork && !offStride)
        {
            Vector3 velocity = measured > 0f ? transform.InverseTransformDirection(delta / Time.deltaTime) : Vector3.zero;
            animator.SetFloat("TravelRight", velocity.x, 0.09f, Time.deltaTime);
            animator.SetFloat("TravelForward", velocity.z, 0.09f, Time.deltaTime);
            // The shared sword idle sinks into a deep crouch. Use the armored mentor's standing clip at rest.
            next = presentation.mentor && speed < (state == "Idle" ? 0.32f : 0.20f) ? "Idle" : "DuelMove";
        }
        if (presentation != null)
        {
            if (presentation.PlaysMentorJumpChop)
            {
                PlayWeaponState(MentorJumpChopState, presentation.MentorJumpChopTime);
                return;
            }
            if (presentation.PlaysMentorBlock)
            {
                PlayWeaponState(MentorBlockState, presentation.MentorBlockTime);
                return;
            }
            if (presentation.PlaysMentorCleave)
            {
                PlayWeaponState(MentorCleaveState, presentation.MentorCleaveTime);
                return;
            }
            if (presentation.PlaysGroundSlash)
            {
                PlayWeaponState(GroundSlashState, presentation.GroundSlashTime);
                return;
            }
        }
        if (weaponState != 0)
        {
            weaponState = 0;
            state = next;
            animator.CrossFadeInFixedTime(next, 0.12f);
            return;
        }
        if (next == state) return;
        // Resume the support leg that was underneath the character at interruption.
        AnimatorStateInfo clip = animator.GetCurrentAnimatorStateInfo(0);
        if (state != "Idle" && clip.IsName(state))
            stridePhase = Mathf.Repeat(clip.normalizedTime, 1f);
        state = next;
        animator.CrossFade(next, 0.15f, 0, next == "Idle" ? 0f : stridePhase);
    }
    void PlayWeaponState(int next, float phase)
    {
        animator.SetFloat(SlashTimeParameter, phase);
        if (weaponState != next) animator.CrossFadeInFixedTime(next, 0.07f);
        weaponState = next;
    }
}

}
