using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Phase 6 - automated play-mode verification driver for the supplier delivery pipeline.
/// Added at runtime by Phase6PlayTest.Run (never saved to the scene).
/// Checks: DeliveryManager install + refs, van prefab scale/wheels, ORDERS tab rows/qty/price,
/// placing an order deducts cash, the van spawns - drives to the warehouse shutter - the worker
/// unloads cardboard boxes inside the shutter - stock arrives; a second order queues while the
/// first one runs; insufficient-cash is rejected (button disabled + error message); pending
/// orders persist to ShopState; screenshots of the ORDERS tab, arriving van, unloading and the
/// stacked boxes. Writes Docs/Phase6/phase6_playtest_results.txt and p6_*.png (1280x720).
/// </summary>
public class Phase6TestDriver : MonoBehaviour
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
    ShopManager mgr;
    ShopComputerUI ui;
    DeliveryManager dm;
    CustomerDirector director;
    DayNightWeather env;
    Camera mainCam;
    Canvas canvas;

    readonly StringBuilder sb = new StringBuilder();
    int passCount;
    readonly List<string> shotLog = new List<string>();
    readonly List<float> shotNonBg = new List<float>();
    readonly List<int> shotColors = new List<int>();

    // ------------------------------------------------------------------ helpers
    void Note(string msg)
    {
        Debug.Log("PHASE6_TEST INFO " + msg);
        sb.AppendLine("INFO " + msg);
    }

    void Check(string name, bool ok, string detail)
    {
        if (ok) passCount++;
        else FailCount++;
        string line = (ok ? "PASS " : "FAIL ") + name + " | " + detail;
        Debug.Log("PHASE6_TEST " + line);
        sb.AppendLine(line);
    }

    static string V(Vector3 v) { return string.Format("({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z); }

    static float YawTo(Vector3 from, Vector3 to)
    {
        float y = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        if (y < 0f) y += 360f;
        return y;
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

    void PlaceViewing(Vector3 pos, Vector3 lookAt)
    {
        Place(pos, YawTo(pos, lookAt));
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
        catch (Exception e) { Debug.LogWarning("PHASE6_TEST SHOT_REQ_WARN " + e.Message); }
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
        Debug.Log("PHASE6_TEST SHOT " + line);
        sb.AppendLine("SHOT " + line);
        Destroy(tex);
        rt.Release();
        Destroy(rt);
        yield return null;
    }

    // ------------------------------------------------------------------ main
    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(outDir, "p6_*.png")) { try { File.Delete(f); } catch { } }
        }

        yield return null; yield return null; yield return null;

        pc = FindFirstObjectByType<PlayerController>();
        camRig = FindFirstObjectByType<ThirdPersonCamera>();
        am = FindFirstObjectByType<AreaManager>();
        hud = FindFirstObjectByType<GameHUD>();
        mgr = ShopManager.Instance != null ? ShopManager.Instance : FindFirstObjectByType<ShopManager>();
        ui = FindFirstObjectByType<ShopComputerUI>();
        dm = DeliveryManager.Instance != null ? DeliveryManager.Instance : FindFirstObjectByType<DeliveryManager>();
        director = CustomerDirector.Instance != null ? CustomerDirector.Instance : FindFirstObjectByType<CustomerDirector>();
        env = DayNightWeather.Instance != null ? DayNightWeather.Instance : FindFirstObjectByType<DayNightWeather>();
        mainCam = Camera.main;
        if (mainCam == null && camRig != null) mainCam = camRig.GetComponent<Camera>();
        if (mainCam == null) mainCam = FindFirstObjectByType<Camera>();
        if (hud != null) canvas = hud.GetComponent<Canvas>();

        bool refsOk = pc != null && camRig != null && am != null && hud != null && mgr != null && ui != null && dm != null &&
                      mainCam != null && canvas != null && dm.manager == mgr && dm.vanPrefab != null &&
                      dm.vanSpawn != null && dm.vanApproach != null && dm.vanStop != null && dm.vanExit != null &&
                      dm.workerIdle != null && dm.boxStack != null && dm.customers != null &&
                      dm.WorkerNpc != null && dm.WorkerRig != null && dm.WorkerRig.RigReady &&
                      GameObject.Find("DeliverySystem") != null;
        Check("p6_scene_refs", refsOk,
            "pc=" + (pc != null) + " camRig=" + (camRig != null) + " hud=" + (hud != null) + " shop=" + (mgr != null) +
            " ui=" + (ui != null) + " dm=" + (dm != null) + " vanPrefab=" + (dm != null && dm.vanPrefab != null) +
            " points=" + (dm != null && dm.vanSpawn != null && dm.vanStop != null && dm.boxStack != null) +
            " worker=" + (dm != null && dm.WorkerNpc != null) + " rigReady=" + (dm != null && dm.WorkerRig != null && dm.WorkerRig.RigReady));
        if (pc == null || camRig == null || mgr == null || ui == null || dm == null || mainCam == null)
        {
            yield return Finish("missing scene references");
            yield break;
        }
        if (!ui.IsBuilt) { yield return null; yield return null; }
        if (!ui.IsBuilt) { yield return Finish("ShopComputerUI did not build"); yield break; }

        // van prefab sanity (scaled to ~5.4 m, wheels discovered)
        var dvPrefab = dm.vanPrefab.GetComponent<DeliveryVan>();
        int wheels = dvPrefab != null && dvPrefab.wheels != null ? dvPrefab.wheels.Length : 0;
        var prefabRends = dm.vanPrefab.GetComponentsInChildren<Renderer>(true);
        Bounds pb = prefabRends.Length > 0 ? prefabRends[0].bounds : new Bounds();
        for (int i = 1; i < prefabRends.Length; i++) pb.Encapsulate(prefabRends[i].bounds);
        Check("p6_van_prefab", prefabRends.Length > 0 && pb.size.z > 3.5f && pb.size.z < 7.5f && pb.size.y > 1.4f && pb.size.y < 5f,
            "renderers=" + prefabRends.Length + " size=" + V(pb.size) + " prefabWheels=" + wheels + " (auto-collected at runtime)");

        // deterministic fresh state
        SaveSystem.Delete();
        mgr.ResetSave();
        yield return null; yield return null;
        if (env != null) { env.autoAdvance = false; env.autoWeather = false; }
        if (director != null) director.autoSpawn = false;
        hud.SetTouchLayout(false);
        dm.timeScale = 2.5f;   // fast-forward the walking/unloading for the test
        yield return null;

        // ---------------- ORDERS tab UI
        ui.Open();
        yield return WaitSeconds(0.5f);
        ui.SelectTab(ShopComputerUI.ShopTab.Orders);
        yield return WaitSeconds(0.5f);
        Check("p6_orders_tab_active", ui.OrdersPage != null && ui.OrdersPage.activeSelf && ui.TabOrdersButton != null,
            "page=" + (ui.OrdersPage != null) + " active=" + (ui.OrdersPage != null && ui.OrdersPage.activeSelf));
        int rows = 0;
        foreach (var p in ShopCatalog.Products) if (ui.GetOrderButton(p.id) != null) rows++;
        Check("p6_orders_rows", rows == ShopCatalog.Count, "rows=" + rows + "/" + ShopCatalog.Count);
        string qtyDefault = ui.GetOrderQtyText("nova_5g") != null ? ui.GetOrderQtyText("nova_5g").text : "null";
        Check("p6_orders_qty_default", qtyDefault == "5", "qty=" + qtyDefault);
        var plus = ui.GetOrderQtyPlusButton("nova_5g");
        if (plus != null) plus.onClick.Invoke();
        yield return null;
        string qtyTxt = ui.GetOrderQtyText("nova_5g") != null ? ui.GetOrderQtyText("nova_5g").text : "null";
        Check("p6_orders_qty_step", qtyTxt == "10", "qty=" + qtyTxt);
        string priceTxt = ui.GetOrderPriceText("nova_5g") != null ? ui.GetOrderPriceText("nova_5g").text : "null";
        Check("p6_orders_price", priceTxt.Contains("98,500"), "price=\"" + priceTxt + "\"");
        yield return TakeShot("p6_01_orders_tab.png");

        // ---------------- place order 1: Nova 5G x10 = 98,000 + 500 fee
        int cashBefore = mgr.State.cash;
        int stockBefore = mgr.State.StockOf("nova_5g");
        var orderBtn = ui.GetOrderButton("nova_5g");
        Check("p6_order_button_enabled", orderBtn != null && orderBtn.interactable, "interactable=" + (orderBtn != null && orderBtn.interactable));
        if (orderBtn != null) orderBtn.onClick.Invoke();
        yield return WaitSeconds(0.6f);
        Check("p6_order_placed", !ui.LastMessageIsError && mgr.State.cash == cashBefore - 98500 && (dm.Active != null || dm.QueuedCount > 0),
            "cash=" + mgr.State.cash + " (before " + cashBefore + ") active=" + (dm.Active != null) +
            " queued=" + dm.QueuedCount + " msg=\"" + ui.LastMessage + "\"");
        ui.Close();
        yield return WaitSeconds(0.3f);

        // ---------------- van drives in
        float t = 0f;
        while (dm.VanInstance == null && t < 10f) { t += Time.deltaTime; yield return null; }
        Check("p6_van_spawned", dm.VanInstance != null, "t=" + t.ToString("F1") + "s");

        t = 0f;
        while ((dm.Active == null || dm.Active.status != "Unloading") && t < 60f) { t += Time.deltaTime; yield return null; }
        bool arrived = dm.Active != null && dm.Active.status == "Unloading" && dm.VanInstance != null &&
                       Vector3.Distance(dm.VanInstance.transform.position, dm.vanStop.position) < 2.0f;
        Check("p6_van_arrived", arrived,
            "t=" + t.ToString("F1") + "s status=" + (dm.Active != null ? dm.Active.status : "none") +
            " vanPos=" + (dm.VanInstance != null ? V(dm.VanInstance.transform.position) : "null"));

        // runtime wheels: auto-collected by DeliveryVan (the 4 road wheels, never the steering wheel)
        var dvNow = dm.VanInstance != null ? dm.VanInstance.GetComponent<DeliveryVan>() : null;
        int wheelN = dvNow != null && dvNow.wheels != null ? dvNow.wheels.Length : 0;
        var wheelNames = new List<string>();
        if (dvNow != null && dvNow.wheels != null)
            foreach (var w in dvNow.wheels) if (w != null) wheelNames.Add(w.name);
        bool wheelsOk = wheelN == 4 && dvNow.wheelRadius > 0.15f && dvNow.wheelRadius < 0.55f;
        foreach (var wn in wheelNames) if (wn.ToLowerInvariant().Contains("steer")) wheelsOk = false;
        Check("p6_van_wheels", wheelsOk,
            "wheels=" + wheelN + " radius=" + (dvNow != null ? dvNow.wheelRadius.ToString("F2") : "n/a") + " nodes=" + string.Join(",", wheelNames.ToArray()));

        // van parked at the warehouse (reviewed view from the west side of the forecourt)
        PlaceViewing(new Vector3(108.5f, 0.30f, 8.6f), new Vector3(117.5f, 1.4f, 6.6f));
        yield return WaitSeconds(0.4f);
        yield return TakeShot("p6_02_van_arrived.png");

        // queue a second order while the first unloads (tests the pending queue)
        string err2;
        int accStockBefore = mgr.State.StockOf("acc_charger");
        bool q2 = dm.PlaceOrder("acc_charger", 5, out err2);
        Check("p6_order2_queued", q2 && dm.QueuedCount == 1, "placed=" + q2 + " queued=" + dm.QueuedCount + " err=" + err2);

        // worker walks to the van
        yield return WaitSeconds(1.0f);
        float workerMove = Vector3.Distance(dm.WorkerNpc.transform.position, dm.workerIdle.position);
        Check("p6_worker_at_van", workerMove > 1.2f,
            "workerMoved=" + workerMove.ToString("F2") + " workerPos=" + V(dm.WorkerNpc.transform.position));

        // shot: worker carrying the first cardboard box from the van across the forecourt
        PlaceViewing(new Vector3(108.5f, 0.30f, 8.6f), new Vector3(117.5f, 1.4f, 6.6f));
        t = 0f;
        Vector3 wp = dm.WorkerNpc.transform.position;
        while (t < 25f)
        {
            wp = dm.WorkerNpc.transform.position;
            if (dm.BoxesInWorld == 0 && dm.Active != null && dm.Active.status == "Unloading" && wp.z > 7.4f && wp.z < 10.4f && wp.x > 113.5f) break;
            t += Time.deltaTime;
            yield return null;
        }
        PlaceViewing(new Vector3(108.5f, 0.30f, 8.6f), new Vector3(wp.x, 1.05f, wp.z));
        yield return null;
        yield return null;
        yield return TakeShot("p6_03_carrying_box.png");

        // boxes get unloaded
        t = 0f;
        while (dm.BoxesInWorld < 1 && t < 30f) { t += Time.deltaTime; yield return null; }
        Check("p6_boxes_unloaded", dm.BoxesInWorld >= 1, "boxes=" + dm.BoxesInWorld + " t=" + t.ToString("F1") + "s");

        // order 1 completes -> stock added
        t = 0f;
        while (dm.DeliveredTotal < 1 && t < 90f) { t += Time.deltaTime; yield return null; }
        Check("p6_delivery1_done", dm.DeliveredTotal >= 1 && mgr.State.StockOf("nova_5g") == stockBefore + 10,
            "delivered=" + dm.DeliveredTotal + " novaStock=" + mgr.State.StockOf("nova_5g") + " (before " + stockBefore + ") t=" + t.ToString("F1") + "s");

        // queued order 2 runs next
        t = 0f;
        while (dm.DeliveredTotal < 2 && t < 120f) { t += Time.deltaTime; yield return null; }
        Check("p6_delivery2_done", dm.DeliveredTotal >= 2 && mgr.State.StockOf("acc_charger") == accStockBefore + 5,
            "delivered=" + dm.DeliveredTotal + " accStock=" + mgr.State.StockOf("acc_charger") + " (before " + accStockBefore + ") t=" + t.ToString("F1") + "s");

        // van leaves, worker returns to his post
        t = 0f;
        while (dm.VanInstance != null && t < 60f) { t += Time.deltaTime; yield return null; }
        float workerHome = Vector3.Distance(dm.WorkerNpc.transform.position, dm.workerIdle.position);
        Check("p6_van_left_worker_home", dm.VanInstance == null && workerHome < 1.3f,
            "van=" + (dm.VanInstance != null) + " workerDist=" + workerHome.ToString("F2") + " boxes=" + dm.BoxesInWorld);

        // boxes stacked inside the warehouse (2 boxes order1 + 1 box order2)
        Vector3 boxPos = dm.FirstBoxPos;
        Check("p6_boxes_inside_warehouse", dm.BoxesInWorld == 3 && boxPos.z > 15.2f && boxPos.z < 22f,
            "boxes=" + dm.BoxesInWorld + " firstBox=" + V(boxPos));
        PlaceViewing(new Vector3(113.0f, 0.30f, 15.6f), new Vector3(114.7f, 0.55f, 17.5f));
        yield return WaitSeconds(0.6f);
        yield return TakeShot("p6_04_boxes_warehouse.png");

        // ---------------- insufficient cash: button disabled + direct call rejected
        mgr.State.cash = 300;
        mgr.RaiseChanged();
        yield return WaitSeconds(0.4f);
        ui.Open();
        yield return WaitSeconds(0.5f);
        ui.SelectTab(ShopComputerUI.ShopTab.Orders);
        yield return WaitSeconds(0.4f);
        var noCashBtn = ui.GetOrderButton("kiran_12_pro");
        Check("p6_order_button_disabled_when_broke", noCashBtn != null && !noCashBtn.interactable,
            "interactable=" + (noCashBtn != null && noCashBtn.interactable) + " label=" + (noCashBtn != null ? "set" : "null"));
        ui.OnPlaceOrder("kiran_12_pro");   // direct call bypasses the disabled button
        yield return WaitSeconds(0.4f);
        Check("p6_no_cash_rejected", ui.LastMessageIsError && dm.QueuedCount == 0 && dm.Active == null,
            "err=" + ui.LastMessageIsError + " msg=\"" + ui.LastMessage + "\" queued=" + dm.QueuedCount);

        // ---------------- third order via UI + pending persistence while in flight
        mgr.State.cash = 50000;
        mgr.RaiseChanged();
        yield return null;
        int bharatStockBefore = mgr.State.StockOf("bharat_s1");
        var b3 = ui.GetOrderButton("bharat_s1");
        if (b3 != null) b3.onClick.Invoke();
        yield return WaitSeconds(0.6f);
        Check("p6_order3_placed", !ui.LastMessageIsError && (dm.Active != null || dm.QueuedCount > 0), "msg=\"" + ui.LastMessage + "\"");
        yield return WaitSeconds(2.0f);
        Check("p6_pending_saved", mgr.State.pendingOrders.Count >= 1 && dm.Active != null,
            "pending=" + mgr.State.pendingOrders.Count + " active=" + (dm.Active != null ? dm.Active.code : "none"));
        ui.Close();
        t = 0f;
        while (dm.DeliveredTotal < 3 && t < 120f) { t += Time.deltaTime; yield return null; }
        Check("p6_delivery3_done", dm.DeliveredTotal >= 3 && mgr.State.StockOf("bharat_s1") == bharatStockBefore + 5,
            "delivered=" + dm.DeliveredTotal + " bharatStock=" + mgr.State.StockOf("bharat_s1") + " (before " + bharatStockBefore + ")");

        // ---------------- screenshots quality
        int n = shotLog.Count;
        float minNonBg = 1f; int minColors = int.MaxValue;
        for (int i = 0; i < shotNonBg.Count; i++)
        {
            if (shotNonBg[i] < minNonBg) minNonBg = shotNonBg[i];
            if (shotColors[i] < minColors) minColors = shotColors[i];
        }
        bool shotsOk = n >= 4 && minNonBg >= 0.20f && minColors >= 24;
        Check("p6_screenshots_render_world_and_ui", shotsOk,
            "shots=" + n + " minNonBg=" + minNonBg.ToString("P0") + " minColors=" + minColors);

        yield return Finish(null);
    }

    IEnumerator Finish(string reason)
    {
        if (!string.IsNullOrEmpty(reason)) { sb.AppendLine("ABORT " + reason); Debug.Log("PHASE6_TEST ABORT " + reason); }
        string summary = "PHASE6_TEST_SUMMARY pass=" + passCount + " fail=" + FailCount + " shots=" + shotLog.Count;
        sb.AppendLine(summary);
        sb.AppendLine("DONE");
        try
        {
            if (!string.IsNullOrEmpty(outDir))
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "phase6_playtest_results.txt"), sb.ToString());
            }
        }
        catch (Exception e) { Debug.LogWarning("PHASE6_TEST_RESULT_WRITE_FAIL " + e.Message); }
        Debug.Log(summary);
        Debug.Log("PHASE6_TEST_DONE");

        // never leave the test session's save behind - the player starts fresh
        SaveSystem.Delete();
        yield return null;
        IsFinished = true;
    }
}
