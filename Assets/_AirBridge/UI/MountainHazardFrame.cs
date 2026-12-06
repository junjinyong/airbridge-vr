using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    /// <summary>Projects a hazard volume and keeps its two corner brackets inside the viewing area.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MountainHazardFrame : MaskableGraphic
    {
        private static readonly Color32 Fill = new(251, 55, 45, 32);
        private static readonly Color32 Border = new(251, 72, 60, 147);
        private static readonly Color32 Bracket = new(255, 76, 63, 255);
        private readonly Vector3[] corners = new Vector3[8];
        private readonly Vector3[] projected = new Vector3[8];

        public void Track(Camera camera, Bounds hazard, Rect canvasRect, bool quest)
        {
            if (!TryProject(camera, hazard, out var low, out var high))
            {
                gameObject.SetActive(false);
                return;
            }

            Vector2 safeLow = quest ? new Vector2(.18f,.22f) : new Vector2(.07f,.12f);
            Vector2 safeHigh = Vector2.one - safeLow;
            Vector2 minimum = new Vector2(.04f,.05f);
            // A nearly or fully off-screen volume collapses to a small cue at the corresponding edge.
            Vector2 clippedLow = new(
                Mathf.Clamp(low.x, safeLow.x, safeHigh.x - minimum.x),
                Mathf.Clamp(low.y, safeLow.y, safeHigh.y - minimum.y));
            Vector2 clippedHigh = new(
                Mathf.Clamp(high.x, clippedLow.x + minimum.x, safeHigh.x),
                Mathf.Clamp(high.y, clippedLow.y + minimum.y, safeHigh.y));

            var corner = new Vector2(clippedLow.x,clippedHigh.y) - new Vector2(.5f,.5f);
            rectTransform.anchoredPosition = Vector2.Scale(corner,canvasRect.size);
            Vector2 size = Vector2.Scale(clippedHigh - clippedLow,canvasRect.size);
            if ((rectTransform.sizeDelta - size).sqrMagnitude > .01f) rectTransform.sizeDelta = size;
            gameObject.SetActive(true);
        }

        private bool TryProject(Camera camera, Bounds hazard, out Vector2 low, out Vector2 high)
        {
            Vector2 min = new(float.PositiveInfinity,float.PositiveInfinity);
            Vector2 max = new(float.NegativeInfinity,float.NegativeInfinity);
            Vector3 from = hazard.min;
            Vector3 to = hazard.max;
            float near = camera.nearClipPlane + .01f;
            void Include(Vector3 point)
            {
                min = Vector2.Min(min,point);
                max = Vector2.Max(max,point);
            }

            for (int i = 0; i < corners.Length; i++)
            {
                corners[i] = new Vector3((i & 1) == 0 ? from.x : to.x,
                    (i & 2) == 0 ? from.y : to.y, (i & 4) == 0 ? from.z : to.z);
                projected[i] = camera.WorldToViewportPoint(corners[i]);
                if (projected[i].z >= near) Include(projected[i]);
            }
            // A volume can span the camera plane. Clip its twelve edges before projecting.
            for (int i = 0; i < corners.Length; i++)
                for (int axis = 1; axis <= 4; axis <<= 1)
                {
                    if ((i & axis) != 0) continue;
                    int end = i | axis;
                    float a = projected[i].z, b = projected[end].z;
                    if ((a < near) == (b < near)) continue;
                    float t = (near - a) / (b - a);
                    Include(camera.WorldToViewportPoint(Vector3.Lerp(corners[i],corners[end],t)));
                }
            low = min;
            high = max;
            return min.x <= max.x;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            float left = area.xMin, right = area.xMax, bottom = area.yMin, top = area.yMax;
            const float line = 1.1f, corner = 3f;
            float arm = Mathf.Min(24f,Mathf.Min(area.width,area.height) * .36f);
            Quad(mesh,left,bottom,right,top,Fill);
            Quad(mesh,left,top-line,right,top,Border);
            Quad(mesh,left,bottom,right,bottom+line,Border);
            Quad(mesh,left,bottom,left+line,top,Border);
            Quad(mesh,right-line,bottom,right,top,Border);
            Quad(mesh,left,top-corner,left+arm,top,Bracket);
            Quad(mesh,left,top-arm,left+corner,top,Bracket);
            Quad(mesh,right-arm,bottom,right,bottom+corner,Bracket);
            Quad(mesh,right-corner,bottom,right,bottom+arm,Bracket);
        }

        private static void Quad(VertexHelper mesh, float left, float bottom, float right, float top, Color32 color)
        {
            int first = mesh.currentVertCount;
            mesh.AddVert(new Vector3(left,bottom),color,Vector2.zero);
            mesh.AddVert(new Vector3(left,top),color,Vector2.zero);
            mesh.AddVert(new Vector3(right,top),color,Vector2.zero);
            mesh.AddVert(new Vector3(right,bottom),color,Vector2.zero);
            mesh.AddTriangle(first,first+1,first+2);
            mesh.AddTriangle(first,first+2,first+3);
        }
    }
}
