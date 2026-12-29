// PC - builds the Windows 64-bit standalone player from the current Game.unity scene.
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod PCBuild.BuildWindows -logFile <log>
// Output: Builds/PC/PhoneShopSimulator_Win64/PhoneShopSimulator.exe (+ PhoneShopSimulator_Data, UnityPlayer.dll, ...)
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

public static class PCBuild
{
    public const string ScenePath = "Assets/Scenes/Game.unity";

    [MenuItem("Phone Shop/Build Windows PC (x64)")]
    public static void BuildWindows()
    {
        try
        {
            string repoRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", ".."));
            string outDir = Path.Combine(repoRoot, "Builds", "PC", "PhoneShopSimulator_Win64");
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "PhoneShopSimulator.exe");

            string sceneAbs = Path.Combine(Application.dataPath, "..", ScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sceneAbs)) throw new Exception("Game scene missing: " + ScenePath);

            // ---- standalone player settings: 16:9 landscape desktop (fullscreen window at native 16:9 resolution)
            PlayerSettings.companyName = "DefaultCompany";
            PlayerSettings.productName = "Phone Shop Simulator";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.allowFullscreenSwitch = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = true;
            PlayerSettings.usePlayerLog = true;
            PlayerSettings.forceSingleInstance = true;
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // DX11 only: universally supported on Windows 10/11 x64 and skips compiling a second full set of
            // DX12 shader variants (this machine is a 2-core i3, so that halves the build time).
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });
            // ---- branding: game icon on the .exe / window instead of the default Unity icon, no Unity splash screen
            AppBranding.ApplyPc();
            AssetDatabase.SaveAssets();
            Debug.Log("PC_BUILD_SETTINGS product=" + PlayerSettings.productName + " size=" + PlayerSettings.defaultScreenWidth + "x" + PlayerSettings.defaultScreenHeight +
                      " fullscreen=" + PlayerSettings.fullScreenMode + " nativeRes=" + PlayerSettings.defaultIsNativeResolution + " backend=" +
                      PlayerSettings.GetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone));

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None,
            };
            DateTime t0 = DateTime.Now;
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            var s = report.summary;

            long dirBytes = 0;
            int fileCount = 0;
            if (Directory.Exists(outDir))
            {
                foreach (var f in Directory.GetFiles(outDir, "*", SearchOption.AllDirectories))
                {
                    dirBytes += new FileInfo(f).Length;
                    fileCount++;
                }
            }
            if (s.result == BuildResult.Succeeded)
            {
                Debug.Log("PC_BUILD_OK exe=" + exePath + " exeExists=" + File.Exists(exePath) + " result=" + s.result +
                          " reportSize=" + s.totalSize + " dirBytes=" + dirBytes + " files=" + fileCount +
                          " wall=" + (DateTime.Now - t0).TotalSeconds.ToString("F1") + "s errors=" + s.totalErrors + " warnings=" + s.totalWarnings);
                return;
            }
            Debug.LogError("PC_BUILD_FAIL result=" + s.result + " errors=" + s.totalErrors + " warnings=" + s.totalWarnings);
            EditorApplication.Exit(1);
        }
        catch (Exception e)
        {
            Debug.LogError("PC_BUILD_FAIL " + e);
            EditorApplication.Exit(1);
        }
    }
}
