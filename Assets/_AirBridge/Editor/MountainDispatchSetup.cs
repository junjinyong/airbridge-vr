using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirBridge.Environment.Geography;
using AirBridge.Mission;
using AirBridge.UI;
using AirBridge.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirBridge.Editor
{
    /// <summary>Explicit scene authoring. Rebuild the exhibition scene from the shared flight rig and art sources.</summary>
    public static partial class MountainDispatchSetup
    {
        private const float CenterZ = -305f, PadZ = -285f, ApronZ = PadZ - CenterZ;
        private const string Art = "Assets/_AirBridge/Environment/Mountain/";
        private const string Rural = "Assets/_AirBridge/Environment/Rural/";
        private const string Flight = "Assets/_AirBridge/Environment/Flight/";
        public const string PracticeScene = "Assets/_AirBridge/Scenes/RescuePractice.unity";
        private static Material timber, redRoof, slate, gravel, steel, plaster, glass, asphalt, paint, lamp;
        private static MapHeightfield terrain;

        [MenuItem("AirBridge/Rescue Mission/Rebuild Mountain Course")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0,SceneManager.sceneCount)
                .Any(i=>SceneManager.GetSceneAt(i).isDirty))
                throw new InvalidOperationException("Save open scenes and stop Play before rebuilding the authored course.");
            MakePracticeScene();
            // Save a copy before authoring. Opening the copy preserves the independent Part 2 scene.
            var basis=EditorSceneManager.OpenScene(FlightBuild.ScenePath);
            if (!EditorSceneManager.SaveScene(basis,FlightBuild.RescueScenePath,true)) throw new IOException("Cannot copy the flight rig");
            var scene=EditorSceneManager.OpenScene(FlightBuild.RescueScenePath);
            var scenario=Object.FindFirstObjectByType<RescueScenario>();
            var flight=Object.FindFirstObjectByType<FlightMission>();
            var player=Object.FindFirstObjectByType<GroundRescuePlayer>();
            var presentation=Object.FindFirstObjectByType<FlightQuestPresentation>();
            var oldHud=Object.FindFirstObjectByType<FlightHud>();
            var serialized=new SerializedObject(scenario);
            Transform ObjectRef(string key)=>(Transform)serialized.FindProperty(key).objectReferenceValue;
            Transform phoneDesk=ObjectRef("phone").parent, station=ObjectRef("station");
            Transform spawn=ObjectRef("hospitalSpawn");
            var supplies=serialized.FindProperty("supplies");
            GameObject Supply(int i,string property)=>(GameObject)supplies.GetArrayElementAtIndex(i).FindPropertyRelative(property).objectReferenceValue;
            var aed=Supply(0,"shelfItem");var blanket=Supply(2,"shelfItem");
            var oldSites=flight.launch.parent.parent;
            void Unpack(Transform item)
            {
                var root=PrefabUtility.GetOutermostPrefabInstanceRoot(item.gameObject);
                if(root) PrefabUtility.UnpackPrefabInstance(root,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
            }
            foreach(var thing in new[]{phoneDesk,station,aed.transform,blanket.transform,spawn,flight.launch})Unpack(thing);
            var world=new GameObject("Solgae mountain pass").transform;
            var course=world.gameObject.AddComponent<MountainCourse>();
            course.scenario=scenario;course.flight=flight;course.aircraftHull=flight.GetComponent<Collider>();
            course.briefing=Asset<TextAsset>("Order.json");
            serialized.FindProperty("mountain").objectReferenceValue=course;
            CreateMaterials();
            terrain=MakeTerrain(world);
            flight.heightfield=terrain;
            var center=BuildCenter(world);
            void Move(Transform item,Vector3 pos,float yaw)
            {
                item.SetParent(center,false);
                item.SetPositionAndRotation(pos,Quaternion.Euler(0,yaw,0));
            }
            float floor=Ground(0,CenterZ)+.08f;
            Move(phoneDesk,new Vector3(-3.8f,floor,CenterZ-2.5f),-132);
            Move(station,new Vector3(4.3f,floor,CenterZ+1.9f),0);
            Move(spawn,new Vector3(-1.4f,floor+.05f,CenterZ-.45f),-132);
            Move(flight.launch,new Vector3(0,Ground(0,PadZ)+.29f,PadZ),0);
            Move(aed.transform,new Vector3(-4.97f,floor+1.09f,CenterZ+3.15f),25);
            Move(blanket.transform,new Vector3(-2.66f,floor+1.09f,CenterZ+3.15f),0);
            var pouch=Parcel(center,true);
            pouch.transform.position=new Vector3(-3.82f,floor+1.18f,CenterZ+3.15f);
            var held=Parcel(player.transform,false);held.SetActive(false);
            var entry=supplies.GetArrayElementAtIndex(1);
            entry.FindPropertyRelative("id").stringValue="medicine";
            entry.FindPropertyRelative("label").stringValue="sealed medicine kit";
            entry.FindPropertyRelative("shelfItem").objectReferenceValue=pouch;
            entry.FindPropertyRelative("carriedItem").objectReferenceValue=held;
            course.loadedParcel=Parcel(flight.transform,false);
            course.loadedParcel.transform.localPosition=new Vector3(0,.18f,-.12f);
            course.loadedParcel.SetActive(false);

            var village=BuildVillage(world,course);
            var sites=serialized.FindProperty("arrivals");sites.arraySize=1;
            var site=sites.GetArrayElementAtIndex(0);
            site.FindPropertyRelative("id").stringValue="pass";
            site.FindPropertyRelative("root").objectReferenceValue=village.gameObject;
            foreach(var pair in new Dictionary<string,Object>{{"destination",flight.destination},{"surface",flight.destinationSurface},
                {"playerApproach",course.doorway},{"caller",course.resident.transform},{"receiver",null},{"dropOff",null}})
                site.FindPropertyRelative(pair.Key).objectReferenceValue=pair.Value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            flight.transform.SetPositionAndRotation(flight.launch.position,flight.launch.rotation);
            flight.maximumLandingImpact=1.95f;flight.landingSpeed=.65f;flight.landingRadius=4.25f;flight.timeLimitSeconds=260;
            flight.loadedItems=new[]{"Sealed medicine kit"};
            // Remove the geographic training environment and previous landing sites from this copy only.
            var streamer=Object.FindFirstObjectByType<MapTileStreamer>();
            foreach(var t in streamer.tiles) if(t.background) Object.DestroyImmediate(t.background);
            Object.DestroyImmediate(streamer.gameObject);
            Object.DestroyImmediate(GameObject.Find("Resident DSM terrain collision"));
            Object.DestroyImmediate(oldSites.gameObject);
            var alternate=scenario.transform.Find("Alternate rescue sites");if(alternate)Object.DestroyImmediate(alternate.gameObject);
            Object.DestroyImmediate(oldHud);
            foreach(Transform child in presentation.hud.transform.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
            BuildLandscape(world);
            BuildHazards(world,course);
            SetWeatherArt(course);
            BuildControls(world,player,presentation);
            DressOperatorCourse(course, false);
            var hud=presentation.hud.gameObject.AddComponent<MountainHud>();
            hud.course=course;hud.player=player;hud.presentation=presentation;hud.chartTexture=Asset<Texture2D>("ValleyChart.png");
            hud.radioFace=AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_AirBridge/UI/PilotRadio.png");
            var scaler=presentation.hud.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1280,720);scaler.matchWidthOrHeight=1;
            var sun=Object.FindFirstObjectByType<Light>();
            sun.transform.rotation=Quaternion.Euler(39,-42,0);sun.color=new Color(1,.92f,.80f);sun.intensity=1.17f;
            var sky=Asset<Material>("Mountain sky.mat");
            if(!sky){sky=new Material(Shader.Find("Skybox/Panoramic"));AssetDatabase.CreateAsset(sky,Art+"Mountain sky.mat");}
            sky.SetTexture("_MainTex",Asset<Texture>("MountainSky.hdr"));sky.SetFloat("_Exposure",.84f);
            sky.SetFloat("_Rotation",68);RenderSettings.skybox=sky;EditorUtility.SetDirty(sky);
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.66f,.75f,.83f);
            RenderSettings.ambientEquatorColor=new Color(.51f,.57f,.59f);RenderSettings.ambientGroundColor=new Color(.37f,.35f,.29f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.00155f;
            RenderSettings.fogColor=new Color(.63f,.73f,.76f);
            presentation.desktopCamera.farClipPlane=presentation.questCamera.farClipPlane=1500;
            EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new IOException("Cannot save the mountain scene");
            AssetDatabase.SaveAssets();
        }

        private static void MakePracticeScene()
        {
            if (!File.Exists(PracticeScene))
            {
                var old=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                new GameObject("Rescue practice entry").AddComponent<RescueMissionEntry>();
                if(!EditorSceneManager.SaveScene(old,PracticeScene))throw new IOException(PracticeScene);
            }
            if(!EditorBuildSettings.scenes.Any(s=>s.path==PracticeScene))
                EditorBuildSettings.scenes=EditorBuildSettings.scenes.Append(new EditorBuildSettingsScene(PracticeScene,true)).ToArray();
        }

        private static T Asset<T>(string name) where T:Object => AssetDatabase.LoadAssetAtPath<T>(Art+name);
        private static Material Surface(string name, Color tint,string texture=null,float smooth=.2f)
        {
            var m=Asset<Material>(name+".mat");
            if(!m){m=new Material(Shader.Find("Universal Render Pipeline/Lit"));AssetDatabase.CreateAsset(m,Art+name+".mat");}
            m.SetColor("_BaseColor",tint);if(texture!=null)m.SetTexture("_BaseMap",Asset<Texture2D>(texture));
            m.SetFloat("_Smoothness",smooth);m.enableInstancing=true;EditorUtility.SetDirty(m);return m;
        }
        private static void CreateMaterials()
        {
            timber=Surface("Cedar",new Color(.85f,.76f,.63f),"wood_planks_dirt.jpg");
            redRoof=Surface("Oxide roof",new Color(.79f,.22f,.14f),"corrugated_iron.jpg",.32f);
            slate=Surface("Roof steel",new Color(.34f,.43f,.44f),"corrugated_iron.jpg",.35f);
            gravel=Surface("Gravel",new Color(.86f,.83f,.74f),"gravel_floor.jpg");
            steel=Surface("Galvanized frame",new Color(.31f,.38f,.40f),null,.46f);
            plaster=Surface("Limewash",new Color(.97f,.97f,.95f),"LimewashedWall.jpg");
            glass=Surface("Glazing",new Color(.86f,.91f,.93f),"VillageWindow.jpg",.66f);
            asphalt=Surface("Road",Color.white,"PassLane.jpg");
            paint=Surface("Marking",new Color(.83f,.74f,.48f));
            lamp=Surface("Work light",new Color(.91f,.96f,.82f));
            lamp.EnableKeyword("_EMISSION");lamp.SetColor("_EmissionColor",new Color(.53f,.62f,.48f));
        }
        private static float Ground(float x,float z)=>terrain.Sample(x,z);
        private static Vector3 G(float x,float z,float up=0)=>new Vector3(x,Ground(x,z)+up,z);
        private static Transform Group(Transform parent,string name,Vector3 local=default)
        {var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=local;return t;}
        private static Transform Box(Transform p,string name,Vector3 pos,Vector3 size,Material mat,bool solid=false)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;
            go.transform.SetParent(p,false);go.transform.localPosition=pos;go.transform.localScale=size;
            go.GetComponent<Renderer>().sharedMaterial=mat;
            if(!solid)Object.DestroyImmediate(go.GetComponent<Collider>());
            return go.transform;
        }
        private static Transform Beam(Transform p,Vector3 a,Vector3 b,float width,Material mat,bool trigger=false)
        {
            var t=Box(p,"Span",(a+b)*.5f,new Vector3(width,width,(b-a).magnitude),mat,trigger);
            t.localRotation=Quaternion.LookRotation(b-a);
            if(trigger)t.GetComponent<BoxCollider>().isTrigger=true;
            return t;
        }
        private static void Sign(Transform p,string caption,Vector3 pos,float size,Color color,float yaw=0)
        {
            var t=Group(p,caption,pos);t.localRotation=Quaternion.Euler(0,yaw,0);
            var label=t.gameObject.AddComponent<TextMesh>();label.anchor=TextAnchor.MiddleCenter;
            label.alignment=TextAlignment.Center;label.color=color;label.fontSize=80;label.characterSize=size;label.text=caption;
        }
        private static Mesh SaveMesh(string name,Mesh created)
        {
            var asset=Asset<Mesh>(name+".asset");
            created.name=name;
            if(!asset){AssetDatabase.CreateAsset(created,Art+name+".asset");return created;}
            EditorUtility.CopySerialized(created,asset);Object.DestroyImmediate(created);return asset;
        }
        private static void MeshObject(Transform p,string name,Mesh mesh,Material material,bool solid=false)
        {
            var t=Group(p,name);t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            if(solid)t.gameObject.AddComponent<MeshCollider>().sharedMesh=mesh;
        }
        // Merge static trim by material while keeping authored collision shapes and moving parts separate.
        private static void MergeSurfaces(Transform root,string prefix)
        {
            var filters=root.GetComponentsInChildren<MeshFilter>().Where(f=>f.sharedMesh!=null && f.GetComponent<MeshRenderer>()).ToArray();
            foreach(var group in filters.GroupBy(f=>f.GetComponent<MeshRenderer>().sharedMaterial))
            {
                var mesh=new Mesh {indexFormat=IndexFormat.UInt32};
                mesh.CombineMeshes(group.Select(f=>new CombineInstance{mesh=f.sharedMesh,
                    transform=root.worldToLocalMatrix*f.transform.localToWorldMatrix}).ToArray());
                MeshObject(root,group.Key.name,SaveMesh(prefix+" "+group.Key.name,mesh),group.Key);
            }
            foreach(var f in filters)
            {
                Object.DestroyImmediate(f.GetComponent<MeshRenderer>());Object.DestroyImmediate(f);
            }
            foreach(Transform c in root.GetComponentsInChildren<Transform>(true).Reverse())
                if(c!=root && c.childCount==0 && c.GetComponents<Component>().Length==1)Object.DestroyImmediate(c.gameObject);
        }
    }
}
