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
    public sealed class FlightMissionTests
    {
        [UnitySetUp] public IEnumerator LoadFlight() { yield return SceneManager.LoadSceneAsync("Part2Flight",LoadSceneMode.Single);yield return null; }

        [UnityTest] public IEnumerator KeyboardTakeoffCameraPrecisionAndReset()
        {
            var mission=Object.FindFirstObjectByType<FlightMission>();var view=Object.FindFirstObjectByType<FlightCamera>();
            Assert.That(mission.State,Is.EqualTo(FlightState.Ready));
            Vector3 start=mission.transform.position;
            var background=InputSystem.settings.backgroundBehavior;
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard=InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.Enter));yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));yield return new WaitForSeconds(1.1f);
                Assert.That(mission.State,Is.EqualTo(FlightState.Flying));Assert.That(mission.transform.position.y,Is.GreaterThan(start.y+1));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E,Key.LeftShift));yield return null;
                Assert.That(mission.controller.Command.y,Is.EqualTo(.2f).Within(.01f));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.C));yield return null;yield return null;
                Assert.That(view.IsThirdPerson,Is.True);Assert.That(view.visual.activeSelf,Is.True);
                float elevation=view.Pitch;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.UpArrow));yield return new WaitForSeconds(.2f);
                Assert.That(view.Pitch,Is.GreaterThan(elevation+5));
                float raised=view.Pitch;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.DownArrow));yield return new WaitForSeconds(.2f);
                Assert.That(view.Pitch,Is.LessThan(raised-5));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.W));yield return new WaitForSeconds(1.2f);
                Assert.That(Vector2.Distance(new Vector2(start.x,start.z),new Vector2(mission.transform.position.x,mission.transform.position.z)),Is.GreaterThan(.5f));
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.R));yield return null;yield return null;
                Assert.That(mission.State,Is.EqualTo(FlightState.Ready));Assert.That(Vector3.Distance(mission.transform.position,start),Is.LessThan(.01f));
                Assert.That(mission.Body.linearVelocity.magnitude,Is.LessThan(.01f));Assert.That(mission.Elapsed,Is.EqualTo(0));
                Assert.That(view.IsThirdPerson,Is.True,"Reset preserves selected view.");
            }
            finally {InputSystem.RemoveDevice(keyboard);InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=routing;}
        }

        [UnityTest] public IEnumerator OverflightIsNotArrivalButStablePadContactIs()
        {
            var mission=Object.FindFirstObjectByType<FlightMission>();mission.GetComponent<FlightInput>().enabled=false;mission.BeginFlight();
            Place(mission,mission.destination.position+Vector3.up*5,Vector3.zero);mission.controller.ResetController();
            yield return new WaitForSeconds(.4f);
            Assert.That(mission.State,Is.EqualTo(FlightState.Flying));Assert.That(mission.LandingProgress,Is.EqualTo(0));
            Place(mission,mission.destination.position+Vector3.up*.5f,Vector3.zero);mission.controller.ResetController();mission.controller.Command=Vector3.down*.2f;
            yield return new WaitForSeconds(4);
            Assert.That(mission.State,Is.EqualTo(FlightState.Succeeded));Assert.That(mission.controller.Running,Is.False);
            Assert.That(mission.Distance,Is.LessThan(mission.landingRadius));
            float recorded = mission.Elapsed;
            mission.ResumeAfterDelivery(1);
            mission.controller.Command = Vector3.up;
            yield return new WaitForSeconds(1.2f);
            Assert.That(mission.transform.position.y, Is.GreaterThan(mission.destination.position.y + 1));
            Assert.That(mission.State, Is.EqualTo(FlightState.Succeeded));
            Assert.That(mission.Elapsed, Is.EqualTo(recorded));
        }

        [UnityTest] public IEnumerator HardLandingFailsAndRetryCanTakeOffAgain()
        {
            var mission=Object.FindFirstObjectByType<FlightMission>();mission.GetComponent<FlightInput>().enabled=false;mission.BeginFlight();
            Place(mission,mission.destination.position+Vector3.up*2,Vector3.down*5);mission.controller.Running=false;
            yield return new WaitForSeconds(1);
            Assert.That(mission.State,Is.EqualTo(FlightState.Failed));StringAssert.Contains("Hard landing",mission.Outcome);
            mission.ResetFlight();Assert.That(mission.State,Is.EqualTo(FlightState.Ready));Assert.That(mission.DestinationContact,Is.False);
            mission.BeginFlight();mission.controller.Command=Vector3.up;yield return new WaitForSeconds(1.2f);
            Assert.That(mission.State,Is.EqualTo(FlightState.Flying));Assert.That(mission.transform.position.y,Is.GreaterThan(mission.launch.position.y+1));
        }
        [UnityTest] public IEnumerator IntermediateLandingAndClimbKeepTheSameDeadline()
        {
            var mission = Object.FindFirstObjectByType<FlightMission>();
            mission.GetComponent<FlightInput>().enabled = false;
            mission.BeginFlight();
            mission.controller.Command = Vector3.up;
            yield return new WaitForSeconds(.8f);
            mission.controller.Command = Vector3.down * .4f;
            yield return new WaitForSeconds(4);
            Assert.That(mission.HeightAboveGround, Is.LessThan(.4f));
            float remaining = mission.TimeLeft;
            mission.controller.Command = Vector3.up;
            yield return new WaitForSeconds(1.2f);
            Assert.That(mission.HeightAboveGround, Is.GreaterThan(1));
            Assert.That(mission.TimeLeft, Is.LessThan(remaining));
            Assert.That(mission.RunNumber, Is.EqualTo(1));
            mission.timeLimitSeconds = mission.Elapsed + .1f;
            yield return new WaitForSeconds(.2f);
            Assert.That(mission.State, Is.EqualTo(FlightState.Failed));
            StringAssert.Contains("expired", mission.Outcome);
            mission.ResetFlight();
            Assert.That(mission.TimeLeft, Is.EqualTo(mission.timeLimitSeconds));
        }

        private static void Place(FlightMission mission,Vector3 position,Vector3 velocity)
        {
            var body=mission.Body;body.isKinematic=true;mission.transform.SetPositionAndRotation(position,Quaternion.identity);
            body.position=position;body.rotation=Quaternion.identity;Physics.SyncTransforms();body.isKinematic=false;body.linearVelocity=velocity;body.angularVelocity=Vector3.zero;
        }
    }
}
