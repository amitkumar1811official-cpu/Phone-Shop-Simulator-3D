// Phase 7 - batchmode play-mode test launcher for the in-game TOWN MAP view.
// Usage (NO -quit: the harness exits the editor itself):
//   Unity.exe -batchmode -projectPath <proj> -executeMethod Phase7PlayTest.Run -logFile <log>
//
// Opens Assets/Scenes/Game.unity, adds the runtime Phase7TestDriver to the open scene (not saved),
// enters Play Mode, lets the driver verify the map overlay (MAP button + M key + Esc/X, all landmark chips,
// live player marker position + facing, modal blocking, sidebar readout, screenshots),
// writes results + screenshots to Docs/Phase7, then exits with code 0 (all passed) or 1 (failures).
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class Phase7PlayTest
{
    const string KeyActive = "Phase7PlayTest.Active";
    const string KeyStart = "Phase7PlayTest.Start";
    static double lastPollLog;

    static Phase7PlayTest()
    {
        if (SessionState.GetBool(KeyActive, false))
        {
            Debug.Log("PHASE7_TEST_POLL_REHOOK (after domain reload)");
            EditorApplication.update += Poll;
        }
    }

    static string OutDir()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "..", "Docs", "Phase7"));
    }

    public static void Run()
    {
        try
        {
            string scenePath = Phase3Setup.GameScenePath;
            if (!File.Exists(Path.Combine(Application.dataPath, "..", scenePath.Replace('/', Path.DirectorySeparatorChar))))
                throw new Exception("Game scene missing: " + scenePath + " (run Phase7Setup first)");

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var go = new GameObject("Phase7TestDriver");
            var driver = go.AddComponent<Phase7TestDriver>();
            driver.outDir = OutDir();
            driver.shotWidth = 1280;      // 16:9 landscape - same ratio as the Android game view
            driver.shotHeight = 720;

            SessionState.SetBool(KeyActive, true);
            SessionState.SetFloat(KeyStart, (float)EditorApplication.timeSinceStartup);
            lastPollLog = 0;
            Debug.Log("PHASE7_TEST_ENTER_PLAYMODE scene=" + scenePath + " outDir=" + driver.outDir);
            EditorApplication.update += Poll;
            EditorApplication.EnterPlaymode();
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE7_TEST_LAUNCH_FAILED " + e);
            SessionState.SetBool(KeyActive, false);
            EditorApplication.Exit(3);
        }
    }

    static void Poll()
    {
        if (!SessionState.GetBool(KeyActive, false))
        {
            EditorApplication.update -= Poll;
            return;
        }
        float now = (float)EditorApplication.timeSinceStartup;
        float start = SessionState.GetFloat(KeyStart, now);
        double elapsed = now - start;

        if (now - lastPollLog > 10.0)
        {
            lastPollLog = now;
            var drv = UnityEngine.Object.FindFirstObjectByType<Phase7TestDriver>();
            Debug.Log("PHASE7_TEST_POLL elapsed=" + elapsed.ToString("F0") + "s isPlaying=" + EditorApplication.isPlaying +
                      " isPlayingOrWillChange=" + EditorApplication.isPlayingOrWillChangePlaymode +
                      " driver=" + (drv != null ? "found" : "null") +
                      (drv != null ? " finished=" + drv.IsFinished + " fails=" + drv.FailCount : ""));
        }

        if (elapsed > 420.0)
        {
            Debug.LogError("PHASE7_TEST_TIMEOUT elapsed=" + elapsed.ToString("F0") + "s");
            SessionState.SetBool(KeyActive, false);
            EditorApplication.update -= Poll;
            EditorApplication.Exit(2);
            return;
        }

        var d = UnityEngine.Object.FindFirstObjectByType<Phase7TestDriver>();
        if (d != null && d.IsFinished)
        {
            int code = d.FailCount == 0 ? 0 : 1;
            Debug.Log("PHASE7_TEST_EXIT code=" + code + " fails=" + d.FailCount + " elapsed=" + elapsed.ToString("F0") + "s");
            SessionState.SetBool(KeyActive, false);
            EditorApplication.update -= Poll;
            EditorApplication.Exit(code);
        }
    }
}
