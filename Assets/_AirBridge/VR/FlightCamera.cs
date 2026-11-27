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
        public void ToggleView() { IsThirdPerson=!IsThirdPerson;Pitch=IsThirdPerson?18:0;Apply(); }
        public void ResetLook() { Pitch=IsThirdPerson?18:0;Apply(); }
        public void AdjustPitch(float degrees) { Pitch=Mathf.Clamp(Pitch+degrees,IsThirdPerson?-15:-75,75); }
        private Renderer[] droneRenderers;
        private bool? lastChase;
        private void OnEnable() { lastChase = null; }
        private void LateUpdate() { Apply(); }
        private void Apply()
        {
            if(aircraft==null)return;
            float yaw=aircraft.eulerAngles.y;
            Quaternion rotation=Quaternion.Euler(Pitch,yaw,0);
            if(IsThirdPerson)
            {
                Vector3 target=aircraft.position+Vector3.up*0.4f;
                Vector3 offset=-(rotation*Vector3.forward)*8f;
                if(Physics.SphereCast(target,0.25f,offset.normalized,out var hit,offset.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    offset=offset.normalized*Mathf.Max(0.6f,hit.distance-0.2f);
                transform.SetPositionAndRotation(target+offset,rotation);
            }
            else transform.SetPositionAndRotation(aircraft.position+Quaternion.Euler(0,yaw,0)*new Vector3(0,0.15f,0.75f),rotation);
            if(questOrigin!=null)
            {
                Quaternion heading=Quaternion.Euler(0,yaw,0);
                Vector3 target=aircraft.position+Vector3.up*.4f;
                Vector3 offset=heading*new Vector3(0,3,-8);
                if(IsThirdPerson && Physics.SphereCast(target,.25f,offset.normalized,out var hit,offset.magnitude,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                    offset=offset.normalized*Mathf.Max(.6f,hit.distance-.2f);
                questOrigin.SetPositionAndRotation(IsThirdPerson?target+offset:aircraft.position+heading*new Vector3(0,.15f,.75f),heading);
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
