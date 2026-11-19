using System;
using System.IO;
using AirBridge.Drone;
using AirBridge.Environment.Geography;
using AirBridge.UI;
using AirBridge.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AirBridge.Editor
{
    public static class MapCameraSetup
    {
        private const string ScenePath = "Assets/_AirBridge/Scenes/GangwonMap.unity";
        private const string PrefabPath = "Assets/_AirBridge/Drone/SurveyDrone.prefab";

        [MenuItem("AirBridge/Maps/Apply Camera Toggle")]
        public static void Apply()
        {
            if (EditorApplication.isPlaying)
                throw new InvalidOperationException("Stop Play before configuring the map camera.");
            for (int i = 0; i < SceneManager.sceneCount; i++)
                if (SceneManager.GetSceneAt(i).isDirty)
                    throw new InvalidOperationException("Save open scenes before configuring the map camera.");

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var rig = UnityEngine.Object.FindFirstObjectByType<MapTileStreamer>().focus;
            var view = rig.GetComponent<DroneCameraView>();
            if (view != null)
                return; // Explicit, one-time migration; do not overwrite later camera/model edits.

            var desktop = rig.Find("Desktop Survey Camera");
            Transform quest = null;
            foreach (Transform child in rig)
                if (child.name.StartsWith("Quest Survey Origin", StringComparison.Ordinal)) quest = child;
            if (desktop == null || quest == null)
                throw new InvalidOperationException("Map camera rig is incomplete.");

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (prefab == null)
            {
                var model = BuildPrototype();
                try { prefab = PrefabUtility.SaveAsPrefabAsset(model, PrefabPath); }
                finally { UnityEngine.Object.DestroyImmediate(model); }
            }
            var visual = (GameObject)PrefabUtility.InstantiatePrefab(prefab, rig);
            visual.name = "Drone Visual (replaceable prefab)";
            visual.SetActive(false);
            view = rig.gameObject.AddComponent<DroneCameraView>();
            view.Configure(desktop, quest, visual);
            var input = rig.GetComponent<WorkflowDemoInput>();
            input.ConfigureCameraView(view);
            var status = UnityEngine.Object.FindFirstObjectByType<MapSurveyStatus>();
            status.cameraView = view;
            EditorUtility.SetDirty(view);
            EditorUtility.SetDirty(input);
            EditorUtility.SetDirty(status);
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save camera setup.");
            AssetDatabase.SaveAssets();
            Debug.Log("AIRBRIDGE_CAMERA_TOGGLE_READY: C / right B; replaceable SurveyDrone prefab.");
        }

        private static GameObject BuildPrototype()
        {
            var root = new GameObject("SurveyDrone");
            Material blue = Material("DroneBlue"), dark = Material("RotorDark"), orange = Material("Orange");
            Part(root, "Body", PrimitiveType.Cube, Vector3.zero, new Vector3(1.2f, 0.35f, 1.8f), blue);
            Part(root, "Front marker", PrimitiveType.Cube, new Vector3(0, 0.05f, 0.95f), new Vector3(0.7f, 0.25f, 0.15f), orange);
            Part(root, "Camera", PrimitiveType.Sphere, new Vector3(0, -0.25f, 0.75f), Vector3.one * 0.35f, dark);
            for (int side = -1; side <= 1; side += 2)
                for (int end = -1; end <= 1; end += 2)
                {
                    Vector3 motor = new Vector3(side * 1.35f, 0.12f, end);
                    var arm = Part(root, "Arm", PrimitiveType.Cube, motor * 0.5f,
                        new Vector3(0.16f, 0.12f, motor.magnitude), dark);
                    arm.transform.localRotation = Quaternion.LookRotation(motor);
                    Part(root, "Rotor", PrimitiveType.Cylinder, motor, new Vector3(1.05f, 0.035f, 1.05f), dark);
                    Part(root, "Motor", PrimitiveType.Cylinder, motor + Vector3.up * 0.06f, new Vector3(0.2f, 0.12f, 0.2f), orange);
                }
            return root;
        }

        private static Material Material(string name) =>
            AssetDatabase.LoadAssetAtPath<Material>($"Assets/_AirBridge/Environment/Materials/{name}.mat");

        private static GameObject Part(GameObject parent, string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material)
        {
            var part = GameObject.CreatePrimitive(shape);
            part.name = name;
            part.transform.SetParent(parent.transform, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            part.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(part.GetComponent<Collider>());
            return part;
        }
    }
}
