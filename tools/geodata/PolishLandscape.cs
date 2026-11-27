using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirBridge.Editor;
using AirBridge.Environment.Geography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Explicit, repeatable Editor bake; never runs on import or in the player.
// Source coordinates/heights are unchanged. Vegetation/fields/extra homes are fictional scenery.
public static class PolishLandscape
{
    const string Geo="Assets/_AirBridge/Environment/Geography/InjeDemo";
    const string Art="Assets/_AirBridge/Environment/AssetPreview/ThirdParty/KenneySuburban";
    const string Output=Geo+"/Landscape";
    const string RootName="Training landscape (fictional vegetation and homes)";
    static readonly Vector2[] Groves={new(-400,-706),new(-370,-560),new(-398,-452),new(-343,-373),
        new(-273,-360),new(-170,-390),new(-143,-505),new(-155,-607),new(-220,-712),new(-380,-648)};
    static readonly Vector2[] Fields={new(-325,-480),new(-185,-550),new(-315,-397)};
    static readonly Rect HospitalWaterMask=new Rect(-331,-674,55,43);
    static MapHeightfield map;
    static GeographicFeatures features;
    static int trees,homes;

    public static object Apply()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        var original=SceneManager.GetActiveScene();
        if(original.path!=FlightBuild.ScenePath || original.isDirty || SceneManager.sceneCount!=1)
            throw new InvalidOperationException("Open the saved Part2Flight scene alone first.");
        Directory.CreateDirectory(Output); AssetDatabase.Refresh();
        map=AssetDatabase.LoadAssetAtPath<MapHeightfield>(Geo+"/Heightfield.asset");
        features=JsonUtility.FromJson<GeographicFeatures>(File.ReadAllText("data/processed/inje-demo/features.json"));
        var models=new[]{"tree-large","tree-small","building-type-b","building-type-c"};
        foreach(var name in models)
        {
            var importer=(ModelImporter)AssetImporter.GetAtPath(Art+"/"+name+".fbx");
            importer.isReadable=true; importer.importCameras=false; importer.importLights=false;
            importer.SaveAndReimport();
        }
        BakeGroundTexture();
        var material=AssetDatabase.LoadAssetAtPath<Material>(Geo+"/Terrain.mat");
        material.color=Color.white;
        material.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Output+"/GroundPalette.png"));
        material.SetFloat("_Smoothness",.05f); EditorUtility.SetDirty(material);
        var foliage=Lit("KenneyLandscape",Color.white);
        foliage.SetTexture("_BaseMap",AssetDatabase.LoadAssetAtPath<Texture2D>(Art+"/Textures/colormap.png"));
        foliage.SetFloat("_Cull",0);
        trees=0;homes=0;
        for(int z=0;z<4;z++)for(int x=0;x<4;x++)
        {
            Rect tile=new Rect(-1000+x*500,-1000+z*500,500,500);
            foreach(int steps in new[]{8,32})
            {
                string name=$"{(steps==8?"Coarse":"Detail")}_{x}_{z}";
                var mesh=GeographicMeshBuilder.Terrain(map,tile,steps,name);
                mesh.uv=mesh.vertices.Select(v=>new Vector2(v.x/map.size+.5f,v.z/map.size+.5f)).ToArray();
                SaveMesh(mesh,Geo+"/"+name+".asset");
            }
            foreach(bool water in new[]{false,true})
            {
                string name=$"{(water?"Water":"Roads")}_{x}_{z}";
                var mesh=Ribbons(tile,water,name);
                if(mesh!=null)SaveMesh(mesh,Geo+"/"+name+".asset");
            }
            // Only the two tiles intersecting the bounded training corridor gain extra objects.
            if(x!=1 || z>1)continue;
            var scene=EditorSceneManager.OpenScene($"{GangwonMapSetup.TileDirectory}/Inje_{x}_{z}.unity",OpenSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            try
            {
                var old=scene.GetRootGameObjects().FirstOrDefault(g=>g.name==RootName);
                if(old!=null)Object.DestroyImmediate(old);
                var root=new GameObject(RootName); SceneManager.MoveGameObjectToScene(root,scene);
                for(int i=0;i<Groves.Length;i++)if(tile.Contains(Groves[i]))BakeGrove(root.transform,i,foliage);
                var houses=new[]{new Vector2(-357,-620),new Vector2(-344,-593),new Vector2(-202,-477)};
                for(int i=0;i<houses.Length;i++)if(tile.Contains(houses[i]))BakeHome(root.transform,houses[i],i,foliage);
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Could not save landscape tile.");
            }
            finally{EditorSceneManager.CloseScene(scene,true);}
        }
        SceneManager.SetActiveScene(original); AssetDatabase.SaveAssets();
        // CopySerialized preserves GUIDs; force reimport also refreshes the loaded GPU vertex layout.
        foreach(string guid in AssetDatabase.FindAssets("t:Mesh",new[]{Geo}))
            AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(guid),ImportAssetOptions.ForceUpdate);
        RuralFlightSetup.Apply();
        return new {trees,homes,groves=Groves.Length,textureSize=1024,additionalTileScenes=2,
            scene=original.path,dirty=original.isDirty,sourceHeightsChanged=false};
    }

    static Material Lit(string name,Color color)
    {
        string path=Output+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat==null){mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(mat,path);}
        mat.color=color;mat.SetFloat("_Smoothness",.08f);EditorUtility.SetDirty(mat);return mat;
    }
    static void SaveMesh(Mesh mesh,string path)
    {
        var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(existing==null)AssetDatabase.CreateAsset(mesh,path);
        else{EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);mesh=existing;}
        mesh.UploadMeshData(true);
    }
    static float Ground(float x,float z)
    {
        float u=Mathf.Clamp01(x/map.size+.5f)*(map.resolution-1),v=Mathf.Clamp01(z/map.size+.5f)*(map.resolution-1);
        int c=Mathf.Min((int)u,map.resolution-2),r=Mathf.Min((int)v,map.resolution-2),i=r*map.resolution+c;
        u-=c;v-=r;var h=map.heights;
        return u+v<=1?h[i]+u*(h[i+1]-h[i])+v*(h[i+map.resolution]-h[i]):
            h[i+map.resolution+1]+(1-u)*(h[i+map.resolution]-h[i+map.resolution+1])+(1-v)*(h[i+1]-h[i+map.resolution+1]);
    }

    static void BakeGroundTexture()
    {
        const int n=1024;var pixels=new Color32[n*n];
        for(int z=0;z<n;z++)for(int x=0;x<n;x++)
        {
            float px=(x+.5f)/n*map.size-map.size/2,pz=(z+.5f)/n*map.size-map.size/2;
            float broad=Mathf.PerlinNoise(px*.006f+54,pz*.006f+72);
            float fine=Mathf.PerlinNoise(px*.042f+54,pz*.042f+72);
            Color c=Color.Lerp(new Color(.29f,.37f,.22f),new Color(.48f,.52f,.32f),broad);
            c*=.92f+fine*.16f;
            float slope=new Vector2(Ground(px+4,pz)-Ground(px-4,pz),Ground(px,pz+4)-Ground(px,pz-4)).magnitude/8;
            c=Color.Lerp(c,new Color(.48f,.46f,.38f),Mathf.SmoothStep(0,1,Mathf.InverseLerp(.35f,.85f,slope))*.65f);
            foreach(var grove in Groves)
                c=Color.Lerp(c,new Color(.23f,.30f,.18f),Mathf.Clamp01(1-Vector2.Distance(new Vector2(px,pz),grove)/43)*.7f);
            // Muted crop/earth patches: authored visual cues, not inferred land-use data.
            for(int i=0;i<Fields.Length;i++)
            {
                var d=new Vector2(Mathf.Abs(px-Fields[i].x)/24,Mathf.Abs(pz-Fields[i].y)/35);
                float edge=Mathf.Clamp01((1-Mathf.Max(d.x,d.y))*7);
                Color soil=i==1?new Color(.57f,.49f,.32f):new Color(.52f,.55f,.32f);
                float furrow=.95f+.05f*Mathf.Sin(px*2.1f+pz*.14f);
                c=Color.Lerp(c,soil*furrow,edge*.9f);
            }
            pixels[z*n+x]=c;
        }
        var tex=new Texture2D(n,n,TextureFormat.RGB24,false);tex.SetPixels32(pixels);tex.Apply();
        string path=Output+"/GroundPalette.png";File.WriteAllBytes(path,tex.EncodeToPNG());Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(path);
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.mipmapEnabled=true;importer.wrapMode=TextureWrapMode.Clamp;importer.maxTextureSize=n;
        importer.textureCompression=TextureImporterCompression.Compressed;
        importer.SetPlatformTextureSettings(new TextureImporterPlatformSettings{name="Android",overridden=true,maxTextureSize=n,format=TextureImporterFormat.ASTC_6x6});
        importer.SaveAndReimport();
    }

    static float DistanceToSegment(Vector2 p,Vector2 a,Vector2 b)
    {var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude)));}
    static bool Clear(Vector2 p)
    {
        if(DistanceToSegment(p,new Vector2(-300,-650),new Vector2(-240,-450))<14)return false;
        if(Vector2.Distance(p,new Vector2(-300,-650))<31 || Vector2.Distance(p,new Vector2(-240,-450))<29)return false;
        if(p.x>-374&&p.x<-275&&p.y>-635&&p.y<-583)return false;
        if(Vector2.Distance(p,new Vector2(-202,-477))<14)return false;
        foreach(var road in features.roads)
            if(DistanceToSegment(p,road.points[0].Value,road.points[1].Value)<road.width*.5f+5)return false;
        foreach(var b in features.buildings)
        {
            float minX=b.points.Min(v=>v.x)-5,maxX=b.points.Max(v=>v.x)+5,minZ=b.points.Min(v=>v.z)-5,maxZ=b.points.Max(v=>v.z)+5;
            if(p.x>minX&&p.x<maxX&&p.y>minZ&&p.y<maxZ)return false;
        }
        return true;
    }
    static void BakeGrove(Transform parent,int id,Material material)
    {
        var center=Groves[id];var group=new GameObject($"Grove {id:D2}");group.transform.SetParent(parent,false);
        group.transform.position=new Vector3(center.x,Ground(center.x,center.y),center.y);
        var random=new System.Random(4201+id);var parts=new List<CombineInstance>();int count=0;
        for(int t=0;t<24;t++)
        {
            float angle=(float)random.NextDouble()*Mathf.PI*2,radius=Mathf.Sqrt((float)random.NextDouble())*28;
            var p=center+new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius;
            if(!Clear(p))continue;
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+(t%3==0?"/tree-small.fbx":"/tree-large.fbx"));
            var tree=(GameObject)PrefabUtility.InstantiatePrefab(source);tree.transform.position=Vector3.zero;
            var bounds=BoundsOf(tree);float height=7+(float)random.NextDouble()*6;
            tree.transform.localScale*=height/bounds.size.y;tree.transform.rotation=Quaternion.Euler(0,(float)random.NextDouble()*360,0);
            bounds=BoundsOf(tree);tree.transform.position=new Vector3(p.x,Ground(p.x,p.y)-.10f-bounds.min.y,p.y);
            foreach(var filter in tree.GetComponentsInChildren<MeshFilter>())
                for(int sub=0;sub<filter.sharedMesh.subMeshCount;sub++)parts.Add(new CombineInstance{mesh=filter.sharedMesh,subMeshIndex=sub,transform=group.transform.worldToLocalMatrix*filter.transform.localToWorldMatrix});
            // Trunk-only approximation; leaf canopies remain visual, with a clear mission corridor.
            var trunk=new GameObject("Trunk collision");trunk.transform.SetParent(group.transform,true);
            trunk.transform.position=new Vector3(p.x,Ground(p.x,p.y)+height*.22f,p.y);
            var collider=trunk.AddComponent<BoxCollider>();collider.size=new Vector3(.5f,height*.44f,.5f);
            Object.DestroyImmediate(tree);count++;
        }
        if(parts.Count==0){Object.DestroyImmediate(group);return;}
        var mesh=new Mesh{name=$"Grove_{id:D2}",indexFormat=IndexFormat.UInt32};mesh.CombineMeshes(parts.ToArray(),true,true);
        string path=Output+"/"+mesh.name+".asset";SaveMesh(mesh,path);
        group.AddComponent<MeshFilter>().sharedMesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        var renderer=group.AddComponent<MeshRenderer>();renderer.sharedMaterial=material;
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        var lod=group.AddComponent<LODGroup>();lod.SetLODs(new[]{new LOD(.055f,new Renderer[]{renderer})});lod.RecalculateBounds();
        trees+=count;
    }
    static Bounds BoundsOf(GameObject go)
    {var renderers=go.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);return bounds;}
    static void BakeHome(Transform parent,Vector2 p,int id,Material material)
    {
        var source=AssetDatabase.LoadAssetAtPath<GameObject>(Art+(id%2==0?"/building-type-b.fbx":"/building-type-c.fbx"));
        var house=(GameObject)PrefabUtility.InstantiatePrefab(source);house.name=$"Training home {id} (fictional)";
        PrefabUtility.UnpackPrefabInstance(house,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        house.transform.SetParent(parent,false);house.transform.position=new Vector3(p.x,0,p.y);
        house.transform.localScale*=5.5f/BoundsOf(house).size.y;house.transform.rotation=Quaternion.Euler(0,id==2?140:180,0);
        foreach(var r in house.GetComponentsInChildren<Renderer>())
        {r.sharedMaterials=Enumerable.Repeat(material,r.sharedMaterials.Length).ToArray();r.shadowCastingMode=ShadowCastingMode.Off;}
        var footing=AssetDatabase.LoadAssetAtPath<Material>("Assets/_AirBridge/Environment/Flight/Materials/Forecourt.mat");
        FlightSitePlacement.FitBuilding(house,map,footing,"LandscapeHome"+id);
        var bounds=BoundsOf(house);
        // Axis-aligned child avoids rotating a world-space AABB twice.
        var block=new GameObject("Building collision");block.transform.SetParent(house.transform,true);
        block.transform.position=bounds.center;block.transform.rotation=Quaternion.identity;
        var collider=block.AddComponent<BoxCollider>();collider.size=new Vector3(bounds.size.x/block.transform.lossyScale.x,bounds.size.y/block.transform.lossyScale.y,bounds.size.z/block.transform.lossyScale.z);
        homes++;
    }

    // Clip each ribbon against exact DEM triangles, avoiding floating strips and terrain penetration.
    static Mesh Ribbons(Rect tile,bool water,string name)
    {
        var vertices=new List<Vector3>();var triangles=new List<int>();float step=map.size/(map.resolution-1);
        foreach(var road in features.roads)
        {
            if(road.water!=water)continue;
            Vector2 a=road.points[0].Value,b=road.points[1].Value,d=b-a,n=new Vector2(-d.y,d.x).normalized*road.width*.5f;
            var polygon=new List<Vector2>{a+n,b+n,b-n,a-n};
            float minX=Mathf.Max(tile.xMin,polygon.Min(p=>p.x)),maxX=Mathf.Min(tile.xMax,polygon.Max(p=>p.x));
            float minZ=Mathf.Max(tile.yMin,polygon.Min(p=>p.y)),maxZ=Mathf.Min(tile.yMax,polygon.Max(p=>p.y));
            if(minX>=maxX||minZ>=maxZ)continue;
            int x0=Mathf.Max(0,Mathf.FloorToInt((minX+map.size/2)/step)),x1=Mathf.Min(map.resolution-2,Mathf.FloorToInt((maxX+map.size/2)/step));
            int z0=Mathf.Max(0,Mathf.FloorToInt((minZ+map.size/2)/step)),z1=Mathf.Min(map.resolution-2,Mathf.FloorToInt((maxZ+map.size/2)/step));
            for(int z=z0;z<=z1;z++)for(int x=x0;x<=x1;x++)for(int half=0;half<2;half++)
            {
                var p=new Vector2(-map.size/2+x*step,-map.size/2+z*step);
                var corners=half==0?new[]{p,p+Vector2.right*step,p+Vector2.up*step}:
                    new[]{p+Vector2.right*step,p+Vector2.one*step,p+Vector2.up*step};
                var clipped=new List<Vector2>(polygon);
                for(int e=0;e<3;e++)clipped=Clip(clipped,corners[e],corners[(e+1)%3]);
                if(clipped.Count<3)continue;
                foreach(var piece in water?OutsideHospital(clipped):new List<List<Vector2>>{clipped})
                {
                    int start=vertices.Count;
                    // A small visual clearance avoids depth-buffer flicker when viewed from flight height.
                    foreach(var v in piece)vertices.Add(new Vector3(v.x,Ground(v.x,v.y)+(water?.10f:.12f),v.y));
                    // Polygon starts clockwise in X/Z; its winding faces upwards in Unity.
                    for(int i=1;i<piece.Count-1;i++)triangles.AddRange(new[]{start,start+i,start+i+1});
                }
            }
        }
        if(vertices.Count==0)return null;
        var mesh=new Mesh{name=name,indexFormat=IndexFormat.UInt32};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
    }
    static List<List<Vector2>> OutsideHospital(List<Vector2> polygon)
    {
        var r=HospitalWaterMask;var corners=new[]{new Vector2(r.xMin,r.yMin),new Vector2(r.xMax,r.yMin),new Vector2(r.xMax,r.yMax),new Vector2(r.xMin,r.yMax)};
        var result=new List<List<Vector2>>();var remaining=polygon;
        for(int i=0;i<4 && remaining.Count>=3;i++)
        {
            var a=corners[i];var b=corners[(i+1)%4];var outside=Clip(remaining,b,a);
            if(outside.Count>=3)result.Add(outside);
            remaining=Clip(remaining,a,b);
        }
        return result;
    }
    static List<Vector2> Clip(List<Vector2> input,Vector2 a,Vector2 b)
    {
        var result=new List<Vector2>();if(input.Count==0)return result;
        Vector2 d=b-a,previous=input[input.Count-1];float prev=Cross(d,previous-a);
        foreach(var current in input)
        {
            float side=Cross(d,current-a);
            if((side>=0)!=(prev>=0))result.Add(Vector2.LerpUnclamped(previous,current,prev/(prev-side)));
            if(side>=0)result.Add(current);previous=current;prev=side;
        }
        return result;
    }
    static float Cross(Vector2 a,Vector2 b)=>a.x*b.y-a.y*b.x;
}
