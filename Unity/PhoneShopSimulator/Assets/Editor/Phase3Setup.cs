// Phase 3 - installs the core shop loop into Assets/Scenes/Game.unity:
//   * ShopSystem root: ShopManager (state + JSON save/load + signboard sync) and ShopComputerUI (runtime-built POS panel)
//   * ShopSigns root: world-space canvases for the main signboard, showroom sign & warehouse sign
//     (their text follows the shop name, so renaming the shop updates all of them)
//   * Zone_shop_computer: action zone in front of the billing counter that opens the Shop Computer panel
// Run AFTER Phase2Setup.SetupAll (Phase 2 rebuilds Game.unity from scratch):
//   Unity.exe -batchmode -quit -projectPath <proj> -executeMethod Phase3Setup.SetupAll -logFile <log>
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class Phase3Setup
{
    public const string GameScenePath = "Assets/Scenes/Game.unity";
    public const string SignRootName = "ShopSigns";
    public const string ShopSystemName = "ShopSystem";
    public const string ComputerZoneId = "shop_computer";

    [MenuItem("Phone Shop/Phase 3 - Install Shop System")]
    public static void SetupAll()
    {
        try
        {
            string abs = Path.Combine(Application.dataPath, "..", GameScenePath.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(abs)) throw new Exception("Game scene missing: " + GameScenePath + " (run Phase2Setup.SetupAll first)");
            var scene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

            // ---- 1) clean any previous Phase 3 install (idempotent)
            foreach (var oldName in new[] { SignRootName, ShopSystemName })
            {
                var old = GameObject.Find(oldName);
                if (old != null) UnityEngine.Object.DestroyImmediate(old);
            }
            var zonesRoot = GameObject.Find("Zones");
            var oldZoneGo = GameObject.Find("Zone_" + ComputerZoneId);
            if (oldZoneGo != null) UnityEngine.Object.DestroyImmediate(oldZoneGo);

            // ---- 2) world signboards
            var signRoot = new GameObject(SignRootName);
            Text heroTitle, heroSub, showTitle, wareTitle;
            BuildHeroSign(signRoot.transform, out heroTitle, out heroSub);
            showTitle = BuildShowroomSign(signRoot.transform);
            wareTitle = BuildWarehouseSign(signRoot.transform);

            // ---- 3) shop computer action zone (in front of the billing counter, customer side)
            var zone = BuildComputerZone(zonesRoot != null ? zonesRoot.transform : null);

            // ---- 4) ShopSystem root
            var sys = new GameObject(ShopSystemName);
            var mgr = sys.AddComponent<ShopManager>();
            mgr.startingCash = ShopCatalog.StartingCash;
            mgr.dailyExpense = ShopCatalog.DailyExpense;
            mgr.autoLoadOnStart = true;
            mgr.autoSave = true;
            mgr.signs = new[]
            {
                new ShopManager.SignBinding { signId = "HeroSignboard", label = heroTitle, format = "{0}", upper = true },
                new ShopManager.SignBinding { signId = "ShowroomSign", label = showTitle, format = "{0}", upper = true },
                new ShopManager.SignBinding { signId = "WarehouseSign", label = wareTitle, format = "{0}  \u2022  WAREHOUSE", upper = true },
            };
            var shopUi = sys.AddComponent<ShopComputerUI>();
            shopUi.manager = mgr;
            shopUi.openZoneAction = ComputerZoneId;

            var hud = UnityEngine.Object.FindFirstObjectByType<GameHUD>();
            var am = UnityEngine.Object.FindFirstObjectByType<AreaManager>();
            shopUi.hud = hud;
            shopUi.area = am;
            if (hud != null)
            {
                var canvas = hud.GetComponent<Canvas>();
                if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null) canvas.gameObject.AddComponent<GraphicRaycaster>();
            }
            if (am != null)
            {
                var list = new List<AreaZone>();
                if (am.zones != null) list.AddRange(am.zones);
                list.RemoveAll(z => z == null || z.zoneId == ComputerZoneId);
                list.Add(zone);
                am.zones = list.ToArray();
            }
            else Debug.LogWarning("PHASE3_WARN AreaManager not found - zone not registered");

            // ---- 5) save scene
            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene, GameScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("PHASE3_SETUP_OK saved=" + saved + " signs=" + mgr.signs.Length + " zones=" + (am != null && am.zones != null ? am.zones.Length : 0) +
                      " zonePos=" + zone.transform.position.ToString("F2") + " zoneRadius=" + zone.GetComponent<SphereCollider>().radius +
                      " heroSign=" + heroTitle.transform.position.ToString("F2") + " showroomSign=" + showTitle.transform.position.ToString("F2") +
                      " warehouseSign=" + wareTitle.transform.position.ToString("F2"));
        }
        catch (Exception e)
        {
            Debug.LogError("PHASE3_SETUP_FAILED " + e);
            if (Application.isBatchMode) EditorApplication.Exit(1);
        }
    }

    // ================================================================ world signs
    const float WorldSignScale = 0.01f;   // 1 canvas px = 1 cm

    static RectTransform MakeWorldSign(Transform parent, string name, Vector3 pos, Vector3 euler, float widthM, float heightM, Color bg, out float wPx, out float hPx)
    {
        wPx = widthM / WorldSignScale;
        hPx = heightM / WorldSignScale;
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(wPx, hPx);
        rt.localScale = new Vector3(WorldSignScale, WorldSignScale, WorldSignScale);
        rt.position = pos;
        rt.rotation = Quaternion.Euler(euler);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = null;
        canvas.sortingOrder = 0;
        var bgImg = AddImage("Bg", rt, bg);
        FillRt(bgImg.rectTransform, 0f, 0f, 0f, 0f);
        return rt;
    }

    static void FillRt(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    static void TL(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
    }

    static Image AddImage(string name, Transform parent, Color col)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        var img = go.AddComponent<Image>();
        img.color = col;
        img.raycastTarget = false;
        return img;
    }

    static Text AddWorldText(string name, Transform parent, Font font, string text, int size, Color col, bool bold)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        var rt = (RectTransform)go.transform;
        var t = go.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = col;
        t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.raycastTarget = false;
        t.supportRichText = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 14;
        t.resizeTextMaxSize = size;
        return t;
    }

    static void CenterAt(RectTransform rt, float centerX, float centerY, float w, float h, float stretchX)
    {
        // parent uses top-left anchoring (anchor 0,1); centre the (possibly stretched) text visually
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(centerX, -centerY);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = new Vector3(stretchX, 1f, 1f);
    }

    static void AddTrim(RectTransform parent, float wPx, float hPx, Color col, float thickness = 3f)
    {
        var top = AddImage("TrimTop", parent, col);
        TL(top.rectTransform, 26f, 5f, wPx - 52f, thickness);
        var bot = AddImage("TrimBottom", parent, col);
        TL(bot.rectTransform, 26f, hPx - 5f - thickness, wPx - 52f, thickness);
    }

    // Main hero shop signboard: replaces the static texture panel (Blender: centre (45, 10.69, 4.09), 20.8 x 1.14 m, faces +Z).
    static void BuildHeroSign(Transform parent, out Text title, out Text subtitle)
    {
        float w, h;
        // 20.86 x 1.16 m covers the whole old 20.8 x 1.14 texture panel (top at y 4.67 stays below the Hindi band at 4.72)
        var rt = MakeWorldSign(parent, "WorldSign_Hero", new Vector3(-45.0f, 4.09f, -10.62f), new Vector3(0f, 180f, 0f), 20.86f, 1.16f,
            new Color(0.040f, 0.102f, 0.310f, 1f), out w, out h);
        AddTrim(rt, w, h, new Color(0.82f, 0.62f, 0.24f, 1f), 3f);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        title = AddWorldText("Title", rt, font, ShopCatalog.DefaultShopName.ToUpperInvariant(), 84, Color.white, true);
        title.resizeTextMinSize = 22;
        CenterAt(title.rectTransform, w * 0.5f, 40f, 1040f, 64f, 1.84f);
        subtitle = AddWorldText("Subtitle", rt, font, ShopCatalog.Tagline.ToUpperInvariant(), 30, new Color(1.0f, 0.83f, 0.45f, 1f), true);
        subtitle.resizeTextMinSize = 12;
        CenterAt(subtitle.rectTransform, w * 0.5f, 95f, 1040f, 24f, 1.84f);
    }

    // Showroom wall sign above the stockroom door (Blender x 45.8, partition y 24.49 -> Unity z -24.35, height 3.64, faces +Z).
    static Text BuildShowroomSign(Transform parent)
    {
        float w, h;
        var rt = MakeWorldSign(parent, "WorldSign_Showroom", new Vector3(-45.8f, 3.64f, -24.32f), new Vector3(0f, 180f, 0f), 3.24f, 0.62f,
            new Color(0.040f, 0.102f, 0.310f, 1f), out w, out h);
        AddTrim(rt, w, h, new Color(0.82f, 0.62f, 0.24f, 1f), 3f);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var title = AddWorldText("Title", rt, font, ShopCatalog.DefaultShopName.ToUpperInvariant(), 34, Color.white, true);
        CenterAt(title.rectTransform, w * 0.5f, 34f, w - 36f, 44f, 1f);
        return title;
    }

    // Warehouse front sign (Blender centre (-115.5, -13.975, 5.50), 9.5 x 0.86 m, faces the street at lower Unity z -> rotation 0).
    static Text BuildWarehouseSign(Transform parent)
    {
        float w, h;
        var rt = MakeWorldSign(parent, "WorldSign_Warehouse", new Vector3(115.5f, 5.50f, 13.90f), Vector3.zero, 9.44f, 0.80f,
            new Color(0.085f, 0.100f, 0.130f, 1f), out w, out h);
        AddTrim(rt, w, h, new Color(0.95f, 0.46f, 0.10f, 1f), 3f);
        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var title = AddWorldText("Title", rt, font, (ShopCatalog.DefaultShopName + "  \u2022  WAREHOUSE").ToUpperInvariant(), 42, Color.white, true);
        CenterAt(title.rectTransform, w * 0.5f, 41f, w - 44f, 60f, 1.12f);
        return title;
    }

    // ================================================================ zone
    static AreaZone BuildComputerZone(Transform zonesRoot)
    {
        var go = new GameObject("Zone_" + ComputerZoneId);
        go.layer = 2;
        if (zonesRoot != null) go.transform.SetParent(zonesRoot, false);
        go.transform.position = new Vector3(-51.25f, 1.0f, -14.4f);
        var sc = go.AddComponent<SphereCollider>();
        sc.radius = 1.9f;
        sc.isTrigger = true;
        var z = go.AddComponent<AreaZone>();
        z.zoneId = ComputerZoneId;
        z.areaTitle = "";
        z.titlePriority = 0;
        z.prompt = "Open Shop Computer";
        z.buttonText = "OPEN";
        z.priority = 12;
        z.teleportPosition = Vector3.zero;
        z.teleportYaw = 0f;
        z.action = ComputerZoneId;
        return z;
    }
}
