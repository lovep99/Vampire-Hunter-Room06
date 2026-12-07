// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public sealed class ThroneRoomDuelBurst : MonoBehaviour
{
    Material material;
    Mesh mesh;
    Transform view;
    Color tint;
    float duration, startSize, endSize, age;
    bool flash;
    bool sweep, parryRing, counterFlash;
    Light bounceLight;
    float bounceStrength;
    float depthScale = 1f;

    public static void ContactFlash(Vector3 position, Color tint, float strength)
    {
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return;
        var effect = new GameObject("Weapon Impact Flash");
        effect.transform.position = position;
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.flash = true;
        burst.view = Camera.main != null ? Camera.main.transform : null;
        if (burst.view != null)
            effect.transform.position = Vector3.MoveTowards(position, burst.view.position, 0.25f);
        float framing = FramingScale(position);
        burst.Initialize(shader, tint, 0.16f, 0.52f * strength * framing, 1.65f * strength * framing, CreateFlashMesh());
    }

    public static void ParryRing(Vector3 contact, Vector3 incoming)
    {
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return;
        var effect = new GameObject("Hunter Perfect Deflect Ring");
        Vector3 normal = incoming.sqrMagnitude > 0.01f ? incoming.normalized : Vector3.forward;
        if (Camera.main != null)
        {
            Vector3 towardView = (Camera.main.transform.position - contact).normalized;
            if (Vector3.Dot(normal, towardView) < 0f) normal = -normal;
            normal = Vector3.Slerp(normal, towardView, 0.55f);
        }
        effect.transform.SetPositionAndRotation(contact + normal * 0.06f,
            Quaternion.LookRotation((normal + Vector3.up * 0.36f).normalized));
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.parryRing = true;
        burst.Initialize(shader, new Color(0.50f, 0.84f, 1f, 1.48f), 0.28f, 0.41f, 1.86f, CreateFlashMesh());
        GroundWave(new Vector3(contact.x, 0f, contact.z), new Color(0.35f, 0.69f, 1f, 0.49f), 1.32f, 0.31f);
    }

    public static void CounterImpact(Vector3 contact, Vector3 incoming, Vector3 bladeEdge, bool risingCut)
    {
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return;
        var effect = new GameObject("Hunter Counter Impact");
        Vector3 normal = Camera.main != null ? (Camera.main.transform.position - contact).normalized : -incoming.normalized;
        if (normal.sqrMagnitude < 0.01f) normal = Vector3.back;
        Vector3 up = Vector3.ProjectOnPlane(bladeEdge, normal);
        if (up.sqrMagnitude < 0.01f) up = Vector3.up;
        effect.transform.SetPositionAndRotation(contact + normal * 0.12f, Quaternion.LookRotation(normal, up));
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.counterFlash = true;
        Color tone = risingCut ? new Color(0.61f, 0.38f, 1f, 1.72f) : new Color(0.27f, 0.78f, 1f, 1.80f);
        burst.Initialize(shader, tone, 0.27f, 0.88f, risingCut ? 2.48f : 2.72f, CreateFlashMesh());
        burst.bounceLight = effect.AddComponent<Light>();
        burst.bounceLight.color = tone;
        burst.bounceLight.type = LightType.Point;
        burst.bounceLight.range = 2.3f;
        burst.bounceLight.intensity = burst.bounceStrength = 1.45f;
    }

    public static void BloodDash(Vector3 start, Vector3 finish)
    {
        Vector3 movement = Vector3.ProjectOnPlane(finish - start, Vector3.up);
        if (movement.sqrMagnitude < 0.09f) return;
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return;
        var effect = new GameObject("Hunter Blood Mist Wake");
        effect.transform.SetPositionAndRotation(start + Vector3.up * 0.21f, Quaternion.LookRotation(movement));
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.sweep = true;
        burst.depthScale = movement.magnitude / 1.65f;
        burst.Initialize(shader, new Color(1f, 0.075f, 0.23f, 1.46f), 0.34f, 0.64f, 1.08f, CreateWindMesh());
    }

    public static void GroundWave(Vector3 position, Color tint, float radius, float duration)
    {
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return;
        var effect = new GameObject("Expanding Ground Shockwave");
        effect.transform.position = new Vector3(position.x, position.y + 0.075f, position.z);
        effect.AddComponent<ThroneRoomDuelBurst>().Initialize(shader, tint, duration, 0.55f, radius, CreateWaveMesh());
    }

    public static void AwakeningPlumes(Vector3 position)
    {
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return;
        var effect = new GameObject("Blood Source Rising Plumes");
        effect.transform.position = position + Vector3.up * 0.08f;
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.sweep = true;
        burst.Initialize(shader, new Color(1f, 0.085f, 0.21f, 1.2f), 0.89f, 0.78f, 1.08f, CreatePlumeMesh());
    }

    public static void LandingDust(Vector3 position, float strength)
    {
        var shader = Resources.Load<Shader>("Combat/LandingDust");
        if (shader == null) return;
        var effect = new GameObject("Landing Dust");
        effect.transform.position = position + Vector3.up * 0.08f;
        var system = effect.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.30f, 0.52f);
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, 6.28f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var size = system.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 0.38f, 1f, 1f));
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.material = new Material(shader);
        var renderer = system.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = burst.material;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        burst.enabled = false; // Particles advance themselves.
        system.Play();
        for (int i = 0; i < 14; i++)
        {
            float angle = i * Mathf.PI * 2f / 14f + Random.Range(-0.15f, 0.15f);
            Vector3 radial = new Vector3(Mathf.Sin(angle), 0f, Mathf.Cos(angle));
            system.Emit(new ParticleSystem.EmitParams
            {
                position = effect.transform.position + radial * Random.Range(0.12f, 0.42f),
                velocity = radial * Random.Range(0.8f, 2.5f) + Vector3.up * Random.Range(0.05f, 0.21f),
                startSize = Random.Range(0.33f, 0.72f) * Mathf.Lerp(0.75f, 1f, strength),
                startColor = new Color(0.51f, 0.38f, 0.29f, 0.48f * strength)
            }, 1);
        }
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0.6f, 0f), new GradientAlphaKey(0.8f, 0.16f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        Destroy(effect, 0.58f);
    }

    public static void SweepingCut(Transform actor, float side, bool overhead, bool blood)
    {
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (shader == null) return;
        var effect = new GameObject("Blade Sweep");
        effect.transform.SetPositionAndRotation(actor.position + Vector3.up * 1.25f, actor.rotation);
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.sweep = true;
        bool lightCut = !overhead && !blood;
        Color color = blood ? new Color(1f, 0.09f, 0.20f, 2.0f)
            : overhead ? new Color(1f, 0.59f, 0.18f, 1.8f) : new Color(0.22f, 0.73f, 1f, 1.45f);
        float framing = FramingScale(effect.transform.position);
        burst.Initialize(shader, color, lightCut ? 0.32f : 0.44f, (lightCut ? 0.74f : 0.93f) * framing,
            (lightCut ? 0.96f : 1.12f) * framing, CreateSweepMesh(side, overhead));
    }

    static float FramingScale(Vector3 point)
    {
        Camera camera = Camera.main;
        if (camera == null || camera.orthographic) return 1f;
        float depth = Vector3.Dot(point - camera.transform.position, camera.transform.forward);
        float halfHeight = depth * Mathf.Tan(camera.fieldOfView * Mathf.Deg2Rad * 0.5f);
        return Mathf.Lerp(1f, 1.22f, Mathf.InverseLerp(2.2f, 5.4f, halfHeight));
    }

    public static void DodgeWake(Vector3 origin, Vector3 movement, float intensity = 1f)
    {
        Vector3 direction = Vector3.ProjectOnPlane(movement, Vector3.up);
        var shader = Resources.Load<Shader>("Combat/DuelMotion");
        if (direction.sqrMagnitude < 0.001f || shader == null) return;
        var effect = new GameObject("Low crossing wind trails");
        effect.transform.SetPositionAndRotation(origin + Vector3.up * 0.12f, Quaternion.LookRotation(direction));
        var burst = effect.AddComponent<ThroneRoomDuelBurst>();
        burst.sweep = true;
        burst.Initialize(shader, new Color(0.34f, 0.78f, 1f, 1.40f * intensity), 0.28f, 0.72f, 1.02f, CreateWindMesh());
    }

    static Mesh CreateWindMesh()
    {
        const int segments = 32, strands = 3;
        var vertices = new Vector3[strands * (segments + 1) * 2];
        var uv = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var indices = new int[strands * segments * 6];
        for (int strand = 0; strand < strands; strand++)
        {
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float taper = Mathf.Sin(Mathf.PI * u);
                float phase = u * 4.4f + strand * 2.1f;
                Vector3 center = new Vector3(0.36f * Mathf.Cos(phase),
                    0.06f + taper * (0.11f + 0.07f * Mathf.Sin(phase)), u * 1.65f - 0.25f);
                Vector3 width = new Vector3(0.03f, 0.08f, 0f) * taper;
                int v = (strand * (segments + 1) + i) * 2;
                vertices[v] = center - width;
                vertices[v + 1] = center + width;
                uv[v] = new Vector2(u,0);
                uv[v + 1] = new Vector2(u,1);
                colors[v] = colors[v + 1] = new Color(1,1,1,taper);
                if (i == segments) continue;
                int k = (strand * segments + i) * 6;
                indices[k] = v; indices[k+1] = v+1; indices[k+2] = v+2;
                indices[k+3] = v+1; indices[k+4] = v+3; indices[k+5] = v+2;
            }
        }
        return new Mesh { name = "Ankle wind", vertices = vertices, uv = uv, colors = colors, triangles = indices };
    }

    void Initialize(Shader shader, Color color, float life, float from, float to, Mesh shape)
    {
        tint = color;
        duration = life;
        startSize = from;
        endSize = to;
        mesh = shape;
        gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        material = new Material(shader);
        material.SetFloat("_Shape", counterFlash ? 5f : parryRing ? 4f : sweep ? 3f : flash ? 2f : 1f);
        var renderer = gameObject.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = material;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        Draw(0f);
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        if (age >= duration)
        {
            Destroy(gameObject);
            return;
        }
        Draw(age / duration);
    }

    void Draw(float progress)
    {
        float expansion = 1f - (1f - progress) * (1f - progress);
        if (bounceLight != null) bounceLight.intensity = bounceStrength * Mathf.Max(0f, 1f - progress * 2.6f);
        float size = Mathf.Lerp(startSize, endSize, expansion);
        transform.localScale = new Vector3(size, size, size * depthScale);
        if (flash && view != null)
            transform.rotation = view.rotation * Quaternion.Euler(0f, 0f, 24f + progress * 32f);
        if (!sweep) material.SetFloat("_Reveal", progress);
        Color color = tint;
        if (sweep)
        {
            material.SetFloat("_Reveal", Mathf.Lerp(0.12f, 1.12f, Mathf.Clamp01(progress * 3.3f)));
            color.a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.21f, 1f, progress));
        }
        else if (flash || counterFlash || parryRing)
            color.a *= 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1f, progress));
        else
            color.a *= (1f - progress) * (1f - progress);
        material.SetColor("_Tint", color);
    }

    static Mesh CreateFlashMesh()
    {
        var mesh = new Mesh { name = "Contact flare" };
        mesh.vertices = new[] {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
        };
        mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
        mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white };
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        return mesh;
    }

    static Mesh CreatePlumeMesh()
    {
        const int plumes = 8, segments = 18;
        var vertices = new Vector3[plumes * (segments + 1) * 2];
        var uv = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var indices = new int[plumes * segments * 6];
        for (int plume = 0; plume < plumes; plume++)
        {
            float angle = plume * 2.39996f;
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 tangent = Vector3.Cross(Vector3.up, radial);
            float height = 1.65f + 1.53f * Mathf.Pow(Mathf.Sin((plume + 1) * 0.84f), 2f);
            for (int i = 0; i <= segments; i++)
            {
                float u = i / (float)segments;
                float taper = Mathf.Sin(u * Mathf.PI);
                Vector3 axis = radial * (0.68f + u * 0.54f) + Vector3.up * (height * u)
                    + tangent * (0.28f * Mathf.Sin(u * 4.2f + angle) + u * 0.43f);
                Vector3 width = tangent * (0.102f * taper) + radial * (0.049f * taper);
                int vertex = (plume * (segments + 1) + i) * 2;
                vertices[vertex] = axis - width;
                vertices[vertex + 1] = axis + width;
                uv[vertex] = new Vector2(u, 0f);
                uv[vertex + 1] = new Vector2(u, 1f);
                colors[vertex] = colors[vertex + 1] = new Color(1f, 1f, 1f, taper);
                if (i == segments) continue;
                int index = (plume * segments + i) * 6;
                indices[index] = vertex;
                indices[index + 1] = vertex + 2;
                indices[index + 2] = vertex + 1;
                indices[index + 3] = vertex + 1;
                indices[index + 4] = vertex + 2;
                indices[index + 5] = vertex + 3;
            }
        }
        return new Mesh { name = "Rising blood plumes", vertices = vertices, uv = uv, colors = colors, triangles = indices };
    }

    static Mesh CreateWaveMesh()
    {
        const int segments = 64;
        var vertices = new Vector3[(segments + 1) * 2];
        var uv = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var triangles = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float angle = u * Mathf.PI * 2f;
            Vector3 radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            int vertex = 2 * i;
            vertices[vertex] = radial * 0.64f;
            vertices[vertex + 1] = radial;
            uv[vertex] = new Vector2(u, 0f);
            uv[vertex + 1] = new Vector2(u, 1f);
            colors[vertex] = colors[vertex + 1] = Color.white;
            if (i == segments) continue;
            int index = i * 6;
            triangles[index] = vertex;
            triangles[index + 1] = vertex + 1;
            triangles[index + 2] = vertex + 2;
            triangles[index + 3] = vertex + 1;
            triangles[index + 4] = vertex + 3;
            triangles[index + 5] = vertex + 2;
        }
        var mesh = new Mesh { name = "Ground wave" };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.triangles = triangles;
        return mesh;
    }

    static Mesh CreateSweepMesh(float side, bool overhead)
    {
        const int segments = 32;
        var vertices = new Vector3[(segments + 1) * 2];
        var uv = new Vector2[vertices.Length];
        var colors = new Color[vertices.Length];
        var triangles = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float u = i / (float)segments;
            float angle = Mathf.Lerp(-83f, 79f, u) * Mathf.Deg2Rad;
            float taper = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(u * Mathf.PI)), 0.7f);
            float radius = Mathf.Lerp(1.01f, 1.78f, taper);
            Vector3 direction = overhead
                ? new Vector3(0.36f * Mathf.Sin(angle) * side, -0.9f * Mathf.Sin(angle), Mathf.Cos(angle))
                : new Vector3(Mathf.Sin(angle) * side, -0.56f * Mathf.Sin(angle), Mathf.Cos(angle));
            int vertex = i * 2;
            vertices[vertex] = direction * (radius - taper * 0.65f);
            vertices[vertex + 1] = direction * radius;
            colors[vertex] = colors[vertex + 1] = new Color(1, 1, 1, taper);
            uv[vertex] = new Vector2(u, 0f);
            uv[vertex + 1] = new Vector2(u, 1f);
            if (i == segments) continue;
            int index = i * 6;
            triangles[index] = vertex;
            triangles[index + 1] = vertex + 1;
            triangles[index + 2] = vertex + 2;
            triangles[index + 3] = vertex + 1;
            triangles[index + 4] = vertex + 3;
            triangles[index + 5] = vertex + 2;
        }
        var mesh = new Mesh { name = "Heavy blade sweep" };
        mesh.vertices = vertices;
        mesh.uv = uv;
        mesh.colors = colors;
        mesh.triangles = triangles;
        return mesh;
    }

    void OnDestroy()
    {
        if (mesh != null) Destroy(mesh);
        if (material != null) Destroy(material);
    }
}

}
