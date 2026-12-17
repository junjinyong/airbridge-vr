using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Mission
{
    // One pool per mode. A swept aircraft segment collects at most once per spawn.
    internal abstract class CoinField
    {
        internal const float PickupRadius = 2.35f;
        private const float ReachTime = .17f;
        private readonly Transform root;
        private readonly ChallengeEffects effects;
        private readonly Mesh mesh;
        private readonly Material gold;
        private readonly Transform[] tokens;
        internal readonly Vector3[] Positions;
        private readonly float[] pickedAt;
        private readonly float drawRangeSquared;
        protected Vector3 Previous { get; private set; }
        internal int Count { get; private set; }
        internal float LastTime { get; private set; }
        internal int Streak { get; private set; }

        protected CoinField(Transform parent, ChallengeEffects effects, int size, string name, float drawRange = 100f)
        {
            drawRangeSquared = drawRange * drawRange;
            tokens=new Transform[size];
            Positions=new Vector3[size];
            pickedAt=new float[size];
            this.effects=effects;
            root=new GameObject(name).transform;
            root.SetParent(parent,false);
            mesh = Mint();
            gold = new Material(Resources.Load<Shader>("AirBridgeGold")) { enableInstancing = true };
            for (int i=0; i<tokens.Length; i++)
            {
                var t = tokens[i] = new GameObject("Medallion",typeof(MeshFilter),typeof(MeshRenderer)).transform;
                t.SetParent(root,false);
                var renderer = t.GetComponent<MeshRenderer>();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                renderer.sharedMaterial = gold;
                t.GetComponent<MeshFilter>().sharedMesh = mesh;
            }
        }

        internal void Dispose()
        {
            Object.Destroy(gold);
            Object.Destroy(mesh);
        }


        protected void Place(int i, Vector3 at)
        {
            Positions[i]=tokens[i].position=at;
            tokens[i].localScale=Vector3.one;
            pickedAt[i]=-1;
            tokens[i].gameObject.SetActive(true);
        }

        protected void Grow(int i,float amount) => tokens[i].localScale = Vector3.one*amount;

        protected void Retire(int i)
        {
            pickedAt[i]=float.PositiveInfinity;
            tokens[i].gameObject.SetActive(false);
        }

        internal bool Available(int i) => pickedAt[i]<0;
        protected float PickedAt(int i) => pickedAt[i];

        protected void ResetPool(bool visible, Vector3 pad, bool keepCount=false)
        {
            if (!keepCount) Count = 0;
            Resume(pad);
            root.gameObject.SetActive(visible);
            for (int i=0;i<tokens.Length;i++)
            {
                pickedAt[i] = -1;
                tokens[i].position = Positions[i];
                tokens[i].localScale = Vector3.one;
                tokens[i].gameObject.SetActive(visible && (pad-Positions[i]).sqrMagnitude < drawRangeSquared);
            }
        }

        internal void Resume(Vector3 position)
        {
            Previous = position;
            Streak = 0;
            LastTime = -100;
        }

        internal static bool WithinReach(Vector3 a,Vector3 b,Vector3 point)
        {
            Vector3 step = b-a;
            float t = Mathf.Clamp01(Vector3.Dot(point-a,step)/Mathf.Max(.000001f,step.sqrMagnitude));
            return (point-a-step*t).sqrMagnitude <= PickupRadius*PickupRadius;
        }

        protected void SampleCoins(Vector3 aircraft, float time, bool collect)
        {
            for (int i=0; i<tokens.Length; i++)
            {
                if (float.IsPositiveInfinity(pickedAt[i])) continue;
                var coin = tokens[i];
                var origin = Positions[i];
                if (pickedAt[i]<0 && collect && WithinReach(Previous,aircraft,origin))
                {
                    Count++;
                    Streak = time-LastTime<=1.6f ? Streak+1 : 1;
                    LastTime = pickedAt[i] = time;
                    effects.Note(5+Mathf.Min(9,Streak));
                    if (Streak%10==0) { effects.Note(17); effects.Note(21); }
                    if (Streak%10==0) effects.Burst(origin,Color.white,.7f,24);
                    effects.Burst(origin,new Color(1,.78f,.16f),.38f,12);
                }
                float progress = pickedAt[i]<0 ? 0 : Mathf.Clamp01((time-pickedAt[i])/ReachTime);
                bool visible = progress<1 && (aircraft-origin).sqrMagnitude<drawRangeSquared;
                if (coin.gameObject.activeSelf != visible) coin.gameObject.SetActive(visible);
                if (!visible) continue;
                coin.rotation = Quaternion.Euler(8,Time.time*97+i*19,0);
                if (pickedAt[i]<0) continue;
                coin.position = Vector3.Lerp(origin,aircraft,progress*progress);
                coin.localScale = Vector3.one*(1-progress);
            }
            Previous = aircraft;
        }

        // Bevelled solid rim with a recessed face. Both sides use the same minted star.
        private static Mesh Mint()
        {
            const int sides = 32;
            var rings = new Vector2[]{new(0,-.087f),new(.592f,-.087f),new(.62f,-.118f),
                new(.682f,-.118f),new(.72f,-.08f),new(.72f,.08f),new(.682f,.118f),
                new(.62f,.118f),new(.592f,.087f),new(0,.087f)};
            var vertices = new Vector3[rings.Length*sides];
            var indices = new int[(rings.Length-1)*sides*6];
            int k=0;
            for (int r=0; r<rings.Length; r++)
                for (int j=0; j<sides; j++)
                {
                    float a = j*Mathf.PI*2/sides;
                    int n = r*sides+j, next = r*sides+(j+1)%sides;
                    vertices[n] = new Vector3(Mathf.Cos(a)*rings[r].x,Mathf.Sin(a)*rings[r].x,rings[r].y);
                    if (r==0) continue;
                    indices[k++]=n-sides; indices[k++]=next; indices[k++]=n;
                    indices[k++]=n-sides; indices[k++]=next-sides; indices[k++]=next;
                }
            var mesh = new Mesh {name="AirBridge medallion",vertices=vertices,triangles=indices};
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
