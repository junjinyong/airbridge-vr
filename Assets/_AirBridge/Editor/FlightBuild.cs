using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.Rendering;
using UnityEngine;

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

        [MenuItem("AirBridge/Rescue Mission/Build Linux demo")]
        public static void BuildRescueLinux() => BuildLinux("Artifacts/Builds/RescueMission/Linux");

        [MenuItem("AirBridge/Rescue Mission/Build Flight Challenge Linux demo")]
        public static void BuildChallengeLinux()
        {
            // Let a CLI validation build use a fresh directory alongside the last demo.
            var args = System.Environment.GetCommandLineArgs();
            int output = Array.IndexOf(args, "-buildOutput");
            if (output>=0 && output+1<args.Length)
            {
                BuildLinuxPlayer(Path.GetFullPath(args[output+1]));
                return;
            }
            BuildLinux("Artifacts/Builds/RescueMission/FlightChallenge/Linux");
        }

        private static void BuildLinux(string folder) => BuildLinuxPlayer(Path.Combine(folder,"AirBridge.x86_64"));

        private static void BuildLinuxPlayer(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var report=BuildPipeline.BuildPlayer(new[]{RescueScenePath},path,
                BuildTarget.StandaloneLinux64,BuildOptions.None);
            if(report.summary.result!=BuildResult.Succeeded)throw new InvalidOperationException("Solgae Linux build failed.");
        }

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

    // URP's TextureXR rejects single-pass instancing on OpenGL Core.
    // Keep its mono copy passes and the full Vulkan/Quest keyword set.
    internal sealed class LinuxGlCopyVariants : IPreprocessShaders
    {
        public int callbackOrder => 0;

        public void OnProcessShader(Shader shader, ShaderSnippetData snippet, IList<ShaderCompilerData> variants)
        {
            if (shader.name is not ("Hidden/CoreSRP/CoreCopy" or "Hidden/Universal/CoreBlitColorAndDepth")) return;
            var stereo=shader.keywordSpace.FindKeyword("STEREO_INSTANCING_ON");
            if (!stereo.isValid) return;
            for (int i=variants.Count-1; i>=0; i--)
            {
                var variant=variants[i];
                if (variant.buildTarget==BuildTarget.StandaloneLinux64 && variant.shaderCompilerPlatform==ShaderCompilerPlatform.OpenGLCore &&
                    variant.shaderKeywordSet.IsEnabled(stereo)) variants.RemoveAt(i);
            }
        }
    }
}
