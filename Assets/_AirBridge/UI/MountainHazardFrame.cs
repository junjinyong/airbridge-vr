using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    /// <summary>Draws the original projected contour, clipped to the available HUD area.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MountainHazardFrame : MaskableGraphic
    {
        private static readonly Color32 Border = new(251, 72, 60, 220);
        private static readonly Color32 Bracket = new(255, 85, 64, 255);
        private static readonly Color32 Shadow = new(23, 12, 12, 232);
        private readonly Vector3[] corners = new Vector3[8];
        private readonly Vector3[] projected = new Vector3[8];
        private Rect target, display;
        private RectTransform badge;

        public void SetBadge(string caption)
        {
            badge = PilotUi.Panel(transform, caption, PilotUi.BottomLeft, 0, 0, 93, 23, PilotUi.Dark);
            var label = PilotUi.Text(badge, "Hazard label", 8, 0, 81, 23, 15, Bracket, true);
            label.text = caption;
        }

        public void Track(Camera camera, Bounds[] parts, RectTransform hud, bool quest)
        {
            Vector2 margin = quest ? new Vector2(.085f,.105f) : new Vector2(.003f,.004f);
            display = Rect.MinMaxRect(margin.x,margin.y,1-margin.x,1-margin.y);
            Rect visible = default;
            Vector2 low = new(float.PositiveInfinity,float.PositiveInfinity);
            Vector2 high = new(float.NegativeInfinity,float.NegativeInfinity);
            if (parts != null)
                foreach (var part in parts)
                {
                    if (!TryProject(camera, part, hud, quest, out var minimum, out var maximum)) continue;
                    low = Vector2.Min(low,minimum);
                    high = Vector2.Max(high,maximum);
                    Rect portion = Clip(Rect.MinMaxRect(minimum.x,minimum.y,maximum.x,maximum.y), display);
                    if (portion.width <= 0 || portion.height <= 0) continue;
                    visible = visible.width > 0 ? Rect.MinMaxRect(Mathf.Min(visible.xMin,portion.xMin),Mathf.Min(visible.yMin,portion.yMin),
                        Mathf.Max(visible.xMax,portion.xMax), Mathf.Max(visible.yMax,portion.yMax)) : portion;
                }
            if (visible.width <= 0 || visible.height <= 0 || (quest && (visible.width < .033f || visible.height < .025f)))
            {
                gameObject.SetActive(false);
                return;
            }

            // Preserve original lines and corners. A clipped edge never gets a replacement side.
            target = Rect.MinMaxRect(low.x,low.y,high.x,high.y);
            gameObject.SetActive(true);
            Vector2 size = rectTransform.rect.size;
            if (badge)
            {
                float width = badge.sizeDelta.x, height = badge.sizeDelta.y;
                bool fits = visible.width*size.x >= width+8f && visible.height*size.y >= height+8f;
                badge.gameObject.SetActive(fits);
                if (fits) badge.anchoredPosition = new Vector2(visible.xMin*size.x+4f,visible.yMax*size.y-4f);
            }
            SetVerticesDirty();
        }

        private static Vector2 Project(Camera camera, RectTransform hud, bool quest, Vector3 world, Vector3 viewport)
        {
            if (!quest) return viewport;
            Vector3 eye = camera.transform.position;
            float depth = Vector3.Dot(hud.position-eye,camera.transform.forward);
            Vector3 onHud = hud.InverseTransformPoint(eye+(world-eye)*(depth/viewport.z));
            Rect rect = hud.rect;
            return new Vector2((onHud.x-rect.xMin)/rect.width, (onHud.y-rect.yMin)/rect.height);
        }

        private bool TryProject(Camera camera, Bounds hazard, RectTransform hud, bool quest, out Vector2 low, out Vector2 high)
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
                if (projected[i].z >= near) Include(Project(camera, hud, quest, corners[i], projected[i]));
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
                    var world = Vector3.Lerp(corners[i],corners[end],t);
                    Include(Project(camera, hud, quest, world, camera.WorldToViewportPoint(world)));
                }
            low = min;
            high = max;
            return min.x <= max.x;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect area = rectTransform.rect;
            float left = area.xMin+target.xMin*area.width, right = area.xMin+target.xMax*area.width;
            float bottom = area.yMin+target.yMin*area.height, top = area.yMin+target.yMax*area.height;
            Rect window = Rect.MinMaxRect(area.xMin+display.xMin*area.width,area.yMin+display.yMin*area.height,
                area.xMin+display.xMax*area.width,area.yMin+display.yMax*area.height);
            float arm = Mathf.Min(28f,Mathf.Min(right-left,top-bottom)*.33f);
            const float line = 2f, corner = 4f;
            Stroke(left,top-line,right,top,Border);
            Stroke(left,bottom,right,bottom+line,Border);
            Stroke(left,bottom,left+line,top,Border);
            Stroke(right-line,bottom,right,top,Border);
            Stroke(left,top-corner,left+arm,top,Bracket);
            Stroke(left,top-arm,left+corner,top,Bracket);
            Stroke(right-arm,bottom,right,bottom+corner,Bracket);
            Stroke(right-corner,bottom,right,bottom+arm,Bracket);

            void Stroke(float x0, float y0, float x1, float y1, Color32 tint)
            {
                Draw(Clip(Rect.MinMaxRect(x0-1,y0-1,x1+1,y1+1),window),Shadow);
                Draw(Clip(Rect.MinMaxRect(x0,y0,x1,y1),window),tint);
            }

            void Draw(Rect rect, Color32 tint)
            {
                if (rect.width > 0 && rect.height > 0) Quad(mesh,rect.xMin,rect.yMin,rect.xMax,rect.yMax,tint);
            }
        }

        private static Rect Clip(Rect rect, Rect window) => Rect.MinMaxRect(
            Mathf.Max(rect.xMin,window.xMin),Mathf.Max(rect.yMin,window.yMin),
            Mathf.Min(rect.xMax,window.xMax),Mathf.Min(rect.yMax,window.yMax));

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
