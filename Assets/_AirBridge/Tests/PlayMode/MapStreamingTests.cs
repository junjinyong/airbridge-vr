using System.Collections;
using System.Collections.Generic;
using AirBridge.Drone;
using AirBridge.Environment.Geography;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TouchController = UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile.OculusTouchController;

namespace AirBridge.Tests
{
    public sealed class MapStreamingTests
    {
        [UnityTest]
        public IEnumerator UpDownLookInBothViewsWithoutMovingDroneOrTrackedHead()
        {
            yield return SceneManager.LoadSceneAsync("GangwonMap", LoadSceneMode.Single);
            yield return null;
            var rig = Object.FindFirstObjectByType<MapTileStreamer>().focus;
            var view = rig.GetComponent<DroneCameraView>();
            var desktop = rig.Find("Desktop Survey Camera");
            Transform head = null;
            foreach (var camera in rig.GetComponentsInChildren<Camera>(true))
                if (camera.name == "Quest Survey Camera") head = camera.transform;
            Assert.That(head, Is.Not.Null);
            rig.position = new Vector3(0, 900, 0);
            Vector3 position = rig.position;
            Quaternion heading = rig.rotation, firstRotation = desktop.localRotation;
            head.localPosition = new Vector3(0.15f, 1.7f, 0.2f);
            head.localRotation = Quaternion.Euler(12, 24, 3);
            Vector3 headPosition = head.localPosition;
            Quaternion headRotation = head.localRotation;
            var previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
                yield return new WaitForSeconds(0.2f);
                float firstPitch = Mathf.DeltaAngle(0f, desktop.localEulerAngles.x);
                Assert.That(firstPitch, Is.LessThan(firstRotation.eulerAngles.x - 5f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow));
                yield return new WaitForSeconds(0.2f);
                Assert.That(Mathf.DeltaAngle(0f, desktop.localEulerAngles.x), Is.GreaterThan(firstPitch + 5f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Quaternion rememberedFirst = desktop.localRotation;
                view.ToggleView();
                Vector3 chaseTarget = desktop.localPosition + desktop.localRotation * Vector3.forward
                    * Vector3.Distance(new Vector3(0, 0.4f, 1.5f), new Vector3(0, 3, -9));
                Vector3 originPosition = head.parent.parent.localPosition;
                float chasePitch = Mathf.DeltaAngle(0f, desktop.localEulerAngles.x);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.UpArrow));
                yield return new WaitForSeconds(0.2f);
                Assert.That(Mathf.DeltaAngle(0f, desktop.localEulerAngles.x), Is.LessThan(chasePitch - 5f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.DownArrow));
                yield return new WaitForSeconds(0.2f);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                Assert.That(Vector3.Dot(desktop.forward, (rig.TransformPoint(chaseTarget) - desktop.position).normalized), Is.GreaterThan(0.999f), "Orbit must keep looking at the drone.");
                view.AdjustPitch(1000f);
                Assert.That(Mathf.DeltaAngle(0f, desktop.localEulerAngles.x), Is.EqualTo(80f).Within(0.01f));
                view.AdjustPitch(-2000f);
                Assert.That(Mathf.DeltaAngle(0f, desktop.localEulerAngles.x), Is.EqualTo(-80f).Within(0.01f));
                Assert.That(head.parent.parent.localPosition, Is.EqualTo(originPosition), "Desktop look must not move the XR origin.");
                view.ToggleView();
                Assert.That(Quaternion.Angle(desktop.localRotation, rememberedFirst), Is.LessThan(0.01f), "Each view remembers its pitch.");
                view.AdjustPitch(1000f);
                Assert.That(Mathf.DeltaAngle(0f, desktop.localEulerAngles.x), Is.EqualTo(80f).Within(0.01f));
                view.AdjustPitch(-2000f);
                Assert.That(Mathf.DeltaAngle(0f, desktop.localEulerAngles.x), Is.EqualTo(-80f).Within(0.01f));
                Assert.That(Vector3.Distance(rig.position, position), Is.LessThan(0.01f));
                Assert.That(Quaternion.Angle(rig.rotation, heading), Is.LessThan(0.01f));
                Assert.That(head.localPosition, Is.EqualTo(headPosition));
                Assert.That(Quaternion.Angle(head.localRotation, headRotation), Is.LessThan(0.01f));
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null;
                Assert.That(Quaternion.Angle(desktop.localRotation, firstRotation), Is.LessThan(0.01f), "R restores the original look angle.");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            }
        }

        [UnityTest]
        public IEnumerator TouchControllersDriveMovementYawHeightAndPoseReset()
        {
            yield return SceneManager.LoadSceneAsync("GangwonMap", LoadSceneMode.Single);
            yield return null;
            var rig = Object.FindFirstObjectByType<MapTileStreamer>().focus;
            var movement = rig.GetComponent<WorkflowDemoDrone>();
            Quaternion originalRotation = rig.rotation;
            rig.position = new Vector3(0, 900, 0);
            const string layout = "AirBridgeTestOculusTouch";
            InputSystem.RegisterLayout<TouchController>(name: layout, matches: new InputDeviceMatcher()
                .WithInterface("XRInputV1").WithProduct("AirBridgeTestTouch(Left|Right)"));
            TouchController left = null, right = null;
            var previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            try
            {
                // XR descriptors supply the Axis2D/Stick child layout just as XR device discovery does.
                // Instantiating only the bare managed Touch type omits this runtime-derived layout.
                left = (TouchController)InputSystem.AddDevice(TouchDescription("Left"));
                right = (TouchController)InputSystem.AddDevice(TouchDescription("Right"));
                InputSystem.SetDeviceUsage(left, UnityEngine.InputSystem.CommonUsages.LeftHand);
                InputSystem.SetDeviceUsage(right, UnityEngine.InputSystem.CommonUsages.RightHand);
                Vector3 position = rig.position;
                InputSystem.QueueDeltaStateEvent(left.thumbstick, Vector2.up);
                yield return new WaitForSeconds(0.25f);
                Assert.That(rig.position.z, Is.GreaterThan(position.z + 5), "Left stick must translate.");
                InputSystem.QueueDeltaStateEvent(left.thumbstick, Vector2.zero);
                yield return null;

                position = rig.position;
                InputSystem.QueueDeltaStateEvent(right.thumbstick, new Vector2(0.1f, 0));
                yield return new WaitForSeconds(0.15f);
                Assert.That(Quaternion.Angle(rig.rotation, originalRotation), Is.LessThan(0.1f), "Small stick drift must not turn.");
                InputSystem.QueueDeltaStateEvent(right.thumbstick, Vector2.right);
                yield return new WaitForSeconds(0.3f);
                Assert.That(Mathf.DeltaAngle(originalRotation.eulerAngles.y, rig.eulerAngles.y), Is.GreaterThan(5), "Right stick X must turn.");
                Assert.That(Vector3.Distance(rig.position, position), Is.LessThan(0.01f), "Turning alone must not translate or climb.");

                Quaternion heading = rig.rotation;
                InputSystem.QueueDeltaStateEvent(right.thumbstick, Vector2.up);
                yield return new WaitForSeconds(0.25f);
                Assert.That(rig.position.y, Is.GreaterThan(position.y + 5), "Right stick Y must change height.");
                Assert.That(Quaternion.Angle(rig.rotation, heading), Is.LessThan(0.1f));
                InputSystem.QueueDeltaStateEvent(right.thumbstick, Vector2.zero);
                yield return null;
                var view = rig.GetComponent<DroneCameraView>();
                using (StateEvent.From(right, out var viewEvent))
                {
                    right.secondaryButton.WriteValueIntoEvent(1f, viewEvent);
                    InputSystem.QueueEvent(viewEvent);
                }
                yield return new WaitForSeconds(0.1f);
                Assert.That(view.IsThirdPerson, Is.True,
                    "Right B must select the chase view.");
                yield return new WaitForSeconds(0.1f);
                Assert.That(view.IsThirdPerson, Is.True, "Holding B must not toggle repeatedly.");
                using (StateEvent.From(right, out var buttonEvent))
                {
                    // The binary A control is bit-packed, not a four-byte float delta.
                    right.secondaryButton.WriteValueIntoEvent(0f, buttonEvent);
                    right.primaryButton.WriteValueIntoEvent(1f, buttonEvent);
                    InputSystem.QueueEvent(buttonEvent);
                }
                yield return null;
                Assert.That(Vector3.Distance(rig.position, movement.StartingPosition), Is.LessThan(0.01f), "Right A must reset position.");
                Assert.That(Quaternion.Angle(rig.rotation, originalRotation), Is.LessThan(0.1f));
            }
            finally
            {
                string leftLayout = left?.layout, rightLayout = right?.layout;
                if (left != null) InputSystem.RemoveDevice(left);
                if (right != null) InputSystem.RemoveDevice(right);
                if (leftLayout != null) InputSystem.RemoveLayout(leftLayout);
                if (rightLayout != null) InputSystem.RemoveLayout(rightLayout);
                InputSystem.RemoveLayout(layout);
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            }
        }

        private static InputDeviceDescription TouchDescription(string hand)
        {
            var descriptor = new XRDeviceDescriptor { inputFeatures = new List<XRFeatureDescriptor> {
                new XRFeatureDescriptor { name = "thumbstick", featureType = FeatureType.Axis2D },
                new XRFeatureDescriptor { name = "primaryButton", featureType = FeatureType.Binary },
                new XRFeatureDescriptor { name = "secondaryButton", featureType = FeatureType.Binary }
            } };
            return new InputDeviceDescription { interfaceName = "XRInputV1", manufacturer = "AirBridgeTest",
                product = "AirBridgeTestTouch" + hand, capabilities = descriptor.ToJson() };
        }

        [UnityTest]
        public IEnumerator CameraKeyTogglesWithoutTeleportingAndPreservesTrackedHeadPose()
        {
            yield return SceneManager.LoadSceneAsync("GangwonMap", LoadSceneMode.Single);
            yield return null;
            var rig = Object.FindFirstObjectByType<MapTileStreamer>().focus;
            var view = rig.GetComponent<DroneCameraView>();
            var desktop = rig.Find("Desktop Survey Camera");
            Transform head = null;
            foreach (var camera in rig.GetComponentsInChildren<Camera>(true))
                if (camera.name == "Quest Survey Camera") head = camera.transform;
            Assert.That(view, Is.Not.Null);
            Assert.That(head, Is.Not.Null);
            rig.position = new Vector3(0, 900, 0);
            Vector3 position = rig.position, firstPosition = desktop.localPosition;
            Quaternion rotation = rig.rotation, firstRotation = desktop.localRotation;
            head.localPosition = new Vector3(0.15f, 1.7f, 0.2f);
            head.localRotation = Quaternion.Euler(12, 24, 3);
            Vector3 headPosition = head.localPosition;
            Quaternion headRotation = head.localRotation;
            Assert.That(view.IsThirdPerson, Is.False);
            Assert.That(view.DroneVisual.activeSelf, Is.False, "First-person model must not obscure the camera.");
            var previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C));
                yield return null;
                Assert.That(view.IsThirdPerson, Is.True);
                Assert.That(view.DroneVisual.activeInHierarchy, Is.True);
                Assert.That(desktop.localPosition.z, Is.LessThan(-1), "Chase camera must be behind the drone.");
                Assert.That(desktop.localPosition.y, Is.GreaterThan(1), "Chase camera must be above the drone.");
                yield return new WaitForSeconds(0.15f);
                Assert.That(view.IsThirdPerson, Is.True, "Holding C must toggle only once.");
                Assert.That(Vector3.Distance(rig.position, position), Is.LessThan(0.01f));
                Assert.That(Quaternion.Angle(rig.rotation, rotation), Is.LessThan(0.01f));
                Assert.That(head.localPosition, Is.EqualTo(headPosition));
                Assert.That(Quaternion.Angle(head.localRotation, headRotation), Is.LessThan(0.01f));
                rig.rotation = Quaternion.Euler(0, 90, 0);
                Assert.That(Vector3.Dot(desktop.position - rig.position, rig.forward), Is.LessThan(-1),
                    "Chase camera must stay behind after turning.");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.C));
                yield return null;
                Assert.That(view.IsThirdPerson, Is.False);
                Assert.That(desktop.localPosition, Is.EqualTo(firstPosition));
                Assert.That(Quaternion.Angle(desktop.localRotation, firstRotation), Is.LessThan(0.01f));
                Assert.That(view.DroneVisual.activeSelf, Is.False);
                Assert.That(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, Is.EqualTo(1));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            }
        }

        [UnityTest]
        public IEnumerator SurveyArrowsTurnWithoutTranslatingAndWUsesHeadingAndRResetsPose()
        {
            yield return SceneManager.LoadSceneAsync("GangwonMap", LoadSceneMode.Single);
            yield return null;
            var rig = Object.FindFirstObjectByType<MapTileStreamer>().focus;
            var movement = rig.GetComponent<WorkflowDemoDrone>();
            Quaternion originalRotation = rig.rotation;
            // Keep well above the surface so clearance cannot masquerade as input movement.
            rig.position = new Vector3(0, 900, 0);
            Vector3 position = rig.position;
            var previousBackground = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            var previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow));
                yield return new WaitForSeconds(0.35f);
                float rightYaw = rig.eulerAngles.y;
                Assert.That(Mathf.DeltaAngle(originalRotation.eulerAngles.y, rightYaw), Is.GreaterThan(5));
                Assert.That(Vector3.Distance(position, rig.position), Is.LessThan(0.01f), "Arrows must not translate.");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.LeftArrow));
                yield return new WaitForSeconds(0.2f);
                Assert.That(Mathf.DeltaAngle(rightYaw, rig.eulerAngles.y), Is.LessThan(-3));
                Assert.That(Vector3.Distance(position, rig.position), Is.LessThan(0.01f));

                rig.rotation = Quaternion.Euler(0, 90, 0);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return new WaitForSeconds(0.25f);
                Assert.That(rig.position.x, Is.GreaterThan(position.x + 5), "W must follow the new heading.");
                Assert.That(Mathf.Abs(rig.position.z - position.z), Is.LessThan(0.05f));

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null;
                Assert.That(Vector3.Distance(rig.position, movement.StartingPosition), Is.LessThan(0.01f));
                Assert.That(Quaternion.Angle(rig.rotation, originalRotation), Is.LessThan(0.1f));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = previousBackground;
#if UNITY_EDITOR
                InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
#endif
            }
        }

        [Test]
        public void HeightfieldUsesSouthToNorthRowsAndClampsAtBounds()
        {
            var map = ScriptableObject.CreateInstance<MapHeightfield>();
            map.size = 2; map.resolution = 2; map.heights = new float[] { 0, 10, 20, 30 };
            try
            {
                Assert.That(map.Sample(0, 0), Is.EqualTo(15).Within(0.001));
                Assert.That(map.Sample(-1, -1), Is.EqualTo(0));
                Assert.That(map.Sample(100, 100), Is.EqualTo(30));
            }
            finally { Object.DestroyImmediate(map); }
        }

        [UnityTest]
        public IEnumerator CrossingMapReplacesDetailScenesWithoutExceedingNineTiles()
        {
            yield return SceneManager.LoadSceneAsync("GangwonMap", LoadSceneMode.Single);
            var streamer = Object.FindFirstObjectByType<MapTileStreamer>();
            Assert.That(streamer, Is.Not.Null);
            streamer.focus.position = new Vector3(-750, 900, -750);
            yield return WaitForTile(streamer, "Inje_0_0");
            Assert.That(streamer.LoadedTileCount, Is.EqualTo(9));
            Assert.That(SceneManager.GetSceneByName("Inje_0_0").isLoaded, Is.True);

            int transitions = streamer.CompletedTransitions;
            streamer.focus.position = new Vector3(750, 900, 750);
            yield return WaitForTile(streamer, "Inje_3_3");
            Assert.That(streamer.CompletedTransitions, Is.GreaterThan(transitions));
            Assert.That(streamer.LoadedTileCount, Is.EqualTo(9));
            Assert.That(streamer.PeakLoadedTileCount, Is.LessThanOrEqualTo(9));
            Assert.That(streamer.AssetReleasePasses, Is.GreaterThanOrEqualTo(1));
            Assert.That(SceneManager.GetSceneByName("Inje_0_0").isLoaded, Is.False);
            Assert.That(SceneManager.GetSceneByName("Inje_3_3").isLoaded, Is.True);
            int mapScenes = 0;
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                string path = SceneManager.GetSceneAt(i).path;
                if (path == "Assets/_AirBridge/Scenes/GangwonMap.unity" ||
                    path.StartsWith("Assets/_AirBridge/Scenes/GangwonTiles/")) mapScenes++;
            }
            Assert.That(mapScenes, Is.EqualTo(10), "One root plus nine detail scenes, excluding Test Runner scenes.");
        }

        private static IEnumerator WaitForTile(MapTileStreamer streamer, string scene)
        {
            float deadline = Time.realtimeSinceStartup + 45;
            while (streamer != null && (streamer.IsBusy || streamer.LoadedTileCount != 9 || !SceneManager.GetSceneByName(scene).isLoaded)
                   && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(streamer, Is.Not.Null);
            Assert.That(streamer.IsBusy, Is.False, "Tile transition timed out.");
            Assert.That(SceneManager.GetSceneByName(scene).isLoaded, Is.True);
        }
    }
}
