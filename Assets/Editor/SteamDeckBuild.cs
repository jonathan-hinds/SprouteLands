using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

namespace MyProject.Editor
{
    public static class SteamDeckBuild
    {
        private const string OutputDirectory = "Builds/SteamDeckLinux";
        private const string ExecutableName = "MyProject.x86_64";

        [MenuItem("Build/Steam Deck/Linux x86_64")]
        public static void BuildSteamDeckLinux()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new BuildFailedException("Steam Deck build failed: no enabled scenes are listed in Editor Build Settings.");

            Directory.CreateDirectory(OutputDirectory);

            BuildPlayerOptions options = new()
            {
                scenes = scenes,
                locationPathName = Path.Combine(OutputDirectory, ExecutableName),
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Steam Deck build failed with result {summary.result}.");

            UnityEngine.Debug.Log($"Steam Deck Linux build written to {Path.GetFullPath(OutputDirectory)}");
        }
    }
}
