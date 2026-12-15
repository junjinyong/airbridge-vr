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
                yield return SceneManager.LoadSceneAsync("RescuePractice", LoadSceneMode.Single);
                yield return new WaitUntil(() => Object.FindFirstObjectByType<RescueScenario>()?.Phase == RescuePhase.ChooseExercise);
                Cursor.lockState = CursorLockMode.Locked;
                var scenario = Object.FindFirstObjectByType<RescueScenario>();
                var pilot = Object.FindFirstObjectByType<GroundRescuePlayer>();
                var flight = Object.FindFirstObjectByType<FlightMission>();
                var eyes = Camera.main;
                Assert.That(flight.Distance, Is.InRange(800, 850));
                Assert.That(GameObject.Find("Destination beacon"), Is.Null);
                Assert.That(GameObject.Find("Waiting caller"), Is.Not.Null);
                Assert.That(GameObject.Find("VALLEY HOSPITAL"), Is.Not.Null);

                Assert.That(scenario.ExerciseCount, Is.EqualTo(27));
                yield return Press(keyboard, Key.Enter);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.AnswerPhone));
                yield return Press(keyboard, Key.Enter);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.AnswerPhone), "Cannot bypass dispatch.");
                Vector3 spawn = pilot.transform.position;
                var phone = GameObject.Find("Dispatch phone").transform;
                yield return WalkAndClick(phone.position, "Pick up the ringing phone");
                Assert.That(scenario.InHand.name, Is.EqualTo("Held handset"));
                Assert.That(phone.GetComponent<AudioSource>().clip, Is.Not.Null);
                yield return new WaitUntil(() => scenario.Phase == RescuePhase.CollectSupply,
                    System.TimeSpan.FromSeconds(25), () => Assert.Fail("Phone briefing did not complete."));
                var aed = GameObject.Find("AED interaction").transform;
                yield return WalkAndClick(aed.position, "Pick up AED");
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.LoadSupply));
                Assert.That(Vector3.Distance(pilot.transform.position, spawn), Is.GreaterThan(.4f));
                // Leave the dispatch side along the aisle before turning toward the pad.
                if (pilot.transform.position.x < -307.4f)
                    yield return WalkTo(new Vector3(-310f, pilot.transform.position.y, -656.3f), .6f);
                yield return WalkTo(new Vector3(-304.8f, pilot.transform.position.y, -656.3f), .7f);
                yield return WalkAndClick(flight.GetComponent<Collider>().bounds.center, "Load AED onto drone", 2.25f);
                Assert.That(scenario.HasCargo, Is.True);
                yield return Press(keyboard, Key.Enter);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.ReadyToFly), "The pilot station starts flight.");
                yield return WalkAndClick(GameObject.Find("Console display").transform.position, "Take the pilot seat");
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.Flying));
                Assert.That(flight.State, Is.EqualTo(FlightState.Flying));

                // Generate input to the same physical controller while retaining mission and contact detection.
                var flightInput = flight.GetComponent<FlightInput>();
                flightInput.enabled = false;
                Time.timeScale = 5;
                yield return PilotLongRoute(flight);
                Time.timeScale = oldScale;
                Assert.That(flight.State, Is.EqualTo(FlightState.Succeeded), flight.Outcome);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.UnloadSupply));
                Assert.That(scenario.HasCargo, Is.True);
                yield return null;
                Assert.That(pilot.TargetPrompt, Is.EqualTo("Remove AED from drone"),
                    "The default desktop view after landing must already offer the pickup.");
                int frameBeforeClick = Time.frameCount;
                yield return Click();
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.HandoverSupply));
                Assert.That(Time.frameCount, Is.GreaterThan(frameBeforeClick));
                var caller = GameObject.Find("Caller interaction").transform;
                yield return WalkAndClick(caller.position, "Hand supplies to the caller");
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.Complete));
                Assert.That(scenario.HasCargo || scenario.InHand, Is.False);
                Assert.That(scenario.ResultSummary, Does.Contain("Receipt confirmed"));
                yield return Press(keyboard, Key.R);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.AnswerPhone));
                Assert.That(flight.State, Is.EqualTo(FlightState.Ready));

                IEnumerator WalkAndClick(Vector3 target, string expected, float approachDistance = 1.85f)
                {
                    yield return WalkTo(target, approachDistance);
                    yield return Aim(target);
                    Assert.That(pilot.TargetPrompt, Is.EqualTo(expected),
                        $"Player at {eyes.transform.position}, looking {eyes.transform.forward}; target at {target}.");
                    yield return Click();
                }

                IEnumerator WalkTo(Vector3 target, float approachDistance)
                {
                    yield return Aim(target);
                    float started = Time.realtimeSinceStartup;
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                    do { yield return null; }
                    while (Vector2.Distance(new Vector2(eyes.transform.position.x, eyes.transform.position.z),
                               new Vector2(target.x, target.z)) > approachDistance && Time.realtimeSinceStartup - started < 8);
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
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
                    for (int attempt = 0; attempt < 3; attempt++)
                    {
                        Vector3 current = eyes.transform.eulerAngles;
                        Vector3 wanted = Quaternion.LookRotation(point - eyes.transform.position).eulerAngles;
                        var error = new Vector2(Mathf.DeltaAngle(current.y, wanted.y), -Mathf.DeltaAngle(current.x, wanted.x));
                        if (error.sqrMagnitude < .25f) yield break;
                        InputSystem.QueueStateEvent(mouse, new MouseState { delta = error / .13f });
                        yield return null;
                        yield return null;
                    }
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

        [UnityTest]
        public IEnumerator InjeFlightOnlyStartsAndRetriesWithoutStationChecks()
        {
            yield return SceneManager.LoadSceneAsync("RescuePractice", LoadSceneMode.Single);
            yield return new WaitUntil(() => Object.FindFirstObjectByType<RescueScenario>()?.Phase == RescuePhase.ChooseExercise,
                System.TimeSpan.FromSeconds(15), () => Assert.Fail("The additive Inje scene did not finish loading."));
            var scenario = Object.FindFirstObjectByType<RescueScenario>();
            var flight = Object.FindFirstObjectByType<FlightMission>();
            scenario.StepMenu(-1, -2);
            scenario.BeginExercise();
            yield return null;
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.Flying));
            Assert.That(flight.Training,Is.Null);
            Assert.That(flight.AwaitingLift,Is.False);
            Assert.That(flight.Elapsed,Is.Positive);
            flight.Fail("Exercise retry");
            Assert.That(scenario.ResetFlight(),Is.True);
            Assert.That(flight.controller.Running,Is.True);
            Assert.That(flight.RunNumber,Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator EveryScenarioCombinationResolvesCargoSiteAndHandover()
        {
            yield return SceneManager.LoadSceneAsync("RescuePractice", LoadSceneMode.Single);
            yield return new WaitUntil(() => Object.FindFirstObjectByType<RescueScenario>()?.Phase == RescuePhase.ChooseExercise);
            var scenario = Object.FindFirstObjectByType<RescueScenario>();
            var flight = Object.FindFirstObjectByType<FlightMission>();
            var destinations = new System.Collections.Generic.HashSet<Vector3>();
            var combinations = new System.Collections.Generic.HashSet<string>();
            var anchors = new[] { "Waiting caller", "Site lead (yellow jacket)", "Marked drop-off table" };
            int[] selected = new int[3];

            scenario.StepMenu(-1, -1); // Handover only starts with the selected cargo already present at arrival.
            for (int dispatch = 0; dispatch < 3; dispatch++)
            for (int route = 0; route < 3; route++)
            for (int handover = 0; handover < 3; handover++)
            {
                scenario.StartScenario();
                SelectVariant(0, dispatch);
                SelectVariant(1, route);
                SelectVariant(2, handover);
                Assert.That(combinations.Add($"{scenario.MenuValue(1)} | {scenario.MenuValue(2)} | {scenario.MenuValue(3)}"), Is.True);
                scenario.BeginExercise();
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.UnloadSupply));
                Assert.That(scenario.LoadedCount, Is.EqualTo(dispatch == 2 ? 2 : 1));
                Assert.That(flight.destinationSurface.gameObject.activeInHierarchy, Is.True);
                destinations.Add(flight.destination.position);
                scenario.Interact(flight.transform);
                var target = GameObject.Find(anchors[handover]).transform;
                scenario.Interact(target);
                if (handover == 1)
                {
                    Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.HandoverSupply));
                    scenario.Interact(target);
                }
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.Complete));
                Assert.That(scenario.LoadedCount, Is.Zero);
                yield return null;
            }
            Assert.That(combinations.Count, Is.EqualTo(27));
            Assert.That(destinations.Count, Is.EqualTo(3));

            void SelectVariant(int group, int index)
            {
                scenario.StepMenu(1, 0);
                for (int option = selected[group]; option != index; option = (option + 1) % 3)
                    scenario.StepMenu(0, 1);
                selected[group] = index;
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
