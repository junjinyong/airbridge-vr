using System;
using System.Collections.Generic;
using UnityEngine;

namespace AirBridge.Mission
{
    // Captions and baked Kokoro clips share one source. Radio has priority over coaching.
    internal sealed class PilotInstructor
    {
        [Serializable] private sealed class LineData { public string id, pc, quest; }
        [Serializable] private sealed class Script { public LineData[] lines; }
        private const string Folder = "PilotTraining/";
        private readonly Dictionary<string, LineData> lines = new();
        private readonly AudioSource source;
        private readonly AudioClip confirmation;
        private float next;
        public float Duration => source.clip ? source.clip.length : 0;
        public bool Playing => source.isPlaying;
        public bool Quest { get; set; }
        public string RadioText { get; private set; }

        internal PilotInstructor(GameObject owner)
        {
            foreach (var line in JsonUtility.FromJson<Script>(Resources.Load<TextAsset>(Folder+"Lines").text).lines)
                lines.Add(line.id,line);
            source = owner.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            const int rate = 24000;
            float[] samples = new float[3600];
            for (int i = 0; i < samples.Length; i++)
            {
                float t = (float)i/rate;
                samples[i] = .10f * Mathf.Sin(2f*Mathf.PI*(t < .0625f ? 640f : 960f)*t)
                    * Mathf.Clamp01(t*120f) * Mathf.Exp(-16*t);
            }
            confirmation = AudioClip.Create("Skill confirmed",samples.Length,1,rate,false);
            confirmation.SetData(samples,0);
        }

        public void Dispose() => UnityEngine.Object.Destroy(confirmation);
        public void Confirm() => source.PlayOneShot(confirmation);
        public string Line(string key) => Quest && !string.IsNullOrEmpty(lines[key].quest) ? lines[key].quest : lines[key].pc;
        private AudioClip Clip(string key) => Resources.Load<AudioClip>(Folder+key+
            (Quest && !string.IsNullOrEmpty(lines[key].quest) ? "-quest" : "-pc"));

        public void Speak(string id)
        {
            if (RadioText != null) return;
            source.clip = Clip(id);
            if (source.clip) source.Play();
        }

        public bool Replay()
        {
            if (RadioText != null) return false;
            RadioText = Line("Radio");
            source.clip = Clip("Radio");
            if (source.clip) source.Play();
            next = Time.unscaledTime + Duration + .12f;
            return true;
        }

        public void Tick()
        {
            if (RadioText != null && Time.unscaledTime >= next && (Application.isBatchMode || !Playing)) RadioText = null;
        }

        public void Stop()
        {
            source.Stop();
            RadioText = null;
        }
    }

    internal static class PilotInstruction
    {
        public static string Title(PadDrill step) => step switch
        {
            PadDrill.Orient => "Find the white nose marker",
            PadDrill.RunUp => "Build speed",
            PadDrill.Gate => "Gate 1/3  |  Free flight",
            PadDrill.GateClimb => "Gate 2/3  |  Line up",
            PadDrill.GateDescent => "Gate 3/3  |  Final gate",
            PadDrill.Onboard => "Switch to first person",
            PadDrill.TurnHome => "Turn toward the pad",
            PadDrill.Return => "Return to the landing pad",
            PadDrill.Lift => "Climb to 5 m",
            PadDrill.Forward => "Move forward",
            PadDrill.Back => "Move back",
            PadDrill.Left => "Slide left",
            PadDrill.Right => "Slide right",
            PadDrill.YawLeft => "Turn left",
            PadDrill.YawRight => "Turn right",
            PadDrill.Brake => "Brake to hover",
            PadDrill.Replay => "Replay order",
            PadDrill.View => "Switch to chase view",
            PadDrill.Descend => "Begin descent",
            PadDrill.Precision => "Slow descent",
            PadDrill.Settle => "Land and settle",
            PadDrill.Complete => "Landing confirmed",
            _ => ""
        };

        public static string Confirmation(PadDrill step) => step switch
        {
            PadDrill.Orient => "View centered",
            PadDrill.Lift => "Takeoff complete",
            PadDrill.Forward or PadDrill.Back or PadDrill.Left or PadDrill.Right => "Movement complete",
            PadDrill.YawLeft or PadDrill.YawRight => "Turn complete",
            PadDrill.RunUp => "Speed reached",
            PadDrill.Brake => "Hover established",
            PadDrill.Onboard => "Onboard view active",
            PadDrill.Gate => "Gate 1 cleared",
            PadDrill.GateClimb => "Gate 2 cleared",
            PadDrill.GateDescent => "All gates cleared",
            PadDrill.Replay => "Return order received",
            PadDrill.View => "Chase view active",
            PadDrill.TurnHome => "Aligned with the pad",
            PadDrill.Return => "Hover confirmed",
            PadDrill.Descend => "Final approach",
            PadDrill.Precision => "Precision active",
            _ => "Step complete"
        };

        public static string Key(PadDrill step, bool quest) => step switch
        {
            PadDrill.Orient => "LOOK AHEAD",
            PadDrill.RunUp => quest ? "L STICK ↑" : "W",
            PadDrill.Gate or PadDrill.GateClimb or PadDrill.GateDescent => "ORANGE GATE",
            PadDrill.Return => "APPROACH",
            PadDrill.TurnHome => "ALIGN",
            PadDrill.View or PadDrill.Onboard => quest ? "B" : "C",
            PadDrill.Lift => quest ? "R STICK ↑" : "E",
            PadDrill.Forward => quest ? "L STICK ↑" : "W",
            PadDrill.Back => quest ? "L STICK ↓" : "S",
            PadDrill.Left => quest ? "L STICK ←" : "A",
            PadDrill.Right => quest ? "L STICK →" : "D",
            PadDrill.YawLeft => quest ? "R STICK ←" : "←",
            PadDrill.YawRight => quest ? "R STICK →" : "→",
            PadDrill.Brake => quest ? "R GRIP" : "SPACE",
            PadDrill.Replay => quest ? "TAP R TRIGGER" : "T",

            PadDrill.Descend => quest ? "R STICK ↓" : "Q",
            PadDrill.Precision => quest ? "L GRIP + R ↓" : "SHIFT + Q",
            PadDrill.Settle => quest ? "L GRIP + R ↓" : "SHIFT + Q",
            _ => ""
        };
    }
}
