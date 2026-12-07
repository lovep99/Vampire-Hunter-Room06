// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class ThroneRoomDodgeEcho : MonoBehaviour
{
    readonly List<Mesh> snapshots = new List<Mesh>();
    Material material;
    float age;

    public static void Capture(SkinnedMeshRenderer[] skins, Shader shader)
    {
        if (shader == null || skins.Length == 0) return;
        var echo = new GameObject("Fading dodge silhouette").AddComponent<ThroneRoomDodgeEcho>();
        echo.material = new Material(shader);
        foreach (var skin in skins)
        {
            if (!skin.enabled || !skin.gameObject.activeInHierarchy || skin.sharedMesh == null) continue;
            var mesh = new Mesh();
            skin.BakeMesh(mesh);
            echo.snapshots.Add(mesh);
            var part = new GameObject(skin.name);
            part.transform.SetParent(echo.transform, false);
            part.transform.SetPositionAndRotation(skin.transform.position, skin.transform.rotation);
            part.transform.localScale = skin.transform.lossyScale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = part.AddComponent<MeshRenderer>();
            var slots = new Material[mesh.subMeshCount];
            for (int i = 0; i < slots.Length; i++) slots[i] = echo.material;
            renderer.sharedMaterials = slots;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }

    void Update()
    {
        age += Time.deltaTime;
        float fade = Mathf.Clamp01(1f - age / 0.23f);
        material.SetFloat("_Fade", fade * fade);
        if (fade <= 0f) Destroy(gameObject);
    }

    void OnDestroy()
    {
        foreach (var mesh in snapshots) Destroy(mesh);
        Destroy(material);
    }
}

}
