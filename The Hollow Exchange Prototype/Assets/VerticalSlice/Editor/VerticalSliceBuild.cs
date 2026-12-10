using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Fellowship.VerticalSlice.Editor
{
    public static class VerticalSliceBuild
    {
        // Batch equivalent: -executeMethod Fellowship.VerticalSlice.Editor.VerticalSliceBuild.BuildWindows
        // Optionally set -sliceOutput to the full path of the Windows executable.
        [MenuItem("Tools/The Hollow Exchange/Build Windows Slice")]
        public static void BuildWindows()
        {
            string[] arguments = Environment.GetCommandLineArgs();
            int outputOption = Array.IndexOf(arguments, "-sliceOutput");
            string output = Path.Combine(Application.dataPath, "../Builds/Windows/The Hollow Exchange.exe");
            if (outputOption >= 0)
            {
                if (outputOption + 1 >= arguments.Length ||
                    !string.Equals(Path.GetExtension(arguments[outputOption + 1]), ".exe", StringComparison.OrdinalIgnoreCase))
                    throw new BuildFailedException("-sliceOutput requires a Windows .exe path.");
                output = arguments[outputOption + 1];
            }
            Build(output, Array.Empty<string>());
        }

        public static void Build(string executable, string[] additionalDefines)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
            if (scenes.Length == 0)
                throw new BuildFailedException("Enable the slice entry scene in Build Profiles before building.");
            executable = Path.GetFullPath(executable);
            Directory.CreateDirectory(Path.GetDirectoryName(executable));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = executable,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
                extraScriptingDefines = additionalDefines
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build {report.summary.result} with {report.summary.totalErrors} errors.");
            Debug.Log($"Windows slice built at {executable} ({report.summary.totalErrors} errors).");
        }
    }
}
