using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // The built-in HUD font has no reliable star glyph on Android.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class ChallengeStar : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            var r = rectTransform.rect;
            mesh.AddVert(r.center,color,Vector2.zero);
            for (int i=0; i<10; i++)
            {
                float angle = i*Mathf.PI*.2f;
                float radius=r.width*(i%2==0 ? .5f : .236f);
                mesh.AddVert(r.center+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*radius,color,Vector2.zero);
            }
            for (int i=0; i<10; i++) mesh.AddTriangle(0,i+1,(i+1)%10+1);
        }
    }
}
