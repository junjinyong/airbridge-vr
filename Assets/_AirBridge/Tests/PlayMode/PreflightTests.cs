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

        [UnityTest] public IEnumerator DesktopPreflight() => Run(false);
        [UnityTest] public IEnumerator TouchPreflight() => Run(true);

        private static IEnumerator Run(bool quest)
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
                      {""name"":""primaryButton"",""layout"":""Button""},{""name"":""triggerPressed"",""layout"":""Button""},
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
                if (quest) eye.transform.localRotation = Quaternion.Euler(0,14,0);
                yield return Select(2);
                Assert.That(Label(0), Is.EqualTo("Turn sensitivity"));
                for (int i=0;i<3;i++) yield return Select(i);
                Assert.That(panel.Find("Flight desk/Option 0/Value").GetComponent<Text>().text,Is.EqualTo("Gentle"));
                Assert.That(panel.position, Is.EqualTo(fixedPoint));
                yield return Select(3);
                Assert.That(Label(1), Is.EqualTo("Practice"));
                yield return Select(1);
                Assert.That(flight.Drill, Is.EqualTo(PadDrill.Lift));
                Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson, Is.True);
                Assert.That(panel.gameObject.activeSelf || course.Guiding, Is.False);
                Pilot(Vector2.right);
                yield return null; yield return null;
                Assert.That(flight.controller.YawCommand, Is.EqualTo(.6f).Within(.01f));
                Pilot(Vector2.up);
                yield return WaitFor(PadDrill.Brake);
                Pilot(Vector2.zero,brake:true);
                yield return WaitFor(PadDrill.Descend);
                Assert.That(flight.Elapsed, Is.Zero);
                Assert.That(views.hud.transform.Find("Flight clock").gameObject.activeSelf, Is.False);
                Pilot(Vector2.down,precision:true);
                yield return WaitFor(PadDrill.Settle);
                yield return WaitFor(PadDrill.Off);
                Pilot(Vector2.zero);
                yield return null;
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.ChooseExercise));
                Assert.That(panel.gameObject.activeInHierarchy, Is.True);
                Assert.That(flight.RunNumber + scenario.LoadedCount + course.DeliveredCount, Is.Zero);
                Assert.That(flight.destination, Is.EqualTo(course.firstDestination));
                Assert.That(flight.TimeLeft, Is.EqualTo(240f));
                Assert.That(course.Radio.Caption, Is.Null);
                // Abort a second practice, then start by pointer and once more via the shortcut.
                yield return Select(1);
                Assert.That(flight.Drill, Is.EqualTo(PadDrill.Lift));
                yield return Button(false);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.ChooseExercise));
                Assert.That(flight.TimeLeft, Is.EqualTo(240f));
                yield return Select(0);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.OperatorBriefing));
                scenario.StartScenario();
                yield return null;
                yield return Button(true);
                Assert.That(scenario.Phase, Is.EqualTo(RescuePhase.OperatorBriefing));
                Assert.That(course.Radio.Caption, Does.Contain("Solgae Village"));
                Assert.That(views.hud.transform.Find("Dispatch caption/Radio message").GetComponent<Text>().resizeTextMaxSize,Is.EqualTo(23));
                Assert.That(flight.Elapsed, Is.Zero);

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
                        ()=>Assert.Fail($"Expected {step}, got {flight.Drill}, {flight.Outcome}, {flight.HeightAboveGround} m, {flight.Speed} m/s"));
                }
                IEnumerator Select(int row)
                {
                    var target = (RectTransform)panel.Find("Flight desk/Option "+row);
                    Vector3 point = target.TransformPoint(target.rect.center);
                    foreach (bool click in new[]{false,true,false})
                    {
                        if (!quest)
                        {
                            Vector3 pixel = eye.WorldToScreenPoint(point);
                            Assert.That(eye.pixelRect.Contains(pixel),Is.True,Label(row)+" outside screen at "+pixel);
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
                void Pilot(Vector2 stick,bool brake=false,bool precision=false)
                {
                    if (!quest)
                    {
                        InputSystem.QueueStateEvent(keys, new KeyboardState(brake ? new[]{Key.Space} : precision ?
                            new[]{Key.LeftShift,Key.Q} : stick.x>0 ? new[]{Key.RightArrow} : stick.y>0 ? new[]{Key.E} : new Key[0]));
                        return;
                    }
                    foreach (var device in new[]{left,right})
                    using (StateEvent.From(device,out var e))
                    {
                        if (device==right) ((Vector2Control)device["primary2DAxis"]).WriteValueIntoEvent(stick,e);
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
