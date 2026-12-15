using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // Single translucent face with clipped corners. Vertex colours also work with the stereo HUD material.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class PilotPanel : MaskableGraphic
    {
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect r = rectTransform.rect;
            float cut = Mathf.Min(9, r.height * .16f);
            Vector2[] outline = {
                new(r.xMin, r.yMax), new(r.xMax-cut, r.yMax), new(r.xMax, r.yMax-cut),
                new(r.xMax, r.yMin), new(r.xMin+cut, r.yMin), new(r.xMin, r.yMin+cut)
            };
            mesh.AddVert(r.center, color, Vector2.zero);
            foreach (var point in outline) mesh.AddVert(point, color, Vector2.zero);
            for (int i=0; i<outline.Length; i++) mesh.AddTriangle(0,i+1,(i+1)%outline.Length+1);
        }
    }

    internal static class PilotUi
    {
        // One 5° pitch interval at the centre of the 2 m Quest HUD (800 * tan 5°).
        internal const float QuestPitchStep = 70f;
        // Leave half a step more room below the controls than below the side panels.
        // The recorded 1080p frame has about 100 pixels per step.
        internal const float QuestControlDrop = 1.5f * QuestPitchStep;
        internal const float QuestObjectiveCenterX = -286f;
        public static readonly Color Glass = new Color32(13,32,40,181);
        public static readonly Color Dark = new Color32(14,31,37,232);
        public static readonly Color White = new Color32(242,247,243,255);
        public static readonly Color Mint = new Color32(132,244,205,255);
        public static readonly Color Muted = new Color32(191,213,214,255);
        public static readonly Color Amber = new Color32(255,195,104,255);
        public static readonly Vector2 TopLeft = new(0,1);
        public static readonly Vector2 TopRight = new(1,1);
        public static readonly Vector2 BottomLeft = Vector2.zero;

        public static RectTransform Rect(Transform parent, string name, Vector2 anchor,
            float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name,typeof(RectTransform)).transform;
            rect.gameObject.layer = 5; // UI; excluded from the station's camera feed.
            rect.SetParent(parent,false);
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = TopLeft;
            rect.anchoredPosition = new Vector2(x,y);
            rect.sizeDelta = new Vector2(width,height);
            return rect;
        }

        public static RectTransform Panel(Transform parent, string name, Vector2 anchor,
            float x, float y, float width, float height, Color tint)
        {
            var rect = Rect(parent,name,anchor,x,y,width,height);
            var face = rect.gameObject.AddComponent<PilotPanel>();
            face.color = tint;
            face.raycastTarget = false;
            return rect;
        }

        public static Image Line(Transform parent, string name, float x,float y,float width,float height,Color tint)
        {
            var graphic = Rect(parent,name,TopLeft,x,y,width,height).gameObject.AddComponent<Image>();
            graphic.color = tint;
            graphic.raycastTarget = false;
            return graphic;
        }

        public static Text Text(Transform parent,string name,float x,float y,float width,float height,
            int size,Color color,bool bold=false)
        {
            var label = Rect(parent,name,TopLeft,x,y,width,height).gameObject.AddComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = size;
            label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            label.color = color;
            label.alignment = TextAnchor.MiddleLeft;
            label.raycastTarget = false;
            return label;
        }
    }
}
