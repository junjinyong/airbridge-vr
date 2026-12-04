using AirBridge.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Unity.XR.CoreUtils;

namespace AirBridge.VR
{
    /// <summary>Desktop mouse/keyboard and Quest Touch share the same nearby interactions.</summary>
    public sealed class GroundRescuePlayer : MonoBehaviour
    {
        private const float DesktopEyeHeight = 1.64f;
        [SerializeField] private RescueScenario scenario;
        [SerializeField] private CharacterController body;
        [SerializeField] private FlightCamera flightView;
        [SerializeField] private FlightQuestPresentation presentation;
        [SerializeField] private FlightInput flightInput;
        private InputAction move, look, turn, interact, confirm, replay, menuDirection;
        private bool walking;
        private float heading, pitch, fall;
        private bool stickTurned;
        private CursorLockMode originalLock;
        private bool originalCursor;
        private bool ownsDesktopCursor;
        private float originalEyeOffset;
        private bool menuAxisHeld;
        private GameObject visibleCarry;

        public TrackedRescueControllers hands;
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
            confirm = Button("Confirm exercise selection", "<Keyboard>/enter", "<XRController>{LeftHand}/primaryButton");
            replay = Button("Repeat exercise", "<Keyboard>/r", "<XRController>{RightHand}/primaryButton");
            menuDirection = new InputAction("Exercise selection", expectedControlType: "Vector2");
            menuDirection.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            menuDirection.AddBinding("<XRController>{RightHand}/primary2DAxis");
        }

        private static InputAction Button(string name, string desktop, string quest)
        {
            var action = new InputAction(name, InputActionType.Button, desktop);
            action.AddBinding(quest);
            return action;
        }

        public void Enter(Vector3 position, float yaw, Vector3? lookAt = null)
        {
            if (!presentation.IsQuest && !ownsDesktopCursor)
            {
                originalLock = Cursor.lockState;
                originalCursor = Cursor.visible;
                ownsDesktopCursor = true;
            }
            if (!walking && presentation.IsQuest)
                originalEyeOffset = presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset;
            walking = true;
            flightInput.enabled = flightView.enabled = false;
            foreach (var renderer in flightView.visual.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.On;
            foreach (var action in new[] { move, look, turn, interact, confirm, replay, menuDirection }) action.Enable();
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
            menuAxisHeld = true;
            if (presentation.IsQuest) presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset = 1.64f;
            else if (Application.isFocused) LockCursor();
            UpdateCamera();
        }

        public void Exit()
        {
            walking = false;
            if (hands) hands.HideRay();
            body.enabled = false;
            foreach (var action in new[] { move, look, turn, interact, confirm, replay, menuDirection }) action.Disable();
            if (visibleCarry) visibleCarry.SetActive(false);
            visibleCarry = null;
            TargetPrompt = null;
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
            if (scenario.Phase == RescuePhase.PilotBriefing)
            {
                if (hands) hands.HideRay();
                if (locked && confirm.WasPressedThisFrame()) scenario.BeginFlight();
                return;
            }
            if (scenario.Phase == RescuePhase.ChooseExercise)
            {
                TargetPrompt = null;
                UpdateMenu(locked);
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
            bool observing = scenario.mountain && scenario.Phase is (RescuePhase.WitnessCollection or RescuePhase.Complete);
            Vector3 local = observing ? Vector3.zero : new Vector3(axes.x, 0, axes.y);
            float yaw = presentation.IsQuest ? Eyes.transform.eulerAngles.y : heading;
            Vector3 motion = Quaternion.Euler(0, yaw, 0) * local * 3f;
            fall = body.isGrounded ? -2 : Mathf.Max(fall - 18 * Time.deltaTime, -16);
            body.Move((motion + Vector3.up * fall) * Time.deltaTime);
            UpdateCamera();

            var ray = new Ray(Eyes.transform.position, Eyes.transform.forward);
            bool useHand = hands && presentation.IsQuest;
            bool hasRay = !useHand || hands.TryAim(out ray);
            float reach = useHand ? 6f : 4f;
            RaycastHit hit = default;
            bool touched = hasRay && Physics.Raycast(ray, out hit, reach, ~0, QueryTriggerInteraction.Collide);
            Transform target = touched ? hit.transform : null;
            TargetPrompt = scenario.PromptFor(target);
            if (useHand && hasRay && !observing) hands.DrawRay(ray, touched ? hit.distance : reach, TargetPrompt != null);
            else if (hands) hands.HideRay();
            if (locked && hasRay && interact.WasPressedThisFrame()) scenario.Interact(target);
            if (scenario.Phase == RescuePhase.Complete)
            {
                if (replay.WasPressedThisFrame()) scenario.BeginExercise();
                else if (confirm.WasPressedThisFrame()) scenario.StartScenario();
            }
        }

        private void UpdateMenu(bool canSelect)
        {
            if (!canSelect) return;
            Vector2 axes = menuDirection.ReadValue<Vector2>();
            if (axes.sqrMagnitude < .16f) menuAxisHeld = false;
            if (!menuAxisHeld && axes.sqrMagnitude > .5f)
            {
                menuAxisHeld = true;
                if (Mathf.Abs(axes.y) > Mathf.Abs(axes.x)) scenario.StepMenu(axes.y > 0 ? -1 : 1, 0);
                else scenario.StepMenu(0, axes.x > 0 ? 1 : -1);
            }
            if (confirm.WasPressedThisFrame()) scenario.BeginExercise();
        }

        private void UpdateCamera()
        {
            var yaw = Quaternion.Euler(0, heading, 0);
            if (presentation.IsQuest)
                presentation.questOrigin.transform.SetPositionAndRotation(transform.position, yaw);
            else
                Eyes.transform.SetPositionAndRotation(transform.position + Vector3.up * DesktopEyeHeight, Quaternion.Euler(pitch, heading, 0));
            GameObject carry = scenario.InHand;
            if (visibleCarry != carry)
            {
                if (visibleCarry) visibleCarry.SetActive(false);
                visibleCarry = carry;
                if (visibleCarry) visibleCarry.SetActive(true);
            }
            if (visibleCarry && hands && presentation.IsQuest && hands.rightModel.gameObject.activeSelf)
                visibleCarry.transform.SetPositionAndRotation(hands.rightModel.position, hands.rightModel.rotation);
            else if (visibleCarry)
                visibleCarry.transform.SetPositionAndRotation(
                    Eyes.transform.TransformPoint(new Vector3(.34f, -.29f, .7f)), Eyes.transform.rotation);
        }

        private static void LockCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        private void RestoreCursor()
        {
            Cursor.lockState = originalLock;
            Cursor.visible = originalCursor;
        }

        private void OnDestroy()
        {
            if (ownsDesktopCursor) RestoreCursor();
            foreach (var action in new[] { move, look, turn, interact, confirm, replay, menuDirection }) action?.Dispose();
        }
    }
}
