using System;
using System.Collections.Generic;
using AirBridge.Environment.Geography;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Editor
{
    [Serializable] public sealed class GeographicFeatures { public GeographicRoad[] roads; public GeographicBuilding[] buildings; }
    [Serializable] public sealed class GeographicPoint { public float x, z; public Vector2 Value => new Vector2(x, z); }
    [Serializable] public sealed class GeographicRoad { public long osmId; public GeographicPoint[] points; public float width; public bool water; }
    [Serializable] public sealed class GeographicBuilding { public long osmId; public GeographicPoint[] points; public float height; public bool inferredHeight; }

    /// <summary>Editor-only mesh baking. No GIS parsing or road/building generation runs on Quest.</summary>
    public static class GeographicMeshBuilder
    {
        private sealed class Builder
        {
            public readonly List<Vector3> vertices = new List<Vector3>();
            public readonly List<int> triangles = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int n = vertices.Count;
                vertices.AddRange(new[] { a, b, c, d });
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            public Mesh Finish(string name)
            {
                if (vertices.Count == 0) return null;
                var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(vertices); mesh.SetTriangles(triangles, 0);
                mesh.RecalculateNormals(); mesh.RecalculateBounds();
                return mesh;
            }
        }

        public static Mesh Terrain(MapHeightfield map, Rect bounds, int steps, string name)
        {
            var builder = new Builder();
            var normals = new List<Vector3>();
            float delta = bounds.width / steps;
            for (int z = 0; z <= steps; z++)
                for (int x = 0; x <= steps; x++)
                {
                    float px = bounds.xMin + x * delta, pz = bounds.yMin + z * delta;
                    builder.vertices.Add(new Vector3(px, map.Sample(px, pz), pz));
                    float h = map.size / (map.resolution - 1);
                    normals.Add(new Vector3(map.Sample(px - h, pz) - map.Sample(px + h, pz),
                        2 * h, map.Sample(px, pz - h) - map.Sample(px, pz + h)).normalized);
                }
            for (int z = 0; z < steps; z++)
                for (int x = 0; x < steps; x++)
                {
                    int a = z * (steps + 1) + x, b = a + steps + 1;
                    builder.triangles.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 });
                }
            // Short skirts cover small T-junction gaps between coarse and detailed samples.
            for (int edge = 0; edge < 4; edge++)
                for (int i = 0; i < steps; i++)
                {
                    int a, b;
                    if (edge == 0) { a = i; b = i + 1; }
                    else if (edge == 1) { a = i * (steps + 1) + steps; b = (i + 1) * (steps + 1) + steps; }
                    else if (edge == 2) { a = steps * (steps + 1) + steps - i; b = a - 1; }
                    else { a = (steps - i) * (steps + 1); b = a - (steps + 1); }
                    Vector3 va = builder.vertices[a], vb = builder.vertices[b];
                    builder.Quad(va, va + Vector3.down * 20, vb + Vector3.down * 20, vb);
                    normals.AddRange(new[] { normals[a], normals[a], normals[b], normals[b] });
                }
            var mesh = builder.Finish(name);
            mesh.SetNormals(normals);
            return mesh;
        }

        public static Mesh Roads(MapHeightfield map, GeographicRoad[] roads, Rect tile, bool water, string name)
        {
            var mesh = new Builder();
            foreach (var road in roads)
            {
                if (road.water != water) continue;
                Vector2 a = road.points[0].Value, b = road.points[1].Value;
                if (!Clip(ref a, ref b, tile)) continue;
                Vector2 direction = b - a;
                Vector2 normal = new Vector2(-direction.y, direction.x).normalized * (road.width / 2);
                int steps = Mathf.Max(1, Mathf.CeilToInt(direction.magnitude / 12f));
                for (int i = 0; i < steps; i++)
                {
                    Vector2 p = Vector2.Lerp(a, b, (float)i / steps), q = Vector2.Lerp(a, b, (float)(i + 1) / steps);
                    mesh.Quad(Surface(map, p + normal, 0.7f), Surface(map, q + normal, 0.7f),
                        Surface(map, q - normal, 0.7f), Surface(map, p - normal, 0.7f));
                }
            }
            return mesh.Finish(name);
        }

        public static Mesh Buildings(MapHeightfield map, GeographicBuilding[] buildings, Rect tile, string name, out int skipped)
        {
            var mesh = new Builder(); skipped = 0;
            foreach (var building in buildings)
            {
                var points = new List<Vector2>(); Vector2 center = Vector2.zero;
                foreach (var p in building.points) { points.Add(p.Value); center += p.Value; }
                center /= points.Count;
                if (!tile.Contains(center)) continue;
                var roof = Triangulate(points);
                if (roof == null) { skipped++; continue; }
                float top = float.MinValue;
                foreach (Vector2 p in points) top = Mathf.Max(top, map.Sample(p.x, p.y));
                top += building.height;
                int start = mesh.vertices.Count;
                foreach (Vector2 p in points) mesh.vertices.Add(new Vector3(p.x, top, p.y));
                foreach (int index in roof) mesh.triangles.Add(start + index);
                for (int i = 0; i < points.Count; i++)
                {
                    Vector2 a = points[i], b = points[(i + 1) % points.Count];
                    mesh.Quad(Surface(map, a, 0), new Vector3(a.x, top, a.y),
                        new Vector3(b.x, top, b.y), Surface(map, b, 0));
                }
            }
            return mesh.Finish(name);
        }

        private static Vector3 Surface(MapHeightfield map, Vector2 p, float offset) =>
            new Vector3(p.x, map.Sample(p.x, p.y) + offset, p.y);

        private static bool Clip(ref Vector2 a, ref Vector2 b, Rect box)
        {
            Vector2 d = b - a; float lo = 0, hi = 1;
            float[] ps = { -d.x, d.x, -d.y, d.y };
            float[] qs = { a.x - box.xMin, box.xMax - a.x, a.y - box.yMin, box.yMax - a.y };
            for (int i = 0; i < 4; i++)
            {
                if (Mathf.Abs(ps[i]) < 1e-6f) { if (qs[i] < 0) return false; }
                else if (ps[i] < 0) lo = Mathf.Max(lo, qs[i] / ps[i]);
                else hi = Mathf.Min(hi, qs[i] / ps[i]);
            }
            if (lo >= hi) return false;
            b = a + hi * d; a += lo * d;
            return true;
        }

        // Ear clipping supports simple concave footprints. Holes and multipolygon relations are not imported.
        private static List<int> Triangulate(List<Vector2> p)
        {
            var remaining = new List<int>(); var result = new List<int>();
            for (int i = 0; i < p.Count; i++) remaining.Add(i);
            while (remaining.Count > 2)
            {
                bool found = false;
                for (int i = 0; i < remaining.Count; i++)
                {
                    int a = remaining[(i + remaining.Count - 1) % remaining.Count], b = remaining[i], c = remaining[(i + 1) % remaining.Count];
                    if (Cross(p[b] - p[a], p[c] - p[b]) <= 0.00001f) continue;
                    bool contains = false;
                    foreach (int j in remaining)
                        if (j != a && j != b && j != c && Cross(p[b] - p[a], p[j] - p[a]) >= -0.00001f
                            && Cross(p[c] - p[b], p[j] - p[b]) >= -0.00001f && Cross(p[a] - p[c], p[j] - p[c]) >= -0.00001f)
                        { contains = true; break; }
                    if (contains) continue;
                    result.AddRange(new[] { a, c, b }); remaining.RemoveAt(i); found = true; break;
                }
                if (!found) return null;
            }
            return result;
        }
        private static float Cross(Vector2 a, Vector2 b) => a.x * b.y - a.y * b.x;
    }
}
