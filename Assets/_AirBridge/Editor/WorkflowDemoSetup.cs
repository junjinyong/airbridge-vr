using System;
using System.IO;
using AirBridge.Drone;
using AirBridge.UI;
using AirBridge.VR;
using Unity.XR.CoreUtils;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
using Object = UnityEngine.Object;

namespace AirBridge.Editor
{
    /// <summary>One-time bootstrap and reproducible build entry points. Never runs on import.</summary>
    public static class WorkflowDemoSetup
    {
        public const string ScenePath = "Assets/_AirBridge/Scenes/WorkflowDemo.unity";
        private const string RenderingPath = "Assets/_AirBridge/Core/Rendering";
        private const string MaterialPath = "Assets/_AirBridge/Environment/Materials";

        [MenuItem("AirBridge/Setup/Create Workflow Demo (once)")]
        public static void Initialize()
        {
            if (File.Exists(ScenePath))
                throw new InvalidOperationException("The demo scene already exists. Open it; do not reinitialize a working project.");

            Directory.CreateDirectory(MaterialPath);
            Directory.CreateDirectory("Assets/XR/Settings");
            AssetDatabase.Refresh();
            if (AssetDatabase.IsValidFolder("Assets/Settings") && !AssetDatabase.IsValidFolder(RenderingPath))
            {
                string error = AssetDatabase.MoveAsset("Assets/Settings", RenderingPath);
                if (!string.IsNullOrEmpty(error))
                    throw new InvalidOperationException(error);
            }

            ConfigureProject();
            CreateScene();
            AssetDatabase.SaveAssets();
            Debug.Log("AIRBRIDGE_INITIALIZE_OK: " + ScenePath);
        }

        private static void ConfigureProject()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            PlayerSettings.companyName = "AirBridge";
            PlayerSettings.productName = "AirBridge Workflow Demo";
            PlayerSettings.bundleVersion = "0.1.0";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "edu.snu.airbridge.workflowdemo");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel32;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan });

            var pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(RenderingPath + "/Mobile_RPAsset.asset");
            if (pipeline == null)
                throw new InvalidOperationException("The URP template's mobile render pipeline asset is missing.");
            pipeline.supportsHDR = false;
            pipeline.msaaSampleCount = 2;
            GraphicsSettings.defaultRenderPipeline = pipeline;
            int previousQuality = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; ++i)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = pipeline;
            }
            QualitySettings.SetQualityLevel(previousQuality, false);
            EditorUtility.SetDirty(pipeline);

            ConfigureXR();
        }

        private static void ConfigureXR()
        {
            const string path = "Assets/XR/Settings/XRGeneralSettingsPerBuildTarget.asset";
            var targets = AssetDatabase.LoadAssetAtPath<XRGeneralSettingsPerBuildTarget>(path);
            if (targets == null)
            {
                targets = ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                AssetDatabase.CreateAsset(targets, path);
            }
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey, targets, true);

            foreach (BuildTargetGroup group in new[] { BuildTargetGroup.Standalone, BuildTargetGroup.Android })
            {
                if (!targets.HasSettingsForBuildTarget(group))
                    targets.CreateDefaultSettingsForBuildTarget(group);
                if (!targets.HasManagerSettingsForBuildTarget(group))
                    targets.CreateDefaultManagerSettingsForBuildTarget(group);
                var settings = targets.SettingsForBuildTarget(group);
                settings.InitManagerOnStart = group == BuildTargetGroup.Android;
                EditorUtility.SetDirty(settings);
            }
            var android = targets.SettingsForBuildTarget(BuildTargetGroup.Android);
            if (!XRPackageMetadataStore.AssignLoader(android.AssignedSettings,
                    "UnityEngine.XR.OpenXR.OpenXRLoader", BuildTargetGroup.Android))
                throw new InvalidOperationException("Could not assign the Android OpenXR loader.");

            // Public package API creates the feature assets as the XR settings UI would.
            FeatureHelpers.RefreshFeatures(BuildTargetGroup.Android);
            var openXR = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            var quest = openXR.GetFeature<MetaQuestFeature>();
            var touch = openXR.GetFeature<OculusTouchControllerProfile>();
            if (quest == null || touch == null)
                throw new InvalidOperationException("Meta Quest and Touch interaction features were not created.");
            quest.enabled = true;
            touch.enabled = true;
            openXR.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
            EditorUtility.SetDirty(quest);
            EditorUtility.SetDirty(touch);
            EditorUtility.SetDirty(openXR);
            EditorUtility.SetDirty(targets);
        }

        private static void CreateScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var floor = Material("Floor", new Color(0.22f, 0.28f, 0.33f));
            var blue = Material("DroneBlue", new Color(0.12f, 0.55f, 0.95f));
            var orange = Material("Orange", new Color(1f, 0.43f, 0.12f));
            var green = Material("LandingGreen", new Color(0.15f, 0.72f, 0.45f));
            var dark = Material("RotorDark", new Color(0.07f, 0.1f, 0.14f));
            Shape("Ground", PrimitiveType.Plane, Vector3.zero, new Vector3(0.8f, 1f, 0.8f), floor);
            Shape("Orange Cube", PrimitiveType.Cube, new Vector3(-1.5f, 0.35f, 1f), Vector3.one * 0.7f, orange);
            Shape("Green Sphere", PrimitiveType.Sphere, new Vector3(1.5f, 0.4f, 1f), Vector3.one * 0.8f, green);
            Shape("Landing Pad", PrimitiveType.Cylinder, new Vector3(0f, 0.04f, 1f), new Vector3(1.2f, 0.04f, 1.2f), green);

            var droneObject = new GameObject("Demo Drone");
            droneObject.transform.position = new Vector3(0f, 1.4f, 1f);
            var drone = droneObject.AddComponent<WorkflowDemoDrone>();
            Shape("Body", PrimitiveType.Cube, Vector3.zero, new Vector3(0.55f, 0.16f, 0.45f), blue, droneObject.transform);
            for (int i = 0; i < 4; i++)
                Shape("Rotor " + (i + 1), PrimitiveType.Cylinder,
                    new Vector3(i % 2 == 0 ? -0.3f : 0.3f, 0.1f, i < 2 ? -0.25f : 0.25f),
                    new Vector3(0.24f, 0.015f, 0.24f), dark, droneObject.transform);

            var controls = new GameObject("Demo Controls");
            controls.AddComponent<WorkflowDemoInput>().Configure(drone);
            GameObject desktop = MakeCamera("Desktop View", new Vector3(0f, 3.1f, -6.5f));
            desktop.transform.LookAt(new Vector3(0f, 1.4f, 1f));
            GameObject quest = CreateQuestView();
            controls.AddComponent<WorkflowDemoView>().Configure(desktop, quest);
            CreateReadout(drone);

            var lightObject = new GameObject("Sun");
            var sun = lightObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.5f;
            sun.shadows = LightShadows.None;
            lightObject.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.55f, 0.6f, 0.7f);

            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new InvalidOperationException("Could not save the demo scene.");
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Selection.activeGameObject = droneObject;
        }

        private static GameObject CreateQuestView()
        {
            var root = new GameObject("Quest View (Android only)");
            root.SetActive(false);
            root.transform.position = new Vector3(0f, 0f, -2f);
            var offset = new GameObject("Camera Offset");
            offset.transform.SetParent(root.transform, false);
            var cameraObject = MakeCamera("Quest Camera", Vector3.zero);
            cameraObject.transform.SetParent(offset.transform, false);
            AddTracking(cameraObject, "<XRHMD>", true);
            var origin = root.AddComponent<XROrigin>();
            origin.CameraFloorOffsetObject = offset;
            origin.Camera = cameraObject.GetComponent<Camera>();
            origin.CameraYOffset = 1.6f;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            return root;
        }

        private static void AddTracking(GameObject target, string device, bool head)
        {
            var driver = target.AddComponent<TrackedPoseDriver>();
            driver.positionInput = new InputActionProperty(new InputAction("Position", InputActionType.Value,
                device + (head ? "/centerEyePosition" : "/devicePosition"), expectedControlType: "Vector3"));
            driver.rotationInput = new InputActionProperty(new InputAction("Rotation", InputActionType.Value,
                device + (head ? "/centerEyeRotation" : "/deviceRotation"), expectedControlType: "Quaternion"));
            driver.trackingStateInput = new InputActionProperty(new InputAction("Tracking State", InputActionType.Value,
                device + "/trackingState", expectedControlType: "Integer"));
        }

        private static GameObject MakeCamera(string name, Vector3 position)
        {
            var result = new GameObject(name);
            result.tag = "MainCamera";
            result.transform.position = position;
            var camera = result.AddComponent<Camera>();
            camera.fieldOfView = 55f;
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 50f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.1f, 0.16f, 0.23f);
            result.AddComponent<AudioListener>();
            result.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = false;
            return result;
        }

        private static void CreateReadout(WorkflowDemoDrone drone)
        {
            var board = new GameObject("Demo Instructions", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            board.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var rect = board.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1000f, 320f);
            rect.position = new Vector3(0f, 2.6f, 2.7f);
            rect.localScale = Vector3.one * 0.006f;
            board.AddComponent<Image>().color = new Color(0.025f, 0.055f, 0.09f, 0.96f);
            AddText(board.transform, "AIRBRIDGE | WORKFLOW DEMO", 95f, 60, Color.white);
            AddText(board.transform, "PC: WASD or arrows → move | Q ↓ E ↑ | R → reset\nQuest: left stick → move | right stick → height | A → reset", 0f, 34, new Color(0.75f, 0.85f, 0.95f));
            var output = AddText(board.transform, "Press Play to start the demo", -100f, 34, new Color(0.3f, 0.8f, 1f));
            board.AddComponent<WorkflowDemoReadout>().Configure(drone, output);
        }

        private static Text AddText(Transform parent, string value, float y, int size, Color color)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rect = go.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(960f, 100f);
            rect.anchoredPosition = new Vector2(0f, y);
            var text = go.AddComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = color;
            text.text = value;
            return text;
        }

        private static Material Material(string name, Color color)
        {
            var material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            material.name = name;
            material.color = color;
            AssetDatabase.CreateAsset(material, MaterialPath + "/" + name + ".mat");
            return material;
        }

        private static GameObject Shape(string name, PrimitiveType type, Vector3 position, Vector3 scale,
            Material material, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        [MenuItem("AirBridge/Build/Android Quest APK")]
        public static void BuildAndroid()
        {
            Build(BuildTarget.Android, "Artifacts/Builds/Android/AirBridgeDemo.apk");
        }

        [MenuItem("AirBridge/Build/Linux Desktop")]
        public static void BuildLinux()
        {
            Build(BuildTarget.StandaloneLinux64, "Artifacts/Builds/Linux/AirBridgeDemo.x86_64");
        }

        private static void Build(BuildTarget target, string output)
        {
            if (!File.Exists(ScenePath))
                throw new InvalidOperationException("Open the committed demo scene; bootstrap has not completed.");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath }, locationPathName = output, target = target,
                options = BuildOptions.Development
            });
            string summary = $"{target}: {report.summary.result}, {report.summary.totalErrors} errors, {report.summary.totalSize} bytes";
            File.WriteAllText(Path.Combine(Path.GetDirectoryName(output), "build-summary.txt"), summary + "\n");
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(summary);
            Debug.Log("AIRBRIDGE_BUILD_OK: " + summary);
        }
    }
}
