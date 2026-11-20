using System;
using System.Linq;
using AirBridge.Mission;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>GUID-preserving correction of the prototype patient's imported forward axis.</summary>
public static class CorrectPatientPose
{
    public static string Apply()
    {
        if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");
        const string path="Assets/_AirBridge/Environment/Flight/Prefabs/ClothedPatient.prefab";
        var prefab=PrefabUtility.LoadPrefabContents(path);
        try
        {
            prefab.transform.rotation=Quaternion.Euler(90,0,0);
            Ground(prefab,Vector3.zero);PrefabUtility.SaveAsPrefabAsset(prefab,path);
        }
        finally {PrefabUtility.UnloadPrefabContents(prefab);}
        var mission=UnityEngine.Object.FindFirstObjectByType<FlightMission>();
        var patient=UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include,FindObjectsSortMode.None)
            .Select(t=>t.gameObject).FirstOrDefault(go=>PrefabUtility.GetNearestPrefabInstanceRoot(go)==go
                && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go)==path);
        if(mission==null || patient==null)throw new InvalidOperationException("Open saved Part2Flight with its patient prefab instance.");
        patient.transform.rotation=Quaternion.Euler(90,0,0);
        Ground(patient,mission.destination.position+new Vector3(9,-.025f,-3));
        AirBridge.Editor.FlightSitePlacement.Fit(mission);
        EditorUtility.SetDirty(mission);EditorSceneManager.MarkSceneDirty(mission.gameObject.scene);
        EditorSceneManager.SaveScene(mission.gameObject.scene);AssetDatabase.SaveAssets();
        return "Patient is face-up; existing prefab and scene GUIDs preserved.";
    }
    private static void Ground(GameObject go,Vector3 at)
    {
        var rs=go.GetComponentsInChildren<Renderer>(true);var b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
        go.transform.position+=at-new Vector3(b.center.x,b.min.y,b.center.z);
    }
}
