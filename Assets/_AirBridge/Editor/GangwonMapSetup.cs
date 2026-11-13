using System;
using System.Collections.Generic;
using System.IO;
using AirBridge.Drone;
using AirBridge.Environment.Geography;
using AirBridge.UI;
using AirBridge.VR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace AirBridge.Editor
{
    public static class GangwonMapSetup
    {
        public const string ScenePath = "Assets/_AirBridge/Scenes/GangwonMap.unity";
        public const string TileDirectory = "Assets/_AirBridge/Scenes/GangwonTiles";
        private const string AssetDirectory = "Assets/_AirBridge/Environment/Geography/InjeDemo";

        [MenuItem("AirBridge/Maps/Create Gangwon Prototype (once)")]
        public static void CreatePrototype()
        {
            if (EditorApplication.isPlaying || File.Exists(ScenePath))
                throw new InvalidOperationException("Stop Play first. The map generator never overwrites an existing map scene.");
            foreach (Scene scene in OpenScenes())
                if (scene.isDirty)
                    throw new InvalidOperationException("Save your open scenes before map generation.");
            string source = "data/processed/inje-demo/";
            if (!File.Exists(source + "heightmap.json") || !File.Exists(source + "features.json"))
                throw new FileNotFoundException("Run tools/geodata/prepare_map.py or restore the shared processed inputs first.");
            Directory.CreateDirectory(AssetDirectory);
            Directory.CreateDirectory(TileDirectory);
            AssetDatabase.Refresh();
            var map = ScriptableObject.CreateInstance<MapHeightfield>();
            JsonUtility.FromJsonOverwrite(File.ReadAllText(source + "heightmap.json"), map);
            if (map.heights.Length != map.resolution * map.resolution || map.size != 2000 || map.resolution != 129)
                throw new InvalidDataException("The prototype expects the documented 2km, 129x129 heightfield.");
            AssetDatabase.CreateAsset(map, AssetDirectory + "/Heightfield.asset");
            var features = JsonUtility.FromJson<GeographicFeatures>(File.ReadAllText(source + "features.json"));
            Material terrain = Material("Terrain", new Color(0.30f, 0.43f, 0.24f));
            Material road = Material("Roads", new Color(0.21f, 0.23f, 0.24f));
            Material water = Material("Water", new Color(0.13f, 0.43f, 0.64f));
            Material building = Material("Buildings", new Color(0.78f, 0.65f, 0.49f));
            var coarse = new Mesh[16]; var paths = new string[16];
            int skippedBuildings = 0;
            for (int z = 0; z < 4; z++)
                for (int x = 0; x < 4; x++)
                {
                    int index = z * 4 + x;
                    Rect bounds = new Rect(-1000 + x * 500, -1000 + z * 500, 500, 500);
                    coarse[index] = SaveMesh(GeographicMeshBuilder.Terrain(map, bounds, 8, $"Coarse_{x}_{z}"));
                    Scene tile = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                    MeshObject("DEM terrain", SaveMesh(GeographicMeshBuilder.Terrain(map, bounds, 32, $"Detail_{x}_{z}")), terrain);
                    MeshObject("OSM roads", SaveMesh(GeographicMeshBuilder.Roads(map, features.roads, bounds, false, $"Roads_{x}_{z}")), road);
                    MeshObject("OSM waterways (schematic width)", SaveMesh(GeographicMeshBuilder.Roads(map, features.roads, bounds, true, $"Water_{x}_{z}")), water);
                    MeshObject("OSM building footprints (approximate height)", SaveMesh(GeographicMeshBuilder.Buildings(map, features.buildings, bounds,
                        $"Buildings_{x}_{z}", out int skipped)), building);
                    skippedBuildings += skipped;
                    paths[index] = $"{TileDirectory}/Inje_{x}_{z}.unity";
                    if (!EditorSceneManager.SaveScene(tile, paths[index])) throw new IOException("Could not save tile scene");
                }

            Scene root = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var manager = new GameObject("Offline tile streaming (3 x 3 detail window)");
            var streamer = manager.AddComponent<MapTileStreamer>();
            streamer.tiles = new MapTileStreamer.Tile[16];
            for (int z = 0; z < 4; z++)
                for (int x = 0; x < 4; x++)
                {
                    int index = z * 4 + x;
                    GameObject background = MeshObject($"Coarse background {x}, {z}", coarse[index], terrain);
                    streamer.tiles[index] = new MapTileStreamer.Tile { x = x, z = z, scenePath = paths[index], background = background };
                }

            var rig = new GameObject("Survey Focus (not drone physics)");
            rig.transform.position = new Vector3(0, map.Sample(0, -650) + 650, -650);
            var movement = rig.AddComponent<WorkflowDemoDrone>();
            movement.ConfigureBounds(80, new Vector3(-950, 20, -950), new Vector3(950, 2000, 950));
            rig.AddComponent<WorkflowDemoInput>().ConfigureSurveyControls(movement);
            GameObject desktop = Camera("Desktop Survey Camera", rig.transform);
            desktop.transform.localRotation = Quaternion.Euler(40, 0, 0);
            var quest = new GameObject("Quest Survey Origin (unverified on device)");
            quest.SetActive(false); quest.transform.SetParent(rig.transform, false);
            var offset = new GameObject("Camera Offset"); offset.transform.SetParent(quest.transform, false);
            GameObject hmd = Camera("Quest Survey Camera", offset.transform);
            var driver = hmd.AddComponent<TrackedPoseDriver>();
            driver.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            driver.trackingStateInput = new InputActionProperty(new InputAction("Tracking", InputActionType.Value, "<XRHMD>/trackingState", expectedControlType: "Integer"));
            var origin = quest.AddComponent<XROrigin>();
            origin.CameraFloorOffsetObject = offset; origin.Camera = hmd.GetComponent<Camera>();
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            rig.AddComponent<WorkflowDemoView>().Configure(desktop, quest);
            streamer.focus = rig.transform;
            var status = manager.AddComponent<MapSurveyStatus>();
            status.focus = rig.transform; status.heightfield = map; status.streamer = streamer;
            status.outputs = new[] { Readout(desktop.transform), Readout(hmd.transform) };
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.intensity = 1.35f; sun.shadows = LightShadows.None;
            sun.transform.rotation = Quaternion.Euler(45, -35, 0);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.62f, 0.7f);

            if (!EditorSceneManager.SaveScene(root, ScenePath)) throw new IOException("Could not save map root");
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            foreach (string path in paths) scenes.Add(new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Artifacts/Geodata");
            File.WriteAllText("Artifacts/Geodata/generation.json", JsonUtility.ToJson(new GenerationReport {
                tileScenes = paths.Length, skippedBuildingFootprints = skippedBuildings,
                roadAndWaterSegments = features.roads.Length, sourceBuildingFootprints = features.buildings.Length }, true));
            Debug.Log($"AIRBRIDGE_MAP_CREATED: 16 tiles, {features.buildings.Length} source buildings, {skippedBuildings} unsupported footprints skipped.");
        }

        [Serializable] private sealed class GenerationReport
        { public int tileScenes, skippedBuildingFootprints, roadAndWaterSegments, sourceBuildingFootprints; }

        [MenuItem("AirBridge/Maps/Apply Survey Controls")]
        public static void ApplySurveyControls()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play before updating saved survey controls.");
            foreach (Scene open in OpenScenes())
                if (open.isDirty)
                    throw new InvalidOperationException("Save your open scenes before updating survey controls.");
            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var streamer = UnityEngine.Object.FindFirstObjectByType<MapTileStreamer>();
            var input = streamer.focus.GetComponent<WorkflowDemoInput>();
            input.ConfigureSurveyControls(streamer.focus.GetComponent<WorkflowDemoDrone>());
            EditorUtility.SetDirty(input);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene))
                throw new IOException("Could not save survey controls.");
        }

        private static IEnumerable<Scene> OpenScenes()
        { for (int i = 0; i < SceneManager.sceneCount; i++) yield return SceneManager.GetSceneAt(i); }

        private static Material Material(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, color = color };
            material.SetFloat("_Smoothness", 0.1f);
            AssetDatabase.CreateAsset(material, AssetDirectory + "/" + name + ".mat");
            return material;
        }
        private static Mesh SaveMesh(Mesh mesh)
        {
            if (mesh == null) return null;
            AssetDatabase.CreateAsset(mesh, AssetDirectory + "/" + mesh.name + ".asset");
            mesh.UploadMeshData(true); // No runtime CPU mesh copy is needed; there are no mesh colliders.
            return mesh;
        }
        private static GameObject MeshObject(string name, Mesh mesh, Material material)
        {
            if (mesh == null) return null;
            var go = new GameObject(name);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>(); renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off; renderer.receiveShadows = false;
            return go;
        }
        private static GameObject Camera(string name, Transform parent)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.tag = "MainCamera";
            var camera = go.AddComponent<Camera>(); camera.fieldOfView = 60; camera.nearClipPlane = 0.3f; camera.farClipPlane = 5000;
            camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.39f, 0.55f, 0.66f);
            camera.allowHDR = false; camera.allowMSAA = true;
            go.AddComponent<AudioListener>(); go.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            return go;
        }
        private static Text Readout(Transform camera)
        {
            var go = new GameObject("Map status and data credits", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(camera, false);
            var rect = go.GetComponent<RectTransform>(); rect.sizeDelta = new Vector2(1200, 290);
            rect.localPosition = new Vector3(0, -1.1f, 3); rect.localScale = Vector3.one * 0.0025f;
            go.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            go.AddComponent<Image>().color = new Color(0.02f, 0.04f, 0.06f, 0.92f);
            var textObject = new GameObject("Status", typeof(RectTransform)); textObject.transform.SetParent(go.transform, false);
            textObject.GetComponent<RectTransform>().sizeDelta = new Vector2(1160, 280);
            var text = textObject.AddComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 24; text.color = Color.white; text.alignment = TextAnchor.MiddleLeft;
            text.text = "Press Play to load nearby map tiles.";
            return text;
        }

        [MenuItem("AirBridge/Build/Gangwon Map Quest APK")]
        public static void BuildAndroid()
        {
            var scenes = new List<string> { ScenePath };
            for (int z = 0; z < 4; z++)
                for (int x = 0; x < 4; x++) scenes.Add($"{TileDirectory}/Inje_{x}_{z}.unity");
            const string output = "Artifacts/Builds/Gangwon/Android/AirBridgeGangwon.apk";
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = scenes.ToArray(), target = BuildTarget.Android, locationPathName = output, options = BuildOptions.Development });
            string summary = $"Android map: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize} bytes";
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(output), "build-summary.txt"), summary + "\n");
            if (report.summary.result != BuildResult.Succeeded) throw new InvalidOperationException(summary);
            Debug.Log("AIRBRIDGE_MAP_BUILD_OK: " + summary);
        }
    }
}
