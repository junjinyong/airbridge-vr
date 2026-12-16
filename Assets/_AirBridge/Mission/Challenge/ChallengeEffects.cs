using System.Collections.Generic;
using UnityEngine;

namespace AirBridge.Mission
{
    // Reuse one small world-space burst emitter and short, precomputed two-voice bell samples.
    internal sealed class ChallengeEffects
    {
        private readonly ParticleSystem sparks;
        private readonly AudioSource speaker;
        private readonly Dictionary<int,AudioClip> notes = new();
        private int streak;

        internal ChallengeEffects(Transform root, Material material)
        {
            speaker = root.gameObject.AddComponent<AudioSource>();
            speaker.playOnAwake = false;
            speaker.spatialBlend = 0;
            var obj = new GameObject("Challenge sparks");
            obj.transform.SetParent(root,false);
            sparks = obj.AddComponent<ParticleSystem>();
            sparks.Stop();
            var main = sparks.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 96;
            var emission = sparks.emission;
            emission.enabled = false;
            var shape = sparks.shape;
            shape.enabled = false;
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1,AnimationCurve.Linear(0,1,1,0));
            obj.GetComponent<ParticleSystemRenderer>().sharedMaterial = material;
        }

        internal void Clear()
        {
            streak = 0;
            speaker.Stop();
            sparks.Clear();
        }

        internal void Dispose()
        {
            foreach (var clip in notes.Values) Object.Destroy(clip);
        }

        internal void Note(int semitones, float volume=.22f)
        {
            if (!notes.TryGetValue(semitones,out var clip))
            {
                const int rate = 24000;
                float frequency = 523.25f*Mathf.Pow(2,semitones/12f);
                var samples = new float[rate/3];
                for (int i=0; i<samples.Length; i++)
                {
                    float t = (float)i/rate;
                    float phase = t*frequency*2*Mathf.PI;
                    samples[i] = Mathf.Min(1,300*t)*Mathf.Exp(-16*t)*
                        (.76f*Mathf.Sin(phase)+.22f*Mathf.Sin(2.01f*phase));
                }
                clip = AudioClip.Create("Chime "+semitones,samples.Length,1,rate,false);
                clip.SetData(samples,0);
                notes.Add(semitones,clip);
            }
            speaker.PlayOneShot(clip,volume);
        }

        internal void Burst(Vector3 position, Color color, float spread, int count)
        {
            for (int i=0; i<count; i++)
            {
                Vector3 direction = Random.onUnitSphere;
                sparks.Emit(new ParticleSystem.EmitParams {
                    position = position + direction*spread,
                    velocity = direction*Random.Range(1f,4f),
                    startColor = color, startSize = Random.Range(.07f,.18f), startLifetime = Random.Range(.28f,.58f)
                },1);
            }
        }

        internal void Gate(Transform frame, bool consecutive)
        {
            streak = consecutive ? Mathf.Min(5,streak+1) : 0;
            Note(streak*2);
            Note(7+streak*2,.14f);
            for (int i=0;i<4;i++)
                Burst(frame.TransformPoint(new Vector3(i<2 ? -5:5,i%2==0 ? -3:3,0)),new Color(.25f,1,.62f),.4f,9);
        }
    }
}
