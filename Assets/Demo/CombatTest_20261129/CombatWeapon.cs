using UnityEngine;

namespace VampireCombatTest
{
    // Derived from the existing review grip, with persistent equipment and blended weapon offsets.
    public sealed class CombatWeapon : MonoBehaviour
    {
        public CombatMotion motion;
        public Transform hand, socket, sword;
        public SkinnedMeshRenderer skin;
        public int gripShape;
        public bool equipped = true;
        public Vector3 carryOffset = new Vector3(-.025f, -.065f, .13f);
        float roll, tilt, pitch, gripWeight = 1;
        Transform leftHand;
        static readonly Vector3 Thumb = new Vector3(.88f, 0, .48f).normalized;
        static readonly Vector3 Palm = Vector3.Cross(Vector3.up, Thumb);
        static readonly AnimationCurve Cut = new AnimationCurve(
            new Keyframe(.10f,0), new Keyframe(.135f,-26), new Keyframe(.16f,-58), new Keyframe(.18f,-45), new Keyframe(.205f,0),
            new Keyframe(.38f,0), new Keyframe(.40f,-48), new Keyframe(.428f,-76), new Keyframe(.453f,-57), new Keyframe(.48f,0),
            new Keyframe(.645f,0), new Keyframe(.67f,-41), new Keyframe(.695f,-81), new Keyframe(.715f,-63), new Keyframe(.75f,0));
        public Vector3 BladeBase => sword.TransformPoint(0, .11f, 0);
        public Vector3 BladeTip => sword.TransformPoint(0, .975f, 0);

        public void Align(float dt)
        {
            if (!sword || !hand || !socket) return;
            if (!leftHand) leftHand = motion.actor.GetBoneTransform(HumanBodyBones.LeftHand);
            string key = motion.Key;
            float source = motion.SourcePhase;
            float targetRoll = key == "Sword Combo" ? 24 : key == "Sword Block" ? 36 : key == "Sword Attack" ? -18 :
                key == "Light Slash A" || key == "Light Slash Recovery" ? -24 : 0;
            float targetTilt = key == "Sword Combo" ? 25 : 0;
            float targetPitch = key == "Mixamo Sword Combo" ? Cut.Evaluate(source) : 0;
            float smoothing = 1 - Mathf.Exp(-dt * 28);
            roll = Mathf.LerpAngle(roll, targetRoll, smoothing);
            tilt = Mathf.Lerp(tilt, targetTilt, smoothing);
            pitch = Mathf.Lerp(pitch, targetPitch, smoothing);
            Vector3 axis = (hand.position - motion.actor.GetBoneTransform(HumanBodyBones.RightLowerArm).position).normalized;
            Vector3 blade = Vector3.ProjectOnPlane(hand.TransformDirection(Thumb), axis).normalized;
            if (blade.sqrMagnitude < .01f) blade = Vector3.ProjectOnPlane(hand.TransformDirection(Palm), axis).normalized;
            Vector3 inward = Vector3.ProjectOnPlane(-motion.actor.transform.right, axis);
            float sign = Mathf.Sign(Vector3.Dot(Vector3.Cross(blade, inward), axis));
            blade = Quaternion.AngleAxis(pitch + sign * tilt, axis) * blade;
            Vector3 normal = Vector3.ProjectOnPlane(hand.TransformDirection(Palm), blade).normalized;
            if (normal.sqrMagnitude < .01f) normal = axis;
            socket.rotation = Quaternion.LookRotation(normal, blade);
            float transfer = equipped ? 1 : 0;
            bool drawing = key == "Mixamo Draw Sword", sheathing = key == "Mixamo Sheathe Sword";
            if (drawing) transfer = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.35f, .43f, source));
            if (sheathing) transfer = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.72f, .81f, source));
            gripWeight = Mathf.Lerp(gripWeight, transfer, smoothing);
            var frame = motion.actor.transform;
            Vector3 carry = leftHand.position + frame.TransformDirection(carryOffset);
            var carryRotation = Quaternion.LookRotation(frame.right, frame.TransformDirection(new Vector3(-.28f,-.62f,-.73f)));
            var heldRotation = socket.rotation * Quaternion.AngleAxis(roll, Vector3.up);
            sword.SetPositionAndRotation(Vector3.Lerp(carry, socket.position, gripWeight), Quaternion.Slerp(carryRotation, heldRotation, gripWeight));
            bool visible=equipped || sheathing || (drawing && source>=.35f);
            if(sword.gameObject.activeSelf!=visible)sword.gameObject.SetActive(visible);
            if (skin && gripShape >= 0) skin.SetBlendShapeWeight(gripShape, 100 * gripWeight);
        }
    }
}
