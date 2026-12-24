// AI-assisted: written with Claude Code / Gemini and reviewed, tested and edited by Team Triple T. See Docs/AI_PROMPT_LOG.md
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Windows player build. Menu: Night Shift > Build Windows Player.
    /// Also runs automatically after a domain reload when the file Library/nightshift_build_request exists
    /// (lets a tool queue a build while the editor only compiles on focus).
    /// </summary>
    [InitializeOnLoad]
    public static class NightShiftBuilder
    {
        private const string OutputDir  = "Builds/Windows";
        private const string OutputExe  = OutputDir + "/NightShift.exe";
        private const string RequestFlag = "Library/nightshift_build_request";

        static NightShiftBuilder()
        {
            if (!File.Exists(RequestFlag)) return;
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists(RequestFlag)) return;
                File.Delete(RequestFlag);
                Build();
            };
        }

        [MenuItem("Night Shift/Build Windows Player")]
        public static void Build()
        {
            if (EditorApplication.isCompiling || EditorApplication.isPlaying)
            {
                Debug.LogWarning("[Builder] Editor busy (compiling or playing); build skipped.");
                return;
            }

            Directory.CreateDirectory(OutputDir);
            var options = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/NightShiftCafe.unity" },
                locationPathName = OutputExe,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            string msg = $"[Builder] {s.result} in {s.totalTime.TotalSeconds:F0}s, {s.totalSize / (1024 * 1024)} MB, errors={s.totalErrors} -> {OutputExe}";
            if (s.result == BuildResult.Succeeded) Debug.Log(msg); else Debug.LogError(msg);
            File.WriteAllText("Library/nightshift_build_result.txt", msg);
        }
    }
}
