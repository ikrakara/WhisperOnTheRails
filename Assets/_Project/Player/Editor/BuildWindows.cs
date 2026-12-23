using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace WhisperOnTheRails.PlayerEditor
{
    // One click Windows standalone build of every enabled scene in the build list (MainMenu, L1, L2).
    // Output: Builds/Windows/WhisperOnTheRails.exe (the Builds folder is ignored by Git).
    public static class BuildWindows
    {
        [MenuItem("Tools/WhisperOnTheRails/Build/Windows Build")]
        public static void Run()
        {
            string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = "Builds/Windows/WhisperOnTheRails.exe",
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log("[Build] " + s.result + ": " + scenes.Length + " scenes, " + (s.totalSize / (1024 * 1024)) + " MB, "
                + s.totalErrors + " errors, " + s.totalWarnings + " warnings, " + s.totalTime.TotalSeconds.ToString("0") + " s -> " + options.locationPathName);
        }
    }
}
