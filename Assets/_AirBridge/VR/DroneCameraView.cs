using UnityEngine;

namespace AirBridge.VR
{
    /// <summary>Changes the viewing offset without moving the drone or overwriting HMD tracking.</summary>
    public sealed class DroneCameraView : MonoBehaviour
    {
        [SerializeField] private Transform desktopCamera;
        [SerializeField] private Transform questOrigin;
        [SerializeField] private GameObject droneVisual;
        [SerializeField] private Vector3 chaseOffset = new Vector3(0f, 3f, -9f);
        [SerializeField] private Vector3 chaseLookTarget = new Vector3(0f, 0.4f, 1.5f);
        private Vector3 firstPersonPosition;
        private Quaternion firstPersonRotation;
        private Vector3 firstPersonQuestPosition;
        private float firstPersonPitch;
        private float chasePitch;
        private Vector3 chaseAngles;
        private float chaseDistance;

        public bool IsThirdPerson { get; private set; }
        public GameObject DroneVisual => droneVisual;

        public void Configure(Transform desktop, Transform quest, GameObject visual)
        {
            desktopCamera = desktop;
            questOrigin = quest;
            droneVisual = visual;
        }

        private void Awake()
        {
            firstPersonPosition = desktopCamera.localPosition;
            firstPersonRotation = desktopCamera.localRotation;
            firstPersonQuestPosition = questOrigin.localPosition;
            chaseAngles = Quaternion.LookRotation(chaseLookTarget - chaseOffset, Vector3.up).eulerAngles;
            chaseDistance = Vector3.Distance(chaseLookTarget, chaseOffset);
            ResetLook();
            ApplyView();
        }

        public void ToggleView()
        {
            IsThirdPerson = !IsThirdPerson;
            ApplyView();
        }

        private void ApplyView()
        {
            ApplyDesktopView();
            // Offset the tracking origin, never the tracked camera: head pose remains independent.
            questOrigin.localPosition = firstPersonQuestPosition + (IsThirdPerson ? chaseOffset : Vector3.zero);
            droneVisual.SetActive(IsThirdPerson);
        }

        /// <summary>Desktop-only look: never changes the drone heading or tracked XR pose.</summary>
        public void AdjustPitch(float degrees)
        {
            if (Mathf.Approximately(degrees, 0f))
                return;
            if (IsThirdPerson)
                chasePitch = Mathf.Clamp(chasePitch + degrees, -80f, 80f);
            else
                firstPersonPitch = Mathf.Clamp(firstPersonPitch + degrees, -80f, 80f);
            ApplyDesktopView();
        }

        public void ResetLook()
        {
            firstPersonPitch = Mathf.DeltaAngle(0f, firstPersonRotation.eulerAngles.x);
            chasePitch = Mathf.DeltaAngle(0f, chaseAngles.x);
            ApplyDesktopView();
        }

        private void ApplyDesktopView()
        {
            if (IsThirdPerson)
            {
                Quaternion rotation = Quaternion.Euler(chasePitch, chaseAngles.y, chaseAngles.z);
                desktopCamera.localRotation = rotation;
                // Orbit the look target at a fixed distance so the drone stays in view.
                desktopCamera.localPosition = firstPersonPosition + chaseLookTarget
                    - rotation * Vector3.forward * chaseDistance;
            }
            else
            {
                Vector3 angles = firstPersonRotation.eulerAngles;
                desktopCamera.localPosition = firstPersonPosition;
                desktopCamera.localRotation = Quaternion.Euler(firstPersonPitch, angles.y, angles.z);
            }
        }
    }
}
