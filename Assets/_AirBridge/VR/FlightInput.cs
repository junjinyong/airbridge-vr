using AirBridge.Mission;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirBridge.VR
{
    /// <summary>PC and Touch supply commands to one physical controller. No focus-routing override.</summary>
    [DefaultExecutionOrder(-30)]
    public sealed class FlightInput : MonoBehaviour
    {
        public FlightMission mission;
        public FlightCamera cameraView;
        public RescueScenario rescueScenario;
        private InputAction move,height,yaw,pitch,precision,brake,start,reset,view;
        public Vector2 MoveStick => enabled && move != null ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1) : Vector2.zero;
        public Vector2 PilotStick => enabled && yaw != null ? new Vector2(yaw.ReadValue<float>(), height.ReadValue<float>()) : Vector2.zero;
        public bool Braking => enabled && brake != null && brake.IsPressed();
        public bool Precision => enabled && precision != null && precision.IsPressed();
        public bool ViewHeld => enabled && view != null && view.IsPressed();
        private bool startRequested,resetRequested,viewRequested;
        private void OnEnable()
        {
            move=new InputAction("FlightMove",InputActionType.Value,expectedControlType:"Vector2");
            move.AddCompositeBinding("2DVector").With("Up","<Keyboard>/w").With("Down","<Keyboard>/s").With("Left","<Keyboard>/a").With("Right","<Keyboard>/d");
            move.AddBinding("<XRController>{LeftHand}/primary2DAxis").WithProcessor("stickDeadzone(min=0.2,max=0.95)");
            height=Axis("FlightHeight","<Keyboard>/q","<Keyboard>/e");
            height.AddBinding("<XRController>{RightHand}/primary2DAxis/y").WithProcessor("axisDeadzone(min=0.2,max=0.95)");
            yaw=Axis("FlightYaw","<Keyboard>/leftArrow","<Keyboard>/rightArrow");
            yaw.AddBinding("<XRController>{RightHand}/primary2DAxis/x").WithProcessor("axisDeadzone(min=0.2,max=0.95)");
            pitch=Axis("FlightPitch","<Keyboard>/upArrow","<Keyboard>/downArrow");
            precision=Button("FlightPrecision","<Keyboard>/leftShift","<XRController>{LeftHand}/gripPressed");
            brake=Button("FlightBrake","<Keyboard>/space","<XRController>{RightHand}/gripPressed");
            start=Button("FlightStart","<Keyboard>/enter","<XRController>{LeftHand}/primaryButton");
            reset=Button("FlightReset","<Keyboard>/r","<XRController>{RightHand}/primaryButton");
            view=Button("FlightView","<Keyboard>/c","<XRController>{RightHand}/secondaryButton");
            start.performed+=_=>startRequested=true;reset.performed+=_=>resetRequested=true;view.performed+=_=>viewRequested=true;
            foreach(var action in new[]{move,height,yaw,pitch,precision,brake,start,reset,view})action.Enable();
        }
        private static InputAction Axis(string name,string negative,string positive)
        {
            var a=new InputAction(name,InputActionType.Value,expectedControlType:"Axis");
            a.AddCompositeBinding("1DAxis").With("Negative",negative).With("Positive",positive);return a;
        }
        private static InputAction Button(string name,string keyboard,string xr)
        { var a=new InputAction(name,InputActionType.Button);a.AddBinding(keyboard);a.AddBinding(xr);return a; }
        private void Update()
        {
            if(viewRequested){ viewRequested=false;cameraView.ToggleView(); }
            if(resetRequested)
            {
                resetRequested=false;startRequested=false;
                if (rescueScenario == null || !rescueScenario.ResetFlight())
                {
                    mission.ResetFlight();
                    cameraView.ResetLook();
                }
                return;
            }
            if(startRequested){startRequested=false;mission.BeginFlight();}
            cameraView.AdjustPitch(pitch.ReadValue<float>()*60*Time.deltaTime);
            Vector2 horizontal=Vector2.ClampMagnitude(move.ReadValue<Vector2>(),1);
            float scale=precision.IsPressed()?0.2f:1f;
            mission.ResumeAfterDelivery(brake.IsPressed() ? 0 : height.ReadValue<float>());
            mission.controller.Command=mission.CanPilot && !brake.IsPressed()?new Vector3(horizontal.x,height.ReadValue<float>(),horizontal.y)*scale:Vector3.zero;
            mission.controller.YawCommand=mission.CanPilot?yaw.ReadValue<float>()*scale:0;
        }
        private void OnDisable()
        {
            foreach(var a in new[]{move,height,yaw,pitch,precision,brake,start,reset,view})a?.Dispose();
            startRequested=resetRequested=viewRequested=false;
            if(mission!=null && mission.controller!=null){mission.controller.Command=Vector3.zero;mission.controller.YawCommand=0;}
        }
    }
}
