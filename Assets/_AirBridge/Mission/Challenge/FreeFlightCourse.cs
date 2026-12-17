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
            new(18,18,1,0), new(-4,12,10,82),
            new(-12,14,13,42), new(12,9,14,-44), new(-20,10,19,34), new(20,16,18,-36),
            new(1,17,-3,51), new(0,12,6,-52), new(14,14,-15,62), new(-14,11,-14,-57),
            new(14,11,-29,60), new(-14,15,-29,-61), new(0,16,-24,88), new(-5,14,27,66)
        };
        private readonly Gate[] gates = new Gate[3];
        private readonly Vector3 pad;
        private readonly ChallengeEffects effects;
        private System.Random random = new();
        private readonly Transform root;
        internal PracticeCoins Practice { get; private set; }
        private readonly int[] recent = new int[4];
        private Vector3 heading;
        private int turnRun;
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
            this.root = root;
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

        internal void Reset(bool visible, bool keepTotals=false, int? seed=null)
        {
            if (seed.HasValue) random=new System.Random(seed.Value);
            System.Array.Fill(recent,-1);
            heading=Vector3.zero;
            turnRun=0;
            previous = pad;
            last = -100;
            if (!keepTotals) Passed = 0;
            for (int i=0; i<gates.Length; i++)
            {
                gates[i].Frame.gameObject.SetActive(visible);
                if (!visible) continue;
                // Always offer a first pass ahead, a side pass and a pass behind the building.
                int index = i==0 ? 0 : i==1 ? random.Next(1,5) : random.Next(5,8);
                Place(gates[i], index);
            }
            if (visible) Practice ??= new PracticeCoins(root,effects,this,pad);
            Practice?.Reset(visible,keepTotals,random);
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

        // Track actual crossings, including reverse entries. Prefer an open line through
        // the next frame, changing the turn direction after repeated same-side turns.
        private void Remember(int index,Vector3 movement)
        {
            Vector3 next = Vector3.ProjectOnPlane(movement,Vector3.up).normalized;
            float turn = Vector3.Cross(heading,next).y;
            int sign = Mathf.Abs(turn)<.15f ? 0 : turn>0 ? 1 : -1;
            turnRun = sign==0 ? 0 : turnRun*sign>0 ? turnRun+sign : sign;
            heading = next;
            for (int j=recent.Length-1;j>0;j--) recent[j]=recent[j-1];
            recent[0]=index;
        }

        private float Weight(int index)
        {
            var site=Sites[index];
            Vector3 offset=site.Offset-Sites[recent[0]].Offset;
            Vector3 direction=Vector3.ProjectOnPlane(offset,Vector3.up).normalized;
            float forward=Vector3.Dot(heading,direction);
            float turn=Vector3.Cross(heading,direction).y;
            float alignment=Mathf.Abs(Vector3.Dot(direction,site.Rotation*Vector3.forward));
            float weight=.35f+alignment*1.6f;
            if (forward>.83f) weight*=1.7f;
            if (Mathf.Abs(offset.y)>4) weight*=1.35f;
            if (Mathf.Abs(turn)>.25f && turnRun!=0)
                weight*=turn*turnRun<0 ? 2.4f : Mathf.Abs(turnRun)>1 ? .18f : .65f;
            if (Mathf.Abs(turnRun)>1 && forward<-.7f) weight*=2;
            if (System.Array.IndexOf(recent,index)>=0) weight*=.08f;
            return weight;
        }

        private void Replace(Gate gate, Vector3 aircraft,float now)
        {
            int chosen=-1;
            float total=0;
            for (int i=0;i<Sites.Length;i++)
            {
                Vector3 p=Sites[i].Offset;
                if (gate.Index==i || Vector3.Distance(pad+p,aircraft)<12) continue;
                bool clear=true;
                foreach (var other in gates)
                    if (other!=gate && Vector3.Distance(Sites[other.Index].Offset,p)<17) clear=false;
                if (!clear || !Practice.AllowsFrame(pad+p,Sites[i].Rotation)) continue;
                float w=Weight(i);
                total+=w;
                if (random.NextDouble()*total<w) chosen=i;
            }
            if (chosen>=0) Place(gate,chosen);
            else gate.Respawn=now+.12f;
        }

        internal bool Open(int index) => gates[index].Respawn==0;

        internal void Sample(Vector3 position, float now, Camera eye)
        {
            foreach (var gate in gates)
            {
                Transform frame = gate.Frame.transform;
                if (gate.Respawn > 0)
                {
                    if (now >= gate.Respawn) Replace(gate,position,now);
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
                Remember(gate.Index,position-previous);
                gate.Respawn = now+.5f;
                Tint(gate,new Color(.22f,1,.54f,1));
                Passed++;
                effects.Gate(frame,now-last<9f);
                last = now;
            }
            Practice.Sample(position,now,eye);
            previous = position;
        }
    }
}
