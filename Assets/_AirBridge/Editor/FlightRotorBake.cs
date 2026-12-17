using System;
using System.Collections.Generic;
using System.Linq;
using AirBridge.Drone;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace AirBridge.Editor
{
    // Slice Unity's imported triangles, retaining the importer normals, winding and materials.
    // The original Innerscene OBJ and the preview scene are never modified.
    public static class FlightRotorBake
    {
        private const string Source = "Assets/_AirBridge/Environment/AssetPreview/ThirdParty/Innerscene/Drone.obj";
        private const string Prefab = "Assets/_AirBridge/Environment/Flight/Prefabs/FlightDroneVisual.prefab";
        private const string Output = "Assets/_AirBridge/Drone/Rotors";

        [MenuItem("AirBridge/Rescue Mission/Bake flight rotors")]
        public static void Bake()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Source).GetComponentInChildren<MeshFilter>().sharedMesh;
            if (!AssetDatabase.IsValidFolder(Output)) AssetDatabase.CreateFolder("Assets/_AirBridge/Drone","Rotors");
            var root = PrefabUtility.LoadPrefabContents(Prefab);
            try
            {
                var body = root.transform.Find("Innerscene drone/default");
                var renderer = body.GetComponent<MeshRenderer>();
                var mats = renderer.sharedMaterials;
                using var read = MeshUtility.AcquireReadOnlyMeshData(source);
                var data = read[0];
                using var points = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                using var normals = new NativeArray<Vector3>(data.vertexCount, Allocator.Temp);
                data.GetVertices(points);
                data.GetNormals(normals);
                if (data.subMeshCount != 9 || mats.Length != 9)
                    throw new InvalidOperationException("Check the imported Innerscene material slots before baking.");
                var triangles = new List<int>[5,9];
                for (int i=0;i<5;i++)
                    for (int j=0;j<9;j++) triangles[i,j]=new List<int>();
                for (int slot=0;slot<9;slot++)
                {
                    using var idx = new NativeArray<int>(data.GetSubMesh(slot).indexCount, Allocator.Temp);
                    data.GetIndices(idx,slot);
                    for (int t=0;t<idx.Length;t+=3)
                    {
                        Vector3 p = points[idx[t]];
                        // mat_8 contains only hubs. The eight blades share mat_1/4 with the
                        // frame but lie entirely above the bells (0.222 m) and away from GPS.
                        bool blade = (slot==1 || slot==4) && p.y>.232f && Mathf.Abs(p.x)>.08f;
                        int part = slot==8 || blade ? (p.x<0 ? 2:0) + (p.z<0 ? 1:0) : 4;
                        var dst = triangles[part,slot];
                        dst.Add(idx[t]); dst.Add(idx[t+1]); dst.Add(idx[t+2]);
                    }
                }

                // The OBJ is untextured and supplies no UVs. Copy only the referenced vertices.
                Mesh Piece(int part,Vector3 origin,int[] slots,string label)
                {
                    var map = new Dictionary<int,int>();
                    var positions = new List<Vector3>();
                    var shading = new List<Vector3>();
                    var sets = new List<int[]>();
                    foreach (int slot in slots)
                    {
                        int[] tris = triangles[part,slot].ToArray();
                        for (int j=0;j<tris.Length;j++)
                        {
                            int src=tris[j];
                            if (!map.TryGetValue(src,out int index))
                            {
                                index=positions.Count;
                                map.Add(src,index);
                                positions.Add(points[src]-origin);
                                shading.Add(normals[src]);
                            }
                            tris[j]=index;
                        }
                        sets.Add(tris);
                    }
                    var mesh = new Mesh { name=label, subMeshCount=sets.Count };
                    mesh.SetVertices(positions);
                    mesh.SetNormals(shading);
                    for (int i=0;i<sets.Count;i++) mesh.SetTriangles(sets[i],i);
                    return Store(mesh);
                }

                var rig = body.GetComponent<RotorVisuals>() ?? body.gameObject.AddComponent<RotorVisuals>();
                var tint = Store(new Material(Shader.Find("AirBridge/Field Signal")) {name="Blade sweep"});
                for (int i=0;i<4;i++)
                {
                    var hub = triangles[i,8];
                    var blades = triangles[i,4].Count>0 ? 4 : 1;
                    var indices = triangles[i,blades];
                    if (hub.Count==0 || indices.Count!=2*28*3 || triangles[i,5-blades].Count!=0)
                        throw new InvalidOperationException($"Rotor {i}: check hub and blade groups ({hub.Count}, {indices.Count}).");
                    var bounds = new Bounds(points[hub[0]],Vector3.zero);
                    foreach(int n in hub) bounds.Encapsulate(points[n]);
                    Vector3 center=bounds.center;
                    var rotor=Piece(i,center,new[]{blades,8},"Propeller "+(i+1));
                    var pivot=rig.pivots[i]=Child(body,rotor,new[]{mats[blades],mats[8]});
                    pivot.localPosition=center;
                    var tip=Vector3.zero;
                    foreach(int n in indices)
                    {
                        var offset=Vector3.ProjectOnPlane(points[n]-center,Vector3.up);
                        if (offset.sqrMagnitude>tip.sqrMagnitude) tip=offset;
                    }
                    float y=indices.Average(n=>points[n].y)-center.y;
                    var color=mats[blades].GetColor("_BaseColor");
                    var arc=Child(pivot,Sweep(i,tip,y,color),new[]{tint});
                    var trail=rig.trails[i]=arc.GetComponent<MeshRenderer>();
                    trail.receiveShadows=false;
                    trail.enabled=false;
                    Debug.Log($"Baked rotor {i} at {center:F4}, tip {tip:F4}, blade slot {blades}.");
                }
                body.GetComponent<MeshFilter>().sharedMesh=Piece(4,Vector3.zero,Enumerable.Range(0,9).ToArray(),"Airframe");
                PrefabUtility.SaveAsPrefabAsset(root,Prefab,out bool success);
                if (!success) throw new InvalidOperationException("Could not save flight visual.");
                AssetDatabase.SaveAssets();
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        private static Transform Child(Transform parent,Mesh mesh,Material[] materials)
        {
            var t=parent.Find(mesh.name);
            if (!t) t=new GameObject(mesh.name,typeof(MeshFilter),typeof(MeshRenderer)).transform;
            t.SetParent(parent,false);
            t.gameObject.layer=parent.gameObject.layer;
            t.GetComponent<MeshFilter>().sharedMesh=mesh;
            t.GetComponent<MeshRenderer>().sharedMaterials=materials;
            return t;
        }

        // Two tapered translucent arcs trailing the blades. Open sectors leave the terrain visible.
        private static Mesh Sweep(int i,Vector3 tip,float height,Color tint)
        {
            const int steps=16;
            var vertices=new Vector3[4*(steps+1)];
            var colors=new Color32[vertices.Length];
            var indices=new int[12*steps];
            int k=0;
            for (int side=0;side<2;side++)
                for (int j=0;j<=steps;j++)
                {
                    float t=(float)j/steps;
                    float angle=side*180 - RotorVisuals.Direction(i)*t*128;
                    Vector3 radial=Quaternion.AngleAxis(angle,Vector3.up)*tip;
                    int v=2*(side*(steps+1)+j);
                    vertices[v]=Vector3.up*height+radial*.13f;
                    vertices[v+1]=Vector3.up*height+radial;
                    tint.a=.34f*(1-t)*(1-t);
                    colors[v]=colors[v+1]=tint;
                    if (j==0) continue;
                    indices[k++]=v-2; indices[k++]=v; indices[k++]=v-1;
                    indices[k++]=v-1; indices[k++]=v; indices[k++]=v+1;
                }
            return Store(new Mesh {name="Sweep "+(i+1),vertices=vertices,colors32=colors,triangles=indices});
        }

        private static T Store<T>(T fresh) where T : UnityEngine.Object
        {
            string path=Output+"/"+fresh.name+(fresh is Mesh ? ".asset" : ".mat");
            var saved=AssetDatabase.LoadAssetAtPath<T>(path);
            if (!saved) { AssetDatabase.CreateAsset(fresh,path); return fresh; }
            EditorUtility.CopySerialized(fresh,saved);
            UnityEngine.Object.DestroyImmediate(fresh);
            EditorUtility.SetDirty(saved);
            return saved;
        }
    }
}
