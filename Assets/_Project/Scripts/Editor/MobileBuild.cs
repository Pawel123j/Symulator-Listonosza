using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Listonosz.EditorTools
{
    /// <summary>
    /// Build paczki APK na Androida: ustawia parametry gracza (nazwa, identyfikator, orientacja),
    /// po czym buduje scenę Playground do Builds/Listonosz.apk. Uruchamiać z aktywną platformą Android
    /// (np. -buildTarget Android) — pierwszy build IL2CPP bywa długi i wymaga modułu Android (SDK/NDK).
    /// </summary>
    public static class MobileBuild
    {
        private const string ScenePath = "Assets/_Project/Scenes/Playground.unity";

        [MenuItem("Listonosz/Build APK (Android)")]
        public static void BuildAndroid()
        {
            PlayerSettings.companyName = "Listonosz";
            PlayerSettings.productName = "Symulator Listonosza";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.listonosz.symulator");
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel25;

            // IL2CPP, ARM64 for phones + x86_64 so the same APK runs natively on the CI emulator.
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.X86_64;
            EditorUserBuildSettings.buildAppBundle = false;

            // CI (game-ci/unity-builder) passes -customBuildPath; locally the APK goes to Builds/.
            string apk = CommandLineValue("-customBuildPath") ?? Path.Combine("Builds", "Listonosz.apk");
            string dir = Path.GetDirectoryName(apk);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                Debug.Log($"[Listonosz] APK ZBUDOWANY: {apk} ({summary.totalSize} bajtow).");
            }
            else
            {
                Debug.LogError($"[Listonosz] Build APK NIEUDANY: {summary.result}, bledow: {summary.totalErrors}.");
                if (Application.isBatchMode)
                {
                    EditorApplication.Exit(1); // CI must see a failed build as a failed job
                }
            }
        }

        private static string CommandLineValue(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                {
                    return args[i + 1];
                }
            }

            return null;
        }
    }
}
