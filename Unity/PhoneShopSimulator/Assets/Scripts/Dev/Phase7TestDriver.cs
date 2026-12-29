using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Phase 7 - automated play-mode verification driver for the in-game TOWN MAP view.
/// Added at runtime by Phase7PlayTest.Run (never saved to the scene).
/// Checks: MapSystem install + texture import, HUD MAP button layout (desktop + touch), map closed at start,
/// opening with M / MAP button, ESC / X closing, M toggle, 20 coloured landmark chips + 14 road labels
/// (text, colour, positions, inside the map, no overlaps), sidebar legend + tips, live player marker position
/// and facing at spawn + teleports (home, warehouse, bus stand, park, hospital), modal blocking (walking,
/// keyboard E, touch interact button, shop computer, M while shop panel is open), window fit, 5 screenshots.
/// Writes Docs/Phase7/phase7_playtest_results.txt and p7_*.png (1280x720).
/// </summary>
public class Phase7TestDriver : MonoBehaviour
{
    public string outDir = "";
    public int shotWidth = 1280;
    public int shotHeight = 720;

    public bool IsFinished { get; private set; }
    public int FailCount { get; private set; }

    PlayerController pc;
    ThirdPersonCamera camRig;
    AreaManager am;
    GameHUD hud;
    MapUI map;
    ShopComputerUI ui;
    ShopManager mgr;
    DayNightWeather env;
    CustomerDirector director;
    Camera mainCam;
    Canvas canvas;

    readonly StringBuilder sb = new StringBuilder();
    int passCount;
    bool touchLayoutForced;
    readonly List<string> shotLog = new List<string>();
    readonly List<float> shotNonBg = new List<float>();
    readonly List<int> shotColors = new List<int>();

    class LabelBox { public string name; public Rect rect; public bool road; }

    // ------------------------------------------------------------------ helpers
    void Note(string msg)
    {
        Debug.Log("PHASE7_TEST INFO " + msg);
        sb.AppendLine("INFO " + msg);
    }

    void Check(string name, bool ok, string detail)
    {
        if (ok) passCount++; else FailCount++;
        string line = (ok ? "PASS " : "FAIL ") + name + " | " + detail;
        Debug.Log("PHASE7_TEST " + line);
        sb.AppendLine(line);
    }

    static string V(Vector3 v) { return string.Format("({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z); }

    static float ColorDiff(Color a, Color b)
    {
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a);
    }

    IEnumerator WaitSeconds(float s)
    {
        float t = 0f;
        int guard = 0;
        while (t < s && guard++ < 40000)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    void Place(Vector3 pos, float yaw)
    {
        pc.Teleport(pos, yaw);
        camRig.SnapToYaw(yaw);
    }

    IEnumerator PressKey(Key key)
    {
        // real Input System key tap; batchmode has no focused Game View, so ignore focus for the queued event
        var st = InputSystem.settings;
        var prevBg = st.backgroundBehavior;
        var prevEd = st.editorInputBehaviorInPlayMode;
        st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var kb = Keyboard.current;
        if (kb == null) kb = InputSystem.AddDevice<Keyboard>();
        InputSystem.QueueStateEvent(kb, new KeyboardState(key));
        yield return null;
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return null;
        yield return null;
        st.backgroundBehavior = prevBg;
        st.editorInputBehaviorInPlayMode = prevEd;
    }

    IEnumerator TakeShot(string fileName)
    {
        var rt = new RenderTexture(shotWidth, shotHeight, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;
        rt.Create();
        var prevMain = mainCam.targetTexture;
        mainCam.targetTexture = rt;
        yield return null;
        yield return null;
        if (canvas != null) Canvas.ForceUpdateCanvases();
        yield return null;
        if (canvas != null) Canvas.ForceUpdateCanvases();
        yield return null;

        bool rendered = false;
        string renderPath = "none";
        try
        {
            var req = new RenderPipeline.StandardRequest();
            req.destination = rt;
            if (RenderPipeline.SupportsRenderRequest(mainCam, req))
            {
                RenderPipeline.SubmitRenderRequest(mainCam, req);
                rendered = true;
                renderPath = "SubmitRenderRequest";
            }
        }
        catch (Exception e) { Debug.LogWarning("PHASE7_TEST SHOT_REQ_WARN " + e.Message); }
        if (!rendered) { mainCam.Render(); renderPath = "Camera.Render"; }

        var prevActive = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(shotWidth, shotHeight, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, shotWidth, shotHeight), 0, 0);
        tex.Apply();
        RenderTexture.active = prevActive;
        mainCam.targetTexture = prevMain;
        byte[] png = tex.EncodeToPNG();
        File.WriteAllBytes(Path.Combine(outDir, fileName), png);

        var px = tex.GetPixels32();
        Color32 bg = px[0];
        long sum = 0; int nonBlack = 0, nonBg = 0, samples = 0;
        var seen = new HashSet<int>();
        for (int i = 0; i < px.Length; i += 17)
        {
            Color32 c = px[i];
            int lum = c.r + c.g + c.b;
            sum += lum;
            if (lum > 24) nonBlack++;
            int d = Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b);
            if (d > 36) nonBg++;
            seen.Add(((c.r >> 4) << 8) | ((c.g >> 4) << 4) | (c.b >> 4));
            samples++;
        }
        float mean = (float)sum / (3f * Mathf.Max(1, samples));
        float nonBlackPct = (float)nonBlack / Mathf.Max(1, samples);
        float nonBgPct = (float)nonBg / Mathf.Max(1, samples);
        int colors = seen.Count;
        shotNonBg.Add(nonBgPct);
        shotColors.Add(colors);
        string line = string.Format("{0} meanLum={1:F1} nonBlack={2:P0} worldPx={3:P0} colors={4} bytes={5} via={6}",
            fileName, mean, nonBlackPct, nonBgPct, colors, png.Length, renderPath);
        shotLog.Add(line);
        Debug.Log("PHASE7_TEST SHOT " + line);
        sb.AppendLine("SHOT " + line);
        Destroy(tex);
        rt.Release();
        Destroy(rt);
        yield return null;
    }

    // ------------------------------------------------------------------ geometry helpers
    /// <summary>Visual AABB of a UI rect in map coordinates: (0,0)=bottom-left of the map image, units = 1920x1080 reference px.</summary>
    Rect MapBounds(RectTransform rt)
    {
        var wc = new Vector3[4];
        rt.GetWorldCorners(wc);
        Rect ar = map.MapArea.rect;
        float xmin = float.MaxValue, ymin = float.MaxValue, xmax = float.MinValue, ymax = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 l = map.MapArea.InverseTransformPoint(wc[i]);
            float ux = l.x - ar.xMin;
            float uy = l.y - ar.yMin;
            xmin = Mathf.Min(xmin, ux); xmax = Mathf.Max(xmax, ux);
            ymin = Mathf.Min(ymin, uy); ymax = Mathf.Max(ymax, uy);
        }
        return Rect.MinMaxRect(xmin, ymin, xmax, ymax);
    }

    /// <summary>AABB of a UI rect in canvas local coordinates (ignores children, safe for masked content).</summary>
    Rect CanvasBounds(RectTransform rt)
    {
        var wc = new Vector3[4];
        rt.GetWorldCorners(wc);
        float xmin = float.MaxValue, ymin = float.MaxValue, xmax = float.MinValue, ymax = float.MinValue;
        for (int i = 0; i < 4; i++)
        {
            Vector3 lp = canvas.transform.InverseTransformPoint(wc[i]);
            xmin = Mathf.Min(xmin, lp.x); xmax = Mathf.Max(xmax, lp.x);
            ymin = Mathf.Min(ymin, lp.y); ymax = Mathf.Max(ymax, lp.y);
        }
        return Rect.MinMaxRect(xmin, ymin, xmax, ymax);
    }

    static float RectGap(Rect a, Rect b)
    {
        float dx = Mathf.Max(b.xMin - a.xMax, a.xMin - b.xMax);
        float dy = Mathf.Max(b.yMin - a.yMax, a.yMin - b.yMax);
        return Mathf.Max(dx, dy);   // >= 0 separated by that many px, < 0 overlapping
    }

    static bool RectOverlapPadded(Rect a, Rect b, float pad)
    {
        return !(a.xMax + pad <= b.xMin || b.xMax + pad <= a.xMin || a.yMax + pad <= b.yMin || b.yMax + pad <= a.yMin);
    }

    static bool HudOverlap(Rect a, Rect b, float pad)
    {
        return !(a.xMax + pad <= b.xMin || b.xMax + pad <= a.xMin || a.yMax + pad <= b.yMin || b.yMax + pad <= a.yMin);
    }

    bool HudButtonSafe(out string detail)
    {
        Rect cr = canvas.transform is RectTransform ? ((RectTransform)canvas.transform).rect : new Rect(0, 0, 0, 0);
        Rect btn = CanvasBounds((RectTransform)map.mapButton.transform.parent);
        bool inside = btn.xMin >= cr.xMin + 0.5f && btn.xMax <= cr.xMax - 0.5f && btn.yMin >= cr.yMin + 0.5f && btn.yMax <= cr.yMax - 0.5f;
        bool apart = true;
        string hits = "";
        var others = new List<KeyValuePair<string, Transform>>();
        others.Add(new KeyValuePair<string, Transform>("LocationPill", hud.locationText != null ? hud.locationText.transform.parent : null));
        others.Add(new KeyValuePair<string, Transform>("ClockPill", hud.clockText != null ? hud.clockText.transform.parent : null));
        others.Add(new KeyValuePair<string, Transform>("Joystick", hud.joystick != null ? hud.joystick.transform : null));
        others.Add(new KeyValuePair<string, Transform>("HintText", hud.hintText != null ? hud.hintText.transform : null));
        others.Add(new KeyValuePair<string, Transform>("PromptPill", hud.promptText != null ? hud.promptText.transform.parent : null));
        others.Add(new KeyValuePair<string, Transform>("InteractButton", hud.interactButton != null ? hud.interactButton.transform : null));
        foreach (var kv in others)
        {
            if (kv.Value == null) continue;
            Rect r = CanvasBounds((RectTransform)kv.Value);
            if (HudOverlap(btn, r, 2f))
            {
                apart = false;
                hits += kv.Key + "[" + r.xMin.ToString("F0") + ".." + r.xMax.ToString("F0") + "," + r.yMin.ToString("F0") + ".." + r.yMax.ToString("F0") + "] ";
            }
        }
        detail = "button=" + btn.xMin.ToString("F0") + ".." + btn.xMax.ToString("F0") + "," + btn.yMin.ToString("F0") + ".." + btn.yMax.ToString("F0") +
                 " canvas=" + cr.width.ToString("F0") + "x" + cr.height.ToString("F0") + " inside=" + inside + " hits=" + (hits == "" ? "none" : hits.Trim());
        return inside && apart;
    }

    bool MarkerMatches(string expectedId, float yaw, out string detail)
    {
        Vector3 p = pc.Position;
        Vector2 norm = TownMapData.UnityToNorm(p.x, p.z);
        Vector2 clamped = new Vector2(Mathf.Clamp01(norm.x), Mathf.Clamp01(norm.y));
        Vector2 ms = map.MapSize;
        Vector2 expected = new Vector2(clamped.x * ms.x, clamped.y * ms.y);
        Vector2 actual = map.PlayerMarker.anchoredPosition;
        float dPos = Vector2.Distance(expected, actual);
        Rect mb = MapBounds(map.PlayerMarker);
        float dWorld = Vector2.Distance(mb.center, expected);
        bool markerInside = mb.center.x >= 0f && mb.center.x <= ms.x && mb.center.y >= 0f && mb.center.y <= ms.y;
        float expRot = 180f - yaw;
        float rotZ = map.PlayerArrow.rectTransform.localEulerAngles.z;
        float dRot = Mathf.Abs(Mathf.DeltaAngle(rotZ, expRot));
        var near = map.NearestPlace;
        bool ok = map.IsOpen && near != null && near.id == expectedId && map.LivePlaceText.text == near.title &&
                  map.LiveSubText.text == near.tagline && Vector2.Distance(map.MarkerNorm, clamped) < 0.004f &&
                  dPos < 1.5f && dWorld < 2.0f && dRot < 2.0f && markerInside &&
                  map.PlayerArrow != null && map.PlayerArrow.sprite != null &&
                  ColorDiff(map.PlayerArrow.color, TownMapData.PlayerColor) < 0.03f;
        detail = "want=" + expectedId + " got=" + (near != null ? near.id : "null") + " title=\"" + (map.LivePlaceText != null ? map.LivePlaceText.text : "") + "\"" +
                 " pos=" + V(p) + " norm=(" + clamped.x.ToString("F3") + "," + clamped.y.ToString("F3") + ")" +
                 " dAnchor=" + dPos.ToString("F2") + "px dVisual=" + dWorld.ToString("F2") + "px inside=" + markerInside +
                 " yaw=" + yaw.ToString("F0") + " arrowRotZ=" + rotZ.ToString("F1") + " wantRotZ=" + Mathf.Repeat(expRot, 360f).ToString("F1") + " dRot=" + dRot.ToString("F2");
        return ok;
    }

    IEnumerator LiveSpot(string checkName, string placeId, Vector3 pos, float yaw, string shotName)
    {
        Place(pos, yaw);
        yield return null;
        yield return null;
        yield return null;
        string det;
        bool ok = MarkerMatches(placeId, yaw, out det);
        Check(checkName, ok, det);
        if (!string.IsNullOrEmpty(shotName))
        {
            yield return WaitSeconds(0.15f);
            yield return TakeShot(shotName);
        }
    }

    // ------------------------------------------------------------------ main
    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(outDir, "p7_*.png")) { try { File.Delete(f); } catch { } }
        }

        yield return null; yield return null; yield return null;

        pc = FindFirstObjectByType<PlayerController>();
        camRig = FindFirstObjectByType<ThirdPersonCamera>();
        am = FindFirstObjectByType<AreaManager>();
        hud = FindFirstObjectByType<GameHUD>();
        map = FindFirstObjectByType<MapUI>();
        ui = FindFirstObjectByType<ShopComputerUI>();
        mgr = ShopManager.Instance != null ? ShopManager.Instance : FindFirstObjectByType<ShopManager>();
        env = DayNightWeather.Instance != null ? DayNightWeather.Instance : FindFirstObjectByType<DayNightWeather>();
        director = CustomerDirector.Instance != null ? CustomerDirector.Instance : FindFirstObjectByType<CustomerDirector>();
        mainCam = Camera.main;
        if (mainCam == null && camRig != null) mainCam = camRig.GetComponent<Camera>();
        if (mainCam == null) mainCam = FindFirstObjectByType<Camera>();
        if (hud != null) canvas = hud.GetComponent<Canvas>();

        bool refsOk = pc != null && camRig != null && am != null && hud != null && map != null && ui != null && mgr != null &&
                      mainCam != null && canvas != null && map.hud == hud && map.area == am && map.player == pc &&
                      map.cameraRig == camRig && map.mapButton != null && map.mapButtonLabel != null &&
                      map.IsBuilt && map.MapTexture != null && GameObject.Find("MapSystem") != null;
        Check("p7_scene_refs", refsOk,
            "pc=" + (pc != null) + " camRig=" + (camRig != null) + " area=" + (am != null) + " hud=" + (hud != null) +
            " map=" + (map != null) + " ui=" + (ui != null) + " shop=" + (mgr != null) + " cam=" + (mainCam != null) + " canvas=" + (canvas != null) +
            " mapRefs=" + (map != null && map.hud == hud && map.area == am && map.player == pc && map.cameraRig == camRig) +
            " hudButton=" + (map != null && map.mapButton != null) + " built=" + (map != null && map.IsBuilt) +
            " texture=" + (map != null && map.MapTexture != null) + " mapSystem=" + (GameObject.Find("MapSystem") != null));
        if (pc == null || camRig == null || am == null || hud == null || map == null || ui == null || mgr == null || mainCam == null || canvas == null)
        {
            yield return Finish("missing scene references");
            yield break;
        }
        if (!ui.IsBuilt) { yield return null; yield return null; }
        if (!map.IsBuilt) { yield return Finish("MapUI did not build"); yield break; }

        // deterministic fresh state
        SaveSystem.Delete();
        mgr.ResetSave();
        yield return null; yield return null;
        if (env != null) { env.autoAdvance = false; env.autoWeather = false; }
        if (director != null) { director.autoSpawn = false; director.simSpeed = 1f; }
        hud.SetTouchLayout(false);
        touchLayoutForced = false;
        yield return null;

        // ============================================================ 1) data + static town map
        bool dataOk = TownMapData.Places.Length == 20 && TownMapData.Roads.Length == 14 &&
                      TownMapData.CategoryNames.Length == 5 && Mathf.Abs(TownMapData.HalfX - 161.8667f) < 0.001f &&
                      Mathf.Abs(TownMapData.HalfY - 101.8667f) < 0.001f && TownMapData.TexWidth == 1214 && TownMapData.TexHeight == 764;
        var ids = new HashSet<string>();
        var catSeen = new bool[5];
        string dataBad = "";
        foreach (var p in TownMapData.Places)
        {
            bool ok = p != null && !string.IsNullOrEmpty(p.id) && !string.IsNullOrEmpty(p.label) && !string.IsNullOrEmpty(p.title) &&
                      !string.IsNullOrEmpty(p.tagline) && ids.Add(p.id) && p.rect.x1 > p.rect.x0 && p.rect.y1 > p.rect.y0 &&
                      p.rect.x0 >= -TownMapData.HalfX && p.rect.x1 <= TownMapData.HalfX && p.rect.y0 >= -TownMapData.HalfY && p.rect.y1 <= TownMapData.HalfY &&
                      p.labelAt.x >= -TownMapData.HalfX && p.labelAt.x <= TownMapData.HalfX && p.labelAt.y >= -TownMapData.HalfY && p.labelAt.y <= TownMapData.HalfY &&
                      p.fontSize >= 10 && p.fontSize <= 24 && (int)p.category >= 0 && (int)p.category < 5;
            if (!ok) { dataOk = false; dataBad += (p != null ? p.id : "null") + " "; }
            if (p != null && (int)p.category >= 0 && (int)p.category < 5) catSeen[(int)p.category] = true;
        }
        foreach (bool c in catSeen) if (!c) dataOk = false;
        foreach (var r in TownMapData.Roads)
            if (r == null || string.IsNullOrEmpty(r.label) || r.fontSize < 10 || r.fontSize > 24) dataOk = false;
        Check("p7_town_data", dataOk, "places=" + TownMapData.Places.Length + " roads=" + TownMapData.Roads.Length + " uniqueIds=" + ids.Count +
            " categories=" + string.Join(",", Array.ConvertAll(catSeen, b => b ? "1" : "0")) + " bad=" + (dataBad == "" ? "none" : dataBad));

        int nearOk = 0; string nearBad = "";
        foreach (var p in TownMapData.Places)
        {
            var n = TownMapData.NearestPlace(new Vector3(-p.rect.CenterX, 0.5f, -p.rect.CenterY));
            if (n == p) nearOk++;
            else nearBad += p.id + "->" + (n != null ? n.id : "null") + " ";
        }
        Check("p7_nearest_landmark_mapping", nearOk == TownMapData.Places.Length, "ok=" + nearOk + "/" + TownMapData.Places.Length + " bad=" + (nearBad == "" ? "none" : nearBad));

        {
            float ex = (161.8667f + 41f) / (2f * 161.8667f), ey = (3.6f + 101.8667f) / (2f * 101.8667f);
            Vector2 a = TownMapData.UnityToNorm(-41f, -3.6f);
            Vector2 b = TownMapData.BlenderToNorm(41f, 3.6f);
            Vector2 ub = TownMapData.UnityToBlender(-41f, -3.6f);
            bool coordOk = Mathf.Abs(a.x - ex) < 0.001f && Mathf.Abs(a.y - ey) < 0.001f && Vector2.Distance(a, b) < 0.001f &&
                           Mathf.Abs(ub.x - 41f) < 0.001f && Mathf.Abs(ub.y - 3.6f) < 0.001f &&
                           Vector2.Distance(TownMapData.BlenderToNorm(-TownMapData.HalfX, -TownMapData.HalfY), new Vector2(0f, 0f)) < 0.001f &&
                           Vector2.Distance(TownMapData.BlenderToNorm(TownMapData.HalfX, TownMapData.HalfY), new Vector2(1f, 1f)) < 0.001f &&
                           Vector2.Distance(TownMapData.UnityToNorm(-TownMapData.HalfX, -TownMapData.HalfY), new Vector2(1f, 1f)) < 0.001f &&
                           Vector2.Distance(TownMapData.UnityToNorm(TownMapData.HalfX, TownMapData.HalfY), new Vector2(0f, 0f)) < 0.001f &&
                           Vector2.Distance(TownMapData.UnityToNorm(0f, 0f), new Vector2(0.5f, 0.5f)) < 0.001f;
            Check("p7_coordinate_mapping", coordOk, "spawnUnity(-41,-3.6)->norm(" + a.x.ToString("F4") + "," + a.y.ToString("F4") + ") want(" + ex.ToString("F4") + "," + ey.ToString("F4") +
                ") blender=(41,3.6) cornerNW=1,1 cornerSE=0,0");
        }

        {
            Texture2D tex = Resources.Load<Texture2D>(TownMapData.TextureResource);
            Image areaImg = map.MapArea != null ? map.MapArea.GetComponent<Image>() : null;
            bool texOk = tex != null && map.MapTexture == tex && tex.width == 1214 && tex.height == 764 &&
                         tex.mipmapCount == 1 && tex.wrapMode == TextureWrapMode.Clamp && tex.filterMode == FilterMode.Bilinear &&
                         areaImg != null && areaImg.sprite != null && areaImg.sprite.texture == tex && areaImg.raycastTarget &&
                         map.MapArea.GetComponent<RectMask2D>() != null &&
                         Mathf.Abs(map.MapSize.x / map.MapSize.y - (1214f / 764f)) < 0.002f;
            Check("p7_map_texture_and_area", texOk, "tex=" + (tex != null ? tex.width + "x" + tex.height + " mip=" + tex.mipmapCount + " wrap=" + tex.wrapMode + " filter=" + tex.filterMode : "null") +
                " mapTexSame=" + (map.MapTexture == tex) + " areaImg=" + (areaImg != null && areaImg.sprite != null) + " areaSize=" + map.MapSize.x.ToString("F1") + "x" + map.MapSize.y.ToString("F1") +
                " mask=" + (map.MapArea.GetComponent<RectMask2D>() != null));
        }

        // ============================================================ 2) initial state + HUD MAP button
        Check("p7_initially_closed", !map.IsOpen && !MapUI.ModalOpen && map.OpenCount == 0 && map.PanelRoot != null && !map.PanelRoot.gameObject.activeSelf &&
            !ShopComputerUI.ModalOpen && !BargainUI.ModalOpen,
            "isOpen=" + map.IsOpen + " modal=" + MapUI.ModalOpen + " opens=" + map.OpenCount + " panelActive=" + (map.PanelRoot != null && map.PanelRoot.gameObject.activeSelf));

        {
            Transform btnRoot = map.mapButton.transform.parent;
            var btnRt = btnRoot as RectTransform;
            int fadeIdx = hud.fadeImage.transform.GetSiblingIndex();
            bool anchorOk = btnRt != null && btnRoot.parent == canvas.transform && btnRoot.name == "MapButton" &&
                            btnRt.anchorMin == new Vector2(0f, 1f) && btnRt.anchorMax == new Vector2(0f, 1f) && btnRt.pivot == new Vector2(0f, 1f) &&
                            Vector2.Distance(btnRt.anchoredPosition, new Vector2(20f, -22f)) < 0.01f && Vector2.Distance(btnRt.sizeDelta, new Vector2(172f, 62f)) < 0.01f;
            bool sibOk = btnRoot.GetSiblingIndex() < fadeIdx && fadeIdx == canvas.transform.childCount - 1;
            bool labelOk = map.mapButtonLabel != null && map.mapButtonLabel.text == "MAP" && map.mapButtonLabel.transform.parent == btnRoot;
            bool clickOk = map.mapButton.interactable && map.mapButton.targetGraphic != null && map.mapButton.targetGraphic.raycastTarget && map.mapButton.gameObject.activeInHierarchy;
            Check("p7_hud_map_button", anchorOk && sibOk && labelOk && clickOk,
                "anchor=" + anchorOk + " pos=" + (btnRt != null ? btnRt.anchoredPosition.ToString("F0") : "?") + " size=" + (btnRt != null ? btnRt.sizeDelta.ToString("F0") : "?") +
                " sibling=" + btnRoot.GetSiblingIndex() + " fade=" + fadeIdx + " label=\"" + (map.mapButtonLabel != null ? map.mapButtonLabel.text : "null") + "\" click=" + clickOk);
        }

        {
            hud.SetTouchLayout(false);
            yield return null;
            string detDesktop; bool safeDesktop = HudButtonSafe(out detDesktop);
            hud.SetTouchLayout(true);
            yield return WaitSeconds(0.15f);
            bool touchOn = hud.TouchControlsActive && hud.JoystickActive && map.mapButton.gameObject.activeInHierarchy && map.mapButtonLabel.text == "MAP";
            string detTouch; bool safeTouch = HudButtonSafe(out detTouch);
            hud.SetTouchLayout(false);
            yield return null;
            Check("p7_hud_button_no_overlap", safeDesktop && safeTouch && touchOn,
                "desktop[" + detDesktop + "] touchOn=" + touchOn + " touch[" + detTouch + "]");
        }

        // ============================================================ 3) open with M at spawn -> panel contents
        Place(new Vector3(-41f, 0.28f, -3.6f), 180f);
        yield return WaitSeconds(0.4f);
        int oc0 = map.OpenCount;
        yield return PressKey(Key.M);
        yield return null;
        bool openedByM = map.IsOpen && MapUI.ModalOpen && map.OpenCount == oc0 + 1 && map.PanelRoot != null && map.PanelRoot.gameObject.activeSelf;
        Check("p7_m_key_opens_map", openedByM, "isOpen=" + map.IsOpen + " modal=" + MapUI.ModalOpen + " opens=" + map.OpenCount + " (before " + oc0 + ") panelActive=" + (map.PanelRoot != null && map.PanelRoot.gameObject.activeSelf));
        if (!map.IsOpen) { map.Open(); yield return null; }
        Canvas.ForceUpdateCanvases();
        yield return null;
        Canvas.ForceUpdateCanvases();
        yield return null;

        {
            int fadeIdx = hud.fadeImage.transform.GetSiblingIndex();
            bool siblingOk = map.PanelRoot.parent == canvas.transform && map.PanelRoot.GetSiblingIndex() < fadeIdx;
            Check("p7_map_panel_sibling_below_fade", siblingOk, "panelSibling=" + map.PanelRoot.GetSiblingIndex() + " fadeSibling=" + fadeIdx);
        }

        {
            Rect cr = ((RectTransform)canvas.transform).rect;
            Rect wb = CanvasBounds(map.WindowRect);
            bool inside = wb.xMin >= cr.xMin - 1f && wb.xMax <= cr.xMax + 1f && wb.yMin >= cr.yMin - 1f && wb.yMax <= cr.yMax + 1f;
            float sc = map.WindowRect.localScale.x;
            Check("p7_window_fits_canvas", inside && sc > 0.05f && sc <= 1.0001f && Mathf.Abs(wb.width - MapUI.WinW * sc) < 2f && Mathf.Abs(wb.height - MapUI.WinH * sc) < 2f,
                "canvas=" + cr.width.ToString("F0") + "x" + cr.height.ToString("F0") + " window=" + wb.width.ToString("F0") + "x" + wb.height.ToString("F0") +
                " boundsX=" + wb.xMin.ToString("F0") + ".." + wb.xMax.ToString("F0") + " boundsY=" + wb.yMin.ToString("F0") + ".." + wb.yMax.ToString("F0") +
                " scale=" + sc.ToString("F3") + " inside=" + inside);
        }

        {
            int chipsOk = 0; string chipsBad = "";
            Vector2 ms = map.MapSize;
            foreach (var p in TownMapData.Places)
            {
                RectTransform root = map.GetPlaceChip(p.id);
                Text lbl = map.GetPlaceLabel(p.id);
                Image brd = map.GetPlaceBorder(p.id);
                if (root == null || lbl == null || brd == null) { chipsBad += p.id + ":missing "; continue; }
                Vector2 n = TownMapData.BlenderToNorm(p.labelAt.x, p.labelAt.y);
                Vector2 exp = new Vector2(n.x * ms.x, n.y * ms.y);
                Color cat = TownMapData.CategoryColor(p.category);
                bool ok = root.gameObject.activeInHierarchy && lbl.text == p.label && lbl.fontSize == p.fontSize && ColorDiff(brd.color, cat) < 0.02f &&
                          Vector2.Distance(root.anchoredPosition, exp) < 0.75f && lbl.color.a > 0.95f && lbl.color.r > 0.85f;
                if (ok) chipsOk++; else chipsBad += p.id + "[txt=" + lbl.text + " pos=" + root.anchoredPosition.ToString("F0") + "/" + exp.ToString("F0") + " col=" + ColorDiff(brd.color, cat).ToString("F2") + "] ";
            }
            Check("p7_place_chips", chipsOk == TownMapData.Places.Length && map.PlaceChipCount == TownMapData.Places.Length,
                "ok=" + chipsOk + "/" + TownMapData.Places.Length + " chips=" + map.PlaceChipCount + " bad=" + (chipsBad == "" ? "none" : chipsBad.Trim()));
        }

        {
            int roadsOk = 0; string roadsBad = "";
            Vector2 ms = map.MapSize;
            for (int i = 0; i < TownMapData.Roads.Length; i++)
            {
                var rd = TownMapData.Roads[i];
                RectTransform root = map.GetRoadLabel(i);
                Text txt = map.GetRoadText(i);
                if (root == null || txt == null) { roadsBad += i + ":missing "; continue; }
                Vector2 n = TownMapData.BlenderToNorm(rd.x, rd.y);
                Vector2 exp = new Vector2(n.x * ms.x, n.y * ms.y);
                float expRot = rd.vertical ? 90f : 0f;
                bool ok = root.gameObject.activeInHierarchy && txt.text == rd.label && txt.fontSize == rd.fontSize &&
                          Mathf.Abs(Mathf.DeltaAngle(root.localEulerAngles.z, expRot)) < 1.5f && Vector2.Distance(root.anchoredPosition, exp) < 0.75f;
                if (ok) roadsOk++; else roadsBad += i + "[" + txt.text + " rot=" + root.localEulerAngles.z.ToString("F0") + " pos=" + root.anchoredPosition.ToString("F0") + "/" + exp.ToString("F0") + "] ";
            }
            Check("p7_road_labels", roadsOk == TownMapData.Roads.Length && map.RoadLabelCount == TownMapData.Roads.Length,
                "ok=" + roadsOk + "/" + TownMapData.Roads.Length + " labels=" + map.RoadLabelCount + " bad=" + (roadsBad == "" ? "none" : roadsBad.Trim()));
        }

        // ---- label geometry: all chips / road labels inside the map image and not overlapping each other
        {
            Vector2 ms = map.MapSize;
            var boxes = new List<LabelBox>();
            foreach (var p in TownMapData.Places)
            {
                var rt = map.GetPlaceChip(p.id);
                if (rt != null) boxes.Add(new LabelBox { name = p.id, rect = MapBounds(rt), road = false });
            }
            for (int i = 0; i < TownMapData.Roads.Length; i++)
            {
                var rt = map.GetRoadLabel(i);
                if (rt != null) boxes.Add(new LabelBox { name = "road:" + TownMapData.Roads[i].label + "#" + i, rect = MapBounds(rt), road = true });
            }
            int outCount = 0; string outDet = "";
            foreach (var b in boxes)
            {
                if (b.rect.xMin < -0.5f || b.rect.yMin < -0.5f || b.rect.xMax > ms.x + 0.5f || b.rect.yMax > ms.y + 0.5f)
                {
                    outCount++;
                    outDet += b.name + "[" + b.rect.xMin.ToString("F0") + ".." + b.rect.xMax.ToString("F0") + "," + b.rect.yMin.ToString("F0") + ".." + b.rect.yMax.ToString("F0") + "] ";
                }
            }
            Check("p7_labels_inside_map", outCount == 0 && boxes.Count == TownMapData.Places.Length + TownMapData.Roads.Length,
                "boxes=" + boxes.Count + "/" + (TownMapData.Places.Length + TownMapData.Roads.Length) + " map=" + ms.x.ToString("F0") + "x" + ms.y.ToString("F0") + " outside=" + outCount + " " + outDet);

            int pp = 0, pr = 0, rr = 0; string ovDet = ""; string tight = "";
            const float PAD = 4f;   // chip outer border extends 2 px each side; keep a visible gap
            for (int i = 0; i < boxes.Count; i++)
            {
                for (int j = i + 1; j < boxes.Count; j++)
                {
                    float gap = RectGap(boxes[i].rect, boxes[j].rect);
                    if (gap < 12f && boxes[i].rect.xMax + 12f > boxes[j].rect.xMin && boxes[j].rect.xMax + 12f > boxes[i].rect.xMin &&
                        boxes[i].rect.yMax + 12f > boxes[j].rect.yMin && boxes[j].rect.yMax + 12f > boxes[i].rect.yMin)
                        tight += boxes[i].name + "|" + boxes[j].name + "=" + gap.ToString("F1") + "px ";
                    if (!RectOverlapPadded(boxes[i].rect, boxes[j].rect, PAD)) continue;
                    if (boxes[i].road && boxes[j].road) rr++;
                    else if (boxes[i].road || boxes[j].road) pr++;
                    else pp++;
                    ovDet += boxes[i].name + "x" + boxes[j].name + "(gap " + gap.ToString("F1") + ") ";
                }
            }
            int total = pp + pr + rr;
            Check("p7_labels_no_overlap", total == 0, "pad=" + PAD.ToString("F0") + "px placePlace=" + pp + " placeRoad=" + pr + " roadRoad=" + rr + " pairs=" + (ovDet == "" ? "none" : ovDet.Trim()));
            if (tight != "") Note("tight label pairs (<12px): " + tight.Trim());
        }

        {
            Transform comp = map.MapArea.Find("Compass");
            Transform nT = comp != null ? comp.Find("N") : null;
            Text nTxt = nT != null ? nT.GetComponent<Text>() : null;
            bool compassOk = comp != null && nTxt != null && nTxt.text == "N" && comp.Find("NorthArrow") != null;
            bool legendOk = map.LegendRowCount == 6;
            string rowBad = "";
            for (int i = 0; i < 6; i++)
            {
                var row = map.GetLegendRow(i);
                if (row == null || !row.gameObject.activeInHierarchy || row.childCount < 2) { legendOk = false; rowBad += i + " "; }
            }
            bool tipsOk = map.FooterText != null && map.FooterText.text.Contains("M") && map.FooterText.text.Contains("ESC") &&
                          map.TipText != null && map.TipText.text.Contains("M") && map.TipText.text.Length > 40 &&
                          map.LiveAreaText != null && map.LiveAreaText.text.StartsWith("ZONE");
            Check("p7_legend_compass_tips", compassOk && legendOk && tipsOk,
                "compass=" + compassOk + " legendRows=" + map.LegendRowCount + " legendOk=" + legendOk + " rowsBad=" + (rowBad == "" ? "none" : rowBad) +
                " footer=\"" + (map.FooterText != null ? map.FooterText.text : "null") + "\" tipLen=" + (map.TipText != null ? map.TipText.text.Length : 0) +
                " zone=\"" + (map.LiveAreaText != null ? map.LiveAreaText.text : "null") + "\"");
        }

        // spawn marker (player on Main Bazaar Road just south of the phone shop, facing north)
        {
            string det;
            bool ok = MarkerMatches("phone_shop", 180f, out det);
            bool zoneOk = map.LiveAreaText.text.Contains(am.CurrentAreaTitle);
            Check("p7_marker_at_spawn", ok && zoneOk, det + " zoneText=\"" + map.LiveAreaText.text + "\" areaTitle=\"" + am.CurrentAreaTitle + "\"");
        }
        yield return WaitSeconds(0.15f);
        yield return TakeShot("p7_01_map_spawn.png");

        // ============================================================ 4) live marker follows teleports + facing
        yield return LiveSpot("p7_live_home", "my_home", new Vector3(57.9f, 0.3f, -38.1f), 90f, "p7_02_map_home.png");
        yield return LiveSpot("p7_live_warehouse", "warehouse", new Vector3(115.5f, 0.3f, 12.3f), 0f, "p7_03_map_warehouse.png");
        yield return LiveSpot("p7_live_bus_stand", "bus_stand", new Vector3(-98f, 0.28f, 17.5f), 270f, null);
        yield return LiveSpot("p7_live_park", "park", new Vector3(53f, 0.28f, 74f), 45f, null);
        yield return LiveSpot("p7_live_hospital", "hospital", new Vector3(-124f, 0.28f, -76f), 180f, null);

        // ============================================================ 5) modal blocks walking; ESC closes; walking resumes
        Place(new Vector3(-41f, 0.28f, -2.0f), 180f);
        yield return null;
        yield return null;
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        Vector3 pOpen0 = pc.Position;
        yield return WaitSeconds(0.55f);
        // planar (x/z) distance only: grounding drop in y is not walking
        float movedOpen = new Vector2(pc.Position.x - pOpen0.x, pc.Position.z - pOpen0.z).magnitude;
        float dropOpen = pOpen0.y - pc.Position.y;
        Check("p7_map_blocks_walking", map.IsOpen && movedOpen < 0.05f && pc.CurrentSpeed < 0.05f,
            "isOpen=" + map.IsOpen + " movedXZ=" + movedOpen.ToString("F3") + "m (y-drop " + dropOpen.ToString("F2") + "m) speed=" + pc.CurrentSpeed.ToString("F3") + " pos=" + V(pc.Position));

        int openBeforeEsc = map.OpenCount;
        yield return PressKey(Key.Escape);
        yield return null;
        Check("p7_esc_closes_map", !map.IsOpen && !MapUI.ModalOpen && !map.PanelRoot.gameObject.activeSelf && map.OpenCount == openBeforeEsc,
            "isOpen=" + map.IsOpen + " modal=" + MapUI.ModalOpen + " panelActive=" + map.PanelRoot.gameObject.activeSelf + " opens=" + map.OpenCount);

        Vector3 pClosed0 = pc.Position;
        yield return WaitSeconds(0.55f);
        pc.ClearSimulatedInput();
        float movedClosed = new Vector2(pc.Position.x - pClosed0.x, pc.Position.z - pClosed0.z).magnitude;
        Check("p7_walking_resumes_when_closed", !map.IsOpen && movedClosed > 0.6f, "movedXZ=" + movedClosed.ToString("F2") + "m from=" + V(pClosed0) + " to=" + V(pc.Position));
        yield return WaitSeconds(0.2f);

        // ============================================================ 6) HUD button click + X close + M toggle
        {
            int oc = map.OpenCount;
            map.mapButton.onClick.Invoke();
            yield return null;
            yield return null;
            bool opened = map.IsOpen && MapUI.ModalOpen && map.OpenCount == oc + 1 && map.PanelRoot.gameObject.activeSelf;
            map.OnMapButtonClicked();   // already open -> must not open again / count again
            yield return null;
            bool noDouble = map.OpenCount == oc + 1;
            Check("p7_hud_button_opens_map", opened && noDouble, "isOpen=" + map.IsOpen + " modal=" + MapUI.ModalOpen + " opens=" + map.OpenCount + " (before " + oc + ") doubleGuard=" + noDouble);

            map.CloseButton.onClick.Invoke();
            yield return null;
            yield return null;
            Check("p7_x_button_closes_map", !map.IsOpen && !MapUI.ModalOpen && !map.PanelRoot.gameObject.activeSelf,
                "isOpen=" + map.IsOpen + " modal=" + MapUI.ModalOpen + " panelActive=" + map.PanelRoot.gameObject.activeSelf);
        }
        {
            int oc = map.OpenCount;
            yield return PressKey(Key.M);
            yield return null;
            bool openT = map.IsOpen && MapUI.ModalOpen && map.OpenCount == oc + 1;
            yield return PressKey(Key.M);
            yield return null;
            bool closedT = !map.IsOpen && !MapUI.ModalOpen && !map.PanelRoot.gameObject.activeSelf;
            Check("p7_m_key_toggles_map", openT && closedT && map.OpenCount == oc + 1, "firstOpen=" + openT + " secondClosed=" + closedT + " opens=" + map.OpenCount + " (before " + oc + ")");
        }

        // ============================================================ 7) E key + touch button blocked at the shop door while map open
        Place(new Vector3(-41f, 0.28f, -8.0f), 180f);
        yield return WaitSeconds(0.7f);
        Check("p7_door_prompt_baseline", am.HasPrompt && am.PromptText == "Enter Phone Shop" && am.CurrentAreaTitle == "Bazaar",
            "hasPrompt=" + am.HasPrompt + " prompt=\"" + am.PromptText + "\" title=" + am.CurrentAreaTitle + " pos=" + V(pc.Position));
        {
            int tpDoor = am.TeleportCount;
            int oc = map.OpenCount;
            yield return PressKey(Key.M);
            yield return null;
            bool open = map.IsOpen && map.OpenCount == oc + 1;
            yield return PressKey(Key.E);
            yield return WaitSeconds(0.9f);
            bool eBlocked = am.CurrentAreaTitle == "Bazaar" && am.TeleportCount == tpDoor && Mathf.Abs(pc.Position.z - (-8f)) < 0.8f && !am.IsTransitioning;
            Check("p7_map_blocks_e_interact", open && eBlocked, "mapOpen=" + open + " title=" + am.CurrentAreaTitle + " tp=" + am.TeleportCount + " (was " + tpDoor + ") pos=" + V(pc.Position));

            hud.SetTouchLayout(true);
            touchLayoutForced = true;
            yield return WaitSeconds(0.35f);
            bool touchReady = hud.TouchControlsActive && hud.JoystickActive && hud.interactGroup != null && hud.interactGroup.alpha > 0.8f && hud.buttonLabel.text == "ENTER";
            if (hud.interactButton != null) hud.interactButton.onClick.Invoke();
            yield return WaitSeconds(0.9f);
            bool touchBlocked = am.CurrentAreaTitle == "Bazaar" && am.TeleportCount == tpDoor && Mathf.Abs(pc.Position.z - (-8f)) < 0.8f;
            Check("p7_map_blocks_touch_interact", touchReady && touchBlocked, "touchReady=" + touchReady + " alpha=" + (hud.interactGroup != null ? hud.interactGroup.alpha.ToString("F2") : "n/a") +
                " label=" + (hud.buttonLabel != null ? hud.buttonLabel.text : "null") + " title=" + am.CurrentAreaTitle + " tp=" + am.TeleportCount + " (was " + tpDoor + ")");
            hud.SetTouchLayout(false);
            touchLayoutForced = false;
            yield return null;
        }
        yield return PressKey(Key.Escape);
        yield return null;
        Check("p7_esc_closes_after_door_test", !map.IsOpen && !MapUI.ModalOpen, "isOpen=" + map.IsOpen + " modal=" + MapUI.ModalOpen);

        // ============================================================ 8) shop computer modal interplay
        Place(new Vector3(-50.6f, 0.3f, -14.4f), 270f);
        yield return WaitSeconds(0.8f);
        bool compPrompt = am.HasPrompt && am.ActivePromptZone != null && am.ActivePromptZone.zoneId == "shop_computer" &&
                          am.PromptText == "Open Shop Computer" && am.CurrentAreaTitle == "Phone Shop";
        Check("p7_computer_prompt_baseline", compPrompt, "zone=" + (am.ActivePromptZone != null ? am.ActivePromptZone.zoneId : "null") + " prompt=\"" + am.PromptText + "\" title=" + am.CurrentAreaTitle);
        {
            int uiOpen0 = ui.OpenCount;
            yield return PressKey(Key.M);
            yield return null;
            bool open = map.IsOpen;
            yield return PressKey(Key.E);
            yield return WaitSeconds(0.4f);
            bool eBlocked = !ui.IsOpen && !ShopComputerUI.ModalOpen && ui.OpenCount == uiOpen0;
            ui.Open();   // direct call bypassing the HUD gate - ShopComputerUI.Open must also refuse while the map is open
            yield return null;
            yield return null;
            bool directBlocked = !ui.IsOpen && !ShopComputerUI.ModalOpen && ui.OpenCount == uiOpen0;
            Check("p7_map_blocks_shop_computer", open && eBlocked && directBlocked,
                "mapOpen=" + open + " eBlocked=" + eBlocked + " directBlocked=" + directBlocked + " uiOpen=" + ui.IsOpen + " uiOpens=" + ui.OpenCount);

            yield return PressKey(Key.M);
            yield return null;
            bool mapClosed = !map.IsOpen && !MapUI.ModalOpen;
            yield return PressKey(Key.E);
            yield return WaitSeconds(0.45f);
            bool uiOpened = ui.IsOpen && ShopComputerUI.ModalOpen && ui.OpenCount == uiOpen0 + 1;
            Check("p7_shop_opens_after_map_closed", mapClosed && uiOpened,
                "mapClosed=" + mapClosed + " uiOpen=" + ui.IsOpen + " uiModal=" + ShopComputerUI.ModalOpen + " uiOpens=" + ui.OpenCount + " (before " + uiOpen0 + ")");

            int mapOpenBefore = map.OpenCount;
            yield return PressKey(Key.M);
            yield return null;
            yield return null;
            Check("p7_map_blocked_while_shop_open", ui.IsOpen && !map.IsOpen && !MapUI.ModalOpen && map.OpenCount == mapOpenBefore,
                "uiOpen=" + ui.IsOpen + " mapOpen=" + map.IsOpen + " mapOpens=" + map.OpenCount + " (before " + mapOpenBefore + ")");

            bool sibOk = ui.PanelRoot != null && map.PanelRoot.GetSiblingIndex() < ui.PanelRoot.GetSiblingIndex() &&
                         ui.PanelRoot.GetSiblingIndex() < hud.fadeImage.transform.GetSiblingIndex() && map.PanelRoot.GetSiblingIndex() < hud.fadeImage.transform.GetSiblingIndex();
            Check("p7_modal_sibling_order", sibOk, "map=" + map.PanelRoot.GetSiblingIndex() + " shop=" + (ui.PanelRoot != null ? ui.PanelRoot.GetSiblingIndex() : -1) + " fade=" + hud.fadeImage.transform.GetSiblingIndex());

            ui.Close();
            yield return null;
            yield return null;
            Check("p7_shop_closed_cleanup", !ui.IsOpen && !ShopComputerUI.ModalOpen && !map.IsOpen, "uiOpen=" + ui.IsOpen + " mapOpen=" + map.IsOpen);
        }

        // ============================================================ 9) HUD screenshots (desktop + touch)
        Place(new Vector3(-41f, 0.28f, -3.6f), 180f);
        yield return WaitSeconds(0.5f);
        bool clean = !map.IsOpen && !MapUI.ModalOpen && !ui.IsOpen && !ShopComputerUI.ModalOpen && !hud.TouchControlsActive;
        Check("p7_clean_hud_state_before_shots", clean, "mapOpen=" + map.IsOpen + " uiOpen=" + ui.IsOpen + " touch=" + hud.TouchControlsActive);
        yield return TakeShot("p7_04_hud_map_button.png");

        Place(new Vector3(-41f, 0.28f, -8.0f), 180f);
        hud.SetTouchLayout(true);
        touchLayoutForced = true;
        yield return WaitSeconds(0.7f);
        yield return TakeShot("p7_05_touch_hud.png");
        hud.SetTouchLayout(false);
        touchLayoutForced = false;
        yield return null;

        // ============================================================ 10) screenshot quality
        {
            int n = shotLog.Count;
            float minNonBg = 1f; int minColors = int.MaxValue;
            for (int i = 0; i < shotNonBg.Count; i++)
            {
                if (shotNonBg[i] < minNonBg) minNonBg = shotNonBg[i];
                if (shotColors[i] < minColors) minColors = shotColors[i];
            }
            Check("p7_screenshots_render_map_and_hud", n >= 5 && minNonBg >= 0.20f && minColors >= 24,
                "shots=" + n + " minNonBg=" + minNonBg.ToString("P0") + " minColors=" + minColors);
        }

        yield return Finish(null);
    }

    IEnumerator Finish(string reason)
    {
        if (!string.IsNullOrEmpty(reason)) { sb.AppendLine("ABORT " + reason); Debug.Log("PHASE7_TEST ABORT " + reason); }
        string summary = "PHASE7_TEST_SUMMARY pass=" + passCount + " fail=" + FailCount + " shots=" + shotLog.Count;
        sb.AppendLine(summary);
        sb.AppendLine("DONE");
        try
        {
            if (!string.IsNullOrEmpty(outDir))
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "phase7_playtest_results.txt"), sb.ToString());
            }
        }
        catch (Exception e) { Debug.LogWarning("PHASE7_TEST_RESULT_WRITE_FAIL " + e.Message); }
        Debug.Log(summary);
        Debug.Log("PHASE7_TEST_DONE");

        // never leave the test session's save or UI state behind - the player starts fresh
        SaveSystem.Delete();
        try
        {
            if (pc != null) pc.ClearSimulatedInput();
            if (hud != null && touchLayoutForced) hud.SetTouchLayout(false);
            if (map != null && map.IsOpen) map.Close();
            if (ui != null && ui.IsOpen) ui.Close();
        }
        catch (Exception e) { Debug.LogWarning("PHASE7_TEST_CLEANUP_WARN " + e.Message); }
        yield return null;
        IsFinished = true;
    }
}
