using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Umbral.EditorTools
{
    public static class UmbralLinuxBuild
    {
        public const string OutputPath = "Builds/Linux/THARVOK.x86_64";

        [MenuItem("Umbral/Build/Linux x64")]
        public static void Build()
        {
            BrandingSetup.Apply();
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
                throw new System.InvalidOperationException("No enabled scenes in EditorBuildSettings.");

            Directory.CreateDirectory(Path.GetDirectoryName(OutputPath));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = OutputPath,
                target = BuildTarget.StandaloneLinux64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.InvalidOperationException(
                    "Linux build failed: " + report.summary.result
                    + " errors=" + report.summary.totalErrors);
            }

            UnityEngine.Debug.Log("[Umbral] Linux build finished: " + Path.GetFullPath(OutputPath));
        }
    }
}
