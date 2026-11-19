using UnityEngine;

namespace AirBridge.VR
{
    /// <summary>PC gimbal view: aircraft yaw follows physics; camera pitch is independent of aircraft tilt.</summary>
    public sealed class FlightCamera : MonoBehaviour
    {
        public Transform aircraft;
        public GameObject visual;
        public bool IsThirdPerson { get; private set; }
        public float Pitch { get; private set; }
        public void ToggleView() { IsThirdPerson=!IsThirdPerson;Pitch=IsThirdPerson?18:0;Apply(); }
        public void ResetLook() { Pitch=IsThirdPerson?18:0;Apply(); }
        public void AdjustPitch(float degrees) { Pitch=Mathf.Clamp(Pitch+degrees,IsThirdPerson?-15:-75,75); }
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
            if(visual!=null && visual.activeSelf!=IsThirdPerson)visual.SetActive(IsThirdPerson);
        }
    }
}
