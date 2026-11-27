using AirBridge.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Unity.XR.CoreUtils;

namespace AirBridge.VR
{
    /// <summary>Desktop mouse/keyboard and Quest gaze/Touch share the same nearby interactions.</summary>
    public sealed class GroundRescuePlayer : MonoBehaviour
    {
        private const float DesktopEyeHeight = 1.64f;
        [SerializeField] private RescueScenario scenario;
        [SerializeField] private CharacterController body;
        [SerializeField] private FlightCamera flightView;
        [SerializeField] private FlightQuestPresentation presentation;
        [SerializeField] private FlightInput flightInput;
        [SerializeField] private Transform carriedVisual;
        private InputAction move, look, turn, interact, confirm, replay;
        private bool walking;
        private float heading, pitch, fall;
        private bool stickTurned;
        private CursorLockMode originalLock;
        private bool originalCursor;
        private float originalEyeOffset;

        public string TargetPrompt { get; private set; }
        private Camera Eyes => presentation.IsQuest ? presentation.questCamera : presentation.desktopCamera;

        private void Awake()
        {
            move = new InputAction("Ground movement", expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<XRController>{LeftHand}/primary2DAxis").WithProcessor("stickDeadzone(min=0.2,max=0.95)");
            look = new InputAction("Look around", binding: "<Mouse>/delta");
            turn = new InputAction("Snap turn", binding: "<XRController>{RightHand}/primary2DAxis/x");
            interact = Button("Select object", "<Mouse>/leftButton", "<XRController>{RightHand}/triggerPressed");
            confirm = Button("Launch loaded drone", "<Keyboard>/enter", "<XRController>{LeftHand}/primaryButton");
            replay = Button("Repeat exercise", "<Keyboard>/r", "<XRController>{RightHand}/primaryButton");
        }

        private static InputAction Button(string name, string desktop, string quest)
        {
            var action = new InputAction(name, InputActionType.Button, desktop);
            action.AddBinding(quest);
            return action;
        }

        public void Enter(Vector3 position, float yaw, Vector3? lookAt = null)
        {
            if (!walking)
            {
                originalLock = Cursor.lockState;
                originalCursor = Cursor.visible;
                if (presentation.IsQuest)
                    originalEyeOffset = presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset;
            }
            walking = true;
            flightInput.enabled = flightView.enabled = false;
            foreach (var renderer in flightView.visual.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.On;
            foreach (var action in new[] { move, look, turn, interact, confirm, replay }) action.Enable();
            heading = yaw;
            pitch = 0;
            if (lookAt is Vector3 target && !presentation.IsQuest)
            {
                Vector3 direction = target - (position + Vector3.up * DesktopEyeHeight);
                float horizontal = Vector3.ProjectOnPlane(direction, Vector3.up).magnitude;
                pitch = Mathf.Clamp(-Mathf.Atan2(direction.y, horizontal) * Mathf.Rad2Deg, -72, 72);
            }
            fall = 0;
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
            stickTurned = false;
            if (presentation.IsQuest) presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset = 1.64f;
            else if (Application.isFocused) LockCursor();
            UpdateCamera();
        }

        public void Exit()
        {
            walking = false;
            body.enabled = false;
            foreach (var action in new[] { move, look, turn, interact, confirm, replay }) action.Disable();
            carriedVisual.gameObject.SetActive(false);
            TargetPrompt = null;
            RestoreCursor();
            if (presentation.IsQuest) presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset = originalEyeOffset;
            flightView.enabled = flightInput.enabled = true;
            flightView.ResetLook();
        }

        private void Update()
        {
            if (!walking) return;
            bool locked = presentation.IsQuest || Cursor.lockState == CursorLockMode.Locked;
            if (!presentation.IsQuest && !locked && interact.WasPressedThisFrame() && Application.isFocused)
            {
                LockCursor();
                return;
            }

            if (presentation.IsQuest)
            {
                float axis = turn.ReadValue<float>();
                if (!stickTurned && Mathf.Abs(axis) > .7f) { heading += 30 * Mathf.Sign(axis); stickTurned = true; }
                else if (Mathf.Abs(axis) < .3f) stickTurned = false;
            }
            else if (locked)
            {
                var delta = look.ReadValue<Vector2>();
                heading += delta.x * .13f;
                pitch = Mathf.Clamp(pitch - delta.y * .13f, -72, 72);
            }

            Vector2 axes = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            Vector3 local = new Vector3(axes.x, 0, axes.y);
            float yaw = presentation.IsQuest ? Eyes.transform.eulerAngles.y : heading;
            Vector3 motion = Quaternion.Euler(0, yaw, 0) * local * 3f;
            fall = body.isGrounded ? -2 : Mathf.Max(fall - 18 * Time.deltaTime, -16);
            body.Move((motion + Vector3.up * fall) * Time.deltaTime);
            UpdateCamera();

            var ray = new Ray(Eyes.transform.position, Eyes.transform.forward);
            Transform target = Physics.Raycast(ray, out var hit, 4f, ~0, QueryTriggerInteraction.Collide)
                ? hit.transform : null;
            TargetPrompt = scenario.PromptFor(target);
            if (locked && interact.WasPressedThisFrame()) scenario.Interact(target);
            if (confirm.WasPressedThisFrame()) scenario.BeginFlight();
            if (scenario.Phase == RescuePhase.Complete && replay.WasPressedThisFrame()) scenario.StartScenario();
        }

        private void UpdateCamera()
        {
            var yaw = Quaternion.Euler(0, heading, 0);
            if (presentation.IsQuest)
                presentation.questOrigin.transform.SetPositionAndRotation(transform.position, yaw);
            else
                Eyes.transform.SetPositionAndRotation(transform.position + Vector3.up * DesktopEyeHeight, Quaternion.Euler(pitch, heading, 0));
            carriedVisual.SetPositionAndRotation(Eyes.transform.TransformPoint(new Vector3(.34f, -.29f, .7f)), Eyes.transform.rotation);
            carriedVisual.gameObject.SetActive(scenario.CarryingAed);
        }

        private static void LockCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        private void RestoreCursor()
        {
            if (presentation.IsQuest) return;
            Cursor.lockState = originalLock;
            Cursor.visible = originalCursor;
        }

        private void OnDestroy()
        {
            if (walking) RestoreCursor();
            foreach (var action in new[] { move, look, turn, interact, confirm, replay }) action?.Dispose();
        }
    }
}
