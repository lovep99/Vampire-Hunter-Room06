// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

sealed class ThroneRoomPactFire : MonoBehaviour
{
    static readonly int Surface = Shader.PropertyToID("_Surface");
    static readonly int Energy = Shader.PropertyToID("_Energy");
    static readonly int PactTime = Shader.PropertyToID("_PactTime");
    static readonly int IgnitionHeight = Shader.PropertyToID("_IgnitionHeight");
    static readonly int ActorFloor = Shader.PropertyToID("_ActorFloor");

    const int EmberCount = 26;
    const float BurnEnd = 2.45f;
    readonly List<SkinnedMeshRenderer> skinOverlays = new List<SkinnedMeshRenderer>();
    readonly List<Flame> flames = new List<Flame>();
    Mesh plumeMesh;
    MeshRenderer plumeRenderer;
    Material plumeMaterial, skinMaterial;
    Vector3[] vertices;
    Vector2[] flameData;
    Light firelight;
    bool visible;

    struct Flame
    {
        public Transform joint;
        public Vector3 offset;
        public float width, height;
    }

    public void Bind(Animator rig)
    {
        Shader shader = Resources.Load<Shader>("Combat/PactFire");
        if (shader == null) return;

        skinMaterial = new Material(shader) { name = "Pact fire on clothing" };
        skinMaterial.SetFloat(Surface, 1f);
        foreach (var skin in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            if (skin.sharedMesh == null || !skin.enabled) continue;
            var overlay = new GameObject("Pact fire skin").AddComponent<SkinnedMeshRenderer>();
            overlay.gameObject.layer = skin.gameObject.layer;
            overlay.transform.SetParent(skin.transform, false);
            overlay.sharedMesh = skin.sharedMesh;
            overlay.rootBone = skin.rootBone;
            overlay.bones = skin.bones;
            overlay.localBounds = skin.localBounds;
            overlay.quality = skin.quality;
            overlay.shadowCastingMode = ShadowCastingMode.Off;
            overlay.receiveShadows = false;
            overlay.skinnedMotionVectors = false;
            var materials = new Material[skin.sharedMesh.subMeshCount];
            for (int i = 0; i < materials.Length; i++) materials[i] = skinMaterial;
            overlay.sharedMaterials = materials;
            overlay.enabled = false;
            skinOverlays.Add(overlay);
        }

        AddLimbFlames(rig, -1, HumanBodyBones.LeftFoot, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftUpperArm);
        AddLimbFlames(rig, 1, HumanBodyBones.RightFoot, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightLowerArm, HumanBodyBones.RightUpperArm);
        AddFlame(rig, HumanBodyBones.Hips, new Vector3(0.04f, -0.20f, 0.21f), 0.54f, 0.66f);
        AddFlame(rig, HumanBodyBones.Hips, new Vector3(-0.04f, -0.13f, -0.24f), 0.50f, 0.77f);
        AddFlame(rig, HumanBodyBones.Chest, new Vector3(0.10f, -0.14f, 0.23f), 0.42f, 0.61f);
        AddFlame(rig, HumanBodyBones.Head, new Vector3(-0.17f, -0.13f, -0.13f), 0.34f, 0.63f);
        AddFlame(rig, HumanBodyBones.Head, new Vector3(0.17f, -0.16f, -0.14f), 0.32f, 0.56f);
        CreatePlumeMesh(shader);

        firelight = new GameObject("Pact firelight").AddComponent<Light>();
        firelight.transform.SetParent(transform, false);
        firelight.transform.localPosition = new Vector3(0.17f, 1.02f, 0.68f);
        firelight.type = LightType.Point;
        firelight.color = new Color(1f, 0.14f, 0.29f);
        firelight.range = 3.5f;
        firelight.enabled = false;
    }

    void AddLimbFlames(Animator rig, int side, HumanBodyBones foot, HumanBodyBones shin, HumanBodyBones forearm, HumanBodyBones shoulder)
    {
        AddFlame(rig, foot, new Vector3(side * 0.10f, -0.02f, 0.025f), 0.38f, 0.62f);
        AddFlame(rig, shin, new Vector3(side * 0.135f, -0.18f, -0.09f), 0.38f, 0.71f);
        AddFlame(rig, forearm, new Vector3(side * 0.075f, -0.13f, 0.055f), 0.32f, 0.60f);
        AddFlame(rig, shoulder, new Vector3(side * 0.145f, -0.13f, -0.07f), 0.40f, 0.65f);
    }

    void AddFlame(Animator rig, HumanBodyBones bone, Vector3 offset, float width, float height)
    {
        Transform joint = rig.GetBoneTransform(bone);
        if (joint != null) flames.Add(new Flame { joint = joint, offset = offset, width = width, height = height });
    }

    void CreatePlumeMesh(Shader shader)
    {
        int quads = flames.Count + EmberCount;
        vertices = new Vector3[quads * 4];
        flameData = new Vector2[vertices.Length];
        var uv = new Vector2[vertices.Length];
        var triangles = new int[quads * 6];
        for (int quad = 0; quad < quads; quad++)
        {
            int vertex = quad * 4;
            uv[vertex] = Vector2.zero;
            uv[vertex + 1] = Vector2.right;
            uv[vertex + 2] = Vector2.up;
            uv[vertex + 3] = Vector2.one;
            int triangle = quad * 6;
            triangles[triangle] = vertex;
            triangles[triangle + 1] = vertex + 2;
            triangles[triangle + 2] = vertex + 1;
            triangles[triangle + 3] = vertex + 1;
            triangles[triangle + 4] = vertex + 2;
            triangles[triangle + 5] = vertex + 3;
        }
        plumeMesh = new Mesh { name = "Pact flames and embers", vertices = vertices, uv = uv, triangles = triangles };
        plumeMesh.MarkDynamic();
        plumeMesh.bounds = new Bounds(Vector3.up, new Vector3(5f, 5f, 5f));
        plumeMaterial = new Material(shader) { name = "Pact flame plumes", renderQueue = 3025 };
        gameObject.AddComponent<MeshFilter>().sharedMesh = plumeMesh;
        plumeRenderer = gameObject.AddComponent<MeshRenderer>();
        plumeRenderer.sharedMaterial = plumeMaterial;
        plumeRenderer.shadowCastingMode = ShadowCastingMode.Off;
        plumeRenderer.receiveShadows = false;
        plumeRenderer.enabled = false;
    }

    public void Show(float age, Camera view)
    {
        if (plumeRenderer == null || age <= 0.05f || age >= BurnEnd)
        {
            SetVisible(false);
            return;
        }

        SetVisible(true);
        float intensity = Ramp(age, 0.06f, 0.88f) * (1f - Ramp(age, 1.42f, BurnEnd));
        float contraction = Ramp(age, 1.52f, BurnEnd);
        float rise = 2.56f * Ramp(age, 0.14f, 1.01f) - 0.15f;
        skinMaterial.SetFloat(Energy, intensity);
        skinMaterial.SetFloat(PactTime, age);
        skinMaterial.SetFloat(IgnitionHeight, rise);
        skinMaterial.SetFloat(ActorFloor, transform.position.y);
        plumeMaterial.SetFloat(PactTime, age);
        Vector3 right = view != null ? transform.InverseTransformDirection(view.transform.right) : Vector3.right;
        right.y = 0f;
        right.Normalize();

        for (int i = 0; i < flames.Count; i++)
        {
            Flame flame = flames[i];
            Vector3 basePoint = transform.InverseTransformPoint(flame.joint.position) + flame.offset;
            float seed = Seed(i);
            float flicker = 0.88f + 0.12f * Mathf.Sin(age * 17f + i * 1.87f);
            float flameStrength = intensity * Ramp(rise - basePoint.y, -0.23f, 0.22f) * flicker;
            Vector3 tip = basePoint + Vector3.up * flame.height * (1f - 0.47f * contraction)
                + right * (Mathf.Sin(age * 8.5f + i * 2.8f) * 0.13f);
            WriteQuad(i, basePoint, tip, right, flame.width * (1f - 0.35f * contraction), flameStrength, seed);
        }

        for (int i = 0; i < EmberCount; i++)
        {
            float seed = Seed(i + flames.Count);
            float drift = Mathf.Repeat(age * (0.79f + seed * 0.5f) + seed, 1f);
            float angle = i * 2.4f + drift * 0.94f;
            float radius = 0.16f + 0.58f * drift;
            var point = new Vector3(Mathf.Cos(angle) * radius, 0.08f + drift * 2.33f, Mathf.Sin(angle) * radius);
            float strength = intensity * Mathf.Sin(drift * Mathf.PI) * Ramp(rise - point.y, -0.26f, 0.08f);
            WriteQuad(flames.Count + i, point, point + Vector3.up * (0.035f + seed * 0.053f),
                right, 0.022f + seed * 0.019f, strength, 1f + seed);
        }

        plumeMesh.vertices = vertices;
        plumeMesh.uv2 = flameData;
        firelight.intensity = 1.9f * intensity * (0.88f + 0.12f * Mathf.Sin(age * 14f));
    }

    void WriteQuad(int quad, Vector3 foot, Vector3 tip, Vector3 right, float width, float strength, float seed)
    {
        int vertex = quad * 4;
        Vector3 half = right * (width * 0.5f);
        vertices[vertex] = foot - half;
        vertices[vertex + 1] = foot + half;
        vertices[vertex + 2] = tip - half;
        vertices[vertex + 3] = tip + half;
        var data = new Vector2(strength, seed);
        flameData[vertex] = flameData[vertex + 1] = flameData[vertex + 2] = flameData[vertex + 3] = data;
    }

    void SetVisible(bool show)
    {
        if (visible == show) return;
        visible = show;
        if (plumeRenderer != null) plumeRenderer.enabled = show;
        if (firelight != null) firelight.enabled = show;
        foreach (var overlay in skinOverlays)
            if (overlay != null) overlay.enabled = show;
    }

    static float Ramp(float value, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));
    static float Seed(int index) => Mathf.Repeat((index + 1) * 0.618034f, 1f);

    void OnDisable() => SetVisible(false);

    void OnDestroy()
    {
        foreach (var overlay in skinOverlays)
            if (overlay != null) Destroy(overlay.gameObject);
        if (plumeMesh != null) Destroy(plumeMesh);
        if (plumeMaterial != null) Destroy(plumeMaterial);
        if (skinMaterial != null) Destroy(skinMaterial);
    }
}

}
