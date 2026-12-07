// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

public class ThroneRoomBloodRainEffect : MonoBehaviour
{
    const int StreakCount = 22;
    readonly LineRenderer[] streaks = new LineRenderer[StreakCount];
    readonly Vector3[] origins = new Vector3[StreakCount];
    Material material;
    float age;
    public static void Spawn(Vector3 center, float radius)
    {
        GameObject go=new GameObject("Blood Rain Falling Streaks");
        go.transform.position=new Vector3(center.x,0.07f,center.z);
        go.AddComponent<ThroneRoomBloodRainEffect>().Initialize(radius);
    }
    void Initialize(float impactRadius)
    {
        material=new Material(Shader.Find("Sprites/Default"));
        for(int i=0;i<streaks.Length;i++)
        {
            float angle=i*2.39996f;
            float radius=impactRadius * 0.94f * Mathf.Sqrt((i+0.5f)/streaks.Length);
            origins[i]=new Vector3(Mathf.Cos(angle)*radius,2.9f+(i%3)*0.25f,Mathf.Sin(angle)*radius);
            GameObject child=new GameObject("Falling Blood Thread");child.transform.SetParent(transform,false);
            LineRenderer line=child.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=false;
            line.positionCount=2;line.startWidth=0f;line.endWidth=0.029f + (i % 4) * 0.007f;line.numCapVertices=2;
            streaks[i]=line;
        }
        Destroy(gameObject,0.62f);
    }
    void Update()
    {
        age+=Time.deltaTime;
        for(int i=0;i<streaks.Length;i++)
        {
            if(streaks[i]==null)continue;
            Vector3 head=origins[i]+Vector3.down*(age*10.5f);
            streaks[i].enabled=head.y>0.02f;
            streaks[i].SetPosition(0,head+Vector3.up*0.42f);
            streaks[i].SetPosition(1,head);
            streaks[i].startColor=new Color(0.25f,0.012f,0.025f,0f);
            streaks[i].endColor=new Color(0.7f,0.06f,0.1f,0.8f);
        }
    }
    void OnDestroy(){if(material!=null)Destroy(material);}
}

}
