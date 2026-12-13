using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace HollowExchange.EditorTools
{
    /// <summary>Builds the Windows player (the Shop scene only) into Builds/Windows next to Assets. Builds/ is ignored by git.</summary>
    public static class WindowsBuild
    {
        public const string ExeName = "HollowExchange.exe";

        public static string OutputFolder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "Windows");

        [MenuItem("Hollow Exchange/Phase 16/Build Windows Player")]
        public static void BuildMenu() => Build();

        /// <summary>Builds the player and returns the report's summary line.</summary>
        public static string Build()
        {
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ShopSceneBuilder.ScenePath },
                locationPathName = Path.Combine(OutputFolder, ExeName),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var summary = BuildPipeline.BuildPlayer(options).summary;
            string line = "[Build] " + summary.result + " in " + summary.totalTime.TotalSeconds.ToString("0") + " s, " +
                          (summary.totalSize / (1024 * 1024)) + " MB, " + summary.totalErrors + " error(s), at " + options.locationPathName;
            if (summary.result == BuildResult.Succeeded) Debug.Log(line);
            else Debug.LogError(line);
            return line;
        }
    }
}
