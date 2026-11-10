using System.Collections;
using AirBridge.Drone;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirBridge.Tests
{
    public sealed class WorkflowDemoInputTests
    {
        [UnityTest]
        public IEnumerator KeyboardMovesDroneAndResetRestoresItsStartingPosition()
        {
            yield return SceneManager.LoadSceneAsync("WorkflowDemo", LoadSceneMode.Single);
            yield return null;
            var drone = Object.FindFirstObjectByType<WorkflowDemoDrone>();
            Assert.That(drone, Is.Not.Null, "The committed scene must contain the demo drone.");
            Assert.That(Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Length, Is.EqualTo(1),
                "Desktop Play Mode must not also activate the Quest camera.");
            Vector3 start = drone.transform.position;
            // Batch tests have no focused Game view. Change routing only for this test,
            // preserving the normal editor behavior that protects a user's other windows.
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
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                yield return new WaitForSeconds(0.25f);
                Assert.That(drone.transform.position.z, Is.GreaterThan(start.z + 0.05f),
                    "Keyboard events must flow through the Input System into shared movement.");

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return null;
                Assert.That(Vector3.Distance(drone.transform.position, start), Is.LessThan(0.01f));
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
    }
}
