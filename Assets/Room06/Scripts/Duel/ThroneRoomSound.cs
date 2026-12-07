// Ported from FANSHU finale/throne-room-20261206 @4393f58; chapter context only.
using ThroneRoomBoss = global::Room06DuelTarget;
using ThroneRoomPlayer = global::Room06Motion;
using ThroneRoomCamera = global::Room06Camera;
namespace Room06Duel {
using UnityEngine;

static class ThroneRoomSound
{
    static readonly AudioClip[] Blade = Resources.LoadAll<AudioClip>("Sfx/Blade");
    static readonly AudioClip[] Steel = Resources.LoadAll<AudioClip>("Sfx/Steel");
    static readonly AudioClip[] Hit = Resources.LoadAll<AudioClip>("Sfx/Hit");
    static readonly AudioClip Deflect = Load("Deflect");
    static readonly AudioClip Landing = Load("Landing");
    static readonly AudioClip Pact = Load("BloodPact");
    static int bladeIndex, steelIndex, hitIndex;

    internal static AudioClip Load(string cue) => Resources.Load<AudioClip>("Sfx/" + cue);

    internal static void BloodPact(Vector3 position) => PlayAt(Pact, position, 0.48f);

    internal static void Swing(Vector3 position, bool heavy)
    {
        AudioClip clip = Next(Blade, ref bladeIndex);
        PlayAt(clip, position, heavy ? 0.46f : 0.35f, heavy ? 0.9f : 1f);
    }

    internal static void Contact(Vector3 position, bool hit, bool landing, bool deflect, float strength)
    {
        if (deflect) PlayAt(Deflect, position, 0.66f);
        else if (landing) PlayAt(Landing, position, Mathf.Lerp(0.26f, 0.49f, strength));
        else if (hit) PlayAt(Next(Hit, ref hitIndex), position, Mathf.Lerp(0.33f, 0.53f, strength));
        else PlayAt(Next(Steel, ref steelIndex), position, 0.43f);
    }

    static AudioClip Next(AudioClip[] clips, ref int index)
    {
        if (clips.Length == 0) return null;
        AudioClip clip = clips[index];
        index = (index + 1) % clips.Length;
        return clip;
    }

    static void PlayAt(AudioClip clip, Vector3 position, float volume, float pitch = 1f)
    {
        if (clip == null) return;
        var instance = new GameObject(clip.name + " sound");
        instance.transform.position = position;
        var source = instance.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.dopplerLevel = 0f;
        source.spatialBlend = 0.52f;
        source.minDistance = 3f;
        source.maxDistance = 16f;
        source.priority = 96;
        source.volume = volume;
        source.pitch = pitch;
        source.clip = clip;
        source.Play();
        Object.Destroy(instance, clip.length / pitch + 0.1f);
    }
}

}
