// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

// Connect the base and tip of the animated blade across consecutive frames.
public sealed class ThroneRoomBladeRibbon : MonoBehaviour
{
    const int Capacity = 48;
    readonly Vector3[] basePositions = new Vector3[Capacity];
    readonly Vector3[] tipPositions = new Vector3[Capacity];
    readonly float[] recordedAt = new float[Capacity];
    readonly Vector3[] vertices = new Vector3[Capacity * 2];
    readonly Vector2[] uv = new Vector2[Capacity * 2];
    readonly Color32[] colors = new Color32[Capacity * 2];
    readonly int[] indices = new int[(Capacity - 1) * 6];
    Mesh mesh;
    MeshRenderer surface;
    Material material;
    int first, count;

    public static ThroneRoomBladeRibbon Create(Transform actor)
    {
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return null;
        var effect = new GameObject("Blade Motion Ribbon");
        effect.transform.SetParent(actor, false);
        var ribbon = effect.AddComponent<ThroneRoomBladeRibbon>();
        ribbon.Initialize(shader);
        return ribbon;
    }

    void Initialize(Shader shader)
    {
        mesh = new Mesh { name = "Blade motion surface" };
        mesh.MarkDynamic();
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        surface = gameObject.AddComponent<MeshRenderer>();
        surface.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        surface.receiveShadows = false;
        surface.enabled = false;
        material = new Material(shader);
        surface.sharedMaterial = material;
        for (int i = 0; i < Capacity - 1; i++)
        {
            int index = i * 6;
            int vertex = i * 2;
            indices[index] = vertex;
            indices[index + 1] = vertex + 1;
            indices[index + 2] = vertex + 2;
            indices[index + 3] = vertex + 1;
            indices[index + 4] = vertex + 3;
            indices[index + 5] = vertex + 2;
        }
        mesh.vertices = vertices;
    }

    public void Sample(Transform blade, bool cutting, bool heavy, bool blood, bool mentor, bool risingCut, bool counter)
    {
        bool hero = !mentor && !blood;
        Color tint = blood ? (mentor ? new Color(1f, 0.10f, 0.22f, 1.18f) : new Color(1f, 0.30f, 0.17f, 1.37f))
            : hero ? HeroTint(risingCut) : new Color(1f, 0.57f, 0.26f, heavy ? 1.28f : 1.18f);
        float lifetime = heavy || blood ? 0.27f : hero ? (risingCut ? 0.24f : 0.19f) : 0.17f;
        if (counter)
        {
            tint.a *= 1.48f;
            lifetime += 0.08f;
        }
        float now = Time.time;
        while (count > 0 && now - recordedAt[first] >= lifetime) DropOldest();
        if (cutting)
        {
            if (count == Capacity) DropOldest();
            int next = (first + count) % Capacity;
            basePositions[next] = blade.position + blade.up * (heavy || blood || hero ? 0.13f : 0.26f);
            tipPositions[next] = blade.position + blade.up * (heavy || blood ? 0.79f : hero ? (counter ? 0.87f : 0.71f) : 0.64f);
            recordedAt[next] = now;
            count++;
        }
        surface.enabled = count >= 2;
        if (!surface.enabled) return;

        material.SetColor("_Tint", tint);
        material.SetFloat("_BladeLayer", blood ? 3f : hero ? (risingCut ? 2f : 1f) : 0f);
        material.SetFloat("_ChargedEdge", counter ? 1f : 0f);
        for (int i = 0; i < count; i++)
        {
            int sample = (first + i) % Capacity;
            float remaining = Mathf.Clamp01(1f - (now - recordedAt[sample]) / lifetime);
            int vertex = i * 2;
            Vector3 tip = tipPositions[sample];
            Vector3 tail = Vector3.Lerp(tip, basePositions[sample], Mathf.Lerp(0f, 1f, remaining));
            vertices[vertex] = transform.InverseTransformPoint(tail);
            vertices[vertex + 1] = transform.InverseTransformPoint(tip);
            uv[vertex] = new Vector2(remaining, 0f);
            uv[vertex + 1] = new Vector2(remaining, 1f);
            colors[vertex] = colors[vertex + 1] = new Color32(255, 255, 255, (byte)(255f * Mathf.Pow(remaining, 1.55f)));
        }
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.colors32 = colors;
        mesh.SetIndices(indices, 0, (count - 1) * 6, MeshTopology.Triangles, 0, false);
        mesh.bounds = new Bounds(new Vector3(0f, 1f, 0f), Vector3.one * 7f);
    }

    static Color HeroTint(bool risingCut)
    {
        return risingCut ? new Color(0.58f, 0.57f, 1f, 1.27f) : new Color(0.44f, 0.84f, 1f, 1.3f);
    }

    void DropOldest()
    {
        first = (first + 1) % Capacity;
        count--;
    }

    public void Clear()
    {
        first = count = 0;
        if (surface != null) surface.enabled = false;
    }

    void OnDisable() => Clear();

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
    }
}

}
