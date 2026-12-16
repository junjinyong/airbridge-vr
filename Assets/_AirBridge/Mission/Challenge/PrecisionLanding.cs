using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static AirBridge.Mission.ChallengeScore;

namespace AirBridge.Mission
{
    // Painted on the level meadow. Use its actual ground contact, never add a second collision plane.
    internal sealed class PrecisionLanding
    {
        internal readonly Transform Center;
        internal readonly Collider Ground;
        private readonly Mesh paint;
        private readonly LineRenderer beacon;
        private static readonly Color32 Ink = new(17,36,53,235);
        private static readonly Color32 Light = new(255,252,228,252);

        internal PrecisionLanding(Transform parent, MountainCourse world)
        {
            Center = new GameObject("Scoring field",typeof(MeshFilter),typeof(MeshRenderer)).transform;
            Center.SetParent(parent,false);
            const float x=43, z=214;
            Center.position = new Vector3(x,world.flight.heightfield.Sample(x,z)+.025f,z);
            Ground = world.transform.Find("Pass relief").GetComponent<MeshCollider>();
            var renderer=Center.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = world.guidance.sharedMaterial;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            paint = Paint();
            Center.GetComponent<MeshFilter>().sharedMesh = paint;

            beacon = new GameObject("Finish beacon").AddComponent<LineRenderer>();
            beacon.transform.SetParent(Center,false);
            beacon.useWorldSpace = false;
            beacon.sharedMaterial = renderer.sharedMaterial;
            beacon.startWidth = 3;
            beacon.endWidth = .6f;
            beacon.SetPositions(new[]{Vector3.zero, Vector3.up*45});
            beacon.endColor = new Color(1,.86f,.27f,0);
            beacon.shadowCastingMode = ShadowCastingMode.Off;
        }

        internal void Sight(float distance)
        {
            float strength = Mathf.InverseLerp(18,70,distance);
            beacon.enabled = strength>0;
            if (beacon.enabled) beacon.startColor = new Color(1,.8f,.17f,strength*.72f);
        }

        internal void Dispose() => Object.Destroy(paint);

        private static Mesh Paint()
        {
            var points = new List<Vector3>();
            var colors = new List<Color32>();
            var triangles = new List<int>();
            void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color32 color)
            {
                int n=points.Count;
                foreach (var p in new[]{a,b,c,d})
                {
                    points.Add(new Vector3(p.x,0,p.y));
                    colors.Add(color);
                }
                triangles.Add(n); triangles.Add(n+1); triangles.Add(n+2);
                triangles.Add(n); triangles.Add(n+2); triangles.Add(n+3);
            }
            void Band(float inner, float outer, Color32 color, int stride=1)
            {
                Vector2 Direction(int i) => new(Mathf.Sin(i*Mathf.PI/64),Mathf.Cos(i*Mathf.PI/64));
                for (int i=0;i<128;i+=stride)
                {
                    var a=Direction(i);
                    var b=Direction(i+1);
                    Quad(a*inner,b*inner,b*outer,a*outer,color);
                }
            }
            void Stripe(Vector2 center,float w,float h,Color32 color)
            {
                Vector2 x=Vector2.right*w*.5f, y=Vector2.up*h*.5f;
                Quad(center-x-y,center-x+y,center+x+y,center+x-y,color);
            }
            // Seven-segment painted numerals, legible from the inbound approach without any font asset.
            void Number(float z)
            {
                string label=LandingPoints(Mathf.Abs(z)).ToString();
                Stripe(new Vector2(0,z),3.65f,1.93f,Ink);
                for (int i=0;i<label.Length;i++)
                {
                    int mask=label[i] switch {'0'=>63, '1'=>6, '2'=>91, '3'=>79, '5'=>109, '7'=>7, _=>0};
                    float x=(i-(label.Length-1)*.5f)*1.08f;
                    void Segment(int bit,float dx,float dz,bool vertical)
                    {
                        if ((mask&bit)!=0) Stripe(new Vector2(x+dx,z+dz),vertical?.16f:.82f,vertical?.64f:.16f,Light);
                    }
                    Segment(1,0,.68f,false); Segment(2,.34f,.34f,true); Segment(4,.34f,-.34f,true);
                    Segment(8,0,-.68f,false); Segment(16,-.34f,-.34f,true); Segment(32,-.34f,.34f,true);
                    Segment(64,0,0,false);
                }
            }
            Band(0,Gold,new Color32(255,182,22,252));
            Band(Gold,Green,new Color32(27,190,114,231));
            Band(Green,Blue,new Color32(36,113,205,227));
            Band(Blue,Radius,Light);
            foreach (float r in new[]{Gold,Green,Blue,Radius}) Band(r-.10f,r,Ink);
            Band(Radius-.61f,Radius-.19f,Ink,2);
            foreach (float z in new[]{0,-(Gold+Green)/2,-(Green+Blue)/2,-(Blue+Radius)/2}) Number(z);
            return new Mesh {name="Challenge bullseye",vertices=points.ToArray(),
                colors32=colors.ToArray(),triangles=triangles.ToArray()};
        }
    }
}
