#if TEARABLEUI_META
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace TearableUI.EditorTools.Meta
{
    /// <summary>
    /// Builds the demo scene into its own Quest app (com.tearableui.vr.demo, "Tearable UI VR") at
    /// Builds/TearableUI_Demo.apk. The project's app id and name are put back afterwards and the Build
    /// Settings scene list is never touched, so the demo can live in a project that ships something else.
    /// </summary>
    public static class TearableUIDemoBuild
    {
        public const string Apk = "Builds/TearableUI_Demo.apk";
        public const string AppId = "com.tearableui.vr.demo";
        public const string AppName = "Tearable UI VR";
        public static string Status { get; private set; } = "idle";

        [MenuItem("Tools/Tearable UI VR/Build Demo APK (Meta Quest)", priority = 61)]
        public static void BuildApk()
        {
            if (!File.Exists(TearableUIDemoScene.ScenePath))
            {
                Status = "error: build the demo scene first (Tools > Tearable UI VR > Build Demo Scene)";
                Debug.LogError("[TearableUI] " + Status);
                return;
            }
            Status = "building";
            Directory.CreateDirectory(Path.GetDirectoryName(Apk));
            var nt = NamedBuildTarget.Android;
            string oldId = PlayerSettings.GetApplicationIdentifier(nt), oldName = PlayerSettings.productName;
            string result;
            try
            {
                PlayerSettings.SetApplicationIdentifier(nt, AppId);
                PlayerSettings.productName = AppName;
                var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { TearableUIDemoScene.ScenePath },
                    locationPathName = Apk,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                });
                var s = report.summary;
                result = $"{s.result} errors {s.totalErrors} size {s.totalSize / (1024f * 1024f):0.0} MB time {s.totalTime.TotalSeconds:0}s";
                if (s.result != BuildResult.Succeeded)
                    foreach (var step in report.steps)
                        foreach (var m in step.messages)
                            if (m.type == LogType.Error || m.type == LogType.Exception) result += "\n" + m.content;
            }
            catch (Exception e) { result = "exception " + e.Message; }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(nt, oldId);
                PlayerSettings.productName = oldName;
                AssetDatabase.SaveAssets();
            }
            Status = "done " + result;
            Debug.Log("[TearableUI] build " + result);
        }

        /// <summary>Starts the build on the next editor tick, so a command-line call can return at once.</summary>
        public static string BuildApkDeferred()
        {
            Status = "queued";
            EditorApplication.delayCall += BuildApk;
            return Status;
        }
    }
}
#endif
