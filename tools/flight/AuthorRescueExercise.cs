using System;
using System.Linq;
using AirBridge.Editor;
using AirBridge.Environment.Geography;
using AirBridge.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

/// <summary>Bakes the training desks and alternate arrival sets into the shared scene.</summary>
public static class AuthorRescueExercise
{
    private const string FlightAssets = "Assets/_AirBridge/Environment/Flight/";

    public static string Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || Enumerable.Range(0, SceneManager.sceneCount)
            .Any(index => SceneManager.GetSceneAt(index).isDirty))
            throw new InvalidOperationException("Stop Play and save open scenes before authoring.");

        var scene = EditorSceneManager.OpenScene(FlightBuild.ScenePath);
        var flight = Object.FindFirstObjectByType<FlightMission>();
        var scenario = Object.FindFirstObjectByType<RescueScenario>();
        var serialized = new SerializedObject(scenario);
        if (serialized.FindProperty("dockedHandset") == null)
            throw new InvalidOperationException("Compile the current RescueScenario before authoring.");
        var map = flight.heightfield;
        var hospital = flight.launch.parent;
        var farm = flight.destination.parent;
        var farmCaller = farm.Find("Waiting caller");
        var supplyTable = hospital.Find("AED dispatch table");
        var aed = Find(scene, "AED interaction").parent;
        var carriedAed = Find(scene, "Carried AED visual");

        Remove(hospital, "Rescue dispatch");
        Remove(farm, "Rescue handover equipment");
        Remove(scenario.transform, "Alternate rescue sites");
        Remove(carriedAed.parent, "Carried exercise items");
        var dispatch = Group(hospital, "Rescue dispatch");
        var contents = Group(carriedAed.parent, "Carried exercise items");

        var desk = GroundedGroup(dispatch, "Dispatch desk", map, -308.3f, -653.45f);
        desk.localRotation = Quaternion.Euler(0, -90, 0);
        Table(desk, 1.65f, .82f);
        Sign(desk, "DISPATCH", new Vector3(0, .96f, -.426f), .82f, new Color(.92f, .97f, 1));
        var phone = Group(desk, "Dispatch phone", new Vector3(-.15f, 1.12f, .03f));
        Box(phone, "Base", Vector3.zero, new Vector3(.38f, .09f, .30f), Mat("HospitalTrim"), true);
        Box(phone, "Keypad", new Vector3(.075f, .055f, -.025f), new Vector3(.17f, .022f, .18f), Mat("HospitalSilver"));
        for (int row = 0; row < 3; row++)
            for (int column = 0; column < 3; column++)
                Box(phone, "Key", new Vector3(.03f + column * .044f, .071f, -.07f + row * .047f),
                    new Vector3(.025f, .014f, .027f), Mat("HospitalTrim"));
        Box(phone, "Line indicator", new Vector3(.16f, .06f, .107f), new Vector3(.035f, .022f, .018f), Mat("MedicalRed"));
        var docked = Handset(phone, "Docked handset", new Vector3(-.095f, .085f, 0));
        var held = Handset(contents, "Held handset", Vector3.zero);
        var audio = phone.gameObject.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 1;
        audio.rolloffMode = AudioRolloffMode.Linear;
        audio.minDistance = .7f;
        audio.maxDistance = 11;

        var station = GroundedGroup(dispatch, "Pilot station", map, -308.1f, -658.4f);
        station.localRotation = Quaternion.Euler(0, 180, 0);
        Table(station, 1.8f, .82f, "HospitalTrim");
        Sign(station, "PILOT CONSOLE", new Vector3(0, 1.00f, -.428f), 1.05f, new Color(.72f, .93f, 1));
        Box(station, "Console display", new Vector3(0, 1.49f, .12f), new Vector3(.92f, .55f, .14f), Mat("HospitalTrim"), true);
        Box(station, "Console screen", new Vector3(0, 1.49f, .039f), new Vector3(.85f, .47f, .012f), Mat("HospitalBlueGlass"));
        Sign(station, "AIRBRIDGE\nFLIGHT CONTROL", new Vector3(0, 1.5f, .029f), .58f, new Color(.73f, .92f, 1));
        Box(station, "Display support", new Vector3(0, 1.17f, .16f), new Vector3(.16f, .24f, .17f), Mat("HospitalSilver"));
        for (int side = -1; side <= 1; side += 2)
        {
            Box(station, "Control base", new Vector3(.62f * side, 1.12f, -.11f), new Vector3(.25f, .08f, .23f), Mat("HospitalBlueGlass"));
            Box(station, "Control stick", new Vector3(.62f * side, 1.21f, -.11f), new Vector3(.057f, .16f, .057f), Mat("HospitalSilver"));
        }
        Box(station, "Pilot seat", new Vector3(0, .45f, -.89f), new Vector3(.54f, .14f, .51f), Mat("HospitalBlueGlass"), true);
        Box(station, "Pilot backrest", new Vector3(0, .76f, -1.10f), new Vector3(.52f, .58f, .12f), Mat("HospitalBlueGlass"), true);
        Box(station, "Seat pedestal", new Vector3(0, .22f, -.89f), new Vector3(.13f, .44f, .13f), Mat("HospitalSilver"));

        var extension = Group(dispatch, "Supply extension", supplyTable.position - dispatch.position - new Vector3(1.25f, 0, 0));
        Table(extension, 1.3f, .68f);
        Sign(extension, "SUPPLIES", new Vector3(0, .99f, -.354f), .72f, Color.white);
        var kit = SupplyProp(extension, "Bleeding control kit", new Vector3(-.27f, 1.1f, 0), false, true);
        var blanket = SupplyProp(extension, "Thermal blanket", new Vector3(.28f, 1.1f, 0), true, true);
        var heldKit = SupplyProp(contents, "Held bleeding control kit", Vector3.zero, false, false);
        var heldBlanket = SupplyProp(contents, "Held thermal blanket", Vector3.zero, true, false);
        foreach (var prop in new[] { held, heldKit, heldBlanket, carriedAed }) prop.gameObject.SetActive(false);

        var alternate = Group(scenario.transform, "Alternate rescue sites");
        var existing = HandoverSet("farm", farm, flight.destinationSurface, flight.destination,
            farm.Find("Ground handover start"), farmCaller, map);
        var junction = AlternateArrival("junction", alternate, new Vector3(60, 0, -160), flight, farmCaller, false);
        var greenhouses = AlternateArrival("greenhouses", alternate, new Vector3(420, 0, -160), flight, farmCaller, true);
        junction.root.SetActive(false);
        greenhouses.root.SetActive(false);
        SaveSet(dispatch, "RescueDispatch");
        SaveSet(contents, "RescueCarriedItems");
        SaveSet(alternate, "RescueArrivalSites");

        Set(serialized, "phone", phone);
        Set(serialized, "dockedHandset", docked.gameObject);
        Set(serialized, "station", station);
        Set(serialized, "carriedHandset", held.gameObject);
        Set(serialized, "callAudio", audio);
        var supplies = serialized.FindProperty("supplies");
        supplies.arraySize = 3;
        WriteSupply(supplies.GetArrayElementAtIndex(0), "aed", "AED", aed.gameObject, carriedAed.gameObject);
        WriteSupply(supplies.GetArrayElementAtIndex(1), "kit", "Bleeding control kit", kit.gameObject, heldKit.gameObject);
        WriteSupply(supplies.GetArrayElementAtIndex(2), "blanket", "Thermal blanket", blanket.gameObject, heldBlanket.gameObject);
        var arrivals = serialized.FindProperty("arrivals");
        arrivals.arraySize = 3;
        foreach (var pair in new[] { existing, junction, greenhouses }.Select((arrival, index) => (arrival, index)))
            WriteArrival(arrivals.GetArrayElementAtIndex(pair.index), pair.arrival);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save the exercise scene.");
        return $"Rescue exercise authored with {supplies.arraySize} supplies and {arrivals.arraySize} destinations.";
    }

    private static RescueArrival AlternateArrival(string id, Transform container, Vector3 center, FlightMission flight,
        Transform callerTemplate, bool greenhouse)
    {
        var map = flight.heightfield;
        var root = Group(container, greenhouse ? "Greenhouse clearing" : "Road junction delivery", center);
        var pad = Object.Instantiate(flight.destinationSurface.gameObject, root).transform;
        pad.name = id + " landing pad";
        pad.SetPositionAndRotation(center, Quaternion.identity);
        var padFit = FlightSitePlacement.FitPad(pad, map, Mat("Forecourt"), id);
        var destination = Group(root, "Arrival center");
        destination.position = new Vector3(center.x, padFit.topHeight, center.z);
        var approach = GroundedGroup(root, "Ground handover start", map, center.x + 1, center.z - 5.6f);
        approach.position += Vector3.up * .035f;
        var caller = CloneActor(callerTemplate, root);
        caller.name = "Waiting caller";
        caller.SetPositionAndRotation(center + new Vector3(7, 0, 3), Quaternion.Euler(0, 245, 0));
        FlightSitePlacement.GroundActor(caller.gameObject, map);

        if (greenhouse)
        {
            Greenhouse(root, map, "East greenhouse", center + new Vector3(14, 0, 14));
            Greenhouse(root, map, "West greenhouse", center + new Vector3(6, 0, 14));
            var trees = Group(root, "Approach trees", new Vector3(-9, 0, 5));
            foreach (float offset in new[] { -2f, 2f })
            {
                var tree = GroundedGroup(trees, "Tree", map, trees.position.x, trees.position.z + offset);
                Box(tree, "Trunk", new Vector3(0, 1.25f, 0), new Vector3(.39f, 2.5f, .39f), Mat("DispatchTableWood"), true);
                var crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.name = "Crown";
                crown.transform.SetParent(tree, false);
                crown.transform.localPosition = new Vector3(0, 3.5f, 0);
                crown.transform.localScale = new Vector3(3.3f, 4.2f, 3.1f);
                crown.GetComponent<Renderer>().sharedMaterial = Mat("HospitalBlueGlass");
            }
        }
        else
        {
            var house = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(FlightAssets + "Prefabs/TrainingHouse.prefab"), root);
            house.name = "House near the junction";
            house.transform.SetPositionAndRotation(center + new Vector3(-11, 0, 8), Quaternion.Euler(0, 68, 0));
            FlightSitePlacement.FitBuilding(house, map, Mat("Forecourt"), id + "House");
        }
        return HandoverSet(id, root, pad.GetComponent<Collider>(), destination, approach, caller, map);
    }

    private static RescueArrival HandoverSet(string id, Transform root, Collider surface, Transform destination,
        Transform approach, Transform caller, MapHeightfield map)
    {
        var setup = Group(root, "Rescue handover equipment");
        var receiver = CloneActor(caller, setup);
        receiver.name = "Site lead (yellow jacket)";
        Vector3 anchor = destination.position;
        receiver.SetPositionAndRotation(new Vector3(anchor.x + 7.5f, 0, anchor.z - 3.5f), Quaternion.Euler(0, 248, 0));
        var clothes = receiver.GetComponentsInChildren<MeshRenderer>()
            .Single(renderer => renderer.name.StartsWith("Shirt and trousers", StringComparison.Ordinal));
        clothes.sharedMaterials = new[] { ReceiverMaterial(), clothes.sharedMaterials[1] };
        FlightSitePlacement.GroundActor(receiver.gameObject, map);
        var drop = GroundedGroup(setup, "Marked drop-off table", map, anchor.x + 6.1f, anchor.z - 1.4f);
        drop.rotation = Quaternion.Euler(0, 82, 0);
        Table(drop, 1.25f, .73f, "HospitalBlueGlass");
        Sign(drop, "DROP OFF", new Vector3(0, 1.01f, -.381f), .92f, Color.white);
        receiver.gameObject.SetActive(false);
        drop.gameObject.SetActive(false);
        return new RescueArrival
        {
            id = id, root = root.gameObject, surface = surface, destination = destination,
            playerApproach = approach, caller = caller, receiver = receiver, dropOff = drop
        };
    }

    private static Material ReceiverMaterial()
    {
        const string path = FlightAssets + "Materials/ReceiverYellow.mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Mat("CallerOchre")) { name = "ReceiverYellow", color = new Color(.95f, .77f, .12f) };
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static Transform CloneActor(Transform template, Transform parent)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(FlightAssets + "Prefabs/ClothedPatient.prefab");
        var actor = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
        actor.GetComponentsInChildren<MeshRenderer>()
            .Single(renderer => renderer.name.StartsWith("Shirt and trousers", StringComparison.Ordinal))
            .sharedMaterials = template.GetComponentsInChildren<MeshRenderer>()
            .Single(renderer => renderer.name.StartsWith("Shirt and trousers", StringComparison.Ordinal)).sharedMaterials;
        var source = template.Find("Caller interaction").GetComponent<BoxCollider>();
        var target = Group(actor.transform, source.name, source.transform.localPosition).gameObject.AddComponent<BoxCollider>();
        target.center = source.center;
        target.size = source.size;
        target.isTrigger = true;
        return actor.transform;
    }

    private static void SaveSet(Transform group, string name)
    {
        if (PrefabUtility.SaveAsPrefabAssetAndConnect(group.gameObject, FlightAssets + $"Prefabs/{name}.prefab",
            InteractionMode.AutomatedAction) == null)
            throw new InvalidOperationException($"Could not save {name}.");
    }

    private static void Greenhouse(Transform parent, MapHeightfield map, string name, Vector3 position)
    {
        var group = Group(parent, name);
        group.position = position;
        Box(group, "Facade", new Vector3(0, 1.02f, 0), new Vector3(5.1f, 2.05f, 9.5f), Mat("HospitalWarmConcrete"), true);
        for (int side = -1; side <= 1; side += 2)
        {
            var roof = Box(group, "Sloped roof", new Vector3(side * 1.26f, 2.46f, 0),
                new Vector3(2.75f, .12f, 9.7f), Mat("HospitalSilver"), true);
            roof.localRotation = Quaternion.Euler(0, 0, -side * 18);
            Box(group, "End panel", new Vector3(0, 1.1f, side * 4.77f), new Vector3(2.1f, 1.73f, .06f), Mat("HospitalBlueGlass"));
        }
        FlightSitePlacement.FitBuilding(group.gameObject, map, Mat("Forecourt"), name);
    }

    private static Transform SupplyProp(Transform parent, string name, Vector3 position, bool blanket, bool interactive)
    {
        var prop = Group(parent, name, position);
        Box(prop, blanket ? "Folded blanket" : "Pouch", new Vector3(0, .075f, 0), new Vector3(.35f, .15f, .24f),
            Mat(blanket ? "HospitalWarmConcrete" : "MedicalRed"), interactive);
        Box(prop, "Strap", new Vector3(0, .145f, 0), new Vector3(.08f, .025f, .245f), Mat("HospitalTrim"));
        Box(prop, "Label", new Vector3(.1f, .153f, -.03f), new Vector3(.09f, .014f, .1f), Mat("HospitalWhite"));
        return prop;
    }

    private static Transform Handset(Transform parent, string name, Vector3 position)
    {
        var root = Group(parent, name, position);
        Box(root, "Grip", Vector3.zero, new Vector3(.077f, .043f, .28f), Mat("HospitalTrim"));
        for (int side = -1; side <= 1; side += 2)
            Box(root, "Earpiece", new Vector3(0, -.01f, side * .127f), new Vector3(.112f, .072f, .11f), Mat("HospitalBlueGlass"));
        return root;
    }

    private static void Table(Transform table, float width, float depth, string material = "DispatchTableWood")
    {
        Box(table, "Tabletop", new Vector3(0, 1.02f, 0), new Vector3(width, .12f, depth), Mat(material), true);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(table, "Leg", new Vector3(x * (width / 2 - .09f), .49f, z * (depth / 2 - .09f)),
                    new Vector3(.075f, .98f, .075f), Mat("HospitalTrim"));
    }

    private static void Sign(Transform parent, string value, Vector3 position, float width, Color color)
    {
        var label = Group(parent, value, position).gameObject.AddComponent<TextMesh>();
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 48;
        label.characterSize = width / Mathf.Max(4, value.Split('\n').Max(line => line.Length)) * .28f;
        label.text = value;
        label.color = color;
    }

    private static Transform GroundedGroup(Transform parent, string name, MapHeightfield map, float x, float z)
    {
        var child = Group(parent, name);
        child.position = new Vector3(x, FlightSitePlacement.GroundHeight(map, x, z), z);
        return child;
    }

    private static Transform Group(Transform parent, string name, Vector3 position = default)
    {
        var child = new GameObject(name).transform;
        child.SetParent(parent, false);
        child.localPosition = position;
        return child;
    }

    private static Transform Box(Transform parent, string name, Vector3 position, Vector3 size, Material material,
        bool collide = false)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!collide) Object.DestroyImmediate(box.GetComponent<BoxCollider>());
        return box.transform;
    }

    private static Material Mat(string name) => AssetDatabase.LoadAssetAtPath<Material>(FlightAssets + "Materials/" + name + ".mat");

    private static Transform Find(Scene scene, string name) => scene.GetRootGameObjects()
        .SelectMany(root => root.GetComponentsInChildren<Transform>(true)).Single(child => child.name == name);

    private static void Remove(Transform parent, string name)
    {
        if (parent.Find(name) is Transform item && item) Object.DestroyImmediate(item.gameObject);
    }

    private static void Set(SerializedObject target, string property, Object value) =>
        target.FindProperty(property).objectReferenceValue = value;

    private static void Set(SerializedProperty target, string property, Object value) =>
        target.FindPropertyRelative(property).objectReferenceValue = value;

    private static void WriteSupply(SerializedProperty target, string id, string label, GameObject shelf, GameObject held)
    {
        target.FindPropertyRelative("id").stringValue = id;
        target.FindPropertyRelative("label").stringValue = label;
        Set(target, "shelfItem", shelf);
        Set(target, "carriedItem", held);
    }

    private static void WriteArrival(SerializedProperty target, RescueArrival arrival)
    {
        target.FindPropertyRelative("id").stringValue = arrival.id;
        Set(target, "root", arrival.root);
        Set(target, "surface", arrival.surface);
        Set(target, "destination", arrival.destination);
        Set(target, "playerApproach", arrival.playerApproach);
        Set(target, "caller", arrival.caller);
        Set(target, "receiver", arrival.receiver);
        Set(target, "dropOff", arrival.dropOff);
    }
}
