using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Mission
{
    // A coin is consumed by the swept path of the aircraft, independently of its short pickup animation.
    internal sealed class CoinCourse
    {
        internal const float PickupRadius = 2.35f;
        private const float ReachTime = .17f;
        private readonly Transform root;
        private readonly ChallengeEffects effects;
        private readonly Mesh mesh;
        private readonly Material gold;
        private readonly Transform[] tokens = new Transform[ChallengeScore.CoinCount];
        internal readonly Vector3[] Positions = new Vector3[ChallengeScore.CoinCount];
        private readonly float[] pickedAt = new float[ChallengeScore.CoinCount];
        private readonly int[] stations = new int[5];
        private Vector3 previous;
        internal int Count { get; private set; }
        internal float LastTime { get; private set; }
        internal int Streak { get; private set; }
        internal int Station { get; private set; }
        // Hover between two coins. A respawn on a coin would collect it even with neutral controls.
        internal Vector3 Spawn => (Positions[stations[Station]]+Positions[stations[Station]+1])*.5f;
        internal Quaternion Bearing
        {
            get
            {
                Vector3 direction = Positions[stations[Station]+2]-Spawn;
                direction.y = 0;
                return Quaternion.LookRotation(direction);
            }
        }

        internal CoinCourse(Transform parent, MountainCourse world, Transform target, ChallengeEffects effects)
        {
            this.effects = effects;
            root = new GameObject("Coin trail").transform;
            root.SetParent(parent,false);
            var launch = world.flight.launch.position;
            var points = new List<Vector3> { launch + Vector3.up*3, launch + new Vector3(1,8,10),
                launch + new Vector3(7,16,28) };
            // Join the road before the first ridge. The delivery line itself starts east of the pad.
            for (int i=2; i<world.corridor.Length; i++) points.Add(world.corridor[i]);
            Vector3 end = target.position;
            points.Add(end + new Vector3(4,16,-35));
            points.Add(end + new Vector3(1,10,-14));
            points.Add(end + Vector3.up*4);
            var path = new MountainGuidancePath(points.ToArray());
            for (int i=0; i<Positions.Length; i++)
                Positions[i] = path.PointAt(path.Length*i/(Positions.Length-1));

            // Virtual cross-sections across the whole valley. A detour never locks out a recovery.
            float[] z = {launch.z,-165,24,117,177};
            for (int i=1; i<stations.Length; i++)
                stations[i] = System.Array.FindIndex(Positions, p=>p.z>=z[i]);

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

        internal void Reset(bool visible, Vector3 pad)
        {
            Station = Count = 0;
            Resume(pad);
            root.gameObject.SetActive(visible);
            for (int i=0;i<tokens.Length;i++)
            {
                pickedAt[i] = -1;
                tokens[i].position = Positions[i];
                tokens[i].localScale = Vector3.one;
                tokens[i].gameObject.SetActive(visible && (pad-Positions[i]).sqrMagnitude < 10000);
            }
        }

        internal void Resume(Vector3 position)
        {
            previous = position;
            Streak = 0;
            LastTime = -100;
        }

        internal static bool WithinReach(Vector3 a,Vector3 b,Vector3 point)
        {
            Vector3 step = b-a;
            float t = Mathf.Clamp01(Vector3.Dot(point-a,step)/Mathf.Max(.000001f,step.sqrMagnitude));
            return (point-a-step*t).sqrMagnitude <= PickupRadius*PickupRadius;
        }

        internal void Sample(Vector3 aircraft, float time, bool collect)
        {
            // Save only a cleared section. Leave a short buffer so a crash at the boundary
            // cannot advance the spawn. Skip collecting along a respawn teleport.
            if (collect)
                while (Station+1<stations.Length && aircraft.z > Positions[stations[Station+1]].z+3)
                    Station++;
            for (int i=0; i<tokens.Length; i++)
            {
                var coin = tokens[i];
                var origin = Positions[i];
                if (pickedAt[i]<0 && collect && WithinReach(previous,aircraft,origin))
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
                bool visible = progress<1 && (aircraft-origin).sqrMagnitude<10000;
                if (coin.gameObject.activeSelf != visible) coin.gameObject.SetActive(visible);
                if (!visible) continue;
                coin.rotation = Quaternion.Euler(8,Time.time*97+i*19,0);
                if (pickedAt[i]<0) continue;
                coin.position = Vector3.Lerp(origin,aircraft,progress*progress);
                coin.localScale = Vector3.one*(1-progress);
            }
            previous = aircraft;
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
