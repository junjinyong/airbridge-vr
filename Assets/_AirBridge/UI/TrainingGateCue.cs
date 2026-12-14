using AirBridge.Mission;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    // Project a bearing into the active eye's HUD, independent of aircraft steering.
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class TrainingGateCue : MaskableGraphic
    {
        private const float FadeSpeed = 9f;
        private RectTransform canvasRect;
        private RectTransform[] obstacles;
        private Vector2 lastDirection = Vector2.right;
        private float opacity;
        private bool outside;

        internal void Bind(RectTransform canvasRoot, params RectTransform[] avoid)
        {
            canvasRect = canvasRoot;
            obstacles = avoid;
            raycastTarget = false;
            enabled = false;
        }

        internal void Track(FlightMission flight, FlightQuestPresentation view)
        {
            var drill = flight.Training;
            if (flight.State != FlightState.Flying || drill == null || !drill.AtGate || drill.Observing)
            {
                outside = enabled = false;
                opacity = 0;
                return;
            }
            bool quest = view.IsQuest;
            var eye = quest ? view.questCamera : view.desktopCamera;
            Vector3 ray = eye.transform.InverseTransformDirection(drill.GateCenter - eye.transform.position).normalized;
            Vector2 half = canvasRect.rect.size * .5f;
            Vector2 limits = quest ? Vector2.Scale(half, new Vector2(.84f,.81f)) : half - Vector2.one * 32;
            // The tracked canvas is at fixed depth. Use its real angular span instead of the
            // desktop display's aspect ratio or either asymmetric stereo projection.
            float depth = Vector3.Dot(canvasRect.position - eye.transform.position, eye.transform.forward);
            var scale = canvasRect.lossyScale;
            var projection = eye.projectionMatrix;
            Vector2 focal = quest ? new Vector2(depth/scale.x,depth/scale.y)
                : new Vector2(half.x*projection.m00,half.y*projection.m11);
            Vector2 plane = Vector2.Scale(focal,new Vector2(ray.x,ray.y));
            var normalized = new Vector2(plane.x/limits.x,plane.y/limits.y);
            float radius = quest ? normalized.magnitude : Mathf.Max(Mathf.Abs(normalized.x),Mathf.Abs(normalized.y));
            outside = ray.z < 0 || radius > ray.z * (outside ? .88f : .99f);
            opacity = Mathf.MoveTowards(opacity, outside ? 1f : 0f, Time.unscaledDeltaTime * FadeSpeed);
            enabled = opacity > 0;
            if (!enabled) return;

            // Do not divide by a negative depth. Near directly behind, keep the last
            // approach side so small head movements cannot flip the arrow left/right.
            if (ray.z > -.997f && plane.sqrMagnitude > .01f) lastDirection = plane.normalized;
            Vector2 anchor = FindSpace(lastDirection,limits,quest);
            rectTransform.anchoredPosition = anchor;
            rectTransform.localRotation = Quaternion.Euler(0,0,Mathf.Atan2(lastDirection.y,lastDirection.x)*Mathf.Rad2Deg);
            canvasRenderer.SetAlpha(opacity);
        }

        private Vector2 FindSpace(Vector2 direction,Vector2 limits,bool quest)
        {
            var n = new Vector2(direction.x/limits.x,direction.y/limits.y);
            Vector2 border = direction / (quest ? n.magnitude : Mathf.Max(Mathf.Abs(n.x),Mathf.Abs(n.y)));
            // Keep the bearing. Move inwards only when the normal edge position is occupied.
            for (float d=border.magnitude; d>64; d-=10)
            {
                Vector2 point = direction * d;
                bool free = true;
                foreach (var obstacle in obstacles)
                {
                    if (!obstacle || !obstacle.gameObject.activeInHierarchy) continue;
                    var r = obstacle.rect;
                    r.xMin -= 24; r.xMax += 24; r.yMin -= 24; r.yMax += 24;
                    if (r.Contains(obstacle.InverseTransformPoint(canvasRect.TransformPoint(point))))
                    {
                        free = false;
                        break;
                    }
                }
                if (free) return point;
            }
            return border;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            // A compact two-tone chevron with a dark silhouette stays legible against sky and pines.
            void Wing(float sign, float tip, float back, float height, float notch, Color32 tint)
            {
                int first = mesh.currentVertCount;
                mesh.AddVert(new Vector2(tip,0),tint,Vector2.zero);
                mesh.AddVert(new Vector2(back,height*sign),tint,Vector2.zero);
                mesh.AddVert(new Vector2(notch,0),tint,Vector2.zero);
                mesh.AddTriangle(first,first+1,first+2);
            }
            Wing(1,22,-16,19,-8,new Color32(49,24,9,235));
            Wing(-1,22,-16,19,-8,new Color32(49,24,9,235));
            Wing(1,17,-12,15,-6,new Color32(255,192,72,255));
            Wing(-1,17,-12,15,-6,new Color32(255,121,15,255));
        }
    }
}
