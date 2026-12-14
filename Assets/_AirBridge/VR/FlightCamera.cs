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
        public float Pitch { get; private set; }
        internal bool UsesHeadTracking => questOrigin && questOrigin.gameObject.activeInHierarchy;
        private float DefaultPitch => IsThirdPerson && !solgaeMission ? 18f : 0f;
        public Pose TakeoffView(bool tracked) => ViewPose(tracked, DefaultPitch);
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
            if (!solgaeMission) Pitch = DefaultPitch;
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
            Pitch = Mathf.Clamp(Pitch + degrees, solgaeMission ? -89f : IsThirdPerson ? -15f : -75f,
                solgaeMission ? 89f : 75f);
        }

        internal void AdjustDesktopLook(float yaw, float pitch, float roll)
        {
            desktopYaw = Mathf.Repeat(desktopYaw + yaw, 360f);
            AdjustPitch(pitch);
            desktopRoll = Mathf.Repeat(desktopRoll + roll, 360f);
        }

        internal void ResetDesktopLook()
        {
            Pitch = DefaultPitch;
            desktopYaw = desktopRoll = 0f;
        }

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

        private Pose ViewPose(bool tracked, float pitch, float lookYaw = 0f, float lookRoll = 0f)
        {
            float yaw=aircraft.eulerAngles.y;
            Quaternion heading=Quaternion.Euler(0,yaw,0);
            Quaternion rotation=tracked ? heading : heading * Quaternion.Euler(pitch,lookYaw,lookRoll);
            if(!IsThirdPerson)
                return new Pose(ClearCameraOffset(aircraft.position+Vector3.up*.30f,heading*Vector3.forward*.75f,.14f),rotation);
            Vector3 target=aircraft.position+Vector3.up*.4f;
            Vector3 offset=tracked || solgaeMission ? heading*new Vector3(0,3,-8) : -(rotation*Vector3.forward)*8f;
            return new Pose(ClearCameraOffset(target,offset,.25f),rotation);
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
            var desktop=ViewPose(false,Pitch,desktopYaw,desktopRoll);
            transform.SetPositionAndRotation(desktop.position,desktop.rotation);
            if(questOrigin!=null)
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
