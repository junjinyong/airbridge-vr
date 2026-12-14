using System.Linq;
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
            DressOperationsGuide(course.scenario, room);
            if (refreshGrips) DressFlightControls(Object.FindFirstObjectByType<TrackedRescueControllers>(FindObjectsInactive.Include));
            course.searchRadius = 108;
            AddOutlyingFarms(village, course.flight);
            AddVillageDwellings(village);
            AddPassWoodland(course.transform.Find("Mixed montane woodland"));
            DressDeliveryStops(course, room, village);
            EditorUtility.SetDirty(course);
        }

        [MenuItem("AirBridge/Rescue Mission/Refresh exhibition deliveries")]
        public static void RefreshExhibitionDeliveries()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isBatchMode && scene.path != FlightBuild.RescueScenePath)
                scene = EditorSceneManager.OpenScene(FlightBuild.RescueScenePath);
            var course = Object.FindFirstObjectByType<MountainCourse>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != FlightBuild.RescueScenePath || !course)
                throw new System.InvalidOperationException("Open the saved Solgae scene in Edit mode.");
            terrain = course.flight.heightfield;
            DressDeliveryStops(course, course.transform.Find("119 drone operations center"), course.village.parent);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Could not save the delivery sites.");
            AssetDatabase.SaveAssets();
        }

        private static void DressDeliveryStops(MountainCourse course, Transform room, Transform village)
        {
            var ivory = Asset<Material>("Limewash.mat");
            var metal = Asset<Material>("Galvanized frame.mat");
            var cedar = Asset<Material>("Cedar.mat");
            var gravel = Asset<Material>("Gravel.mat");
            var blueCase = Surface("Sealed blanket case", new Color(.19f,.34f,.41f));
            var amberBottle = Surface("Stock amber glass", new Color(.38f,.21f,.095f), null, .62f);
            var rescue = new SerializedObject(course.scenario);
            var supplies = rescue.FindProperty("supplies");
            for (int i = 0; i < supplies.arraySize; i++)
            {
                var item = supplies.GetArrayElementAtIndex(i);
                if (item.FindPropertyRelative("id").stringValue != "blanket") continue;
                item.FindPropertyRelative("label").stringValue = "blue blanket kit";
                foreach (var property in new[]{ "shelfItem", "carriedItem" })
                {
                    var kit = (GameObject)item.FindPropertyRelative(property).objectReferenceValue;
                    var folded = kit.GetComponentsInChildren<MeshRenderer>(true).FirstOrDefault(r => r.name == "Folded blanket");
                    if (folded) folded.sharedMaterial = blueCase;
                }
                break;
            }
            rescue.ApplyModifiedPropertiesWithoutUndo();
            DressShelfStock(room, ivory, metal, cedar, amberBottle);
            var banner = room.Find("Operations board lettering");
            var spawn = (Transform)rescue.FindProperty("hospitalSpawn").objectReferenceValue;
            var start = spawn.localPosition;
            start.x = banner.localPosition.x;
            spawn.localPosition = start;
            rescue.FindProperty("startViewTarget").objectReferenceValue = banner;
            rescue.ApplyModifiedPropertiesWithoutUndo();

            var farm = village.Find("First delivery farmyard") ?? Group(village,"First delivery farmyard");
            var pad = farm.Find("Farmyard touchdown surface");
            if (!pad) pad = Box(farm,"Farmyard touchdown surface",Vector3.zero,Vector3.one,gravel,true);
            if (!course.firstDestination) course.firstDestination = Group(farm,"Farmyard touchdown");
            course.firstSurface = pad.GetComponent<BoxCollider>();
            FitFirstDeliveryYard(course);
            FitSolgaeYard(course.flight.destinationSurface.transform,course.flight.destination,100f,197.7f,6.65f);
            course.flight.landingRadius = 6.65f;
            foreach (var name in new[] {"Farmyard marker post","Farmyard marker plate","Farmyard marker band"})
            {
                var mark = farm.Find(name);
                if (mark) Object.DestroyImmediate(mark.gameObject);
            }

            var shed = farm.Find("Red roof farm equipment shed");
            if (!shed)
            {
                shed = Group(farm,"Red roof farm equipment shed",G(33,176,-.08f));
                var oxide = Asset<Material>("Oxide roof.mat");
                for (int side = -1; side <= 1; side += 2)
                {
                    var roof = Box(shed,"Oxide sheet roof",new Vector3(0,2.75f,side*.98f),new Vector3(5.7f,.10f,2.24f),oxide,true);
                    roof.transform.localRotation = Quaternion.Euler(side*17f,0,0);
                }
                BuildFirstDeliveryShedInterior(course, shed, cedar, metal);
            }
            DressFirstReceiver(course, farm);

            var old = course.flight.transform.Find("First delivery cargo rail");
            if (old) Object.DestroyImmediate(old.gameObject);
            if (!course.firstParcel) course.firstParcel = Parcel(course.flight.transform,false);
            course.firstParcel.name = "Loaded blue blanket kit";
            const float kitSize = .70f;
            // Sit across the two existing battery straps and keep the rear GPS mast clear.
            Quaternion acrossDeck = Quaternion.Euler(0,90,0);
            course.firstParcel.transform.SetLocalPositionAndRotation(new Vector3(-.089f,.255f,.093f),acrossDeck);
            course.loadedParcel.transform.SetLocalPositionAndRotation(new Vector3(.089f,.255f,.093f),acrossDeck);
            course.firstParcel.transform.localScale = course.loadedParcel.transform.localScale = Vector3.one * kitSize;
            course.collectedParcel.transform.localScale = Vector3.one * (kitSize / course.resident.hand.lossyScale.x);
            course.firstParcel.transform.Find("Soft case").GetComponent<Renderer>().sharedMaterial = blueCase;
            course.firstParcel.transform.Find("Zip seam").GetComponent<Renderer>().sharedMaterial = metal;
            course.firstParcel.transform.Find("119 seal").GetComponent<Renderer>().sharedMaterial = ivory;
            course.firstParcel.transform.Find("Seal stripe").GetComponent<Renderer>().sharedMaterial = blueCase;
            course.firstParcel.SetActive(false);
            course.flight.timeLimitSeconds = 240;
            ConfigureValley(course);
            EditorUtility.SetDirty(course);
            EditorUtility.SetDirty(course.flight);
        }

        private static void FitFirstDeliveryYard(MountainCourse course)
        {
            course.firstLandingRadius = 9.75f;
            FitSolgaeYard(course.firstSurface.transform,course.firstDestination,43.75f,166f,course.firstLandingRadius);
            EditorUtility.SetDirty(course);
        }

        private static void FitSolgaeYard(Transform surface, Transform touchdown, float x, float z, float radius)
        {
            // Both receiving yards sit on the flat village terrain with thin, invisible contact surfaces.
            Vector3 top = G(x,z,.025f);
            surface.position = top - Vector3.up * .04f;
            surface.localScale = new Vector3(radius * 2f,.08f,radius * 2f);
            surface.GetComponent<MeshRenderer>().enabled = false;
            touchdown.position = top;
        }

        private static void DressShelfStock(Transform room, Material ivory, Material metal, Material cedar, Material amber)
        {
            var stock = ReplaceGroup(room,"Medical shelf stock");
            var casing = Asset<Material>("Roof steel.mat");
            const float lower = .47f;
            const float upper = 1.041f;

            void Carton(string name, Vector3 at, Vector3 size, float yaw, Material paper)
            {
                var item = Group(stock,name,at);
                item.localRotation = Quaternion.Euler(0,yaw,0);
                Box(item,"Carton",Vector3.up * (size.y*.5f),size,paper);
                Box(item,"Paper label",new Vector3(-size.x*.12f,size.y*.60f,-size.z*.50f-.003f),
                    new Vector3(size.x*.47f,size.y*.29f,.006f),ivory);
            }

            Carton("Gauze carton",new Vector3(-5.16f,lower,2.82f),new Vector3(.39f,.21f,.29f),-13f,cedar);
            Carton("Reserve bandages",new Vector3(-4.92f,lower,3.21f),new Vector3(.27f,.16f,.22f),8f,ivory);
            Carton("Sterile dressings",new Vector3(-2.85f,lower,2.81f),new Vector3(.33f,.13f,.24f),17f,ivory);
            StockBottle(stock,new Vector3(-4.50f,lower,2.89f),amber,metal);
            StockBottle(stock,new Vector3(-4.34f,lower,3.06f),ivory,metal);
            StockBottle(stock,new Vector3(-2.38f,lower,3.12f),amber,metal);
            StockBottle(stock,new Vector3(-4.22f,upper,3.19f),amber,metal);
            StockBottle(stock,new Vector3(-2.26f,upper,3.14f),ivory,metal);

            var monitor = Group(stock,"Portable vital signs monitor",new Vector3(-3.75f,lower,3.09f));
            monitor.localRotation = Quaternion.Euler(0,-11f,0);
            Box(monitor,"Monitor body",new Vector3(0,.135f,0),new Vector3(.50f,.27f,.30f),casing);
            Box(monitor,"Monitor screen",new Vector3(-.064f,.158f,-.153f),new Vector3(.30f,.145f,.012f),Asset<Material>("Glazing.mat"));
            Box(monitor,"Power key",new Vector3(.171f,.116f,-.155f),new Vector3(.047f,.037f,.015f),ivory);
            Box(monitor,"Handle support",new Vector3(-.083f,.293f,.067f),new Vector3(.028f,.058f,.035f),casing);
            Box(monitor,"Handle support",new Vector3(.083f,.293f,.067f),new Vector3(.028f,.058f,.035f),casing);
            Box(monitor,"Carry handle",new Vector3(0,.329f,.067f),new Vector3(.22f,.035f,.035f),casing);
            MergeSurfaces(stock,"Medical shelf stock");
        }

        private static void BuildFirstDeliveryShedInterior(MountainCourse course, Transform shed, Material cedar, Material metal)
        {
            // Local -Z faces the yard and the approach line runs through the open sliding doorway.
            shed.rotation = Quaternion.Euler(0,-49,0);
            var shell = ReplaceGroup(shed, "Open equipment shed");
            Box(shell,"Floor",new Vector3(0,.055f,0),new Vector3(5.2f,.10f,3.8f),cedar,true);
            Box(shell,"Back wall",new Vector3(0,1.28f,1.84f),new Vector3(5.2f,2.45f,.14f),cedar,true);
            foreach (int side in new[] {-1,1})
            {
                Box(shell,"Side wall",new Vector3(side*2.53f,1.28f,0),new Vector3(.14f,2.45f,3.8f),cedar,true);
                Box(shell,"Entrance jamb",new Vector3(side*1.76f,1.28f,-1.84f),new Vector3(1.68f,2.45f,.14f),cedar,true);
            }
            Box(shell,"Entrance header",new Vector3(0,2.30f,-1.84f),new Vector3(1.84f,.41f,.14f),cedar,true);
            Box(shell,"Sliding door track",new Vector3(.24f,2.10f,-1.97f),new Vector3(4.4f,.09f,.12f),metal);
            Box(shell,"Open sliding door",new Vector3(1.76f,1.08f,-1.98f),new Vector3(1.66f,1.92f,.12f),metal,true);
            course.firstDoorway = Group(shell,"Outside the doorway",new Vector3(0,0,-2.65f));
            course.firstInterior = Group(shell,"Inside the shed",new Vector3(0,0,1.10f));
        }

        private static void DressFirstReceiver(MountainCourse course, Transform farm)
        {
            var receiver = course.firstResident;
            if (!receiver)
            {
                receiver = Object.Instantiate(course.resident, farm, false);
                receiver.name = "Farmyard resident";
                var oldKit = receiver.hand.Find(course.collectedParcel.name);
                if (oldKit) Object.DestroyImmediate(oldKit.gameObject);
            }
            Vector3 yard = course.firstDestination.position;
            Vector3 towardShed = Vector3.ProjectOnPlane(course.firstDoorway.position - yard, Vector3.up).normalized;
            Vector3 waiting = yard + towardShed * 8f;
            Vector3 position = G(waiting.x, waiting.z);
            Quaternion facing = Quaternion.LookRotation(Vector3.ProjectOnPlane(yard - position, Vector3.up));
            receiver.transform.SetPositionAndRotation(position, facing);
            receiver.waitingPosition = position;
            receiver.waitingRotation = facing;
            receiver.gameObject.SetActive(false);
            course.firstResident = receiver;
            EditorUtility.SetDirty(course);
        }

        private static void StockBottle(Transform parent, Vector3 foot, Material bottle, Material cap)
        {
            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Stock bottle";
            body.transform.SetParent(parent,false);
            body.transform.localPosition=foot+Vector3.up*.108f;
            body.transform.localScale=new Vector3(.105f,.108f,.105f);
            body.GetComponent<Renderer>().sharedMaterial=bottle;
            Object.DestroyImmediate(body.GetComponent<Collider>());
            Box(parent,"Bottle cap",foot+Vector3.up*.219f,new Vector3(.088f,.023f,.088f),cap);
            Box(parent,"Bottle label",foot+new Vector3(0,.113f,-.054f),new Vector3(.077f,.077f,.008f),cap);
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

        [MenuItem("AirBridge/Rescue Mission/Refresh operations guidance")]
        public static void RefreshOperationsGuidance()
        {
            var scene = SceneManager.GetActiveScene();
            var course = Object.FindFirstObjectByType<MountainCourse>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty ||
                scene.path != FlightBuild.RescueScenePath || !course)
                throw new System.InvalidOperationException("Open the saved exhibition scene in Edit mode.");

            DressOperationsGuide(course.scenario, course.transform.Find("119 drone operations center"));
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Could not save operations guidance");
            AssetDatabase.SaveAssets();
        }

        private static void DressOperationsGuide(RescueScenario scenario, Transform room)
        {
            var phone = (Transform)new SerializedObject(scenario).FindProperty("phone").objectReferenceValue;
            var tabletop = phone.parent.Find("Tabletop");
            float top = tabletop.localPosition.y + tabletop.localScale.y / 2f;
            var housing = Asset<Material>("Galvanized frame.mat");
            var glow = Surface("Operations indicator", new Color(1f, .73f, .37f));
            glow.EnableKeyword("_EMISSION");
            glow.SetColor("_EmissionColor", new Color(1.6f, .74f, .22f));
            var call = MountOperationsLamp(phone.parent, "Incoming call indicator",
                new Vector3(phone.localPosition.x + .36f, top + .034f, phone.localPosition.z - .025f),
                new Vector3(.15f, .062f, .11f), housing, glow);
            var shelf = MountOperationsLamp(room, "Supply shelf work light",
                new Vector3(-3.82f, 1.349f, 3.52f), new Vector3(3.52f, .044f, .076f), housing, glow);
            var guide = room.GetComponent<OperationsGuide>();
            if (!guide) guide = room.gameObject.AddComponent<OperationsGuide>();
            guide.Bind(scenario, call, shelf);
            EditorUtility.SetDirty(guide);
        }

        private static GameObject MountOperationsLamp(Transform parent, string name,
            Vector3 position, Vector3 size, Material housing, Material glow)
        {
            var fixture = parent.Find(name);
            if (!fixture) fixture = Group(parent, name);
            fixture.localPosition = position;

            var casing = fixture.Find("Housing");
            if (!casing) casing = Box(fixture, "Housing", Vector3.zero, size, housing);
            casing.localScale = size;

            var lens = fixture.Find("Lit lens");
            if (!lens) lens = Box(fixture, "Lit lens", Vector3.zero, size, glow);
            lens.localScale = new Vector3(size.x - .025f, size.y * .58f, .009f);
            lens.localPosition = Vector3.back * (size.z / 2f + .002f);
            lens.gameObject.SetActive(false);
            return lens.gameObject;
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
                SeatFarmDwelling(lot, model);
            }
            DressVillagePasture(lots,flight);
        }

        [MenuItem("AirBridge/Rescue Mission/Refresh village dwellings")]
        public static void RefreshVillageDwellings()
        {
            var scene = SceneManager.GetActiveScene();
            if (Application.isBatchMode && scene.path != FlightBuild.RescueScenePath)
                scene = EditorSceneManager.OpenScene(FlightBuild.RescueScenePath);
            var course = Object.FindFirstObjectByType<MountainCourse>();
            if (EditorApplication.isPlayingOrWillChangePlaymode || scene.isDirty || scene.path != FlightBuild.RescueScenePath || !course)
                throw new System.InvalidOperationException("Open the saved Solgae scene in Edit mode.");

            terrain = course.flight.heightfield;
            AddVillageDwellings(course.village.parent);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new System.IO.IOException("Could not save the village dwellings.");
        }

        private static void AddVillageDwellings(Transform village)
        {
            var lots = ReplaceGroup(village, "Village lane dwellings");
            var farmhouseAtlas = AssetDatabase.LoadAssetAtPath<Material>(Rural + "Farm.mat");
            // Fill gaps behind both roadsides. The two yards, the pasture and the route to the waving resident stay clear.
            (float x, float z, float yaw, int model)[] plots =
            {
                (-20, 211, 102, 2), (8, 233, 78, 1), (23, 200, 84, 4),
                (70, 222, 103, 1), (81, 240, 84, 2), (111, 258, 71, 4),
                (107, 170, -94, 2), (142, 215, -111, 1)
            };
            foreach (var (x, z, yaw, variant) in plots)
            {
                var lot = Group(lots, "Lane dwelling", G(x, z));
                lot.rotation = Quaternion.Euler(0, yaw, 0);
                var source = AssetDatabase.LoadAssetAtPath<GameObject>(Rural + $"Farmhouse{variant}.obj");
                var model = (GameObject)PrefabUtility.InstantiatePrefab(source, lot);
                foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
                    renderer.sharedMaterial = farmhouseAtlas;
                SeatFarmDwelling(lot, model);
            }
        }

        private static void SeatFarmDwelling(Transform lot, GameObject model)
        {
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            var bounds = Bounds(renderers);
            var position = lot.position;
            float x = position.x, z = position.z;
            float baseY = Mathf.Min(Ground(x,z), Ground(x+2,z), Ground(x-2,z), Ground(x,z+2), Ground(x,z-2));
            model.transform.position += Vector3.up * (baseY - .08f - bounds.min.y);
            if (!model.GetComponentInChildren<Collider>())
            {
                var collider = lot.gameObject.AddComponent<BoxCollider>();
                collider.center = lot.InverseTransformPoint(Bounds(renderers).center);
                collider.size = new Vector3(6.7f,bounds.size.y,5.3f);
            }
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
