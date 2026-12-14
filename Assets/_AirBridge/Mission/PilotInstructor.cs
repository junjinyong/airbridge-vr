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
        private readonly MountainOrder order;
        private readonly AudioSource source;
        private readonly AudioClip confirmation;
        private int part;
        private float next;
        public float Duration => source.clip ? source.clip.length : 0;
        public bool Playing => source.isPlaying;
        public bool Quest { get; set; }
        public string RadioText { get; private set; }

        internal PilotInstructor(GameObject owner, MountainOrder dispatch)
        {
            order = dispatch;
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

        public void Speak(string id, bool interrupt = true)
        {
            if (RadioText != null || (!interrupt && source.isPlaying)) return;
            source.clip = Clip(id);
            if (source.clip) source.Play();
        }

        public bool Replay(bool check)
        {
            if (RadioText != null) return false;
            part = check ? 1 : 0;
            PlayPart();
            return true;
        }

        private void PlayPart()
        {
            (RadioText,source.clip) = part switch
            {
                0 => (Line("Radio"), Clip("Radio")),
                1 => (order.dispatch.opening, RescueCatalog.Audio("dispatch-"+order.dispatch.id)),
                2 => (order.route.opening, RescueCatalog.Audio("flight-"+order.route.id)),
                _ => (order.handover.opening, RescueCatalog.Audio("handover-"+order.handover.id))
            };
            if (source.clip) source.Play();
            next = Time.unscaledTime + Duration + .12f;
        }

        public void Tick()
        {
            if (RadioText == null || Time.unscaledTime < next) return;
            if (part == 1 || part == 2) { part++; PlayPart(); }
            else RadioText = null;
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
            PadDrill.Gate => "Cross the orange gate",
            PadDrill.Onboard => "Return to first person",
            PadDrill.TurnHome => "Turn toward the pad",
            PadDrill.Return => "Fly back to the H",
            PadDrill.Lift => "Climb to 5 m",
            PadDrill.Forward => "Move forward",
            PadDrill.Back => "Move back",
            PadDrill.Left => "Slide left",
            PadDrill.Right => "Slide right",
            PadDrill.YawLeft => "Turn left",
            PadDrill.YawRight => "Turn right",
            PadDrill.Brake => "Brake to hover",
            PadDrill.Replay => "Replay order",
            PadDrill.View => "Switch camera",
            PadDrill.Find => "Find the pad",
            PadDrill.Align => "Center and brake",
            PadDrill.Descend => "Begin descent",
            PadDrill.Precision => "Slow descent",
            PadDrill.Settle => "Land and settle",
            PadDrill.Complete => "Landing confirmed",
            _ => ""
        };

        public static string Key(PadDrill step, bool quest, bool monitor) => step switch
        {
            PadDrill.Orient => monitor ? "LIVE FEED" : "LOOK AHEAD",
            PadDrill.RunUp => quest ? "L STICK ↑" : "W",
            PadDrill.Gate or PadDrill.Return => quest ? "L STICK" : "W A S D",
            PadDrill.TurnHome => quest ? "R STICK ← →" : "←   →",
            PadDrill.Onboard => quest ? "B" : "C",
            PadDrill.Lift => quest ? "R STICK ↑" : "E",
            PadDrill.Forward => quest ? "L STICK ↑" : "W",
            PadDrill.Back => quest ? "L STICK ↓" : "S",
            PadDrill.Left => quest ? "L STICK ←" : "A",
            PadDrill.Right => quest ? "L STICK →" : "D",
            PadDrill.YawLeft => quest ? "R STICK ←" : "←",
            PadDrill.YawRight => quest ? "R STICK →" : "→",
            PadDrill.Brake => quest ? "R GRIP" : "SPACE",
            PadDrill.Replay => quest ? "TAP R TRIGGER" : "T",
            PadDrill.View => quest ? "B" : "C",
            PadDrill.Find => quest ? monitor ? "L TRIGGER + R ↓" : "LOOK DOWN" : "↓",
            PadDrill.Align => quest ? "L STICK + R GRIP" : "WASD + SPACE",
            PadDrill.Descend => quest ? "R STICK ↓" : "Q",
            PadDrill.Precision => quest ? "L GRIP + R ↓" : "SHIFT + Q",
            PadDrill.Settle => quest ? "L GRIP + R ↓" : "SHIFT + Q",
            _ => ""
        };
    }
}
