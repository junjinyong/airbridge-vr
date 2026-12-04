using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace AirBridge.Editor
{
    public static class FlightBuild
    {
        public const string ScenePath="Assets/_AirBridge/Scenes/Part2Flight.unity";
        public const string RescueScenePath="Assets/_AirBridge/Scenes/RescueMission.unity";
        [MenuItem("AirBridge/Part 2/Open Flight Demo")]
        public static void Open() { if(UnityEditor.EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath); }
        [MenuItem("AirBridge/Rescue Mission/Open Full Demo")]
        public static void OpenRescue()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Stop Play first.");
            if (UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                UnityEditor.SceneManagement.EditorSceneManager.OpenScene(RescueScenePath);
        }
        [MenuItem("AirBridge/Part 2/Build Quest APK")]
        public static void BuildAndroid() => BuildAndroid(false);
        [MenuItem("AirBridge/Rescue Mission/Build Quest APK")]
        public static void BuildRescueAndroid() => BuildAndroid(true);

        private static void BuildAndroid(bool fullMission)
        {
            var scenes=new System.Collections.Generic.List<string>();
            if (fullMission) scenes.Add(RescueScenePath);
            else
            {
                scenes.Add(ScenePath);
                for(int z=0;z<4;z++)for(int x=0;x<4;x++)scenes.Add($"Assets/_AirBridge/Scenes/GangwonTiles/Inje_{x}_{z}.unity");
            }
            string name = fullMission ? "RescueMission" : "Part2";
            string folder = $"Artifacts/Builds/{name}/Android";
            Directory.CreateDirectory(folder);
            var report=BuildPipeline.BuildPlayer(scenes.ToArray(),$"{folder}/AirBridge{name}.apk",BuildTarget.Android,BuildOptions.Development);
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException($"{name} Android build failed.");
        }
    }
}
