// Android - builds the ARM64 APK (IL2CPP) from the current Game.unity scene.
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod AndroidBuild.BuildApk -logFile <log>
// Output: Builds/Android/PhoneShopSimulator.apk
// Requirements: OpenJDK 17 + Android SDK + Android NDK r27c visible to the Editor
// (AndroidPlayer\OpenJDK, AndroidPlayer\SDK, AndroidPlayer\NDK - the default locations used by Unity Hub installs).
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class AndroidBuild
{
    public const string ScenePath = "Assets/Scenes/Game.unity";
    public const string PackageName = "com.defaultcompany.phoneshopsimulator";
    public const string ApkName = "PhoneShopSimulator.apk";

    [MenuItem("Phone Shop/Build Android APK (ARM64)")]
    public static void BuildApk()
    {
        try
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string outDir = Path.Combine(repoRoot, "Builds", "Android");
            Directory.CreateDirectory(outDir);
            string apkPath = Path.Combine(outDir, ApkName);
            if (File.Exists(apkPath)) File.Delete(apkPath);

            string sceneAbs = Path.Combine(Application.dataPath, "..", ScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sceneAbs)) throw new Exception("Game scene missing: " + ScenePath);

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                Debug.Log("ANDROID_BUILD_SWITCH_TARGET from=" + EditorUserBuildSettings.activeBuildTarget);
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                Debug.Log("ANDROID_BUILD_SWITCH_TARGET done switched=" + switched + " active=" + EditorUserBuildSettings.activeBuildTarget);
                if (!switched || EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                    throw new Exception("Could not switch active build target to Android");
            }

            // ---- player identity
            PlayerSettings.companyName = "DefaultCompany";
            PlayerSettings.productName = "Phone Shop Simulator";
            PlayerSettings.bundleVersion = "1.0.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            var nbt = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetApplicationIdentifier(nbt, PackageName);

            // ---- scripting: IL2CPP + ARM64 (64-bit; Mono is not available on Android in Unity 6)
            PlayerSettings.SetScriptingBackend(nbt, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;

            // ---- landscape-only 16:9 (rotates between LandscapeLeft / LandscapeRight, never portrait)
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.useAnimatedAutorotation = false;

            // ---- rendering: OpenGL ES 3 (broadest support on low-end phones; URP supports it)
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3 });

            // ---- installable APK (not an AAB / Gradle project); Unity signs with the debug keystore unless a custom one is set
            EditorUserBuildSettings.buildAppBundle = false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject = false;
            PlayerSettings.Android.useCustomKeystore = false;
            // ---- branding: game launcher icon instead of the default Unity icon, no Unity splash screen
            AppBranding.ApplyAndroid();
            AssetDatabase.SaveAssets();

            Debug.Log("ANDROID_BUILD_SETTINGS pkg=" + PlayerSettings.GetApplicationIdentifier(nbt) +
                      " backend=" + PlayerSettings.GetScriptingBackend(nbt) +
                      " abi=" + PlayerSettings.Android.targetArchitectures +
                      " minSdk=" + (int)PlayerSettings.Android.minSdkVersion +
                      " targetSdk=" + PlayerSettings.Android.targetSdkVersion +
                      " orient=" + PlayerSettings.defaultInterfaceOrientation +
                      " rotL=" + PlayerSettings.allowedAutorotateToLandscapeLeft + "/" + PlayerSettings.allowedAutorotateToLandscapeRight +
                      " rotP=" + PlayerSettings.allowedAutorotateToPortrait + "/" + PlayerSettings.allowedAutorotateToPortraitUpsideDown);

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None,
            };
            DateTime t0 = DateTime.Now;
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;
            long apkBytes = File.Exists(apkPath) ? new FileInfo(apkPath).Length : 0;
            if (s.result == BuildResult.Succeeded && apkBytes > 0)
            {
                Debug.Log("ANDROID_BUILD_OK apk=" + apkPath + " apkBytes=" + apkBytes + " mib=" + (apkBytes / 1048576.0).ToString("F1") +
                          " result=" + s.result + " reportSize=" + s.totalSize + " wall=" + (DateTime.Now - t0).TotalSeconds.ToString("F1") +
                          "s errors=" + s.totalErrors + " warnings=" + s.totalWarnings);
                return;
            }
            Debug.LogError("ANDROID_BUILD_FAIL result=" + s.result + " apkExists=" + File.Exists(apkPath) + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings);
            EditorApplication.Exit(1);
        }
        catch (Exception e)
        {
            Debug.LogError("ANDROID_BUILD_FAIL " + e);
            EditorApplication.Exit(1);
        }
    }
}
