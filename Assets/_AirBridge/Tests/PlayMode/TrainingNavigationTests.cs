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

        [UnityTest]
        public IEnumerator EarlyBrakeIsCreditedOnlyAfterAcceleration()
        {
            var settings = InputSystem.settings;
            var routing = settings.editorInputBehaviorInPlayMode;
            var focus = settings.backgroundBehavior;
            Keyboard keyboard = null;
            try
            {
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard = InputSystem.AddDevice<Keyboard>();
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
                yield return new WaitForSecondsRealtime(.15f);
                var cue=view.hud.transform.Find("Tutorial coach/Training header/Instruction").GetComponent<UnityEngine.UI.Text>();
                Assert.That(cue.text,Is.EqualTo("BRAKING"));
                yield return new WaitUntil(()=>lesson.Done(PadDrill.Brake),System.TimeSpan.FromSeconds(8),
                    ()=>Assert.Fail("Early braking did not settle"));
                Assert.That(flight.Speed,Is.LessThan(.6f));
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.editorInputBehaviorInPlayMode = routing;
                settings.backgroundBehavior = focus;
            }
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
        }
    }
}
