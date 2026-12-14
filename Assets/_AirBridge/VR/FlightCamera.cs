using AirBridge.Mission;
using UnityEngine;

namespace AirBridge.VR
{
    /// <summary>Yaw-stabilized PC gimbal and Quest origin. Tracked head pose is never overwritten.</summary>
    [DefaultExecutionOrder(-20)]
    public sealed class FlightCamera : MonoBehaviour
    {
        private const float QuestFailureEyeClearance = 1.64f;
        public Transform aircraft;
        public GameObject visual;
        public Transform questOrigin;
        public bool IsThirdPerson { get; private set; }
        internal bool Monitoring => solgaeMission && solgaeMission.Training?.Monitor == true;
        internal Pose LiveFeedPose => ViewPose(false, Pitch, desktopYaw, desktopRoll, freePitch);
        public float Pitch => IsThirdPerson ? orbitPitch : firstPitch;
        internal bool UsesHeadTracking => questOrigin && questOrigin.gameObject.activeInHierarchy;
        // A level HMD cannot pitch down automatically. Keep the drone above the transmitter.
        private static readonly float ChaseDistance = Mathf.Sqrt(8f*8f + 3f*3f);
        private static readonly float ChaseElevation = Mathf.Atan2(3f,8f)*Mathf.Rad2Deg;
        private static float DefaultElevation(bool tracked) => tracked ? 4f : ChaseElevation;
        private float orbitPitch = ChaseElevation, firstPitch, freePitch;
        public Pose TakeoffView(bool tracked) => ViewPose(tracked, IsThirdPerson ? DefaultElevation(tracked) : 0f);
        public void ResetMissionView(bool thirdPerson = false)
        {
            IsThirdPerson = thirdPerson;
            ResetDesktopLook();
            trackingAnchor = defaultTrackingAnchor;
            lastAircraftVisible = null;
        }
        public void ToggleView()
        {
            IsThirdPerson = !IsThirdPerson;
            ClearFreeLook();
            Apply();
        }
        public void ResetLook(Transform trackedEye = null)
        {
            ResetDesktopLook();
            trackingAnchor=defaultTrackingAnchor;
            if (trackedEye && questOrigin)
            {
                // Move the current eye to the new anchor and rebase yaw around world up.
                Vector3 localEye=questOrigin.InverseTransformPoint(trackedEye.position);
                Quaternion localRotation=Quaternion.Inverse(questOrigin.rotation)*trackedEye.rotation;
                Quaternion alignYaw=Quaternion.AngleAxis(-HorizontalYaw(localRotation),Vector3.up);
                trackingAnchor=new Pose(alignYaw * -localEye,alignYaw);
            }
            Apply();
        }

        internal static float HorizontalYaw(Quaternion rotation)
        {
            Vector3 forward=rotation*Vector3.forward;
            forward.y=0f;
            // At the vertical poles the forward projection cannot supply a heading.
            if (forward.sqrMagnitude < .0001f) forward=Vector3.Cross(rotation*Vector3.right,Vector3.up);
            return Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
        }

        public void AdjustPitch(float degrees)
        {
            if (IsThirdPerson)
            {
                orbitPitch = Mathf.Clamp(orbitPitch + degrees, -55f, 82f);
                return;
            }
            float limit = solgaeMission ? 89f : 75f;
            firstPitch = Mathf.Clamp(firstPitch + degrees, -limit, limit);
        }

        internal void AdjustDesktopLook(float yaw, float mousePitch, float roll, float arrowPitch)
        {
            // Return to the centred chase composition on the next orbit input.
            if (IsThirdPerson && arrowPitch != 0f) ClearFreeLook();
            desktopYaw = Mathf.Repeat(desktopYaw + yaw, 360f);
            if (IsThirdPerson)
                freePitch = Mathf.Clamp(freePitch + mousePitch, -89f, 89f);
            else arrowPitch += mousePitch;
            AdjustPitch(arrowPitch);
            desktopRoll = Mathf.Repeat(desktopRoll + roll, 360f);
        }

        internal void ResetDesktopLook()
        {
            firstPitch = 0f;
            orbitPitch = DefaultElevation(UsesHeadTracking && !Monitoring);
            ClearFreeLook();
        }

        private void ClearFreeLook() => desktopYaw = desktopRoll = freePitch = 0f;

        private static readonly Pose defaultTrackingAnchor = new Pose(Vector3.zero, Quaternion.identity);
        private Pose trackingAnchor = defaultTrackingAnchor;
        private readonly RaycastHit[] cameraHits = new RaycastHit[12];
        private FlightMission solgaeMission;
        private float desktopYaw, desktopRoll;
        private Renderer[] droneRenderers;
        private bool? lastAircraftVisible;
        private void OnEnable() { lastAircraftVisible = null; }
        private void LateUpdate() { Apply(); }

        internal void BindSolgaeMission(FlightMission mission) => solgaeMission = mission;

        private Pose ViewPose(bool tracked, float pitch, float lookYaw = 0f, float lookRoll = 0f, float lookPitch = 0f)
        {
            float yaw=aircraft.eulerAngles.y;
            Quaternion heading=Quaternion.Euler(0,yaw,0);
            if(!IsThirdPerson)
            {
                Quaternion rotation=tracked ? heading : heading * Quaternion.Euler(pitch,lookYaw,lookRoll);
                return new Pose(ClearCameraOffset(aircraft.position+Vector3.up*.30f,heading*Vector3.forward*.75f,.14f),rotation);
            }

            // The boom rotates about the aircraft, independent of the observer's gaze.
            // A sphere cast shortens the boom along that same sightline at obstructions.
            Quaternion orbit = heading * Quaternion.Euler(pitch,0,0);
            Vector3 offset = orbit * Vector3.back * ChaseDistance;
            Vector3 eye = ClearCameraOffset(aircraft.position,offset,.16f);
            Quaternion look = tracked ? heading : orbit * Quaternion.Euler(lookPitch,lookYaw,lookRoll);
            return new Pose(eye,look);
        }

        private Vector3 ClearCameraOffset(Vector3 anchor, Vector3 offset, float radius)
        {
            float distance = offset.magnitude;
            Vector3 direction = offset / distance;
            int hits = Physics.SphereCastNonAlloc(anchor,radius,direction,cameraHits,distance,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                var hit = cameraHits[i];
                if (hit.collider.transform.IsChildOf(aircraft)) continue;
                distance = Mathf.Min(distance,Mathf.Max(0f,hit.distance-.06f));
            }
            return anchor + direction * distance;
        }

        private Vector3 ClearQuestFailureGround(Vector3 viewpoint)
        {
            float terrain = solgaeMission.heightfield.Sample(viewpoint.x, viewpoint.z);
            float floor = terrain;
            var rayStart = new Vector3(viewpoint.x, Mathf.Max(viewpoint.y + .25f, terrain + 1f), viewpoint.z);
            int hits = Physics.RaycastNonAlloc(rayStart, Vector3.down, cameraHits, rayStart.y - terrain + .5f,
                Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < hits; i++)
            {
                var hit = cameraHits[i];
                if (hit.normal.y > .45f && !hit.collider.transform.IsChildOf(aircraft))
                    floor = Mathf.Max(floor, hit.point.y);
            }

            // Clamp the view anchor before applying the tracker offset so head and grip motion stay independent.
            viewpoint.y = Mathf.Max(viewpoint.y, floor + QuestFailureEyeClearance);
            return viewpoint;
        }

        private void Apply()
        {
            if(aircraft==null)return;
            if (IsThirdPerson && solgaeMission && orbitPitch < 4f)
            {
                // At touchdown, raise the boom instead of pulling it into the fuselage.
                float limit = Mathf.Clamp((.5f - solgaeMission.HeightAboveGround) / ChaseDistance, -1f, 1f);
                orbitPitch = Mathf.Max(orbitPitch, Mathf.Asin(limit)*Mathf.Rad2Deg);
            }
            var desktop=ViewPose(false,Pitch,desktopYaw,desktopRoll,freePitch);
            if (!Monitoring) transform.SetPositionAndRotation(desktop.position,desktop.rotation);
            if (!Monitoring && questOrigin!=null)
            {
                var tracked=ViewPose(true,Pitch);
                Vector3 viewpoint = tracked.position;
                if (UsesHeadTracking && solgaeMission && solgaeMission.State == FlightState.Failed)
                    viewpoint = ClearQuestFailureGround(viewpoint);
                questOrigin.SetPositionAndRotation(viewpoint + tracked.rotation * trackingAnchor.position,
                    tracked.rotation * trackingAnchor.rotation);
            }
            bool aircraftVisible=IsThirdPerson;
            if (visual != null && lastAircraftVisible != aircraftVisible)
            {
                visual.SetActive(true);
                droneRenderers ??= visual.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in droneRenderers)
                    renderer.shadowCastingMode = aircraftVisible ? UnityEngine.Rendering.ShadowCastingMode.On :
                        UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                lastAircraftVisible = aircraftVisible;
            }
        }
    }
}
