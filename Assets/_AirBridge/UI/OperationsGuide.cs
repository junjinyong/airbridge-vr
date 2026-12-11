using AirBridge.Mission;
using UnityEngine;

namespace AirBridge.UI
{
    /// <summary>Physical cues for the next action in the Solgae operations bay.</summary>
    public sealed class OperationsGuide : MonoBehaviour
    {
        [SerializeField] private RescueScenario scenario;
        [SerializeField] private GameObject phoneIndicator, shelfWorkLight;

        public void Bind(RescueScenario mission, GameObject phone, GameObject shelf)
        {
            scenario = mission;
            phoneIndicator = phone;
            shelfWorkLight = shelf;
        }

        private void LateUpdate()
        {
            var phase = scenario.Phase;
            Show(phoneIndicator, phase == RescuePhase.AnswerPhone);
            Show(shelfWorkLight, phase == RescuePhase.CollectSupply);
        }

        private static void Show(GameObject indicator, bool on)
        {
            if (indicator.activeSelf != on) indicator.SetActive(on);
        }
    }
}
