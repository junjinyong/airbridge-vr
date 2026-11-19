using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AirBridge.Environment.Geography;
using AirBridge.UI;
using AirBridge.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class AirBridgeAssetReview
{
    private const string Root = "Assets/_AirBridge/Environment/AssetPreview";
    private const string ScenePath = "Assets/_AirBridge/Scenes/AssetReview.unity";
    private static readonly Dictionary<Material, Material> Materials = new Dictionary<Material, Material>();

    public static string Build()
    {
        if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
        for (int i = 0; i < SceneManager.sceneCount; i++)
            if (SceneManager.GetSceneAt(i).isDirty) throw new InvalidOperationException("Save open scenes first.");
        if (File.Exists(ScenePath)) throw new InvalidOperationException("Review scene already exists; open it instead of overwriting edits.");
        Directory.CreateDirectory(Root + "/Materials");
        AssetDatabase.Refresh();
        string[] files = {
            Root + "/ThirdParty/Innerscene/Drone.obj",
            Root + "/ThirdParty/Grab3D/AED.fbx",
            Root + "/ThirdParty/KenneySuburban/building-type-a.fbx",
            Root + "/ThirdParty/KenneyRoads/road-straight.fbx",
            Root + "/ThirdParty/Quaternius/Superhero_Male_FullBody.fbx"
        };
        foreach (string file in files)
        {
            var importer = (ModelImporter)AssetImporter.GetAtPath(file);
            if (importer == null) throw new FileNotFoundException(file);
            if (file.EndsWith(".obj")) importer.importNormals = ModelImporterNormals.Calculate;
            Directory.CreateDirectory(Path.GetDirectoryName(file) + "/Textures");
            AssetDatabase.Refresh();
            importer.ExtractTextures(Path.GetDirectoryName(file) + "/Textures");
            importer.SaveAndReimport();
        }
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "/ThirdParty" }))
        {
            var importer = (TextureImporter)AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid));
            importer.maxTextureSize = 1024;
            if (importer.assetPath.Contains("_Normal") || importer.assetPath.Contains("_normal"))
                importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
        }
        Scene original = EditorSceneManager.OpenScene("Assets/_AirBridge/Scenes/GangwonMap.unity");
        if (!EditorSceneManager.SaveScene(original, ScenePath, true)) throw new IOException("Could not copy map scene.");
        Scene reviewScene = EditorSceneManager.OpenScene(ScenePath);
        var streamer = UnityEngine.Object.FindFirstObjectByType<MapTileStreamer>();
        var status = UnityEngine.Object.FindFirstObjectByType<MapSurveyStatus>();
        var rig = streamer.focus;
        Vector3 origin = new Vector3(0, status.heightfield.Sample(0, -650) + 25f, -650);
        var review = new GameObject("Asset review (removable desktop trial)").AddComponent<AssetReviewController>();
        review.rig = rig;
        review.desktopCamera = rig.Find("Desktop Survey Camera");
        review.mapStatus = status;
        review.stage = new GameObject("Inspection stage").transform;
        review.stage.position = origin;
        review.stage.SetParent(review.transform);
        review.candidates = new AssetReviewController.Candidate[files.Length];
        string[] names = { "Innerscene drone", "Grab3D AED", "Kenney suburban house", "Kenney road", "Quaternius base character" };
        string[] notes = {
            "CC0 | Source GLB converted to OBJ.\nNo cargo bay, rotor animation or flight physics. V compares the original primitive at its native scale.",
            "CC0 | Includes wall holder.\nVisual only: no movable parts or validated AED procedure.",
            "CC0 | Pack units, not life-size architecture.\nRequires scale adaptation. Evaluate style against Gangwon terrain; not a replacement of OSM footprints.",
            "CC0 | Pack units: one modular straight road.\nRequires scale adaptation. Not snapped to OSM roads or adapted to sloping terrain.",
            "CC0 Standard edition | Rigged base body.\nClothing and delivery animations are not included. Static bind-pose preview; retargeting untested."
        };
        for (int i = 0; i < files.Length; i++)
        {
            var model = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(files[i]));
            model.name = names[i]; model.transform.SetParent(review.stage, false);
            if (i == 1) model.transform.localRotation = Quaternion.AngleAxis(180, Vector3.up) * model.transform.localRotation;
            AdaptMaterials(model, files[i]);
            Ground(model, origin);
            model.SetActive(i == 0);
            review.candidates[i] = new AssetReviewController.Candidate { title = names[i], notes = notes[i], model = model };
        }
        review.prototype = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_AirBridge/Drone/SurveyDrone.prefab"));
        review.prototype.name = "Original primitive drone (native scale)";
        review.prototype.transform.SetParent(review.stage, false);
        Ground(review.prototype, origin); review.prototype.SetActive(false);
        var floorMaterial = Lit("ReviewFloor", new Color(0.18f, 0.23f, 0.27f));
        Cube("Review platform", origin + new Vector3(0, -0.15f, 0), new Vector3(24, 0.2f, 24), floorMaterial, review.stage);
        var gridMaterial = Lit("ReviewGrid", new Color(0.35f, 0.43f, 0.48f));
        for (int i = -12; i <= 12; i++)
        {
            Cube("1m grid X", origin + new Vector3(i, -0.035f, 0), new Vector3(0.015f, 0.01f, 24), gridMaterial, review.stage);
            Cube("1m grid Z", origin + new Vector3(0, -0.035f, i), new Vector3(24, 0.01f, 0.015f), gridMaterial, review.stage);
        }
        Cube("1.8m height reference", origin + new Vector3(-2.5f, 0.9f, 0), new Vector3(0.08f, 1.8f, 0.08f), Lit("ScaleReference", new Color(1f, 0.65f, 0.15f)), review.stage);
        EditorSceneManager.MarkSceneDirty(reviewScene);
        EditorSceneManager.SaveScene(reviewScene);
        AssetDatabase.SaveAssets();
        return ScenePath;
    }

    private static void Ground(GameObject model, Vector3 origin)
    {
        var renderers = model.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0) throw new InvalidOperationException("No mesh in " + model.name);
        Bounds bounds = renderers[0].bounds;
        foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
        model.transform.position += origin - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
    }

    private static void AdaptMaterials(GameObject model, string file)
    {
        foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>(true))
        {
            Material[] assigned = renderer.sharedMaterials;
            for (int i = 0; i < assigned.Length; i++)
            {
                var original = assigned[i];
                if (original == null) throw new InvalidOperationException("Missing source material in " + file);
                if (!Materials.TryGetValue(original, out Material material))
                {
                    Color color = original.HasProperty("_Color") ? original.color : Color.white;
                    Texture texture = original.mainTexture;
                    string directory = Path.GetDirectoryName(file);
                    if (file.Contains("Kenney")) texture = AssetDatabase.LoadAssetAtPath<Texture2D>(directory + "/Textures/colormap.png");
                    if (file.Contains("Quaternius"))
                        texture = AssetDatabase.LoadAssetAtPath<Texture2D>(directory + (original.name.ToLowerInvariant().Contains("eye") ? "/T_Eye_Brown.png" : "/T_Superhero_Male_Ligh.png"));
                    material = Lit(model.name.Replace(' ', '_') + "_" + Materials.Count, texture != null ? Color.white : color);
                    if (texture != null) material.SetTexture("_BaseMap", texture);
                    if (file.Contains("Quaternius") && renderer.name == "SuperHero_Male")
                    {
                        material.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(directory + "/T_Superhero_Male_Normal.png"));
                        material.EnableKeyword("_NORMALMAP");
                    }
                    material.SetFloat("_Smoothness", 0.25f);
                    material.SetFloat("_Cull", 0);
                    Materials.Add(original, material);
                }
                assigned[i] = material;
            }
            renderer.sharedMaterials = assigned;
        }
    }

    private static Material Lit(string name, Color color)
    {
        string path = Root + "/Materials/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;
        material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name };
        material.SetColor("_BaseColor", color);
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    private static void Cube(string name, Vector3 position, Vector3 scale, Material material, Transform parent)
    {
        var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
        cube.name = name; cube.transform.SetParent(parent, false);
        cube.transform.position = position; cube.transform.localScale = scale;
        cube.GetComponent<Renderer>().sharedMaterial = material;
        UnityEngine.Object.DestroyImmediate(cube.GetComponent<Collider>());
    }
}
