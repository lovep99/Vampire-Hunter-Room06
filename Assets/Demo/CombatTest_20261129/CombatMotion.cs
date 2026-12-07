using System;
using UnityEngine;
using UnityEngine.Animations;
using UnityEngine.Playables;

namespace VampireCombatTest
{
    [Serializable] public sealed class MotionEntry
    {
        public string key;
        public AnimationClip clip;
        public bool loop;
    }

    // One manual evaluation per fighter, before weapon alignment and collision queries.
    public sealed class CombatMotion : MonoBehaviour
    {
        public Animator actor;
        public MotionEntry[] library;
        const int Slots = 8;
        PlayableGraph graph;
        AnimationMixerPlayable mixer;
        AnimationLayerMixerPlayable layers;
        AnimationClipPlayable guardWalk;
        AvatarMask guardLegs;
        float guardWalkWeight, guardWalkRate = 1;
        readonly AnimationClipPlayable[] nodes = new AnimationClipPlayable[Slots];
        readonly float[] weights = new float[Slots], origins = new float[Slots];
        readonly float[] starts = new float[Slots], ends = new float[Slots], rates = new float[Slots];
        readonly bool[] looping = new bool[Slots];
        readonly bool[] holding = new bool[Slots];
        int active = -1;
        float blendTime, blendDuration;
        public string Key { get; private set; }
        public float Phase { get; private set; }
        public float Duration { get; private set; }
        public bool Finished => active >= 0 && !holding[active] && !looping[active] && Phase >= .999f;
        public float GuardWalkWeight => guardWalkWeight;
        public bool Ready => graph.IsValid();
        // Locomotion callers can coalesce rapidly changing requests until the
        // current fade settles. Combat attacks and reactions may still interrupt.
        public bool IsBlending => active >= 0 && blendTime < blendDuration;
        public bool Backward => active >= 0 && ends[active] < starts[active];
        public event Action<string, string> Transition;

        public MotionEntry Find(string key) => Array.Find(library, x => x.key == key);
        public float Length(string key) => Find(key)?.clip ? Find(key).clip.length : .5f;

        public void Initialize()
        {
            if (graph.IsValid()) return;
            if (!actor) throw new InvalidOperationException("Combat requires an Animator: " + name);
            if (Array.Exists(library, e => e.clip && e.clip.humanMotion) && (!actor.avatar || !actor.avatar.isValid || !actor.avatar.isHuman))
                throw new InvalidOperationException("Human motion requires a valid Humanoid Avatar: " + name);
            actor.applyRootMotion = false;
            actor.runtimeAnimatorController = null;
            actor.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            graph = PlayableGraph.Create(name + " combat motion");
            graph.SetTimeUpdateMode(DirectorUpdateMode.Manual);
            mixer = AnimationMixerPlayable.Create(graph, Slots);
            layers = AnimationLayerMixerPlayable.Create(graph, 2);
            graph.Connect(mixer, 0, layers, 0); layers.SetInputWeight(0, 1);
            AnimationPlayableOutput.Create(graph, "Body", actor).SetSourcePlayable(layers);
            graph.Play();
        }

        public void Play(string key, float blend = .12f, float from = 0, float to = 1, float rate = 1, bool? loopOverride = null)
        {
            Initialize();
            var entry = Find(key);
            if (entry == null || !entry.clip) throw new InvalidOperationException("Missing motion " + key);
            int slot = -1;
            for (int i = 0; i < Slots; i++)
                if (!nodes[i].IsValid() || weights[i] < .0001f) { slot = i; break; }
            if (slot < 0) throw new InvalidOperationException("Too many overlapping animation requests");
            for (int i = 0; i < Slots; i++) origins[i] = weights[i];
            if (nodes[slot].IsValid()) { mixer.DisconnectInput(slot); graph.DestroyPlayable(nodes[slot]); }
            nodes[slot] = AnimationClipPlayable.Create(graph, entry.clip);
            nodes[slot].SetApplyFootIK(actor.isHuman);
            nodes[slot].SetSpeed(0);
            starts[slot] = Mathf.Clamp01(from) * entry.clip.length;
            ends[slot] = Mathf.Clamp01(to) * entry.clip.length;
            if(Mathf.Abs(ends[slot]-starts[slot])<.01f) throw new ArgumentException("Motion range must contain at least .01 seconds");
            rates[slot] = Mathf.Max(.1f, rate);
            looping[slot] = loopOverride ?? entry.loop;
            holding[slot] = false;
            nodes[slot].SetTime(starts[slot]);
            graph.Connect(nodes[slot], 0, mixer, slot);
            blendTime = 0;
            blendDuration = active < 0 ? 0 : Mathf.Max(.02f, blend);
            origins[slot] = 0;
            string previous = Key;
            active = slot; Key = key; Phase = 0;
            Duration = Mathf.Abs(ends[slot] - starts[slot]) / rates[slot];
            ApplyWeights(blendDuration == 0 ? 1 : 0);
            Transition?.Invoke(previous, key);
        }

        public void Hold(string key, float source, float blend = .06f)
        {
            Play(key, blend, source, source + .02f / Length(key), 1, false);
            holding[active] = true; Duration = float.PositiveInfinity;
        }

        // Legs walk underneath the held sword pose; arms and sword retain the guard clip.
        public void GuardLocomotion(float speed, float forward, float dt)
        {
            guardWalkWeight = Mathf.MoveTowards(guardWalkWeight, Mathf.Clamp01(speed / .35f), dt * 8);
            if (guardWalkWeight > 0 && !guardWalk.IsValid() && actor.isHuman && Find("Walk")?.clip)
            {
                guardWalk = AnimationClipPlayable.Create(graph, Find("Walk").clip);
                guardWalk.SetSpeed(0); guardWalk.SetApplyFootIK(true);
                graph.Connect(guardWalk, 0, layers, 1);
                guardLegs = new AvatarMask();
                for (int i = 0; i < (int)AvatarMaskBodyPart.LastBodyPart; i++)
                    guardLegs.SetHumanoidBodyPartActive((AvatarMaskBodyPart)i, false);
                guardLegs.SetHumanoidBodyPartActive(AvatarMaskBodyPart.LeftLeg, true);
                guardLegs.SetHumanoidBodyPartActive(AvatarMaskBodyPart.RightLeg, true);
                layers.SetLayerMaskFromAvatarMask(1, guardLegs);
            }
            guardWalkRate = Mathf.Max(.35f, speed / 2.3f) * (forward < -.1f ? -1 : 1);
            layers.SetInputWeight(1, guardWalk.IsValid() ? guardWalkWeight : 0);
        }

        public void ClearGuardLocomotion()
        { guardWalkWeight = 0; if (graph.IsValid()) layers.SetInputWeight(1, 0); }

        void ApplyWeights(float t)
        {
            float sum = 0;
            for (int i = 0; i < Slots; i++)
            {
                weights[i] = i == active ? t : origins[i] * (1 - t);
                sum += weights[i];
            }
            if (sum < .001f) { weights[active] = 1; sum = 1; }
            for (int i = 0; i < Slots; i++) mixer.SetInputWeight(i, weights[i] / sum);
        }

        public void Tick(float dt)
        {
            if (!graph.IsValid() || active < 0) return;
            blendTime += dt;
            float t = blendDuration <= 0 ? 1 : Mathf.SmoothStep(0, 1, blendTime / blendDuration);
            ApplyWeights(t);
            for (int i = 0; i < Slots; i++)
            {
                if (!nodes[i].IsValid()) continue;
                if (i != active && t >= 1)
                {
                    mixer.DisconnectInput(i); graph.DestroyPlayable(nodes[i]); weights[i] = 0; continue;
                }
                if (holding[i]) continue;
                double next = nodes[i].GetTime() + dt * rates[i] * Mathf.Sign(ends[i]-starts[i]);
                float span = ends[i] - starts[i];
                if (looping[i]) next = starts[i] + Mathf.Repeat(((float)next-starts[i])/span,1)*span;
                else if(span>0) next=Math.Min(next,ends[i]-.00001f);
                else next=Math.Max(next,ends[i]+.00001f);
                nodes[i].SetTime(next);
            }
            float elapsed = (float)nodes[active].GetTime() - starts[active];
            Phase = Mathf.Clamp01(elapsed / (ends[active] - starts[active]));
            if (guardWalk.IsValid() && guardWalkWeight > 0)
                guardWalk.SetTime(Mathf.Repeat((float)guardWalk.GetTime() + dt * guardWalkRate, Find("Walk").clip.length));
            graph.Evaluate(dt);
        }

        public float SourcePhase => active < 0 ? 0 : (float)nodes[active].GetTime() / Find(Key).clip.length;
        void OnDestroy() { if (graph.IsValid()) graph.Destroy(); if (guardLegs) Destroy(guardLegs); }
    }
}
