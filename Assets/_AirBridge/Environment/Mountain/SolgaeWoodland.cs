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
        private const int Tiles = 10;
        public int ShrubCount { get; private set; }
        public int RockCount { get; private set; }
        public int TreeCount { get; private set; }

        internal void Populate(MapHeightfield terrain, Vector3[] route, Vector3 launch, float valleyZ, float bypassZ)
        {
            var material = Resources.Load<Material>("SolgaeCanopy");
            if (!material) { Debug.LogError("Missing SolgaeCanopy material."); return; }
            var sites=new WoodlandSites(terrain,route,launch,Tiles,valleyZ,bypassZ);
            sites.Protect(transform.parent?.Find("Mixed montane woodland"));
            sites.Protect(transform.parent?.Find("Obstacle woodland"));
            var stands=sites.Generate();
            var near = new Canopies();
            var far = new Canopies();
            float width = terrain.size/Tiles;
            for (int iz=0;iz<Tiles;iz++)
            for (int ix=0;ix<Tiles;ix++)
            {
                var corner = new Vector3(ix*width-terrain.size/2,0,iz*width-terrain.size/2);
                var stand=stands[iz*Tiles+ix];
                foreach (var tree in stand.trees)
                {
                    near.Add(tree,corner,true);
                    far.Add(tree,corner,false);
                }
                foreach (var shrub in stand.shrubs) near.Add(shrub,corner,true);
                foreach (var stone in stand.rocks) near.Rock(stone,corner);
                if (near.Empty) continue;
                TreeCount+=stand.trees.Count;
                ShrubCount+=stand.shrubs.Count;
                RockCount+=stand.rocks.Count;
                var patch = new GameObject($"Woodland {ix} {iz}",typeof(LODGroup));
                patch.transform.SetParent(transform,false);
                patch.transform.position = corner;
                var lod = patch.GetComponent<LODGroup>();
                var close = Draw(near,patch.transform,material,"Crowned trees");
                var levels=new LOD[far.Empty ? 1 : 2];
                levels[0]=new LOD(.55f,new[]{close});
                if (!far.Empty)
                    levels[1]=new LOD(.062f,new[]{Draw(far,patch.transform,material,"Ridge silhouettes")});
                lod.SetLODs(levels);
                lod.RecalculateBounds();
            }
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

            public void Add(WoodlandSites.Plant plant,Vector3 corner,bool top)
            {
                var up=plant.axis*.5f;
                var center=plant.foot-corner+up;
                var across=plant.across;
                var forward=Vector3.Cross(across,Vector3.up);
                int column=plant.column;
                Quad(center,across,up,column,0,plant.shrub);
                Quad(center,forward,up,column^1,0,plant.shrub);
                if (!top) return;
                // A folded cap follows the elevated pine canopy or the shorter elm crown.
                float baseFraction=plant.shrub ? .33f : column<2 ? .41f : .61f;
                Quad(plant.foot-corner+plant.axis*baseFraction,across*.82f,forward*.82f,
                    Mathf.Min(column,2),1,false,plant.axis*(.95f-baseFraction));
            }

            // A broken lip and two unequal shelves, in the same close draw as the trees.
            public void Rock(WoodlandSites.Stone stone,Vector3 corner)
            {
                int start=vertices.Count;
                var p=stone.center-corner;
                var a=stone.along;
                var b=stone.across;
                var up=Vector3.up*stone.height;
                float drop=b.magnitude*2.9f;
                void Point(Vector3 offset, float u, float v)
                {
                    vertices.Add(p+offset);
                    normals.Add((Vector3.up*.7f+offset.normalized).normalized);
                    uv.Add(new Vector2(.77f+u*.21f,.54f+v*.42f));
                }
                Point(-a-up*.9f,0,.50f);
                Point(-a*.59f-b-Vector3.up*drop,.23f,0);
                Point(a*.45f-b*1.12f-Vector3.up*drop,.78f,.02f);
                Point(a-up,.99f,.43f);
                Point(b, .5f,1);
                Point(-a*.55f-b*.23f+up*.51f,.27f,.54f);
                Point(a*.37f-b*.16f+up,.74f,.65f);
                Point(-a*.08f-b*.86f+up*.07f,.48f,.22f);
                void Face(int u,int v,int w)
                {
                    indices.Add(start+u); indices.Add(start+v); indices.Add(start+w);
                }
                Face(0,1,5); Face(1,7,5); Face(1,2,7); Face(2,6,7);
                Face(2,3,6); Face(3,4,6); Face(4,5,6); Face(4,0,5); Face(5,7,6);
            }

            private void Quad(Vector3 p,Vector3 a,Vector3 b,int column,int row,bool shrub,Vector3 peak=default)
            {
                // The trunks in the four side tiles originate at different x pixels.
                // Centre the crossing on bark and trim transparent sides to reduce overdraw.
                float mid=shrub || row==1 ? .5f : column switch {
                    0 => 129.5f/256, 1 => 127.5f/256, 2 => 110f/256, _ => 123f/256 };
                float halfSpan = row==1 ? .494f : .345f;
                a*=2*halfSpan;
                int i=vertices.Count;
                vertices.Add(p-a-b); vertices.Add(p+a-b); vertices.Add(p+a+b); vertices.Add(p-a+b);
                // Round the lighting over the crown instead of lighting the cards as flat walls.
                var side = a.normalized * .48f;
                var baseNormal = Vector3.up*.6f;
                normals.Add((baseNormal-side).normalized); normals.Add((baseNormal+side).normalized);
                normals.Add((Vector3.up+side).normalized); normals.Add((Vector3.up-side).normalized);
                const float inset=.006f;
                // Exclude the transparent border below each trunk. Shrub cards
                // start in the leafy part of the elm, without an exposed bole.
                float bottom=row==1 ? row+inset : shrub ? .54f : column==3 ? .07f : .019f;
                uv.Add(new Vector2((column+mid-halfSpan)/4,bottom/2));
                uv.Add(new Vector2((column+mid+halfSpan)/4,bottom/2));
                uv.Add(new Vector2((column+mid+halfSpan)/4,(row+1-inset)/2));
                uv.Add(new Vector2((column+mid-halfSpan)/4,(row+1-inset)/2));
                if (row == 0)
                {
                    indices.Add(i); indices.Add(i+2); indices.Add(i+1);
                    indices.Add(i); indices.Add(i+3); indices.Add(i+2);
                    return;
                }
                vertices.Add(p+peak);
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
