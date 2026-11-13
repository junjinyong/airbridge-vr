using AirBridge.Drone;
using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.UI
{
    public sealed class WorkflowDemoReadout : MonoBehaviour
    {
        [SerializeField] private WorkflowDemoDrone drone;
        [SerializeField] private Text readout;
        private float nextRefresh;

        public void Configure(WorkflowDemoDrone target, Text output)
        {
            drone = target;
            readout = output;
        }

        private void Update()
        {
            if (drone == null || readout == null || Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + 0.1f;
            Vector3 p = drone.transform.position;
            readout.text = $"DRONE  X {p.x:0.0}   Y {p.y:0.0}   Z {p.z:0.0}     |     LIVE  {Time.timeSinceLevelLoad:0.0}s";
        }
    }
}
