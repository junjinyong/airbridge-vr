using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Mission
{
    /// <summary>Paints the overlap of the active yard's contact surface and the landing radius.</summary>
    internal sealed class MountainLandingArea
    {
        private const int Segments = 96;
        private readonly Mesh mesh;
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

            var vertices = new Vector3[Segments + 1];
            var colors = new Color32[vertices.Length];
            var triangles = new int[Segments * 3];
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
                vertices[i + 1] = renderer.transform.InverseTransformPoint(center + direction * edge + offset);
                colors[i + 1] = colors[0];
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % Segments + 1;
                triangles[i * 3 + 2] = i + 1;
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
