// Editor convenience: when the project is opened in the Unity Editor, automatically load the real
// game scene (Assets/Scenes/Game.unity) instead of an empty "Untitled" / default SampleScene, and
// switch the Game view to a 16:9 landscape aspect ratio. Batchmode builds/tests are not affected.
using System;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class EditorStartupGameScene
{
    const string GameScenePath = "Assets/Scenes/Game.unity";
    const string DefaultSampleScenePath = "Assets/Scenes/SampleScene.unity";
    const string GameViewKey = "PhoneShopSimulator.GameView16x9Applied";

    static double readySince = -1;

    static EditorStartupGameScene()
    {
        if (Application.isBatchMode) return;
        readySince = -1;
        EditorApplication.update += WaitAndApply;
    }

    // Wait until the editor has finished importing / compiling and the restored scene is loaded.
    static void WaitAndApply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.update -= WaitAndApply; return; }
        if (EditorApplication.isCompiling || EditorApplication.isUpdating)
        {
            readySince = -1;
            return;
        }
        if (readySince < 0) readySince = EditorApplication.timeSinceStartup;
        if (EditorApplication.timeSinceStartup - readySince < 2.0) return;
        EditorApplication.update -= WaitAndApply;
        OnEditorReady();
    }

    static void OnEditorReady()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;

        try
        {
            var active = SceneManager.GetActiveScene();
            string p = (active.path ?? "").Replace('\\', '/');
            bool isDefaultScene = string.IsNullOrEmpty(p) || p == DefaultSampleScenePath;
            bool gameExists = System.IO.File.Exists(System.IO.Path.Combine(Application.dataPath, "..", GameScenePath));
            if (isDefaultScene && !active.isDirty && gameExists)
            {
                EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);
                Debug.Log("PHONE_SHOP_GAME_SCENE_OPENED " + GameScenePath);
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("EditorStartupGameScene: could not open " + GameScenePath + " automatically: " + e.Message);
        }

        if (!SessionState.GetBool(GameViewKey, false))
        {
            string info;
            bool applied = ApplyGameView16x9(out info);
            SessionState.SetBool(GameViewKey, true);
            Debug.Log("PHONE_SHOP_GAMEVIEW_16X9 applied=" + applied + " " + info);
        }
    }

    /// <summary>Batchmode self-test entry point: probes the Game view 16:9 selection helper.</summary>
    public static void SelfTestBatch()
    {
        string info;
        bool ok = ApplyGameView16x9(out info);
        Debug.Log("EDITOR_GAMEVIEW_16X9_SELFTEST ok=" + ok + " " + info);
        EditorApplication.Exit(0);
    }

    // Best-effort (internal UnityEditor API through reflection): select a 16:9 aspect size in the Game view.
    static bool ApplyGameView16x9(out string info)
    {
        info = "";
        try
        {
            var asm = typeof(Editor).Assembly;
            var gvType = asm.GetType("UnityEditor.GameView");
            var sizesType = asm.GetType("UnityEditor.GameViewSizes");
            var sizeType = asm.GetType("UnityEditor.GameViewSize");
            var sizeKindType = asm.GetType("UnityEditor.GameViewSizeType");
            var groupKindType = asm.GetType("UnityEditor.GameViewSizeGroupType");
            if (gvType == null || sizesType == null || sizeType == null || sizeKindType == null || groupKindType == null)
            {
                info = "types missing gv=" + (gvType != null) + " sizes=" + (sizesType != null) + " size=" + (sizeType != null) +
                       " kind=" + (sizeKindType != null) + " groupKind=" + (groupKindType != null);
                return false;
            }

            var instProp = sizesType.GetProperty("instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            object sizes = instProp != null ? instProp.GetValue(null, null) : null;
            if (sizes == null) { info = "GameViewSizes.instance null"; return false; }

            object standalone = Enum.Parse(groupKindType, "Standalone");
            var getGroup = sizesType.GetMethod("GetGroup", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            object group = getGroup != null ? getGroup.Invoke(sizes, new[] { standalone }) : null;
            if (group == null) { info = "group null"; return false; }

            var gt = group.GetType();
            var getTotal = gt.GetMethod("GetTotalCount", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var getSize = gt.GetMethod("GetGameViewSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (getTotal == null || getSize == null) { info = "group methods missing total=" + (getTotal != null) + " get=" + (getSize != null); return false; }

            int idx = -1;
            int total = (int)getTotal.Invoke(group, null);
            var wf = sizeType.GetField("m_Width", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var hf = sizeType.GetField("m_Height", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            var tf = sizeType.GetField("m_Type", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (wf == null || hf == null || tf == null) { info = "size fields missing"; return false; }
            for (int i = 0; i < total; i++)
            {
                object sz = getSize.Invoke(group, new object[] { i });
                if (sz == null) continue;
                int w = (int)wf.GetValue(sz);
                int h = (int)hf.GetValue(sz);
                string kind = tf.GetValue(sz).ToString();
                if (w == 16 && h == 9 && kind == "AspectRatio") { idx = i; break; }
            }
            if (idx < 0)
            {
                object aspectKind = Enum.Parse(sizeKindType, "AspectRatio");
                var ctor = sizeType.GetConstructor(new[] { sizeKindType, typeof(int), typeof(int), typeof(string) });
                var add = gt.GetMethod("AddCustomSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                if (ctor == null || add == null) { info = "cannot add custom size ctor=" + (ctor != null) + " add=" + (add != null); return false; }
                object newSize = ctor.Invoke(new object[] { aspectKind, 16, 9, "16:9" });
                add.Invoke(group, new[] { newSize });
                idx = (int)getTotal.Invoke(group, null) - 1;
            }
            if (idx < 0) { info = "16:9 index not found total=" + total; return false; }

            var gv = EditorWindow.GetWindow(gvType, false, "Game", false);
            if (gv == null) { info = "16:9 idx=" + idx + " total=" + total + " gameViewWindow=null"; return false; }

            var selProp = gvType.GetProperty("selectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (selProp != null && selProp.CanWrite)
            {
                selProp.SetValue(gv, idx, null);
                info = "idx=" + idx + " total=" + total + " via=prop";
                return true;
            }
            var setSel = gvType.GetMethod("SetSelectedSize", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (setSel != null)
            {
                setSel.Invoke(gv, new object[] { idx });
                info = "idx=" + idx + " total=" + total + " via=SetSelectedSize";
                return true;
            }
            var selField = gvType.GetField("m_SelectedSizeIndex", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (selField != null)
            {
                selField.SetValue(gv, idx);
                gv.Repaint();
                info = "idx=" + idx + " total=" + total + " via=field";
                return true;
            }
            info = "16:9 idx=" + idx + " total=" + total + " no selection setter found";
            return false;
        }
        catch (Exception e)
        {
            info = "exception " + (e.InnerException != null ? e.InnerException.Message : e.Message);
            return false;
        }
    }
}
