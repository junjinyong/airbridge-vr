using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace AirBridge.VR
{
    /// <summary>Grip space drives the visible prop. OpenXR aim space drives selection independently of head pose.</summary>
    public sealed class TrackedRescueControllers : MonoBehaviour
    {
        public FlightQuestPresentation presentation;
        public Transform leftModel, rightModel;
        public LineRenderer beam;
        private Hand left, right;
        private TouchControlMotion leftControls, rightControls;
        private Material contactMaterial;
        private bool handsetHeld;
        private bool onFoot = true;
        private bool flightCue;
        // Stable across tracking loss and looking away from either hand.
        internal bool UsesHandModels => onFoot || flightCue;
        public TouchPart Contact(bool leftHand) => (leftHand ? leftControls : rightControls).Contact;
        public Vector3 ContactPoint(bool leftHand, TouchPart part) => (leftHand ? leftControls : rightControls).Point(part);

        private sealed class Hand
        {
            public readonly InputAction position, rotation, tracked, gripState, aimPosition, aimRotation, aimState;
            private readonly InputAction[] actions;
            public Hand(string usage)
            {
                string device = "<XRController>{" + usage + "}/";
                position = new InputAction(binding: device + "devicePosition");
                rotation = new InputAction(binding: device + "deviceRotation");
                tracked = new InputAction(binding: device + "isTracked");
                gripState = new InputAction(binding: device + "trackingState");
                aimPosition = new InputAction(binding: device + "pointerPosition");
                aimRotation = new InputAction(binding: device + "pointerRotation");
                aimState = new InputAction(binding: device + "pointer/trackingState");
                actions = new[] {position, rotation, tracked, gripState, aimPosition, aimRotation, aimState};
                foreach (var action in actions) action.Enable();
            }
            public void Dispose() { foreach (var action in actions) action.Dispose(); }
        }

        private void Awake()
        {
            left = new Hand("LeftHand"); right = new Hand("RightHand");
            contactMaterial = new Material(beam.sharedMaterial);
            contactMaterial.color = new Color(.45f,.96f,.85f,.52f);
            leftControls = new TouchControlMotion(leftModel,true,contactMaterial);
            rightControls = new TouchControlMotion(rightModel,false,contactMaterial);
        }

        public bool TryAim(out Ray ray)
        {
            ray = default;
            if (!presentation.IsQuest || !right.tracked.IsPressed()) return false;
            if (right.aimState.controls.Count > 0 && (right.aimState.ReadValue<int>() & 3) != 3) return false;
            Quaternion aim = right.aimRotation.ReadValue<Quaternion>();
            if (Quaternion.Dot(aim,aim) < .5f) return false;
            Transform space = presentation.questCamera.transform.parent;
            ray = new Ray(space.TransformPoint(right.aimPosition.ReadValue<Vector3>()),space.rotation * aim * Vector3.forward);
            return true;
        }

        private void LateUpdate()
        {
            UpdateModels();
            leftControls.Sample(leftModel.gameObject.activeSelf);
            rightControls.Sample(rightModel.gameObject.activeSelf);
        }

        public void SetHandsetHeld(bool held)
        {
            if (handsetHeld == held) return;
            handsetHeld = held;
            UpdateModels();
        }

        public void SetOnFoot(bool visible)
        {
            onFoot = visible;
            handsetHeld = false;
            flightCue = false;
            UpdateModels();
            HideRay();
        }

        internal void SetFlightCue(bool visible)
        {
            if (flightCue == visible) return;
            flightCue = visible;
            UpdateModels();
        }

        private void UpdateModels()
        {
            bool leftTracked = TryGrip(left, out Pose leftPose);
            bool rightTracked = TryGrip(right, out Pose rightPose);
            bool showFlightPair = flightCue && leftTracked && rightTracked;
            PoseModel(leftModel, leftPose, (onFoot && leftTracked) || showFlightPair);
            PoseModel(rightModel, rightPose, (onFoot && !handsetHeld && rightTracked) || showFlightPair);
        }

        public bool TryRightGrip(out Pose pose) => TryGrip(right, out pose);

        private bool TryGrip(Hand hand, out Pose pose)
        {
            pose = default;
            if (!presentation.IsQuest || !hand.tracked.IsPressed()) return false;
            const InputTrackingState complete = InputTrackingState.Position | InputTrackingState.Rotation;
            if (hand.gripState.controls.Count > 0 && ((InputTrackingState)hand.gripState.ReadValue<int>() & complete) != complete)
                return false;
            var space = presentation.questCamera.transform.parent;
            pose = new Pose(space.TransformPoint(hand.position.ReadValue<Vector3>()),
                space.rotation * hand.rotation.ReadValue<Quaternion>());
            return true;
        }

        private static void PoseModel(Transform model, Pose pose, bool visible)
        {
            if (visible) model.SetPositionAndRotation(pose.position, pose.rotation);
            model.gameObject.SetActive(visible);
        }

        public void DrawRay(Ray ray, float range, bool selectable)
        {
            beam.enabled = true;
            beam.SetPosition(0, ray.origin);
            beam.SetPosition(1, ray.GetPoint(range));
            beam.startColor = beam.endColor = selectable ? new Color(.32f, 1f, .73f) : new Color(.7f,.85f,.9f);
        }
        public void HideRay() => beam.enabled = false;
        private void OnDestroy() { left?.Dispose(); right?.Dispose(); if (contactMaterial) Destroy(contactMaterial); }
    }
}
