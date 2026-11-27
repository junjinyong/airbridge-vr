using System.Collections;
using AirBridge.VR;
using UnityEngine;

namespace AirBridge.Mission
{
    public enum RescuePhase { FlightOnly, CollectAed, LoadDrone, ReadyToFly, Flying, UnloadDrone, DeliverAed, Complete }

    /// <summary>One training delivery. The same AED follows the flight to its destination.</summary>
    public sealed class RescueScenario : MonoBehaviour
    {
        [SerializeField] private FlightMission flight;
        [SerializeField] private GroundRescuePlayer player;
        [SerializeField] private Transform hospitalSpawn, arrivalSpawn;
        [SerializeField] private GameObject aed, patient;
        [SerializeField] private Transform caller;
        [SerializeField] private Transform deliveredAedPose;
        private Vector3 aedStart;
        private Quaternion aedRotation, patientRest;
        private Vector3 patientPosition;
        private Coroutine recovery;

        public RescuePhase Phase { get; private set; }
        public Vector3 CallerPosition => caller.position;
        public bool IsGroundPhase => Phase != RescuePhase.FlightOnly && Phase != RescuePhase.Flying;
        public bool CarryingAed => Phase == RescuePhase.LoadDrone || Phase == RescuePhase.DeliverAed;
        public bool HasCargo => Phase == RescuePhase.ReadyToFly || Phase == RescuePhase.Flying || Phase == RescuePhase.UnloadDrone;

        private void Awake()
        {
            aedStart = aed.transform.position;
            aedRotation = aed.transform.rotation;
            patientPosition = patient.transform.position;
            patientRest = patient.transform.rotation;
            aed.SetActive(false);
        }

        public void StartScenario()
        {
            if (recovery != null) StopCoroutine(recovery);
            recovery = null;
            flight.ResetFlight();
            patient.transform.SetPositionAndRotation(patientPosition, patientRest);
            aed.transform.SetPositionAndRotation(aedStart, aedRotation);
            aed.SetActive(true);
            Phase = RescuePhase.CollectAed;
            player.Enter(hospitalSpawn.position, hospitalSpawn.eulerAngles.y);
        }

        public bool BeginFlight()
        {
            if (Phase != RescuePhase.ReadyToFly) return false;
            Phase = RescuePhase.Flying;
            player.Exit();
            flight.BeginFlight();
            return true;
        }

        public bool ResetFlight()
        {
            if (Phase != RescuePhase.Flying) return false;
            flight.ResetFlight();
            Phase = RescuePhase.ReadyToFly;
            player.Enter(hospitalSpawn.position, hospitalSpawn.eulerAngles.y);
            return true;
        }

        private void Update()
        {
            if (Phase != RescuePhase.Flying || flight.State != FlightState.Succeeded) return;
            Phase = RescuePhase.UnloadDrone;
            Vector3 drone = flight.GetComponent<Collider>().bounds.center;
            Vector3 towardDrone = Vector3.ProjectOnPlane(drone - arrivalSpawn.position, Vector3.up).normalized;
            // Preserve the authored approach side even when the drone lands at the far edge of the ring.
            Vector3 stand = drone - towardDrone * 2.6f;
            if (Physics.Raycast(stand + Vector3.up * 3f, Vector3.down, out var ground, 5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                stand.y = ground.point.y + .035f;
            else
                stand = arrivalSpawn.position;
            player.Enter(stand, Mathf.Atan2(towardDrone.x, towardDrone.z) * Mathf.Rad2Deg, drone);
        }

        public string PromptFor(Transform hit)
        {
            if (!hit) return null;
            if (Phase == RescuePhase.CollectAed && hit.IsChildOf(aed.transform)) return "Pick up AED";
            if (Phase == RescuePhase.LoadDrone && hit.IsChildOf(flight.transform)) return "Load AED onto drone";
            if (Phase == RescuePhase.UnloadDrone && hit.IsChildOf(flight.transform)) return "Remove AED from drone";
            if (Phase == RescuePhase.DeliverAed && hit.IsChildOf(patient.transform)) return "Deliver AED to the patient";
            if (Phase == RescuePhase.DeliverAed && hit.IsChildOf(caller)) return "The patient is next to me";
            return null;
        }

        public void Interact(Transform hit)
        {
            if (PromptFor(hit) == null) return;
            switch (Phase)
            {
                case RescuePhase.CollectAed:
                case RescuePhase.UnloadDrone:
                    aed.SetActive(false);
                    Phase = Phase == RescuePhase.CollectAed ? RescuePhase.LoadDrone : RescuePhase.DeliverAed;
                    break;
                case RescuePhase.LoadDrone:
                    Phase = RescuePhase.ReadyToFly;
                    break;
                case RescuePhase.DeliverAed:
                    if (!hit.IsChildOf(patient.transform)) break;
                    aed.transform.SetPositionAndRotation(deliveredAedPose.position, deliveredAedPose.rotation);
                    aed.SetActive(true);
                    Phase = RescuePhase.Complete;
                    recovery = StartCoroutine(ShowPatientRecovery());
                    break;
            }
        }

        private IEnumerator ShowPatientRecovery()
        {
            var standing = Quaternion.Euler(0, patientRest.eulerAngles.y, 0);
            // Visual feedback for the fictional handover objective.
            const float duration = .8f;
            float floor = flight.heightfield.Sample(patientPosition.x, patientPosition.z);
            var renderers = patient.GetComponentsInChildren<Renderer>();
            for (float elapsed = 0; elapsed < duration; elapsed += Time.deltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, elapsed / duration);
                patient.transform.rotation = Quaternion.Slerp(patientRest, standing, t);
                float lowest = float.PositiveInfinity;
                foreach (var renderer in renderers) lowest = Mathf.Min(lowest, renderer.bounds.min.y);
                patient.transform.position += Vector3.up * (floor - lowest);
                yield return null;
            }
            patient.transform.rotation = standing;
            recovery = null;
        }
    }
}
