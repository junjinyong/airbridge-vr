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
        private InputAction horizontal;
        private InputAction vertical;
        private InputAction reset;

        public void Configure(WorkflowDemoDrone target)
        {
            drone = target;
        }

        private void OnEnable()
        {
            horizontal = new InputAction("DemoMove", InputActionType.Value, expectedControlType: "Vector2");
            horizontal.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            horizontal.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            horizontal.AddBinding("<XRController>{LeftHand}/primary2DAxis");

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
            drone.SetMoveInput(new Vector3(value.x, vertical.ReadValue<float>(), value.y));
        }

        private void OnDisable()
        {
            if (drone != null)
                drone.SetMoveInput(Vector3.zero);
            horizontal?.Dispose();
            vertical?.Dispose();
            reset?.Dispose();
        }
    }
}
