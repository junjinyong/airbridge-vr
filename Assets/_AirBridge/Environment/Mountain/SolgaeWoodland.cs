using System.Collections.Generic;
using AirBridge.Environment.Geography;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Environment.Mountain
{
    /// <summary>Background groves only. The saved trees still own near-field trunk and crown collisions.</summary>
    public sealed class SolgaeWoodland : MonoBehaviour
    {
        private static readonly Vector2[] RoadPath={new(48,-600),new(20,-260),new(-24,-140),new(-45,-52),new(-19,35),
            new(25,118),new(5,168),new(40,195),new(120,230),new(140,340),new(164,600)};

        public static float RoadX(float z)
        {
            for(int i=1;i<RoadPath.Length;i++) if(z<=RoadPath[i].y)
                return Mathf.Lerp(RoadPath[i-1].x,RoadPath[i].x,Mathf.InverseLerp(RoadPath[i-1].y,RoadPath[i].y,z));
            return RoadPath[^1].x;
        }

        private readonly List<Mesh> meshes = new();
        private const int Tiles = 10, Cells = 16;
        public int TreeCount { get; private set; }

        internal void Populate(MapHeightfield terrain, Vector3[] route, Vector3 launch)
        {
            var material = Resources.Load<Material>("SolgaeCanopy");
            if (!material) { Debug.LogError("Missing SolgaeCanopy material."); return; }
            var random = new System.Random(119606);
            float Next() => (float)random.NextDouble();
            var near = new Canopies();
            var far = new Canopies();
            float width = terrain.size/Tiles;
            for (int iz=0;iz<Tiles;iz++)
            for (int ix=0;ix<Tiles;ix++)
            {
                var corner = new Vector3(ix*width-terrain.size/2,0,iz*width-terrain.size/2);
                for (int row=0;row<Cells;row++)
                for (int col=0;col<Cells;col++)
                {
                    float x = corner.x + (col+.1f+.8f*Next())*width/Cells;
                    float z = corner.z + (row+.1f+.8f*Next())*width/Cells;
                    if (Excluded(x,z,route,launch)) continue;
                    float ground = terrain.Sample(x,z);
                    // Continuous noise crosses patch boundaries. High ridges get denser evergreen stands.
                    float ridge = Mathf.InverseLerp(18,85,ground);
                    float grove = .72f*Mathf.PerlinNoise(23+x/64,40+z/69) + .28f*Mathf.PerlinNoise(17+x/22,51+z/25);
                    float density = Mathf.SmoothStep(.025f,.91f,Mathf.InverseLerp(.37f,.65f,grove+.06f*ridge));
                    if (Next()>density) continue;
                    float height = Mathf.Lerp(8,17,Next())*(.84f+.23f*density);
                    var foot = new Vector3(x,ground-.45f,z) - corner;
                    int species = (Next()<.55f+ridge*.36f ? 0 : 2) + random.Next(2);
                    Vector3 right = Quaternion.Euler(0,180*Next(),0)*Vector3.right;
                    near.Add(foot,height,right,species,true);
                    far.Add(foot,height,right,species,false);
                    TreeCount++;
                }
                if (near.Empty) continue;
                var patch = new GameObject($"Woodland {ix} {iz}",typeof(LODGroup));
                patch.transform.SetParent(transform,false);
                patch.transform.position = corner;
                var lod = patch.GetComponent<LODGroup>();
                var close = Draw(near,patch.transform,material,"Crowned trees");
                var distant = Draw(far,patch.transform,material,"Ridge silhouettes");
                lod.SetLODs(new[]{new LOD(.32f,new[]{close}),new LOD(.052f,new[]{distant})});
                lod.RecalculateBounds();
            }
        }

        private static bool Excluded(float x, float z, Vector3[] route, Vector3 launch)
        {
            // Includes the cultivated area from bake_landscape.py, outlying farms, pasture and both yards.
            if (x > -57 && x < 171 && z > 128 && z < 286) return true;
            if (Mathf.Abs(x-RoadX(z))<26f || (Mathf.Abs(x-launch.x)<43 && Mathf.Abs(z-launch.z)<46)) return true;
            // Keep the full width of both avoidance gates clear, even where the bypass leaves the road.
            for (int i=1;i<route.Length;i++)
            {
                var a = new Vector2(route[i-1].x,route[i-1].z);
                var delta = new Vector2(route[i].x,route[i].z)-a;
                var offset = new Vector2(x,z)-a;
                float t = Mathf.Clamp01(Vector2.Dot(offset,delta)/Mathf.Max(.01f,delta.sqrMagnitude));
                if ((offset-delta*t).sqrMagnitude < 38*38) return true;
            }
            return false;
        }

        private MeshRenderer Draw(Canopies source, Transform parent, Material material, string label)
        {
            var tile = new GameObject(label,typeof(MeshFilter),typeof(MeshRenderer));
            tile.transform.SetParent(parent,false);
            var mesh = source.Flush(label);
            meshes.Add(mesh);
            tile.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=tile.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.shadowCastingMode=ShadowCastingMode.Off;
            renderer.lightProbeUsage=LightProbeUsage.Off;
            renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            return renderer;
        }

        private void OnDestroy()
        {
            foreach (var mesh in meshes) Destroy(mesh);
        }

        private sealed class Canopies
        {
            private readonly List<Vector3> vertices = new(), normals = new();
            private readonly List<Vector2> uv = new();
            private readonly List<int> indices = new();
            public bool Empty => vertices.Count == 0;

            public void Add(Vector3 foot, float size, Vector3 right, int column, bool top)
            {
                var center = foot + Vector3.up*(size*.5f);
                var across = right*(size*.5f);
                var forward = Vector3.Cross(right,Vector3.up)*(size*.5f);
                var up = Vector3.up*(size*.5f);
                Quad(center,across,up,column,0);
                Quad(center,forward,up,column^1,0);
                if (top)
                {
                    // Fold the overhead view down the crown. A flat sheet cuts across the silhouette
                    // when the operator looks along a slope.
                    Quad(center-up*.46f,across*.88f,forward*.88f,column,1);
                }
            }

            private void Quad(Vector3 p,Vector3 a,Vector3 b,int column,int row)
            {
                int i=vertices.Count;
                vertices.Add(p-a-b); vertices.Add(p+a-b); vertices.Add(p+a+b); vertices.Add(p-a+b);
                // Round the lighting over the crown instead of lighting the cards as flat walls.
                var side = a.normalized * .48f;
                var baseNormal = Vector3.up*.6f;
                normals.Add((baseNormal-side).normalized); normals.Add((baseNormal+side).normalized);
                normals.Add((Vector3.up+side).normalized); normals.Add((Vector3.up-side).normalized);
                const float inset=.006f;
                uv.Add(new Vector2((column+inset)/4,(row+inset)/2));
                uv.Add(new Vector2((column+1-inset)/4,(row+inset)/2));
                uv.Add(new Vector2((column+1-inset)/4,(row+1-inset)/2));
                uv.Add(new Vector2((column+inset)/4,(row+1-inset)/2));
                if (row == 0)
                {
                    indices.Add(i); indices.Add(i+2); indices.Add(i+1);
                    indices.Add(i); indices.Add(i+3); indices.Add(i+2);
                    return;
                }
                vertices.Add(p+Vector3.up*(a.magnitude*1.43f));
                normals.Add(Vector3.up);
                uv.Add(new Vector2((column+.5f)/4,.75f));
                for (int j=0;j<4;j++)
                {
                    indices.Add(i+j); indices.Add(i+4); indices.Add(i+(j+1)%4);
                }
            }

            public Mesh Flush(string label)
            {
                var mesh = new Mesh { name=label };
                mesh.SetVertices(vertices); mesh.SetUVs(0,uv); mesh.SetNormals(normals);
                mesh.SetTriangles(indices,0);
                mesh.UploadMeshData(!Application.isEditor); // Editor tests inspect the generated clearance.
                vertices.Clear(); uv.Clear(); normals.Clear(); indices.Clear();
                return mesh;
            }
        }
    }
}
