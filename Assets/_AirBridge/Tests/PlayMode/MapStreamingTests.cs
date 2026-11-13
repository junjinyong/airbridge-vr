using System.Collections;
using System.Collections.Generic;
using AirBridge.Drone;
using AirBridge.Environment.Geography;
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
                using (StateEvent.From(right, out var buttonEvent))
                {
                    // The binary A control is bit-packed, not a four-byte float delta.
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
                new XRFeatureDescriptor { name = "primaryButton", featureType = FeatureType.Binary }
            } };
            return new InputDeviceDescription { interfaceName = "XRInputV1", manufacturer = "AirBridgeTest",
                product = "AirBridgeTestTouch" + hand, capabilities = descriptor.ToJson() };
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
            Assert.That(SceneManager.sceneCount, Is.EqualTo(10), "One root plus nine detail scenes.");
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
