using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace MagicalCube.EditorTools
{
    public static class BuildPlayerMenu
    {
        const string ScenePath = "Assets/MagicalCube/Scenes/MagicalCube_Cinematic.unity";

        [MenuItem("Magical Cube/Build Windows Player (PC)", priority = 20)]
        public static void BuildWindows()
        {
            Build(BuildTarget.StandaloneWindows64, "Build/Windows/MagicalDefaultCube.exe");
        }

        [MenuItem("Magical Cube/Build Player For This Computer", priority = 21)]
        public static void BuildForThisComputer()
        {
            switch (Application.platform)
            {
                case RuntimePlatform.OSXEditor:
                    Build(BuildTarget.StandaloneOSX, "Build/macOS/MagicalDefaultCube.app");
                    break;
                case RuntimePlatform.LinuxEditor:
                    Build(BuildTarget.StandaloneLinux64, "Build/Linux/MagicalDefaultCube.x86_64");
                    break;
                default:
                    BuildWindows();
                    break;
            }
        }

        static void Build(BuildTarget target, string location)
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = location,
                target = target,
                targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
            {
                Debug.Log("[Magical Cube] Build succeeded: " + location + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
                if (!Application.isBatchMode)
                {
                    EditorUtility.RevealInFinder(location);
                }
            }
            else
            {
                Debug.LogError("[Magical Cube] Build failed (" + report.summary.result + "). For a Windows build from another OS, "
                    + "install 'Windows Build Support (Mono)' for this Unity version in Unity Hub.");
            }
        }
    }
}
