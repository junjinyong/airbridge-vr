using UnityEngine;

namespace AirBridge.Drone
{
    /// <summary>A bounded, kinematic workflow demo. This is not a flight-physics model.</summary>
    public sealed class WorkflowDemoDrone : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float speed = 1.2f;
        [SerializeField] private Vector3 minimum = new Vector3(-2f, 0.8f, -0.5f);
        [SerializeField] private Vector3 maximum = new Vector3(2f, 2.6f, 2.5f);
        private Vector3 moveInput;
        private Vector3 startingPosition;

        public Vector3 StartingPosition => startingPosition;

        private void Awake()
        {
            startingPosition = transform.position;
        }

        public void SetMoveInput(Vector3 value)
        {
            moveInput = Vector3.ClampMagnitude(value, 1f);
        }

        public void ResetPosition()
        {
            moveInput = Vector3.zero;
            transform.position = startingPosition;
        }

        private void Update()
        {
            Vector3 next = transform.position + moveInput * (speed * Time.deltaTime);
            transform.position = new Vector3(
                Mathf.Clamp(next.x, minimum.x, maximum.x),
                Mathf.Clamp(next.y, minimum.y, maximum.y),
                Mathf.Clamp(next.z, minimum.z, maximum.z));
        }

        private void OnDisable()
        {
            moveInput = Vector3.zero;
        }
    }
}
