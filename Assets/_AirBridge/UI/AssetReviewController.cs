using System;
using System.Collections.Generic;
using AirBridge.Drone;
using AirBridge.VR;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirBridge.UI
{
    /// <summary>Desktop-only, removable visual review surface. No mission or flight simulation.</summary>
    public sealed class AssetReviewController : MonoBehaviour
    {
        [Serializable]
        public sealed class Candidate
        {
            public string title;
            [TextArea] public string notes;
            public GameObject model;
        }

        public Candidate[] candidates;
        public Transform rig;
        public Transform desktopCamera;
        public Transform stage;
        public GameObject prototype;
        public MapSurveyStatus mapStatus;
        private WorkflowDemoInput input;
        private WorkflowDemoDrone movement;
        private DroneCameraView cameraView;
        private Vector3 savedPosition, savedCameraPosition;
        private Quaternion savedRotation, savedCameraRotation;
        private Vector3 target;
        private float distance, azimuth = 25f, elevation = 18f;
        private bool inspection;
        private bool baseline;
        private bool spin;
        private int selected;
        private string statistics;
        private bool[] packScaled;
        private InputAction keys;
        private readonly Queue<string> pendingKeys = new Queue<string>();
        public bool IsInspecting => inspection;
        public int SelectedIndex => selected;

        private void Start()
        {
            input = rig.GetComponent<WorkflowDemoInput>();
            movement = rig.GetComponent<WorkflowDemoDrone>();
            cameraView = rig.GetComponent<DroneCameraView>();
            packScaled = new bool[candidates.Length];
            foreach (var text in mapStatus.outputs) text.GetComponentInParent<Canvas>(true).gameObject.SetActive(false);
            keys = new InputAction("AssetReviewKeys", InputActionType.PassThrough);
            foreach (string key in new[] { "1", "2", "3", "4", "5", "tab", "v", "space", "f", "g" })
                keys.AddBinding("<Keyboard>/" + key);
            keys.performed += context => { if (context.ReadValue<float>() > 0.5f) pendingKeys.Enqueue(context.control.name); };
            keys.Enable();
            SelectCandidate(0);
            SetInspection(true);
        }

        public void SelectCandidate(int index)
        {
            selected = Mathf.Clamp(index, 0, candidates.Length - 1);
            baseline = false;
            RefreshModel();
        }

        public void ToggleBaseline()
        {
            if (selected != 0) return;
            baseline = !baseline;
            RefreshModel();
        }

        public void TogglePackScale()
        {
            if (selected != 2 && selected != 3) return;
            var model = candidates[selected].model;
            packScaled[selected] = !packScaled[selected];
            model.transform.localScale *= packScaled[selected] ? 10f : 0.1f;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            Bounds bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            model.transform.position += stage.position - new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            FrameSelection();
        }

        private void RefreshModel()
        {
            for (int i = 0; i < candidates.Length; i++)
                candidates[i].model.SetActive(i == selected && !baseline);
            prototype.SetActive(baseline);
            FrameSelection();
        }

        public void FrameSelection()
        {
            GameObject model = baseline ? prototype : candidates[selected].model;
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) throw new InvalidOperationException("Candidate has no renderers: " + model.name);
            Bounds bounds = renderers[0].bounds;
            var materials = new HashSet<Material>();
            long triangles = 0;
            foreach (var renderer in renderers)
            {
                bounds.Encapsulate(renderer.bounds);
                foreach (var material in renderer.sharedMaterials) if (material != null) materials.Add(material);
                Mesh mesh = renderer is SkinnedMeshRenderer skin ? skin.sharedMesh : renderer.GetComponent<MeshFilter>()?.sharedMesh;
                if (mesh != null)
                    for (int s = 0; s < mesh.subMeshCount; s++) triangles += (long)mesh.GetIndexCount(s) / 3;
            }
            target = bounds.center;
            distance = Mathf.Max(0.8f, bounds.extents.magnitude * 2.7f);
            statistics = $"Size (m): {bounds.size.x:0.00} x {bounds.size.y:0.00} x {bounds.size.z:0.00}\n" +
                $"Triangles: {triangles:N0} | Renderers: {renderers.Length}\nMaterials: {materials.Count} | Display scale: {(packScaled[selected] ? "10x" : "1x")}";
            if (inspection) ApplyOrbit();
        }

        public void SetInspection(bool enabled)
        {
            if (inspection == enabled) return;
            if (enabled)
            {
                savedPosition = rig.position; savedRotation = rig.rotation;
                savedCameraPosition = desktopCamera.localPosition; savedCameraRotation = desktopCamera.localRotation;
                input.enabled = false; movement.enabled = false; cameraView.enabled = false; mapStatus.enabled = false;
                cameraView.DroneVisual.SetActive(false);
                inspection = true;
                ApplyOrbit();
            }
            else
            {
                rig.SetPositionAndRotation(savedPosition, savedRotation);
                desktopCamera.SetLocalPositionAndRotation(savedCameraPosition, savedCameraRotation);
                inspection = false;
                cameraView.DroneVisual.SetActive(cameraView.IsThirdPerson);
                cameraView.enabled = true; mapStatus.enabled = true; movement.enabled = true; input.enabled = true;
            }
        }

        private void Update()
        {
            while (pendingKeys.Count > 0)
            {
                string key = pendingKeys.Dequeue();
                // Input System digit paths are "1"–"5"; digit1Key is a C# property, not a path.
                if (key.Length == 1 && key[0] >= '1' && key[0] <= '5') SelectCandidate(key[0] - '1');
                else if (key == "tab") SetInspection(!inspection);
                else if (key == "v") ToggleBaseline();
                else if (key == "space") spin = !spin;
                else if (key == "f") FrameSelection();
                else if (key == "g") TogglePackScale();
            }
            if (!inspection) return;
            var keyboard = Keyboard.current;
            if (keyboard != null)
            {
                azimuth += ((keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0)) * 65f * Time.deltaTime;
                elevation = Mathf.Clamp(elevation + ((keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0)) * 50f * Time.deltaTime, -15f, 80f);
                float zoom = (keyboard.minusKey.isPressed ? 1 : 0) - (keyboard.equalsKey.isPressed ? 1 : 0);
                distance = Mathf.Clamp(distance * Mathf.Exp(zoom * Time.deltaTime), 0.15f, 100f);
            }
            if (spin) azimuth += 20f * Time.deltaTime;
            ApplyOrbit();
        }

        private void ApplyOrbit()
        {
            Quaternion rotation = Quaternion.Euler(elevation, azimuth, 0);
            desktopCamera.SetPositionAndRotation(target - rotation * Vector3.forward * distance, rotation);
        }

        private void OnGUI()
        {
            // IMGUI is limited to this developer review scene, not the normal demo HUD.
            float scale = Mathf.Clamp(Screen.width / 1440f, 0.8f, 1.5f);
            GUI.matrix = Matrix4x4.Scale(Vector3.one * scale);
            GUILayout.BeginArea(new Rect(16, 16, 322, 540), GUI.skin.box);
            GUILayout.Label("AIRBRIDGE / ASSET REVIEW");
            GUILayout.Label("Visual trial — desktop only");
            for (int i = 0; i < candidates.Length; i++)
                if (GUILayout.Button($"{i + 1}  {candidates[i].title}")) SelectCandidate(i);
            GUILayout.Space(8);
            GUILayout.Label(baseline ? "ORIGINAL PRIMITIVE DRONE" : candidates[selected].title.ToUpperInvariant());
            GUILayout.Label(statistics);
            GUILayout.Label(candidates[selected].notes, new GUIStyle(GUI.skin.label) { wordWrap = true });
            if (selected == 0 && GUILayout.Button("V  Original / candidate drone")) ToggleBaseline();
            if ((selected == 2 || selected == 3) && GUILayout.Button("G  Pack scale 1x / 10x")) TogglePackScale();
            if (GUILayout.Button(inspection ? "Tab  Fly in the map" : "Tab  Inspect selected asset")) SetInspection(!inspection);
            if (GUILayout.Button("F  Fit selection")) FrameSelection();
            if (GUILayout.Button(spin ? "Space  Stop orbit" : "Space  Auto orbit")) spin = !spin;
            GUILayout.Label(inspection ? "Arrows: orbit | +/-: zoom\n1–5: select | V: drone comparison" : "WASD: move | Arrows: look\nQ/E: height | C: view | R: reset");
            GUILayout.Label("1m grid | 1.8m height reference\nNo new physics, grab or animations\nQuest performance not evaluated");
            GUILayout.EndArea();
            float width = Screen.width / scale, height = Screen.height / scale;
            GUI.Label(new Rect(width - 635, height - 95, 625, 85),
                "© OpenStreetMap contributors / ODbL / openstreetmap.org/copyright\n" +
                "Produced using Copernicus WorldDEM-30 © DLR e.V. 2010-2014 and\n" +
                "© Airbus Defence and Space GmbH 2014-2018 provided under COPERNICUS\n" +
                "by the European Union and ESA; all rights reserved",
                new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 11, wordWrap = true });
        }

        private void OnDestroy()
        {
            keys?.Dispose();
        }
    }
}
