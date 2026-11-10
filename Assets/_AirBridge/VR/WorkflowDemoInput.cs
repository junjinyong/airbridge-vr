using AirBridge.Drone;
using UnityEngine;
using UnityEngine.InputSystem;

namespace AirBridge.VR
{
    /// <summary>PC and OpenXR controller bindings drive the same demo movement component.</summary>
    [DefaultExecutionOrder(-10)]
    public sealed class WorkflowDemoInput : MonoBehaviour
    {
        [SerializeField] private WorkflowDemoDrone drone;
        [SerializeField] private bool surveyControls;
        private InputAction horizontal;
        private InputAction vertical;
        private InputAction reset;
        private InputAction yaw;

        public void Configure(WorkflowDemoDrone target)
        {
            drone = target;
        }

        /// <summary>Scene setup before Play: WASD movement and separate left/right arrow yaw.</summary>
        public void ConfigureSurveyControls(WorkflowDemoDrone target)
        {
            drone = target;
            surveyControls = true;
        }

        private void OnEnable()
        {
            horizontal = new InputAction("DemoMove", InputActionType.Value, expectedControlType: "Vector2");
            horizontal.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            if (surveyControls)
            {
                yaw = new InputAction("SurveyYaw", InputActionType.Value, expectedControlType: "Axis");
                yaw.AddCompositeBinding("1DAxis")
                    .With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
                yaw.AddBinding("<XRController>{RightHand}/primary2DAxis/x")
                    .WithProcessor("axisDeadzone(min=0.2,max=0.95)");
                yaw.Enable();
            }
            else
            {
                horizontal.AddCompositeBinding("2DVector")
                    .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                    .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            }
            horizontal.AddBinding("<XRController>{LeftHand}/primary2DAxis");
            if (drone != null)
                drone.SetHeadingRelativeMovement(surveyControls);

            vertical = new InputAction("DemoHeight", InputActionType.Value, expectedControlType: "Axis");
            vertical.AddCompositeBinding("1DAxis")
                .With("Negative", "<Keyboard>/q").With("Positive", "<Keyboard>/e");
            vertical.AddBinding("<XRController>{RightHand}/primary2DAxis/y");

            reset = new InputAction("DemoReset", InputActionType.Button);
            reset.AddBinding("<Keyboard>/r");
            reset.AddBinding("<XRController>{RightHand}/primaryButton");
            horizontal.Enable();
            vertical.Enable();
            reset.Enable();
        }

        private void Update()
        {
            if (drone == null)
                return;

            if (reset.WasPressedThisFrame())
            {
                drone.ResetPosition();
                return;
            }

            Vector2 value = horizontal.ReadValue<Vector2>();
            drone.SetYawInput(yaw?.ReadValue<float>() ?? 0f);
            drone.SetMoveInput(new Vector3(value.x, vertical.ReadValue<float>(), value.y));
        }

        private void OnDisable()
        {
            if (drone != null)
            {
                drone.SetMoveInput(Vector3.zero);
                drone.SetYawInput(0f);
            }
            horizontal?.Dispose();
            vertical?.Dispose();
            reset?.Dispose();
            yaw?.Dispose();
            yaw = null;
        }
    }
}
