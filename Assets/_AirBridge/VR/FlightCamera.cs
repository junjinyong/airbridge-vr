using UnityEngine;

namespace AirBridge.VR
{
    /// <summary>Yaw-stabilized PC gimbal and Quest origin. Tracked head pose is never overwritten.</summary>
    public sealed class FlightCamera : MonoBehaviour
    {
        public Transform aircraft;
        public GameObject visual;
        public Transform questOrigin;
        public bool IsThirdPerson { get; private set; }
        public float Pitch { get; private set; }
        public Pose TakeoffView(bool tracked) => ViewPose(tracked, IsThirdPerson ? 18f : 0f);
        public void ResetMissionView() { IsThirdPerson=false; Pitch=0; lastChase=null; }
        public void ToggleView() { IsThirdPerson=!IsThirdPerson;Pitch=IsThirdPerson?18:0;Apply(); }
        public void ResetLook() { Pitch=IsThirdPerson?18:0;Apply(); }
        public void AdjustPitch(float degrees) { Pitch=Mathf.Clamp(Pitch+degrees,IsThirdPerson?-15:-75,75); }
        private Renderer[] droneRenderers;
        private bool? lastChase;
        private void OnEnable() { lastChase = null; }
        private void LateUpdate() { Apply(); }
        private Pose ViewPose(bool tracked, float pitch)
        {
            float yaw=aircraft.eulerAngles.y;
            Quaternion heading=Quaternion.Euler(0,yaw,0);
            Quaternion rotation=tracked ? heading : Quaternion.Euler(pitch,yaw,0);
            if(!IsThirdPerson)
                return new Pose(aircraft.position+heading*new Vector3(0,.15f,.75f),rotation);
            Vector3 target=aircraft.position+Vector3.up*.4f;
            Vector3 offset=tracked ? heading*new Vector3(0,3,-8) : -(rotation*Vector3.forward)*8f;
            if(Physics.SphereCast(target,.25f,offset.normalized,out var hit,offset.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                offset=offset.normalized*Mathf.Max(.6f,hit.distance-.2f);
            return new Pose(target+offset,rotation);
        }

        private void Apply()
        {
            if(aircraft==null)return;
            var desktop=ViewPose(false,Pitch);
            transform.SetPositionAndRotation(desktop.position,desktop.rotation);
            if(questOrigin!=null)
            {
                var tracked=ViewPose(true,Pitch);
                questOrigin.SetPositionAndRotation(tracked.position,tracked.rotation);
            }
            if (visual != null && lastChase != IsThirdPerson)
            {
                visual.SetActive(true);
                droneRenderers ??= visual.GetComponentsInChildren<Renderer>(true);
                foreach (var renderer in droneRenderers)
                    renderer.shadowCastingMode = IsThirdPerson ? UnityEngine.Rendering.ShadowCastingMode.On :
                        UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
                lastChase = IsThirdPerson;
            }
        }
    }
}
