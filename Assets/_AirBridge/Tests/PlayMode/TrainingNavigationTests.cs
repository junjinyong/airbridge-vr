using System.Collections;
using System.Reflection;
using AirBridge.Mission;
using AirBridge.UI;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirBridge.Tests
{
    // Isolate edge cases without replaying the long spoken introduction for each one.
    // PreflightTests exercises the full lesson using only real Input System events.
    public sealed class TrainingNavigationTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private FlightMission flight;
        private PilotTraining lesson;
        private FlightQuestPresentation view;

        [Test]
        public void GateRequiresARealCrossingInEitherDirection()
        {
            Vector3 a = new(-7,1,-30), b = new(7,2,30);
            Assert.That(PilotTraining.CrossesOpening(a,b));
            Assert.That(PilotTraining.CrossesOpening(b,a));
            Assert.That(PilotTraining.CrossesOpening(a,a*.1f),Is.False);
            Assert.That(PilotTraining.CrossesOpening(Vector3.zero,Vector3.right),Is.False);
            foreach (Vector3 miss in new[]{Vector3.up*(PilotTraining.GateHalfHeight+.1f),
                Vector3.left*(PilotTraining.GateHalfWidth+.1f)})
            {
                Vector3 from = miss - Vector3.forward, to = miss + Vector3.forward;
                Assert.That(PilotTraining.CrossesOpening(from,to),Is.False);
                Assert.That(PilotTraining.CrossesOpening(to,from),Is.False);
                Assert.That(PilotTraining.CrossesOpening(to,Vector3.back),Is.True);
            }
        }

        private IEnumerator Open(bool quest)
        {
            yield return SceneManager.LoadSceneAsync("RescueMission");
            var course = Object.FindFirstObjectByType<MountainCourse>();
            view = Object.FindFirstObjectByType<FlightQuestPresentation>();
            view.ConfigureForPlatform(quest);
            course.scenario.StartScenario();
            yield return null;
            typeof(RescueScenario).GetMethod("BeginTutorial",Private).Invoke(course.scenario,null);
            yield return null;
            flight = course.flight;
            lesson = flight.Training;
        }

        private void Pose(Vector3 offset, float yaw=0)
        {
            flight.Body.position = flight.transform.position = flight.launch.position+offset;
            flight.Body.rotation = flight.transform.rotation = Quaternion.Euler(0,yaw,0);
            flight.Body.linearVelocity = flight.Body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        private void StartAt(PadDrill step)
        {
            var steps = (PadDrill[])typeof(PilotTraining).GetField("Lesson",
                BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            foreach (var prior in steps)
            {
                if (prior == step) break;
                typeof(PilotTraining).GetMethod("MarkDone",Private).Invoke(lesson,new object[]{prior});
            }
            typeof(PilotTraining).GetMethod("Change",Private).Invoke(lesson,new object[]{step});
        }

        [UnityTest]
        public IEnumerator GateDirectionsAndSafePracticeRoute()
        {
            yield return Open(false);
            Vector3 previous = flight.launch.position + Vector3.up*6;
            foreach (var stage in new[]{PadDrill.Gate,PadDrill.GateClimb,PadDrill.GateDescent})
            {
                StartAt(stage);
                Vector3 leg = lesson.GateCenter-previous;
                Assert.That(leg.magnitude,Is.InRange(34,46));
                Vector3 side = Vector3.Cross(Vector3.up,leg).normalized;
                // Sample the whole opening and twelve metres of overshoot, not just the centre.
                for (float d=0;d<leg.magnitude+12;d+=2)
                    for (float width=-5;width<=5;width+=2.5f)
                    {
                        Vector3 p=previous+leg.normalized*d+side*width;
                        Assert.That(p.y-flight.heightfield.Sample(p.x,p.z),Is.GreaterThan(5),stage.ToString());
                        Assert.That(Physics.CheckSphere(p,3,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),
                            Is.False,$"{stage} blocked at {p}");
                    }
                previous=lesson.GateCenter;
            }
        }

        [UnityTest]
        public IEnumerator QuestCoachKeepsTheStepAndFullOpeningCaptionVisible()
        {
            yield return Open(true);
            yield return new WaitForSecondsRealtime(.3f);
            var coach=(RectTransform)view.hud.transform.Find("Tutorial coach");
            var header=coach.Find("Training header");
            var count=header.Find("Training progress").GetComponent<UnityEngine.UI.Text>();
            var note=header.Find("Coaching").GetComponent<UnityEngine.UI.Text>();
            var instruments=(RectTransform)view.hud.transform.Find("Flight instruments");
            Assert.That(count.text,Does.Contain("01/21"));
            Assert.That(note.text,Does.Contain("right stick"));
            Assert.That(count.preferredWidth,Is.LessThanOrEqualTo(count.rectTransform.rect.width));
            Assert.That(note.cachedTextGenerator.characterCountVisible,Is.GreaterThanOrEqualTo(note.text.Length-1));
            Assert.That(coach.anchoredPosition.x+coach.rect.width,Is.LessThan(-180f));
            float bottom=view.hud.transform.InverseTransformPoint(coach.TransformPoint(coach.rect.min)).y;
            Assert.That(bottom,Is.GreaterThan(instruments.anchoredPosition.y));
        }

        [UnityTest] public IEnumerator QuestCoachFitsEveryLesson() => CheckCoach(true);
        [UnityTest] public IEnumerator DesktopCoachFitsEveryLesson() => CheckCoach(false);

        private IEnumerator CheckCoach(bool quest)
        {
            yield return Open(quest);
            var canvas = (RectTransform)view.hud.transform;
            RectTransform Panel(string name) => (RectTransform)canvas.Find(name);
            var coach = Panel("Tutorial coach");
            var diagram = Panel("Input overlay");
            var instruments = Panel("Flight instruments");
            var steps = (PadDrill[])typeof(PilotTraining).GetField("Lesson",
                BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
            Assert.That(steps.Length, Is.EqualTo(21));
            var mission = Object.FindFirstObjectByType<MountainCourse>().scenario;
            var options = typeof(RescueScenario).GetProperty("Options",Private).GetValue(mission);
            foreach (bool large in new[] {false,true})
            {
                options.GetType().GetField("LargeCaptions",Private).SetValue(options,large);
                typeof(PilotTraining).GetMethod("Begin",Private).Invoke(lesson,new object[] { false });
                foreach (var step in steps)
                {
                    StartAt(step);
                    yield return null;
                    yield return null;
                    Canvas.ForceUpdateCanvases();
                    string label = $"{step}, Quest={quest}, large={large}";
                    Assert.That(lesson.Step,Is.EqualTo(step),label);
                    Assert.That(coach.anchoredPosition, Is.EqualTo(quest ?
                        new Vector2(-486,-192) : new Vector2(-504,-102)), label);
                    Assert.That(diagram.anchoredPosition, Is.EqualTo(quest ?
                        new Vector2(105,61) : new Vector2(66,208)), label);
                    var note = coach.Find("Training header/Coaching").GetComponent<UnityEngine.UI.Text>();
                    Assert.That(note.resizeTextMaxSize,Is.EqualTo(large ? 21 : 18),label);
                    if (quest) Assert.That(note.cachedTextGenerator.fontSizeUsedForBestFit,
                        Is.GreaterThanOrEqualTo(18),label + " caption");
                    foreach (var text in coach.GetComponentsInChildren<UnityEngine.UI.Text>())
                    {
                        if (string.IsNullOrEmpty(text.text)) continue;
                        Assert.That(text.cachedTextGenerator.characterCountVisible,
                            Is.GreaterThanOrEqualTo(text.text.Length-1), $"{label}: {text.name} {text.text}");
                    }
                    if (!quest) continue;
                    Assert.That(instruments.anchoredPosition.y, Is.EqualTo(-76), label);
                    Assert.That(Panel("Vertical speed scale").anchoredPosition.y, Is.EqualTo(-188), label);
                    float bottom = canvas.InverseTransformPoint(coach.TransformPoint(coach.rect.min)).y;
                    Assert.That(bottom, Is.EqualTo(instruments.anchoredPosition.y+8).Within(.01f),label);
                    foreach (var control in new[] { diagram, Panel("Pilot radio") })
                    {
                        float y = canvas.InverseTransformPoint(control.TransformPoint(control.rect.min)).y;
                        Assert.That(1080f-(429f-y*100f/70f),Is.GreaterThan(20),label+" "+control.name);
                    }
                }
            }
        }

        private static string[] Modes(bool quest) => quest
            ? new[] { "Training only", "Auto", "Always", "Off" }
            : new[] { "Training only", "Always", "Off" };

        [UnityTest] public IEnumerator QuestDiagramRespectsUntrackedHandCues() => CheckModes(true);
        [UnityTest] public IEnumerator DesktopDiagramCanBeDisabled() => CheckModes(false);

        private IEnumerator CheckModes(bool quest)
        {
            yield return Open(quest);
            var mission = Object.FindFirstObjectByType<MountainCourse>().scenario;
            var diagram = view.hud.transform.Find("Input overlay").gameObject;
            var coach = view.hud.transform.Find("Tutorial coach").gameObject;
            foreach (string mode in Modes(quest))
            {
                yield return null;
                yield return null;
                Assert.That(diagram.activeSelf, Is.EqualTo(mode != "Off"), mode);
                Assert.That(coach.activeInHierarchy, Is.True, mode);
                PreflightTests.CycleOverlay(mission,quest);
            }
            flight.Fail("Training crash");
            foreach (string mode in Modes(quest))
            {
                yield return null;
                yield return null;
                Assert.That(diagram.activeSelf, Is.EqualTo(quest ? mode == "Always" : mode != "Off"), mode);
                PreflightTests.CycleOverlay(mission,quest);
            }
        }

        [UnityTest] public IEnumerator TouchModesSurviveHandoff() => CheckHandoff(true);
        [UnityTest] public IEnumerator DesktopModesSurviveHandoff() => CheckHandoff(false);

        private IEnumerator CheckHandoff(bool quest)
        {
            yield return Open(quest);
            var mission = Object.FindFirstObjectByType<MountainCourse>().scenario;
            var diagram = view.hud.transform.Find("Input overlay").gameObject;
            var coach = view.hud.transform.Find("Tutorial coach").gameObject;
            var radio = view.hud.transform.Find("Pilot radio").gameObject;
            foreach (string mode in Modes(quest))
            {
                typeof(RescueScenario).GetMethod("BeginTraining",Private).Invoke(mission, new object[] { true });
                yield return null;
                yield return null;
                Assert.That(lesson.InMission && coach.activeInHierarchy, Is.True, mode);
                Assert.That(diagram.activeSelf, Is.EqualTo(mode != "Off"), mode);
                typeof(RescueScenario).GetMethod("FinishTraining",Private).Invoke(mission,null);
                yield return null;
                yield return null;
                Assert.That(flight.AwaitingLift && !coach.activeInHierarchy, Is.True, mode);
                Assert.That(diagram.activeSelf, Is.EqualTo(mode is "Auto" or "Always"), mode);
                Assert.That(radio.activeInHierarchy, Is.True, mode);
                PreflightTests.CycleOverlay(mission,quest);
            }
        }

        [UnityTest]
        public IEnumerator HeadMotionFindsGateWithoutSteering()
        {
            yield return Open(true);
            StartAt(PadDrill.Gate);
            Pose(new Vector3(0,13,30),0);
            var cue = view.hud.transform.Find("Tutorial gate bearing").GetComponent<TrainingGateCue>();
            var head = view.questCamera.transform;
            var original=head.localRotation;
            yield return new WaitForSecondsRealtime(.23f);
            Assert.That(cue.enabled && cue.rectTransform.anchoredPosition.x>0);
            head.localRotation=Quaternion.Euler(0,0,90);
            yield return new WaitForSecondsRealtime(.2f);
            Assert.That(cue.rectTransform.anchoredPosition.y,Is.LessThan(0));
            head.localRotation=Quaternion.Euler(0,90,0);
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(cue.enabled,Is.False);
            Assert.That(Mathf.Abs(lesson.TurnToGate-90),Is.LessThan(3));
            head.localRotation=original;
            StartAt(PadDrill.Replay);
            yield return null;
            Assert.That(cue.enabled,Is.False);
        }

        [UnityTest]
        public IEnumerator ReturnAllowsBothTurnsAndAnAlreadyAlignedNose()
        {
            yield return Open(false);
            Pose(new Vector3(-20,6,0));
            StartAt(PadDrill.TurnHome);
            Assert.That(lesson.PadTurn,Is.EqualTo(1));
            Pose(new Vector3(20,6,0));
            Assert.That(lesson.PadTurn,Is.EqualTo(-1));
            Pose(new Vector3(20,6,0),-90);
            yield return new WaitUntil(()=>lesson.Done(PadDrill.TurnHome), System.TimeSpan.FromSeconds(12),
                ()=>Assert.Fail("Nose was already aligned."));
            Assert.That(lesson.PadTurn,Is.Zero);
        }

        private sealed class TestKeyboard : System.IDisposable
        {
            private readonly InputSettings settings = InputSystem.settings;
            private readonly InputSettings.EditorInputBehaviorInPlayMode routing;
            private readonly InputSettings.BackgroundBehavior focus;
            internal readonly Keyboard Device;

            internal TestKeyboard()
            {
                routing = settings.editorInputBehaviorInPlayMode;
                focus = settings.backgroundBehavior;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                Device = InputSystem.AddDevice<Keyboard>();
            }

            public void Dispose()
            {
                InputSystem.RemoveDevice(Device);
                settings.editorInputBehaviorInPlayMode = routing;
                settings.backgroundBehavior = focus;
            }
        }

        [UnityTest]
        public IEnumerator EarlyBrakeIsCreditedOnlyAfterAcceleration()
        {
            using var device = new TestKeyboard();
            var keyboard = device.Device;
            yield return Open(false);
            Pose(Vector3.up*6);
            StartAt(PadDrill.RunUp);
            yield return new WaitUntil(()=>!lesson.ControlsLocked);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(lesson.Step,Is.EqualTo(PadDrill.RunUp));
            Assert.That(lesson.BrakeHeld);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));
            yield return new WaitUntil(()=>lesson.ForwardSpeed >= 4.65f,System.TimeSpan.FromSeconds(6),
                ()=>Assert.Fail("No physical run-up"));
            Assert.That(lesson.Step,Is.EqualTo(PadDrill.RunUp));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
            yield return null;
            yield return null;
            Assert.That(lesson.Step,Is.EqualTo(PadDrill.Brake));
            Assert.That(lesson.ControlsLocked,Is.False);
            Assert.That(flight.controller.Command,Is.EqualTo(Vector3.zero));
            Assert.That(flight.controller.ActiveBrake,Is.True);
            yield return new WaitForSecondsRealtime(.15f);
            var cue=view.hud.transform.Find("Tutorial coach/Training header/Instruction").GetComponent<UnityEngine.UI.Text>();
            Assert.That(cue.text,Is.EqualTo("BRAKING"));
            yield return new WaitUntil(()=>lesson.Done(PadDrill.Brake),System.TimeSpan.FromSeconds(8),
                ()=>Assert.Fail("Early braking did not settle"));
            Assert.That(flight.Speed,Is.LessThan(.6f));
        }

        [UnityTest]
        public IEnumerator ReplayIsRequestedOnlyOnceEvenIfKeyIsHeldOrTappedAgain()
        {
            using var device = new TestKeyboard();
            var keyboard = device.Device;
            yield return Open(false);
            Pose(Vector3.up*7);
            StartAt(PadDrill.Replay);
            yield return new WaitUntil(()=>!lesson.ControlsLocked);
            var header = view.hud.transform.Find("Tutorial coach/Training header");
            string Label(string path) => header.Find(path).GetComponent<UnityEngine.UI.Text>().text;
            Assert.That(lesson.Recommended,Is.EqualTo(PadDrill.Replay));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));
            yield return null;
            yield return null;
            Assert.That(lesson.RadioText,Is.Not.Null,$"Step {lesson.Step}, locked {lesson.ControlsLocked}, key {keyboard.tKey.isPressed}, running {flight.controller.Running}");
            Assert.That(lesson.RadioText,Does.Contain("Training flight"));
            Assert.That(lesson.Recommended,Is.EqualTo(PadDrill.Off));
            yield return new WaitUntil(()=>lesson.ReleaseRequired,System.TimeSpan.FromSeconds(8),
                ()=>Assert.Fail("Held key must require release after the order."));
            yield return null;
            Assert.That(Label("Highlighted control/Button"),Is.EqualTo("RELEASE"));
            Assert.That(lesson.Caption,Does.Not.Contain("Tap"));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return new WaitUntil(()=>lesson.Observing);
            yield return null;
            Assert.That(Label("Instruction"),Is.EqualTo("Return order received"));
            Assert.That(Label("Coaching"),Does.Not.Contain("Tap"));
            Assert.That(lesson.Recommended,Is.EqualTo(PadDrill.Off));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.T));
            yield return null;
            yield return null;
            Assert.That(lesson.RadioText,Is.Null);
            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
            yield return new WaitUntil(()=>lesson.Step==PadDrill.View,System.TimeSpan.FromSeconds(3),
                ()=>Assert.Fail("Duplicate radio press stalled the view lesson."));
        }

        [UnityTest]
        public IEnumerator BrakeReleaseRestartsTheEstimateOnTheNewTrack()
        {
            using var device = new TestKeyboard();
            yield return Open(false);
            Pose(new Vector3(0,6,-22));
            StartAt(PadDrill.Return);
            yield return new WaitUntil(()=>!lesson.ControlsLocked);
            flight.Body.linearVelocity = Vector3.forward*6;
            InputSystem.QueueStateEvent(device.Device,new KeyboardState(Key.Space));
            yield return new WaitUntil(()=>flight.controller.ActiveBrake);
            yield return null;
            Assert.That(lesson.StopOffset.z,Is.GreaterThan(1f));
            InputSystem.QueueStateEvent(device.Device,new KeyboardState());
            yield return new WaitUntil(()=>!flight.controller.ActiveBrake);
            flight.Body.linearVelocity = Vector3.right*5;
            yield return null;
            yield return null;
            Assert.That(lesson.StopOffset.x,Is.GreaterThan(1f),"The old stop must not persist after releasing the brake.");
        }

        [UnityTest]
        public IEnumerator StopMarkerAnticipatesBrakingBeforeReachingTheRing()
        {
            using var device = new TestKeyboard();
            var keyboard = device.Device;
            yield return Open(false);
            Pose(new Vector3(0,6,-5));
            StartAt(PadDrill.Return);
            yield return new WaitUntil(()=>!lesson.ControlsLocked);
            var marker = GameObject.Find("Estimated brake point").GetComponent<MeshRenderer>();
            Assert.That(marker.enabled,Is.False);
            flight.Body.linearVelocity = Vector3.forward*5;
            yield return null;
            yield return null;
            Assert.That(lesson.InRing,Is.False);
            Assert.That(lesson.Recommended,Is.EqualTo(PadDrill.Brake));
            Assert.That(marker.enabled);
            Assert.That(lesson.StopOffset.z,Is.InRange(2.5f,5.5f));
            var stop = marker.transform.position;
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space));
            yield return new WaitUntil(()=>flight.controller.ActiveBrake);
            yield return null;
            var locked = marker.transform.position;
            yield return new WaitForSecondsRealtime(.3f);
            Assert.That(marker.enabled);
            Assert.That(Vector3.Distance(marker.transform.position,locked),Is.LessThan(.001f));
            yield return new WaitUntil(()=>lesson.HoverProgress>0,System.TimeSpan.FromSeconds(3),
                ()=>Assert.Fail($"No hover: brake {flight.controller.ActiveBrake}, step {lesson.Step}, velocity {flight.Body.linearVelocity}, pad {lesson.PadOffset}"));
            yield return null;
            Assert.That(flight.controller.ActiveBrake);
            Assert.That(marker.enabled,Is.True,"Show the estimate alongside the actual stop briefly.");
            Assert.That(Vector3.Distance(marker.transform.position,locked),Is.LessThan(.001f));
            Assert.That(Mathf.Abs(flight.Body.position.z - stop.z),Is.LessThan(1f));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Space,Key.Q));
            yield return null;
            yield return null;
            Assert.That(lesson.ReleaseBrake);
            Assert.That(lesson.Recommended,Is.EqualTo(PadDrill.Off));
            yield return new WaitUntil(()=>lesson.Done(PadDrill.Return),System.TimeSpan.FromSeconds(3),
                ()=>Assert.Fail("Brake hold did not establish a hover."));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Q));
            yield return null;
            yield return null;
            Assert.That(lesson.Step,Is.EqualTo(PadDrill.Descend));
            Assert.That(lesson.ControlsLocked,Is.False,"Do not interrupt an early descent with narration.");
            Assert.That(marker.enabled,Is.False);
            Assert.That(flight.controller.ActiveBrake,Is.False);
            yield return new WaitUntil(()=>lesson.Recommended==PadDrill.Precision,System.TimeSpan.FromSeconds(4),
                ()=>Assert.Fail("No precision cue at 4 m."));
            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Q,Key.LeftShift));
            yield return null;
            yield return null;
            Assert.That(flight.controller.Command.y,Is.EqualTo(-.2f).Within(.001f));
            Assert.That(flight.controller.ActiveBrake,Is.False);
            yield return new WaitUntil(()=>lesson.Step==PadDrill.Complete,System.TimeSpan.FromSeconds(14),
                ()=>Assert.Fail($"No safe landing: {lesson.Step}, {flight.Outcome}"));
        }

        [UnityTest]
        public IEnumerator EarlyGentleContactCountsDuringReturn()
        {
            yield return Open(false);
            Pose(Vector3.up*1.4f);
            StartAt(PadDrill.Return);
            // Wait until the instructor hands over. Touch down before earning hover credit.
            yield return new WaitUntil(()=>!lesson.ControlsLocked);
            Pose(Vector3.up*.08f);
            flight.Body.linearVelocity=Vector3.down*.45f;
            yield return new WaitUntil(()=>flight.DestinationContact,System.TimeSpan.FromSeconds(2),
                ()=>Assert.Fail("No pad contact"));
            Assert.That(lesson.Done(PadDrill.Return),Is.False);
            yield return new WaitUntil(()=>lesson.Finished || lesson.Step==PadDrill.Complete,
                System.TimeSpan.FromSeconds(4),()=>Assert.Fail($"No early landing: {flight.State}, {lesson.Step}"));
            Assert.That(lesson.Skipped,Is.False);
            Assert.That(lesson.Completed,Is.EqualTo(lesson.Count));
        }

        [UnityTest]
        public IEnumerator EarlyHardContactStillFails()
        {
            yield return Open(false);
            Pose(Vector3.up*1.3f);
            StartAt(PadDrill.Return);
            yield return new WaitUntil(()=>!lesson.ControlsLocked);
            flight.Body.linearVelocity=Vector3.down*(flight.maximumLandingImpact+6);
            yield return new WaitUntil(()=>flight.State==FlightState.Failed,
                System.TimeSpan.FromSeconds(3),()=>Assert.Fail("Unsafe contact must not count as a receipt"));
            Assert.That(flight.Outcome,Does.Contain("Hard landing"));
            Assert.That(lesson.Finished,Is.False);
        }

        [UnityTest]
        public IEnumerator LowHoverIgnoresBriefDriftButLeavingRingResets()
        {
            yield return Open(true);
            Pose(Vector3.up*2);
            StartAt(PadDrill.Return);
            yield return new WaitUntil(()=>lesson.HoverProgress>.3f,System.TimeSpan.FromSeconds(13),
                ()=>Assert.Fail("Hover below the suggested six metres must count."));
            flight.Body.linearVelocity=Vector3.right*.57f;
            yield return new WaitForSeconds(.08f);
            Assert.That(lesson.HoverProgress,Is.Positive);
            Pose(new Vector3(5,2,0));
            yield return null;
            yield return null;
            Assert.That(lesson.HoverProgress,Is.Zero);
            Pose(Vector3.up*2);
            yield return new WaitUntil(()=>lesson.Done(PadDrill.Return),System.TimeSpan.FromSeconds(3),
                ()=>Assert.Fail("A steady return after drift must count."));
            yield return new WaitUntil(()=>!lesson.Observing);
            Assert.That(lesson.Step,Is.EqualTo(PadDrill.Precision),"Do not demand a second descent from 2 m.");
            Assert.That(lesson.Done(PadDrill.Descend));
            Pose(Vector3.up*6);
            yield return null;
            yield return null;
            Assert.That(lesson.Step,Is.EqualTo(PadDrill.Descend));
            Assert.That(lesson.ControlsLocked,Is.False);
            Assert.That(lesson.Done(PadDrill.Descend),Is.False);
            Pose(new Vector3(6,6,0));
            yield return null;
            yield return null;
            Assert.That(lesson.Step,Is.EqualTo(PadDrill.Return));
            Assert.That(lesson.Done(PadDrill.Return),Is.False);
            Assert.That(lesson.ControlsLocked,Is.False);
        }
    }
}
