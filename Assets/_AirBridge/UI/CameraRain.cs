using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // Baked-in positions are repeatable. The shaded rim, rivulet and early splash read in both eyes.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class CameraRain : MaskableGraphic
    {
        private static readonly Vector2[] Seeds={new(.13f,.76f),new(.22f,.56f),new(.30f,.82f),
            new(.75f,.70f),new(.84f,.54f),new(.89f,.83f),new(.78f,.32f),new(.23f,.34f),
            new(.38f,.66f),new(.64f,.58f),new(.58f,.84f),new(.42f,.29f)};
        private float storm, clock;
        public void Sample(float intensity)
        {
            enabled=intensity>.055f;
            if (!enabled) return;
            storm=intensity;
        }
        private void Update()
        {
            clock=Time.time;
            SetVerticesDirty();
        }
        protected override void OnPopulateMesh(VertexHelper m)
        {
            m.Clear();
            var r=rectTransform.rect; float unit=r.height/720;
            for (int i=0;i<Seeds.Length;i++)
            {
                float age=Mathf.Repeat(clock*(.33f+i*.009f)+i*.213f,1);
                float opacity=Mathf.Clamp01(age*18)*Mathf.Clamp01((1-age)*5)*storm;
                Vector2 fall=new Vector2(9,-51)*age*age*unit;
                var centre=r.min+Vector2.Scale(Seeds[i],r.size)+fall;
                float radius=(8+(i%4)*2.3f)*unit*(.72f+.28f*storm);
                float stretch=1.12f+age*.50f;
                if (age<.23f)
                    Ring(m,centre,radius*(.7f+age*5),.86f,new Color(.75f,.89f,.94f,.65f*opacity*(1-age/.23f)),unit*1.8f);
                Vector2 trail=centre-new Vector2(fall.x*.6f,fall.y*.70f);
                int tail=m.currentVertCount;
                m.AddVert(centre+Vector2.left*radius*.37f,new Color(.18f,.28f,.32f,.54f*opacity),Vector2.zero);
                m.AddVert(centre+Vector2.right*radius*.32f,new Color(.80f,.90f,.91f,.62f*opacity),Vector2.zero);
                m.AddVert(trail+Vector2.up*radius*1.5f,new Color(.8f,.9f,.91f,0),Vector2.zero);
                m.AddTriangle(tail,tail+1,tail+2);
                int first=m.currentVertCount;
                m.AddVert(centre,new Color(.55f,.70f,.73f,.19f*opacity),Vector2.zero);
                for (int j=0;j<16;j++)
                {
                    float a=j*Mathf.PI/8f;
                    var n=new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                    var edge=Vector2.Dot(n,new Vector2(-.6f,.8f))>.40f ? Color.white : new Color(.08f,.16f,.21f);
                    edge.a=.86f*opacity;
                    m.AddVert(centre+new Vector2(n.x,n.y*stretch)*radius,edge,Vector2.zero);
                }
                for(int j=0;j<16;j++)m.AddTriangle(first,first+1+j,first+1+(j+1)%16);
            }
        }
        private static void Ring(VertexHelper m,Vector2 c,float r,float sy,Color color,float width)
        {
            int first=m.currentVertCount;
            for(int i=0;i<16;i++)
            {
                float a=i*Mathf.PI/8; var v=new Vector2(Mathf.Cos(a),sy*Mathf.Sin(a));
                m.AddVert(c+v*r,color,Vector2.zero);m.AddVert(c+v*(r+width),color,Vector2.zero);
            }
            for(int i=0;i<16;i++){int a=first+2*i,b=first+2*((i+1)%16);m.AddTriangle(a,a+1,b);m.AddTriangle(b,a+1,b+1);}
        }
    }
}
