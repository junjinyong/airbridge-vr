using System.Collections;
using System.Reflection;
using AirBridge.Mission;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.Rendering;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace AirBridge.Tests
{
    public sealed class ChallengeTests
    {
        private FlightMission flight;
        private MountainCourse world;
        private FlightChallenge game;
        private Keyboard keyboard;
        private readonly string testKey = "AirBridge.Test." + System.Guid.NewGuid();
        private InputSettings.BackgroundBehavior background;
        private InputSettings.EditorInputBehaviorInPlayMode routing;
        private FlightQuestPresentation platform;

        [UnitySetUp]
        public IEnumerator Open()
        {
            var settings = InputSystem.settings;
            background = settings.backgroundBehavior;
            routing = settings.editorInputBehaviorInPlayMode;
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            keyboard = InputSystem.AddDevice<Keyboard>();
            yield return SceneManager.LoadSceneAsync("RescueMission");
            yield return null;
            world = Object.FindFirstObjectByType<MountainCourse>();
            flight = world.flight;
            game = flight.Challenge;
            game.Board = new ChallengeLeaderboard(testKey);
            platform = Object.FindFirstObjectByType<FlightQuestPresentation>();
            world.scenario.BeginTutorial();
            yield return null;
        }

        [TearDown]
        public void Close()
        {
            game?.Board.Clear();
            if (keyboard != null) InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.backgroundBehavior = background;
            InputSystem.settings.editorInputBehaviorInPlayMode = routing;
        }

        private void Keys(params Key[] keys) => InputSystem.QueueStateEvent(keyboard,new KeyboardState(keys));

        private void Pose(Vector3 position)
        {
            flight.Body.position = flight.transform.position = position;
            flight.Body.rotation = flight.transform.rotation = Quaternion.identity;
            flight.Body.linearVelocity = flight.Body.angularVelocity = Vector3.zero;
            Physics.SyncTransforms();
        }

        private static IEnumerator Until(System.Func<bool> condition, string message, float seconds=5)
        {
            yield return new WaitUntil(condition,System.TimeSpan.FromSeconds(seconds),()=>Assert.Fail(message));
        }


        [UnityTest]
        public IEnumerator ClearRequiresASeparateMenuChoice()
        {
            world.scenario.StartScenario();
            yield return null;
            var player=Object.FindFirstObjectByType<GroundRescuePlayer>();
            var menu=(AirBridge.UI.PreflightMenu)typeof(GroundRescuePlayer)
                .GetField("preflight",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(player);
            var panel=GameObject.Find("Solgae preflight").transform;
            void Click(int option)
            {
                var row=(RectTransform)panel.Find("Flight desk/Option "+option);
                Assert.True(row.gameObject.activeInHierarchy,"Option "+option);
                Vector3 point=row.TransformPoint(row.rect.center);
                Assert.True(menu.Point(new Ray(point-row.forward,row.forward),out _));
                menu.Select(false,false);
            }
            game.Board.Submit(673);
            Click(2);
            Click(6);
            Assert.That(game.Board.Entry(0),Is.EqualTo(673));
            Click(0);
            Assert.That(game.Board.Entry(0),Is.EqualTo(673));
            Click(3);
            Click(2);
            Click(6);
            Click(1);
            Assert.That(new ChallengeLeaderboard(testKey).Entry(0),Is.EqualTo(-1));
            Click(3);
            Click(1);
            Assert.True(flight.Practicing);
        }

        [UnityTest]
        public IEnumerator TouchSkipsAndResults() => FlyWithDisplay(true);

        [UnityTest]
        public IEnumerator DesktopSkipsAndResults() => FlyWithDisplay(false);

        private IEnumerator FlyWithDisplay(bool quest)
        {
            const string layout="AirBridgeChallengeTouch";
            InputDevice left=null,right=null;
            var eye=quest ? platform.questCamera : platform.desktopCamera;
            var scene=world.gameObject.scene;
            int startFrame=Time.frameCount;
            try
            {
                if (quest)
                {
                    InputSystem.RegisterLayout(@"{""name"":""AirBridgeChallengeTouch"",""extend"":""XRController"",""controls"":[
                      {""name"":""pointerPosition"",""layout"":""Vector3""},{""name"":""pointerRotation"",""layout"":""Quaternion""},
                      {""name"":""secondaryButton"",""layout"":""Button""},{""name"":""primaryButton"",""layout"":""Button""},
                      {""name"":""triggerPressed"",""layout"":""Button""},{""name"":""gripPressed"",""layout"":""Button""},
                      {""name"":""primary2DAxis"",""layout"":""Vector2""}]}");
                    left=InputSystem.AddDevice(layout);
                    right=InputSystem.AddDevice(layout);
                    InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);
                    InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
                    platform.ConfigureForPlatform(true);
                    // Approximate the team's recorded 1920 x 1080 crop, including its off-centre optical axis.
                    eye.ResetProjectionMatrix();
                    eye.aspect=16f/9;
                    eye.fieldOfView=2*Mathf.Atan(540f/1144)*Mathf.Rad2Deg;
                    var projection=eye.projectionMatrix;
                    projection[0,2]=1-978f/960;
                    projection[1,2]=429f/540-1;
                    eye.projectionMatrix=projection;
                }
                world.scenario.StartScenario();
                yield return new WaitForSeconds(.4f);
                Capture(eye,"menu");
                world.scenario.BeginTutorial();
                yield return Until(()=>flight.Training.CanSkip,"Training did not arm");
                yield return new WaitForSeconds(.6f);
                Input(brake:true);
                yield return Until(()=>game.Phase==ChallengePhase.FreeFlight,"Tutorial skip");
                Input();
                yield return new WaitForSeconds(.9f);
                Capture(eye,"free");
                Assert.That(GameObject.Find("Challenge score"),Is.Not.Null);
                Input(climb:1);
                yield return Until(()=>flight.HeightAboveGround>7,"Free flight climb");
                Input();
                yield return new WaitForSeconds(.3f);
                Capture(eye,"gate");
                var controls=(RectTransform)platform.hud.transform.Find("Pilot radio");
                Assert.That(controls.gameObject.activeInHierarchy);
                if (quest)
                {
                    var corners=new Vector3[4];
                    controls.GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        var p=eye.WorldToViewportPoint(corner);
                        Assert.That(p.x,Is.InRange(.01f,.99f));
                        Assert.That(p.y,Is.InRange(.01f,.99f));
                    }
                }
                Input(confirm:true);
                yield return Until(()=>game.Phase==ChallengePhase.Ready,"Free flight skip");
                Input();
                yield return new WaitForSeconds(.6f);
                Assert.That(flight.Body.position,Is.EqualTo(flight.launch.position));
                Assert.False(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson);
                Input(climb:1);
                yield return Until(()=>game.Phase==ChallengePhase.Countdown,"Countdown start");
                Input();
                yield return new WaitForSeconds(.5f);
                Assert.That(flight.Elapsed,Is.Zero);
                Capture(eye,"count");
                yield return Until(()=>game.Phase==ChallengePhase.Run,"GO");
                Input(climb:1);
                yield return Until(()=>flight.HeightAboveGround>4,"No powered climb");
                Input();
                Assert.That(game.Coins.Count,Is.Positive);
                Pose(game.Coins.Positions[6]);
                yield return new WaitForSeconds(.2f);
                Capture(eye,"flight");
                var center=game.Target.Center.position;
                if (quest) eye.transform.localRotation=Quaternion.Euler(34,0,0);
                else flight.GetComponent<FlightInput>().cameraView.AdjustPitch(34);
                Pose(center+new Vector3(0,15,-24));
                yield return new WaitForSeconds(.3f);
                Capture(eye,"target");
                if (quest) eye.transform.localRotation=Quaternion.identity;
                else flight.GetComponent<FlightInput>().cameraView.AdjustPitch(-34);
                Pose(center+Vector3.up*.36f);
                // Exercise alignment around a tie, including the widest valid pilot name.
                game.Board.Submit(904);
                game.Board.NameCurrent("WWWWWWWW");
                game.Board.Submit(879);
                game.Board.NameCurrent("JUN");
                game.Board.Submit(336);
                game.Board.NameCurrent("LEO");
                game.Board.Submit(336);
                game.Board.NameCurrent("KIM");
                Input(climb:-1,precision:true);
                yield return Until(()=>game.Phase==ChallengePhase.Results,"Landing at center");
                Input();
                yield return Until(()=>game.EnteringName,"Top five prompt unavailable",8);
                yield return null; yield return null;
                Capture(eye,"name");
                if (quest)
                {
                    yield return Tap("Q");
                    yield return Tap("2");
                    yield return Tap("Delete");
                    yield return Tap("3");
                    Assert.That(game.PilotName,Is.EqualTo("Q3"));
                    Capture(eye,"typing");
                    yield return Tap("Save");
                }
                else
                {
                    Keys(Key.R);
                    foreach (char c in "r!x") InputSystem.QueueTextEvent(keyboard,c);
                    yield return null; yield return null;
                    Keys(Key.Backspace);
                    yield return null; yield return null;
                    Assert.That(game.PilotName,Is.EqualTo("R"),"R in a name must not restart the flight");
                    Keys();
                    foreach (char c in "www2026z") InputSystem.QueueTextEvent(keyboard,c);
                    yield return null; yield return null;
                    Assert.That(game.PilotName,Is.EqualTo("RWWW2026"));
                    Assert.That(GameObject.Find("Challenge result/Local top five/Pilot 2")
                        .GetComponent<UnityEngine.UI.Text>().text,Is.EqualTo(game.PilotName));
                    Capture(eye,"typing");
                    Keys(Key.Enter);
                    yield return null; yield return null;
                    Keys();
                }
                yield return Until(()=>game.ShowMenu,"Choices unavailable");
                yield return new WaitForSeconds(.2f);
                Assert.That(GameObject.Find("Challenge result"),Is.Not.Null);
                if (quest)
                {
                    var corners=new Vector3[4];
                    GameObject.Find("Challenge result").GetComponent<RectTransform>().GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        var p=eye.WorldToViewportPoint(corner);
                        Assert.That(p.x,Is.InRange(.01f,.99f));
                        Assert.That(p.y,Is.InRange(.01f,.99f));
                    }
                }
                Assert.That(GameObject.Find("Challenge score"),Is.Null);
                var reloaded=new ChallengeLeaderboard(testKey);
                Assert.That(game.Board.CurrentSlot,Is.EqualTo(2));
                Assert.That(reloaded.Entry(2),Is.EqualTo(game.Score.Total));
                Assert.That(reloaded.Name(2),Is.EqualTo(quest ? "Q3" : "RWWW2026"));
                Assert.That(reloaded.Name(4),Is.EqualTo("KIM"));
                Assert.That(GameObject.Find("Pilot keyboard"),Is.Null);
                Assert.That(GameObject.Find("Name entry"),Is.Null);
                Assert.That(GameObject.Find("Challenge result/Local top five/Pilot 2").GetComponent<UnityEngine.UI.Text>().text,
                    Is.EqualTo(game.Board.Name(2)));
                Capture(eye,"complete");
                Input(move:quest ? 1 : -1);
                yield return Until(()=>game.Choice==(quest ? 1 : 2),"Result selection");
                Input();
                yield return null;
                Input(confirm:true);
                yield return null; yield return null;
                Input();
                yield return new WaitForSeconds(.3f);
                Assert.That(game.Phase,Is.EqualTo(quest ? ChallengePhase.FreeFlight : ChallengePhase.Off));
                Assert.That(game.Target.Center.gameObject.activeInHierarchy,Is.False);
                Assert.That(game.Coins.Count+game.Crashes,Is.Zero);
                Assert.That(world.Radio.Caption,Is.Null.Or.Empty);
                Assert.False(world.Guiding || world.Searching || world.loadedParcel.activeSelf || world.firstParcel.activeSelf);
                Assert.That(world.RainIntensity+world.Crosswind,Is.Zero);
                if (!quest)
                {
                    Assert.That(world.scenario.Phase,Is.EqualTo(RescuePhase.ChooseExercise));
                    world.scenario.BeginExercise();
                    yield return null;
                    Assert.That(world.scenario.Phase,Is.EqualTo(RescuePhase.OperatorBriefing));
                }
                Assert.True(Application.isPlaying && scene.isLoaded && scene.handle==world.gameObject.scene.handle && Time.frameCount>startFrame);
            }
            finally
            {
                if (left!=null) InputSystem.RemoveDevice(left);
                if (right!=null) InputSystem.RemoveDevice(right);
                if (quest) InputSystem.RemoveLayout(layout);
            }

            IEnumerator Tap(string label)
            {
                var key=(RectTransform)GameObject.Find("Pilot keyboard/Key "+label).transform;
                Assert.That(key.Find("Letter").GetComponent<UnityEngine.UI.Text>().text,Is.EqualTo(label));
                var point=key.TransformPoint(key.rect.center);
                var space=eye.transform.parent;
                var origin=eye.transform.TransformPoint(.18f,-.23f,.12f);
                foreach (bool click in new[]{false,true,false})
                {
                    using (StateEvent.From(right,out var e))
                    {
                        ((Vector3Control)right["pointerPosition"]).WriteValueIntoEvent(space.InverseTransformPoint(origin),e);
                        ((QuaternionControl)right["pointerRotation"]).WriteValueIntoEvent(
                            Quaternion.LookRotation(space.InverseTransformDirection(point-origin)),e);
                        ((ButtonControl)right["isTracked"]).WriteValueIntoEvent(1f,e);
                        ((IntegerControl)right["trackingState"]).WriteValueIntoEvent(3,e);
                        ((ButtonControl)right["triggerPressed"]).WriteValueIntoEvent(click ? 1f : 0f,e);
                        InputSystem.QueueEvent(e);
                    }
                    yield return null; yield return null;
                }
            }

            void Input(float climb=0,float move=0,bool confirm=false,bool brake=false,bool precision=false)
            {
                if (!quest)
                {
                    var state=new KeyboardState();
                    if (climb!=0) state.Press(climb>0 ? Key.E : Key.Q);
                    if (move!=0) state.Press(move>0 ? Key.D : Key.A);
                    if (brake) state.Press(Key.Space);
                    if (confirm) state.Press(Key.Enter);
                    if (precision) state.Press(Key.LeftShift);
                    InputSystem.QueueStateEvent(keyboard,state);
                    return;
                }
                foreach (var device in new[]{left,right})
                using (StateEvent.From(device,out var e))
                {
                    ((Vector2Control)device["primary2DAxis"]).WriteValueIntoEvent(device==right ? new Vector2(0,climb) : new Vector2(move,0),e);
                    ((ButtonControl)device["primaryButton"]).WriteValueIntoEvent(device==left && confirm ? 1f : 0f,e);
                    ((ButtonControl)device["gripPressed"]).WriteValueIntoEvent((device==right ? brake : precision) ? 1f : 0f,e);
                    InputSystem.QueueEvent(e);
                }
            }
        }

        private void Capture(Camera eye,string stage)
        {
#if UNITY_EDITOR
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(),a=>a=="-challengeCapture")) return;
            bool stereoCanvas=platform.IsQuest;
            const int w=1920,h=1080;
            var dest=RenderTexture.GetTemporary(w,h,24);
            var prev=RenderTexture.active;
            var image=new Texture2D(w,h,TextureFormat.RGB24,false);
            var canvas=platform.hud;
            float distance=canvas.planeDistance;
            var previousTarget=eye.targetTexture;
            try
            {
                eye.targetTexture=dest;
                if (!stereoCanvas)
                {
                    canvas.renderMode=RenderMode.ScreenSpaceCamera;
                    canvas.worldCamera=eye;
                    canvas.planeDistance=1;
                }
                Canvas.ForceUpdateCanvases();
                RenderPipeline.SubmitRenderRequest(eye,new RenderPipeline.StandardRequest{destination=dest});
                RenderTexture.active=dest;
                image.ReadPixels(new Rect(0,0,w,h),0,0);
                image.Apply(false);
                string folder=System.Environment.GetEnvironmentVariable("AIRBRIDGE_CAPTURE_DIR") ?? "Artifacts/Diagnostics/challenge";
                System.IO.Directory.CreateDirectory(folder);
                System.IO.File.WriteAllBytes(folder+(stereoCanvas ? "/touch-" : "/pc-")+stage+".jpg",image.EncodeToJPG(94));
            }
            finally
            {
                if (!stereoCanvas)
                {
                    canvas.planeDistance=distance;
                    canvas.worldCamera=null;
                    canvas.renderMode=RenderMode.ScreenSpaceOverlay;
                }
                eye.targetTexture=previousTarget;
                RenderTexture.active=prev;
                RenderTexture.ReleaseTemporary(dest);
                Object.Destroy(image);
            }
#endif
        }

        private IEnumerator Launch()
        {
            game.StartScore();
            Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson,Is.False);
            yield return null; yield return null;
            Keys(Key.E);
            yield return Until(()=>game.Phase==ChallengePhase.Countdown,"Fresh lift command");
            Keys();
            Assert.That(flight.Elapsed,Is.Zero);
            Assert.That(flight.AwaitingLift);
            yield return Until(()=>game.Phase==ChallengePhase.Run,"Countdown");
            Assert.That(flight.controller.Running);
            Assert.That(world.Guiding,Is.False);
        }

        [UnityTest]
        public IEnumerator FlyCoinTrailWithTheSharedController()
        {
            yield return Launch();
            var input=flight.GetComponent<FlightInput>();
            float oldScale=Time.timeScale;
            try
            {
                // Use the regular thrust, PID, drag, collision and weather loops throughout.
                // Unlike the swept pickup test, never move the body or override velocity.
                input.enabled=false;
                Time.timeScale=4;
                var path=game.Coins.Positions;
                var step=new WaitForFixedUpdate();
                int next=0;
                bool braking=false,descending=false;
                bool rain=false,wind=false,flock=false,wire=false;
                while (game.Phase==ChallengePhase.Run && flight.State==FlightState.Flying && flight.Elapsed<210)
                {
                    Vector3 pos=flight.Body.position;
                    while (next<path.Length && pos.z>=path[next].z-4.5f && Mathf.Abs(pos.y-path[next].y)<2.4f)
                        next++;
                    bool settling=next==path.Length;
                    Vector3 delta=(settling ? game.Target.Center.position+Vector3.up*.1f : path[next])-pos;
                    Vector3 v=flight.Body.linearVelocity;
                    // Brake on final approach, settle over the bullseye, then descend.
                    // Releasing the sticks alone lets the empty aircraft coast past the center.
                    float speed=settling ? 2 : 6.6f;
                    var offset=MountainCourse.Plan(game.Target.Center.position-pos);
                    float drift=MountainCourse.Plan(v).magnitude;
                    if (!descending && next>=path.Length-2)
                    {
                        if (braking && drift<.09f)
                        {
                            descending=offset.magnitude<1.45f;
                            braking=false;
                        }
                        if (!descending && offset.magnitude<=.7f+.2f*drift*drift) braking=true;
                        if (!descending) delta.y=game.Target.Center.position.y+4-pos.y;
                        else delta=game.Target.Center.position+Vector3.up*.1f-pos;
                    }
                    flight.controller.ActiveBrake=braking;
                    if (braking)
                    {
                        flight.controller.Command=Vector3.zero;
                        yield return step;
                        continue;
                    }
                    var desired=Vector3.ClampMagnitude(Vector3.ProjectOnPlane(delta*1.25f-v*.64f,Vector3.up),speed);
                    var local=Quaternion.Inverse(Quaternion.Euler(0,flight.transform.eulerAngles.y,0))*desired;
                    float Axis(float x)=>Mathf.Sign(x)*Mathf.Pow(Mathf.Clamp01(Mathf.Abs(x)/flight.controller.horizontalSpeed),2);
                    float down=descending && flight.HeightAboveGround<3 ? -.47f : -2.3f;
                    float lift=Mathf.Clamp(delta.y,down,2.85f);
                    flight.controller.Command=descending ? Vector3.up*(lift/flight.controller.climbSpeed) :
                        new Vector3(Axis(local.x),lift/flight.controller.climbSpeed,Axis(local.z));
                    rain|=world.RainIntensity>.5f;
                    wind|=world.Crosswind>2;
                    flock|=world.FlockWarningActive;
                    wire|=world.WireWarningActive;
                    yield return step;
                }
                yield return null;
                Assert.That(game.Phase,Is.EqualTo(ChallengePhase.Results),
                    $"{flight.Outcome} at {flight.Body.position}, next token {next}, {game.Coins.Count} collected");
                Assert.That(game.Crashes,Is.Zero);
                Assert.That(game.Coins.Count,Is.GreaterThanOrEqualTo(70));
                Assert.That(rain && wind && flock && wire,$"Weather {rain}/{wind}, warnings {flock}/{wire}");
                Debug.Log($"Challenge simulated run | {game.Score.Coins} coins | {game.Score.Seconds:F1} s | {game.Score.Distance:F2} m | {game.Score.Total} points");
                Assert.That(game.Score.Distance,Is.LessThanOrEqualTo(ChallengeScore.Gold));
            }
            finally
            {
                input.enabled=true;
                Time.timeScale=oldScale;
            }
        }

        [UnityTest]
        public IEnumerator ObserveRouteAndScoreAtTheTarget()
        {
            yield return Launch();
            var pos=game.Coins.Positions;
            Assert.That(pos.Length,Is.EqualTo(100));
            Assert.That(pos[0],Is.EqualTo(flight.launch.position+Vector3.up*3));
            Assert.That(game.Target.Ground.name,Is.EqualTo("Pass relief"));
            for (int i=0;i<pos.Length;i++)
            {
                Assert.That(pos[i].y-flight.heightfield.Sample(pos[i].x,pos[i].z),Is.GreaterThan(2.7f),"Coin "+i);
                if (i>0) Assert.That(Vector3.Distance(pos[i-1],pos[i]),Is.InRange(4.3f,6.3f));
                Pose(pos[i]);
                yield return new WaitForFixedUpdate();
                yield return null;
                Assert.That(flight.State,Is.EqualTo(FlightState.Flying),$"Coin {i} | {flight.Outcome}");
                Assert.That(world.Guiding || world.Searching || world.ReturningToValley || world.valleyMarker.activeSelf,Is.False);
            }
            Assert.That(game.Coins.Count,Is.EqualTo(100));
            Assert.That(game.Coins.Station,Is.EqualTo(4));
            Assert.That(world.Telemetry.Battery,Is.LessThan(1));
            var center=game.Target.Center.position;
            // A safe landing outside the paint does not finish a run or stop its clock.
            Pose(center+Vector3.left*13+Vector3.up*.35f);
            Keys(Key.LeftShift,Key.Q);
            float before=flight.Elapsed;
            yield return new WaitForSeconds(1.8f);
            Assert.That(flight.DestinationContact && flight.controller.Running,Is.True);
            Assert.That(flight.Elapsed,Is.GreaterThan(before+1.5f));
            Keys(Key.E);
            yield return Until(()=>flight.HeightAboveGround>1.2f,"Lift away from missed target");
            Keys();
            Pose(center+Vector3.right*4+Vector3.up*.35f);
            Keys(Key.LeftShift,Key.Q);
            yield return Until(()=>game.Phase==ChallengePhase.Results,"No scoring touchdown: "+flight.Outcome);
            Assert.That(game.Score.Total,Is.EqualTo(930));
            Assert.That(game.Score.Stars,Is.EqualTo(3));
            Assert.That(world.scenario.Phase,Is.EqualTo(RescuePhase.Flying));
            Assert.That(world.DeliveredCount,Is.Zero);
            Assert.That(world.scenario.ResetFlight());
            Assert.That(game.Phase,Is.EqualTo(ChallengePhase.Ready));
            Assert.That(game.Coins.Count+game.Crashes+flight.Elapsed,Is.Zero);
        }

        [UnityTest]
        public IEnumerator RecoverTwiceAndBypassGates()
        {
            for (int i=0;i<5;i++) game.Board.Submit(900);
            yield return Launch();
            var view = flight.GetComponent<FlightInput>().cameraView;
            view.ToggleView();
            Pose(game.Coins.Positions[0]);
            yield return null; yield return null;
            Pose(new Vector3(70,96,-120));
            yield return null; yield return null;
            Assert.That(game.Coins.Station,Is.EqualTo(1));
            Assert.That(world.RainIntensity,Is.Positive);
            int count=game.Coins.Count;
            Assert.That(count,Is.GreaterThan(0).And.LessThan(6));
            for (int i=1;i<=2;i++)
            {
                flight.Fail(FlightFailureCause.Collision,"Test collision");
                Keys(Key.W);
                yield return new WaitForSeconds(1.8f);
                Assert.That(game.Phase,Is.EqualTo(ChallengePhase.Recovery));
                float stopped=flight.Elapsed;
                yield return new WaitForSeconds(.25f);
                Assert.That(flight.Elapsed,Is.EqualTo(stopped));
                Keys();
                yield return Until(()=>game.Phase==ChallengePhase.Run,"No recovery");
                Assert.That(flight.Elapsed,Is.InRange(stopped,stopped+.25f));
                Assert.That(Vector3.Distance(flight.Body.position,game.Coins.Spawn),Is.LessThan(.3f));
                Assert.That(game.Crashes,Is.EqualTo(i));
                Assert.That(view.IsThirdPerson);
                yield return new WaitForSeconds(1.1f);
                Assert.That(game.Coins.Count,Is.EqualTo(count),"Recovery must not award coins");
            }
            Pose(game.Target.Center.position+Vector3.up*.35f);
            Keys(Key.LeftShift,Key.Q);
            yield return Until(()=>game.Phase==ChallengePhase.Results,"Off-route landing");
            Assert.That(game.Score.Penalty,Is.EqualTo(100));
            Assert.That(game.Score.Total,Is.EqualTo(game.Coins.Count*5+400));
            yield return Until(()=>game.ShowMenu,"No name needed outside top five",7);
            Assert.That(game.Board.Rank,Is.EqualTo(6));
            Assert.That(world.scenario.ResetFlight());
            Assert.That(view.IsThirdPerson,Is.False);
        }

        [UnityTest]
        public IEnumerator RecoverFromActualHardTouchdownAndRetry()
        {
            yield return Launch();
            var center=game.Target.Center.position;
            Pose(center+Vector3.up*1.2f);
            flight.Body.linearVelocity=Vector3.down*8;
            yield return Until(()=>game.Phase==ChallengePhase.Recovery,"Hard impact should fail");
            Assert.That(flight.FailureCause,Is.EqualTo(FlightFailureCause.HardLanding));
            yield return Until(()=>game.Phase==ChallengePhase.Run,"Automatic recovery");
            Assert.That(game.Crashes,Is.EqualTo(1));
            yield return new WaitForSeconds(1.15f);
            Assert.That(game.Phase,Is.EqualTo(ChallengePhase.Run));
            Pose(center+Vector3.up*.35f);
            Keys(Key.LeftShift,Key.Q);
            yield return Until(()=>game.EnteringName,"Finish after recovery",10);
            Keys(Key.Enter);
            yield return Until(()=>game.ShowMenu,"Skip empty name");
            Assert.That(game.Board.Name(0),Is.EqualTo("PILOT"));
            Keys();
            yield return null; yield return null;
            Assert.That(game.Score.Penalty,Is.EqualTo(50));
            Keys(Key.Enter);
            yield return Until(()=>game.Phase==ChallengePhase.Ready,"Retry from result");
            Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson,Is.False);
            Assert.That(game.Coins.Count+game.Crashes+flight.Elapsed,Is.Zero);
        }

        [UnityTest]
        public IEnumerator FieldHasClearOpeningsAndApproach()
        {
            game.StartScore();
            yield return null;
            var blocked=new System.Collections.Generic.List<string>();
            foreach (var site in FreeFlightCourse.Sites)
            {
                var point=site.Offset+flight.launch.position;
                // Test the full opening plus a metre for the airframe for 25 m on either side.
                var obstacles=Physics.OverlapBox(point,new Vector3(6,4,25),
                    site.Rotation,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
                foreach (var hit in obstacles) blocked.Add($"{site.Offset} intersects {hit.name}");
            }
            Assert.That(blocked,Is.Empty);
            Vector3 center=game.Target.Center.position;
            var objects=Physics.OverlapSphere(center,ChallengeScore.Radius,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            foreach (var obj in objects)
                Assert.That(obj,Is.EqualTo(game.Target.Ground),$"Target obstructed by {obj.name} at {obj.bounds.center}");
            foreach (var p in game.Coins.Positions)
                foreach (var hit in Physics.OverlapSphere(p,1,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    Assert.Fail($"Coin {p} obstructed by {hit.name}");
        }
        [UnityTest]
        public IEnumerator BothSkipsCancelAndReset()
        {
            yield return Until(()=>flight.Training.CanSkip,"Skip should be available");
            yield return null;
            Keys(Key.Space);
            yield return new WaitForSecondsRealtime(.45f);
            Assert.That(flight.Training.HoldProgress,Is.InRange(.1f,.65f));
            Keys();
            yield return null; yield return null;
            Assert.That(flight.Training.HoldProgress,Is.Zero);
            Keys(Key.Space);
            yield return Until(()=>game.Phase==ChallengePhase.FreeFlight,"No free flight",8);
            Keys();
            yield return new WaitForSecondsRealtime(.6f);
            Assert.That(flight.AwaitingLift && flight.GetComponent<FlightInput>().cameraView.IsThirdPerson);
            Keys(Key.E);
            yield return Until(()=>flight.HeightAboveGround>3,"No climb");
            Keys(Key.Enter);
            yield return new WaitForSecondsRealtime(.35f);
            Assert.That(game.SkipProgress,Is.InRange(.05f,.6f));
            Keys();
            yield return null; yield return null;
            Assert.That(game.SkipProgress,Is.Zero);
            Keys(Key.Enter);
            yield return Until(()=>game.Phase==ChallengePhase.Ready,"Airborne skip");
            Keys();
            Assert.That(flight.GetComponent<FlightInput>().cameraView.IsThirdPerson,Is.False);
            Assert.That(flight.Body.position,Is.EqualTo(flight.launch.position));
            Assert.That(world.Guiding || world.valleyMarker.activeSelf || world.resident.gameObject.activeSelf,Is.False);
            world.scenario.StartScenario();
            yield return null;
            Assert.That(game.Phase,Is.EqualTo(ChallengePhase.Off));
            Assert.That(world.resident.gameObject.activeSelf);
            world.scenario.BeginExercise();
            Assert.That(world.scenario.Phase,Is.EqualTo(RescuePhase.OperatorBriefing));
        }

        [UnityTest]
        public IEnumerator LandLessonThenGatesAndReturn()
        {
            // Exercise the final lesson handoff without replaying 21 spoken drills in every test.
            typeof(PilotTraining).GetMethod("Change",BindingFlags.NonPublic|BindingFlags.Instance)
                .Invoke(flight.Training,new object[]{PadDrill.Settle});
            yield return Until(()=>game.Phase==ChallengePhase.FreeFlight,"Landing handoff",9);
            yield return new WaitForSeconds(.6f);
            var pad=flight.launch.position;
            Assert.That(Vector3.Distance(game.Free.Opening(0).position,pad+new Vector3(0,8,20)),Is.LessThan(.01f));
            var rear=game.Free.Opening(2);
            Assert.That(rear.position.z,Is.LessThan(pad.z-26));
            Assert.That(Mathf.Abs(rear.forward.x),Is.GreaterThan(.99f));
            flight.ReadLaunch(0,false);
            flight.ReadLaunch(1,false);
            yield return new WaitForSeconds(1.7f);
            Assert.That(game.Phase,Is.EqualTo(ChallengePhase.FreeFlight));
            Assert.That(flight.LandingCleared,Is.False);
            Pose(flight.launch.position + Vector3.up*6);
            yield return null;
            Assert.That(game.Passed, Is.Zero);
            for (int i=0;i<4;i++)
            {
                var gate=game.Free.Opening(i%3);
                Vector3 start=gate.position, delta=gate.forward*(i%2==0 ? 4 : -4);
                // Approach from the same side as the previous sample so the test move
                // itself cannot collect the selected gate before we count the crossing.
                if (Vector3.Dot(flight.Body.position-start,delta)>0) delta = -delta;
                Pose(start-delta);
                yield return null;
                int count=game.Passed;
                Pose(start+delta);
                yield return null; yield return null;
                Assert.That(game.Passed,Is.GreaterThan(count));
                yield return new WaitForSeconds(.62f);
                Assert.That(Vector3.Distance(start,gate.position),Is.GreaterThan(1));
            }
            Pose(flight.launch.position);
            yield return Until(()=>game.Phase==ChallengePhase.Ready,"Free landing");
            Assert.That(flight.Elapsed,Is.Zero);
            Assert.That(game.Free.Opening(0).gameObject.activeInHierarchy,Is.False);
        }
    }
}
