using System;
using AirBridge.UI;
using AirBridge.VR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;
using UnityEngine.SceneManagement;
using Unity.XR.CoreUtils;

/// <summary>Explicit, repeatable XR migration of the saved flight scene; never regenerates its content.</summary>
public static class ConfigurePart2Quest
{
    public static string Run()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        for(int i=0;i<SceneManager.sceneCount;i++)if(SceneManager.GetSceneAt(i).isDirty)throw new InvalidOperationException("Save open scenes first.");
        var scene=EditorSceneManager.OpenScene("Assets/_AirBridge/Scenes/Part2Flight.unity");
        var view=UnityEngine.Object.FindFirstObjectByType<FlightCamera>();
        var hud=UnityEngine.Object.FindFirstObjectByType<FlightHud>();
        var presentation=view.GetComponent<FlightQuestPresentation>();
        if(presentation==null)
        {
            var quest=new GameObject("Quest Flight Origin");quest.SetActive(false);
            var offset=new GameObject("Camera Offset");offset.transform.SetParent(quest.transform,false);
            var hmd=new GameObject("Quest Flight Camera",typeof(Camera),typeof(AudioListener));hmd.transform.SetParent(offset.transform,false);hmd.tag="MainCamera";
            var camera=hmd.GetComponent<Camera>();camera.CopyFrom(view.GetComponent<Camera>());
            var driver=hmd.AddComponent<TrackedPoseDriver>();
            driver.positionInput=new InputActionProperty(new InputAction("Position",InputActionType.Value,"<XRHMD>/centerEyePosition",expectedControlType:"Vector3"));
            driver.rotationInput=new InputActionProperty(new InputAction("Rotation",InputActionType.Value,"<XRHMD>/centerEyeRotation",expectedControlType:"Quaternion"));
            driver.trackingStateInput=new InputActionProperty(new InputAction("Tracking",InputActionType.Value,"<XRHMD>/trackingState",expectedControlType:"Integer"));
            var origin=quest.AddComponent<XROrigin>();origin.CameraFloorOffsetObject=offset;origin.Camera=camera;
            origin.RequestedTrackingOriginMode=XROrigin.TrackingOriginMode.Device;origin.CameraYOffset=0;
            presentation=view.gameObject.AddComponent<FlightQuestPresentation>();
            presentation.desktopCamera=view.GetComponent<Camera>();presentation.questCamera=camera;presentation.questOrigin=quest;presentation.hud=hud.GetComponent<Canvas>();
            view.questOrigin=quest.transform;
        }
        // Camera.CopyFrom also copies the source transform. Tracking must start in local space.
        presentation.questCamera.transform.SetLocalPositionAndRotation(Vector3.zero,Quaternion.identity);
        view.questOrigin.SetPositionAndRotation(view.transform.position,Quaternion.Euler(0,view.aircraft.eulerAngles.y,0));
        const string materialPath="Assets/_AirBridge/Environment/Flight/Materials/QuestHudOverlay.mat";
        var material=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(material==null)
        {
            material=new Material(Shader.Find("AirBridge/Flight HUD Overlay")){name="Quest HUD Overlay"};
            AssetDatabase.CreateAsset(material,materialPath);
        }
        presentation.questHudMaterial=material;
        hud.presentation=presentation;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
        return "Part2Flight saved: native Android XR, yaw-stabilized first/chase origin, tracked head pose, world-space HUD; desktop retained.";
    }
}
