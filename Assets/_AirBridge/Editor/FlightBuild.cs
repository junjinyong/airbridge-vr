using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace AirBridge.Editor
{
    public static class FlightBuild
    {
        public const string ScenePath="Assets/_AirBridge/Scenes/Part2Flight.unity";
        [MenuItem("AirBridge/Part 2/Open Flight Demo")]
        public static void Open() { if(UnityEditor.EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play first.");UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath); }
        [MenuItem("AirBridge/Part 2/Build Android (PC presentation, XR pending)")]
        public static void BuildAndroid()
        {
            var scenes=new System.Collections.Generic.List<string>{ScenePath};
            for(int z=0;z<4;z++)for(int x=0;x<4;x++)scenes.Add($"Assets/_AirBridge/Scenes/GangwonTiles/Inje_{x}_{z}.unity");
            Directory.CreateDirectory("Artifacts/Builds/Part2/Android");
            var report=BuildPipeline.BuildPlayer(scenes.ToArray(),"Artifacts/Builds/Part2/Android/AirBridgePart2.apk",BuildTarget.Android,BuildOptions.Development);
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Part 2 Android build failed.");
        }
    }
}
