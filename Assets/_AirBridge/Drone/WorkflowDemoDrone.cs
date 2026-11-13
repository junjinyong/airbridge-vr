using UnityEngine;

namespace AirBridge.Drone
{
    /// <summary>A bounded, kinematic workflow demo. This is not a flight-physics model.</summary>
    public sealed class WorkflowDemoDrone : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 1.2f;
        [SerializeField, Min(0f)] private float yawSpeed = 60f;
        [SerializeField] private Vector3 minimum = new Vector3(-2f, 0.8f, -0.5f);
        [SerializeField] private Vector3 maximum = new Vector3(2f, 2.6f, 2.5f);
        private Vector3 moveInput;
        private Vector3 startingPosition;
        private Quaternion startingRotation;
        private float yawInput;
        private bool headingRelativeMovement;

        public Vector3 StartingPosition => startingPosition;

        public void ConfigureBounds(float movementSpeed, Vector3 min, Vector3 max)
        {
            speed = Mathf.Max(0f, movementSpeed);
            minimum = min;
            maximum = max;
        }

        private void Awake()
        {
            startingPosition = transform.position;
            startingRotation = transform.rotation;
        }

        public void SetHeadingRelativeMovement(bool enabled) => headingRelativeMovement = enabled;

        public void SetYawInput(float value) => yawInput = Mathf.Clamp(value, -1f, 1f);

        public void SetMoveInput(Vector3 value)
        {
            moveInput = Vector3.ClampMagnitude(value, 1f);
        }

        public void ResetPosition()
        {
            moveInput = Vector3.zero;
            yawInput = 0f;
            transform.position = startingPosition;
            transform.rotation = startingRotation;
        }

        private void Update()
        {
            transform.Rotate(Vector3.up, yawInput * yawSpeed * Time.deltaTime, Space.World);
            Vector3 direction = headingRelativeMovement
                ? Quaternion.Euler(0f, transform.eulerAngles.y, 0f) * moveInput
                : moveInput;
            Vector3 next = transform.position + direction * (speed * Time.deltaTime);
            transform.position = new Vector3(
                Mathf.Clamp(next.x, minimum.x, maximum.x),
                Mathf.Clamp(next.y, minimum.y, maximum.y),
                Mathf.Clamp(next.z, minimum.z, maximum.z));
        }

        private void OnDisable()
        {
            moveInput = Vector3.zero;
            yawInput = 0f;
        }
    }
}
