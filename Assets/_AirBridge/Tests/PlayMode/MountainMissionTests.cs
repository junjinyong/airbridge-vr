using System.Collections;
using AirBridge.Drone;
using AirBridge.Mission;
using AirBridge.UI;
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
            Assert.That(course.Radio.Caption,Is.Null,"The start screen must wait for the start button.");
            Assert.That(flight.landingRadius,Is.EqualTo(9.75f));
        }

        // With a saturated velocity integral, a neutral aircraft used to fly back
        // through its stopping point and leave the training ring unaided.
        [UnityTest]
        public IEnumerator NeutralStopPreservesCoastWithoutReversing()
        {
            flight.GetComponent<FlightInput>().enabled=false;
            course.enabled=false;
            course.ShowLoadedKits(2);
            flight.ResetFlight();
            flight.BeginFlight();
            flight.Body.position=flight.launch.position+Vector3.up*20;
            var step=new WaitForFixedUpdate();
            flight.controller.Command=Vector3.forward;
            for (int i=0;i<Mathf.RoundToInt(5/Time.fixedDeltaTime);i++) yield return step;
            float release=flight.Body.position.z, peak=release;
            Assert.That(flight.Body.linearVelocity.z,Is.InRange(7.5f,8.5f));
            flight.controller.Command=Vector3.zero;
            for (int i=0;i<Mathf.RoundToInt(14/Time.fixedDeltaTime);i++)
            {
                yield return step;
                peak=Mathf.Max(peak,flight.Body.position.z);
                Assert.That(flight.Body.linearVelocity.z,Is.GreaterThan(-.3f));
            }
            Assert.That(peak-release,Is.InRange(12.5f,14.5f));
            Assert.That(peak-flight.Body.position.z,Is.LessThan(1.5f));
        }

        [UnityTest]
        public IEnumerator DesktopDispatchGuidesLoadingAndExplainsWrongChoice()
        {
            var player = Object.FindFirstObjectByType<GroundRescuePlayer>();
            var hud = Object.FindFirstObjectByType<FlightQuestPresentation>().hud.transform;
            var phone = GameObject.Find("Dispatch phone").transform;
            var callLamp = GameObject.Find("Incoming call indicator").transform.Find("Lit lens").gameObject;
            var shelfLamp = GameObject.Find("Supply shelf work light").transform.Find("Lit lens").gameObject;
            var objective = hud.Find("Mission/Objective").GetComponent<UnityEngine.UI.Text>();
            var card = hud.Find("Supply card").gameObject;
            Assert.That(callLamp.activeSelf || shelfLamp.activeSelf, Is.False);

            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var routing = settings.editorInputBehaviorInPlayMode;
            var cursor = Cursor.lockState;
            Mouse mouse = null;
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                mouse = InputSystem.AddDevice<Mouse>();
                scenario.BeginExercise();
                yield return new WaitUntil(() => callLamp.activeSelf, System.TimeSpan.FromSeconds(12),
                    () => Assert.Fail("The incoming call did not light the phone indicator."));
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.AnswerPhone));
                Assert.That(shelfLamp.activeSelf, Is.False);

                yield return AimAndClick(phone, phone.position, Vector3.forward);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.ListenToReport));
                Assert.That(callLamp.activeSelf || shelfLamp.activeSelf, Is.False);
                Assert.That(scenario.ReportSubtitle, Does.Contain("shivering").And.Not.Contain("blanket"));
                var clip = phone.GetComponent<AudioSource>().clip;
                Assert.That(clip.name, Is.EqualTo("dispatch-mountain"));
                Assert.That(clip.length, Is.GreaterThan(0f));

                yield return new WaitUntil(() => shelfLamp.activeSelf, System.TimeSpan.FromSeconds(35),
                    () => Assert.Fail("The supply shelf did not light after the order."));
                yield return new WaitForSecondsRealtime(.11f);
                Assert.That(objective.text, Is.EqualTo("Select supplies for delivery 01"));

                var medicine = GameObject.Find("Sealed medicine kit").transform;
                var blanket = GameObject.Find("Thermal blanket").transform;
                yield return AimAndClick(medicine, TargetCenter(medicine), Vector3.back, "Sealed kit assigned by dispatch.");
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.CollectSupply));
                Assert.That(scenario.LoadedCount, Is.Zero);
                Assert.That(scenario.Feedback, Does.Contain("stay warm").And.Not.Contain("blanket"));
                Assert.That(medicine.gameObject.activeSelf && shelfLamp.activeSelf, Is.True);

                yield return AimAndClick(blanket, TargetCenter(blanket), Vector3.back, "Helps prevent heat loss.");
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.LoadSupply));
                Assert.That(card.activeSelf || shelfLamp.activeSelf, Is.False);
                yield return AimAndClick(flight.transform, TargetCenter(flight.transform), Vector3.forward);
                Assert.That(scenario.LoadedCount, Is.EqualTo(1));
                Assert.That(shelfLamp.activeSelf, Is.True);
                Assert.That(objective.text, Is.EqualTo("Select the sealed medicine kit"));

                yield return AimAndClick(medicine, TargetCenter(medicine), Vector3.back, "Sealed kit assigned by dispatch.");
                yield return AimAndClick(flight.transform, TargetCenter(flight.transform), Vector3.forward);
                Assert.That(scenario.LoadedCount, Is.EqualTo(2));
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.ReadyToFly));
                Assert.That(shelfLamp.activeSelf, Is.False);
                var monitor = GameObject.Find("Pilot monitor").transform;
                Assert.That(monitor.Find("Link header/Call sign").GetComponent<UnityEngine.UI.Text>().text,
                    Does.Contain("CARGO LOADED"));

                var console = GameObject.Find("Console display").transform;
                yield return AimAndClick(console, TargetCenter(console), -scenario.PilotStation.forward);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.PilotBriefing));
                Assert.That(flight.State, Is.EqualTo(FlightState.Ready));
            }
            finally
            {
                if (mouse != null) InputSystem.RemoveDevice(mouse);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = routing;
                Cursor.lockState = cursor;
            }

            static Vector3 TargetCenter(Transform item) => item.GetComponentInChildren<Collider>().bounds.center;

            IEnumerator AimAndClick(Transform target, Vector3 point, Vector3 outward, string purpose = null)
            {
                Vector3 position = point + outward * 1.25f;
                position.y = flight.heightfield.Sample(position.x, position.z) + .17f;
                Vector3 direction = point - position;
                float yaw = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
                player.Enter(position, yaw, point);
                yield return new WaitForSecondsRealtime(.13f);
                Assert.That(player.TargetPrompt, Is.Not.Null, $"The PC reticle should reach {target.name}.");
                if (target == flight.transform)
                {
                    Assert.That(OutlineVisible(flight.GetComponent<FlightInput>().cameraView.visual.transform), Is.True);
                    Assert.That(card.activeSelf || OutlineVisible(course.firstParcel.transform), Is.False);
                }
                if (purpose != null)
                {
                    Assert.That(card.activeSelf && OutlineVisible(target), Is.True);
                    Assert.That(card.transform.Find("Supply purpose").GetComponent<UnityEngine.UI.Text>().text, Is.EqualTo(purpose));
                }
                if (Application.isBatchMode)
                    scenario.Interact(target);
                else
                {
                    Cursor.lockState = CursorLockMode.Locked;
                    InputSystem.QueueStateEvent(mouse, new MouseState().WithButton(MouseButton.Left));
                    yield return null;
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                }
                yield return new WaitForSecondsRealtime(.13f);
                if (target == flight.transform)
                    Assert.That(OutlineVisible(target), Is.False, "Loading clears the airframe cue.");
            }
        }

        private IEnumerator PrepareBriefing()
        {
            scenario.BeginExercise();
            Assert.That(scenario.BeginFlight(),Is.False);
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.OperatorBriefing));
            Assert.That(course.Radio.Caption,Does.Contain("Emergency Drone Center"));
            yield return new WaitUntil(()=>scenario.Phase==RescuePhase.AnswerPhone,
                System.TimeSpan.FromSeconds(12),()=>Assert.Fail("Phone did not ring after the opening briefing."));
            var phone=GameObject.Find("Dispatch phone");
            scenario.Interact(phone.transform);
            Assert.That(scenario.ReportSubtitle,Does.Contain("119 dispatch"));
            Assert.That(scenario.ReportSubtitle,Does.Contain("Solgae"));
            Assert.That(phone.GetComponent<AudioSource>().clip,Is.Not.Null);
            yield return new WaitUntil(()=>scenario.Phase==RescuePhase.CollectSupply,
                System.TimeSpan.FromSeconds(35),()=>Assert.Fail("Dispatch audio did not finish"));
            var parcel=GameObject.Find("Sealed medicine kit");
            scenario.Interact(parcel.transform);
            Assert.That(scenario.LoadedCount,Is.Zero,"The wrong kit cannot enter custody for stop 01.");
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.CollectSupply));
            scenario.Interact(GameObject.Find("Thermal blanket").transform);
            scenario.Interact(flight.transform);
            Assert.That(course.firstParcel.activeSelf,Is.True);
            Assert.That(scenario.LoadedCount,Is.EqualTo(1));
            Assert.That(scenario.PromptFor(parcel.transform),Does.Contain("Pick up"));
            scenario.Interact(parcel.transform);scenario.Interact(flight.transform);
            Assert.That(course.loadedParcel.activeSelf,Is.True);
            Assert.That(scenario.LoadedCount,Is.EqualTo(2));
            scenario.Interact(GameObject.Find("Console display").transform);
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.PilotBriefing));
            Assert.That(flight.State,Is.EqualTo(FlightState.Ready));
            yield return null;
            yield return null;
            var link=Object.FindFirstObjectByType<PilotStationLink>();
            Assert.That(link.FeedActive,Is.True);
            Assert.That(scenario.PilotStation.GetComponentsInChildren<TextMesh>(true),Is.Empty);
            var nameplate=scenario.PilotStation.Find("Pilot console lettering");
            Assert.That(nameplate,Is.Not.Null);
            Assert.That(nameplate.gameObject.activeInHierarchy,Is.True);
            Assert.That(nameplate.GetComponent<MeshRenderer>().sharedMaterial.GetTag("RenderType",false),Is.EqualTo("Opaque"));
            foreach (var panel in Object.FindObjectsByType<PilotPanel>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                Assert.That(panel.GetComponent<CanvasRenderer>(),Is.Not.Null,panel.name+" needs a renderer for its backdrop.");
            Assert.That(link.MonitorCamera.targetTexture.IsCreated(),Is.True);
            Assert.That(link.MonitorCamera.stereoEnabled,Is.False);
            var visible=Object.FindFirstObjectByType<FlightQuestPresentation>();
            var pose=visible.desktopCamera.GetComponent<FlightCamera>().TakeoffView(visible.IsQuest);
            Assert.That(Vector3.Distance(link.MonitorCamera.transform.position,pose.position),Is.LessThan(.001f));
        }

        private IEnumerator SkipAndLaunch(bool launch = true)
        {
            var settings = InputSystem.settings;
            var bg = settings.backgroundBehavior;
            var route = settings.editorInputBehaviorInPlayMode;
            Keyboard keys = null;
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keys = InputSystem.AddDevice<Keyboard>();
                InputSystem.EnableDevice(keys);
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                yield return null;
                var link = Object.FindFirstObjectByType<PilotStationLink>();
                if (flight.Training.InMission)
                {
                    yield return new WaitUntil(()=>flight.Training.CanSkip && !link.Linking,System.TimeSpan.FromSeconds(5),
                        ()=>Assert.Fail($"Tutorial skip unavailable: {flight.Drill}, contact {flight.DestinationContact}, {flight.HeightAboveGround} m"));
                    InputSystem.QueueStateEvent(keys,new KeyboardState(Key.Space));
                    yield return new WaitUntil(()=>flight.Training.Skipped,System.TimeSpan.FromSeconds(4),()=>Assert.Fail("Ground skip timed out."));
                    InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));
                    yield return new WaitUntil(()=>flight.AwaitingLift && !link.Linking,System.TimeSpan.FromSeconds(7),()=>Assert.Fail("No full-screen handoff."));
                    yield return null;
                    Assert.That(flight.Elapsed,Is.Zero,"Holding climb through the handoff must not start the clock.");
                    Assert.That(flight.TimeLeft,Is.EqualTo(flight.timeLimitSeconds));
                    Assert.That(course.Telemetry.Battery,Is.EqualTo(1f));
                    InputSystem.QueueStateEvent(keys,new KeyboardState());
                    yield return null; yield return null;
                }
                if (!launch) yield break;
                InputSystem.QueueStateEvent(keys,new KeyboardState(Key.E));
                yield return new WaitUntil(()=>!flight.AwaitingLift && flight.controller.Running,System.TimeSpan.FromSeconds(3),
                    ()=>Assert.Fail("A new climb must start the timed flight."));
                InputSystem.QueueStateEvent(keys,new KeyboardState());
                yield return null;
            }
            finally
            {
                if (keys != null) InputSystem.RemoveDevice(keys);
                settings.backgroundBehavior = bg;
                settings.editorInputBehaviorInPlayMode = route;
            }
        }

        private IEnumerator Dispatch()
        {
            yield return PrepareBriefing();
            var link=Object.FindFirstObjectByType<PilotStationLink>();
            if (Application.isBatchMode)
            {
                // A batch Editor cannot keep the desktop cursor locked. Exercise the same console handoff
                // directly here, and exercise the real Enter binding in the graphical Editor.
                link.Connect();
            }
            else
            {
                var background=InputSystem.settings.backgroundBehavior;
                var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
                var cursor=Cursor.lockState;
                Keyboard keyboard=null;
                try
                {
                    InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                    InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                    keyboard=InputSystem.AddDevice<Keyboard>();
                    InputSystem.EnableDevice(keyboard);
                    Cursor.lockState=CursorLockMode.Locked;
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null; // Start from an idle, bound keyboard after the Game view acquires the cursor.
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));
                    yield return new WaitUntil(()=>link.Linking || scenario.Phase==RescuePhase.Flying,
                        System.TimeSpan.FromSeconds(4),
                        ()=>Assert.Fail($"Desktop Enter failed to arm (phase {scenario.Phase}, cursor {Cursor.lockState}, key {keyboard.enterKey.isPressed})."));
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                finally
                {
                    if (keyboard!=null) InputSystem.RemoveDevice(keyboard);
                    Cursor.lockState=cursor;
                    InputSystem.settings.backgroundBehavior=background;
                    InputSystem.settings.editorInputBehaviorInPlayMode=routing;
                }
            }
            yield return new WaitUntil(()=>!link.Linking,System.TimeSpan.FromSeconds(5),()=>Assert.Fail("Video link did not hand over"));
            Assert.That(flight.Training.InMission && !link.FeedActive,Is.True);
            yield return SkipAndLaunch();
            Assert.That(link.FeedActive,Is.False);
            Assert.That(link.MonitorCamera.targetTexture,Is.Null);
            Assert.That(link.FadeOpacity,Is.Zero);
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.Flying));
            var view=flight.GetComponent<FlightInput>().cameraView;
            var shell=course.loadedParcel.GetComponentsInChildren<Renderer>(true);
            Assert.That(shell.Length,Is.GreaterThan(0));
            int startFrame=Time.frameCount, sceneHandle=course.gameObject.scene.handle;
            for (int n=0;n<3;n++)
            {
                yield return null;
                yield return null;
                Assert.That(course.loadedParcel.activeSelf && scenario.HasCargo,Is.True);
                Assert.That(view.IsThirdPerson,Is.EqualTo(n==1));
                foreach (var part in shell) Assert.That(part.forceRenderingOff,Is.EqualTo(n!=1));
                if (n<2) view.ToggleView();
            }
            Assert.That(Application.isPlaying && sceneHandle==course.gameObject.scene.handle,Is.True);
            Assert.That(Time.frameCount,Is.GreaterThan(startFrame));
        }

        [UnityTest]
        public IEnumerator FlyThePassSearchLandAndWitnessReceipt() => FlyBothStops(false);

        [UnityTest]
        public IEnumerator QuestPresentationFliesBothStops() => FlyBothStops(true);

        private IEnumerator FlyBothStops(bool quest)
        {
            var presentation = Object.FindFirstObjectByType<FlightQuestPresentation>();
            if (quest)
            {
                presentation.ConfigureForPlatform(true);
                scenario.StartScenario();
                yield return null;
            }
            var line = course.guidance;
            Assert.That(line.positionCount, Is.GreaterThan(course.corridor.Length * 2));
            var road = course.transform.Find("Village road").GetComponent<MeshFilter>();
            var edges = road.sharedMesh.vertices;
            Vector3 CenterAt(int i) => road.transform.TransformPoint((edges[2*i]+edges[2*i+1])*.5f);
            int roadSegment = 0;
            for (int i = 0; i < line.positionCount; i++)
            {
                Vector3 point = line.GetPosition(i);
                if (point.z >= course.valleyCheckpoint.z) break;
                while (roadSegment+2 < edges.Length/2 && CenterAt(roadSegment+1).z < point.z)
                    roadSegment++;
                Vector3 a = CenterAt(roadSegment), b = CenterAt(roadSegment+1);
                float center = Mathf.Lerp(a.x,b.x,Mathf.InverseLerp(a.z,b.z,point.z));
                Assert.That(Mathf.Abs(point.x-center),Is.LessThan(1.5f),$"Guide should follow the road at {point.z:F1} m.");
                Assert.That(point.y-flight.heightfield.Sample(point.x,point.z),Is.GreaterThan(point.z < -30f ? 12.5f : 9.5f));
            }
            float sharpestTurn = 0f;
            bool guideStaysNearRoad = false;
            for (int i = 2; i < line.positionCount; i++)
            {
                var a = line.GetPosition(i - 2); var b = line.GetPosition(i - 1); var c = line.GetPosition(i);
                sharpestTurn = Mathf.Max(sharpestTurn, Vector3.Angle(b - a, c - b));
                float pastGate = c.z - course.valleyCheckpoint.z;
                if (pastGate >= 5f && pastGate <= 16f)
                {
                    Assert.That(c.x - course.valleyCheckpoint.x, Is.InRange(0f, 6f),
                        "Keep the first visible leg near the road instead of pulling the pilot sideways.");
                    guideStaysNearRoad = true;
                }
                if (c.z >= 64f && c.z <= 76f) Assert.That(c.x, Is.GreaterThan(12f), "Clear the east end of the wires.");
            }
            Assert.That(guideStaysNearRoad, Is.True);
            Assert.That(sharpestTurn, Is.LessThan(18f), "No hard waypoint corners on the rendered route.");
            Assert.That(line.GetPosition(line.positionCount - 1), Is.EqualTo(course.corridor[^1]));
            Assert.That(course.birds.Length, Is.GreaterThanOrEqualTo(30));
            Assert.That(course.wireBypassMarker.activeSelf, Is.False);
            var woodland = course.transform.Find("Obstacle woodland");
            Assert.That(woodland.Find("Wooded valley shoulders").childCount, Is.GreaterThan(10));
            Assert.That(woodland.Find("Trees below the transmission crossing").childCount, Is.GreaterThan(4));
            yield return Dispatch();
            var rotors=flight.GetComponentInChildren<AirBridge.Drone.RotorVisuals>(true);
            Assert.NotNull(rotors);
            bool poweredWithCargo=false;
            var oldScale=Time.timeScale;
            Assert.That(flight.Body.mass, Is.EqualTo(1.50f).Within(.01f));
            Assert.That(flight.timeLimitSeconds, Is.EqualTo(240f));
            try
            {
                flight.GetComponent<FlightInput>().enabled=false;
                Time.timeScale=4;
                bool rain=false,wind=false,guidanceEnded=false,carriedFromDrone=false;
                bool sawLandingTape=false,sawRainOnCamera=false,sawCrosswindGauge=false;
                bool sawFlockOverTrack=false,sawWireBypass=false;
                var hud=Object.FindFirstObjectByType<MountainHud>();
                var lens=hud.GetComponentInChildren<CameraRain>(true);
                var targets=new System.Collections.Generic.List<Vector3>();
                targets.Add(new Vector3(flight.launch.position.x,47,flight.launch.position.z));
                int gateIndex = -1;
                foreach (var point in course.corridor)
                {
                    if (point == course.valleyCheckpoint)
                    {
                        gateIndex = targets.Count;
                        targets.Add(point-Vector3.forward*11f+Vector3.up*1.5f);
                        targets.Add(point+Vector3.forward*9f+Vector3.up*1.5f);
                    }
                    else targets.Add(point+Vector3.up*1.5f);
                }
                Assert.That(gateIndex,Is.GreaterThanOrEqualTo(0));
                targets.Add(new Vector3(flight.destination.position.x,49,flight.destination.position.z));
                targets.Add(flight.destination.position+Vector3.up*.14f);
                int index=0;
                while(flight.State is FlightState.Flying or FlightState.ParkedForDelivery)
                {
                    if (flight.State==FlightState.Flying && course.DeliveredCount==0 && rotors.Rate(0)>0)
                        poweredWithCargo=true;
                    if (flight.State==FlightState.ParkedForDelivery)
                    {
                        float firstArrival=flight.Elapsed;
                        Assert.That(flight.FirstTouchdownSpeed, Is.InRange(.01f, flight.maximumLandingImpact));
                        Assert.That(flight.FinalTouchdownSpeed, Is.Null);
                        Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.Flying));
                        Assert.That(course.firstParcel.transform.parent,Is.EqualTo(flight.transform));
                        Assert.That(scenario.TryReleaseFirstKit(),Is.True);
                        Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.WitnessFirstCollection));
                        Assert.That(course.firstResident.gameObject.activeInHierarchy,Is.True);
                        Assert.That(scenario.TryReleaseFirstKit(),Is.False,"A second activation cannot duplicate a delivery.");
                        yield return new WaitUntil(()=>!course.ReleasingKit, System.TimeSpan.FromSeconds(4),
                            ()=>Assert.Fail("The blanket kit did not reach the ground."));
                        var hull=course.aircraftHull.bounds;
                        var drop=course.firstParcel.transform.position;
                        var side=MountainCourse.Plan(drop-hull.center);
                        var door=MountainCourse.Plan(course.firstDoorway.position-hull.center);
                        Assert.That(Vector2.Dot(side.normalized,door.normalized),Is.GreaterThan(.99f));
                        drop.y=hull.center.y;
                        Assert.That(Vector3.Distance(hull.ClosestPoint(drop),drop),Is.GreaterThan(.45f));
                        yield return new WaitUntil(()=>course.firstParcel.transform.parent==course.firstResident.hand,
                            System.TimeSpan.FromSeconds(8),()=>Assert.Fail("The resident never picked up the blanket kit."));
                        Assert.That(course.Radio.Caption,Does.Contain("Blanket received"));
                        Assert.That(Resources.Load<AudioClip>("RescueScenarios/Audio/solgae-first-receipt"),Is.Not.Null);
                        var pickup=course.firstResident.transform.position;
                        yield return new WaitUntil(()=>course.DeliveredCount==1, System.TimeSpan.FromSeconds(5),
                            ()=>Assert.Fail("The pilot view did not return after the first receipt."));
                        Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.Flying));
                        Assert.That(scenario.LoadedCount,Is.EqualTo(1));
                        Assert.That(flight.Body.mass, Is.EqualTo(1.14f).Within(.01f));
                        Assert.That(flight.landingRadius,Is.EqualTo(6.65f));
                        Assert.That(course.firstParcel.transform.parent,Is.EqualTo(course.firstResident.hand));
                        Assert.That(course.loadedParcel.activeSelf,Is.True);
                        Assert.That(flight.Elapsed,Is.GreaterThan(firstArrival));
                        Assert.That(flight.FirstTouchdownSpeed, Is.Not.Null, "Retain the first impact through departure.");
                        var departure=course.firstResident.transform.position;
                        Assert.That(Vector3.Distance(departure,pickup),Is.GreaterThan(1.5f));
                        Assert.That(course.firstResident.gameObject.activeSelf,Is.True,"Takeoff is available while the resident is still outside.");
                        var camera=flight.GetComponent<FlightInput>().cameraView;
                        Assert.That(camera.enabled,Is.True,"The aircraft view must be active when the E prompt appears.");
                        Assert.That(Vector3.Distance(camera.transform.position,camera.TakeoffView(quest).position),Is.LessThan(.1f));
                        Assert.That(flight.controller.Running,Is.False,"Wait for an explicit second takeoff.");
                        Assert.True(poweredWithCargo);
                        Assert.Zero(rotors.Rate(0),"Stopped during the first receipt");
                        yield return Relaunch(quest);
                        yield return new WaitForSeconds(.25f);
                        Assert.That(Vector3.Distance(course.firstResident.transform.position,departure),Is.GreaterThan(.20f));
                        targets.Clear();
                        targets.Add(flight.Body.position + Vector3.up * 11f);
                        targets.Add(new Vector3(flight.destination.position.x,49,flight.destination.position.z));
                        targets.Add(flight.destination.position+Vector3.up*.14f);
                        index=0;
                    }
                    var delta=targets[index]-flight.Body.position;
                    var velocity=flight.Body.linearVelocity;
                    bool nearGate = course.DeliveredCount == 0 && index >= gateIndex && index <= gateIndex+1;
                    var horizontal=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(delta*.68f-velocity*.75f,Vector3.up),nearGate ? 5.5f : 7.5f);
                    var local=Quaternion.Inverse(Quaternion.Euler(0,flight.transform.eulerAngles.y,0))*horizontal;
                    float Axis(float v)=>Mathf.Sign(v)*Mathf.Pow(Mathf.Clamp01(Mathf.Abs(v)/flight.controller.horizontalSpeed),2);
                    float down=index==targets.Count-1 && flight.HeightAboveGround<3f?-.45f:-2.2f;
                    float vertical=Mathf.Clamp(delta.y,down,2.5f);
                    flight.controller.Command=new Vector3(Axis(local.x),vertical/flight.controller.climbSpeed,Axis(local.z));
                    float alignment = index==targets.Count-2 ? 2f : nearGate ? 4f : 9f;
                    if(index<targets.Count-1 && Mathf.Abs(delta.y)<2.3f && MountainCourse.Plan(delta).magnitude<alignment)index++;
                    if (course.DeliveredCount == 0 && flight.Body.position.z > course.valleyCheckpoint.z+5f && index >= gateIndex+1)
                        Assert.That(course.ValleyCleared, Is.True, $"Missed the low crossing at {flight.Body.position} after {flight.Elapsed:F1}s.");
                    rain|=course.RainIntensity>.8f;wind|=course.Crosswind>2f;
                    if (flight.transform.position.z < -82f)
                    {
                        Assert.That(course.FlockWarningActive,Is.False);
                        Assert.That(course.Advisory ?? "",Does.Not.Contain("FLOCK"));
                    }
                    if (!sawFlockOverTrack && !course.ValleyCleared && flight.Body.position.z >= -32f && course.FlockWarningActive)
                    {
                        var flock = course.FlockBounds;
                        Assert.That(Mathf.Abs(flock.center.x-course.valleyCheckpoint.x), Is.LessThan(15f));
                        Assert.That(flock.size.y, Is.GreaterThan(35f));
                        Assert.That(flock.min.y, Is.GreaterThan(course.valleyCheckpoint.y+7f));
                        sawFlockOverTrack = true;
                    }
                    if (course.wireBypassMarker.activeSelf)
                    {
                        Assert.That(course.ValleyCleared, Is.True);
                        Assert.That(course.wireBypassMarker.transform.position.x, Is.GreaterThan(course.WireBounds.max.x+20f));
                        sawWireBypass = true;
                    }
                    sawLandingTape|=hud.LandingMode && GameObject.Find("Vertical speed scale")!=null;
                    if (!sawRainOnCamera && lens.enabled && RenderSettings.skybox.GetFloat("_Storm")>.5f)
                    {
                        Assert.That(course.AdvisoryKind,Is.EqualTo(MountainCourse.FlightAdvisory.Rain));
                        var advisory = presentation.hud.transform.Find("Flight advisory/Advisory").GetComponent<UnityEngine.UI.Text>();
                        Assert.That(advisory.gameObject.activeInHierarchy,Is.True);
                        Assert.That(advisory.text,Is.EqualTo("RAIN  |  LOW VISIBILITY"));
                        sawRainOnCamera=true;
                    }
                    sawCrosswindGauge|=course.Crosswind>1 && GameObject.Find("Wind bearing")!=null;
                    if(course.Searching && !guidanceEnded)
                    {
                        var graphic=GameObject.Find("Search area and aircraft").GetComponent<CanvasRenderer>();
                        Assert.That(graphic.GetMesh().vertexCount,Is.GreaterThan(100),"The village and live marker are drawn.");
                        guidanceEnded=true;Assert.That(course.Guiding,Is.False);
                        Assert.That(course.guidance.positionCount,Is.Zero);
                        Assert.That(MountainCourse.Plan(flight.Body.position-course.corridor[^1]).magnitude,
                            Is.GreaterThan(32),"Visual search starts well before the former red point.");
                    }
                    yield return null;
                }
                Assert.That(flight.State,Is.EqualTo(FlightState.Succeeded),
                    $"{flight.Outcome} at {flight.Body.position}. Waypoint {index}, valley {course.ValleyCleared}, kits {course.DeliveredCount}, contact {flight.DestinationContact}.");
                Assert.That(flight.FinalTouchdownSpeed, Is.InRange(.01f, flight.maximumLandingImpact));
                float landingTime = flight.Elapsed;
                yield return null;
                float landingBattery = course.Telemetry.Battery;
                Assert.That(GameObject.Find("Delivery result"), Is.Null, "Wait for the second witnessed receipt.");
                Assert.That(course.ValleyCleared,Is.True,"The normal route must clear the low corridor.");
                Assert.That(sawFlockOverTrack && sawWireBypass, Is.True,
                    $"Flock crossed over the road: {sawFlockOverTrack}. Right-side gate appeared: {sawWireBypass}.");
                Assert.That(course.wireBypassMarker.activeSelf, Is.False);
                Assert.That(rain && wind && guidanceEnded,Is.True);
                Assert.That(sawLandingTape && sawRainOnCamera && sawCrosswindGauge,Is.True,
                    $"Approach {sawLandingTape}, rain {sawRainOnCamera}, crosswind {sawCrosswindGauge}");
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
                Assert.Zero(rotors.Rate(0),"Stopped during the final receipt");
                Assert.That(inbound && outbound, Is.True, "Walk towards both the aircraft and the door.");
                Assert.That(carriedFromDrone,Is.True,"The resident visibly takes custody.");
                foreach (var part in course.loadedParcel.GetComponentsInChildren<Renderer>(true))
                    Assert.That(part.forceRenderingOff,Is.False);
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.Complete));
                Assert.That(course.DeliveredCount,Is.EqualTo(2));
                Assert.That(course.firstResident.gameObject.activeSelf,Is.False,"The first resident continues inside after takeoff.");
                Assert.That(Vector2.Distance(MountainCourse.Plan(course.firstResident.transform.position),
                    MountainCourse.Plan(course.firstInterior.position)),Is.LessThan(.13f));
                Assert.That(course.resident.gameObject.activeSelf,Is.False);
                Assert.That(scenario.LoadedCount,Is.Zero);
                Assert.That(flight.Body.mass, Is.EqualTo(1f).Within(.01f));
                Assert.That(flight.Elapsed, Is.EqualTo(landingTime), "Exclude the final receipt from mission time.");
                Assert.That(course.Telemetry.Battery, Is.EqualTo(landingBattery), "Freeze battery at the final landing.");
                Assert.That(landingBattery, Is.GreaterThan(0).And.LessThan(1));
                yield return new WaitForSecondsRealtime(.15f);
                Transform result = GameObject.Find("Delivery result").transform;
                int seconds = Mathf.FloorToInt(landingTime);
                Assert.That(Label(result, "Deliveries/Deliveries value"), Is.EqualTo("2/2"));
                Assert.That(Label(result, "Mission time/Mission time value"), Is.EqualTo($"{seconds / 60}:{seconds % 60:00}"));
                Assert.That(Label(result, "Mission time interval"), Is.EqualTo("Liftoff to final landing"));
                Assert.That(Label(result, "Final battery/Final battery value"), Is.EqualTo($"{Mathf.RoundToInt(landingBattery * 100)}%"));
                Assert.That(Label(result, "First touchdown speed/First touchdown speed value"), Is.EqualTo($"{flight.FirstTouchdownSpeed:0.00} m/s"));
                Assert.That(Label(result, "Final touchdown speed/Final touchdown speed value"), Is.EqualTo($"{flight.FinalTouchdownSpeed:0.00} m/s"));
                if (!quest) AssertResultFits(result);
                presentation.ConfigureForPlatform(true);
                yield return null;
                Assert.That(result.IsChildOf(presentation.questCamera.transform), Is.True);
                Assert.That(Label(result, "Deliveries/Deliveries value"), Is.EqualTo("2/2"));
                AssertResultFits(result, presentation.questCamera);
                presentation.ConfigureForPlatform(false);
                Time.timeScale=1;
                yield return ReplayWithX();
                Assert.That(course.resident.gameObject.activeSelf,Is.True);
                Assert.That(course.Searching || course.loadedParcel.activeSelf,Is.False);
                yield return new WaitForSecondsRealtime(.15f);
                AssertResultReset();
                scenario.StartScenario();
                yield return null;
                scenario.BeginTutorial();
                yield return null;
                Assert.True(flight.Practicing);
                Assert.That(scenario.LoadedCount,Is.Zero);
                flight.Challenge.StartFree();
                yield return null;
                Assert.That(flight.Challenge.Phase,Is.EqualTo(ChallengePhase.FreeFlight));
                Assert.That(course.DeliveredCount,Is.Zero);
                Assert.False(course.Guiding || course.loadedParcel.activeSelf || course.firstParcel.activeSelf);
                Assert.That(course.Radio.Caption,Is.Null.Or.Empty);
            }
            finally {Time.timeScale=oldScale;}
        }

        [UnityTest]
        public IEnumerator PayloadResponseDiffersAtEqualClimbAndForwardInput()
        {
            float dryMass = flight.Body.mass;
            course.ShowLoadedKits(2);
            float fullMass = flight.Body.mass;
            const float singleKitMass = 1.14f;
            var testScene = SceneManager.CreateScene("Payload response", new CreateSceneParameters(LocalPhysicsMode.Physics3D));
            var physics = testScene.GetPhysicsScene();
            var reference = flight.GetComponent<BoxCollider>();
            string controllerSettings = JsonUtility.ToJson(flight.controller);
            var fullClimb = Probe(fullMass, Vector3.zero);
            var lightClimb = Probe(singleKitMass, Vector3.right * 20f);
            var fullForward = Probe(fullMass, Vector3.right * 40f);
            var lightForward = Probe(singleKitMass, Vector3.right * 60f);
            const float step = .02f;
            for (int i = 0; i < 50; i++)
            {
                fullClimb.Command = lightClimb.Command = Vector3.up * .7f;
                fullForward.Command = lightForward.Command = Vector3.forward * .7f;
                fullClimb.Step(step);
                lightClimb.Step(step);
                fullForward.Step(step);
                lightForward.Step(step);
                physics.Simulate(step);
            }
            float heavyUp = fullClimb.rb.linearVelocity.y;
            float lightUp = lightClimb.rb.linearVelocity.y;
            float heavyForward = fullForward.rb.linearVelocity.z;
            float lightForwardSpeed = lightForward.rb.linearVelocity.z;
            yield return SceneManager.UnloadSceneAsync(testScene);
            course.ShowLoadedKits(0);
            Debug.Log($"Payload response after 1 s: {fullMass:F2} kg up {heavyUp:F2}, forward {heavyForward:F2} m/s; " +
                $"{singleKitMass:F2} kg up {lightUp:F2}, forward {lightForwardSpeed:F2} m/s.");
            Assert.That(heavyUp, Is.GreaterThan(.1f));
            Assert.That(heavyForward, Is.GreaterThan(.1f));
            Assert.That(lightUp, Is.GreaterThan(heavyUp * 1.1f));
            Assert.That(lightForwardSpeed, Is.GreaterThan(heavyForward * 1.1f));

            QuadcopterPid Probe(float mass, Vector3 position)
            {
                var aircraft = new GameObject("Payload probe");
                SceneManager.MoveGameObjectToScene(aircraft, testScene);
                aircraft.transform.position = position;
                var hull = aircraft.AddComponent<BoxCollider>();
                hull.size = reference.size;
                hull.center = reference.center;
                var body = aircraft.AddComponent<Rigidbody>();
                body.mass = dryMass;
                body.linearDamping = flight.Body.linearDamping;
                body.angularDamping = flight.Body.angularDamping;
                var pid = aircraft.AddComponent<QuadcopterPid>();
                JsonUtility.FromJsonOverwrite(controllerSettings, pid);
                pid.enabled = false;
                pid.ResetController();
                pid.SetPayloadMass(dryMass, mass - dryMass);
                return pid;
            }
        }

        private static string Label(Transform panel, string path) => panel.Find(path).GetComponent<UnityEngine.UI.Text>().text;

        private static void AssertResultFits(Transform panel, Camera eye = null)
        {
            var corners = new Vector3[4];
            foreach (var label in panel.GetComponentsInChildren<UnityEngine.UI.Text>())
            {
                Assert.That(label.preferredWidth, Is.LessThanOrEqualTo(label.rectTransform.rect.width), label.name);
                if (!eye) continue;
                label.rectTransform.GetWorldCorners(corners);
                foreach (var corner in corners)
                {
                    Vector3 viewport = eye.WorldToViewportPoint(corner);
                    Assert.That(viewport.z, Is.GreaterThan(0));
                    Assert.That(viewport.x, Is.InRange(.15f, .85f), label.name);
                    Assert.That(viewport.y, Is.InRange(.15f, .85f), label.name);
                }
            }
        }

        private static void AssertFailureResult(string cause, string action, Camera eye = null)
        {
            var result = GameObject.Find("Flight failure result");
            Assert.That(result, Is.Not.Null);
            Assert.That(Label(result.transform, "Failure cause"), Is.EqualTo(cause));
            Assert.That(Label(result.transform, "Failure action"), Is.EqualTo(action));
            Assert.That(GameObject.Find("Delivery result"), Is.Null);
            AssertResultFits(result.transform, eye);
        }

        private void AssertResultReset()
        {
            Assert.That(GameObject.Find("Flight failure result"), Is.Null);
            Assert.That(GameObject.Find("Delivery result"), Is.Null);
            Assert.That(flight.FirstTouchdownSpeed, Is.Null);
            Assert.That(flight.FinalTouchdownSpeed, Is.Null);
            Assert.That(flight.Elapsed, Is.Zero);
            Assert.That(course.Telemetry.Battery, Is.EqualTo(1f));
            Assert.That(course.DeliveredCount, Is.Zero);
        }

        private IEnumerator DesktopReset(bool hold=false)
        {
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var routing = settings.editorInputBehaviorInPlayMode;
            Keyboard keyboard = null;
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                // Let the batch Editor bind the newly routed keyboard before sending a tap.
                keyboard = InputSystem.AddDevice<Keyboard>();
                InputSystem.EnableDevice(keyboard);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
                yield return new WaitUntil(() => keyboard.rKey.isPressed, System.TimeSpan.FromSeconds(2),
                    () => Assert.Fail("The virtual keyboard did not deliver R."));
                if (hold)
                {
                    yield return new WaitUntil(() => scenario.Phase==RescuePhase.ChooseExercise,
                        System.TimeSpan.FromSeconds(3), () => Assert.Fail("Holding R did not return to the menu."));
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    yield return null;
                    yield break;
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitUntil(() => flight.AwaitingLift,
                    System.TimeSpan.FromSeconds(4), () => Assert.Fail("Desktop R did not retry."));
                yield return new WaitForSecondsRealtime(.15f);
            }
            finally
            {
                if (keyboard != null) InputSystem.RemoveDevice(keyboard);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = routing;
            }
        }

        [UnityTest]
        public IEnumerator CoachingFollowsActualDesktopAndTouchInputs()
        {
            yield return PrepareBriefing();
            var views = Object.FindFirstObjectByType<FlightQuestPresentation>();
            var input = flight.GetComponent<FlightInput>();
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var routing = settings.editorInputBehaviorInPlayMode;
            float timeScale = Time.timeScale;
            const string layout = "AirBridgeFlightCoaching";
            Keyboard keys = null;
            InputDevice left = null, right = null;
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                keys = InputSystem.AddDevice<Keyboard>();
                InputSystem.RegisterLayout(@"{""name"":""AirBridgeFlightCoaching"",""extend"":""XRController"",""controls"":[
                    {""name"":""gripPressed"",""layout"":""Button""},{""name"":""primary2DAxis"",""layout"":""Vector2""}]}");
                left = InputSystem.AddDevice(layout);
                right = InputSystem.AddDevice(layout);
                InputSystem.SetDeviceUsage(left, CommonUsages.LeftHand);
                InputSystem.SetDeviceUsage(right, CommonUsages.RightHand);
                var panel = views.hud.transform.Find("Flight coaching");
                var current = panel.Find("Current pilot input").GetComponent<UnityEngine.UI.Text>();
                var payload = panel.Find("Payload effect");
                Time.timeScale = 3f;

                foreach (bool quest in new[] { false, true })
                {
                    views.ConfigureForPlatform(quest);
                    yield return null;
                    yield return null;
                    if (!quest)
                    {
                        var monitor = GameObject.Find("Departure controls").GetComponent<UnityEngine.UI.Text>();
                        Assert.That(monitor.text, Does.Contain("Hold Space to skip"));
                        Assert.That(scenario.BeginFlight(), Is.True);
                        yield return SkipAndLaunch(false);
                    }
                    Assert.That(flight.AwaitingLift,Is.True);
                    Assert.That(flight.State, Is.EqualTo(FlightState.Flying));
                    Assert.That(flight.Elapsed, Is.Zero);
                    yield return Expect("LIFT OFF", quest ? "RIGHT STICK" : "E");
                    Assert.That(payload.gameObject.activeInHierarchy, Is.True);
                    var caption = (RectTransform)views.hud.transform.Find("Dispatch caption");
                    var coaching = (RectTransform)panel;
                    float coachingBottom = views.hud.transform.InverseTransformPoint(coaching.TransformPoint(coaching.rect.min)).y;
                    float captionTop = views.hud.transform.InverseTransformPoint(caption.TransformPoint(caption.rect.max)).y;
                    Assert.That(coachingBottom, Is.GreaterThan(captionTop), "Keep the departure cue above the radio captions.");
                    if (quest) Touch(right, Vector2.up, false);
                    else InputSystem.QueueStateEvent(keys, new KeyboardState(Key.E));
                    yield return new WaitUntil(() => !panel.gameObject.activeSelf,
                        System.TimeSpan.FromSeconds(8), () => Assert.Fail("Lift cue should clear without a mandatory brake prompt."));
                    Assert.That(flight.HeightAboveGround, Is.GreaterThan(1.15f));
                    Assert.That(payload.gameObject.activeInHierarchy, Is.False);
                    if (quest) Touch(right, Vector2.zero, true);
                    else InputSystem.QueueStateEvent(keys, new KeyboardState(Key.Space));
                    yield return new WaitUntil(() => input.Braking && !panel.gameObject.activeSelf,
                        System.TimeSpan.FromSeconds(8), () => Assert.Fail("Brake input was not recognized."));
                    Assert.That(flight.controller.Command, Is.EqualTo(Vector3.zero));
                    if (quest) Touch(right, Vector2.zero, false);
                    else InputSystem.QueueStateEvent(keys, new KeyboardState());
                    Place(course.valleyCheckpoint - Vector3.forward * 6f);
                    yield return null;
                    Place(course.valleyCheckpoint + Vector3.forward * 3f);
                    yield return null;
                    Place(flight.destination.position + Vector3.up * 5f);
                    yield return Expect("SLOW DESCENT", quest ? "LEFT GRIP + RIGHT STICK" : "LEFT SHIFT + Q");
                    if (quest)
                    {
                        Touch(left, Vector2.zero, true);
                        Touch(right, Vector2.down, false);
                    }
                    else InputSystem.QueueStateEvent(keys, new KeyboardState(Key.LeftShift, Key.Q));
                    yield return new WaitUntil(() => input.Precision && flight.controller.Command.y < -.1f && !panel.gameObject.activeSelf,
                        System.TimeSpan.FromSeconds(8), () => Assert.Fail("The slow-descent cue did not clear on input."));
                    Assert.That(flight.controller.Command.y, Is.EqualTo(-.2f).Within(.02f));
                    // The PR #12 controller holds the commanded rate through contact.
                    float timeout = Time.time + 12;
                    while (!flight.DestinationContact && Time.time < timeout)
                    {
                        Assert.That(flight.controller.Command.y,Is.EqualTo(-.2f).Within(.002f));
                        yield return null;
                    }
                    Assert.That(flight.DestinationContact && flight.controller.Running, Is.True);
                    if (quest)
                    {
                        // A climb during the hold must still work before handover.
                        Touch(left, Vector2.zero, false);
                        Touch(right, Vector2.up, false);
                        yield return new WaitUntil(() => flight.controller.Running && flight.HeightAboveGround > .5f,
                            System.TimeSpan.FromSeconds(5), () => Assert.Fail("Could not abort the landing."));
                        Assert.That(flight.LandingProgress, Is.Zero);
                        Assert.That(flight.FirstTouchdownSpeed, Is.Null);

                        // A partly deflected stick after the deadzone should not be tapered
                        // again at the pad. Keep both controls held through confirmation.
                        Touch(left, Vector2.zero, true);
                        Touch(right, Vector2.down * .395f, false);
                        Place(flight.destination.position + Vector3.up * 1.14f);
                        flight.controller.ResetController();
                        flight.Body.linearVelocity = Vector3.right * .3f;
                        Vector3 start = flight.Body.position;
                        yield return new WaitUntil(() => input.Precision && flight.controller.Command.y < 0,
                            System.TimeSpan.FromSeconds(2), () => Assert.Fail("No partial-stick approach."));
                        Assert.That(flight.controller.Command.y, Is.EqualTo(-.052f).Within(.005f));
                        yield return new WaitUntil(() => flight.State == FlightState.ParkedForDelivery,
                            System.TimeSpan.FromSeconds(6), () => Assert.Fail("Release of precision was needed to land."));
                        Assert.That(MountainCourse.Plan(flight.Body.position-start).magnitude, Is.InRange(1f,1.5f),"Retain normal coasting on partial descent");
                        Assert.That(flight.FirstTouchdownSpeed, Is.InRange(.01f,.4f));
                    }
                    else
                    {
                        yield return new WaitUntil(() => flight.State == FlightState.ParkedForDelivery,
                            System.TimeSpan.FromSeconds(5), () => Assert.Fail("Lost ground contact while holding Shift+Q."));
                        Assert.That(flight.FirstTouchdownSpeed, Is.InRange(.45f,.85f));
                    }
                    Assert.That(flight.controller.Running,Is.False);
                    Assert.That(scenario.ResetFlight(), Is.True);
                    Touch(left, Vector2.zero, false);
                    Touch(right, Vector2.zero, false);
                    InputSystem.QueueStateEvent(keys, new KeyboardState());
                    yield return null;
                }

                IEnumerator Expect(string action, string control)
                {
                    yield return new WaitUntil(() => panel.gameObject.activeInHierarchy && current.text.Contains(action),
                        System.TimeSpan.FromSeconds(16), () => Assert.Fail($"Missing {action} cue: {current.text}"));
                    Assert.That(current.text, Does.StartWith(control));
                    AssertResultFits(panel, views.IsQuest ? views.questCamera : null);
                }
            }
            finally
            {
                if (keys != null) InputSystem.RemoveDevice(keys);
                if (left != null) InputSystem.RemoveDevice(left);
                if (right != null) InputSystem.RemoveDevice(right);
                InputSystem.RemoveLayout(layout);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = routing;
                Time.timeScale = timeScale;
                views.ConfigureForPlatform(false);
            }

            void Place(Vector3 position)
            {
                flight.Body.position = flight.transform.position = position;
                flight.Body.linearVelocity = Vector3.zero;
                flight.Body.angularVelocity = Vector3.zero;
                Physics.SyncTransforms();
            }

            static void Touch(InputDevice device, Vector2 stick, bool grip)
            {
                using (StateEvent.From(device, out var state))
                {
                    ((Vector2Control)device["primary2DAxis"]).WriteValueIntoEvent(stick, state);
                    ((ButtonControl)device["gripPressed"]).WriteValueIntoEvent(grip ? 1f : 0f, state);
                    InputSystem.QueueEvent(state);
                }
            }
        }

        [UnityTest]
        public IEnumerator QuestRightARetryClearsAnAcceptedTouchdown()
        {
            yield return Dispatch();
            var view = Object.FindFirstObjectByType<FlightQuestPresentation>();
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var routing = settings.editorInputBehaviorInPlayMode;
            const string layout = "AirBridgeResultRetry";
            float limit = flight.timeLimitSeconds;
            bool controllerEnabled = flight.controller.enabled;
            bool gravity = flight.Body.useGravity;
            InputDevice right = null;
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.RegisterLayout(@"{""name"":""AirBridgeResultRetry"",""extend"":""XRController"",
                    ""controls"":[{""name"":""primaryButton"",""layout"":""Button""}]}");
                right = InputSystem.AddDevice(layout);
                InputSystem.SetDeviceUsage(right, CommonUsages.RightHand);
                view.ConfigureForPlatform(true);

                // Feed a controlled slow approach through the actual contact and stability checks.
                flight.controller.enabled = false;
                flight.Body.useGravity = false;
                Place(course.valleyCheckpoint - 6f * Vector3.forward, Vector3.zero);
                yield return null;
                Place(course.valleyCheckpoint + 3f * Vector3.forward, Vector3.zero);
                yield return null;
                Assert.That(course.ValleyCleared, Is.True);
                Place(flight.destination.position + .65f * Vector3.up, .5f * Vector3.down);
                yield return new WaitUntil(() => flight.State == FlightState.ParkedForDelivery,
                    System.TimeSpan.FromSeconds(24), () => Assert.Fail($"The first touchdown was not accepted: {flight.Outcome}."));
                Assert.That(flight.FirstTouchdownSpeed, Is.InRange(.1f, flight.maximumLandingImpact));
                Assert.That(scenario.TryReleaseFirstKit(), Is.True);
                Assert.That(flight.Body.mass, Is.EqualTo(1.14f).Within(.01f));

                flight.timeLimitSeconds = flight.Elapsed + .15f;
                yield return new WaitUntil(() => flight.State == FlightState.Failed,
                    System.TimeSpan.FromSeconds(8), () => Assert.Fail("The deadline did not end the parked sortie."));
                flight.timeLimitSeconds = limit;
                yield return new WaitForSecondsRealtime(.2f);
                AssertFailureResult("Delivery time expired", "Follow the route early and watch the timer.", view.questCamera);
                Assert.That(GameObject.Find("Mission input").transform.Find("Key").GetComponent<UnityEngine.UI.Text>().text,
                    Is.EqualTo("A"));
                var primary = (ButtonControl)right["primaryButton"];
                PressA(true);
                yield return new WaitUntil(() => primary.isPressed, System.TimeSpan.FromSeconds(5),
                    () => Assert.Fail("The simulated right A press did not arrive."));
                PressA(false);
                yield return new WaitUntil(() => flight.AwaitingLift,
                    System.TimeSpan.FromSeconds(5), () => Assert.Fail("Right A did not retry the sortie."));
                yield return new WaitForSecondsRealtime(.2f);
                Assert.That(scenario.LoadedCount, Is.EqualTo(2));
                Assert.That(flight.Body.mass, Is.EqualTo(1.50f).Within(.01f));
                AssertResultReset();
            }
            finally
            {
                if (right != null) InputSystem.RemoveDevice(right);
                InputSystem.RemoveLayout(layout);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = routing;
                flight.timeLimitSeconds = limit;
                flight.controller.enabled = controllerEnabled;
                flight.Body.useGravity = gravity;
                view.ConfigureForPlatform(false);
            }

            void PressA(bool down)
            {
                using (StateEvent.From(right, out var state))
                {
                    ((ButtonControl)right["primaryButton"]).WriteValueIntoEvent(down ? 1f : 0f, state);
                    InputSystem.QueueEvent(state);
                }
            }

            void Place(Vector3 position, Vector3 velocity)
            {
                flight.Body.position = flight.transform.position = position;
                flight.Body.rotation = flight.transform.rotation = Quaternion.identity;
                flight.Body.linearVelocity = velocity;
                flight.Body.angularVelocity = Vector3.zero;
                Physics.SyncTransforms();
            }
        }

        private IEnumerator Relaunch(bool quest)
        {
            var settings=InputSystem.settings;
            var background=settings.backgroundBehavior;
            var routing=settings.editorInputBehaviorInPlayMode;
            const string layout="AirBridgeRelaunchStick";
            InputDevice device=null;
            var input=flight.GetComponent<FlightInput>();
            try
            {
                settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                if (quest)
                {
                    InputSystem.RegisterLayout(@"{""name"":""AirBridgeRelaunchStick"",""extend"":""XRController"",
                        ""controls"":[{""name"":""primary2DAxis"",""layout"":""Vector2""}]}");
                    device=InputSystem.AddDevice(layout);
                    InputSystem.SetDeviceUsage(device,CommonUsages.RightHand);
                    yield return null;
                    using (StateEvent.From(device,out var e))
                    {
                        ((Vector2Control)device["primary2DAxis"]).WriteValueIntoEvent(Vector2.up,e);
                        InputSystem.QueueEvent(e);
                    }
                }
                else
                {
                    device=InputSystem.AddDevice<Keyboard>();
                    InputSystem.EnableDevice(device);
                    InputSystem.QueueStateEvent(device,new KeyboardState());
                    yield return null;
                    InputSystem.QueueStateEvent(device,new KeyboardState(Key.E));
                }
                yield return new WaitUntil(()=>flight.controller.Running && flight.controller.Command.y>0f,
                    System.TimeSpan.FromSeconds(4),
                    ()=>Assert.Fail($"Relaunch missed {device.displayName} (input {input.enabled})."));
                Assert.That(flight.controller.Command.y,Is.Positive);
            }
            finally
            {
                input.enabled=false;
                if (device!=null) InputSystem.RemoveDevice(device);
                if (quest) InputSystem.RemoveLayout(layout);
                settings.backgroundBehavior=background;
                settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        private IEnumerator ReplayWithX()
        {
            var background=InputSystem.settings.backgroundBehavior;
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            const string layout="AirBridgeRestartHand";
            InputDevice hand=null;
            try
            {
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.RegisterLayout(@"{""name"":""AirBridgeRestartHand"",""extend"":""XRController"",""controls"":[{""name"":""primaryButton"",""layout"":""Button""}]}");
                hand=InputSystem.AddDevice(layout);
                InputSystem.SetDeviceUsage(hand,CommonUsages.LeftHand);
                var views=Object.FindFirstObjectByType<FlightQuestPresentation>();
                views.ConfigureForPlatform(true);
                var view=views.desktopCamera.GetComponent<FlightCamera>();
                if (view.IsThirdPerson) view.ToggleView();
                var head=views.questCamera.transform;
                var localPos=new Vector3(.43f,-.52f,.25f);
                var localRot=Quaternion.Euler(0,74,0);
                head.SetLocalPositionAndRotation(localPos,localRot);
                void Press(float value)
                {
                    using (StateEvent.From(hand,out var e))
                    {
                        ((ButtonControl)hand["primaryButton"]).WriteValueIntoEvent(value,e);
                        InputSystem.QueueEvent(e);
                    }
                }
                Press(1); yield return null; yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.ChooseExercise));
                var avatar=Object.FindFirstObjectByType<GroundRescuePlayer>();
                var offset=head.position-avatar.transform.position;
                Assert.That(offset.y,Is.EqualTo(1.64f).Within(.015f));
                Assert.That(MountainCourse.Plan(offset).magnitude,Is.LessThan(.015f));
                Assert.That(head.localPosition,Is.EqualTo(localPos));
                var phone=GameObject.Find("Dispatch phone").transform;
                var banner=course.transform.Find("119 drone operations center/Operations board lettering");
                Assert.That(Vector2.Angle(MountainCourse.Plan(head.forward),MountainCourse.Plan(banner.position-head.position)),Is.LessThan(2));
                Assert.That(view.IsThirdPerson,Is.False);
                Assert.That(course.collectedParcel.activeSelf || course.Guiding || course.Searching,Is.False);
                Assert.That(scenario.LoadedCount,Is.Zero);Assert.That(scenario.InHand,Is.Null);Assert.That(flight.RunNumber,Is.Zero);
                Assert.That(course.GustLoad+course.Crosswind+course.RainIntensity+flight.Elapsed,Is.EqualTo(0).Within(.001f));
                Assert.That(flight.State,Is.EqualTo(FlightState.Ready));Assert.That(flight.Body.linearVelocity.magnitude,Is.LessThan(.05f));
                Assert.That(scenario.ReportSubtitle,Is.Null);
                Press(0); yield return null; yield return null;
                Press(1); yield return null; yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.OperatorBriefing));
                Assert.That(course.Radio.Caption,Does.Contain("Emergency Drone Center"));
                Assert.That(phone.GetComponent<AudioSource>().isPlaying,Is.False);
            }
            finally
            {
                if(hand!=null) InputSystem.RemoveDevice(hand);
                InputSystem.RemoveLayout(layout);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        [UnityTest]
        public IEnumerator ShelfSeatAndVillageFitTheAuthoredScene()
        {
            scenario.BeginExercise();
            var room=course.transform.Find("119 drone operations center");
            var board=room.Find("Painted supply board/Painted front");
            Assert.That(board.GetComponent<Renderer>().sharedMaterial.mainTexture,Is.Not.Null);
            Assert.That(room.Find("119    MEDICAL SUPPLIES"),Is.Null);
            float top=room.TransformPoint(new Vector3(0,1.04f,0)).y;
            foreach (string name in new[]{"DeliveryAED","Sealed medicine kit","Thermal blanket"})
            {
                var item=GameObject.Find(name);
                Assert.That(item,Is.Not.Null,name);
                float bottom=float.PositiveInfinity;
                foreach (var mesh in item.GetComponentsInChildren<MeshRenderer>()) bottom=Mathf.Min(bottom,mesh.bounds.min.y);
                Assert.That(bottom,Is.EqualTo(top).Within(.004f),name);
            }
            Assert.That(Vector3.Dot(GameObject.Find("DeliveryAED").transform.forward,-room.forward),Is.GreaterThan(.99f));
            var farms=course.village.parent.Find("Outlying farms");
            Assert.That(farms.childCount,Is.GreaterThanOrEqualTo(14));
            var pasture=farms.Find("Village cattle pasture");
            var herd=pasture.GetComponentsInChildren<LODGroup>();
            Assert.That(herd.Length,Is.EqualTo(4));
            foreach (var cow in herd)
            {
                var levels=cow.GetLODs();
                Assert.That(levels.Length,Is.EqualTo(2));
                var near=levels[0].renderers[0]; var far=levels[1].renderers[0];
                Assert.That(near.bounds.size.y,Is.InRange(1.8f,2f));
                Assert.That(near.sharedMaterial.mainTexture.width,Is.GreaterThanOrEqualTo(1024));
                Assert.That(far.sharedMaterial,Is.SameAs(near.sharedMaterial));
                Assert.That(levels[1].screenRelativeTransitionHeight,Is.LessThanOrEqualTo(.004f));
                Assert.That(far.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0),
                    Is.LessThan(near.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/5));
                var at=cow.transform.position;
                Assert.That(near.bounds.min.y,Is.EqualTo(flight.heightfield.Sample(at.x,at.z)).Within(.10f));
            }
            var lane=course.transform.Find("Village road").GetComponent<MeshFilter>();
            var edges=lane.sharedMesh.vertices;
            foreach (var rail in pasture.GetComponentsInChildren<MeshRenderer>())
            {
                if (rail.name!="Fence timber") continue;
                // The road mesh has alternating edge vertices at 3 m intervals.
                foreach (var edge in edges)
                {
                    var p=lane.transform.TransformPoint(edge);
                    p.y=rail.bounds.center.y;
                    Assert.That(Vector3.Distance(rail.bounds.ClosestPoint(p),p),Is.GreaterThan(7f));
                }
            }
            Assert.That(course.transform.Find("Mixed montane woodland/Pass shoulder groves").GetComponentsInChildren<LODGroup>().Length,Is.GreaterThan(200));
            var views=Object.FindFirstObjectByType<FlightQuestPresentation>();views.ConfigureForPlatform(true);
            var head=views.questCamera.transform;
            var actor=Object.FindFirstObjectByType<GroundRescuePlayer>();
            var screen=scenario.PilotStation.Find("Console screen");
            foreach (var orientation in new[]{Quaternion.Euler(32,-89,11),Quaternion.Euler(-37,121,-13)})
            {
                head.SetLocalPositionAndRotation(new Vector3(.45f,.28f,-.3f),orientation);
                actor.FaceConsole(scenario.PilotStation);
                Assert.That(Vector2.Angle(MountainCourse.Plan(head.forward),MountainCourse.Plan(screen.position-head.position)),
                    Is.LessThan(2f),"The console sets the horizontal heading.");
                Assert.That(head.position.y,Is.EqualTo(screen.position.y).Within(.02f));
                AssertUprightHeadFrame(head,views.questOrigin.transform,orientation);
            }
            yield break;
        }

        private static void AssertUprightHeadFrame(Transform eye,Transform origin,Quaternion trackedRotation)
        {
            Assert.That(Vector3.Angle(origin.up,Vector3.up),Is.LessThan(.1f),"The tracking origin must keep world up.");
            Assert.That(eye.forward.y,Is.EqualTo((trackedRotation*Vector3.forward).y).Within(.003f),"Keep the tracked elevation angle.");
            Assert.That(eye.right.y,Is.EqualTo((trackedRotation*Vector3.right).y).Within(.003f),"Keep the tracked head roll.");
            Assert.That(Quaternion.Angle(eye.localRotation,trackedRotation),Is.LessThan(.1f));
        }

        [UnityTest]
        public IEnumerator ResidentCanCollectWhenTheKitLandsAtTheirFeet()
        {
            // This legal off-centre landing requires stepping away before turning back towards the kit.
            var resident = course.resident;
            flight.transform.rotation = Quaternion.Euler(0, 113, 0);
            Vector3 gripOffset = course.loadedParcel.transform.position - flight.transform.position;
            Vector3 at = resident.transform.position;
            at.y = GameObject.Find("Yard touchdown").transform.position.y + .40f;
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
        public IEnumerator HintReplaysAsTextAndDeadlineContinues()
        {
            yield return Dispatch();
            var radio = course.Radio;
            radio.ReplayOrder();
            Assert.That(radio.Caption, Does.Contain("blanket kit"));
            Assert.That(radio.Caption, Does.Contain("southeast of the red-roof equipment shed"));
            radio.Stop();
            float started = flight.Elapsed;
            radio.RequestHint();
            Assert.That(radio.Caption, Does.Contain("confirm"));
            radio.RequestHint();
            yield return new WaitUntil(() => radio.Caption != null && radio.Caption.Contains("Descend below the flock"),
                System.TimeSpan.FromSeconds(9), () => Assert.Fail("119 did not reply with the route clue."));
            Assert.That(flight.Elapsed, Is.GreaterThan(started + 1f));
            Assert.That(flight.controller.Running, Is.True);
            string clue = radio.Caption;
            yield return new WaitUntil(() => radio.Caption == null, System.TimeSpan.FromSeconds(10),
                () => Assert.Fail("The radio did not clear after the response."));
            radio.RequestHint();
            Assert.That(radio.Caption, Is.EqualTo(clue),"A repeated request recalls the received clue directly.");
            Assert.That(scenario.TryReleaseFirstKit(),Is.False,"Only a stable landing at the assigned yard enables release.");
            float limit = flight.timeLimitSeconds;
            flight.timeLimitSeconds = flight.Elapsed + .15f;
            yield return new WaitUntil(() => flight.State==FlightState.Failed, System.TimeSpan.FromSeconds(3),
                () => Assert.Fail("The mission deadline did not end the sortie."));
            flight.timeLimitSeconds = limit;
            Assert.That(flight.Outcome,Does.Contain("time expired"));
            yield return new WaitForSecondsRealtime(.15f);
            AssertFailureResult("Delivery time expired", "Follow the route early and watch the timer.");
            yield return DesktopReset();
            Assert.That(flight.TimeLeft, Is.EqualTo(240f));
            Assert.That(scenario.LoadedCount,Is.EqualTo(2));
            AssertResultReset();
            yield return DesktopReset(hold:true);
            Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.ChooseExercise));
            Assert.That(scenario.LoadedCount,Is.Zero);
            Assert.That(flight.RunNumber,Is.Zero);
            Assert.That(flight.Elapsed,Is.Zero);
            Assert.That(course.Searching || course.ValleyCleared,Is.False);
        }

        [UnityTest]
        public IEnumerator OverflightRequiresReturnThroughTheValley()
        {
            yield return Dispatch();
            Vector3 gate = course.valleyCheckpoint;
            Assert.That(gate.y-flight.heightfield.Sample(gate.x,gate.z),Is.EqualTo(10f).Within(.01f));
            foreach (float side in new[]{-13f,13f})
            foreach (float distance in new[]{-6f,0f,6f})
            {
                Vector3 edgePoint = gate + new Vector3(side,MountainCourse.ValleyHalfHeight,distance);
                Assert.That(Physics.CheckSphere(edgePoint,.6f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore),Is.False);
            }
            PlaceAircraft(gate+Vector3.up*55f-Vector3.forward*18f);
            yield return null;
            PlaceAircraft(gate+Vector3.up*55f+Vector3.forward*18f);
            yield return null;
            Assert.That(course.ValleyCleared,Is.False);
            Assert.That(course.ReturningToValley && course.Guiding,Is.True);
            Assert.That(flight.State,Is.EqualTo(FlightState.Flying));
            PlaceAircraft(flight.destination.position+Vector3.up*.3f);
            yield return new WaitForSeconds(1.65f);
            Assert.That(course.Searching || scenario.TryReleaseFirstKit(),Is.False);
            Assert.That(flight.LandingProgress,Is.Zero);
            // Return on the edge of the visible gate, within the control tolerance.
            Vector3 edge = gate + Vector3.right*(MountainCourse.ValleyHalfWidth+1f)
                + Vector3.up*(MountainCourse.ValleyHalfHeight+.5f);
            PlaceAircraft(edge-Vector3.forward*6f);
            yield return null;
            PlaceAircraft(edge+Vector3.forward*2f);
            yield return null;
            Assert.That(flight.State,Is.EqualTo(FlightState.Flying),"The safe height at the low gate stays outside the strike region.");
            Assert.That(course.ValleyCleared,Is.True);
            Assert.That(course.ReturningToValley,Is.False);
            Assert.That(course.wireBypassMarker.activeSelf,Is.True,"Show the bypass immediately after the valley.");
            var bypass = course.wireBypassMarker.transform;
            var left = bypass.GetChild(0).GetComponent<LineRenderer>();
            var right = bypass.GetChild(1).GetComponent<LineRenderer>();
            Assert.That(right.GetPosition(1).x-left.GetPosition(1).x,Is.EqualTo(30f));
            Assert.That(left.GetPosition(2).y-left.GetPosition(1).y,Is.EqualTo(14f));
            int bypassIndex = System.Array.IndexOf(course.corridor, bypass.position);
            Assert.That(bypassIndex,Is.InRange(1,course.corridor.Length-2));
            Vector3 direction = Vector3.ProjectOnPlane(course.corridor[bypassIndex+1]-course.corridor[bypassIndex-1],Vector3.up);
            Assert.That(Vector3.Angle(direction,bypass.forward),Is.LessThan(.5f));
            Assert.That(Vector3.Angle(Vector3.up,bypass.up),Is.LessThan(.5f));
            Assert.That(left.transform.TransformPoint(left.GetPosition(1)).x,Is.GreaterThan(course.WireBounds.max.x+10f));
            foreach (float x in new[]{-14f,0f,14f})
            foreach (float y in new[]{-6f,0f,6f})
            {
                Vector3 point = bypass.TransformPoint(new Vector3(x,y,0f));
                Assert.That(Physics.CheckSphere(point,.85f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Collide),
                    Is.False,$"Keep the rotated bypass opening clear at {point}.");
            }
            PlaceAircraft(flight.destination.position+Vector3.up*12f);
            yield return null;
            Assert.That(course.Searching,Is.True);
            Assert.That(scenario.ResetFlight(),Is.True);
            Assert.That(course.ValleyCleared,Is.False);
        }

        private void PlaceAircraft(Vector3 position)
        {
            flight.Body.position=position;
            flight.transform.position=position;
            flight.Body.linearVelocity=Vector3.zero;
            flight.controller.Command=Vector3.zero;
            Physics.SyncTransforms();
        }

        [UnityTest]
        public IEnumerator HazardFrameClipsAndRejectsGhostGeometry()
        {
            var presentation = Object.FindFirstObjectByType<FlightQuestPresentation>();
            var canvas = (RectTransform)presentation.hud.transform;
            var frame = canvas.Find("Flock warning frame").GetComponent<UnityEngine.UI.MaskableGraphic>();
            var track = frame.GetType().GetMethod("Track");
            var desktop = presentation.desktopCamera;
            Bounds Desktop(float x) => new Bounds(desktop.ViewportToWorldPoint(new Vector3(x,.5f,24f)),Vector3.one*2f);
            void Paint(Camera camera, bool quest, params Bounds[] parts)
            {
                track.Invoke(frame,new object[]{camera,parts,canvas,quest});
                Canvas.ForceUpdateCanvases();
            }

            Paint(desktop,false,Desktop(.5f));
            Assert.That(frame.canvasRenderer.GetMesh().vertexCount,Is.GreaterThan(0));
            Paint(desktop,false,Desktop(0f));
            Assert.That(frame.gameObject.activeSelf,Is.True,"A visible PC edge fragment remains.");
            var vertices = frame.canvasRenderer.GetMesh().vertices;
            Assert.That(vertices.Length,Is.GreaterThan(0));
            float leftEdge = frame.rectTransform.rect.xMin + frame.rectTransform.rect.width*.003f;
            float edgeBottom = float.PositiveInfinity, edgeTop = float.NegativeInfinity;
            foreach (Vector3 vertex in vertices)
            {
                Assert.That(vertex.x,Is.GreaterThanOrEqualTo(leftEdge-.01f));
                if (Mathf.Abs(vertex.x-leftEdge)<.01f)
                {
                    edgeBottom = Mathf.Min(vertex.y,edgeBottom);
                    edgeTop = Mathf.Max(vertex.y,edgeTop);
                }
            }
            Assert.That(edgeTop-edgeBottom,Is.GreaterThan(5f),"Only the original horizontal strokes should reach the open edge.");
            Paint(desktop,false,Desktop(-.5f),Desktop(1.5f));
            Assert.That(frame.gameObject.activeSelf,Is.False,"Empty space between offscreen birds must not create a frame.");

            presentation.ConfigureForPlatform(true);
            yield return null;
            var headset = presentation.questCamera;
            Vector3 fromHeadset = canvas.position-headset.transform.position;
            Vector3 centered = headset.transform.position+fromHeadset*12f;
            Paint(headset,true,new Bounds(centered,Vector3.one*2f));
            Assert.That(frame.gameObject.activeSelf,Is.True,"The Quest profile shows a substantial visible hazard.");
            Paint(headset,true,new Bounds(centered,Vector3.one*.15f));
            Assert.That(frame.gameObject.activeSelf,Is.False,"The Quest profile discards tiny fragments.");
            presentation.ConfigureForPlatform(false);
        }

        [UnityTest]
        public IEnumerator BirdStrikeCableAndHardLandingEachEndTheSortie()
        {
            yield return Dispatch();
            Transform frontBird=course.birds[0];
            foreach (var bird in course.birds)
                if (bird.position.z < frontBird.position.z) frontBird=bird;
            MoveTo(frontBird.position + Vector3.back * 24f,Vector3.zero);
            yield return new WaitForSeconds(.16f);
            Assert.That(course.FlockWarningActive,Is.True);
            Assert.That(flight.State,Is.EqualTo(FlightState.Flying),"The warning must precede a strike.");
            Vector3 nearFlock=frontBird.position + Vector3.back * 12f;
            foreach (var bird in course.birds)
                Assert.That(Vector3.Distance(bird.position,nearFlock),Is.GreaterThan(10f));
            MoveTo(nearFlock,Vector3.zero);
            yield return new WaitForSeconds(.18f);
            Assert.That(flight.State,Is.EqualTo(FlightState.Failed));
            Assert.That(flight.Outcome,Does.Contain("Bird strike"));
            AssertFailureResult("Bird strike", "Cross below the flock through the low gate.");
            Assert.That(flight.controller.Running,Is.False);
            float startY=flight.Body.position.y;
            yield return new WaitForSeconds(.55f);
            Assert.That(flight.Body.position.y,Is.LessThan(startY-.4f),"Motors must cut and the drone must fall.");
            yield return Retry();
            var cable=Object.FindFirstObjectByType<PowerLineHazard>().GetComponentsInChildren<BoxCollider>();
            Vector3 wireMid=System.Array.FindLast(cable,c=>c.isTrigger).bounds.center;
            MoveTo(wireMid,Vector3.zero);yield return new WaitForSeconds(.18f);
            Assert.That(flight.Outcome,Does.Contain("Power line"));
            AssertFailureResult("Power line encounter", "Use the bypass to the right of the towers.");
            yield return Retry();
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
            Assert.That(flight.Outcome,Does.Contain("Hard landing"));
            yield return new WaitForSecondsRealtime(.15f);
            AssertFailureResult("Touchdown speed exceeded the limit", "Brake and descend in precision mode.");
            yield return Retry();
            flight.GetComponent<FlightInput>().enabled=false;
            MoveTo(new Vector3(-52,71,-72),Vector3.zero);
            var entry=flight.Body.position;
            yield return new WaitForSeconds(2);
            Assert.That(course.GustLoad,Is.GreaterThan(.65f),"Ignored wind builds a real disturbance.");
            Assert.That(flight.Body.position.x,Is.GreaterThan(entry.x+.25f),"The force must displace the aircraft downwind.");
            flight.controller.Command=Quaternion.Inverse(Quaternion.Euler(0,flight.transform.eulerAngles.y,0))*Vector3.left*.72f;
            yield return new WaitForSeconds(.9f);
            Assert.That(course.GustLoad,Is.LessThan(.25f),"Upwind input must recover control.");
            flight.controller.Command=Vector3.zero;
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
            MoveTo(course.valleyCheckpoint-Vector3.forward*8f,Vector3.zero);
            yield return null;
            MoveTo(course.valleyCheckpoint+Vector3.forward*7f,Vector3.zero);
            yield return null;
            MoveTo(flight.destination.position+Vector3.up*15,Vector3.zero);
            yield return null;yield return null;
            Assert.That(course.Searching && !course.Guiding,Is.True);
            Assert.That(flight.State,Is.EqualTo(FlightState.Flying));
            MoveTo(flight.launch.position+Vector3.up*20,Vector3.zero);yield return null;
            Assert.That(course.Guiding,Is.False,"A search sortie cannot reveal the house by leaving the village.");

            IEnumerator Retry()
            {
                Assert.That(scenario.ResetFlight(),Is.True);Assert.That(course.Searching,Is.False);
                Assert.That(scenario.HasCargo,Is.True);
                yield return SkipAndLaunch();
            }
            void MoveTo(Vector3 p,Vector3 velocity)
            {
                flight.Body.position=p;flight.transform.position=p;flight.Body.linearVelocity=velocity;
                flight.controller.Command=Vector3.zero;Physics.SyncTransforms();
            }
        }

        [UnityTest]
        public IEnumerator QuestOpeningKeepsEyeHeightThroughTrackingStartupAndResume()
        {
            var background=InputSystem.settings.backgroundBehavior;
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            var head=InputSystem.AddDevice<UnityEngine.InputSystem.XR.XRHMD>();
            try
            {
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                var views=Object.FindFirstObjectByType<FlightQuestPresentation>();
                views.ConfigureForPlatform(true);
                var actor=Object.FindFirstObjectByType<GroundRescuePlayer>();
                var eye=views.questCamera.transform;
                var offset=eye.parent;
                var banner=course.transform.Find("119 drone operations center/Operations board lettering");
                scenario.StartScenario();

                SetHead(new Vector3(.3f,1.22f,-.17f),2);
                yield return null; yield return null;
                offset.localPosition=Vector3.up*1.6f;
                yield return null; yield return null;
                AssertEyeHeight(1.64f);

                SetHead(new Vector3(.3f,1.22f,-.17f),3);
                yield return null; yield return null;
                AssertEyeHeight(1.64f);
                Assert.That(Vector2.Angle(MountainCourse.Plan(eye.forward),MountainCourse.Plan(banner.position-eye.position)),Is.LessThan(2f));

                // XROrigin can apply a different parent offset after the first valid pose.
                offset.localPosition=Vector3.zero;
                yield return null; yield return null;
                AssertEyeHeight(1.64f);
                scenario.BeginExercise();
                SetHead(new Vector3(.3f,1.04f,-.17f),3);
                yield return null; yield return null;
                AssertEyeHeight(1.46f);

                SetHead(Vector3.zero,0);
                yield return null; yield return null;
                SetHead(new Vector3(-.1f,-.36f,.14f),3);
                yield return null; yield return null;
                AssertEyeHeight(1.64f);

                void AssertEyeHeight(float expected) =>
                    Assert.That(eye.position.y-actor.transform.position.y,Is.EqualTo(expected).Within(.025f));

                void SetHead(Vector3 position,int tracking)
                {
                    using (StateEvent.From(head,out var e))
                    {
                        head.isTracked.WriteValueIntoEvent(tracking != 0 ? 1f : 0f,e);
                        head.trackingState.WriteValueIntoEvent(tracking,e);
                        head.centerEyePosition.WriteValueIntoEvent(position,e);
                        head.centerEyeRotation.WriteValueIntoEvent(Quaternion.Euler(0,46f,0),e);
                        InputSystem.QueueEvent(e);
                    }
                }
            }
            finally
            {
                InputSystem.RemoveDevice(head);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        [UnityTest]
        public IEnumerator TrackedButtonsUseCompactCuesAndResetTheSortie()
        {
            var background=InputSystem.settings.backgroundBehavior;
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            const string layout="AirBridgePilotLeft";
            InputDevice left=null, right=null;
            Mouse desktopMouse=null;
            Keyboard desktopKeys=null;
            try
            {
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.RegisterLayout(@"{""name"":""AirBridgePilotLeft"",""extend"":""XRController"",""controls"":[
                    {""name"":""grip"",""layout"":""Axis""},
                    {""name"":""primaryButton"",""layout"":""Button""},{""name"":""secondaryButton"",""layout"":""Button""},
                    {""name"":""primaryTouched"",""layout"":""Button""},{""name"":""primary2DAxis"",""layout"":""Vector2""},
                    {""name"":""gripPressed"",""layout"":""Button""}]}");
                left=InputSystem.AddDevice(layout);
                InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
                right=InputSystem.AddDevice(layout);
                InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
                var views=Object.FindFirstObjectByType<FlightQuestPresentation>();
                views.ConfigureForPlatform(true);
                PreflightTests.CycleOverlay(scenario, true); // Explicitly exercise Auto, including tracking loss.
                var hand=Object.FindFirstObjectByType<TrackedRescueControllers>().leftModel;
                var inputKey=views.hud.transform.Find("Mission input/Key").GetComponent<UnityEngine.UI.Text>();
                var radioDeck=views.hud.transform.Find("Pilot radio").gameObject;
                bool Shows(string glyph)=>inputKey.gameObject.activeInHierarchy && inputKey.text==glyph;
                Assert.That(((RectTransform)inputKey.transform.parent).anchorMin.y,Is.EqualTo(1f));
                Assert.That(views.hud.transform.Find("Dispatch caption").GetComponent<PilotPanel>(),Is.Null);
                Assert.That(views.hud.transform.Find("Left Touch guide"),Is.Null);
                Assert.That(views.hud.transform.Find("Right Touch guide"),Is.Null);
                void Set(string button,float value,Vector3? position=null)
                {
                    using(StateEvent.From(left,out var e))
                    {
                        ((AxisControl)left[button]).WriteValueIntoEvent(value,e);
                        ((ButtonControl)left["isTracked"]).WriteValueIntoEvent(1f,e);
                        ((IntegerControl)left["trackingState"]).WriteValueIntoEvent(3,e);
                        ((QuaternionControl)left["deviceRotation"]).WriteValueIntoEvent(Quaternion.identity,e);
                        ((Vector3Control)left["devicePosition"]).WriteValueIntoEvent(position ?? new Vector3(-.25f,-.38f,.35f),e);
                        InputSystem.QueueEvent(e);
                    }
                }
                Set("primaryButton",0);
                SetStick(right,Vector2.zero);
                yield return PrepareBriefing();
                Assert.That(hand.Find("Left button tooltip"),Is.Null);
                var link=Object.FindFirstObjectByType<PilotStationLink>();
                Set("primaryTouched",1); yield return null; yield return null;
                var rig=Object.FindFirstObjectByType<TrackedRescueControllers>();
                Assert.That(rig.Contact(true),Is.EqualTo(TouchPart.Primary));
                var diagram=views.hud.transform.Find("Input overlay").gameObject;
                Assert.That(diagram.activeSelf,Is.False,"Auto leaves the pilot station to the tracked hands.");
                var squeeze=hand.Find("squeeze pivot/squeeze").GetComponent<MeshRenderer>();
                var tint=new MaterialPropertyBlock();
                Set("grip",.2f); yield return null; yield return null;
                squeeze.GetPropertyBlock(tint);
                var lightGrip=tint.GetColor("_BaseColor");
                Assert.That(lightGrip.b,Is.GreaterThan(lightGrip.g));
                Assert.That(lightGrip.g,Is.GreaterThan(lightGrip.r));
                Assert.That(lightGrip.g,Is.GreaterThan(0));
                Assert.That(rig.Contact(true),Is.EqualTo(TouchPart.Primary),"A light squeeze is not a grip press.");
                Set("grip",0); yield return null;
                Set("gripPressed",1); yield return null; yield return null;
                squeeze.GetPropertyBlock(tint);
                var firmGrip=tint.GetColor("_BaseColor");
                Assert.That(firmGrip.b,Is.GreaterThan(lightGrip.b));
                Assert.That(firmGrip.g/firmGrip.b,Is.EqualTo(lightGrip.g/lightGrip.b).Within(.001f));
                Assert.That(firmGrip.r/firmGrip.b,Is.EqualTo(lightGrip.r/lightGrip.b).Within(.001f));
                Assert.That(rig.Contact(true),Is.EqualTo(TouchPart.Grip));
                Set("gripPressed",0); yield return null; yield return null;
                Assert.That(squeeze.HasPropertyBlock(),Is.False);
                Assert.That(hand.Find("Thumb contact").gameObject.activeInHierarchy,Is.True);
                Assert.That(link.Linking,Is.False,"Resting a thumb must not confirm the mission.");
                var ring=hand.Find("Next action ring").GetComponent<LineRenderer>();
                var rightRing=rig.rightModel.Find("Next action ring").GetComponent<LineRenderer>();
                Assert.That(ring.enabled || Shows("X"),Is.True,
                    "Cockpit arming shows X without attached text.");
                Set("primaryTouched",0); yield return null;
                var eye=views.questCamera.transform;
                var view=views.desktopCamera.GetComponent<FlightCamera>();
                var headOffset=new Vector3(.19f,-.14f,.12f);
                var turnedHead=Quaternion.Euler(24,72,-7);
                eye.SetLocalPositionAndRotation(headOffset,turnedHead);
                Set("primaryButton",1);
                yield return new WaitUntil(()=>scenario.Phase==RescuePhase.Flying,System.TimeSpan.FromSeconds(4),
                    ()=>Assert.Fail("Touch X did not start the fullscreen Tutorial"));
                Set("primaryButton",0);
                yield return new WaitUntil(()=>flight.Training.CanSkip && !link.Linking,System.TimeSpan.FromSeconds(5),
                    ()=>Assert.Fail("Quest tutorial skip unavailable"));
                SetRightButton("gripPressed",1f);
                yield return new WaitUntil(()=>flight.AwaitingLift && !link.Linking,System.TimeSpan.FromSeconds(8),
                    ()=>Assert.Fail("Right grip did not skip the tutorial"));
                SetRightButton("gripPressed",0f);
                // Allow the 90 ms brake lever animation to return before sampling the neutral mesh.
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(flight.GetComponent<FlightInput>().Braking,Is.False);
                CheckFlightView();
                SetStick(right,Vector2.up);
                yield return null;
                SetStick(right,Vector2.zero);
                yield return null;
                Assert.That(flight.AwaitingLift,Is.False);
                eye.localRotation=turnedHead*Quaternion.Euler(0,27,0);
                yield return null; yield return null;
                Assert.That(Vector2.Angle(MountainCourse.Plan(eye.forward),MountainCourse.Plan(view.TakeoffView(true).forward)),Is.GreaterThan(20f),
                    "Turning the head after the handoff must move the view.");
                Quaternion beforeCameraSwitch=eye.rotation;
                view.ToggleView();
                Assert.That(Quaternion.Angle(eye.rotation,beforeCameraSwitch),Is.LessThan(.1f));
                view.ToggleView();
                yield return new WaitUntil(()=>!link.Linking,System.TimeSpan.FromSeconds(2),
                    ()=>Assert.Fail("The cockpit handoff did not finish."));
                Assert.That(link.FeedActive,Is.False);
                Assert.That(ring.enabled,Is.False,"The next-button cue must clear once flight starts.");
                AssertFlightControls(touchVisible:false,radioVisible:true);
                Set("secondaryButton",1);
                yield return null; yield return null;
                Assert.That(views.hud.transform.Find("Context controls"),Is.Null);
                Assert.That(views.hud.transform.Find("Pilot radio/Radio buttons"),Is.Null);
                Assert.That(inputKey.gameObject.activeSelf,Is.False,"Y must not bring back a controls panel.");
                Set("secondaryButton",0);
                yield return null; yield return null;
                using(StateEvent.From(left,out var e))
                {
                    ((Vector2Control)left["primary2DAxis"]).WriteValueIntoEvent(new Vector2(.85f,.14f),e);
                    InputSystem.QueueEvent(e);
                }
                yield return null; yield return null;
                var radio=Object.FindFirstObjectByType<PilotTransmitter>();
                Assert.That(radio.Translation.x,Is.GreaterThan(.65f));
                Canvas.ForceUpdateCanvases();
                Assert.That(radio.GetComponent<CanvasRenderer>().GetMesh().vertexCount,Is.GreaterThan(180),
                    "The radio must draw the two gimbals in the actual flight HUD.");
                var face=radio.transform.parent.GetComponent<PilotRadioFace>();
                Assert.That(face.texture.width,Is.GreaterThanOrEqualTo(1024));
                var renderer=face.GetComponent<CanvasRenderer>();
                var neutral=renderer.GetMesh().vertices;
                Assert.That(neutral.Length,Is.GreaterThan(4));
                Vector3[] ReadFace()
                {
                    Canvas.ForceUpdateCanvases();
                    return renderer.GetMesh().vertices;
                }
                void SetGrip(InputDevice controller, float pressed)
                {
                    using (StateEvent.From(controller,out var e))
                    {
                        ((ButtonControl)controller["gripPressed"]).WriteValueIntoEvent(pressed,e);
                        InputSystem.QueueEvent(e);
                    }
                }
                void CheckGripMotion(bool precision, bool braking)
                {
                    var vertices=ReadFace();
                    bool leftMoved=false, rightMoved=false;
                    for (int i=0;i<neutral.Length;i++)
                    {
                        if (Mathf.Abs(neutral[i].x-face.rectTransform.rect.center.x) < face.rectTransform.rect.width*.3f)
                            Assert.That(vertices[i],Is.EqualTo(neutral[i]),"The body and gimbal area must stay fixed.");
                        if (vertices[i].y >= neutral[i].y-1f) continue;
                        if (neutral[i].x < face.rectTransform.rect.center.x) leftMoved=true;
                        else rightMoved=true;
                    }
                    Assert.That(leftMoved,Is.EqualTo(precision),"Left lever follows the precision grip.");
                    Assert.That(rightMoved,Is.EqualTo(braking),"Right lever follows the brake grip.");
                }
                SetGrip(left,1);
                yield return new WaitForSecondsRealtime(.2f);
                CheckGripMotion(true,false);
                SetGrip(right,1);
                yield return new WaitForSecondsRealtime(.2f);
                CheckGripMotion(true,true);
                SetGrip(left,0);
                yield return new WaitForSecondsRealtime(.2f);
                CheckGripMotion(false,true);
                SetGrip(right,0);
                yield return new WaitForSecondsRealtime(.2f);
                CollectionAssert.AreEqual(neutral,ReadFace(),"Released levers return to their original positions.");
                AssertFlightControls(touchVisible:false,radioVisible:true);

                SetStick(left,Vector2.zero);
                yield return null;
                PlaceAircraft(course.valleyCheckpoint-Vector3.forward*6f);
                yield return null;
                PlaceAircraft(course.valleyCheckpoint+Vector3.forward*3f);
                yield return null;
                Assert.That(course.ValleyCleared,Is.True);
                PlaceAircraft(flight.destination.position+Vector3.up*.75f);
                SetStick(right,new Vector2(0,-.32f));
                yield return new WaitUntil(()=>flight.State==FlightState.ParkedForDelivery,System.TimeSpan.FromSeconds(6),
                    ()=>Assert.Fail($"The aircraft did not park: {flight.Outcome}, search {course.Searching}, " +
                        $"contact {flight.DestinationContact}, position {flight.Body.position}, speed {flight.Speed:F2}."));
                SetStick(right,Vector2.zero);
                yield return null;
                AssertFlightControls(touchVisible:true,radioVisible:false);
                Assert.That(ring.enabled || Shows("X"),Is.True);
                Assert.That(rightRing.enabled,Is.False,"Only the left X is prompted for unload.");
                var landing = course.transform.Find("Accepted landing area").GetComponent<MeshRenderer>();
                Assert.That(landing.enabled,Is.False,"Accepted ground no longer has an approach wash.");
                var touchdownView = view.IsThirdPerson;
                Set("primaryButton",1); yield return null; yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.WitnessFirstCollection));
                AssertUprightHeadFrame(eye,views.questOrigin.transform,turnedHead*Quaternion.Euler(0,27,0));
                Set("primaryButton",0);
                eye.SetLocalPositionAndRotation(headOffset,turnedHead);
                yield return new WaitUntil(()=>course.DeliveredCount==1,System.TimeSpan.FromSeconds(15),
                    ()=>Assert.Fail("The resident did not complete the first receipt."));
                yield return null;
                CheckFlightView();
                Assert.That(rig.rightModel.Find("Right button tooltip"),Is.Null);
                AssertFlightControls(touchVisible:true,radioVisible:false);
                Assert.That(rightRing.enabled || Shows("↑"),Is.True);
                Assert.That(ring.enabled,Is.False,"Only the right stick is prompted for relaunch.");
                Assert.That(landing.enabled,Is.False);
                Assert.That(view.IsThirdPerson,Is.EqualTo(touchdownView));
                foreach (var name in new[] { "Aircraft heading", "Aircraft attitude" })
                    Assert.That(views.hud.transform.Find(name).gameObject.activeInHierarchy,Is.True,name);
                Assert.That(flight.controller.Running,Is.False);
                SetStick(right,Vector2.up);
                yield return null; yield return null;
                Assert.That(flight.controller.Running,Is.True);
                AssertFlightControls(touchVisible:false,radioVisible:true);
                Assert.That(rightRing.enabled || Shows("↑"),Is.False);
                SetStick(right,Vector2.zero);
                bool wasChaseView=view.IsThirdPerson;
                SetRightButton("secondaryButton",1f);
                yield return null; yield return null;
                Assert.That(view.IsThirdPerson,Is.EqualTo(!wasChaseView),"B changes view while the Touch models are hidden.");
                AssertFlightControls(touchVisible:false,radioVisible:true);
                SetRightButton("secondaryButton",0f);

                var headingHud=views.hud.transform.Find("Aircraft heading");
                var attitudeHud=views.hud.transform.Find("Aircraft attitude");
                var bearing=headingHud.Find("Current bearing").GetComponent<UnityEngine.UI.Text>();
                var pitch=headingHud.Find("Pitch degrees").GetComponent<UnityEngine.UI.Text>();
                var roll=headingHud.Find("Roll degrees").GetComponent<UnityEngine.UI.Text>();
                Assert.That(headingHud.gameObject.activeInHierarchy && attitudeHud.gameObject.activeInHierarchy,Is.True);
                Assert.That(headingHud.GetComponent<PilotPanel>(),Is.Null);
                Assert.That(attitudeHud.GetComponent<PilotPanel>(),Is.Null);
                var clock=(RectTransform)views.hud.transform.Find("Flight clock");
                Assert.That(clock.anchorMin,Is.EqualTo(Vector2.one*.5f));
                var compassRect=(RectTransform)headingHud;
                Assert.That(clock.anchoredPosition.x,Is.GreaterThan(compassRect.rect.width/2));
                Vector3 hdg=eye.InverseTransformPoint(bearing.rectTransform.TransformPoint(bearing.rectTransform.rect.center));
                Assert.That(Mathf.Atan2(hdg.y,hdg.z)*Mathf.Rad2Deg,Is.InRange(9f,11f));
                Assert.That(bearing.fontSize,Is.GreaterThanOrEqualTo(19));
                Assert.That(clock.Find("Time left").GetComponent<UnityEngine.UI.Text>().color.a,Is.InRange(.5f,.9f));
                Quaternion beforeBank=flight.Body.rotation;
                var previousInterpolation=flight.Body.interpolation;
                flight.Body.interpolation=RigidbodyInterpolation.None;
                flight.Body.isKinematic=true;
                SetAircraftAttitude(359f);
                yield return null; yield return null;
                Assert.That(bearing.text,Is.EqualTo("HDG 359°"));
                Quaternion previousLook=eye.localRotation;
                if (view.IsThirdPerson) view.ToggleView();
                var dial=(RectTransform)attitudeHud.Find("Artificial horizon");
                var ladderRenderer=dial.GetComponent<CanvasRenderer>();
                var green=new Color32(179,246,151,255);
                var white=new Color32(242,247,243,255);

                eye.rotation=Quaternion.Euler(0,359f,0);
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                var aligned=ladderRenderer.GetMesh();
                Assert.That(aligned.bounds.size.y,Is.GreaterThan(390f),"Several rungs span the larger HUD.");
                Assert.That(InkBounds(green).size.x,Is.GreaterThan(440f));
                Assert.That(InkBounds(green).center.y,Is.Zero.Within(.1f),"Aircraft bank alone does not tilt the world horizon.");
                Assert.That(InkBounds(green).size.y,Is.LessThan(4f));
                Assert.That(InkBounds(white).center.y,Is.GreaterThan(100f),"The projected nose reflects aircraft pitch.");
                Assert.That(pitch.gameObject.activeSelf && roll.gameObject.activeSelf,Is.True);
                // Read these labels only with the nose in view. B now enters first person by default.
                Assert.That(pitch.text,Is.EqualTo("P +11°"));
                Assert.That(roll.text,Is.EqualTo("R +16°"));

                eye.rotation=Quaternion.Euler(0,9f,0);
                yield return null; yield return null;
                Assert.That(InkBounds(white).center.x,Is.LessThan(-100f),"Looking right moves the nose left.");
                Assert.That(InkBounds(green).center.x,Is.LessThan(-25f),"The level marks move with the nose heading.");
                eye.rotation=Quaternion.Euler(0,260f,0);
                yield return null; yield return null;
                Assert.That(InkBounds(white).center.x,Is.GreaterThan(195f),"An offscreen nose to the right uses an edge arrow.");
                Assert.That(System.Array.Exists(ladderRenderer.GetMesh().colors32,
                    ink=>ink.r==green.r && ink.g==green.g && ink.b==green.b),Is.False,
                    "A side view shows no part of the forward ladder.");
                Assert.That(pitch.gameObject.activeSelf || roll.gameObject.activeSelf,Is.False);
                Assert.That(bearing.gameObject.activeInHierarchy && clock.gameObject.activeInHierarchy,Is.True);
                eye.rotation=Quaternion.Euler(0,99f,0);
                yield return null; yield return null;
                Assert.That(InkBounds(white).center.x,Is.LessThan(-195f),"The arrow also turns the correct way on the other side.");
                Assert.That(InkBounds(green).size,Is.EqualTo(Vector3.zero));

                eye.rotation=Quaternion.Euler(14f,359f,0);
                yield return null; yield return null;
                Assert.That(InkBounds(green).center.y,Is.GreaterThan(190f),"Looking down raises the horizon.");
                eye.rotation=Quaternion.Euler(-14f,359f,0);
                yield return null; yield return null;
                Assert.That(InkBounds(green).center.y,Is.LessThan(-190f),"Looking up lowers the horizon.");

                eye.rotation=Quaternion.Euler(8f,7f,17f);
                yield return null; yield return null;
                Canvas.ForceUpdateCanvases();
                var rolled=ladderRenderer.GetMesh();
                var vertices=rolled.vertices;
                var colors=rolled.colors32;
                Assert.That(InkBounds(green).size.y,Is.GreaterThan(110f),"Head roll tilts the horizon.");
                for (int i=0; i<vertices.Length; i++)
                    if (colors[i].Equals(green))
                        Assert.That(Mathf.Abs((dial.TransformPoint(vertices[i])-eye.position).normalized.y),Is.LessThan(.003f),
                            "The zero line follows world-level rays through simultaneous yaw, pitch and roll.");
                Assert.That(bearing.text,Is.EqualTo("HDG 359°"),"The heading tape follows the airframe through a head turn.");
                Assert.That(pitch.text,Is.EqualTo("P +11°"));
                Assert.That(roll.text,Is.EqualTo("R +16°"));
                eye.rotation=Quaternion.Euler(70f,359f,0);
                yield return null; yield return null;
                Assert.That(InkBounds(green).size,Is.EqualTo(Vector3.zero),"Hide a horizon outside the display.");
                view.ToggleView();
                yield return null; yield return null;
                Assert.That(InkBounds(green).size,Is.EqualTo(Vector3.zero),"Changing view cannot bring an offscreen horizon back.");
                Assert.That(pitch.gameObject.activeSelf && roll.gameObject.activeSelf,Is.True);
                eye.rotation=Quaternion.Euler(9f,359f,0);
                yield return null; yield return null;
                Assert.That(InkBounds(green).center.y,Is.GreaterThan(100f));
                Assert.That(InkBounds(green).size.y,Is.LessThan(4f),"The chase horizon stays level despite aircraft bank.");
                eye.rotation=Quaternion.Euler(-9f,359f,17f);
                yield return null; yield return null;
                Assert.That(InkBounds(green).center.y,Is.LessThan(-100f));
                Assert.That(InkBounds(green).size.y,Is.GreaterThan(110f));
                Assert.That(pitch.text,Is.EqualTo("P +11°"));
                Assert.That(roll.text,Is.EqualTo("R +16°"));
                eye.rotation=Quaternion.Euler(70f,359f,0);
                view.ToggleView();
                SetAircraftAttitude(1f);
                yield return null; yield return null;
                Assert.That(bearing.text,Is.EqualTo("HDG 001°"));
                views.ConfigureForPlatform(false);
                flight.Body.rotation=flight.transform.rotation=Quaternion.Euler(0,1f,0);
                Physics.SyncTransforms();
                yield return null; yield return null;
                Assert.That(InkBounds(white).size.x,Is.GreaterThan(30f),"PC shows the shared nose symbol in straight flight.");
                Assert.That(InkBounds(white).center.x,Is.Zero.Within(.1f));
                Assert.That(views.hud.transform.Find("Desktop reticle").gameObject.activeSelf,Is.False);
                desktopMouse=InputSystem.AddDevice<Mouse>();
                desktopKeys=InputSystem.AddDevice<Keyboard>();
                Quaternion aircraftBeforeLook=flight.transform.rotation;
                InputSystem.QueueStateEvent(desktopMouse,new MouseState{delta=new Vector2(62f,0f)}.WithButton(MouseButton.Right));
                yield return null; yield return null;
                Assert.That(InkBounds(white).center.x,Is.LessThan(-55f),"Right mouse look moves the nose left without turning the aircraft.");
                Assert.That(Quaternion.Angle(flight.transform.rotation,aircraftBeforeLook),Is.LessThan(.05f));
                InputSystem.QueueStateEvent(desktopKeys,new KeyboardState(Key.X));
                yield return new WaitForSeconds(.24f);
                Assert.That(views.desktopCamera.transform.right.y,Is.GreaterThan(.1f),"X rolls the PC camera around the view axis.");
                Assert.That(Quaternion.Angle(flight.transform.rotation,aircraftBeforeLook),Is.LessThan(.05f));
                InputSystem.QueueStateEvent(desktopKeys,new KeyboardState());
                InputSystem.QueueStateEvent(desktopMouse,new MouseState{delta=new Vector2(500f,0f)}.WithButton(MouseButton.Right));
                yield return null; yield return null;
                Assert.That(InkBounds(green).size,Is.EqualTo(Vector3.zero),"PC free look also clears the ladder in the side view.");
                Assert.That(InkBounds(white).center.x,Is.LessThan(-160f),"PC uses the same arrow back to the nose.");
                Assert.That(pitch.gameObject.activeSelf || roll.gameObject.activeSelf,Is.False);
                InputSystem.QueueStateEvent(desktopMouse,new MouseState());
                InputSystem.QueueStateEvent(desktopKeys,new KeyboardState(Key.V));
                yield return null; yield return null;
                Assert.That(InkBounds(white).center.x,Is.Zero.Within(.1f));
                Assert.That(Quaternion.Angle(views.desktopCamera.transform.rotation,aircraftBeforeLook),Is.LessThan(.05f));
                InputSystem.QueueStateEvent(desktopKeys,new KeyboardState());
                view.AdjustPitch(14f);
                yield return null; yield return null;
                Assert.That(InkBounds(green).center.y,Is.GreaterThan(90f),"Desktop gimbal pitch also moves the level line.");
                var desktopMesh=ladderRenderer.GetMesh();
                var desktopPoints=desktopMesh.vertices;
                var desktopTints=desktopMesh.colors32;
                var hudRect=(RectTransform)views.hud.transform;
                for (int i=0; i<desktopPoints.Length; i++)
                {
                    if (!desktopTints[i].Equals(green)) continue;
                    Vector2 point=hudRect.InverseTransformPoint(dial.TransformPoint(desktopPoints[i]));
                    Vector2 viewport=(point-hudRect.rect.min)/hudRect.rect.size;
                    Assert.That(Mathf.Abs(views.desktopCamera.ViewportPointToRay(viewport).direction.y),Is.LessThan(.004f));
                }
                view.AdjustPitch(-14f);
                view.ToggleView();
                yield return null; yield return null;
                float horizonHeight=Mathf.Tan(view.Pitch*Mathf.Deg2Rad)*views.desktopCamera.projectionMatrix.m11*hudRect.rect.height*.5f;
                Assert.That(InkBounds(green).center.y,Is.EqualTo(horizonHeight).Within(1f),"Chase view projects zero elevation through the orbit camera.");
                Assert.That(InkBounds(white).center.y,Is.EqualTo(horizonHeight).Within(4f),"A level nose remains on the zero row in chase view.");
                float orbitPitch=view.Pitch;
                view.AdjustPitch(65f);
                yield return null; yield return null;
                Assert.That(InkBounds(green).size,Is.EqualTo(Vector3.zero),"Looking down at the aircraft clears the zero line.");
                Assert.That(InkBounds(white).max.y,Is.InRange(125f,160f),"The return arrow clears the advisory.");
                Assert.That(pitch.text,Is.EqualTo("P 0°"));
                Assert.That(roll.text,Is.EqualTo("R 0°"));
                view.AdjustPitch(orbitPitch-view.Pitch);
                view.ToggleView();
                views.ConfigureForPlatform(true);
                eye.localRotation=previousLook;

                Bounds InkBounds(Color32 ink)
                {
                    Canvas.ForceUpdateCanvases();
                    var mesh=ladderRenderer.GetMesh();
                    var points=mesh.vertices;
                    var tints=mesh.colors32;
                    var bounds=new Bounds();
                    bool found=false;
                    for (int i=0; i<points.Length; i++)
                    {
                        if (!tints[i].Equals(ink)) continue;
                        var point=points[i]-(Vector3)dial.rect.center;
                        if (found) bounds.Encapsulate(point);
                        else { bounds=new Bounds(point,Vector3.zero); found=true; }
                    }
                    return bounds;
                }

                var track=(RectTransform)headingHud.Find("Ground track marker");
                var offTape=headingHud.Find("Off-tape ground track").GetComponent<UnityEngine.UI.Text>();
                Vector3 beforeTrack=flight.Body.position;
                bool gravity=flight.Body.useGravity;
                flight.Body.position=flight.transform.position=beforeTrack+Vector3.up*8f;
                flight.controller.enabled=false;
                flight.Body.useGravity=false;
                flight.Body.isKinematic=false;
                SetAircraftAttitude(359f);
                flight.Body.linearVelocity=Quaternion.Euler(0,2f,0)*Vector3.forward*4f;
                yield return new WaitForSeconds(.3f);
                Assert.That(track.gameObject.activeSelf || offTape.gameObject.activeSelf,Is.False,"Hide the nearly aligned track across north.");
                flight.Body.linearVelocity=Quaternion.Euler(0,24f,0)*Vector3.forward*4f;
                yield return new WaitForSeconds(.45f);
                Assert.That(track.gameObject.activeSelf && !offTape.gameObject.activeSelf,Is.True);
                Assert.That(track.anchoredPosition.x+track.rect.width/2-((RectTransform)headingHud).rect.width/2,
                    Is.EqualTo(25f*4.1f).Within(2f),"Place the diamond on the real bearing, even when it wraps past north.");
                flight.Body.linearVelocity=Vector3.right*4f;
                yield return new WaitForSeconds(.65f);
                Assert.That(!track.gameObject.activeSelf && offTape.gameObject.activeSelf,Is.True);
                Assert.That(offTape.text,Is.EqualTo("TRK 090° →"));
                flight.Body.linearVelocity=Vector3.zero;
                yield return null; yield return null;
                Assert.That(track.gameObject.activeSelf || offTape.gameObject.activeSelf,Is.False);
                flight.controller.enabled=true;
                flight.Body.useGravity=gravity;
                flight.Body.position=flight.transform.position=beforeTrack;
                flight.Body.rotation=flight.transform.rotation=beforeBank;
                flight.Body.interpolation=previousInterpolation;

                if (view.IsThirdPerson) view.ToggleView();
                Vector3 crash=flight.Body.position;
                crash.y=flight.heightfield.Sample(crash.x,crash.z)+.10f;
                flight.Body.isKinematic=true;
                flight.Body.position=flight.transform.position=crash;
                Physics.SyncTransforms();
                Quaternion headAtCrash=eye.localRotation;
                flight.Fail("Input test interruption");
                yield return null; yield return null;
                Assert.That(headingHud.gameObject.activeSelf || attitudeHud.gameObject.activeSelf,Is.False);
                Vector3 rawView=view.TakeoffView(true).position;
                Assert.That(rawView.y-flight.heightfield.Sample(rawView.x,rawView.z),Is.LessThan(.65f));
                Assert.That(eye.position.y-flight.heightfield.Sample(eye.position.x,eye.position.z),Is.GreaterThan(1.3f),
                    "The failure view stays above the ground when the crashed body lies on it.");
                Assert.That(Quaternion.Angle(headAtCrash,eye.localRotation),Is.LessThan(.1f));
                Set("primaryButton",0,eye.parent.InverseTransformPoint(eye.TransformPoint(new Vector3(-.18f,-.18f,.48f))));
                SetRightGrip(3,eye.parent.InverseTransformPoint(eye.TransformPoint(new Vector3(.1f,-.1f,.48f))));
                yield return null; yield return null;
                AssertFlightControls(touchVisible:true,radioVisible:false);
                foreach (var grip in new[] { hand, rig.rightModel })
                    Assert.That(grip.position.y-flight.heightfield.Sample(grip.position.x,grip.position.z),Is.GreaterThan(.35f),
                        "Keep both tracked models clear of the crash surface.");
                Assert.That(rightRing.enabled && !ring.enabled,Is.True,"Only the retry button is highlighted.");
                Assert.That((Color32)rightRing.startColor,Is.EqualTo(new Color32(255,195,104,255)));
                SetRightGrip(3,eye.parent.InverseTransformPoint(eye.position-eye.forward*.5f));
                yield return null; yield return null;
                AssertFlightControls(touchVisible:true,radioVisible:false);
                Assert.That(Shows("A"),Is.True,"Show A beside the objective when a tracked hand is offscreen.");
                SetRightGrip(2,Vector3.zero);
                yield return null; yield return null;
                AssertFlightControls(touchVisible:false,radioVisible:false);
                Assert.That(Shows("A"),Is.True,"If one hand loses tracking, the button glyph replaces the pair.");
                SetRightButton("primaryButton",1f); yield return null; yield return null;
                Assert.That(flight.State,Is.EqualTo(FlightState.Failed),"Pressing A must leave time to distinguish a hold.");
                SetRightButton("primaryButton",0f); yield return null; yield return null;
                Assert.That(flight.AwaitingLift,Is.True);
                Assert.That(flight.Training.Active,Is.False);
                AssertUprightHeadFrame(eye,views.questOrigin.transform,turnedHead);
                Assert.That(scenario.LoadedCount,Is.EqualTo(2));
                Set("primaryButton",0f);
                SetStick(right,Vector2.zero);
                yield return null;
                SetRightGrip(3,eye.parent.InverseTransformPoint(eye.TransformPoint(new Vector3(.1f,-.1f,.48f))));
                yield return null; yield return null;
                AssertFlightControls(touchVisible:false,radioVisible:true);
                Assert.That(((ButtonControl)left["isTracked"]).isPressed,Is.True);
                Assert.That(rig.TryRightGrip(out _),Is.True,"Both models disappear on retry takeoff even with tracked controllers.");
                SetRightButton("primaryButton",1f);
                yield return null; yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.Flying));
                AssertFlightControls(touchVisible:true,radioVisible:false);
                Assert.That(rightRing.enabled && !ring.enabled,Is.True);
                yield return new WaitUntil(()=>scenario.Phase==RescuePhase.ChooseExercise,System.TimeSpan.FromSeconds(3),
                    ()=>Assert.Fail("Holding A did not return to the start screen."));
                Assert.That(scenario.LoadedCount,Is.Zero);
                Assert.That(flight.RunNumber,Is.Zero);
                Assert.That(scenario.ReportSubtitle,Is.Null);
                SetRightButton("primaryButton",0f); yield return null; yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.ChooseExercise));

                void SetAircraftAttitude(float yaw)
                {
                    Quaternion attitude=Quaternion.Euler(-11f,yaw,-16f);
                    flight.Body.rotation=flight.transform.rotation=attitude;
                    Physics.SyncTransforms();
                }

                void AssertFlightControls(bool touchVisible,bool radioVisible)
                {
                    string stage=$"{scenario.Phase}, {flight.State}, motors running: {flight.controller.Running}";
                    Assert.That(hand.gameObject.activeInHierarchy,Is.EqualTo(touchVisible),$"Left Touch in {stage}");
                    Assert.That(rig.rightModel.gameObject.activeInHierarchy,Is.EqualTo(touchVisible),$"Right Touch in {stage}");
                    Assert.That(radioDeck.activeInHierarchy,Is.EqualTo(radioVisible),$"Transmitter in {stage}");
                    Assert.That(diagram.activeSelf,Is.EqualTo(radioVisible),$"Auto overlay in {stage}");
                }

                void SetRightButton(string button,float value)
                {
                    using (StateEvent.From(right,out var e))
                    {
                        ((ButtonControl)right[button]).WriteValueIntoEvent(value,e);
                        InputSystem.QueueEvent(e);
                    }
                }

                void SetRightGrip(int tracking,Vector3 position)
                {
                    using (StateEvent.From(right,out var e))
                    {
                        ((IntegerControl)right["trackingState"]).WriteValueIntoEvent(tracking,e);
                        ((Vector3Control)right["devicePosition"]).WriteValueIntoEvent(position,e);
                        InputSystem.QueueEvent(e);
                    }
                }

                void CheckFlightView()
                {
                    var expected=view.TakeoffView(true);
                    Assert.That(Vector3.Distance(eye.position,expected.position),Is.LessThan(.015f));
                    Assert.That(Vector2.Angle(MountainCourse.Plan(eye.forward),MountainCourse.Plan(expected.forward)),Is.LessThan(1f));
                    AssertUprightHeadFrame(eye,views.questOrigin.transform,turnedHead);
                    Assert.That(eye.localPosition,Is.EqualTo(headOffset));
                }

                void SetStick(InputDevice device,Vector2 axis)
                {
                    using (StateEvent.From(device,out var e))
                    {
                        ((ButtonControl)device["isTracked"]).WriteValueIntoEvent(1f,e);
                        ((IntegerControl)device["trackingState"]).WriteValueIntoEvent(3,e);
                        ((QuaternionControl)device["deviceRotation"]).WriteValueIntoEvent(Quaternion.identity,e);
                        ((Vector3Control)device["devicePosition"]).WriteValueIntoEvent(new Vector3(.25f,-.38f,.35f),e);
                        ((Vector2Control)device["primary2DAxis"]).WriteValueIntoEvent(axis,e);
                        InputSystem.QueueEvent(e);
                    }
                }
            }
            finally
            {
                if(left!=null) InputSystem.RemoveDevice(left);
                if(right!=null) InputSystem.RemoveDevice(right);
                if(desktopMouse!=null) InputSystem.RemoveDevice(desktopMouse);
                if(desktopKeys!=null) InputSystem.RemoveDevice(desktopKeys);
                InputSystem.RemoveLayout(layout);
                InputSystem.settings.backgroundBehavior=background;
                InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        [UnityTest]
        public IEnumerator TouchSelectsHandsetWhilstHeadLooksAway()
        {
            var oldBackground=InputSystem.settings.backgroundBehavior;
            var oldRouting=InputSystem.settings.editorInputBehaviorInPlayMode;
            const string layout="AirBridgeAimTest";
            InputDevice device=null;
            InputDevice left=null;
            try
            {
                InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
                InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                InputSystem.RegisterLayout(@"{
                    ""name"":""AirBridgeAimTest"",""extend"":""XRController"",""controls"":[
                    {""name"":""pointerPosition"",""layout"":""Vector3""},{""name"":""pointerRotation"",""layout"":""Quaternion""},
                    {""name"":""primaryButton"",""layout"":""Button""},
                    {""name"":""triggerPressed"",""layout"":""Button""}]}");
                device=InputSystem.AddDevice(layout);InputSystem.SetDeviceUsage(device,CommonUsages.RightHand);
                left=InputSystem.AddDevice(layout);InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
                var views=Object.FindFirstObjectByType<FlightQuestPresentation>();views.ConfigureForPlatform(true);
                using (StateEvent.From(left,out var startEvent))
                {
                    ((ButtonControl)left["primaryButton"]).WriteValueIntoEvent(1f,startEvent);
                    InputSystem.QueueEvent(startEvent);
                }
                yield return null;
                yield return new WaitUntil(()=>scenario.Phase==RescuePhase.OperatorBriefing, System.TimeSpan.FromSeconds(2),
                    ()=>Assert.Fail("Left X did not start the briefing."));
                Assert.That(course.Radio.Caption,Does.Contain("Emergency Drone Center"));
                yield return new WaitUntil(()=>scenario.Phase==RescuePhase.AnswerPhone, System.TimeSpan.FromSeconds(12),
                    ()=>Assert.Fail("The phone did not ring after the briefing."));
                var hands=Object.FindFirstObjectByType<TrackedRescueControllers>();
                var head=views.questCamera.transform;var space=head.parent;
                var phone=GameObject.Find("Dispatch phone").transform;
                var audio=phone.GetComponent<AudioSource>();
                float fullVolume=audio.volume;
                var origin=phone.position+Vector3.up*.50f+Vector3.forward*.65f;
                var orientation=Quaternion.LookRotation(phone.position-origin);
                head.rotation=Quaternion.LookRotation(Vector3.up,Vector3.forward);
                void Aim(Vector3 position,Quaternion rotation)
                {
                    using (StateEvent.From(device,out var e))
                    {
                        Vector3 local=space.InverseTransformPoint(position);
                        ((Vector3Control)device["devicePosition"]).WriteValueIntoEvent(local,e);
                        ((QuaternionControl)device["deviceRotation"]).WriteValueIntoEvent(Quaternion.identity,e);
                        ((Vector3Control)device["pointerPosition"]).WriteValueIntoEvent(local,e);
                        ((QuaternionControl)device["pointerRotation"]).WriteValueIntoEvent(Quaternion.Inverse(space.rotation)*rotation,e);
                        ((ButtonControl)device["isTracked"]).WriteValueIntoEvent(1f,e);
                        ((IntegerControl)device["trackingState"]).WriteValueIntoEvent(3,e);
                        InputSystem.QueueEvent(e);
                    }
                }
                Aim(origin,orientation);
                yield return null;yield return null;
                Assert.That(hands.TryAim(out var ray),Is.True);
                Assert.That(Vector3.Angle(head.forward,ray.direction),Is.GreaterThan(50));
                Assert.That(Object.FindFirstObjectByType<GroundRescuePlayer>().TargetPrompt,Is.EqualTo("Answer 119 dispatch"));
                var docked=GameObject.Find("Docked handset").transform;
                Assert.That(OutlineVisible(docked,true),Is.True,"The right pointer highlights the handset independently of head gaze.");
                Set("isTracked",0f);yield return null;yield return null;
                Assert.That(OutlineVisible(docked,false),Is.True,"A lost aim pose restores the idle cue.");
                Aim(origin,orientation);yield return null;yield return null;
                Set("triggerPressed",1f);yield return null;yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.ListenToReport));
                Assert.That(OutlineVisible(docked),Is.False,"The handset outline clears on pickup.");
                Assert.That(hands.rightModel.gameObject.activeSelf,Is.False);
                var receiver=scenario.InHand;
                Assert.That(receiver.activeInHierarchy,Is.True);
                using (StateEvent.From(device,out var e))
                {
                    Vector3 outdoors=course.flight.launch.position+Vector3.up*2;
                    ((Vector3Control)device["devicePosition"]).WriteValueIntoEvent(new Vector3(.38f,.74f,.25f),e);
                    ((Vector3Control)device["pointerPosition"]).WriteValueIntoEvent(space.InverseTransformPoint(outdoors),e);
                    var sky=Quaternion.Inverse(space.rotation)*Quaternion.LookRotation(Vector3.up,Vector3.forward);
                    ((QuaternionControl)device["pointerRotation"]).WriteValueIntoEvent(sky,e);
                    InputSystem.QueueEvent(e);
                }
                yield return null; yield return null;
                Assert.That(hands.TryAim(out _),Is.True);Assert.That(hands.beam.enabled,Is.False,"Empty sky has no aim line.");
                Assert.That(hands.TryRightGrip(out var grip),Is.True);
                Assert.That(Vector3.Distance(receiver.transform.position,grip.position),Is.LessThan(.003f));
                Assert.That(hands.rightModel.gameObject.activeSelf,Is.False);
                void MoveReceiver(Vector3 world,int tracking=3)
                {
                    using (StateEvent.From(device,out var e))
                    {
                        ((Vector3Control)device["devicePosition"]).WriteValueIntoEvent(space.InverseTransformPoint(world),e);
                        ((IntegerControl)device["trackingState"]).WriteValueIntoEvent(tracking,e);
                        InputSystem.QueueEvent(e);
                    }
                }
                MoveReceiver(head.position + head.forward*.85f);
                yield return null; yield return null;
                Assert.That(audio.volume,Is.EqualTo(fullVolume*.35f).Within(.01f));
                foreach (int side in new[]{-1,1})
                {
                    MoveReceiver(head.position + side*head.right*.10f);
                    yield return null; yield return null;
                    Assert.That(audio.volume,Is.EqualTo(fullVolume).Within(.01f));
                }
                Vector3 heldAt=head.InverseTransformPoint(receiver.transform.position);
                MoveReceiver(head.position+head.forward*.85f,2);
                yield return null; yield return null;
                Assert.That(Vector3.Distance(head.InverseTransformPoint(receiver.transform.position),heldAt),Is.LessThan(.01f));
                Assert.That(audio.volume,Is.EqualTo(fullVolume).Within(.01f));
                MoveReceiver(head.position+head.forward*.85f);
                yield return new WaitForSecondsRealtime(.26f);
                yield return null; yield return null;
                Assert.That(audio.volume,Is.LessThan(fullVolume*.5f));
                Set("triggerPressed",0f);
                yield return new WaitUntil(()=>scenario.Phase==RescuePhase.CollectSupply,
                    System.TimeSpan.FromSeconds(35),()=>Assert.Fail("Dispatch audio did not finish."));
                var blanket=GameObject.Find("Thermal blanket").transform;
                var parcel=GameObject.Find("Sealed medicine kit").transform;
                void AimAtKit(Transform item)
                {
                    Vector3 center=item.GetComponentInChildren<Collider>().bounds.center;
                    Aim(center+Vector3.back*.75f+Vector3.up*.14f,Quaternion.LookRotation(Vector3.forward*.75f+Vector3.down*.14f));
                }
                AimAtKit(blanket);yield return null;yield return null;
                Assert.That(OutlineVisible(blanket,true),Is.True);
                Assert.That(OutlineVisible(parcel,false),Is.True);
                var card = views.hud.transform.Find("Supply card");
                yield return new WaitForSecondsRealtime(.11f);
                Assert.That(card.gameObject.activeSelf, Is.True);
                Assert.That(card.Find("Supply purpose").GetComponent<UnityEngine.UI.Text>().text,
                    Is.EqualTo("Helps prevent heat loss."));
                AimAtKit(parcel);yield return null;yield return null;
                Assert.That(OutlineVisible(blanket,false),Is.True);
                Assert.That(OutlineVisible(parcel,true),Is.True,"Selectable kits all get the same cue.");
                yield return new WaitForSecondsRealtime(.11f);
                Assert.That(card.Find("Supply purpose").GetComponent<UnityEngine.UI.Text>().text,
                    Is.EqualTo("Sealed kit assigned by dispatch."));
                Set("isTracked",0f);
                yield return new WaitForSecondsRealtime(.13f);
                Assert.That(card.gameObject.activeSelf, Is.False,"An untracked pointer cannot keep a supply card open.");
                var hull = course.aircraftHull.bounds.center;
                var above = hull + Vector3.up * 1.2f;
                var down = Quaternion.LookRotation(Vector3.down,Vector3.forward);
                Aim(above,down); yield return null; yield return null;
                Assert.That(OutlineVisible(flight.transform),Is.False,"An empty hand cannot load the aircraft.");
                AimAtKit(blanket); yield return null; yield return null;
                Set("triggerPressed",1f); yield return null; yield return null;
                Set("triggerPressed",0f); yield return null;
                Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.LoadSupply));
                Aim(above,down); yield return null; yield return null;
                Assert.That(OutlineVisible(flight.transform,true),Is.True);
                Aim(above,Quaternion.LookRotation(Vector3.up,Vector3.forward)); yield return null; yield return null;
                Assert.That(OutlineVisible(flight.transform,false),Is.True,"Looking away restores the airframe cue.");
                Aim(above,down); yield return null; yield return null;
                Assert.That(OutlineVisible(flight.transform,true),Is.True);
                Set("triggerPressed",1f); yield return null; yield return null;
                Assert.That(scenario.LoadedCount,Is.EqualTo(1));
                Assert.That(OutlineVisible(flight.transform),Is.False);
                Set("triggerPressed",0f);
                scenario.StartScenario();
                yield return null; yield return null;
                Assert.That(receiver.activeSelf,Is.False);
                Assert.That(OutlineVisible(parcel),Is.False);
                Assert.That(audio.volume,Is.EqualTo(fullVolume).Within(.01f),"Ringing and replay restore nominal volume.");
                Assert.That(hands.rightModel.gameObject.activeSelf,Is.True);
                Set("isTracked",0f);yield return null;yield return null;
                Assert.That(hands.TryAim(out _),Is.False);Assert.That(hands.beam.enabled,Is.False);
            }
            finally
            {
                if(device!=null)InputSystem.RemoveDevice(device);
                if(left!=null)InputSystem.RemoveDevice(left);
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

        private static bool OutlineVisible(Transform item, bool? aimed = null)
        {
            foreach (var renderer in item.GetComponentsInChildren<MeshRenderer>())
                if (renderer.enabled && renderer.sharedMaterial && renderer.sharedMaterial.shader.name == "AirBridge/Rescue Pickup Outline")
                {
                    var properties = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(properties);
                    var tint = properties.GetColor("_OutlineTint");
                    return !aimed.HasValue || (tint.g > tint.r) == aimed.Value;
                }
            return false;
        }
    }
}
