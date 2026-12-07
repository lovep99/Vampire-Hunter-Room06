// FANSHU finale branch @4393f58
namespace Room06Duel {
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public sealed class ThroneRoomBloodLockVisuals : MonoBehaviour
{
    const float FractureDuration = 1.25f;
    static readonly Color WardRed = new Color(0.92f, 0.10f, 0.23f, 0.58f);
    static readonly Color FractureFlash = new Color(1f, 0.49f, 0.28f, 0.82f);

    GameObject ward, fracture;
    Material wardMaterial, fractureMaterial;
    Mesh wardMesh, fractureMesh;
    Light flashLight;
    float fractureAge;

    public void ShowWard()
    {
        Clear();
        if (ward == null)
        {
            Shader shader = Resources.Load<Shader>("Combat/DuelMotion");
            if (shader == null) return;
            ward = CreateSurface("Elias Blood Ward", shader, out wardMaterial, out MeshFilter surface);
            ward.transform.SetParent(transform, false);
            wardMesh = BuildWard();
            surface.sharedMesh = wardMesh;
            wardMaterial.SetFloat("_Shape", 3f);
            wardMaterial.SetFloat("_Reveal", 1.06f);
        }
        wardMaterial.SetColor("_Tint", WardRed);
        ward.SetActive(true);
        enabled = true;
    }

    public void Shatter(Vector3 crossing, float halfWidth)
    {
        Shader shader = Resources.Load<Shader>("Combat/BloodLockFracture");
        if (shader == null)
        {
            Clear();
            return;
        }
        fracture = CreateSurface("Blood Lock Fracture", shader, out fractureMaterial, out MeshFilter surface);
        fracture.transform.position = crossing;
        fractureMesh = BuildFracture(crossing.x, halfWidth);
        surface.sharedMesh = fractureMesh;
        fractureAge = 0f;

        flashLight = fracture.AddComponent<Light>();
        flashLight.type = LightType.Point;
        flashLight.color = new Color(1f, 0.47f, 0.25f);
        flashLight.range = 2.2f;
        flashLight.intensity = 1.35f;

        ThroneRoomDuelBurst.ContactFlash(crossing + Vector3.up * 0.18f, FractureFlash, 0.5f);
        ThroneRoomDuelBurst.GroundWave(crossing - Vector3.up * crossing.y, FractureFlash, 1.95f, 0.37f);
        enabled = true;
    }

    void Update()
    {
        if (ward != null && ward.activeSelf)
            ward.transform.Rotate(0f, 86f * Time.deltaTime, 0f, Space.Self);

        if (fracture == null) return;
        fractureAge += Time.deltaTime;
        if (fractureAge >= FractureDuration)
        {
            Clear();
            return;
        }

        fractureMaterial.SetFloat("_Age", fractureAge);
        flashLight.intensity = 1.35f * Mathf.Exp(-fractureAge * 25f);
        if (ward == null || !ward.activeSelf) return;
        float collapse = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.025f, 0.34f, fractureAge));
        ward.transform.localScale = new Vector3(1f - 0.26f * collapse, 1f - 0.77f * collapse, 1f - 0.26f * collapse);
        wardMaterial.SetColor("_Tint", new Color(WardRed.r, WardRed.g, WardRed.b, WardRed.a * (1f - collapse)));
        if (collapse >= 1f) ward.SetActive(false);
    }

    public void Clear()
    {
        if (ward != null)
        {
            ward.SetActive(false);
            ward.transform.localScale = Vector3.one;
        }
        if (fracture != null)
        {
            fracture.SetActive(false);
            Destroy(fracture);
            Destroy(fractureMaterial);
            Destroy(fractureMesh);
            fracture = null;
        }
        enabled = false;
    }

    void OnDestroy()
    {
        if (fracture != null) Clear();
        if (wardMesh != null) Destroy(wardMesh);
        if (wardMaterial != null) Destroy(wardMaterial);
    }

    static GameObject CreateSurface(string label, Shader shader, out Material material, out MeshFilter surface)
    {
        var effect = new GameObject(label);
        surface = effect.AddComponent<MeshFilter>();
        material = new Material(shader);
        var renderer = effect.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        return effect;
    }

    static Mesh BuildWard()
    {
        var mesh = new RibbonMesh();
        for (int arc = 0; arc < 2; arc++)
        {
            var points = new Vector3[33];
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (float)(points.Length - 1);
                float angle = arc * Mathf.PI + 3.5f * t;
                float height = 0.61f + arc * 0.41f + 0.26f * Mathf.Sin(angle);
                float radius = 0.69f + arc * 0.07f;
                points[i] = new Vector3(Mathf.Cos(angle) * radius, height, Mathf.Sin(angle) * radius);
            }
            mesh.AddStrip(points, 0.12f, 0f, 1f, Vector3.up);
        }
        return mesh.Build("Blood ward arcs");
    }

    static Mesh BuildFracture(float crossingX, float halfWidth)
    {
        var random = new System.Random(613);
        var mesh = new RibbonMesh();
        for (int side = -1; side <= 1; side += 2)
        {
            float length = halfWidth - side * crossingX;
            if (length < 0.01f) continue;
            int segments = Mathf.Max(1, Mathf.CeilToInt(length * 4f));
            var spine = new Vector3[segments + 1];
            for (int i = 1; i <= segments; i++)
            {
                float offset = ((float)random.NextDouble() - 0.5f) * 0.34f;
                spine[i] = new Vector3(side * length * i / segments, 0f, offset);
            }
            mesh.AddStrip(spine, 0.27f, 0f, length, Vector3.zero);

            for (int i = 1; i < segments; i += 2)
            {
                float outward = i % 4 == 1 ? side : -side;
                float reach = Mathf.Lerp(0.33f, 1.13f, (float)random.NextDouble());
                Vector3 junction = spine[i];
                var fork = new[]
                {
                    junction,
                    junction + new Vector3(side * 0.12f, 0f, outward * reach * 0.36f),
                    junction + new Vector3(side * 0.29f, 0f, outward * reach * 0.57f),
                    junction + new Vector3(side * 0.22f, 0f, outward * reach)
                };
                mesh.AddStrip(fork, 0.15f, Mathf.Abs(junction.x), reach, Vector3.zero);
            }

            int shardCount = Mathf.Max(3, Mathf.CeilToInt(length * 2.8f));
            for (int i = 0; i < shardCount; i++)
            {
                float offset = length * (i + 0.45f) / shardCount;
                Vector3 origin = new Vector3(side * offset, 0.02f, ((float)random.NextDouble() - 0.5f) * 0.28f);
                float height = Mathf.Lerp(1.1f, 2.65f, (float)random.NextDouble());
                var velocity = new Vector3(side * Mathf.Lerp(0.45f, 1.9f, (float)random.NextDouble()),
                    height, ((float)random.NextDouble() - 0.5f) * 3.1f);
                mesh.AddFragment(origin, velocity, offset / 20f, Mathf.Lerp(0.07f, 0.17f, (float)random.NextDouble()));
            }
        }
        Mesh fracture = mesh.Build("Branched blood lock fissures");
        Bounds bounds = fracture.bounds;
        bounds.Expand(new Vector3(2.4f, 1.05f, 2.2f));
        fracture.bounds = bounds;
        return fracture;
    }

    sealed class RibbonMesh
    {
        readonly List<Vector3> vertices = new List<Vector3>();
        readonly List<Vector2> uvs = new List<Vector2>();
        readonly List<Vector4> motion = new List<Vector4>();
        readonly List<Color> colors = new List<Color>();
        readonly List<int> triangles = new List<int>();

        public void AddStrip(Vector3[] points, float width, float distance, float length, Vector3 fixedAcross)
        {
            int first = vertices.Count;
            for (int i = 0; i < points.Length; i++)
            {
                float t = i / (float)(points.Length - 1);
                Vector3 tangent = points[Mathf.Min(i + 1, points.Length - 1)] - points[Mathf.Max(i - 1, 0)];
                Vector3 across = fixedAcross == Vector3.zero ? Vector3.Cross(Vector3.up, tangent).normalized : fixedAcross;
                float taper = Mathf.Lerp(1f, 0.25f, t * t);
                vertices.Add(points[i] - across * width * 0.5f * taper);
                vertices.Add(points[i] + across * width * 0.5f * taper);
                uvs.Add(new Vector2(distance + length * t, 0f));
                uvs.Add(new Vector2(distance + length * t, 1f));
                motion.Add(new Vector4(0f, 0f, 0f, -1f));
                motion.Add(new Vector4(0f, 0f, 0f, -1f));
                Color color = new Color(1f, 1f, 1f, taper);
                colors.Add(color);
                colors.Add(color);
                if (i == points.Length - 1) continue;
                int v = first + i * 2;
                triangles.Add(v);
                triangles.Add(v + 1);
                triangles.Add(v + 2);
                triangles.Add(v + 1);
                triangles.Add(v + 3);
                triangles.Add(v + 2);
            }
        }

        public void AddFragment(Vector3 origin, Vector3 velocity, float delay, float size)
        {
            int vertex = vertices.Count;
            vertices.Add(origin - Vector3.right * size * 0.4f);
            vertices.Add(origin + new Vector3(size * 0.6f, size * 0.15f, size * 0.2f));
            vertices.Add(origin + new Vector3(-size * 0.12f, size * 0.74f, -size * 0.4f));
            var flight = new Vector4(velocity.x, velocity.y, velocity.z, delay);
            for (int i = 0; i < 3; i++)
            {
                motion.Add(flight);
                colors.Add(new Color(1f, 1f, 1f, i == 2 ? 0.25f : 0.88f));
                uvs.Add(Vector2.zero);
                triangles.Add(vertex + i);
            }
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetUVs(1, motion);
            mesh.SetColors(colors);
            mesh.SetTriangles(triangles, 0);
            return mesh;
        }
    }
}

}
