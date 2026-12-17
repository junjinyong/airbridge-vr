using System.Collections.Generic;
using AirBridge.Mission;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.Rendering;
using UnityEngine.XR;
using Unity.XR.CoreUtils;

namespace AirBridge.VR
{
    /// <summary>Desktop mouse/keyboard and Quest Touch share the same nearby interactions.</summary>
    public sealed class GroundRescuePlayer : MonoBehaviour
    {
        private const float DesktopEyeHeight = 1.64f;
        private const float FullResetHoldSeconds = 1.2f;
        private const float DispatchSkipSeconds = 1.5f;
        [SerializeField] private RescueScenario scenario;
        [SerializeField] private CharacterController body;
        [SerializeField] private FlightCamera flightView;
        [SerializeField] private FlightQuestPresentation presentation;
        [SerializeField] private FlightInput flightInput;
        private InputAction move, look, turn, interact, confirm, replay, menuDirection, skipDispatch;
        private AirBridge.UI.PreflightMenu preflight;
        private bool lookingAroundMenu;
        private bool walking;
        private float heading, pitch, fall;
        private bool stickTurned;
        private CursorLockMode originalLock;
        private bool originalCursor;
        private bool ownsDesktopCursor;
        private float originalEyeOffset;
        private float eyeHeight = DesktopEyeHeight;
        private Vector3 trackingOffset;
        private bool awaitingHead;
        private int alignAfterFrame;
        private readonly List<XRInputSubsystem> trackingSubsystems = new();
        private readonly RescuePickupOutline pickupOutline = new();
        private readonly RaycastHit[] aimHits = new RaycastHit[8];
        private float entryYaw;
        private bool menuAxisHeld;
        private GameObject visibleCarry;
        private Pose lastHandsetPose;
        private float handsetTrackedAt = -1f;
        private float handsetRecoveryUntil;
        private bool handsetTrackingLost;
        private float resetPressedAt = -1f;
        private float skipPressedAt = -1f;
        internal float DispatchSkipProgress => skipPressedAt < 0f || scenario.Phase != RescuePhase.ListenToReport
            ? 0f : Mathf.Clamp01((Time.unscaledTime - skipPressedAt) / DispatchSkipSeconds);
        private RescuePhase resetPressPhase;

        public TrackedRescueControllers hands;
        public AirBridge.UI.PilotStationLink StationLink { private get; set; }
        public string TargetPrompt { get; private set; }
        internal Transform AircraftVisual => flightView.visual.transform;
        internal string TargetSupplyPurpose { get; private set; }
        internal bool EditingSettings => preflight?.EditingSettings == true;
        internal Transform PilotEye => Eyes.transform;
        internal void RecoverTraining() => StationLink.RecoverTraining();
        internal void EndTraining() => StationLink.FinishTraining();
        public bool Connecting => StationLink && StationLink.Linking;
        internal bool ResetHeld => resetPressedAt >= 0f;
        internal float ResetHoldProgress => !ResetHeld ? 0f :
            Mathf.Clamp01((Time.unscaledTime-resetPressedAt)/FullResetHoldSeconds);
        internal Camera Eyes => presentation.IsQuest ? presentation.questCamera : presentation.desktopCamera;

        private void Awake()
        {
            if (scenario && scenario.mountain && flightView && flightInput)
                flightView.BindSolgaeMission(flightInput.mission);
            move = new InputAction("Ground movement", expectedControlType: "Vector2");
            move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            move.AddBinding("<XRController>{LeftHand}/primary2DAxis").WithProcessor("stickDeadzone(min=0.2,max=0.95)");
            look = new InputAction("Look around", binding: "<Mouse>/delta");
            turn = new InputAction("Ground turn", binding: "<XRController>{RightHand}/primary2DAxis/x");
            interact = Button("Select object", "<Mouse>/leftButton", "<XRController>{RightHand}/triggerPressed");
            confirm = Button("Confirm exercise selection", "<Keyboard>/enter", "<XRController>{LeftHand}/primaryButton");
            replay = Button("Repeat exercise", "<Keyboard>/r", "<XRController>{RightHand}/primaryButton");
            skipDispatch = Button("Skip dispatch", "<Keyboard>/space", "<XRController>{RightHand}/gripPressed");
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

        public void Enter(Vector3 position, float yaw, Vector3? lookAt = null, float height = DesktopEyeHeight)
        {
            if (!presentation.IsQuest && !ownsDesktopCursor)
            {
                originalLock = Cursor.lockState;
                originalCursor = Cursor.visible;
                ownsDesktopCursor = true;
            }
            if (!walking && presentation.IsQuest && !scenario.mountain)
                originalEyeOffset = presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset;
            walking = true;
            skipPressedAt = -1f;
            if (scenario.mountain) skipDispatch.Enable();
            flightInput.enabled = flightView.enabled = false;
            foreach (var renderer in flightView.visual.GetComponentsInChildren<Renderer>())
                renderer.shadowCastingMode = ShadowCastingMode.On;
            foreach (var action in new[] { move, look, turn, interact, confirm, replay, menuDirection }) action.Enable();
            heading = entryYaw = yaw;
            eyeHeight = height;
            trackingOffset = Vector3.zero;
            awaitingHead = false;
            TargetPrompt = TargetSupplyPurpose = null;
            pickupOutline.Clear();
            if (hands) hands.SetOnFoot(true);
            pitch = 0;
            if (lookAt is Vector3 target && !presentation.IsQuest &&
                !(scenario.mountain && scenario.Phase == RescuePhase.ChooseExercise))
            {
                Vector3 direction = target - (position + Vector3.up * eyeHeight);
                float horizontal = Vector3.ProjectOnPlane(direction, Vector3.up).magnitude;
                pitch = Mathf.Clamp(-Mathf.Atan2(direction.y, horizontal) * Mathf.Rad2Deg, -72, 72);
            }
            fall = 0;
            body.enabled = false;
            transform.position = position;
            body.enabled = true;
            stickTurned = false;
            menuAxisHeld = true;
            if (presentation.IsQuest)
            {
                if (scenario.mountain)
                {
                    AlignTrackedEye();
                    if (!HeadTracked() || AtOpening) QueueEyeAlignment();
                    if (trackingSubsystems.Count == 0)
                    {
                        SubsystemManager.GetSubsystems(trackingSubsystems);
                        foreach (var subsystem in trackingSubsystems)
                            subsystem.trackingOriginUpdated += OnTrackingOriginUpdated;
                    }
                }
                else presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset = eyeHeight;
            }
            UpdateCamera();
            if (scenario.mountain && scenario.Phase == RescuePhase.ChooseExercise)
            {
                preflight ??= new AirBridge.UI.PreflightMenu(scenario);
                lookingAroundMenu = false;
                preflight.Open(position + Vector3.up*height, Quaternion.Euler(0,yaw,0), presentation.IsQuest);
                if (!presentation.IsQuest) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            }
            else if (!presentation.IsQuest && Application.isFocused) LockCursor();
        }

        private static bool HeadTracked()
        {
            var head = InputSystem.GetDevice<XRHMD>();
            const InputTrackingState completePose = InputTrackingState.Position | InputTrackingState.Rotation;
            return head != null && head.isTracked.isPressed &&
                ((InputTrackingState)head.trackingState.ReadValue() & completePose) == completePose;
        }

        private bool AtOpening => scenario.Phase is RescuePhase.ChooseExercise or RescuePhase.OperatorBriefing;

        private void QueueEyeAlignment()
        {
            awaitingHead = true;
            // OpenXR may deliver the new pose on the next input update after changing the reference space.
            alignAfterFrame = Time.frameCount + 1;
        }

        private void OnTrackingOriginUpdated(XRInputSubsystem subsystem)
        {
            if (walking && presentation.IsQuest && AtOpening) QueueEyeAlignment();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused) resetPressedAt = -1f;
            if (!paused && walking && presentation.IsQuest && scenario.mountain && AtOpening) QueueEyeAlignment();
        }

        private void OnApplicationFocus(bool focused)
        {
            if (!focused) resetPressedAt = -1f;
        }

        private void AlignTrackedEye()
        {
            Transform eye = Eyes.transform;
            // The camera offset may be applied later by XROrigin. Sample only the tracked pose here.
            heading = entryYaw - FlightCamera.HorizontalYaw(eye.localRotation);
            trackingOffset = Vector3.up * eyeHeight - eye.localPosition;
        }

        public void ResetMissionView(bool tutorial = false) => flightView.ResetMissionView(tutorial || scenario.Options.ChaseView);

        internal void ClosePreflight()
        {
            preflight?.Hide();
            if (hands) hands.HideRay();
            if (!presentation.IsQuest && Application.isFocused) LockCursor();
        }

        private void UpdatePreflight()
        {
            bool quest = presentation.IsQuest;
            bool start = confirm.WasPressedThisFrame();
            if (!quest)
            {
                bool held = Mouse.current != null && Mouse.current.rightButton.isPressed;
                if (held != lookingAroundMenu)
                {
                    lookingAroundMenu = held;
                    if (held) LockCursor();
                    else { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
                }
                if (held)
                {
                    LookWithMouse();
                    UpdateCamera();
                    preflight.Point(default, out _);
                    if (start) preflight.Select(true, false);
                    return;
                }
            }
            Ray ray = default;
            bool valid = quest ? hands && hands.TryAim(out ray) : Mouse.current != null;
            if (valid && !quest) ray = Eyes.ScreenPointToRay(Mouse.current.position.ReadValue());
            if (!quest) preflight.ReadKeyboard();
            bool inside = preflight.Point(ray, out float distance);
            if (quest && hands)
            {
                if (valid) hands.DrawRay(ray, inside ? distance : 2f, inside);
                else hands.HideRay();
            }
            if (start || (valid && inside && interact.WasPressedThisFrame()))
                preflight.Select(start, quest);
        }

        public void FaceConsole(Transform station)
        {
            var screen = station.Find("Console screen");
            var cushion = station.Find("Pilot seat");
            Vector3 seat = station.InverseTransformPoint(cushion.position);
            Vector3 floor = station.TransformPoint(new Vector3(seat.x, .04f, seat.z + .06f));
            Enter(floor, station.eulerAngles.y, screen.position, screen.position.y - floor.y);
            body.enabled = false;
        }

        public void Exit(bool centerFlightView = false)
        {
            walking = false;
            if (centerFlightView && !presentation.IsQuest && Application.isFocused) LockCursor();
            if (hands) hands.SetOnFoot(false);
            body.enabled = false;
            foreach (var action in new[] { move, look, turn, interact, confirm, menuDirection, skipDispatch }) action.Disable();
            if (!scenario.mountain) replay.Disable();
            if (visibleCarry) visibleCarry.SetActive(false);
            visibleCarry = null;
            TargetPrompt = TargetSupplyPurpose = null;
            pickupOutline.Clear();
            if (presentation.IsQuest && !scenario.mountain)
                presentation.questOrigin.GetComponent<XROrigin>().CameraYOffset = originalEyeOffset;
            flightView.enabled = flightInput.enabled = true;
            flightView.ResetLook(centerFlightView && presentation.IsQuest ? presentation.questCamera.transform : null);
        }

        private void Update()
        {
            if (scenario.mountain && UpdateMissionReset()) return;
            if (!walking)
            {
                if (scenario.mountain && !presentation.IsQuest &&
                    scenario.mountain.flight.Challenge?.ShowMenu==true && Application.isFocused)
                {
                    Cursor.lockState=CursorLockMode.None;
                    Cursor.visible=true;
                }
                return;
            }
            if (scenario.mountain) UpdateDispatchSkip();
            if (presentation.IsQuest && scenario.mountain)
            {
                if (AtOpening && !HeadTracked()) QueueEyeAlignment();
                if (awaitingHead && Time.frameCount >= alignAfterFrame && HeadTracked())
                {
                    AlignTrackedEye();
                    awaitingHead = false;
                }
                UpdateCamera();
            }
            if (scenario.mountain && scenario.Phase == RescuePhase.ChooseExercise)
            {
                UpdatePreflight();
                return;
            }
            bool locked = presentation.IsQuest || Cursor.lockState == CursorLockMode.Locked;
            if (!presentation.IsQuest && !locked && interact.WasPressedThisFrame() && Application.isFocused)
            {
                LockCursor();
                return;
            }
            if (scenario.Phase == RescuePhase.PilotBriefing)
            {
                if (hands) hands.HideRay();
                if (locked && confirm.WasPressedThisFrame())
                {
                    if (StationLink) StationLink.Connect();
                    else scenario.BeginFlight();
                }
                return;
            }
            if (scenario.Phase == RescuePhase.ChooseExercise)
            {
                TargetPrompt = TargetSupplyPurpose = null;
                UpdateMenu(locked);
                return;
            }

            if (!body.enabled) return;
            if (presentation.IsQuest)
            {
                TurnOnFoot(turn.ReadValue<float>(), Time.deltaTime);
            }
            else if (locked) LookWithMouse();

            Vector2 axes = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            bool observing = scenario.mountain && scenario.Phase is
                (RescuePhase.WitnessFirstCollection or RescuePhase.WitnessCollection or RescuePhase.Complete);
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
            bool touched = hasRay && RaycastTarget(ray, reach, out hit);
            Transform target = touched ? hit.transform : null;
            TargetPrompt = scenario.PromptFor(target, out var pickup, out var purpose);
            TargetSupplyPurpose = purpose;
            if (useHand && touched && !observing && TargetPrompt != null) hands.DrawRay(ray, hit.distance, true);
            else if (hands) hands.HideRay();
            if (locked && hasRay && interact.WasPressedThisFrame())
            {
                var phase = scenario.Phase;
                scenario.Interact(target);
                if (scenario.Phase != phase)
                {
                    pickup = null;
                    TargetPrompt = TargetSupplyPurpose = null;
                }
            }
            pickupOutline.Show(scenario, pickup);
            if (scenario.Phase == RescuePhase.Complete)
            {
                if (!scenario.mountain && replay.WasPressedThisFrame()) scenario.BeginExercise();
                else if (confirm.WasPressedThisFrame()) scenario.StartScenario();
            }
        }

        private void TurnOnFoot(float axis, float seconds)
        {
            float amount = Mathf.Abs(axis);
            float delta;
            if (!scenario.mountain || scenario.Options.SnapTurn)
            {
                if (amount < .3f) stickTurned = false;
                if (stickTurned || amount <= .7f) return;
                stickTurned = true;
                delta = 30f * Mathf.Sign(axis);
            }
            else
            {
                if (amount <= .2f) return;
                float t = Mathf.InverseLerp(.2f, 1f, amount);
                delta = Mathf.Sign(axis) * 75f * seconds * t * (.5f + .5f * t);
            }
            if (scenario.mountain)
            {
                // Rotate around the tracked eye even after a physical step away from the capsule.
                Vector3 offset = Quaternion.Euler(0, -heading, 0) * (Eyes.transform.position - transform.position);
                trackingOffset += Quaternion.Euler(0, -delta, 0) * offset - offset;
            }
            heading = Mathf.Repeat(heading + delta, 360f);
            UpdateCamera();
        }

        private bool RaycastTarget(Ray ray, float reach, out RaycastHit hit)
        {
            if (!Physics.Raycast(ray, out hit, reach, ~0, QueryTriggerInteraction.Collide)) return false;
            if (hit.collider != body) return true;

            // A steeply downward aim can enter the operator capsule before reaching the aircraft.
            var candidates = aimHits;
            int count = Physics.RaycastNonAlloc(ray, candidates, reach, ~0, QueryTriggerInteraction.Collide);
            if (count == candidates.Length)
            {
                candidates = Physics.RaycastAll(ray, reach, ~0, QueryTriggerInteraction.Collide);
                count = candidates.Length;
            }

            bool found = false;
            float nearestDistance = reach;
            for (int i = 0; i < count; i++)
            {
                var candidate = candidates[i];
                if (candidate.collider == body || candidate.distance > nearestDistance) continue;
                nearestDistance = candidate.distance;
                hit = candidate;
                found = true;
            }
            return found;
        }

        private void UpdateDispatchSkip()
        {
            // Read before interaction so answering with the grip already held cannot skip.
            if (scenario.Phase != RescuePhase.ListenToReport || !skipDispatch.IsPressed() || ResetHeld)
            {
                skipPressedAt = -1f;
                return;
            }
            if (skipDispatch.WasPressedThisFrame()) skipPressedAt = Time.unscaledTime;
            if (DispatchSkipProgress < 1f) return;
            skipPressedAt = -1f;
            scenario.SkipDispatch();
        }

        private bool UpdateMissionReset()
        {
            // R is a valid character while the pilot is typing a leaderboard name.
            if (!presentation.IsQuest && scenario.mountain.flight.Challenge?.EnteringName==true)
            {
                resetPressedAt=-1f;
                return false;
            }
            var phase = scenario.Phase;
            if (replay.WasPressedThisFrame() && phase != RescuePhase.ChooseExercise)
            {
                resetPressedAt = Time.unscaledTime;
                resetPressPhase = phase;
            }
            if (resetPressedAt < 0f) return false;
            if (ResetHoldProgress >= 1f && (replay.IsPressed() || replay.WasReleasedThisFrame()))
            {
                resetPressedAt = -1f;
                StationLink?.CancelTransfer();
                scenario.StartScenario();
                return true;
            }
            if (!replay.WasReleasedThisFrame()) return false;
            resetPressedAt = -1f;
            if (phase != resetPressPhase) return false;
            if (phase == RescuePhase.Flying) return scenario.ResetFlight();
            if (phase != RescuePhase.Complete) return false;
            scenario.BeginExercise();
            return true;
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
            {
                Transform origin = presentation.questOrigin.transform;
                Vector3 offset = scenario.mountain ? origin.InverseTransformPoint(Eyes.transform.parent.position) : Vector3.zero;
                origin.SetPositionAndRotation(transform.position + yaw * (trackingOffset-offset), yaw);
            }
            else
                Eyes.transform.SetPositionAndRotation(transform.position + Vector3.up * eyeHeight, Quaternion.Euler(pitch, heading, 0));
        }

        private void LateUpdate()
        {
            if (!walking) return;
            if (hands) hands.SetHandsetHeld(presentation.IsQuest && scenario.HoldingHandset);
            GameObject carry = scenario.InHand;
            if (visibleCarry != carry)
            {
                if (visibleCarry) visibleCarry.SetActive(false);
                visibleCarry = carry;
                if (visibleCarry) visibleCarry.SetActive(true);
                handsetTrackedAt = -1f;
                handsetRecoveryUntil = 0f;
                handsetTrackingLost = false;
            }
            if (!visibleCarry) return;
            if (presentation.IsQuest && scenario.HoldingHandset && hands)
                UpdateHandsetPose();
            else if (hands && hands.TryRightGrip(out var grip))
                visibleCarry.transform.SetPositionAndRotation(grip.position, grip.rotation);
            else
            {
                visibleCarry.transform.SetPositionAndRotation(
                    Eyes.transform.TransformPoint(new Vector3(.34f, -.29f, .7f)), Eyes.transform.rotation);
                if (scenario.HoldingHandset) scenario.SetHandsetDistance(0);
            }
        }

        private void UpdateHandsetPose()
        {
            Transform head = Eyes.transform;
            var resting = new Pose(new Vector3(.27f,-.27f,.46f),Quaternion.identity);
            float now = Time.unscaledTime;
            Pose local = resting;
            if (hands.TryRightGrip(out var grip))
            {
                local = new Pose(head.InverseTransformPoint(grip.position),Quaternion.Inverse(head.rotation)*grip.rotation);
                if (handsetTrackingLost) handsetRecoveryUntil = now + .22f;
                if (now < handsetRecoveryUntil)
                {
                    var displayed = visibleCarry.transform;
                    float blend = 1f-Mathf.Exp(-25f*Time.unscaledDeltaTime);
                    local = BlendPose(new Pose(head.InverseTransformPoint(displayed.position),
                        Quaternion.Inverse(head.rotation)*displayed.rotation),local,blend);
                }
                lastHandsetPose = local;
                handsetTrackedAt = now;
                handsetTrackingLost = false;
            }
            else if (handsetTrackedAt >= 0f)
            {
                handsetTrackingLost = true;
                // Keep the last ear-relative pose during a brief loss of tracking.
                float blend = Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.35f,.95f,now-handsetTrackedAt));
                local = BlendPose(lastHandsetPose,resting,blend);
            }
            visibleCarry.transform.SetPositionAndRotation(head.TransformPoint(local.position),head.rotation*local.rotation);
            Vector3 ear = Vector3.right * Mathf.Sign(local.position.x) * .085f;
            scenario.SetHandsetDistance(Vector3.Distance(local.position,ear));
        }

        private static Pose BlendPose(Pose from, Pose to, float weight) => new(
            Vector3.Lerp(from.position,to.position,weight),Quaternion.Slerp(from.rotation,to.rotation,weight));

        private void LookWithMouse()
        {
            var delta = look.ReadValue<Vector2>();
            heading += delta.x * .13f;
            pitch = Mathf.Clamp(pitch - delta.y * .13f, -72, 72);
        }

        private static void LockCursor() { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
        private void RestoreCursor()
        {
            Cursor.lockState = originalLock;
            Cursor.visible = originalCursor;
        }

        private void OnDisable() => pickupOutline.Clear();

        private void OnDestroy()
        {
            pickupOutline.Dispose();
            foreach (var subsystem in trackingSubsystems) subsystem.trackingOriginUpdated -= OnTrackingOriginUpdated;
            if (ownsDesktopCursor) RestoreCursor();
            foreach (var action in new[] { move, look, turn, interact, confirm, replay, menuDirection, skipDispatch }) action?.Dispose();
        }
    }
}
