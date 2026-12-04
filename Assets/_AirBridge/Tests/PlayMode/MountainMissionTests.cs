using System.Collections;
using AirBridge.Mission;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirBridge.Tests
{
    public sealed class MountainMissionTests
    {
        private MountainCourse course;
        private RescueScenario scenario;
        private FlightMission flight;

        [UnitySetUp]
        public IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("RescueMission",LoadSceneMode.Single);
            yield return null;
            course=Object.FindFirstObjectByType<MountainCourse>();scenario=course.scenario;flight=course.flight;
            Assert.That(scenario.mountain,Is.EqualTo(course));Assert.That(scenario.ExerciseCount,Is.EqualTo(1));
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.ChooseExercise));
        }

        private IEnumerator Dispatch()
        {
            scenario.BeginExercise();
            Assert.That(scenario.BeginFlight(),Is.False);
            var phone=GameObject.Find("Dispatch phone");
            scenario.Interact(phone.transform);
            Assert.That(scenario.ReportSubtitle,Does.Contain("119 dispatch"));
            Assert.That(phone.GetComponent<AudioSource>().clip,Is.Not.Null);
            yield return new WaitUntil(()=>scenario.Phase==RescuePhase.CollectSupply,
                System.TimeSpan.FromSeconds(35),()=>Assert.Fail("Dispatch audio did not finish"));
            scenario.Interact(GameObject.Find("Thermal blanket").transform);
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.CollectSupply));
            var parcel=GameObject.Find("Sealed medicine kit");
            Assert.That(scenario.PromptFor(parcel.transform),Does.Contain("Pick up"));
            scenario.Interact(parcel.transform);scenario.Interact(flight.transform);
            Assert.That(course.loadedParcel.activeSelf,Is.True);
            scenario.Interact(GameObject.Find("Console display").transform);
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.PilotBriefing));
            Assert.That(flight.State,Is.EqualTo(FlightState.Ready));
            Assert.That(scenario.BeginFlight(),Is.True);
        }

        [UnityTest]
        public IEnumerator FlyThePassSearchLandAndWitnessReceipt()
        {
            var line = course.guidance;
            Assert.That(line.positionCount, Is.GreaterThan(course.corridor.Length * 2));
            float sharpestTurn = 0f;
            for (int i = 2; i < line.positionCount; i++)
            {
                var a = line.GetPosition(i - 2); var b = line.GetPosition(i - 1); var c = line.GetPosition(i);
                sharpestTurn = Mathf.Max(sharpestTurn, Vector3.Angle(b - a, c - b));
                if (c.z >= 64f && c.z <= 76f) Assert.That(c.x, Is.GreaterThan(12f), "Clear the east end of the wires.");
            }
            Assert.That(sharpestTurn, Is.LessThan(18f), "No hard waypoint corners on the rendered route.");
            Assert.That(line.GetPosition(line.positionCount - 1), Is.EqualTo(course.corridor[^1]));
            yield return Dispatch();
            var oldScale=Time.timeScale;
            try
            {
                flight.GetComponent<FlightInput>().enabled=false;
                Time.timeScale=4;
                bool rain=false,wind=false,guidanceEnded=false,carriedFromDrone=false;
                var targets=new System.Collections.Generic.List<Vector3>();
                targets.Add(new Vector3(flight.launch.position.x,47,flight.launch.position.z));
                foreach(var point in course.corridor)targets.Add(point+Vector3.up*8.5f);
                targets.Add(new Vector3(flight.destination.position.x,49,flight.destination.position.z));
                targets.Add(flight.destination.position+Vector3.up*.14f);
                int index=0;
                while(flight.State==FlightState.Flying)
                {
                    var delta=targets[index]-flight.Body.position;
                    var velocity=flight.Body.linearVelocity;
                    var horizontal=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(delta*.68f-velocity*.75f,Vector3.up),7.5f);
                    var local=Quaternion.Inverse(Quaternion.Euler(0,flight.transform.eulerAngles.y,0))*horizontal;
                    float Axis(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Clamp01(Mathf.Abs(v)/flight.controller.horizontalSpeed),2);
                    float down=index==targets.Count-1 && flight.HeightAboveGround<3f?-.45f:-2.2f;
                    float vertical=Mathf.Clamp(delta.y,down,2.5f);
                    flight.controller.Command=new Vector3(Axis(local.x),vertical/flight.controller.climbSpeed,Axis(local.z));
                    if(index<targets.Count-1 && Mathf.Abs(delta.y)<2.3f &&
                        MountainCourse.Plan(delta).magnitude<(index==targets.Count-2?.6f:9f))index++;
                    rain|=course.RainIntensity>.8f;wind|=course.Crosswind>2f;
                    if(course.Searching && !guidanceEnded)
                    {
                        var graphic=GameObject.Find("Search area and aircraft").GetComponent<CanvasRenderer>();
                        Assert.That(graphic.GetMesh().vertexCount,Is.GreaterThan(100),"The village and live marker are drawn.");
                        guidanceEnded=true;Assert.That(course.Guiding,Is.False);
                    }
                    yield return null;
                }
                Assert.That(flight.State,Is.EqualTo(FlightState.Succeeded),flight.Outcome+" at "+flight.Body.position);
                Assert.That(rain && wind && guidanceEnded,Is.True);
                var resident = course.resident;
                var ankle = resident.rightThigh.Find("calf_r/foot_r");
                var toes = ankle.Find("ball_r");
                Vector3 prev = resident.transform.position;
                bool inbound = false, outbound = false;
                float until=Time.time+30;
                while(scenario.Phase!=RescuePhase.Complete && Time.time<until)
                {
                    bool holding = course.collectedParcel.activeInHierarchy && !course.loadedParcel.activeSelf;
                    Vector3 forward = Vector3.ProjectOnPlane(toes.position - ankle.position, Vector3.up).normalized;
                    Vector3 delta = Vector3.ProjectOnPlane(resident.transform.position - prev, Vector3.up);
                    if (delta.magnitude > .0015f)
                    {
                        Assert.That(Vector3.Dot(forward, delta.normalized), Is.GreaterThan(.85f), "Foot direction must agree with travel.");
                        if (holding) outbound = true; else inbound = true;
                    }
                    if (holding && !carriedFromDrone)
                    {
                        var kit = course.loadedParcel.transform.position;
                        Assert.That(Vector3.Dot(forward, Vector3.ProjectOnPlane(kit - resident.transform.position, Vector3.up).normalized), Is.GreaterThan(.85f));
                        Assert.That(Vector3.Distance(resident.hand.position, kit + Vector3.up * .075f), Is.LessThan(.10f), "Hand reaches the case before transfer.");
                        Assert.That(Vector3.Distance(course.collectedParcel.transform.position, kit), Is.LessThan(.04f));
                        Assert.That(Quaternion.Angle(course.collectedParcel.transform.rotation, course.loadedParcel.transform.rotation), Is.LessThan(10f), "The case must not flip into the hand.");
                        carriedFromDrone = true;
                    }
                    prev = resident.transform.position;
                    yield return null;
                }
                Assert.That(inbound && outbound, Is.True, "Walk towards both the aircraft and the door.");
                Assert.That(carriedFromDrone,Is.True,"The resident visibly takes custody.");
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.Complete));
                Assert.That(course.resident.gameObject.activeSelf,Is.False);
                Assert.That(scenario.LoadedCount,Is.Zero);
                scenario.BeginExercise();
                Assert.That(course.resident.gameObject.activeSelf,Is.True);
                Assert.That(course.Searching || course.loadedParcel.activeSelf,Is.False);
            }
            finally {Time.timeScale=oldScale;}
        }

        [UnityTest]
        public IEnumerator ResidentCanCollectWhenTheKitLandsAtTheirFeet()
        {
            // This legal off-centre landing requires stepping away before turning back towards the kit.
            var resident = course.resident;
            flight.transform.rotation = Quaternion.Euler(0, 113, 0);
            Vector3 gripOffset = course.loadedParcel.transform.position - flight.transform.position;
            Vector3 at = resident.transform.position;
            at.y = flight.destination.position.y + .40f;
            flight.transform.position = at - gripOffset;
            flight.Body.position = flight.transform.position;
            flight.Body.rotation = flight.transform.rotation;
            course.loadedParcel.SetActive(true);
            course.BeginCollection();
            yield return new WaitUntil(() => course.collectedParcel.activeSelf, System.TimeSpan.FromSeconds(8),
                () => Assert.Fail("Resident never reached the kit at the edge of the yard."));
            Vector3 approach = Vector3.ProjectOnPlane(at - resident.transform.position, Vector3.up);
            Assert.That(approach.magnitude, Is.GreaterThan(.45f));
            var foot = resident.rightThigh.Find("calf_r/foot_r");
            var toes = Vector3.ProjectOnPlane(foot.Find("ball_r").position - foot.position, Vector3.up);
            Assert.That(Vector3.Angle(toes, approach), Is.LessThan(6f));
        }

        [UnityTest]
        public IEnumerator BirdStrikeCableAndHardLandingEachEndTheSortie()
        {
            yield return Dispatch();
            MoveTo(course.birds[4].position,Vector3.zero);
            yield return new WaitForSeconds(.18f);
            Assert.That(flight.Outcome,Does.Contain("Bird strike"));float startY=flight.Body.position.y;
            yield return new WaitForSeconds(.55f);
            Assert.That(flight.Body.position.y,Is.LessThan(startY-.4f),"Motors must cut and the drone must fall.");
            Retry();
            var cable=Object.FindFirstObjectByType<PowerLineHazard>().GetComponentsInChildren<BoxCollider>();
            Vector3 wireMid=System.Array.FindLast(cable,c=>c.isTrigger).bounds.center;
            MoveTo(wireMid,Vector3.zero);yield return new WaitForSeconds(.18f);
            Assert.That(flight.Outcome,Does.Contain("Power line"));Retry();
            // Command the same unassisted full descent available on Q or the right stick.
            flight.GetComponent<FlightInput>().enabled=false;
            MoveTo(flight.destination.position+Vector3.up*7,Vector3.zero);
            flight.controller.Command=Vector3.down;
            float fastest=0;
            for(float end=Time.time+6;Time.time<end && flight.State==FlightState.Flying;)
            {
                fastest=Mathf.Max(fastest,-flight.Body.linearVelocity.y);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(fastest,Is.GreaterThan(flight.maximumLandingImpact),"Full descent must reach an unsafe impact speed.");
            Assert.That(flight.Outcome,Does.Contain("Hard landing"));Retry();
            // Above the pass the first metres can form a visible hook even when the world-space line is smooth.
            MoveTo(new Vector3(-49,70,-22), Vector3.zero);
            flight.transform.rotation = flight.Body.rotation = Quaternion.Euler(0,40,0);
            var gimbal = Object.FindFirstObjectByType<FlightCamera>();
            gimbal.ResetLook(); gimbal.AdjustPitch(18f);
            yield return null; yield return null;
            var camera = gimbal.GetComponent<Camera>();
            Vector2 ScreenPoint(int i) => camera.WorldToScreenPoint(course.guidance.GetPosition(i));
            for (int i = 2; i < 7; i++)
            {
                float bend = Vector2.Angle(ScreenPoint(i - 1) - ScreenPoint(i - 2), ScreenPoint(i) - ScreenPoint(i - 1));
                Assert.That(bend, Is.LessThan(25f), "The near end of the route should curve gently in the pilot's view.");
            }
            MoveTo(flight.destination.position+Vector3.up*15,Vector3.zero);
            yield return null;yield return null;
            Assert.That(course.Searching && !course.Guiding,Is.True);
            Assert.That(flight.State,Is.EqualTo(FlightState.Flying));
            MoveTo(flight.launch.position+Vector3.up*20,Vector3.zero);yield return null;
            Assert.That(course.Guiding,Is.False,"A search sortie cannot reveal the house by leaving the village.");

            void Retry()
            {
                Assert.That(scenario.ResetFlight(),Is.True);Assert.That(course.Searching,Is.False);
                Assert.That(scenario.HasCargo,Is.True);scenario.BeginFlight();
            }
            void MoveTo(Vector3 p,Vector3 velocity)
            {
                flight.Body.position=p;flight.transform.position=p;flight.Body.linearVelocity=velocity;
                flight.controller.Command=Vector3.zero;Physics.SyncTransforms();
            }
        }

        [UnityTest]
        public IEnumerator TouchSelectsHandsetWhilstHeadLooksAway()
        {
            var oldBackground=InputSystem.settings.backgroundBehavior;
            var oldRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
            const string layout="AirBridgeAimTest";
            InputDevice device=null;
            try
            {
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.RegisterLayout(@"{
                    ""name"":""AirBridgeAimTest"",""extend"":""XRController"",""controls"":[
                    {""name"":""pointerPosition"",""layout"":""Vector3""},{""name"":""pointerRotation"",""layout"":""Quaternion""},
                    {""name"":""triggerPressed"",""layout"":""Button""}]}");
                device=InputSystem.AddDevice(layout);InputSystem.SetDeviceUsage(device,CommonUsages.RightHand);
                var views=Object.FindFirstObjectByType<FlightQuestPresentation>();views.ConfigureForPlatform(true);
                scenario.BeginExercise();yield return null;
                var hands=Object.FindFirstObjectByType<TrackedRescueControllers>();
                var head=views.questCamera.transform;var space=head.parent;
                var phone=GameObject.Find("Dispatch phone").transform;
                var origin=phone.position+Vector3.up*.50f+Vector3.forward*.65f;
                var orientation=Quaternion.LookRotation(phone.position-origin);
                head.rotation=Quaternion.LookRotation(Vector3.up,Vector3.forward);
                using (StateEvent.From(device,out var e))
                {
                    ((Vector3Control)device["devicePosition"]).WriteValueIntoEvent(space.InverseTransformPoint(origin),e);
                    ((QuaternionControl)device["deviceRotation"]).WriteValueIntoEvent(Quaternion.identity,e);
                    ((Vector3Control)device["pointerPosition"]).WriteValueIntoEvent(space.InverseTransformPoint(origin),e);
                    ((QuaternionControl)device["pointerRotation"]).WriteValueIntoEvent(Quaternion.Inverse(space.rotation)*orientation,e);
                    ((ButtonControl)device["isTracked"]).WriteValueIntoEvent(1f,e);
                    InputSystem.QueueEvent(e);
                }
                yield return null;yield return null;
                Assert.That(hands.TryAim(out var ray),Is.True);
                Assert.That(Vector3.Angle(head.forward,ray.direction),Is.GreaterThan(50));
                Assert.That(Object.FindFirstObjectByType<GroundRescuePlayer>().TargetPrompt,Is.EqualTo("Answer 119 dispatch"));
                Set("triggerPressed",1f);yield return null;yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.ListenToReport));
                Set("isTracked",0f);yield return null;yield return null;
                Assert.That(hands.TryAim(out _),Is.False);Assert.That(hands.beam.enabled,Is.False);
            }
            finally
            {
                if(device!=null)InputSystem.RemoveDevice(device);
                InputSystem.RemoveLayout(layout);
                InputSystem.settings.backgroundBehavior=oldBackground;InputSystem.settings.editorInputBehaviorInPlayMode=oldRouting;
            }
            void Set(string control,float value)
            {
                using(StateEvent.From(device,out var e))
                {
                    ((ButtonControl)device[control]).WriteValueIntoEvent(value,e);
                    InputSystem.QueueEvent(e);
                }
            }
        }
    }
}
