using System.Collections;
using AirBridge.Mission;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirBridge.Tests
{
    public sealed class RescueMissionTests
    {
        [UnityTest]
        public IEnumerator LoadFlyLandDeliverAndRepeat()
        {
            var oldBackground = InputSystem.settings.backgroundBehavior;
            var oldRouting = InputSystem.settings.editorInputBehaviorInPlayMode;
            float oldScale = Time.timeScale;
            var oldCursor = Cursor.lockState;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                yield return SceneManager.LoadSceneAsync("RescueMission", LoadSceneMode.Single);
                yield return new WaitUntil(() => Object.FindFirstObjectByType<RescueScenario>()?.Phase == RescuePhase.CollectAed);
                Cursor.lockState = CursorLockMode.Locked;
                var scenario = Object.FindFirstObjectByType<RescueScenario>();
                var pilot = Object.FindFirstObjectByType<GroundRescuePlayer>();
                var flight = Object.FindFirstObjectByType<FlightMission>();
                var eyes = Camera.main;
                Assert.That(flight.Distance, Is.InRange(800, 850));
                Assert.That(GameObject.Find("Destination beacon"), Is.Null);
                Assert.That(GameObject.Find("Waiting caller"), Is.Not.Null);
                Assert.That(GameObject.Find("VALLEY HOSPITAL"), Is.Not.Null);

                yield return Press(keyboard, Key.Enter);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.CollectAed), "Cannot leave without the AED.");
                Vector3 spawn = pilot.transform.position;
                var aed = GameObject.Find("AED interaction").transform;
                yield return WalkAndClick(aed.position, "Pick up AED");
                Assert.That(scenario.CarryingAed, Is.True);
                Assert.That(Vector3.Distance(pilot.transform.position, spawn), Is.GreaterThan(.4f));
                yield return WalkAndClick(flight.transform.position, "Load AED onto drone");
                Assert.That(scenario.HasCargo, Is.True);
                yield return Press(keyboard, Key.Enter);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.Flying));
                Assert.That(flight.State, Is.EqualTo(FlightState.Flying));

                // Generate input to the same physical controller while retaining mission and contact detection.
                var flightInput = flight.GetComponent<FlightInput>();
                flightInput.enabled = false;
                Time.timeScale = 5;
                yield return PilotLongRoute(flight);
                Time.timeScale = oldScale;
                Assert.That(flight.State, Is.EqualTo(FlightState.Succeeded), flight.Outcome);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.UnloadDrone));
                Assert.That(scenario.HasCargo, Is.True);
                yield return null;
                Assert.That(pilot.TargetPrompt, Is.EqualTo("Remove AED from drone"),
                    "The default desktop view after landing must already offer the pickup.");
                int frameBeforeClick = Time.frameCount;
                yield return Click();
                Assert.That(scenario.CarryingAed, Is.True);
                Assert.That(Time.frameCount, Is.GreaterThan(frameBeforeClick));
                var patient = GameObject.Find("Patient interaction").transform;
                yield return WalkAndClick(patient.position, "Deliver AED to the patient");
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.Complete));
                Assert.That(scenario.HasCargo || scenario.CarryingAed, Is.False);
                yield return new WaitForSeconds(1);
                Assert.That(Vector3.Dot(patient.parent.up, Vector3.up), Is.GreaterThan(.95f));
                yield return Press(keyboard, Key.R);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.CollectAed));
                Assert.That(flight.State, Is.EqualTo(FlightState.Ready));

                IEnumerator WalkAndClick(Vector3 target, string expected)
                {
                    yield return Aim(target);
                    float started = Time.realtimeSinceStartup;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                    do { yield return null; }
                    while (Vector2.Distance(new Vector2(eyes.transform.position.x, eyes.transform.position.z),
                               new Vector2(target.x, target.z)) > 1.85f && Time.realtimeSinceStartup - started < 8);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    yield return Aim(target);
                    Assert.That(pilot.TargetPrompt, Is.EqualTo(expected), $"Player at {eyes.transform.position}; target at {target}.");
                    yield return Click();
                }

                IEnumerator Click()
                {
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                    yield return null;
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    yield return null;
                }

                IEnumerator Aim(Vector3 point)
                {
                    Vector3 current = eyes.transform.eulerAngles;
                    Vector3 wanted = Quaternion.LookRotation(point - eyes.transform.position).eulerAngles;
                    InputSystem.QueueStateEvent(mouse, new MouseState
                    {
                        delta = new Vector2(Mathf.DeltaAngle(current.y, wanted.y), -Mathf.DeltaAngle(current.x, wanted.x)) / .13f
                    });
                    yield return null;
                    yield return null;
                }
            }
            finally
            {
                Time.timeScale = oldScale;
                Cursor.lockState = oldCursor;
                InputSystem.RemoveDevice(mouse);
                InputSystem.RemoveDevice(keyboard);
                InputSystem.settings.backgroundBehavior = oldBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = oldRouting;
            }
        }

        private static IEnumerator Press(Keyboard keyboard, Key key)
        {
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
            yield return null;
            yield return null;
            InputSystem.QueueStateEvent(keyboard, new KeyboardState());
            yield return null;
        }

        private static IEnumerator PilotLongRoute(FlightMission flight)
        {
            Vector3 home = flight.launch.position;
            Vector3 destination = flight.destination.position;
            float cruise = Mathf.Max(home.y, destination.y) + 20;
            for (int i = 0; i <= 64; i++)
            {
                Vector3 point = Vector3.Lerp(home, destination, i / 64f);
                cruise = Mathf.Max(cruise, flight.heightfield.Sample(point.x, point.z) + 17);
            }
            var highStart = new Vector3(home.x, cruise, home.z);
            var highEnd = new Vector3(destination.x, cruise, destination.z);
            var touchdown = destination + Vector3.up * .13f;
            Vector3 target = highStart;
            while (flight.State == FlightState.Flying)
            {
                Vector3 delta = target - flight.Body.position;
                Vector3 speed = flight.Body.linearVelocity;
                Vector3 horizontal = Vector3.ClampMagnitude(
                    Vector3.ProjectOnPlane(delta * .6f - speed * .8f, Vector3.up), 7f);
                Vector3 local = Quaternion.Inverse(Quaternion.Euler(0, flight.transform.eulerAngles.y, 0)) * horizontal;
                float climb = Mathf.Clamp(delta.y * 1.2f, -.6f, 2.5f);
                flight.controller.Command = new Vector3(Axis(local.x), climb / flight.controller.climbSpeed, Axis(local.z));
                if (target == highStart && Mathf.Abs(delta.y) < .7f) target = highEnd;
                else if (target == highEnd && flight.Distance < 1 && Vector3.ProjectOnPlane(speed, Vector3.up).magnitude < .55f)
                    target = touchdown;
                yield return null;
            }
            float Axis(float speed) => Mathf.Sign(speed) * Mathf.Pow(Mathf.Clamp01(Mathf.Abs(speed) / flight.controller.horizontalSpeed), 2);
        }
    }
}
