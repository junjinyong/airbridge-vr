using System.Collections;
using System.Collections.Generic;
using AirBridge.Mission;
using AirBridge.VR;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.Layouts;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using TouchController=UnityEngine.XR.OpenXR.Features.Interactions.OculusTouchControllerProfile.OculusTouchController;

namespace AirBridge.Tests
{
    public sealed class FlightQuestTests
    {
        [UnitySetUp] public IEnumerator LoadFlight() { yield return SceneManager.LoadSceneAsync("Part2Flight",LoadSceneMode.Single);yield return null; }

        [UnityTest] public IEnumerator TouchStartsSteersBrakesChangesViewAndRetries()
        {
            var mission=Object.FindFirstObjectByType<FlightMission>();
            var view=Object.FindFirstObjectByType<FlightCamera>();
            var background=InputSystem.settings.backgroundBehavior;
            var routing=InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode=InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            const string layout="AirBridgeFlightTestTouch";
            InputSystem.RegisterLayout<TouchController>(name:layout,matches:new InputDeviceMatcher().WithInterface("XRInputV1").WithProduct("AirBridgeFlightTouch(Left|Right)"));
            TouchController left=null,right=null;
            try
            {
                left=(TouchController)InputSystem.AddDevice(Description("Left"));right=(TouchController)InputSystem.AddDevice(Description("Right"));
                InputSystem.SetDeviceUsage(left,CommonUsages.LeftHand);InputSystem.SetDeviceUsage(right,CommonUsages.RightHand);
                Press(left.primaryButton,true);yield return null;yield return null;
                Assert.That(mission.State,Is.EqualTo(FlightState.Flying),"Left X starts the mission.");
                Press(left.primaryButton,false);
                InputSystem.QueueDeltaStateEvent(right.thumbstick,Vector2.up);yield return new WaitForSeconds(1.1f);
                Assert.That(mission.transform.position.y,Is.GreaterThan(mission.launch.position.y+1));
                InputSystem.QueueDeltaStateEvent(left.thumbstick,Vector2.up);
                InputSystem.QueueDeltaStateEvent(right.thumbstick,Vector2.one);yield return null;yield return null;
                Assert.That(mission.controller.Command.z,Is.EqualTo(1).Within(.01f));
                Assert.That(mission.controller.Command.y,Is.EqualTo(1).Within(.01f));
                Assert.That(mission.controller.YawCommand,Is.EqualTo(1).Within(.01f));
                Press(left.gripPressed,true);yield return null;yield return null;
                Assert.That(mission.controller.Command.z,Is.EqualTo(.2f).Within(.01f));
                Assert.That(mission.controller.YawCommand,Is.EqualTo(.2f).Within(.01f));
                Assert.That(mission.controller.ActiveBrake,Is.False,"Left grip is precision only.");
                Press(right.gripPressed,true);yield return null;yield return null;
                Assert.That(mission.controller.Command,Is.EqualTo(Vector3.zero),"Right grip commands hover/braking.");
                Assert.That(mission.controller.ActiveBrake,Is.True);
                Press(right.secondaryButton,true);yield return null;yield return null;
                Assert.That(view.IsThirdPerson,Is.True);
                yield return null;Assert.That(view.IsThirdPerson,Is.True,"Holding B toggles only once.");
                Press(right.primaryButton,true);yield return null;yield return null;
                Assert.That(mission.State,Is.EqualTo(FlightState.Ready));
                Assert.That(mission.controller.ActiveBrake,Is.False);
                Assert.That(Vector3.Distance(mission.transform.position,mission.launch.position),Is.LessThan(.01f));
            }
            finally
            {
                string leftLayout=left?.layout,rightLayout=right?.layout;
                if(left!=null)InputSystem.RemoveDevice(left);if(right!=null)InputSystem.RemoveDevice(right);
                if(leftLayout!=null)InputSystem.RemoveLayout(leftLayout);if(rightLayout!=null)InputSystem.RemoveLayout(rightLayout);
                InputSystem.RemoveLayout(layout);InputSystem.settings.backgroundBehavior=background;InputSystem.settings.editorInputBehaviorInPlayMode=routing;
            }
        }

        [UnityTest] public IEnumerator QuestPresentationPreservesTrackedPoseAndStabilizesHorizon()
        {
            var view=Object.FindFirstObjectByType<FlightCamera>();
            var presentation=view.GetComponent<FlightQuestPresentation>();
            Assert.That(presentation.IsQuest,Is.False);Assert.That(presentation.desktopCamera.enabled,Is.True);
            Assert.That(presentation.questCamera.transform.localPosition.sqrMagnitude,Is.LessThan(.0001f),"The authored HMD must not inherit the desktop camera's world position.");
            presentation.questCamera.GetComponent<TrackedPoseDriver>().enabled=false;
            presentation.ConfigureForPlatform(true);yield return null;
            Assert.That(presentation.desktopCamera.enabled,Is.False);Assert.That(presentation.hud.renderMode,Is.EqualTo(RenderMode.WorldSpace));
            Assert.That(presentation.hud.transform.parent,Is.EqualTo(presentation.questCamera.transform));
            var head=presentation.questCamera.transform;
            var localPosition=new Vector3(.15f,.08f,.12f);var localRotation=Quaternion.Euler(-20,35,8);
            head.SetLocalPositionAndRotation(localPosition,localRotation);
            var aircraftRotation=Quaternion.Euler(16,42,12);
            view.aircraft.rotation=aircraftRotation;
            view.aircraft.GetComponent<Rigidbody>().rotation=aircraftRotation;
            Physics.SyncTransforms();view.AdjustPitch(30);
            // Sample after physics and the follower's LateUpdate, including tilted ground spawns.
            yield return new WaitForFixedUpdate();yield return null;
            Assert.That(Quaternion.Angle(view.questOrigin.rotation,Quaternion.Euler(0,view.aircraft.eulerAngles.y,0)),Is.LessThan(.01f));
            var first=view.questOrigin.position;view.ToggleView();yield return null;
            Assert.That(Vector3.Distance(first,view.questOrigin.position),Is.GreaterThan(2));
            Assert.That(Vector3.Distance(head.localPosition,localPosition),Is.LessThan(.001f));
            Assert.That(Quaternion.Angle(head.localRotation,localRotation),Is.LessThan(.01f));
            presentation.ConfigureForPlatform(false);yield return null;
            Assert.That(presentation.desktopCamera.enabled,Is.True);Assert.That(presentation.questOrigin.activeSelf,Is.False);
            Assert.That(presentation.hud.renderMode,Is.EqualTo(RenderMode.ScreenSpaceOverlay));
        }

        private static void Press(ButtonControl button,bool pressed)
        {
            using(StateEvent.From(button.device,out var e)){button.WriteValueIntoEvent(pressed?1f:0f,e);InputSystem.QueueEvent(e);}
        }
        private static InputDeviceDescription Description(string hand)
        {
            var descriptor=new XRDeviceDescriptor {inputFeatures=new List<XRFeatureDescriptor> {
                new XRFeatureDescriptor {name="thumbstick",featureType=FeatureType.Axis2D},
                new XRFeatureDescriptor {name="primaryButton",featureType=FeatureType.Binary},
                new XRFeatureDescriptor {name="secondaryButton",featureType=FeatureType.Binary},
                new XRFeatureDescriptor {name="gripPressed",featureType=FeatureType.Binary}
            }};
            return new InputDeviceDescription {interfaceName="XRInputV1",manufacturer="AirBridgeTest",product="AirBridgeFlightTouch"+hand,capabilities=descriptor.ToJson()};
        }
    }
}
