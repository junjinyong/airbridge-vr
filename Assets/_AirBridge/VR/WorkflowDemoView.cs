using UnityEngine;

namespace AirBridge.VR
{
    public sealed class WorkflowDemoView : MonoBehaviour
    {
        [SerializeField] private GameObject desktopView;
        [SerializeField] private GameObject questView;

        public void Configure(GameObject desktop, GameObject quest)
        {
            desktopView = desktop;
            questView = quest;
        }

        private void Awake()
        {
            bool useQuest = Application.platform == RuntimePlatform.Android && !Application.isEditor;
            desktopView.SetActive(!useQuest);
            questView.SetActive(useQuest);
            Debug.Log($"AirBridge workflow demo: {(useQuest ? "Quest/OpenXR" : "desktop")} view active.");
        }
    }
}
