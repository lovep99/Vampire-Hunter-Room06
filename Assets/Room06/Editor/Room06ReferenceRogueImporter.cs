// Adapted from FANSHU-0826 finale/throne-room-20261206 @ 4393f58; isolated Room06 model imports.
using System;
using System.Collections.Generic;
using Unity.Collections;
using UnityEditor;
using UnityEngine;

sealed class Room06ReferenceRogueImporter : AssetPostprocessor
{
    internal const string ModelPath = "Assets/Room06/ReferenceAssets/Demo/Characters/LatestRogue/hooded-rogue-rigged.fbx";
    static readonly Vector3 PalmWidth = new Vector3(0.895f, 0f, 0.446f).normalized;
    static readonly Vector3 PalmBack = Vector3.Cross(PalmWidth, Vector3.up);
    static readonly IComparer<BoneWeight1> DescendingWeight =
        Comparer<BoneWeight1>.Create((a, b) => b.weight.CompareTo(a.weight));

    public override uint GetVersion() => 1;

    void OnPostprocessModel(GameObject model)
    {
        if (assetPath != ModelPath) return;
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var bones = skin.bones;
            int handIndex = Array.FindIndex(bones, bone => bone != null && bone.name == "RightHand");
            if (handIndex < 0) continue;

            var hand = bones[handIndex];
            var frame = Quaternion.LookRotation(PalmBack, Vector3.up);
            var fingers = AddJoint("Right Grip Fingers", hand, Vector3.up * 0.116f - PalmWidth * 0.019f, frame);
            var fingertips = AddJoint("Right Grip Fingertips", fingers, Vector3.up * 0.045f, Quaternion.identity);
            var thumb = AddJoint("Right Grip Thumb", hand, PalmWidth * 0.030f + Vector3.up * 0.095f, frame);
            AddJoint("Dagger Grip", hand, Vector3.up * 0.136f - PalmWidth * 0.021f - PalmBack * 0.041f,
                Quaternion.LookRotation(-PalmBack, PalmWidth));

            int firstNewBone = bones.Length;
            Array.Resize(ref bones, firstNewBone + 3);
            bones[firstNewBone] = fingers;
            bones[firstNewBone + 1] = fingertips;
            bones[firstNewBone + 2] = thumb;
            BindGrip(skin.sharedMesh, handIndex, bones, firstNewBone);
            skin.bones = bones;
        }
    }

    static Transform AddJoint(string name, Transform parent, Vector3 position, Quaternion rotation)
    {
        var joint = new GameObject(name).transform;
        joint.SetParent(parent, false);
        joint.SetLocalPositionAndRotation(position, rotation);
        return joint;
    }

    static void BindGrip(Mesh mesh, int handIndex, Transform[] bones, int firstNewBone)
    {
        var bindposes = mesh.bindposes;
        Matrix4x4 toHand = bindposes[handIndex];
        var hand = bones[handIndex];
        Array.Resize(ref bindposes, bones.Length);
        for (int i = firstNewBone; i < bones.Length; i++)
        {
            Matrix4x4 inHand = hand.worldToLocalMatrix * bones[i].localToWorldMatrix;
            bindposes[i] = inHand.inverse * toHand;
        }
        mesh.bindposes = bindposes;

        var vertices = mesh.vertices;
        var original = mesh.boneWeights;
        var weights = new List<BoneWeight1>(vertices.Length * 2);
        var influences = new BoneWeight1[7];
        var counts = new byte[vertices.Length];
        for (int i = 0; i < vertices.Length; i++)
        {
            var weight = original[i];
            int count = 0;
            if (weight.boneIndex0 == handIndex)
            {
                Vector3 point = toHand.MultiplyPoint3x4(vertices[i]);
                float width = Vector3.Dot(point, PalmWidth);
                float thumb = Ease(0.021f, 0.037f, width) * Ease(0.093f, 0.136f, point.y);
                float fingers = Ease(0.109f, 0.135f, point.y) * (1f - thumb);
                float fingertips = Ease(0.150f, 0.174f, point.y) * fingers;
                AddWeight(influences, ref count, handIndex, weight.weight0 * (1f - thumb - fingers));
                AddWeight(influences, ref count, firstNewBone, weight.weight0 * (fingers - fingertips));
                AddWeight(influences, ref count, firstNewBone + 1, weight.weight0 * fingertips);
                AddWeight(influences, ref count, firstNewBone + 2, weight.weight0 * thumb);
            }
            else AddWeight(influences, ref count, weight.boneIndex0, weight.weight0);

            AddWeight(influences, ref count, weight.boneIndex1, weight.weight1);
            AddWeight(influences, ref count, weight.boneIndex2, weight.weight2);
            AddWeight(influences, ref count, weight.boneIndex3, weight.weight3);
            Array.Sort(influences, 0, count, DescendingWeight);
            counts[i] = (byte)count;
            for (int j = 0; j < count; j++) weights.Add(influences[j]);
        }

        using var packedCounts = new NativeArray<byte>(counts, Allocator.Temp);
        using var packed = new NativeArray<BoneWeight1>(weights.ToArray(), Allocator.Temp);
        mesh.SetBoneWeights(packedCounts, packed);
    }

    static void AddWeight(BoneWeight1[] weights, ref int count, int bone, float amount)
    {
        if (amount <= 0f) return;
        weights[count++] = new BoneWeight1 { boneIndex = bone, weight = amount };
    }

    static float Ease(float start, float end, float value) =>
        Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, value));
}
