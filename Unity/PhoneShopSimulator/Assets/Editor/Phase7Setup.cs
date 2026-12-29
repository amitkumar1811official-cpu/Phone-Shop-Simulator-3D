// Phase 7 - installs the in-game TOWN MAP view into Assets/Scenes/Game.unity:
//   * imports Assets/Resources/Map/town_map.png (north-up orthographic town render, 1214x764) with UI-friendly
//     texture settings (Default, sRGB, no mipmaps, Clamp, Bilinear, Compressed, no NPOT scaling)
//   * HUD "MAP" button (top-left navy pill with orange border + pin icon) on the GameUI canvas, below the Fade overlay
//   * MapSystem root: MapUI (runtime-built full map panel: map image + 20 landmark chips + 14 road labels +
//     live player marker + compass + sidebar with nearest landmark / legend / tips)
// The map UI itself is built at runtime by MapUI (same pattern as ShopComputerUI / BargainUI).
// Idempotent. Run AFTER Phase2Setup -> Phase3Setup -> Phase4Setup -> Phase5Setup -> Phase6Setup:
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod Phase7Setup.SetupAll -logFile <log>
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Phase7Setup
{
    public const string MapRootName = "MapSystem";
    public const string MapTexturePath = "Assets/Resources/Map/town_map.png";
    public const string HudButtonName = "MapButton";

    [MenuItem("Phone Shop/Phase 7 - Install Town Map View")]
    public static void SetupAll()
    {
        try
        {
            string sceneAbs = Path.Combine(Application.dataPath, "..", Phase3Setup.GameScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(sceneAbs)) throw new Exception("Game scene missing: " + Phase3Setup.GameScenePath);
            var scene = EditorSceneManager.OpenScene(Phase3Setup.GameScenePath, OpenSceneMode.Single);

            var hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            var am = UnityEngine.Object.FindFirstObjectByType<AreaManager>();
            var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
            var camRig = UnityEngine.Object.FindFirstObjectByType<ThirdPersonCamera>();
            if (hud == null || am == null || pc == null) throw new Exception("Missing refs hud=" + (hud != null) + " area=" + (am != null) + " player=" + (pc != null));
            var canvas = hud.GetComponent<Canvas>();
            if (canvas == null) throw new Exception("HUD canvas missing");
            if (canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();

            // ---- 1) clean previous Phase 7 install (idempotent)
            var oldSys = GameObject.Find(MapRootName);
            if (oldSys != null) UnityEngine.Object.DestroyImmediate(oldSys);
            var oldBtn = canvas.transform.Find(HudButtonName);
            if (oldBtn != null) UnityEngine.Object.DestroyImmediate(oldBtn.gameObject);

            // ---- 2) map texture import settings
            ConfigureTexture();

            // ---- 3) HUD MAP button
            Button btn; Text label;
            BuildHudButton(canvas.transform, hud, out btn, out label);

            // ---- 4) MapSystem root
            var root = new GameObject(MapRootName);
            var map = root.AddComponent<MapUI>();
            map.hud = hud;
            map.area = am;
            map.player = pc;
            map.cameraRig = camRig;
            map.mapButton = btn;
            map.mapButtonLabel = label;
            map.textureResource = TownMapData.TextureResource;

            // ---- 5) save scene
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, Phase3Setup.GameScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(MapTexturePath);
            var btnRt = btn != null ? (RectTransform)btn.transform.parent : null;
            Debug.Log("PHASE7_SETUP_OK saved=" + saved + " places=" + TownMapData.Places.Length + " roads=" + TownMapData.Roads.Length +
                      " button=" + (btn != null) + " buttonPos=" + (btnRt != null ? btnRt.anchoredPosition.ToString("F0") + " size=" + btnRt.sizeDelta.ToString("F0") : "?") +
                      " btnLabel=" + (label != null ? label.text : "?") + " tex=" + (tex != null ? tex.width + "x" + tex.height : "null") +
                      " mapSystem=" + (GameObject.Find(MapRootName) != null) +
                      " mapHud=" + (map.hud == hud) + " player=" + (map.player == pc) + " area=" + (map.area == am));
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE7_SETUP_FAILED " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    // ================================================================ texture import
    static void ConfigureTexture()
    {
        AssetDatabase.Refresh();
        var imp = AssetImporter.GetAtPath(MapTexturePath) as TextureImporter;
        if (imp == null) throw new Exception("Map texture missing: " + MapTexturePath + " (expected the cropped town render PNG)");
        bool changed = false;
        if (imp.textureType != TextureImporterType.Default) { imp.textureType = TextureImporterType.Default; changed = true; }
        if (!imp.sRGBTexture) { imp.sRGBTexture = true; changed = true; }
        if (imp.mipmapEnabled) { imp.mipmapEnabled = false; changed = true; }
        if (imp.wrapMode != TextureWrapMode.Clamp) { imp.wrapMode = TextureWrapMode.Clamp; changed = true; }
        if (imp.filterMode != FilterMode.Bilinear) { imp.filterMode = FilterMode.Bilinear; changed = true; }
        if (imp.maxTextureSize != 2048) { imp.maxTextureSize = 2048; changed = true; }
        if (imp.textureCompression != TextureImporterCompression.Compressed) { imp.textureCompression = TextureImporterCompression.Compressed; changed = true; }
        if (imp.npotScale != TextureImporterNPOTScale.None) { imp.npotScale = TextureImporterNPOTScale.None; changed = true; }
        if (imp.alphaSource != TextureImporterAlphaSource.None) { imp.alphaSource = TextureImporterAlphaSource.None; changed = true; }
        if (imp.isReadable) { imp.isReadable = false; changed = true; }
        if (changed)
        {
            imp.SaveAndReimport();
            Debug.Log("PHASE7_TEX_IMPORT updated " + MapTexturePath + " format=" + imp.textureCompression + " npot=" + imp.npotScale);
        }
        else Debug.Log("PHASE7_TEX_IMPORT already-configured " + MapTexturePath);
    }

    // ================================================================ HUD MAP button (top-left pill)
    static void BuildHudButton(Transform canvasT, GameHUD hud, out Button button, out Text label)
    {
        var round = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui_round.png");
        var circle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/UI/ui_circle.png");
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (round == null) Debug.LogWarning("PHASE7_WARN Assets/UI/ui_round.png sprite missing - button will use flat rectangles");
        if (circle == null) circle = round;
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);

        const float W = 172f, H = 62f;
        var rootGo = new GameObject(HudButtonName, typeof(RectTransform));
        rootGo.layer = 5;
        rootGo.transform.SetParent(canvasT, false);
        var rt = (RectTransform)rootGo.transform;
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(20f, -22f);
        rt.sizeDelta = new Vector2(W, H);

        // orange outer border
        var borderGo = new GameObject("Border", typeof(RectTransform));
        borderGo.layer = 5;
        borderGo.transform.SetParent(rootGo.transform, false);
        var brt = (RectTransform)borderGo.transform;
        TL(brt, -3f, -3f, W + 6f, H + 6f);
        var borderImg = borderGo.AddComponent<Image>();
        borderImg.sprite = round; borderImg.type = Image.Type.Sliced; borderImg.pixelsPerUnitMultiplier = 1f;
        borderImg.color = new Color(1.0f, 0.50f, 0.08f, 0.97f);
        borderImg.raycastTarget = false;

        // navy body = clickable button
        var bgGo = new GameObject("Bg", typeof(RectTransform));
        bgGo.layer = 5;
        bgGo.transform.SetParent(rootGo.transform, false);
        var grt = (RectTransform)bgGo.transform;
        TL(grt, 0f, 0f, W, H);
        var bgImg = bgGo.AddComponent<Image>();
        bgImg.sprite = round; bgImg.type = Image.Type.Sliced; bgImg.pixelsPerUnitMultiplier = 1f;
        bgImg.color = new Color(0.055f, 0.07f, 0.11f, 0.90f);
        bgImg.raycastTarget = true;
        button = bgGo.AddComponent<Button>();
        button.targetGraphic = bgImg;
        var cb = button.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.12f, 1.12f, 1.12f, 1f);
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
        cb.fadeDuration = 0.06f;
        button.colors = cb;
        var nav = button.navigation; nav.mode = Navigation.Mode.None; button.navigation = nav;

        // map pin icon: orange dot with navy centre
        var pinGo = new GameObject("Pin", typeof(RectTransform));
        pinGo.layer = 5;
        pinGo.transform.SetParent(rootGo.transform, false);
        var prt = (RectTransform)pinGo.transform;
        TL(prt, 15f, 15f, 32f, 32f);
        var pinImg = pinGo.AddComponent<Image>();
        pinImg.sprite = circle; pinImg.color = new Color(1.0f, 0.50f, 0.08f, 1f); pinImg.raycastTarget = false;

        var dotGo = new GameObject("PinDot", typeof(RectTransform));
        dotGo.layer = 5;
        dotGo.transform.SetParent(rootGo.transform, false);
        var drt = (RectTransform)dotGo.transform;
        TL(drt, 25f, 25f, 12f, 12f);
        var dotImg = dotGo.AddComponent<Image>();
        dotImg.sprite = circle; dotImg.color = new Color(0.055f, 0.07f, 0.11f, 1f); dotImg.raycastTarget = false;

        // label
        var txtGo = new GameObject("Label", typeof(RectTransform));
        txtGo.layer = 5;
        txtGo.transform.SetParent(rootGo.transform, false);
        var trt = (RectTransform)txtGo.transform;
        trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.pivot = new Vector2(0.5f, 0.5f);
        trt.offsetMin = new Vector2(54f, 0f); trt.offsetMax = new Vector2(-8f, 0f);
        label = txtGo.AddComponent<Text>();
        label.font = font;
        label.text = "MAP";
        label.fontSize = 27;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleLeft;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.supportRichText = false;
        label.raycastTarget = false;

        // keep the button below the fade overlay (same rule as the Phase 5 ClockPill)
        if (hud != null && hud.fadeImage != null)
        {
            int fadeIdx = hud.fadeImage.transform.GetSiblingIndex();
            rootGo.transform.SetSiblingIndex(fadeIdx);
        }
    }

    static void TL(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
    }
}
