using System;
using System.Linq;
using AirBridge.Editor;
using AirBridge.Environment.Geography;
using AirBridge.Mission;
using AirBridge.UI;
using AirBridge.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

/// <summary>Explicit authoring of the rescue prototype using the saved flight scene and its assets.</summary>
public static class AuthorRescueMission
{
    private const string Assets = "Assets/_AirBridge/Environment/Flight";
    private const string AedAsset = "Assets/_AirBridge/Environment/AssetPreview/ThirdParty/Grab3D/AED.fbx";
    private static readonly Vector3 Arrival = new(180, 0, 20);

    public static string Apply()
    {
        if (EditorApplication.isPlaying || Enumerable.Range(0, SceneManager.sceneCount)
                .Any(i => SceneManager.GetSceneAt(i).isDirty))
            throw new InvalidOperationException("Stop Play and save modified scenes before authoring the rescue mission.");
        var scene = EditorSceneManager.OpenScene(FlightBuild.ScenePath);
        var flight = Object.FindFirstObjectByType<FlightMission>();
        if (Object.FindFirstObjectByType<RescueScenario>() != null)
            throw new InvalidOperationException("RescueScenario is already authored. Edit the saved scene directly.");
        var input = flight.GetComponent<FlightInput>();
        var view = Object.FindFirstObjectByType<FlightCamera>();
        var presentation = view.GetComponent<FlightQuestPresentation>();
        var hud = Object.FindFirstObjectByType<FlightHud>();
        var map = flight.heightfield;
        var hospitalSite = flight.launch.parent;
        var arrivalSite = flight.destination.parent;

        Vector3 offset = Arrival - new Vector3(flight.destination.position.x, 0, flight.destination.position.z);
        arrivalSite.position += offset;
        var obsoleteBeacon = arrivalSite.Find("Destination beacon");
        if (obsoleteBeacon != null) Object.DestroyImmediate(obsoleteBeacon.gameObject);
        var oldDestination = GameObject.Find("DESTINATION");
        if (oldDestination != null) oldDestination.SetActive(false);
        flight.timeLimitSeconds = 420;

        var hospitalRoot = hospitalSite.Find("Hospital building");
        foreach (var child in hospitalRoot.Cast<Transform>().ToArray()) Object.DestroyImmediate(child.gameObject);
        var hospital = (GameObject)PrefabUtility.InstantiatePrefab(HospitalPrefab(), hospitalRoot);
        hospital.transform.position = new Vector3(-318, 18, -647);

        var patient = arrivalSite.Cast<Transform>().First(child =>
            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(child.gameObject)?.EndsWith("/ClothedPatient.prefab") == true);
        var caller = (GameObject)PrefabUtility.InstantiatePrefab(
            PrefabUtility.GetCorrespondingObjectFromOriginalSource(patient.gameObject), arrivalSite);
        caller.name = "Waiting caller";
        caller.transform.SetPositionAndRotation(Arrival + new Vector3(12, 0, 1), Quaternion.Euler(0, 238, 0));
        var clothes = caller.GetComponentsInChildren<MeshRenderer>().Single(r => r.name.StartsWith("Shirt and trousers", StringComparison.Ordinal));
        clothes.sharedMaterials = new[] { Material("CallerOchre", new Color(.75f, .33f, .12f)), clothes.sharedMaterials[1] };
        var hospitalSpawn = Anchor(hospitalSite, "Ground prep start", new Vector3(-305.9f, 0, -653.9f), 344);
        var arrivalSpawn = Anchor(arrivalSite, "Ground handover start", Arrival + new Vector3(1, 0, -5.6f), 0);

        var landingReport = FlightSitePlacement.Fit(flight);
        GroundTarget(patient.gameObject, "Patient interaction", new Vector3(1.95f, .44f, .86f), true);
        GroundTarget(caller, "Caller interaction", new Vector3(.65f, 1.72f, .58f), true);
        var recoveryMarker = Anchor(arrivalSite, "Delivered AED position", patient.position + new Vector3(.8f, 0, 0), 18);
        recoveryMarker.position = new Vector3(recoveryMarker.position.x,
            FlightSitePlacement.GroundHeight(map, recoveryMarker.position.x, recoveryMarker.position.z), recoveryMarker.position.z);

        var table = new GameObject("AED dispatch table");
        table.transform.SetParent(hospitalSite, true);
        table.transform.position = new Vector3(-306.6f, 0, -651.05f);
        var wood = Material("DispatchTableWood", new Color(.38f, .23f, .14f));
        var metal = Material("HospitalTrim", new Color(.22f, .27f, .26f));
        Box(table.transform, "Tabletop", new Vector3(0, 1.02f, 0), new Vector3(1.35f, .12f, .68f), wood, true);
        for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                Box(table.transform, "Leg", new Vector3(.57f*x, .49f, .27f*z), new Vector3(.09f, .98f, .09f), metal);
        FlightSitePlacement.GroundActor(table, map);
        var aed = (GameObject)PrefabUtility.InstantiatePrefab(AedPrefab(), hospitalSite);
        aed.transform.SetPositionAndRotation(table.transform.position + new Vector3(0, 1.08f, 0), Quaternion.Euler(0, 180, 0));
        GroundTarget(aed, "AED interaction", new Vector3(.55f, .53f, .43f), true);

        var scenario = new GameObject("Rescue scenario").AddComponent<RescueScenario>();
        var player = new GameObject("Ground operator", typeof(CharacterController), typeof(GroundRescuePlayer));
        var body = player.GetComponent<CharacterController>();
        body.radius = .27f;
        body.height = 1.72f;
        body.center = Vector3.up * .86f;
        body.stepOffset = .25f;
        body.enabled = false;
        var walking = player.GetComponent<GroundRescuePlayer>();
        var carry = (GameObject)PrefabUtility.InstantiatePrefab(AedPrefab(), player.transform);
        carry.name = "Carried AED visual";
        carry.SetActive(false);
        Assign(scenario, ("flight", flight), ("player", walking), ("hospitalSpawn", hospitalSpawn),
            ("arrivalSpawn", arrivalSpawn), ("aed", aed), ("patient", patient.gameObject),
            ("caller", caller.transform), ("deliveredAedPose", recoveryMarker));
        Assign(walking, ("scenario", scenario), ("body", body), ("flightView", view),
            ("presentation", presentation), ("flightInput", input), ("carriedVisual", carry.transform));
        input.rescueScenario = scenario;
        hud.rescueScenario = scenario;
        hud.groundPlayer = walking;
        hud.interactionTarget = Reticle(hud);
        EditorSceneManager.MarkSceneDirty(scene);
        if (!EditorSceneManager.SaveScene(scene)) throw new InvalidOperationException("Could not save flight scene.");

        var entry = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        new GameObject("Rescue Mission Entry").AddComponent<RescueMissionEntry>();
        if (!EditorSceneManager.SaveScene(entry, FlightBuild.RescueScenePath))
            throw new InvalidOperationException("Could not save rescue entry scene.");
        EditorBuildSettings.scenes = EditorBuildSettings.scenes
            .Where(s => s.path != FlightBuild.RescueScenePath)
            .Append(new EditorBuildSettingsScene(FlightBuild.RescueScenePath, true)).ToArray();
        AssetDatabase.SaveAssets();
        return $"{Vector2.Distance(new Vector2(landingReport.launchAfter.x, landingReport.launchAfter.z), new Vector2(Arrival.x, Arrival.z)):0} m. "
            + $"Grounding report: {JsonUtility.ToJson(landingReport)}";
    }

    private static GameObject HospitalPrefab()
    {
        var hospital = new GameObject("Valley hospital");
        var stucco = Material("HospitalLimestone", new Color(.80f, .80f, .72f));
        var wing = Material("HospitalWarmConcrete", new Color(.67f, .62f, .50f));
        var band = Material("HospitalTrim", new Color(.22f, .27f, .26f));
        var glass = Material("HospitalBlueGlass", new Color(.18f, .35f, .41f), .72f);
        var metal = Material("HospitalSilver", new Color(.52f, .58f, .56f));
        var curb = Material("HospitalPaving", new Color(.49f, .50f, .47f));
        Box(hospital.transform, "Three-storey main block", new Vector3(-.8f, 4.5f, -1.55f), new Vector3(9, 9, 15.3f), stucco, true);
        Box(hospital.transform, "Two-storey clinic wing", new Vector3(-1, 3.10f, 7), new Vector3(9.3f, 6.2f, 4.8f), wing, true);
        Box(hospital.transform, "Main parapet", new Vector3(-.8f, 9.03f, -1.55f), new Vector3(9.15f, .27f, 15.45f), band);
        Box(hospital.transform, "Clinic coping", new Vector3(-1, 6.25f, 7), new Vector3(9.45f, .23f, 4.95f), band);
        for (int floor = 0; floor < 3; floor++)
        {
            for (int bay = 0; bay < 6; bay++)
            {
                if (floor == 0 && bay >= 2 && bay <= 3) continue;
                float z = -7.75f + bay * 2.55f;
                float y = 1.65f + floor * 2.67f;
                Box(hospital.transform, "Framed facade window", new Vector3(3.75f, y, z), new Vector3(.13f, 1.33f, 1.8f), band);
                Box(hospital.transform, "Double-glazed pane", new Vector3(3.83f, y, z), new Vector3(.05f, 1.16f, 1.63f), glass);
                Box(hospital.transform, "Mullion", new Vector3(3.87f, y, z), new Vector3(.06f, 1.19f, .07f), metal);
                Box(hospital.transform, "Rear window", new Vector3(-5.35f, y, z), new Vector3(.10f, 1.16f, 1.62f), glass);
            }
            Box(hospital.transform, "Horizontal cladding band", new Vector3(3.79f, 2.75f+floor*2.67f, -1.55f),
                new Vector3(.16f, .16f, 15.25f), band);
        }
        for (int n = 0; n < 4; n++)
            Box(hospital.transform, "Clinic glazing", new Vector3(3.69f, 4.3f, 5.4f+n*1.06f), new Vector3(.12f, 1.24f, .8f), glass);
        Box(hospital.transform, "Ambulance entrance glazing", new Vector3(3.84f, 1.48f, -.9f), new Vector3(.18f, 2.84f, 4.4f), glass);
        for (int n = -1; n <= 1; n++)
            Box(hospital.transform, "Entrance door frame", new Vector3(4.01f, 1.48f, -.9f+n*1.45f), new Vector3(.17f, 2.84f, .09f), metal);
        Box(hospital.transform, "Entrance shelter", new Vector3(5.18f, 3.12f, -.9f), new Vector3(3.05f, .29f, 5.65f), band);
        Box(hospital.transform, "Entry walkway", new Vector3(5.68f, .11f, -.9f), new Vector3(3.95f, .22f, 5.4f), curb, true);
        foreach (int side in new[] { -1, 1 })
            Box(hospital.transform, "Canopy steel post", new Vector3(6.5f, 1.48f, -.9f+side*2.38f), new Vector3(.14f, 2.96f, .14f), metal, true);
        Sign(hospital.transform, "EMERGENCY", new Vector3(6.74f, 3.17f, -.9f), 2.7f, Color.white);
        Sign(hospital.transform, "VALLEY HOSPITAL", new Vector3(3.89f, 8.5f, -1.55f), 4.5f, new Color(.08f, .26f, .22f));
        for (int i = 0; i < 3; i++)
            Box(hospital.transform, "Roof ventilation unit", new Vector3(-1.9f+1.6f*i, 9.43f, 2.45f), new Vector3(1.15f, .75f, 2.4f), metal);

        // Join the static facade meshes by material and retain the simpler box colliders.
        foreach (var group in hospital.GetComponentsInChildren<MeshRenderer>().Where(r => r.GetComponent<MeshFilter>()).GroupBy(r => r.sharedMaterial).ToArray())
        {
            var merged = new Mesh { name = "Valley hospital - " + group.Key.name };
            merged.CombineMeshes(group.Select(r => new CombineInstance {
                mesh = r.GetComponent<MeshFilter>().sharedMesh, transform = r.localToWorldMatrix
            }).ToArray());
            string path = Assets + "/Hospital " + group.Key.name + ".asset";
            AssetDatabase.CreateAsset(merged, path);
            var child = new GameObject(group.Key.name, typeof(MeshFilter), typeof(MeshRenderer));
            child.transform.SetParent(hospital.transform, false);
            child.GetComponent<MeshFilter>().sharedMesh = merged;
            child.GetComponent<MeshRenderer>().sharedMaterial = group.Key;
            foreach (var face in group)
            {
                var block = face.gameObject;
                if (block.GetComponent<Collider>() == null) Object.DestroyImmediate(block);
                else
                {
                    Object.DestroyImmediate(block.GetComponent<MeshFilter>());
                    Object.DestroyImmediate(face);
                }
            }
        }
        return SavePrefab(hospital, "ValleyHospital");
    }

    private static GameObject AedPrefab()
    {
        var root = new GameObject("AED (delivery prop)");
        var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(AedAsset), root.transform);
        ApplyReviewedAedMaterials(model);
        var bounds = BoundsOf(model);
        model.transform.localScale *= .48f / bounds.size.y;
        bounds = BoundsOf(model);
        model.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
        return SavePrefab(root, "DeliveryAED");
    }

    private static void ApplyReviewedAedMaterials(GameObject prop)
    {
        const string materials = "Assets/_AirBridge/Environment/AssetPreview/Materials/Grab3D_AED_";
        Material Load(int number) => AssetDatabase.LoadAssetAtPath<Material>(materials + number + ".mat")
            ?? throw new InvalidOperationException("Missing reviewed AED material " + number);
        var renderers = prop.GetComponentsInChildren<Renderer>();
        renderers.Single(r => r.name == "defibrillator_body").sharedMaterials = new[] { Load(9) };
        renderers.Single(r => r.name == "defibrillator_display_glow").sharedMaterials = new[] { Load(10), Load(11), Load(12) };
    }

    public static string RefreshAedMaterials()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before editing the AED prefab.");
        string path = Assets + "/Prefabs/DeliveryAED.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try
        {
            ApplyReviewedAedMaterials(prefab);
            if (PrefabUtility.SaveAsPrefabAsset(prefab, path) == null)
                throw new InvalidOperationException("Could not save reviewed AED materials.");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        return path;
    }

    private static GameObject SavePrefab(GameObject root, string name)
    {
        var prefab = PrefabUtility.SaveAsPrefabAsset(root, Assets + "/Prefabs/" + name + ".prefab");
        Object.DestroyImmediate(root);
        if (prefab == null) throw new InvalidOperationException("Could not save " + name);
        return prefab;
    }

    private static void GroundTarget(GameObject owner, string name, Vector3 size, bool isTrigger)
    {
        var target = new GameObject(name, typeof(BoxCollider));
        target.transform.SetParent(owner.transform, false);
        target.transform.rotation = Quaternion.identity;
        target.transform.position = BoundsOf(owner).center;
        var box = target.GetComponent<BoxCollider>();
        box.size = size;
        box.isTrigger = isTrigger;
    }

    private static Text Reticle(FlightHud hud)
    {
        var go = new GameObject("Nearby interaction", typeof(RectTransform), typeof(Text), typeof(Outline));
        var rect = go.GetComponent<RectTransform>();
        rect.SetParent(hud.transform, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one*.5f;
        rect.sizeDelta = new Vector2(430, 65);
        rect.anchoredPosition = new Vector2(0, -20);
        var label = go.GetComponent<Text>();
        label.font = hud.navigation.font;
        label.fontSize = 22;
        label.alignment = TextAnchor.UpperCenter;
        label.color = Color.white;
        label.raycastTarget = false;
        go.GetComponent<Outline>().effectDistance = new Vector2(1, -1);
        go.SetActive(false);
        return label;
    }

    private static void Sign(Transform root, string text, Vector3 center, float width, Color color)
    {
        var sign = new GameObject(text, typeof(TextMesh));
        sign.transform.SetParent(root, false);
        sign.transform.localPosition = center;
        sign.transform.localRotation = Quaternion.Euler(0, -90, 0);
        var label = sign.GetComponent<TextMesh>();
        label.text = text;
        label.anchor = TextAnchor.MiddleCenter;
        label.alignment = TextAlignment.Center;
        label.fontSize = 80;
        label.color = color;
        FitSignWidth(sign, width);
    }

    private static void FitSignWidth(GameObject sign, float width)
    {
        sign.transform.localScale = Vector3.one;
        var bounds = sign.GetComponent<Renderer>().bounds;
        sign.transform.localScale = Vector3.one * (width / bounds.size.z);
    }

    public static string RefreshHospitalSigns()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play before editing the hospital prefab.");
        string path = Assets + "/Prefabs/ValleyHospital.prefab";
        var prefab = PrefabUtility.LoadPrefabContents(path);
        try
        {
            FitSignWidth(prefab.transform.Find("EMERGENCY").gameObject, 2.7f);
            FitSignWidth(prefab.transform.Find("VALLEY HOSPITAL").gameObject, 4.5f);
            if (PrefabUtility.SaveAsPrefabAsset(prefab, path) == null)
                throw new InvalidOperationException("Could not save hospital signage.");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }
        return path;
    }

    private static Bounds BoundsOf(GameObject obj)
    {
        var renderers = obj.GetComponentsInChildren<Renderer>();
        var bounds = renderers.First().bounds;
        foreach (var r in renderers.Skip(1)) bounds.Encapsulate(r.bounds);
        return bounds;
    }

    private static void Assign(Object component, params (string field, Object value)[] fields)
    {
        var serialized = new SerializedObject(component);
        foreach (var (field, value) in fields)
            serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static Transform Anchor(Transform parent, string name, Vector3 pos, float yaw)
    {
        var marker = new GameObject(name).transform;
        marker.SetParent(parent, true);
        marker.SetPositionAndRotation(pos, Quaternion.Euler(0, yaw, 0));
        return marker;
    }

    private static Material Material(string name, Color color, float smoothness = .2f)
    {
        string path = Assets+"/Materials/"+name+".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Smoothness", smoothness);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Box(Transform parent, string name, Vector3 position, Vector3 size, Material material, bool collision = false)
    {
        var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
        box.name = name;
        box.transform.SetParent(parent, false);
        box.transform.localPosition = position;
        box.transform.localScale = size;
        box.GetComponent<Renderer>().sharedMaterial = material;
        if (!collision) Object.DestroyImmediate(box.GetComponent<BoxCollider>());
    }
}
