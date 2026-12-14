using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Mission
{
    /// <summary>Paints the overlap of the active yard's contact surface and the landing radius.</summary>
    internal sealed class MountainLandingArea
    {
        private const int Segments = 96;
        private readonly Mesh mesh;
        private readonly Color32[] colors = new Color32[Segments * 2 + 1];
        private readonly MeshRenderer renderer;
        private Collider surface;
        private Transform target;
        private float radius;

        public MountainLandingArea(Transform parent, Material material)
        {
            var marker = new GameObject("Accepted landing area", typeof(MeshFilter), typeof(MeshRenderer));
            marker.transform.SetParent(parent, false);
            mesh = new Mesh { name = "Landing area highlight" };
            marker.GetComponent<MeshFilter>().sharedMesh = mesh;
            renderer = marker.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            Hide();
        }

        public void Show(FlightMission flight)
        {
            if (surface != flight.destinationSurface || target != flight.destination || radius != flight.landingRadius)
            {
                surface = flight.destinationSurface;
                target = flight.destination;
                radius = flight.landingRadius;
                mesh.Clear();
                if (surface is BoxCollider box && target && radius > 0f)
                    Draw(box, target.position);
            }
            renderer.enabled = mesh.vertexCount != 0;
            if (!renderer.enabled) return;
            // Only fade close to this yard, never in response to a hill en route.
            var distance = Vector3.Distance(flight.transform.position, target.position);
            float clearance = flight.transform.position.y - target.position.y;
            float approach = Mathf.Max(clearance, distance - radius);
            byte alpha = (byte)Mathf.RoundToInt(Mathf.SmoothStep(13, 96, Mathf.InverseLerp(.35f, 6f, approach)));
            if (colors[0].a == alpha) return;
            for (int i = 0; i <= Segments; i++) colors[i].a = alpha;
            mesh.colors32 = colors;
        }

        public void Hide() => renderer.enabled = false;

        public void DestroyMesh() => Object.Destroy(mesh);

        private void Draw(BoxCollider box, Vector3 landingCenter)
        {
            var pose = box.transform;
            Vector3 half = box.size * .5f;
            Vector3 up = pose.up;
            if (up.y <= .01f) return;
            Vector3 top = pose.TransformPoint(box.center + Vector3.up * half.y);
            Vector3 center = landingCenter + Vector3.up * (Vector3.Dot(top - landingCenter, up) / up.y);
            Vector3 localCenter = pose.InverseTransformPoint(center) - box.center;
            if (Mathf.Abs(localCenter.x) > half.x || Mathf.Abs(localCenter.z) > half.z) return;

            var vertices = new Vector3[colors.Length];
            var triangles = new int[Segments * 9];
            Vector3 offset = up * .018f;
            vertices[0] = renderer.transform.InverseTransformPoint(center + offset);
            colors[0] = new Color32(222, 45, 32, 96);
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * (2f * Mathf.PI / Segments);
                Vector3 direction = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                // Preserve the horizontal distance used by FlightMission on a sloped pad.
                direction.y = -Vector3.Dot(direction, up) / up.y;
                Vector3 localDirection = pose.InverseTransformVector(direction);
                float edgeX = BoxEdgeDistance(localCenter.x, localDirection.x, half.x);
                float edgeZ = BoxEdgeDistance(localCenter.z, localDirection.z, half.z);
                float edge = Mathf.Min(radius, Mathf.Min(edgeX, edgeZ));
                int inner = i + 1, next = (i + 1) % Segments + 1;
                int outer = inner + Segments;
                vertices[inner] = renderer.transform.InverseTransformPoint(center + direction * Mathf.Max(0, edge - .19f) + offset);
                vertices[outer] = renderer.transform.InverseTransformPoint(center + direction * edge + offset);
                colors[inner] = colors[0];
                colors[outer] = new Color32(250, 65, 43, 203);
                int j = i * 9;
                triangles[j++] = 0; triangles[j++] = next; triangles[j++] = inner;
                triangles[j++] = inner; triangles[j++] = next; triangles[j++] = outer;
                triangles[j++] = outer; triangles[j++] = next; triangles[j] = next + Segments;
            }
            mesh.vertices = vertices;
            mesh.colors32 = colors;
            mesh.triangles = triangles;
            mesh.RecalculateBounds();
        }

        private static float BoxEdgeDistance(float center, float direction, float extent)
        {
            if (Mathf.Abs(direction) < .00001f) return float.PositiveInfinity;
            return (Mathf.Sign(direction) * extent - center) / direction;
        }
    }
}
