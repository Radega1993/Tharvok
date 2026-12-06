using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Umbral.EditorTools
{
    public static class UmbralDesktopBuild
    {
        [MenuItem("Umbral/Build/Windows x64")]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Builds/Windows/BastionesDelUmbral.exe");
        }

        [MenuItem("Umbral/Build/Desktop dev")]
        public static void BuildDesktop()
        {
            Build(BuildTarget.StandaloneLinux64, UmbralLinuxBuild.OutputPath);
            BuildWindows();
        }

        static void Build(BuildTarget target, string outputPath)
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new System.InvalidOperationException("Build target is not installed: " + target);

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();
            if (scenes.Length == 0)
                throw new System.InvalidOperationException("No enabled scenes in EditorBuildSettings.");

            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = outputPath,
                target = target,
                options = BuildOptions.Development
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
            {
                throw new System.InvalidOperationException(
                    target + " build failed: " + report.summary.result
                    + " errors=" + report.summary.totalErrors);
            }

            Debug.Log("[Umbral] Desktop build finished: " + Path.GetFullPath(outputPath));
        }
    }
}
