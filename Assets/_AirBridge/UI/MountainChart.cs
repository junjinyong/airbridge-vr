using AirBridge.Mission;
using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    /// <summary>North-up overlay on contours baked from the same terrain as the aircraft collider.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class MountainChart : MaskableGraphic
    {
        public MountainCourse course;
        private Vector2 Project(Vector3 p)
        {
            var box=rectTransform.rect;
            return new Vector2(box.xMin+box.width*Mathf.InverseLerp(-282,282,p.x),
                box.yMin+box.height*Mathf.InverseLerp(-335,285,p.z));
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (!course) return;
            var rect=rectTransform.rect;
            Vector2 center=Project(course.village.position);
            var radius=new Vector2(rect.width*course.searchRadius/564,rect.height*course.searchRadius/620);
            Color mint=new Color(.51f,.94f,.73f);
            for (int i=0;i<40;i++)
            {
                Vector2 Arc(int n) { float a=n*Mathf.PI/20;return center+Vector2.Scale(radius,new Vector2(Mathf.Cos(a),Mathf.Sin(a))); }
                Triangle(mesh,center,Arc(i),Arc(i+1),new Color(.49f,.91f,.7f,.18f));
                if (i%3!=0) Segment(mesh,Arc(i),Arc(i+1),1.5f,mint);
            }
            if (course.Guiding && course.guidance.positionCount > 1)
            {
                var guide = course.guidance;
                Vector2 last=Project(guide.GetPosition(0));
                for (int i = 1; i < guide.positionCount; i++)
                {
                    var next=Project(guide.GetPosition(i));
                    Segment(mesh,last,next,2.4f,new Color(1,.41f,.33f)); last=next;
                }
            }
            Vector2 pilot=Project(course.flight.transform.position);
            float yaw=course.flight.transform.eulerAngles.y*Mathf.Deg2Rad;
            var nose=new Vector2(Mathf.Sin(yaw),Mathf.Cos(yaw));
            var wing=new Vector2(nose.y,-nose.x);
            Triangle(mesh,pilot+nose*7,pilot-nose*4-wing*4.7f,pilot-nose*4+wing*4.7f,Color.white);
        }

        private static void Triangle(VertexHelper mesh,Vector2 a,Vector2 b,Vector2 c,Color color)
        {
            int i=mesh.currentVertCount;
            mesh.AddVert(a,color,Vector2.zero);mesh.AddVert(b,color,Vector2.zero);mesh.AddVert(c,color,Vector2.zero);
            mesh.AddTriangle(i,i+1,i+2);
        }
        private static void Segment(VertexHelper mesh,Vector2 a,Vector2 b,float width,Color color)
        {
            var n=Vector2.Perpendicular((b-a).normalized)*(width/2);
            Triangle(mesh,a-n,a+n,b+n,color);Triangle(mesh,a-n,b+n,b-n,color);
        }
    }
}
