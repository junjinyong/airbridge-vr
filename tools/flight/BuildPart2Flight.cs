using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirBridge.Drone;
using AirBridge.Environment.Geography;
using AirBridge.Mission;
using AirBridge.UI;
using AirBridge.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;

/// <summary>Explicit one-time authoring. Never overwrites a saved Part 2 scene or the observation demos.</summary>
public static class BuildPart2Flight
{
    public const string ScenePath="Assets/_AirBridge/Scenes/Part2Flight.unity";
    private const string Root="Assets/_AirBridge/Environment/Flight";
    private static Font font;
    public static string Build()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save open scenes first.");
        if(File.Exists(ScenePath))throw new InvalidOperationException("Part2Flight already exists; open it rather than regenerating.");
        Directory.CreateDirectory(Root+"/Materials");Directory.CreateDirectory(Root+"/Prefabs");AssetDatabase.Refresh();
        font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        EditorSceneManager.OpenScene("Assets/_AirBridge/Scenes/AssetReview.unity");
        var review=UnityEngine.Object.FindFirstObjectByType<AssetReviewController>();
        GameObject dronePrefab=MakeVisual(review.candidates[0].model,"FlightDroneVisual",1.4f,false);
        GameObject housePrefab=MakeVisual(review.candidates[2].model,"TrainingHouse",6f,true);
        GameObject patientPrefab=MakePatient(review.candidates[4].model);
        var mapScene=EditorSceneManager.OpenScene("Assets/_AirBridge/Scenes/GangwonMap.unity");
        if(!EditorSceneManager.SaveScene(mapScene,ScenePath,true))throw new IOException("Cannot copy map root.");
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var streamer=UnityEngine.Object.FindFirstObjectByType<MapTileStreamer>();
        var status=UnityEngine.Object.FindFirstObjectByType<MapSurveyStatus>();
        var heightfield=status.heightfield;
        UnityEngine.Object.DestroyImmediate(streamer.focus.gameObject);
        UnityEngine.Object.DestroyImmediate(status);
        streamer.gameObject.AddComponent<FlightMapColliders>();
        CreateTerrainCollision(heightfield);
        var ground=Mat("Forecourt",new Color(0.23f,0.27f,0.29f));
        var white=Mat("HospitalWhite",new Color(0.88f,0.91f,0.9f));
        var red=Mat("MedicalRed",new Color(0.85f,0.12f,0.12f));
        var blue=Mat("LandmarkBlue",new Color(0.06f,0.35f,0.85f));
        Vector3 from=new Vector3(-300,0,-650),to=new Vector3(-240,0,-450);
        from.y=SiteHeight(heightfield,from,18)+0.5f;to.y=SiteHeight(heightfield,to,13)+0.5f;
        var sites=new GameObject("Training sites (fictional, not surveyed hospital/patient locations)").transform;
        Box("Hospital forecourt",from-Vector3.up*1.5f,new Vector3(45,3,38),ground,sites);
        Box("Hospital exterior",from+new Vector3(-15,5,0),new Vector3(15,10,18),white,sites);
        Box("Emergency entrance",from+new Vector3(-6.8f,2,-2),new Vector3(2,4,7),blue,sites);
        for(int n=-1;n<=1;n++)Box("Hospital windows",from+new Vector3(-7.4f,6.4f,n*5),new Vector3(.1f,2.3f,3),blue,sites);
        Box("Hospital cross vertical",from+new Vector3(-6.4f,8,0),new Vector3(.2f,2.5f,.65f),red,sites);
        Box("Hospital cross horizontal",from+new Vector3(-6.4f,8,0),new Vector3(.2f,.65f,2.5f),red,sites);
        Label("TRAINING HOSPITAL",from+new Vector3(-15,11,-9.2f),1.2f,Color.white,sites);
        Collider launchPad=Pad("Hospital launch pad",from,Mat("LaunchPad",new Color(0.1f,.48f,.55f)),sites);
        for(int i=0;i<3;i++)PlaceHouse(housePrefab,from+new Vector3(-30+i*20,0,34),heightfield,sites);
        Box("Patient-side clearing",to-Vector3.up*1.5f,new Vector3(30,3,28),ground,sites);
        Collider destinationPad=Pad("Safe arrival pad",to,Mat("ArrivalPad",new Color(.14f,.65f,.29f)),sites);
        GameObject house=PlaceHouse(housePrefab,to+new Vector3(12,0,9),heightfield,sites);
        Bounds hb=BoundsOf(house);
        Box("Distinctive blue roof",new Vector3(hb.center.x,hb.max.y+.08f,hb.center.z),new Vector3(hb.size.x+.4f,.2f,hb.size.z+.4f),blue,sites);
        Label("BLUE-ROOF HOUSE",new Vector3(hb.center.x,hb.max.y+1,hb.min.z),.8f,Color.white,sites);
        Box("Destination beacon",to+new Vector3(5.5f,5,0),new Vector3(.18f,10,.18f),Mat("Beacon",new Color(.25f,1,.45f)),sites,false);
        var patient=(GameObject)PrefabUtility.InstantiatePrefab(patientPrefab);patient.transform.SetParent(sites,true);
        GroundAt(patient,to+new Vector3(9,.1f,-3));
        Label("PATIENT",to+new Vector3(9,1.8f,-4),.65f,new Color(1,.7f,.45f),sites);
        var launch=new GameObject("Hospital start pose").transform;launch.position=from+Vector3.up*.375f;
        launch.rotation=Quaternion.LookRotation(new Vector3(to.x-from.x,0,to.z-from.z));
        var destination=new GameObject("Arrival center").transform;destination.position=to+Vector3.up*.125f;
        var aircraft=new GameObject("Part 2 physical drone");aircraft.layer=2;
        aircraft.transform.SetPositionAndRotation(launch.position,launch.rotation);
        var rb=aircraft.AddComponent<Rigidbody>();rb.mass=1;rb.linearDamping=.08f;rb.angularDamping=.12f;
        rb.interpolation=RigidbodyInterpolation.Interpolate;rb.collisionDetectionMode=CollisionDetectionMode.ContinuousDynamic;rb.isKinematic=true;
        aircraft.AddComponent<BoxCollider>().size=new Vector3(1.4f,.4f,1.4f);
        var controller=aircraft.AddComponent<QuadcopterPid>();
        var mission=aircraft.AddComponent<FlightMission>();mission.controller=controller;mission.heightfield=heightfield;
        mission.launch=launch;mission.destination=destination;mission.destinationSurface=destinationPad;mission.landingRadius=3.5f;
        var visual=(GameObject)PrefabUtility.InstantiatePrefab(dronePrefab);visual.transform.SetParent(aircraft.transform,false);
        foreach(var t in visual.GetComponentsInChildren<Transform>(true))t.gameObject.layer=2;
        var cameraObject=new GameObject("Flight Camera (PC gimbal)",typeof(Camera),typeof(AudioListener));cameraObject.tag="MainCamera";
        var camera=cameraObject.GetComponent<Camera>();camera.fieldOfView=65;camera.nearClipPlane=.05f;camera.farClipPlane=2500;
        camera.backgroundColor=new Color(.5f,.7f,.86f);camera.clearFlags=CameraClearFlags.Skybox;
        var cameraView=cameraObject.AddComponent<FlightCamera>();cameraView.aircraft=aircraft.transform;cameraView.visual=visual;
        cameraObject.transform.SetPositionAndRotation(launch.position+launch.forward*.75f+Vector3.up*.15f,launch.rotation);
        var input=aircraft.AddComponent<FlightInput>();input.mission=mission;input.cameraView=cameraView;
        streamer.focus=aircraft.transform;
        CreateHud(mission,cameraView);
        new GameObject("EventSystem",typeof(EventSystem),typeof(InputSystemUIInputModule));
        var settings=EditorBuildSettings.scenes.ToList();
        if(!settings.Any(s=>s.path==ScenePath))settings.Add(new EditorBuildSettingsScene(ScenePath,true));
        EditorBuildSettings.scenes=settings.ToArray();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return $"{ScenePath}; route {Vector3.Distance(from,to):0}m; source heights {from.y:0.0}/{to.y:0.0}; patient is outside landing pad; saved.";
    }

    private static GameObject MakeVisual(GameObject source,string name,float size,bool useHeight)
    {
        string path=Root+"/Prefabs/"+name+".prefab";
        if(File.Exists(path))return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var wrapper=new GameObject(name);
        var model=UnityEngine.Object.Instantiate(source);model.name=source.name;model.SetActive(true);model.transform.SetParent(wrapper.transform,true);
        model.transform.position=Vector3.zero;
        Bounds b=BoundsOf(model);float span=useHeight?b.size.y:Mathf.Max(b.size.x,b.size.z);
        model.transform.localScale*=size/span;b=BoundsOf(model);
        model.transform.position-=useHeight?new Vector3(b.center.x,b.min.y,b.center.z):b.center;
        foreach(var collider in model.GetComponentsInChildren<Collider>())UnityEngine.Object.DestroyImmediate(collider);
        var prefab=PrefabUtility.SaveAsPrefabAsset(wrapper,path);UnityEngine.Object.DestroyImmediate(wrapper);return prefab;
    }
    private static GameObject MakePatient(GameObject source)
    {
        string path=Root+"/Prefabs/ClothedPatient.prefab";
        if(File.Exists(path))return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        var wrapper=new GameObject("Clothed patient (static supine pose)");
        var model=UnityEngine.Object.Instantiate(source);model.SetActive(true);model.transform.SetParent(wrapper.transform,true);model.transform.position=Vector3.zero;
        Bounds b=BoundsOf(model);model.transform.localScale*=1.8f/b.size.y;b=BoundsOf(model);
        model.transform.position-=new Vector3(b.center.x,b.min.y,b.center.z);
        var skin=model.GetComponentsInChildren<SkinnedMeshRenderer>().First(s=>s.name=="SuperHero_Male");
        var baked=new Mesh();skin.BakeMesh(baked);var vertices=baked.vertices;var normals=baked.normals;var weights=skin.sharedMesh.boneWeights;
        if(vertices.Length!=weights.Length)throw new InvalidOperationException("Clothing requires matching imported skin weights.");
        var upper=new List<int>();var lower=new List<int>();
        int Group(int i)
        {
            string bone=skin.bones[weights[i].boneIndex0].name.ToLowerInvariant();
            if(new[]{"head","neck","hand","finger","thumb","index","middle","ring","pinky"}.Any(bone.Contains))return 0;
            return new[]{"leg","thigh","calf","foot","toe","pelvis","hip"}.Any(bone.Contains)?2:1;
        }
        var triangles=baked.triangles;
        for(int i=0;i<triangles.Length;i+=3)
        {
            int a=Group(triangles[i]),c=Group(triangles[i+1]),d=Group(triangles[i+2]);
            if(a==0 || c==0 || d==0)continue;
            var list=a+c+d>=5?lower:upper;list.Add(triangles[i]);list.Add(triangles[i+1]);list.Add(triangles[i+2]);
        }
        for(int i=0;i<vertices.Length;i++)vertices[i]=wrapper.transform.InverseTransformPoint(skin.transform.TransformPoint(vertices[i])+skin.transform.TransformDirection(normals[i]).normalized*.008f);
        var cloth=new Mesh { name="Static patient shirt and trousers",vertices=vertices,subMeshCount=2 };
        cloth.SetTriangles(upper,0);cloth.SetTriangles(lower,1);cloth.RecalculateNormals();cloth.RecalculateBounds();
        AssetDatabase.CreateAsset(cloth,Root+"/PatientClothing.asset");UnityEngine.Object.DestroyImmediate(baked);
        var clothes=new GameObject("Shirt and trousers (bone-region mesh overlay)",typeof(MeshFilter),typeof(MeshRenderer));clothes.transform.SetParent(wrapper.transform,false);
        clothes.GetComponent<MeshFilter>().sharedMesh=cloth;
        clothes.GetComponent<MeshRenderer>().sharedMaterials=new[]{Mat("PatientShirt",new Color(.18f,.36f,.6f)),Mat("PatientTrousers",new Color(.08f,.12f,.2f))};
        wrapper.transform.rotation=Quaternion.Euler(90,0,0);GroundAt(wrapper,Vector3.zero);
        var prefab=PrefabUtility.SaveAsPrefabAsset(wrapper,path);UnityEngine.Object.DestroyImmediate(wrapper);return prefab;
    }
    private static void CreateTerrainCollision(MapHeightfield map)
    {
        string path=Root+"/TerrainCollision.asset";
        var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(mesh==null)
        {
            int n=map.resolution;var verts=new Vector3[n*n];var tris=new int[(n-1)*(n-1)*6];int k=0;
            for(int z=0;z<n;z++)for(int x=0;x<n;x++)verts[z*n+x]=new Vector3((x/(float)(n-1)-.5f)*map.size,map.heights[z*n+x],(z/(float)(n-1)-.5f)*map.size);
            for(int z=0;z<n-1;z++)for(int x=0;x<n-1;x++){int a=z*n+x;tris[k++]=a;tris[k++]=a+n;tris[k++]=a+1;tris[k++]=a+1;tris[k++]=a+n;tris[k++]=a+n+1;}
            mesh=new Mesh {name="129x129 DSM collision",vertices=verts,triangles=tris};mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);
        }
        new GameObject("Resident DSM terrain collision").AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    private static float SiteHeight(MapHeightfield map,Vector3 center,float half)
    { float y=map.Sample(center.x,center.z);for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++)y=Mathf.Max(y,map.Sample(center.x+x*half,center.z+z*half));return y; }
    private static Collider Pad(string name,Vector3 position,Material material,Transform parent)
    {
        var pad=Box(name,position,new Vector3(10,.25f,10),material,parent);
        var marking=Mat("PadMarking",Color.white);
        Box("Pad H left",position+new Vector3(-1,.14f,0),new Vector3(.3f,.02f,3),marking,parent,false);
        Box("Pad H right",position+new Vector3(1,.14f,0),new Vector3(.3f,.02f,3),marking,parent,false);
        Box("Pad H middle",position+new Vector3(0,.14f,0),new Vector3(2,.02f,.3f),marking,parent,false);
        return pad.GetComponent<Collider>();
    }
    private static GameObject PlaceHouse(GameObject prefab,Vector3 location,MapHeightfield map,Transform parent)
    {
        var go=(GameObject)PrefabUtility.InstantiatePrefab(prefab);go.transform.SetParent(parent,true);
        location.y=Mathf.Max(location.y,map.Sample(location.x,location.z));GroundAt(go,location);
        Bounds b=BoundsOf(go);var collider=go.AddComponent<BoxCollider>();collider.center=go.transform.InverseTransformPoint(b.center);collider.size=b.size;return go;
    }
    private static Bounds BoundsOf(GameObject go)
    { var renderers=go.GetComponentsInChildren<Renderer>(true);var b=renderers[0].bounds;foreach(var r in renderers)b.Encapsulate(r.bounds);return b; }
    private static void GroundAt(GameObject go,Vector3 position)
    { Bounds b=BoundsOf(go);go.transform.position+=position-new Vector3(b.center.x,b.min.y,b.center.z); }
    private static Material Mat(string name,Color color)
    {
        string path=Root+"/Materials/"+name+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(path);if(mat!=null)return mat;
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit")){name=name};mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",.2f);AssetDatabase.CreateAsset(mat,path);return mat;
    }
    private static GameObject Box(string name,Vector3 position,Vector3 scale,Material material,Transform parent,bool collision=true)
    { var box=GameObject.CreatePrimitive(PrimitiveType.Cube);box.name=name;box.transform.SetParent(parent,true);box.transform.position=position;box.transform.localScale=scale;box.GetComponent<Renderer>().sharedMaterial=material;if(!collision)UnityEngine.Object.DestroyImmediate(box.GetComponent<Collider>());return box; }
    private static void Label(string text,Vector3 position,float size,Color color,Transform parent)
    { var go=new GameObject(text);go.transform.SetParent(parent,true);go.transform.position=position;var t=go.AddComponent<TextMesh>();t.text=text;t.font=font;t.fontSize=64;t.characterSize=size/8;t.anchor=TextAnchor.MiddleCenter;t.color=color;go.GetComponent<MeshRenderer>().sharedMaterial=font.material; }
    private static RectTransform Rect(string name,Transform parent,Vector2 anchor,Vector2 pivot,Vector2 position,Vector2 size)
    { var go=new GameObject(name,typeof(RectTransform));var r=go.GetComponent<RectTransform>();r.SetParent(parent,false);r.anchorMin=r.anchorMax=anchor;r.pivot=pivot;r.anchoredPosition=position;r.sizeDelta=size;return r; }
    private static UnityEngine.UI.Text Text(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size,int fontSize,Color color)
    { var r=Rect(name,parent,anchor,anchor,position,size);var t=r.gameObject.AddComponent<UnityEngine.UI.Text>();t.font=font;t.fontSize=fontSize;t.color=color;t.raycastTarget=false;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;return t; }
    private static RectTransform Panel(string name,Transform parent,Vector2 anchor,Vector2 position,Vector2 size)
    { var r=Rect(name,parent,anchor,anchor,position,size);var image=r.gameObject.AddComponent<UnityEngine.UI.Image>();image.color=new Color(.025f,.055f,.085f,.88f);image.raycastTarget=false;return r; }
    private static void CreateHud(FlightMission mission,FlightCamera view)
    {
        var go=new GameObject("Part 2 flight HUD",typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler),typeof(UnityEngine.UI.GraphicRaycaster));
        var canvas=go.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;
        var scaler=go.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=.5f;
        var hud=go.AddComponent<FlightHud>();hud.mission=mission;hud.cameraView=view;
        Panel("Header",go.transform,new Vector2(.5f,1),new Vector2(0,0),new Vector2(1280,62));
        Text("Title",go.transform,new Vector2(0,1),new Vector2(18,-12),new Vector2(390,35),22,Color.white).text="AIRBRIDGE / FLIGHT TRAINING";
        hud.state=Text("MissionState",go.transform,new Vector2(1,1),new Vector2(-18,-16),new Vector2(660,28),19,Color.white);hud.state.alignment=TextAnchor.MiddleRight;
        var left=Panel("Telemetry panel",go.transform,new Vector2(0,1),new Vector2(16,-80),new Vector2(235,185));
        hud.telemetry=Text("Telemetry",left,new Vector2(0,1),new Vector2(14,-12),new Vector2(210,165),21,Color.white);
        var nav=Panel("Navigation panel",go.transform,new Vector2(.5f,1),new Vector2(0,-80),new Vector2(500,125));
        hud.navigation=Text("Navigation",nav,new Vector2(.5f,1),new Vector2(0,-10),new Vector2(475,110),18,new Color(.55f,1,.65f));hud.navigation.alignment=TextAnchor.UpperCenter;
        var help=Panel("Instructions panel",go.transform,new Vector2(1,0),new Vector2(-18,90),new Vector2(365,225));
        hud.instructions=Text("Instructions",help,new Vector2(0,1),new Vector2(14,-12),new Vector2(340,210),18,Color.white);
        var button=Rect("Flight action",go.transform,new Vector2(1,0),new Vector2(1,0),new Vector2(-18,36),new Vector2(365,46));
        button.gameObject.AddComponent<UnityEngine.UI.Image>().color=new Color(.08f,.4f,.45f);
        hud.actionButton=button.gameObject.AddComponent<UnityEngine.UI.Button>();hud.actionButton.targetGraphic=button.GetComponent<UnityEngine.UI.Image>();
        hud.buttonText=Text("Action label",button,new Vector2(.5f,.5f),Vector2.zero,new Vector2(350,40),21,Color.white);hud.buttonText.alignment=TextAnchor.MiddleCenter;
        Text("Credits",go.transform,new Vector2(0,0),new Vector2(14,5),new Vector2(1250,25),13,Color.white).text="Training prototype / uncalibrated physics | OSM contributors (ODbL) | Copernicus WorldDEM-30: DLR / Airbus, EU / ESA | Art: Innerscene, Kenney, Quaternius (CC0)";
    }
}
