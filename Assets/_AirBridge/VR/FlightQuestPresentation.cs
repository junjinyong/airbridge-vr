using UnityEngine;
using UnityEngine.UI;

namespace AirBridge.VR
{
    /// <summary>Selects the shared mission's desktop or native Android XR presentation.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class FlightQuestPresentation : MonoBehaviour
    {
        public Camera desktopCamera,questCamera;
        public GameObject questOrigin;
        public Canvas hud;
        public Material questHudMaterial;
        public bool IsQuest { get; private set; }
        private Transform originalHudParent;
        private Graphic[] graphics;
        private Material[] desktopMaterials;
        private void Awake()
        {
            originalHudParent=hud.transform.parent;
            graphics=hud.GetComponentsInChildren<Graphic>(true);
            desktopMaterials=new Material[graphics.Length];
            for(int i=0;i<graphics.Length;i++)desktopMaterials[i]=graphics[i].material;
            ConfigureForPlatform(Application.platform==RuntimePlatform.Android && !Application.isEditor);
        }

        public void ConfigureForPlatform(bool useQuest)
        {
            IsQuest=useQuest;
            desktopCamera.enabled=!useQuest;
            desktopCamera.GetComponent<AudioListener>().enabled=!useQuest;
            questOrigin.SetActive(useQuest);
            var rect=(RectTransform)hud.transform;
            hud.GetComponent<CanvasScaler>().enabled=!useQuest;
            hud.GetComponent<GraphicRaycaster>().enabled=!useQuest;
            for(int i=0;i<graphics.Length;i++)graphics[i].material=useQuest?questHudMaterial:desktopMaterials[i];
            if(useQuest)
            {
                hud.renderMode=RenderMode.WorldSpace;
                hud.worldCamera=questCamera;
                rect.SetParent(questCamera.transform,false);
                rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;
                rect.sizeDelta=new Vector2(1280,720);
                rect.localPosition=new Vector3(0,0,2);
                rect.localRotation=Quaternion.identity;
                rect.localScale=Vector3.one*.0025f;
            }
            else
            {
                rect.SetParent(originalHudParent,false);
                rect.localScale=Vector3.one;
                hud.renderMode=RenderMode.ScreenSpaceOverlay;
                hud.worldCamera=null;
            }
        }
    }
}
