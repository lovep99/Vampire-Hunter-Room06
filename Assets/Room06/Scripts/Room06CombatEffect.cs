using UnityEngine;
using UnityEngine.Rendering;

// Short-lived ground marks use the same world scale as their damage or warning radius.
public sealed class Room06CombatEffect : MonoBehaviour
{
    static Material ink;
    LineRenderer line;
    Color tint;
    float started, duration, radius;

    public static void Burst(Vector3 point, float radius, Color tint)
    {
        Ring(point, radius, tint, .55f);
        Ring(point + Vector3.up * .2f, radius * .72f, tint, .4f);
        if (!ink) return;
        var root = new GameObject("Ritual sparks");
        root.transform.position = point + Vector3.up * .15f;
        root.transform.rotation = Quaternion.Euler(-90, 0, 0);
        var particles = root.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = particles.main;
        main.duration = .6f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .65f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3f);
        main.startSize = new ParticleSystem.MinMaxCurve(.025f, .065f);
        main.startColor = tint;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.gravityModifier = .45f;
        main.maxParticles = 90;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.radius = radius * .75f;
        shape.angle = 12;
        var emission = particles.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0, 70) });
        var fading = particles.colorOverLifetime;
        fading.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(tint, .2f) },
            new[] { new GradientAlphaKey(.9f, 0), new GradientAlphaKey(0, 1) });
        fading.color = gradient;
        var renderer = particles.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = ink;
        renderer.renderMode = ParticleSystemRenderMode.Stretch;
        renderer.lengthScale = 2.4f;
        renderer.velocityScale = .07f;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        particles.Play();
        Destroy(root, 1.5f);
    }

    public static void Ring(Vector3 point, float radius, Color tint, float duration = .45f)
    {
        var mark = new GameObject("Ritual trace").AddComponent<Room06CombatEffect>();
        mark.transform.position = point + Vector3.up * .08f;
        mark.line = mark.gameObject.AddComponent<LineRenderer>();
        if (!ink)
        {
            var shader = Shader.Find("Sprites/Default");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (!shader) { Destroy(mark.gameObject); return; }
            ink = new Material(shader) { hideFlags = HideFlags.HideAndDontSave };
        }
        mark.line.sharedMaterial = ink;
        mark.line.useWorldSpace = false;
        mark.line.loop = true;
        mark.line.positionCount = 48;
        mark.line.shadowCastingMode = ShadowCastingMode.Off;
        mark.line.receiveShadows = false;
        for (int i = 0; i < 48; ++i)
        {
            float angle = i * Mathf.PI * 2f / 48;
            mark.line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
        }
        mark.started = Time.time;
        mark.duration = duration;
        mark.radius = radius;
        mark.tint = tint;
        mark.Draw(0);
    }

    void Draw(float age)
    {
        float scale = Mathf.Lerp(.7f, 1f, age) * radius;
        transform.localScale = new Vector3(scale, 1, scale);
        line.startWidth = line.endWidth = Mathf.Lerp(.085f, .025f, age);
        var color = tint;
        color.a = Mathf.Clamp01((1 - age) * 1.7f);
        line.startColor = line.endColor = color;
    }

    void Update()
    {
        float age = (Time.time - started) / duration;
        if (age >= 1) Destroy(gameObject);
        else Draw(age);
    }
}
