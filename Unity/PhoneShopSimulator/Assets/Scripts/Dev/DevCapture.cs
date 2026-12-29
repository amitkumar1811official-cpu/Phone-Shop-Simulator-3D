#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;

// Dev-only capture hook used to verify built players without disturbing the desktop:
//   PhoneShopSimulator.exe -pcscreenshot "C:\path\shot.png" -pcscreenshotdelay 14
// It waits `delay` seconds of real time, saves one frame of the real game render through
// ScreenCapture.CaptureScreenshot (window can stay unfocused / behind other windows), then quits.
// Without the -pcscreenshot argument nothing is created and the game runs normally.
public static class DevCapture
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        string path = null;
        float delay = 12f;
        float extra = 0f;
        string path2 = null;
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "-pcscreenshot") path = args[i + 1];
            else if (args[i] == "-pcscreenshot2") path2 = args[i + 1];
            else if (args[i] == "-pcscreenshotdelay") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out delay);
            else if (args[i] == "-pcscreenshotextra") float.TryParse(args[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out extra);
        }
        if (string.IsNullOrEmpty(path)) return;
        var go = new GameObject("DevCapture");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.AddComponent<DevCaptureRunner>().Init(path, string.IsNullOrEmpty(path2) ? null : path2, delay, extra);
    }
}

public class DevCaptureRunner : MonoBehaviour
{
    string path, path2;
    float delay, extra;

    public void Init(string p, string p2, float d, float e) { path = p; path2 = p2; delay = d; extra = e; StartCoroutine(Run()); }

    IEnumerator Run()
    {
        float t = 0f;
        while (t < delay) { t += Time.unscaledDeltaTime; yield return null; }
        yield return Take(path);
        if (!string.IsNullOrEmpty(path2))
        {
            float t2 = 0f;
            while (t2 < extra) { t2 += Time.unscaledDeltaTime; yield return null; }
            yield return Take(path2);
        }
        yield return new WaitForSecondsRealtime(0.8f);
        Application.Quit(0);
    }

    IEnumerator Take(string file)
    {
        try
        {
            string dir = Path.GetDirectoryName(file);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (File.Exists(file)) File.Delete(file);
        }
        catch (Exception e) { Debug.LogWarning("DEV_CAPTURE_PATH " + e.Message); }
        yield return new WaitForEndOfFrame();
        ScreenCapture.CaptureScreenshot(file);
        float t = 0f;
        while (t < 1.2f && !File.Exists(file)) { t += Time.unscaledDeltaTime; yield return null; }
        Debug.Log("DEV_CAPTURE " + file + " exists=" + File.Exists(file));
    }
}
#endif
