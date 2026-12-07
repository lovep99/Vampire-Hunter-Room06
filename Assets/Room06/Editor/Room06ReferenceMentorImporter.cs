// Adapted from FANSHU-0826 finale/throne-room-20261206 @ 4393f58; isolated Room06 model imports.
using System;
using UnityEditor;
using UnityEngine;

sealed class Room06ReferenceMentorImporter : AssetPostprocessor
{
    internal const string ModelPath = "Assets/Room06/ReferenceAssets/Demo/Characters/MentorVampire/vampire-rigged.fbx";
    internal static readonly Vector3 PalmWidth = new Vector3(0.748f, 0f, 0.664f).normalized;
    internal static readonly Vector3 BackOfPalm = Vector3.Cross(PalmWidth, Vector3.up);

    void OnPostprocessModel(GameObject model)
    {
        if (assetPath != ModelPath) return;
        foreach (var skin in model.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            int hand = Array.FindIndex(skin.bones, bone => bone.name == "RightHand");
            if (hand >= 0) AddDaggerGrip(skin.sharedMesh, hand);
        }
    }

    static void AddDaggerGrip(Mesh mesh, int hand)
    {
        const float knuckles = 0.145f;
        const float curlRadius = 0.043f;
        var positions = mesh.vertices;
        var normals = mesh.normals;
        var weights = mesh.boneWeights;
        var positionDeltas = new Vector3[positions.Length];
        var normalDeltas = new Vector3[positions.Length];
        Matrix4x4 toHand = mesh.bindposes[hand];
        Matrix4x4 toMesh = toHand.inverse;

        for (int i = 0; i < positions.Length; i++)
        {
            BoneWeight weight = weights[i];
            if (weight.boneIndex0 != hand) continue;
            Vector3 point = toHand.MultiplyPoint3x4(positions[i]);
            if (point.y <= knuckles) continue;

            float width = Vector3.Dot(point, PalmWidth);
            // Keep the thumb outside the grip while the four fingers curl around the handle.
            float finger = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.051f, 0.075f, width));
            float angle = Mathf.Min(2.2f, (point.y - knuckles) / curlRadius);
            float radius = curlRadius + Vector3.Dot(point, BackOfPalm);
            Vector3 curled = PalmWidth * width + Vector3.up * (knuckles + Mathf.Sin(angle) * radius)
                + BackOfPalm * (-curlRadius + Mathf.Cos(angle) * radius);
            float influence = finger * weight.weight0;
            positionDeltas[i] = toMesh.MultiplyVector(curled - point) * influence;
            if (normals.Length == positions.Length)
            {
                Quaternion rotation = Quaternion.AngleAxis(-angle * Mathf.Rad2Deg, PalmWidth);
                Vector3 normal = toHand.MultiplyVector(normals[i]);
                normalDeltas[i] = (toMesh.MultiplyVector(rotation * normal) - normals[i]) * influence;
            }
        }

        mesh.AddBlendShapeFrame("Close Dagger Grip", 100f, positionDeltas, normalDeltas, null);
    }
}
