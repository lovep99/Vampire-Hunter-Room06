// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

// Short, tapered metallic flecks, with no smoke or persistent geometry.
public class ThroneRoomCombatImpact : MonoBehaviour
{
    const int Count = 23;
    readonly LineRenderer[] sparks=new LineRenderer[Count];
    readonly Vector3[] velocities=new Vector3[Count];
    Material material;
    float age;
    bool landed, ground;
    Light contactLight;
    float lightStrength;

    public static void Spawn(Vector3 position,bool hit,float strength=0.55f)
    {
        SpawnContact(position, hit, strength, false, Vector3.zero);
    }

    public static void Deflect(Vector3 position, Vector3 blade)
    {
        SpawnContact(position, false, 0.93f, true, blade);
    }

    static void SpawnContact(Vector3 position, bool hit, float strength, bool deflect, Vector3 blade)
    {
        GameObject go = new GameObject(deflect ? "Deflection Contact" : hit ? "Weapon Contact" : "Steel Parry");
        go.transform.position=position;
        go.AddComponent<ThroneRoomCombatImpact>().Initialize(hit, strength, deflect: deflect, blade: blade);
        Color flash = hit ? new Color(1f, 0.56f, 0.23f, 0.82f) : new Color(0.66f, 0.84f, 1f, 0.95f);
        ThroneRoomDuelBurst.ContactFlash(position, flash, 0.48f + strength * 0.48f);
        if(Camera.main!=null)
        {
            ThroneRoomCamera camera=Camera.main.GetComponent<ThroneRoomCamera>();
            float zoom=hit?-Mathf.Lerp(1.8f,4.8f,Mathf.InverseLerp(0.55f,1.1f,strength)):-1.2f;
            if (camera != null)
            {
                if (deflect) camera.FrameDeflection(position);
                else camera.Pulse(position, hit ? strength : strength * 0.75f, zoom);
            }
        }
    }

    public static void Landing(Vector3 position, bool interrupted)
    {
        float strength = interrupted ? 0.45f : 0.92f;
        var impact = new GameObject("Leap Landing");
        impact.transform.position = position + Vector3.up * 0.065f;
        impact.AddComponent<ThroneRoomCombatImpact>().Initialize(true, strength, true);
        ThroneRoomDuelBurst.GroundWave(position, new Color(1f, 0.62f, 0.29f, strength),
            interrupted ? 1.34f : 2.15f, 0.45f);
        ThroneRoomDuelBurst.LandingDust(position, strength);
    }

    void Initialize(bool hit, float strength, bool landing = false, bool deflect = false, Vector3 blade = default)
    {
        landed = hit;
        ground = landing;
        ThroneRoomSound.Contact(transform.position, hit, landing, deflect, strength);
        material=new Material(Shader.Find("Sprites/Default"));
        contactLight = gameObject.AddComponent<Light>();
        contactLight.type = LightType.Point;
        contactLight.color = hit ? new Color(1f, 0.47f, 0.19f) : new Color(0.70f, 0.83f, 1f);
        contactLight.range = landing ? 2.85f : 1.95f;
        lightStrength = Mathf.Clamp(strength * 2.1f, 0.58f, 1.95f);
        contactLight.intensity = lightStrength;
        Transform camera = Camera.main != null ? Camera.main.transform : transform;
        Vector3 tangent = ((deflect && blade.sqrMagnitude > 0.01f ? blade.normalized : camera.right) + Vector3.up * 0.32f).normalized;
        for(int i=0;i<Count;i++)
        {
            GameObject go=new GameObject("Metal Fleck");
            go.transform.SetParent(transform,false);
            LineRenderer line=go.AddComponent<LineRenderer>();
            line.sharedMaterial=material;
            line.useWorldSpace=false;
            line.positionCount=2;
            line.startWidth = (hit ? 0.015f : 0.020f) * Random.Range(0.48f, 1.3f);
            line.endWidth=0f;
            line.numCapVertices=2;
            sparks[i]=line;
            Vector3 direction=Random.onUnitSphere;
            direction.y=Mathf.Abs(direction.y)*0.65f;
            if (landing)
            {
                float angle = i * Mathf.PI * 2f / Count + Random.Range(-0.12f, 0.12f);
                direction = new Vector3(Mathf.Cos(angle), Random.Range(0.10f, 0.38f), Mathf.Sin(angle));
                velocities[i] = direction * Random.Range(2f, 5.4f) * Mathf.Lerp(0.7f, 1f, strength);
                continue;
            }
            if (!hit)
            {
                Vector3 fan = tangent * (i % 2 == 0 ? 1f : -1f);
                direction = (fan + direction * (i % 4 == 0 ? 1.6f : 0.76f)).normalized;
            }
            velocities[i] = direction * Random.Range(2.1f, hit ? 4.6f : Mathf.Lerp(6.2f, 8.8f, strength));
        }
        Destroy(gameObject,0.3f);
    }

    void Update()
    {
        age+=Time.deltaTime;
        contactLight.intensity = lightStrength * Mathf.Clamp01(1f - age / 0.073f);
        float fade=Mathf.Clamp01(1f-age/0.28f);
        for(int i=0;i<Count;i++)
        {
            if(sparks[i]==null)continue;
            Vector3 head = velocities[i] * (age * (1f - 1.35f * age)) + Vector3.down * (4f * age * age);
            if (ground) head.y = Mathf.Max(0f, head.y);
            Vector3 tail = head - velocities[i] * Mathf.Min(age, 0.065f) * fade;
            if (ground) tail.y = Mathf.Max(0f, tail.y);
            sparks[i].SetPosition(0, tail);
            sparks[i].SetPosition(1,head);
            Color c=landed?new Color(1f,0.62f,0.26f,fade):Color.Lerp(new Color(1f,0.91f,0.66f,fade),new Color(1f,0.43f,0.12f,fade),1f-fade);
            sparks[i].startColor=c;
            sparks[i].endColor=new Color(c.r,c.g,c.b,0f);
        }
    }

    void OnDestroy(){if(material!=null)Destroy(material);}
}

}
