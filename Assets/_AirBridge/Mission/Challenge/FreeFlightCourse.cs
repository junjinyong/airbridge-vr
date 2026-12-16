using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Mission
{
    internal sealed class FreeFlightCourse
    {
        // Local metres from the pad. Aim along the clearing, across the back of the
        // station and down either side. Both exits need room to coast and turn.
        internal readonly struct Site
        {
            internal readonly Vector3 Offset;
            internal readonly Quaternion Rotation;
            internal Site(float x, float y, float z, float heading)
            {
                Offset = new Vector3(x,y,z);
                Rotation = Quaternion.Euler(0,heading,0);
            }
        }

        internal static readonly Site[] Sites = {
            new(0,8,20,0),
            new(-25,12,8,-12), new(26,15,9,14), new(-25,16,-8,6), new(25,10,-9,-8),
            new(-10,12,-35,90), new(10,15,-36,90), new(0,10,-37,90),
            new(-15,15,24,70), new(15,10,23,108), new(1,17,30,90),
            new(-30,10,-18,-10), new(30,16,-17,10), new(-17,9,0,0),
            new(18,18,1,0), new(-4,12,10,82)
        };
        private readonly Gate[] gates = new Gate[3];
        private readonly Vector3 pad;
        private readonly ChallengeEffects effects;
        private readonly System.Random random = new();
        private Vector3 previous;
        private float last;
        internal int Passed { get; private set; }
        internal Transform Opening(int index) => gates[index].Frame.transform;

        private sealed class Gate
        {
            internal int Index;
            internal float Respawn;
            internal LineRenderer Frame, Glow;
        }

        internal FreeFlightCourse(Transform root, Material material, Vector3 pad, ChallengeEffects effects)
        {
            this.effects = effects;
            this.pad = pad;
            for (int i = 0; i < gates.Length; i++)
            {
                var frame = Frame(root, "Free gate " + (i+1), .17f);
                gates[i] = new Gate { Frame = frame, Glow = Frame(frame.transform,"Halo",.42f) };
            }

            LineRenderer Frame(Transform parent, string name, float width)
            {
                var frame = new GameObject(name).AddComponent<LineRenderer>();
                frame.transform.SetParent(parent,false);
                frame.sharedMaterial = material;
                frame.useWorldSpace = false;
                frame.loop = true;
                frame.widthMultiplier = width;
                frame.positionCount = 4;
                frame.numCornerVertices = 4;
                frame.shadowCastingMode = ShadowCastingMode.Off;
                frame.receiveShadows = false;
                const float x = PilotTraining.GateHalfWidth, y = PilotTraining.GateHalfHeight;
                frame.SetPositions(new[]{new Vector3(-x,-y),new Vector3(-x,y),new Vector3(x,y),new Vector3(x,-y)});
                return frame;
            }
        }

        internal void Reset(bool visible)
        {
            previous = pad;
            last = -100;
            Passed = 0;
            for (int i=0; i<gates.Length; i++)
            {
                gates[i].Frame.gameObject.SetActive(visible);
                if (!visible) continue;
                // Always offer a first pass ahead, a side pass and a pass behind the building.
                int index = i==0 ? 0 : i==1 ? random.Next(1,5) : random.Next(5,8);
                Place(gates[i], index);
            }
        }

        private void Place(Gate gate, int index)
        {
            gate.Index = index;
            gate.Respawn = 0;
            var site = Sites[index];
            gate.Frame.transform.SetPositionAndRotation(pad+site.Offset,site.Rotation);
            gate.Frame.transform.localScale = Vector3.one;
            Tint(gate,new Color32(255,148,26,250));
        }

        private static void Tint(Gate gate, Color color)
        {
            gate.Frame.startColor = gate.Frame.endColor = color;
            color.a *= .21f;
            gate.Glow.startColor = gate.Glow.endColor = color;
        }

        private void Replace(Gate gate, Vector3 aircraft)
        {
            int chosen = -1, eligible = 0;
            for (int i=0; i<Sites.Length; i++)
            {
                Vector3 p = Sites[i].Offset;
                if (Vector3.Distance(pad+p,aircraft)<12 || gate.Index==i) continue;
                bool clear = true;
                foreach (var other in gates)
                    if (other!=gate && Vector3.Distance(Sites[other.Index].Offset,p)<17) clear = false;
                if (clear && random.Next(++eligible)==0) chosen = i;
            }
            if (chosen>=0) Place(gate,chosen);
        }

        internal void Sample(Vector3 position)
        {
            float now = Time.time;
            foreach (var gate in gates)
            {
                Transform frame = gate.Frame.transform;
                if (gate.Respawn > 0)
                {
                    if (now >= gate.Respawn) Replace(gate,position);
                    else
                    {
                        float f = (gate.Respawn-now)*2;
                        frame.localScale = Vector3.one*(1+.14f*(1-f));
                        Tint(gate,new Color(.22f,1,.54f,Mathf.Min(1,f*1.8f)));
                    }
                    continue;
                }
                var a = frame.InverseTransformPoint(previous);
                var b = frame.InverseTransformPoint(position);
                if (!PilotTraining.CrossesOpening(a,b)) continue;
                gate.Respawn = now+.5f;
                Tint(gate,new Color(.22f,1,.54f,1));
                Passed++;
                effects.Gate(frame,now-last<9f);
                last = now;
            }
            previous = position;
        }
    }
}
