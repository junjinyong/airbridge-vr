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
        private InputAction look, freeLook, roll, centerView, orbitModifier;
        private bool stickReserved;
        public Vector2 MoveStick => enabled && move != null ? Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1) : Vector2.zero;
        public Vector2 PilotStick => enabled && yaw != null ? new Vector2(yaw.ReadValue<float>(), height.ReadValue<float>()) : Vector2.zero;
        public bool Braking => enabled && brake != null && brake.IsPressed();
        public bool Precision => enabled && precision != null && precision.IsPressed();
        public bool ViewHeld => enabled && view != null && view.IsPressed();
        private InputAction radioTrigger, repeatOrder, requestHint;
        private float triggerDownAt = -1f;
        private bool hintSent;
        private bool startRequested,resetRequested,viewRequested;
        private float keyDirection;
        private double turnStarted;
        public float RadioHold => triggerDownAt < 0f ? 0f : Mathf.Clamp01((Time.unscaledTime-triggerDownAt)/.7f);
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
            look=new InputAction("Flight free look",InputActionType.Value,"<Mouse>/delta",expectedControlType:"Vector2");
            freeLook=new InputAction("Hold flight free look",InputActionType.Button,"<Mouse>/rightButton");
            roll=Axis("Flight view roll","<Keyboard>/z","<Keyboard>/x");
            centerView=new InputAction("Center flight view",InputActionType.Button,"<Keyboard>/v");
            orbitModifier=new InputAction("Chase orbit",InputActionType.Button,"<XRController>{LeftHand}/triggerPressed");
            precision=Button("FlightPrecision","<Keyboard>/leftShift","<XRController>{LeftHand}/gripPressed");
            brake=Button("FlightBrake","<Keyboard>/space","<XRController>{RightHand}/gripPressed");
            start=Button("FlightStart","<Keyboard>/enter","<XRController>{LeftHand}/primaryButton");
            if (!rescueScenario || !rescueScenario.mountain)
            {
                reset=Button("FlightReset","<Keyboard>/r","<XRController>{RightHand}/primaryButton");
                reset.performed+=_=>resetRequested=true;
                reset.Enable();
            }
            view=Button("FlightView","<Keyboard>/c","<XRController>{RightHand}/secondaryButton");
            radioTrigger = new InputAction("Flight radio", InputActionType.Button, "<XRController>{RightHand}/triggerPressed");
            repeatOrder = new InputAction("Replay flight order", InputActionType.Button, "<Keyboard>/t");
            requestHint = new InputAction("Request flight hint", InputActionType.Button, "<Keyboard>/g");
            start.performed+=_=>startRequested=true;view.performed+=_=>viewRequested=true;
            foreach(var action in new[]{move,height,yaw,pitch,look,freeLook,roll,centerView,orbitModifier,precision,brake,start,view,radioTrigger,repeatOrder,requestHint})action.Enable();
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
                keyDirection = 0;
                resetRequested=false;startRequested=false;
                if (rescueScenario == null || !rescueScenario.ResetFlight())
                {
                    mission.ResetFlight();
                    cameraView.ResetLook();
                }
                return;
            }
            if(startRequested)
            {
                startRequested=false;
                if (rescueScenario && rescueScenario.TryReleaseFirstKit()) return;
                mission.BeginFlight();
            }
            ReadRadio();
            if (!cameraView.UsesHeadTracking) ReadDesktopLook();
            ReadChaseStick();
            bool braking=brake.IsPressed();
            float lift=braking || stickReserved ? 0f : height.ReadValue<float>();
            Vector2 horizontal=Vector2.ClampMagnitude(move.ReadValue<Vector2>(),1);
            float scale=precision.IsPressed()?0.2f:1f;
            mission.ResumeAfterDelivery(lift);
            mission.controller.Command=mission.CanPilot && !braking?new Vector3(horizontal.x,lift,horizontal.y)*scale:Vector3.zero;
            mission.controller.YawCommand = ReadTurn() * scale;
        }

        private void ReadChaseStick()
        {
            bool orbit = cameraView.UsesHeadTracking && cameraView.IsThirdPerson && orbitModifier.IsPressed();
            if (orbit)
            {
                stickReserved = true;
                // Keep gravity vertical in VR. Only move the observer's position.
                cameraView.AdjustPitch(-PilotStick.y * 35f * Time.deltaTime);
            }
            // Releasing the modifier or switching to first person mid-gesture must
            // not turn the remainder of the gesture into a climb, yaw or relaunch.
            else if (stickReserved && PilotStick == Vector2.zero) stickReserved = false;
        }

        // Shape the requested rate, never the PID response or the camera pose.
        private float ReadTurn()
        {
            float input = mission.CanPilot && !stickReserved ? yaw.ReadValue<float>() : 0f;
            bool gentle = rescueScenario && rescueScenario.Options.GentleTurn;
            if (!gentle || input == 0f)
            {
                keyDirection = 0;
                return input;
            }
            if (yaw.activeControl?.device is not Keyboard)
            {
                keyDirection = 0;
                // Gentle softens small stick movements after the existing deadzone.
                return input * Mathf.Lerp(.8f, 1f, Mathf.Abs(input));
            }
            if (input != keyDirection)
            {
                keyDirection = input;
                turnStarted = Time.timeAsDouble;
            }
            float held = (float)(Time.timeAsDouble - turnStarted);
            return input * Mathf.SmoothStep(.35f, 1f, held / .24f);
        }

        private void ReadDesktopLook()
        {
            if (centerView.WasPressedThisFrame())
            {
                cameraView.ResetDesktopLook();
                return;
            }
            const float mouseDegreesPerPixel = .18f;
            float step = 60f * Time.deltaTime;
            Vector2 delta = freeLook.IsPressed() ? look.ReadValue<Vector2>() * mouseDegreesPerPixel : Vector2.zero;
            cameraView.AdjustDesktopLook(delta.x,-delta.y,roll.ReadValue<float>() * step,pitch.ReadValue<float>() * step);
        }

        private void ReadRadio()
        {
            var radio = rescueScenario ? rescueScenario.mountain?.Radio : null;
            if (mission.Practicing || !radio || mission.State != FlightState.Flying || !mission.controller.Running)
            {
                triggerDownAt = -1f;
                return;
            }
            if (repeatOrder.WasPressedThisFrame()) radio.ReplayOrder();
            if (requestHint.WasPressedThisFrame()) radio.RequestHint();
            if (radioTrigger.WasPressedThisFrame())
            {
                triggerDownAt = Time.unscaledTime;
                hintSent = false;
            }
            if (triggerDownAt < 0f) return;
            if (RadioHold >= 1f && !hintSent)
            {
                radio.RequestHint();
                hintSent = true;
            }
            if (radioTrigger.WasReleasedThisFrame())
            {
                if (!hintSent) radio.ReplayOrder();
                triggerDownAt = -1f;
            }
        }
        private void OnDisable()
        {
            keyDirection = 0;
            stickReserved = false;
            foreach(var a in new[]{move,height,yaw,pitch,look,freeLook,roll,centerView,orbitModifier,precision,brake,start,reset,view,radioTrigger,repeatOrder,requestHint})a?.Dispose();
            reset=null;
            triggerDownAt = -1f;
            startRequested=resetRequested=viewRequested=false;
            if(mission!=null && mission.controller!=null){mission.controller.Command=Vector3.zero;mission.controller.YawCommand=0;}
        }
    }
}
