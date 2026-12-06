using System.Linq;
using AirBridge.Mission;
using AirBridge.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace AirBridge.Editor
{
    public static partial class MountainDispatchSetup
    {
        [MenuItem("AirBridge/Rescue Mission/Refresh operator course")]
        public static void RefreshOperatorCourse()
        {
            var scene = SceneManager.GetActiveScene();
            var course = Object.FindFirstObjectByType<MountainCourse>();
            if (Application.isPlaying || scene.isDirty || scene.path != FlightBuild.RescueScenePath || !course)
                throw new System.InvalidOperationException("Open the saved exhibition scene in Edit mode.");
            DressOperatorCourse(course,true);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Could not save operator course");
            AssetDatabase.SaveAssets();
        }

        private static void DressOperatorCourse(MountainCourse course,bool refreshGrips)
        {
            terrain = course.flight.heightfield;
            var room = course.transform.Find("119 drone operations center");
            var village = course.village.parent;
            DressSupplyShelf(course.scenario, room);
            DressOperationsSigns(course.scenario, room);
            if (refreshGrips) DressFlightControls(Object.FindFirstObjectByType<TrackedRescueControllers>(FindObjectsInactive.Include));
            course.searchRadius = 108;
            course.corridor[4] = G(-49, 1, 24);
            for (int i = 0; i < course.birds.Length; i++)
            {
                float x = -24 + (i-4)*2.2f, z = 9 + Mathf.Abs(i-4)*2.1f;
                course.birds[i].position = G(x,z,24 + i%3*.45f);
                course.birds[i].localScale = Vector3.one * 1.22f;
            }
            AddOutlyingFarms(village, course.flight);
            AddPassWoodland(course.transform.Find("Mixed montane woodland"));
            EditorUtility.SetDirty(course);
        }

        private static Transform ReplaceGroup(Transform parent, string name)
        {
            var old = parent.Find(name);
            if (old) Object.DestroyImmediate(old.gameObject);
            return Group(parent, name);
        }

        [MenuItem("AirBridge/Rescue Mission/Refresh operations signage")]
        public static void RefreshOperationsSignage()
        {
            var scene = SceneManager.GetActiveScene();
            var course = Object.FindFirstObjectByType<MountainCourse>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty ||
                scene.path != FlightBuild.RescueScenePath || !course)
                throw new System.InvalidOperationException("Open the saved exhibition scene in Edit mode.");

            DressOperationsSigns(course.scenario, course.transform.Find("119 drone operations center"));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Could not save operations signage");
            AssetDatabase.SaveAssets();
        }

        private static void DressOperationsSigns(RescueScenario scenario, Transform room)
        {
            const string operations = "Operations board lettering";
            const string dispatch = "Dispatch desk lettering";
            const string pilot = "Pilot console lettering";
            foreach (var sign in new[] { operations, dispatch, pilot })
                if (!Asset<Texture2D>(sign + ".png"))
                    throw new System.IO.FileNotFoundException($"Bake the operations signage texture for {sign}.");

            var phone = (Transform)new SerializedObject(scenario).FindProperty("phone").objectReferenceValue;
            // Leave a small depth separation from the existing wall board at z = -5.30.
            PaintSignFace(room, operations, new Vector3(-1.5f, 2.05f, -5.292f), new Vector2(6.14f, 1.74f), 180);
            MountDeskPlate(phone.parent, dispatch, 0, 1.00f);
            MountDeskPlate(scenario.PilotStation, pilot, -.28f, 1.11f);

            RemoveTextSign(room, "119   /   AIR OPERATIONS");
            RemoveTextSign(room, "SOLGAE MOUNTAIN DISTRICT");
            RemoveTextSign(phone.parent, "DISPATCH");
            RemoveTextSign(scenario.PilotStation, "PILOT CONSOLE");
            RemoveTextSign(scenario.PilotStation, "AIRBRIDGE\nFLIGHT CONTROL");
        }

        private static void MountDeskPlate(Transform desk, string name, float offset, float width)
        {
            var tabletop = desk.Find("Tabletop");
            const float height = .19f, depth = .018f;
            float front = tabletop.localPosition.z - tabletop.localScale.z / 2f;
            float bottom = tabletop.localPosition.y - tabletop.localScale.y / 2f;
            var plate = desk.Find(name + " mount");
            if (!plate)
                plate = Box(desk, name + " mount", Vector3.zero, Vector3.one,
                    tabletop.GetComponent<Renderer>().sharedMaterial);
            plate.localPosition = new Vector3(offset, bottom + .019f, front - .006f);
            plate.localScale = new Vector3(width, height, depth);
            var face = plate.localPosition + Vector3.back * (depth / 2f + .003f);
            PaintSignFace(desk, name, face, new Vector2(width - .012f, height - .009f));
        }

        private static void PaintSignFace(Transform parent, string name, Vector3 position, Vector2 size, float yaw = 0)
        {
            var face = parent.Find(name);
            if (!face)
            {
                face = GameObject.CreatePrimitive(PrimitiveType.Quad).transform;
                face.name = name;
                face.SetParent(parent, false);
                Object.DestroyImmediate(face.GetComponent<Collider>());
            }
            face.SetLocalPositionAndRotation(position, Quaternion.Euler(0, yaw, 0));
            face.localScale = new Vector3(size.x, size.y, 1);
            var renderer = face.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = Surface(name, Color.white, name + ".png", .16f);
            renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        private static void RemoveTextSign(Transform parent, string name)
        {
            // The operations title contains a slash, which Transform.Find treats as a path separator.
            var old = parent.Cast<Transform>().FirstOrDefault(child => child.name == name && child.GetComponent<TextMesh>());
            if (old) Object.DestroyImmediate(old.gameObject);
        }

        private static void DressSupplyShelf(RescueScenario scenario, Transform room)
        {
            var old = room.Find("119    MEDICAL SUPPLIES");
            if (old) Object.DestroyImmediate(old.gameObject);
            var board = ReplaceGroup(room, "Painted supply board");
            board.localPosition = new Vector3(-3.82f, 1.54f, 3.59f);
            Box(board, "Cedar backing", Vector3.zero, new Vector3(3.57f,.38f,.065f), Asset<Material>("Cedar.mat"));
            var front = GameObject.CreatePrimitive(PrimitiveType.Quad);
            front.name = "Painted front";
            front.transform.SetParent(board, false);
            front.transform.localPosition = Vector3.back * .034f;
            front.transform.localScale = new Vector3(3.53f,.36f,1);
            front.GetComponent<Renderer>().sharedMaterial = Surface("Shelf lettering", Color.white, "Supply board.jpg", .16f);
            Object.DestroyImmediate(front.GetComponent<Collider>());
            var supplies = new SerializedObject(scenario).FindProperty("supplies");
            for (int i = 0; i < supplies.arraySize; i++)
            {
                var row = supplies.GetArrayElementAtIndex(i);
                var item = (GameObject)row.FindPropertyRelative("shelfItem").objectReferenceValue;
                string id = row.FindPropertyRelative("id").stringValue;
                bool active = item.activeSelf;
                item.SetActive(true);
                // The display face of the imported AED points along local +Z.
                item.transform.rotation = room.rotation * Quaternion.Euler(0, id == "aed" ? 180 : 0, 0);
                var bounds = Bounds(item.GetComponentsInChildren<MeshRenderer>(true));
                float x = id == "aed" ? -4.95f : id == "medicine" ? -3.82f : -2.66f;
                var onShelf = room.TransformPoint(new Vector3(x, 1.041f, 3.02f));
                item.transform.position += onShelf - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
                item.SetActive(active);
            }
        }

        private static void DressFlightControls(TrackedRescueControllers rig)
        {
            foreach (var grip in new[] {rig.leftModel, rig.rightModel})
            {
                string side = grip == rig.leftModel ? "Left" : "Right";
                var old = grip.Find(side + "Touch(Clone)");
                if (old) Object.DestroyImmediate(old.gameObject);
                var model = Object.Instantiate(Asset<GameObject>(side + "Touch.obj"), grip, false);
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>(true))
                {
                    renderer.sharedMaterial = Asset<Material>(side + " controller.mat");
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                }
            }
        }

        private static void AddPassWoodland(Transform forest)
        {
            var thickets = ReplaceGroup(forest, "Pass shoulder groves");
            var pine = Asset<GameObject>("pine1.prefab");
            var elm = Asset<GameObject>("tree_elm_01.prefab");
            var random = new System.Random(11973);
            for (int grove = 0; grove < 20; grove++)
            {
                float z = -227 + grove * 18f;
                float x = RoadX(z) + (grove % 2 == 0 ? -1 : 1) * random.Next(44, 85);
                for (int n = 0; n < 13; n++)
                {
                    float tx = x + random.Next(-23,24), tz = z + random.Next(-18,19);
                    if (Mathf.Abs(tx - RoadX(tz)) < 20) continue;
                    var tree = (GameObject)PrefabUtility.InstantiatePrefab(n % 5 == 0 ? elm : pine, thickets);
                    tree.transform.SetPositionAndRotation(G(tx,tz,-.19f),Quaternion.Euler(0,random.Next(360),0));
                    tree.transform.localScale = Vector3.one * (random.Next(74,122)*.01f);
                    var lod = tree.GetComponent<LODGroup>();
                    var levels = lod.GetLODs();
                    levels[0].screenRelativeTransitionHeight = .055f;
                    lod.SetLODs(levels);
                }
            }
        }

        private static void AddOutlyingFarms(Transform village, FlightMission flight)
        {
            var lots = ReplaceGroup(village, "Outlying farms");
            var points = new Vector2[]{new(-31,163),new(-22,183),new(11,187),new(27,165),
                new(39,152),new(72,165),new(89,180),new(124,180),new(147,205),
                new(142,235),new(96,249),new(30,248),new(6,259)};
            var atlas = AssetDatabase.LoadAssetAtPath<Material>(Rural + "Farm.mat");
            var house = village.Find("Roadside red-roof home/Building shell");
            for (int i = 0; i < points.Length; i++)
            {
                float x = points[i].x, z = points[i].y;
                var lot = Group(lots, i == 3 || i == 9 ? "Red-roof farm" : "Farm dwelling", G(x,z));
                lot.rotation = Quaternion.Euler(0, x < RoadX(z) ? 64 + i*3 : -108 + i*2, 0);
                GameObject model;
                if (i == 3 || i == 9)
                    model = Object.Instantiate(house.gameObject, lot, false);
                else
                {
                    var source = AssetDatabase.LoadAssetAtPath<GameObject>(Rural + "Farmhouse" + new[]{1,2,4}[i%3] + ".obj");
                    model = (GameObject)PrefabUtility.InstantiatePrefab(source, lot);
                    foreach (var r in model.GetComponentsInChildren<MeshRenderer>()) r.sharedMaterial = atlas;
                }
                var renderers = model.GetComponentsInChildren<MeshRenderer>();
                var bounds = Bounds(renderers);
                float baseY = Mathf.Min(Ground(x,z), Ground(x+2,z), Ground(x-2,z), Ground(x,z+2), Ground(x,z-2));
                model.transform.position += Vector3.up * (baseY - .08f - bounds.min.y);
                if (!model.GetComponentInChildren<Collider>())
                {
                    var collider = lot.gameObject.AddComponent<BoxCollider>();
                    collider.center = lot.InverseTransformPoint(Bounds(renderers).center);
                    collider.size = new Vector3(6.7f,bounds.size.y,5.3f);
                }
            }
            DressVillagePasture(lots,flight);
        }

        [MenuItem("AirBridge/Rescue Mission/Refresh village pasture")]
        public static void RefreshVillagePasture()
        {
            var scene=SceneManager.GetActiveScene();
            var course=Object.FindFirstObjectByType<MountainCourse>();
            if (Application.isPlaying || scene.isDirty || scene.path!=FlightBuild.RescueScenePath || !course)
                throw new System.InvalidOperationException("Open the saved exhibition scene in Edit mode.");
            var lots=course.village.parent.Find("Outlying farms");
            var old=lots.Find("Hanwoo pasture");
            if (old) Object.DestroyImmediate(old.gameObject);
            DressVillagePasture(lots,course.flight);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Could not save pasture");
            AssetDatabase.SaveAssets();
        }

        private static void DressVillagePasture(Transform lots, FlightMission flight)
        {
            var pasture=ReplaceGroup(lots,"Village cattle pasture");
            var center=new Vector2(73,184);
            RuralFlightSetup.Fence(pasture,flight,center-new Vector2(7,7),14,1.30f);
            var near=Asset<GameObject>("JerseyCow.obj").GetComponentInChildren<MeshFilter>().sharedMesh;
            var far=Asset<GameObject>("JerseyCowFar.obj").GetComponentInChildren<MeshFilter>().sharedMesh;
            var coat=Surface("Jersey coat",Color.white,"JerseyCoat.jpg",.14f);
            (float x,float z,float height,float yaw)[] herd={
                (-3.7f,-2.6f,1.88f,68f),(2.9f,-3.1f,1.94f,-43f),
                (-2.1f,2.8f,1.82f,143f),(3.6f,2.1f,1.91f,-111f)
            };
            for (int i=0;i<herd.Length;i++)
            {
                var (dx,dz,height,yaw)=herd[i];
                float x=center.x+dx,z=center.y+dz;
                var cow=Group(pasture,"Grazing cattle "+(i+1));
                cow.SetPositionAndRotation(new Vector3(x,flight.heightfield.Sample(x,z)-.025f,z),Quaternion.Euler(0,yaw,0));
                cow.localScale=Vector3.one*(height/near.bounds.size.y);
                var anchor=new Vector3(-near.bounds.center.x,-near.bounds.min.y,-near.bounds.center.z);
                Renderer Model(string label,Mesh mesh)
                {
                    var part=Group(cow,label,anchor).gameObject;
                    part.AddComponent<MeshFilter>().sharedMesh=mesh;
                    var skin=part.AddComponent<MeshRenderer>();
                    skin.sharedMaterial=coat;
                    return skin;
                }
                var levels=cow.gameObject.AddComponent<LODGroup>();
                levels.SetLODs(new[]{new LOD(.055f,new[]{Model("Near",near)}),
                    new LOD(.0035f,new[]{Model("Distant",far)})});
                levels.RecalculateBounds();
            }
        }
    }
}
