using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // Simulate once on the HUD canvas. Geometry rebuilds (including stereo passes)
    // only read this state and never advance the random stream.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CameraRain : MaskableGraphic
    {
        private struct Drop
        {
            public Vector2 origin, travel;
            public float radius, age, lifetime;
        }

        private static readonly Vector2[] circle = UnitCircle();
        private static Vector2[] UnitCircle()
        {
            var result = new Vector2[16];
            for (int i=0; i<result.Length; i++)
            {
                float angle = i * Mathf.PI / 8f;
                result[i] = new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
            }
            return result;
        }

        private readonly Drop[] drops = new Drop[22];
        private readonly System.Random random = new System.Random();
        private float storm;
        private float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());

        public void Sample(float intensity)
        {
            if (intensity <= .055f)
            {
                storm = 0;
                enabled = false;
                return;
            }
            bool starting = storm == 0;
            storm = Mathf.Clamp01(intensity);
            enabled = true;
            if (!starting) return;
            for (int i = 0; i < drops.Length; i++) Spawn(ref drops[i], i < 8);
            SetVerticesDirty();
        }

        private void Spawn(ref Drop drop, bool first)
        {
            // The entire lens gets wet, including the scenery behind the instruments.
            float x = Range(.015f,.985f);
            float y = Range(.13f,.985f);
            bool heavy = random.NextDouble() < .14f * Mathf.InverseLerp(.35f,1f,storm);
            float size = Range(0,1);
            float flow = heavy ? 1f : Mathf.InverseLerp(.46f,1f,size);
            drop.origin = new Vector2(x,y);
            drop.radius = heavy ? Range(21f,28f) : (4f + 10f*size) * Mathf.Lerp(.8f,1f,storm);
            drop.lifetime = heavy ? Range(1.5f,2.8f) : Range(1.25f,3.8f);
            drop.age = first ? Range(.05f,.75f)*drop.lifetime :
                -Range(.04f, Mathf.Lerp(4.8f,.95f,storm));
            float travel = heavy ? Range(.23f,.39f) : Range(.09f,.21f) * flow;
            drop.travel = new Vector2(Range(-.10f,.10f)*travel,-travel);
        }

        private void Update()
        {
            if (storm <= 0f) return;
            for (int i = 0; i < drops.Length; i++)
            {
                drops[i].age += Time.deltaTime;
                if (drops[i].age >= drops[i].lifetime) Spawn(ref drops[i], false);
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            if (storm <= 0f) return;
            var r=rectTransform.rect;
            float unit=r.height/720;
            foreach (var drop in drops)
            {
                if (drop.age <= 0) continue;
                float age=drop.age/drop.lifetime;
                float glide=Mathf.InverseLerp(.16f,1f,age);
                Vector2 fall=drop.travel*(glide*glide);
                Vector2 uv=drop.origin+fall;
                float opacity=Mathf.Clamp01(age*18)*Mathf.Clamp01((1-age)*5)*storm;
                opacity*=Mathf.InverseLerp(.045f,.13f,uv.y);
                if (opacity <= 0f) continue;
                Vector2 centre=r.min+Vector2.Scale(uv,r.size);
                float radius=drop.radius*unit*Mathf.SmoothStep(.55f,1f,age*4);
                float stretch=1.04f-4.8f*fall.y;
                if (age<.15f && drop.travel.y<0)
                    Ring(m,centre,radius*(.7f+age*5),.86f,new Color(.75f,.89f,.94f,.55f*opacity*(1-age/.15f)),unit*1.4f);
                if (fall.y < -.008f)
                {
                    Vector2 trail=centre-Vector2.Scale(fall,r.size)*.55f;
                    int tail=m.currentVertCount;
                    m.AddVert(centre+Vector2.left*radius*.24f,new Color(.18f,.28f,.32f,.33f*opacity),Vector2.zero);
                    m.AddVert(centre+Vector2.right*radius*.21f,new Color(.80f,.90f,.91f,.39f*opacity),Vector2.zero);
                    m.AddVert(trail+Vector2.up*radius,new Color(.8f,.9f,.91f,0),Vector2.zero);
                    m.AddTriangle(tail,tail+1,tail+2);
                }
                DrawBead(m, centre, radius, stretch, opacity, fall.x);
            }
        }

        // Translucent meniscus with a broken highlight. Keep the scenery visible
        // through the centre instead of shading the whole bead like a solid ball.
        private static void DrawBead(VertexHelper mesh, Vector2 centre, float radius, float stretch,
            float opacity, float drift)
        {
            int first = mesh.currentVertCount;
            foreach (var n in circle)
            {
                float light = Vector2.Dot(n, new Vector2(-.6f,.8f));
                float highlight = Mathf.SmoothStep(0f,1f, Mathf.InverseLerp(.77f,1f,light));
                var tint = Color.Lerp(new Color(.10f,.19f,.24f), Color.white, highlight);
                tint.a = (.46f + .42f*highlight)*opacity;
                var offset = radius * new Vector2(n.x*(1-.14f*n.y) - drift*5f*n.y,
                    n.y * (n.y>0 ? stretch : 1f));
                var inner = Color.Lerp(new Color(.14f,.25f,.29f), Color.white, Mathf.Clamp01(-light));
                inner.a = (.045f + .32f*Mathf.Clamp01(-light))*opacity;
                mesh.AddVert(centre+offset*(.78f-.15f*highlight),inner,Vector2.zero);
                mesh.AddVert(centre+offset,tint,Vector2.zero);
            }
            JoinRim(mesh,first);
        }

        private static void Ring(VertexHelper mesh,Vector2 centre,float radius,float sy,Color color,float width)
        {
            int first = mesh.currentVertCount;
            foreach (var n in circle)
            {
                var v = new Vector2(n.x,sy*n.y);
                mesh.AddVert(centre+v*radius,color,Vector2.zero);
                mesh.AddVert(centre+v*(radius+width),color,Vector2.zero);
            }
            JoinRim(mesh,first);
        }

        private static void JoinRim(VertexHelper mesh,int first)
        {
            for (int i=0;i<circle.Length;i++)
            {
                int a=first+2*i,b=first+2*((i+1)%circle.Length);
                mesh.AddTriangle(a,a+1,b);
                mesh.AddTriangle(b,a+1,b+1);
            }
        }
    }
}
