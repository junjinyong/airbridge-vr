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
using UnityEngine.UI;

namespace AirBridge.Tests
{
    public sealed class PreflightTests
    {
        [UnityTest]
        public IEnumerator WoodlandRespectsSolgaeFlightAndVillage()
        {
            yield return SceneManager.LoadSceneAsync("RescueMission");
            yield return null;
            var course = Object.FindFirstObjectByType<MountainCourse>();
            var forest = Object.FindFirstObjectByType<AirBridge.Environment.Mountain.SolgaeWoodland>();
            Assert.That(forest.GetComponentInChildren<Collider>(), Is.Null);
            Assert.That(course.village.parent.Find("Village lane dwellings").childCount, Is.EqualTo(8));
            Assert.That(course.village.parent.Find("Outlying farms/Village cattle pasture"), Is.Not.Null);
            int count=0, edge=0;
            var groups=forest.GetComponentsInChildren<LODGroup>();
            foreach (var group in groups)
            {
                var levels=group.GetLODs();
                Assert.That(levels.Length,Is.EqualTo(2));
                Mesh Geometry(int i) => levels[i].renderers[0].GetComponent<MeshFilter>().sharedMesh;
                Assert.That(Geometry(1).vertexCount, Is.LessThan(Geometry(0).vertexCount));
                Assert.That(levels[1].renderers[0].sharedMaterial.GetTexture("_BaseMap").name, Is.EqualTo("SolgaeCanopy"));
                var vertices=Geometry(0).vertices;
                for (int i=0; i<vertices.Length; i+=13)
                {
                    var foot = group.transform.TransformPoint((vertices[i]+vertices[i+1])*.5f);
                    float x=foot.x, z=foot.z;
                    bool unsafeSite = (x > -57 && x < 171 && z > 128 && z < 286) ||
                        Mathf.Abs(x-AirBridge.Environment.Mountain.SolgaeWoodland.RoadX(z)) < 25.99f ||
                        MountainCourse.Plan(foot-course.flight.launch.position).magnitude < 42f;
                    if (unsafeSite) Assert.Fail("Tree on protected site at "+foot);
                    foreach (var waypoint in course.corridor)
                        if (MountainCourse.Plan(foot-waypoint).sqrMagnitude<37.99f*37.99f)
                            Assert.Fail("Tree near avoidance gate at "+foot);
                    if (Mathf.Abs(foot.y+.45f-course.flight.heightfield.Sample(x,z))>.02f)
                        Assert.Fail("Tree detached from terrain at "+foot);
                    if (Mathf.Abs(x)>400 || Mathf.Abs(z)>400) edge++;
                    count++;
                }
            }
            Debug.Log($"Solgae grove coverage: {count} trees, {edge} peripheral, {groups.Length} patches.");
            Assert.That(count, Is.EqualTo(forest.TreeCount));
            Assert.That(groups.Length,Is.GreaterThan(85));
            Assert.That(edge,Is.GreaterThan(2000));
        }

        [UnityTest]
        public IEnumerator LensSamplesOnceForBothEyesAndClearsAfterRain()
        {
            var canvas = new GameObject("Lens test",typeof(Canvas)).GetComponent<Canvas>();
            var lens = new GameObject("Lens",typeof(RectTransform)).AddComponent<AirBridge.UI.CameraRain>();
            lens.transform.SetParent(canvas.transform,false);
            lens.rectTransform.sizeDelta = new Vector2(1280,720);
            try
            {
                lens.Sample(1f);
                yield return null;
                var first = Vertices();
                Assert.That(first.Length,Is.InRange(32,22*67));
                Assert.That(Vertices(),Is.EqualTo(first),"A second draw must not resample the lens");
                // Exercise multiple showers, not a fixed position in a random frame.
                bool central = false;
                for (int i=0; i<16 && !central; i++)
                {
                    foreach (var vertex in Vertices()) central |= Mathf.Abs(vertex.x) < 100f;
                    lens.Sample(0f);
                    lens.Sample(1f);
                }
                Assert.That(central,Is.True,"The area behind the instruments must also get wet.");
                lens.Sample(0f);
                Assert.That(lens.enabled,Is.False);
                lens.Sample(1f);
                Assert.That(Vertices(),Is.Not.EqualTo(first),"A new shower must not repeat the layout");
            }
            finally { Object.Destroy(canvas.gameObject); }

            Vector3[] Vertices()
            {
                lens.SetVerticesDirty();
                lens.Rebuild(CanvasUpdate.PreRender);
                return lens.canvasRenderer.GetMesh().vertices;
            }
        }

        [UnityTest] public IEnumerator DesktopPreflight() => Run(false,false);
        [UnityTest, Timeout(300000)] public IEnumerator DesktopTutorial() => Run(false,true);
        [UnityTest, Timeout(300000)] public IEnumerator TouchTutorial() => Run(true,true);
        [UnityTest] public IEnumerator TouchPreflight() => Run(true,false);

        private static IEnumerator Run(bool quest,bool tutorial)
        {
            var settings = InputSystem.settings;
            var background = settings.backgroundBehavior;
            var routing = settings.editorInputBehaviorInPlayMode;
            const string layout = "AirBridgePreflightTouch";
            Mouse mouse = null;
            Keyboard keys = null;
            InputDevice left = null, right = null;
            try
            {
                settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
                if (quest)
                {
                    InputSystem.RegisterLayout(@"{""name"":""AirBridgePreflightTouch"",""extend"":""XRController"",""controls"":[
                      {""name"":""pointerPosition"",""layout"":""Vector3""},{""name"":""pointerRotation"",""layout"":""Quaternion""},
                      {""name"":""secondaryButton"",""layout"":""Button""},{""name"":""primaryButton"",""layout"":""Button""},{""name"":""triggerPressed"",""layout"":""Button""},
                      {""name"":""gripPressed"",""layout"":""Button""},{""name"":""primary2DAxis"",""layout"":""Vector2""}]}");
                    left=InputSystem.AddDevice(layout);
                    right=InputSystem.AddDevice(layout);
                    InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
                    InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
                }
                else
                {
                    mouse = InputSystem.AddDevice<Mouse>();
                    keys = InputSystem.AddDevice<Keyboard>();
                }
                yield return SceneManager.LoadSceneAsync("RescueMission");
                yield return null;
                var views = Object.FindFirstObjectByType<FlightQuestPresentation>();
                var course = Object.FindFirstObjectByType<MountainCourse>();
                var scenario = course.scenario;
                var flight = course.flight;
                views.ConfigureForPlatform(quest);
                scenario.StartScenario();
                yield return null;
                yield return null;
                var eye = quest ? views.questCamera : views.desktopCamera;
                var panel = GameObject.Find("Solgae preflight").transform;
                Assert.That(panel.GetComponent<Canvas>().renderMode, Is.EqualTo(RenderMode.WorldSpace));
                var fixedPoint = panel.position;
                Assert.That(Vector3.Angle(panel.up, Vector3.up), Is.LessThan(.1f));
                if (quest) eye.transform.localRotation = Quaternion.Euler(0,14,0);
                else
                {
                    var orientation = eye.transform.rotation;
                    var position = eye.transform.position;
                    InputSystem.QueueStateEvent(keys, new KeyboardState(Key.W));
                    InputSystem.QueueStateEvent(mouse, new MouseState{delta=new Vector2(54,20)}.WithButton(MouseButton.Right));
                    yield return null;
                    yield return null;
                    Assert.That(Quaternion.Angle(orientation,eye.transform.rotation),Is.GreaterThan(3));
                    Assert.That(eye.transform.position,Is.EqualTo(position),"No walking before dispatch");
                    InputSystem.QueueStateEvent(mouse, new MouseState());
                    InputSystem.QueueStateEvent(keys, new KeyboardState());
                    yield return null;
                    Assert.That(Cursor.lockState,Is.EqualTo(CursorLockMode.None));
                }
                var diagram = views.hud.transform.Find("Input overlay");
                Assert.That(diagram.gameObject.activeSelf,Is.False);
                yield return Select(1);
                Assert.That(flight.Training.Listening,Is.True);
                Assert.That(diagram.gameObject.activeSelf,Is.True);
                Assert.That(views.hud.transform.Find("Tutorial coach/Training header/Highlighted control/Button").GetComponent<Text>().text,Is.Not.EqualTo("V"));
                Canvas.ForceUpdateCanvases();
                var drawing = diagram.GetComponent<CanvasRenderer>();
                Assert.That(drawing,Is.Not.Null,"Input diagram requires its own renderer.");
                Assert.That(drawing.GetMesh().vertexCount,Is.GreaterThan(200));
                Assert.That(diagram.Find(quest ? "BButton" : "W").gameObject.activeSelf,Is.True);
                flight.ResetMission();
                // Isolate unassisted yaw away from the instructor and the contact surface.
                flight.BeginFlight();
                flight.Body.position = flight.launch.position + Vector3.up * 5f;
                yield return Turn(false);
                scenario.StartScenario();
                yield return null; yield return null;
                yield return Select(2);
                Assert.That(Label(0), Is.EqualTo("Turn sensitivity"));
                for (int i=0;i<3;i++) yield return Select(i);
                Assert.That(panel.Find("Flight desk/Option 0/Value").GetComponent<Text>().text,Is.EqualTo("Gentle"));
                Assert.That(panel.position, Is.EqualTo(fixedPoint));
                Assert.That(Label(4), Is.EqualTo("Input overlay"));
                Assert.That(panel.Find("Flight desk/Option 4/Value").GetComponent<Text>().text,Is.EqualTo("Training only"));
                yield return Select(4);
                Assert.That(panel.Find("Flight desk/Option 4/Value").GetComponent<Text>().text,Is.EqualTo("Always"));
                yield return Select(3);
                Assert.That(Label(1), Is.EqualTo("Tutorial"));
                if (tutorial)
                {
                    yield return Select(1);
                    Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson, Is.False);
                    Assert.That(panel.gameObject.activeSelf || course.Guiding, Is.False);
                    flight.Fail("Tutorial crash");
                    yield return null;
                    yield return Button(false);
                    yield return Exercise(false);
                    Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.ChooseExercise));
                    Assert.That(panel.gameObject.activeInHierarchy, Is.True);
                    Assert.That(flight.RunNumber + scenario.LoadedCount + course.DeliveredCount, Is.Zero);
                    Assert.That(flight.destination, Is.EqualTo(course.firstDestination));
                    Assert.That(flight.TimeLeft, Is.EqualTo(240f));
                    Assert.That(course.Radio.Caption, Is.Null);
                    // Exit a fresh tutorial from the introduction.
                    yield return Select(1);
                    Assert.That(flight.Drill, Is.EqualTo(PadDrill.Orient));
                    yield return Button(false);
                    Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.ChooseExercise));
                    Assert.That(flight.TimeLeft, Is.EqualTo(240f));
                    yield break;
                }
                yield return Select(0);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.OperatorBriefing));
                scenario.StartScenario();
                yield return null;
                yield return Button(true);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.OperatorBriefing));
                Assert.That(course.Radio.Caption, Does.Contain("Solgae Village"));
                Assert.That(views.hud.transform.Find("Dispatch caption/Radio message").GetComponent<Text>().resizeTextMaxSize,Is.EqualTo(23));
                Assert.That(flight.Elapsed, Is.Zero);
                Assert.That(diagram.gameObject.activeSelf,Is.True);
                yield return CheckPhone();
                yield return CheckConsole();

                IEnumerator Exercise(bool station)
                {
                    var training = flight.Training;
                    var link = Object.FindFirstObjectByType<AirBridge.UI.PilotStationLink>();
                    Assert.That(training.Monitor, Is.EqualTo(station));
                    Assert.That(link.FeedActive,Is.EqualTo(station));
                    Assert.That(scenario.LoadedCount,Is.EqualTo(station ? 2 : 0));
                    var pose = eye.transform.position;
                    var tracked = eye.transform.localRotation;
                    if (!station && quest)
                    {
                        eye.transform.localRotation = Quaternion.Euler(0,80,0);
                        yield return new WaitForSecondsRealtime(1.4f);
                        Assert.That(training.NeedsHeading,Is.True);
                        eye.transform.localRotation = tracked;
                    }
                    yield return WaitFor(PadDrill.Lift);
                    if (station)
                    {
                        Assert.That(link.MonitorCamera.targetTexture.width,Is.GreaterThanOrEqualTo(1024));
                        Assert.That(training.CanSkip,Is.True,$"contact {flight.DestinationContact}, altitude {flight.HeightAboveGround}");
                        Pilot(Vector2.zero,brake:true);
                        yield return new WaitForSecondsRealtime(.45f);
                        Assert.That(training.HoldProgress,Is.InRange(.18f,.55f));
                        Pilot(Vector2.zero);
                        yield return null; yield return null;
                        Assert.That(training.HoldProgress,Is.Zero);
                    }
                    if (!station)
                    {
                        Pilot(Vector2.up);
                        yield return new WaitUntil(()=>training.ReleaseRequired,System.TimeSpan.FromSeconds(10),
                            ()=>Assert.Fail("A held key bypassed the instructor."));
                        Assert.That(flight.controller.Command,Is.EqualTo(Vector3.zero));
                        Assert.That(flight.DestinationContact,Is.True);
                        Pilot(Vector2.zero);
                        yield return Ready(PadDrill.Lift);
                    }
                    Pilot(Vector2.up);
                    if (!station)
                    {
                        yield return WaitFor(PadDrill.View);
                        Pilot(Vector2.zero);
                        yield return Ready(PadDrill.View);
                        Pilot(Vector2.zero,view:true);
                        yield return null; yield return null;
                        Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson,Is.True);
                        Pilot(Vector2.zero);
                    }
                    yield return Ready(PadDrill.Forward);
                    Pilot(Vector2.zero);
                    yield return new WaitForSeconds(.25f);
                    if (!station)
                    {
                        Pilot(Vector2.zero,move:Vector2.down);
                        yield return new WaitForSeconds(.8f);
                        Assert.That(training.Correction, Does.Contain("W").Or.Contain("STICK"));
                        Assert.That(training.Step,Is.EqualTo(PadDrill.Forward));
                        Pilot(Vector2.zero,brake:true);
                        yield return new WaitForSecondsRealtime(7.2f);
                        Assert.That(training.Detailed,Is.True);
                        Assert.That(training.Assistance,Does.Contain("nose"));
                    }
                    else
                    {
                        // Airborne braking cannot skip, even if held for the full interval.
                        Pilot(Vector2.zero,brake:true);
                        yield return new WaitForSecondsRealtime(1.7f);
                        Assert.That(training.Done(PadDrill.Brake),Is.True);
                        Assert.That(training.HoldProgress,Is.Zero);
                        Assert.That(Vector3.Distance(pose,eye.transform.position),Is.LessThan(.05f));
                    }
                    if (!station) Pilot(Vector2.zero);
                    foreach (var skill in new[]{PadDrill.Forward, PadDrill.Back, PadDrill.Left, PadDrill.Right,
                        PadDrill.YawLeft, PadDrill.YawRight, PadDrill.Brake, PadDrill.Replay, PadDrill.View})
                    {
                        if (training.Done(skill)) continue;
                        if (!station)
                        {
                            if (skill == PadDrill.Brake)
                            {
                                yield return Ready(PadDrill.RunUp);
                                Pilot(Vector2.zero,move:Vector2.up);
                                yield return WaitFor(PadDrill.Brake);
                                Assert.That(flight.Speed,Is.GreaterThan(.7f));
                            }
                            else if (skill == PadDrill.Replay)
                            {
                                yield return Ready(PadDrill.Gate);
                                Assert.That(GameObject.Find("Practice gate").GetComponent<LineRenderer>().enabled,Is.True);
                                yield return Approach(true);
                                yield return Ready(PadDrill.Replay);
                            }
                            else yield return Ready(skill);
                        }
                        Vector2 move = skill switch {
                            PadDrill.Forward => Vector2.up, PadDrill.Back => Vector2.down,
                            PadDrill.Left => Vector2.left, PadDrill.Right => Vector2.right, _ => Vector2.zero };
                        Vector2 yaw = skill==PadDrill.YawLeft ? Vector2.left : skill==PadDrill.YawRight ? Vector2.right : Vector2.zero;
                        Pilot(yaw,brake:skill==PadDrill.Brake,move:move,radio:skill==PadDrill.Replay,view:skill==PadDrill.View);
                        yield return null; yield return null;
                        if (skill==PadDrill.Replay)
                        {
                            Pilot(Vector2.zero);
                            yield return null; yield return null;
                            Assert.That(training.RadioText,Does.Contain(station ? "119 dispatch" : "Training flight"));
                        }
                        yield return new WaitUntil(()=>training.Done(skill),System.TimeSpan.FromSeconds(9),
                            ()=>Assert.Fail($"Missing {skill} at {training.Step}, {training.Correction}, {flight.Outcome}, {flight.Distance}m"));
                        Pilot(Vector2.zero);
                        yield return null;
                    }
                    if (!station)
                    {
                        yield return Ready(PadDrill.Onboard);
                        Pilot(Vector2.zero,view:true);
                        yield return null; yield return null;
                        Pilot(Vector2.zero);
                        yield return Ready(PadDrill.TurnHome);
                        Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson,Is.False);
                        Pilot(Vector2.right * Mathf.Sign(training.TurnToPad));
                        yield return WaitFor(PadDrill.Return);
                        Pilot(Vector2.zero);
                        yield return Ready(PadDrill.Return);
                        yield return Approach(false);
                    }
                    yield return Ready(PadDrill.Find);
                    if (quest && !station) eye.transform.localRotation = Quaternion.Euler(84,14,0);
                    else Pilot(Vector2.down,orbit:true);
                    yield return WaitFor(PadDrill.Align);
                    Pilot(Vector2.zero);
                    yield return Ready(PadDrill.Align);
                    if (!station) Assert.That(training.AlignRadius,Is.EqualTo(flight.landingRadius));
                    yield return null; yield return null;
                    float end = Time.time + 12;
                    while (flight.Distance > (station ? 1.55f : 3.28f) && Time.time < end)
                    {
                        var offset = training.PadOffset;
                        Pilot(Vector2.zero,move:new Vector2(offset.x,offset.z).normalized);
                        yield return null;
                    }
                    Pilot(Vector2.zero,brake:true);
                    yield return WaitFor(PadDrill.Descend);
                    Pilot(Vector2.zero);
                    yield return Ready(PadDrill.Descend);
                    Pilot(Vector2.down);
                    yield return WaitFor(PadDrill.Precision);
                    Pilot(Vector2.zero);
                    yield return Ready(PadDrill.Precision);
                    if (!station) Assert.That(flight.Body.position.y-flight.launch.position.y,Is.InRange(1.55f,2.45f));
                    Pilot(Vector2.down,precision:true);
                    yield return WaitFor(PadDrill.Settle);
                    yield return new WaitUntil(()=>flight.DestinationContact,System.TimeSpan.FromSeconds(14),
                        ()=>Assert.Fail($"No contact, {training.Step}, offset {training.PadOffset}, {flight.Outcome}"));
                    Pilot(Vector2.zero);
                    yield return WaitFor(PadDrill.Complete);
                    Assert.That(training.Skipped,Is.False);
                    Assert.That(training.Completed,Is.EqualTo(training.Count));
                    Assert.That(flight.Elapsed, Is.Zero);
                    Assert.That(flight.RunNumber,Is.Zero);
                    Assert.That(course.Telemetry.Battery,Is.EqualTo(1));
                    Assert.That(views.hud.transform.Find("Flight clock").gameObject.activeSelf, Is.False);
                    if (quest) eye.transform.localRotation = tracked;
                    yield return WaitFor(PadDrill.Off);
                    yield return new WaitUntil(()=>!link.Linking,System.TimeSpan.FromSeconds(4),()=>Assert.Fail("No fade"));
                    yield return null;
                }

                IEnumerator Ready(PadDrill action)
                {
                    yield return WaitFor(action);
                    yield return new WaitUntil(()=>!flight.Training.ControlsLocked,System.TimeSpan.FromSeconds(14),
                        ()=>Assert.Fail($"Input remained locked at {action}, {flight.Drill}, release {flight.Training.ReleaseRequired}"));
                }

                IEnumerator Approach(bool gate)
                {
                    var training = flight.Training;
                    float end = Time.unscaledTime+22;
                    var action = gate ? PadDrill.Gate : PadDrill.Return;
                    while (training.Step==action && !training.Observing && Time.unscaledTime<end)
                    {
                        Vector3 offset = gate ? training.GateOffset : training.PadOffset;
                        var command = new Vector2(Mathf.Abs(offset.x)>.8f ? Mathf.Sign(offset.x) : 0, 1);
                        Pilot(Vector2.zero,move:command.normalized);
                        yield return null;
                    }
                    Pilot(Vector2.zero);
                    Assert.That(training.Done(action),Is.True,$"{action} missed at {training.GateOffset}, pad {training.PadOffset}, {flight.Outcome}");
                }

                IEnumerator CheckConsole()
                {
                    scenario.Interact(GameObject.Find("Sealed medicine kit").transform);
                    scenario.Interact(flight.transform);
                    scenario.Interact(GameObject.Find("Console display").transform);
                    yield return null; yield return null;
                    Assert.That(scenario.BeginFlight(),Is.True);
                    yield return WaitFor(PadDrill.Lift);
                    Assert.That(GameObject.Find("Pilot monitor").transform.Find("Input overlay").gameObject.activeSelf,Is.True);
                    Assert.That(diagram.gameObject.activeSelf,Is.False);
                    // Brake before contact and keep holding on the pad. Only a fresh press may skip.
                    Pilot(Vector2.up);
                    yield return new WaitUntil(()=>flight.HeightAboveGround > 1f,System.TimeSpan.FromSeconds(4),
                        ()=>Assert.Fail("No ascent during brake test"));
                    Pilot(Vector2.zero,brake:true);
                    yield return null; yield return null;
                    Assert.That(flight.Training.CanSkip,Is.False);
                    // Stage a repeatable low-energy touchdown with the brake still held.
                    flight.Body.position = flight.launch.position - Vector3.up * .038f;
                    flight.controller.ClearClimbIntegral();
                    flight.Body.linearVelocity = Vector3.down * .52f;
                    yield return new WaitUntil(()=>flight.Training.CanSkip,System.TimeSpan.FromSeconds(4),
                        ()=>Assert.Fail("The staged landing did not reach the apron."));
                    yield return new WaitForSecondsRealtime(1.65f);
                    Assert.That(flight.Training.HoldProgress,Is.Zero);
                    Assert.That(flight.Training.Skipped,Is.False);
                    Pilot(Vector2.zero);
                    yield return null;
                    flight.Fail("Training crash");
                    yield return null;
                    yield return Button(false);
                    Assert.That(flight.State,Is.EqualTo(FlightState.Flying));
                    yield return Exercise(true);
                    Assert.That(scenario.LoadedCount,Is.EqualTo(2));
                    Assert.That(flight.AwaitingLift,Is.True);
                    Assert.That(flight.TimeLeft,Is.EqualTo(240));
                    Assert.That(flight.destination,Is.EqualTo(course.firstDestination));
                    Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson, Is.True);
                    yield return CheckOrbit();
                    Pilot(Vector2.right);
                    yield return null;
                    Assert.That(flight.controller.YawCommand,Is.Zero,"The sortie still awaits a deliberate climb.");
                    Assert.That(flight.Elapsed,Is.Zero);
                    Pilot(Vector2.up);
                    yield return new WaitUntil(()=>flight.HeightAboveGround > 2f,System.TimeSpan.FromSeconds(5),
                        ()=>Assert.Fail("The actual flight did not lift off."));
                    Assert.That(flight.Elapsed,Is.GreaterThan(.1f));
                    Pilot(Vector2.zero);
                    yield return null;
                    yield return Turn(true);
                    flight.Fail("Mission crash");
                    yield return Button(false);
                    Assert.That(flight.Drill,Is.EqualTo(PadDrill.Off));
                    Assert.That(flight.AwaitingLift,Is.True);
                    Assert.That(flight.Elapsed,Is.Zero);
                }


                IEnumerator CheckOrbit()
                {
                    var camera = flight.GetComponent<FlightInput>().cameraView;
                    var hud = views.hud.transform;
                    Assert.That(hud.Find("FPV lens rain").GetSiblingIndex(),Is.Zero);
                    var start = camera.Pitch;
                    if (quest) Assert.That(start,Is.InRange(0f,6f),"Keep the aircraft above the transmitter for a level headset.");
                    var head = views.questCamera.transform;
                    var trackedPose = head.localRotation;
                    if (quest) Pilot(new Vector2(.45f,-1f),orbit:true);
                    else InputSystem.QueueStateEvent(keys,new KeyboardState(Key.DownArrow));
                    yield return new WaitForSeconds(.25f);
                    Assert.That(camera.Pitch,Is.GreaterThan(start+3f));
                    Assert.That(flight.controller.Command.y,Is.Zero);
                    Assert.That(flight.controller.YawCommand,Is.Zero);
                    Assert.That(camera.transform.position.y-flight.transform.position.y,
                        Is.GreaterThan(quest ? 1f : 3.2f));
                    Assert.That(Vector3.Angle(camera.transform.forward,flight.transform.position-camera.transform.position),
                        Is.LessThan(.2f),"The drone stays centred during chase orbit.");
                    if (quest)
                    {
                        Assert.That(Quaternion.Angle(head.localRotation,trackedPose),Is.LessThan(.05f));
                        Assert.That(Vector3.Angle(views.questOrigin.transform.up,Vector3.up),Is.LessThan(.05f));
                        Pilot(Vector2.up);
                        yield return null; yield return null;
                        Assert.That(flight.controller.Command.y,Is.Zero,"Return to neutral before climbing.");
                    }
                    else
                    {
                        float pastPitch=camera.Pitch;
                        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.C));
                        yield return null; yield return null;
                        Assert.That(camera.Pitch,Is.Zero);
                        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.UpArrow));
                        yield return new WaitForSeconds(.18f);
                        Assert.That(camera.Pitch,Is.LessThan(-2f));
                        InputSystem.QueueStateEvent(keys,new KeyboardState(Key.C));
                        yield return null; yield return null;
                        Assert.That(camera.Pitch,Is.EqualTo(pastPitch).Within(.01f));
                    }
                    Pilot(Vector2.zero);
                    yield return null; yield return null;
                }

                IEnumerator CheckPhone()
                {
                    var ring=views.hud.transform.Find("Dispatch hold").gameObject;
                    var phone=GameObject.Find("Dispatch phone").transform;
                    Pilot(Vector2.zero,brake:true);
                    yield return new WaitUntil(()=>scenario.Phase==RescuePhase.AnswerPhone,
                        System.TimeSpan.FromSeconds(12),()=>Assert.Fail("119 did not ring"));
                    scenario.Interact(phone);
                    yield return new WaitForSecondsRealtime(.25f);
                    Assert.That(ring.activeSelf,Is.False,"A pre-held input cannot skip a new call.");
                    Pilot(Vector2.zero);
                    yield return null; yield return null;
                    Pilot(Vector2.zero,brake:true);
                    yield return new WaitForSecondsRealtime(.3f);
                    Assert.That(ring.activeSelf,Is.True);
                    Canvas.ForceUpdateCanvases();
                    var label=ring.transform.Find("Action").GetComponent<Text>();
                    Assert.That(label.text,Is.EqualTo("SKIP"));
                    Assert.That(label.color,Is.EqualTo(Color.white));
                    Assert.That(ring.GetComponentInChildren<Outline>(),Is.Null);
                    var cue=(RectTransform)ring.transform;
                    Assert.That(cue.anchorMin,Is.EqualTo(new Vector2(.5f,0f)));
                    Assert.That(cue.anchoredPosition.x,Is.Zero);
                    Assert.That(cue.anchoredPosition.y,quest ? Is.InRange(90f,125f) : Is.InRange(40f,75f));
                    Assert.That(ring.GetComponent<CanvasGroup>().alpha,Is.EqualTo(1f));
                    var renderer=ring.GetComponent<CanvasRenderer>();
                    int arcStart=renderer.GetMesh().vertexCount;
                    yield return new WaitForSecondsRealtime(.25f);
                    Canvas.ForceUpdateCanvases();
                    Assert.That(renderer.GetMesh().vertexCount,Is.GreaterThan(arcStart),"The visible arc must advance.");
                    Pilot(Vector2.zero);
                    yield return new WaitForSecondsRealtime(.2f);
                    Assert.That(ring.activeSelf,Is.False);
                    Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.ListenToReport));
                    yield return Skip();
                    scenario.Interact(GameObject.Find("Thermal blanket").transform);
                    scenario.Interact(flight.transform);
                    Assert.That(scenario.PromptFor(phone),Is.EqualTo("Replay dispatch"));
                    scenario.Interact(phone);
                    Assert.That(scenario.ReportSubtitle,Does.Contain("119 dispatch"));
                    Assert.That(scenario.HasCargo,Is.True);
                    yield return Skip();
                    Assert.That(scenario.LoadedCount,Is.EqualTo(1));
                    Assert.That(course.firstParcel.activeSelf,Is.True);

                    IEnumerator Skip()
                    {
                        Pilot(Vector2.zero,brake:true);
                        yield return new WaitForSecondsRealtime(1.1f);
                        Assert.That(scenario.HoldingHandset && ring.activeSelf,Is.True);
                        yield return new WaitForSecondsRealtime(.6f);
                        Assert.That(scenario.Phase,Is.EqualTo(RescuePhase.CollectSupply));
                        Assert.That(scenario.ReportSubtitle,Is.Null);
                        Assert.That(phone.GetComponent<AudioSource>().isPlaying || ring.activeSelf,Is.False);
                        Pilot(Vector2.zero);
                        yield return null; yield return null;
                    }
                }

                IEnumerator Turn(bool gentle)
                {
                    Assert.That(flight.controller.yawSpeed,Is.EqualTo(45f));
                    // .575 is half-scale after the existing .20–.95 stick deadzone.
                    Pilot(Vector2.right * (quest ? .575f : 1f));
                    yield return null;
                    float first = quest ? (gentle ? .45f : .5f) : (gentle ? .35f : 1f);
                    Assert.That(flight.controller.YawCommand, Is.EqualTo(first).Within(.01f));
                    yield return new WaitForSeconds(.26f);
                    Assert.That(flight.controller.YawCommand,Is.EqualTo(quest ? first : 1).Within(.01f));
                    Pilot(Vector2.right);
                    yield return null;
                    Assert.That(flight.controller.YawCommand,Is.EqualTo(1).Within(.01f));
                    Pilot(Vector2.right,precision:true);
                    yield return null;
                    Assert.That(flight.controller.YawCommand,Is.EqualTo(.2f).Within(.01f));
                    Pilot(Vector2.left);
                    yield return null;
                    Assert.That(flight.controller.YawCommand,Is.EqualTo(quest ? -1 : -first).Within(.01f));
                    Pilot(Vector2.zero);
                    yield return null;
                    Assert.That(flight.controller.YawCommand,Is.Zero);
                    Pilot(Vector2.left * (quest ? .575f : 1f));
                    yield return null;
                    Assert.That(flight.controller.YawCommand,Is.EqualTo(-first).Within(.01f),
                        "A fresh turn after release must not inherit the previous hold.");
                    Pilot(Vector2.zero);
                    yield return null;
                }
                IEnumerator Button(bool start)
                {
                    foreach (bool down in new[]{true,false})
                    {
                        if (quest)
                        {
                            var hand = start ? left : right;
                            using (StateEvent.From(hand,out var e))
                            {
                                ((ButtonControl)hand["primaryButton"]).WriteValueIntoEvent(down ? 1f : 0f,e);
                                InputSystem.QueueEvent(e);
                            }
                        }
                        else InputSystem.QueueStateEvent(keys,down ? new KeyboardState(start ? Key.Enter : Key.R) : new KeyboardState());
                        yield return null;
                        yield return null;
                    }
                }
                string Label(int i) => panel.Find("Flight desk/Option "+i+"/Label").GetComponent<Text>().text;
                IEnumerator WaitFor(PadDrill step)
                {
                    yield return new WaitUntil(()=>flight.Drill==step,System.TimeSpan.FromSeconds(16),
                        ()=>Assert.Fail($"Expected {step}, got {flight.Drill}, {flight.Outcome}, pad {flight.Training.PadOffset} height {flight.HeightAboveGround} m, {flight.Speed} m/s"));
                }
                IEnumerator Select(int row)
                {
                    var target = (RectTransform)panel.Find("Flight desk/Option "+row);
                    Vector3 point = target.TransformPoint(target.rect.center);
                    // Capture the mouse target before pressing. Tutorial moves the camera
                    // on press, so release at the same pixel without projecting a hidden panel.
                    Vector3 pixel = eye.WorldToScreenPoint(point);
                    if (!quest) Assert.That(pixel.z > 0 && eye.pixelRect.Contains(pixel),Is.True,Label(row)+" outside screen at "+pixel);
                    foreach (bool click in new[]{false,true,false})
                    {
                        if (!quest)
                        {
                            InputSystem.QueueStateEvent(mouse,new MouseState{position=pixel}.WithButton(MouseButton.Left,click));
                        }
                        else
                        {
                            using (StateEvent.From(right,out var e))
                            {
                                Transform space=eye.transform.parent;
                                Vector3 origin=eye.transform.position+new Vector3(.2f,-.25f,0);
                                ((Vector3Control)right["pointerPosition"]).WriteValueIntoEvent(space.InverseTransformPoint(origin),e);
                                ((QuaternionControl)right["pointerRotation"]).WriteValueIntoEvent(
                                    Quaternion.LookRotation(space.InverseTransformDirection(point-origin)),e);
                                ((ButtonControl)right["isTracked"]).WriteValueIntoEvent(1f,e);
                                ((IntegerControl)right["trackingState"]).WriteValueIntoEvent(3,e);
                                ((ButtonControl)right["triggerPressed"]).WriteValueIntoEvent(click?1f:0f,e);
                                InputSystem.QueueEvent(e);
                            }
                        }
                        yield return null;
                        yield return null;
                    }
                }
                void Pilot(Vector2 stick,bool brake=false,bool precision=false,bool orbit=false,Vector2 move=default,bool radio=false,bool view=false)
                {
                    if (!quest)
                    {
                        var state = new KeyboardState();
                        if (move.x!=0) state.Press(move.x>0 ? Key.D : Key.A);
                        if (move.y!=0) state.Press(move.y>0 ? Key.W : Key.S);
                        if (radio) state.Press(Key.T);
                        if (view) state.Press(Key.C);
                        if (brake) state.Press(Key.Space);
                        if (precision) state.Press(Key.LeftShift);
                        if (stick.x!=0) state.Press(stick.x>0 ? Key.RightArrow : Key.LeftArrow);
                        if (stick.y!=0) state.Press(orbit ? Key.DownArrow : stick.y>0 ? Key.E : Key.Q);
                        InputSystem.QueueStateEvent(keys, state);
                        return;
                    }
                    foreach (var device in new[]{left,right})
                    using (StateEvent.From(device,out var e))
                    {
                        ((Vector2Control)device["primary2DAxis"]).WriteValueIntoEvent(device==right ? stick : move,e);
                        ((ButtonControl)device["triggerPressed"]).WriteValueIntoEvent((device==right ? radio : orbit)?1f:0f,e);
                        ((ButtonControl)device["secondaryButton"]).WriteValueIntoEvent(device==right && view ? 1f : 0f,e);
                        ((ButtonControl)device["gripPressed"]).WriteValueIntoEvent((device==right ? brake : precision)?1f:0f,e);
                        InputSystem.QueueEvent(e);
                    }
                }
            }
            finally
            {
                foreach (var device in new InputDevice[]{mouse,keys,left,right})
                    if (device!=null) InputSystem.RemoveDevice(device);
                if (quest) InputSystem.RemoveLayout(layout);
                settings.backgroundBehavior = background;
                settings.editorInputBehaviorInPlayMode = routing;
            }
        }
    }
}
