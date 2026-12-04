using UnityEngine;
using UnityEngine.InputSystem;

namespace AirBridge.VR
{
    /// <summary>Grip space drives the visible prop. OpenXR aim space drives selection independently of head pose.</summary>
    public sealed class TrackedRescueControllers : MonoBehaviour
    {
        public FlightQuestPresentation presentation;
        public Transform leftModel, rightModel;
        public LineRenderer beam;
        private Hand left, right;

        private sealed class Hand
        {
            public readonly InputAction position, rotation, tracked, aimPosition, aimRotation, aimState;
            private readonly InputAction[] actions;
            public Hand(string usage)
            {
                string device = "<XRController>{" + usage + "}/";
                position = new InputAction(binding: device + "devicePosition");
                rotation = new InputAction(binding: device + "deviceRotation");
                tracked = new InputAction(binding: device + "isTracked");
                aimPosition = new InputAction(binding: device + "pointerPosition");
                aimRotation = new InputAction(binding: device + "pointerRotation");
                aimState = new InputAction(binding: device + "pointer/trackingState");
                actions = new[] {position, rotation, tracked, aimPosition, aimRotation, aimState};
                foreach (var action in actions) action.Enable();
            }
            public void Dispose() { foreach (var action in actions) action.Dispose(); }
        }

        private void Awake() { left = new Hand("LeftHand"); right = new Hand("RightHand"); }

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
            Pose(left, leftModel);
            Pose(right, rightModel);
        }

        private void Pose(Hand hand, Transform model)
        {
            bool visible = presentation.IsQuest && hand.tracked.IsPressed();
            model.gameObject.SetActive(visible);
            if (!visible) return;
            var space = presentation.questCamera.transform.parent;
            model.SetPositionAndRotation(space.TransformPoint(hand.position.ReadValue<Vector3>()),
                space.rotation * hand.rotation.ReadValue<Quaternion>());
        }

        public void DrawRay(Ray ray, float range, bool selectable)
        {
            beam.enabled = true;
            beam.SetPosition(0, ray.origin);
            beam.SetPosition(1, ray.GetPoint(range));
            beam.startColor = beam.endColor = selectable ? new Color(.32f, 1f, .73f) : new Color(.7f,.85f,.9f);
        }
        public void HideRay() => beam.enabled = false;
        private void OnDestroy() { left?.Dispose(); right?.Dispose(); }
    }
}
