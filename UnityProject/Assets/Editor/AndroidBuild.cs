#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace NeonDrive.Editor
{
    public static class AndroidBuild
    {
        public static void BuildAndroid()
        {
            Sprint1SceneBuilder.Build();
            const string scenePath = "Assets/NeonDriveGenerated/Sprint1_Drive.unity";
            const string output = "Builds/Android/NeonDrive.apk";
            Directory.CreateDirectory("Builds/Android");
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.productName = "NEON DRIVE";
            PlayerSettings.companyName = "Neon Drive Studio";
            PlayerSettings.applicationIdentifier = "com.neondrive.racing";
            PlayerSettings.bundleVersion = "0.2.0";
            PlayerSettings.Android.minSdkVersion = Android最低Sdk();
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            var options = new BuildPlayerOptions
            {
                scenes = new[] { scenePath },
                locationPathName = output,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new System.Exception("Android build failed: " + report.summary.result);
            Debug.Log("NEON DRIVE APK created: " + Path.GetFullPath(output));
        }

        private static Android最低Sdk Android最低Sdk()
        {
            return Android最低Sdk.AndroidApiLevel23;
        }
    }
}
#endif
