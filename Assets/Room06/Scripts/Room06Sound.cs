using System.Collections.Generic;
using UnityEngine;
using VampireCombatTest;

public sealed class Room06Sound : MonoBehaviour
{
    AudioSource ambience, ui;
    readonly AudioSource[] voices = new AudioSource[6];
    readonly Dictionary<string,AudioClip> combatClips = new Dictionary<string,AudioClip>();
    AudioClip bed, bell;
    Transform hunter;
    CombatFighter fighter;
    AudioClip[] footfalls;
    Vector3 last;
    float stride;
    int next, voice;

    public void Bind(Transform player, AudioClip[] clips)
    {
        hunter=player; fighter=player.GetComponent<CombatFighter>(); footfalls=clips; last=player.position;
        ambience=gameObject.AddComponent<AudioSource>(); ui=gameObject.AddComponent<AudioSource>();
        ambience.playOnAwake=ui.playOnAwake=false;
        ambience.spatialBlend=ui.spatialBlend=0;
        bed=ChapelOrgan(); bell=Bell();
        ambience.clip=bed; ambience.loop=true; ambience.volume=.18f; ambience.Play();
        string[] kinds={"swing","hit","guard","hurt","roll","blood","holy","death"};
        foreach(var kind in kinds) combatClips.Add(kind,CombatSound(kind));
        for(int i=0;i<voices.Length;i++)
        {
            var go=new GameObject("Chapel acoustic voice "+i);go.transform.SetParent(transform);
            var source=go.AddComponent<AudioSource>();source.playOnAwake=false;source.spatialBlend=.75f;
            source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=10;source.maxDistance=35;source.dopplerLevel=0;
            var echo=go.AddComponent<AudioEchoFilter>();echo.delay=95;echo.decayRatio=.20f;echo.dryMix=1;echo.wetMix=.11f;
            voices[i]=source;
        }
    }
    static AudioClip Clip(string name,float[] data,int rate)
    {
        var clip=AudioClip.Create(name,data.Length,1,rate,false);clip.SetData(data,0);return clip;
    }
    static AudioClip ChapelOrgan()
    {
        const int rate=22050,length=16;
        var samples=new float[rate*length];
        float[] notes={73.4375f,110f,146.875f,174.625f,220f};
        for(int i=0;i<samples.Length;i++)
        {
            float t=(float)i/rate,air=.8f+.17f*Mathf.Cos(t*Mathf.PI*.125f),mix=0;
            for(int n=0;n<notes.Length;n++)
            {
                float phase=t*2*Mathf.PI*notes[n];
                mix+=(Mathf.Sin(phase)+.13f*Mathf.Sin(phase*2))/(1+n*.55f);
            }
            samples[i]=mix*.095f*air;
        }
        return Clip("Ruined Chapel - organ pedal",samples,rate);
    }
    static AudioClip Bell()
    {
        const int rate=22050;var samples=new float[rate*2];
        for(int i=0;i<samples.Length;i++)
        {
            float t=(float)i/rate,phase=t*2*Mathf.PI*392f;
            float tone=Mathf.Sin(phase)+.47f*Mathf.Sin(phase*2.42f)*Mathf.Exp(-t*2.8f)+.2f*Mathf.Sin(phase*4.11f);
            samples[i]=tone*.30f*Mathf.Min(1,t*100)*Mathf.Exp(-t*3.5f);
        }
        return Clip("Vigil bell",samples,rate);
    }
    static AudioClip CombatSound(string kind)
    {
        const int rate=22050;
        bool metallic=kind=="hit"||kind=="guard",magic=kind=="blood"||kind=="holy";
        float length=magic?1.1f:kind=="death"?1.5f:.42f;
        var samples=new float[Mathf.CeilToInt(rate*length)];
        var random=new System.Random(761+kind.Length*13);float low=0,phase=0;
        for(int i=0;i<samples.Length;i++)
        {
            float t=(float)i/rate,p=t/length;
            float noise=(float)random.NextDouble()*2-1;low=Mathf.Lerp(low,noise,.15f);
            float envelope=Mathf.Min(1,t*95)*Mathf.Pow(1-p,3),mix;
            if(metallic)
            {
                float f=kind=="guard"?840:430;
                mix=(Mathf.Sin(t*f*6.283f)+.38f*Mathf.Sin(t*f*2.73f*6.283f))*.20f*Mathf.Exp(-t*9)+low*.8f*Mathf.Exp(-t*17);
            }
            else if(magic)
            {
                float f=kind=="holy"?390:95;phase+=(f*(1-p*.45f))*6.283f/rate;
                mix=.32f*Mathf.Sin(phase)+.15f*Mathf.Sin(phase*1.501f)+low*.65f;
            }
            else if(kind=="swing"||kind=="roll")
                mix=(noise-low)*.14f*Mathf.Sin(p*Mathf.PI)+low*.75f;
            else {phase+=(kind=="death"?70:120)*(1-p*.6f)*6.283f/rate;mix=.3f*Mathf.Sin(phase)+low*.6f;}
            samples[i]=Mathf.Clamp(mix*envelope,-.8f,.8f);
        }
        return Clip("Chapel "+kind,samples,rate);
    }
    public void Chime(bool seal)
    {
        if(!ui)return;ui.pitch=seal?.74f:1;ui.PlayOneShot(bell,seal?.50f:.27f);
    }
    public void PlayCombat(string kind,Vector3 position)
    {
        if(!combatClips.TryGetValue(kind,out var clip))return;
        var source=voices[voice++%voices.Length];if(!source)return;
        source.transform.position=position+Vector3.up;
        source.pitch=Random.Range(.96f,1.04f);source.volume=kind=="swing"?.65f:.9f;
        source.clip=clip;source.Play();
    }
    void Update()
    {
        if(!hunter||Time.timeScale<=0)return;
        float travel=Vector3.Distance(last,hunter.position);last=hunter.position;
        if(travel>.8f||travel<=.001f||(fighter&&fighter.State==CombatState.Roll)){stride=0;return;}
        stride+=travel;
        if(stride<1.6f||footfalls==null||footfalls.Length==0)return;
        stride=0;var step=footfalls[next++%footfalls.Length];
        if(step){var source=voices[voice++%voices.Length];source.transform.position=hunter.position;source.pitch=1;source.volume=.19f;source.clip=step;source.Play();}
    }
    void OnDestroy()
    {
        if(bed)Destroy(bed);if(bell)Destroy(bell);
        foreach(var clip in combatClips.Values)if(clip)Destroy(clip);
    }
}
