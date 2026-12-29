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
using Random = System.Random;

/// <summary>
/// Phase 4 - automated play-mode verification driver.
/// Added at runtime by Phase4PlayTest.Run (never saved to the scene).
/// Part 1: pure logic (staff catalog, customer roster, request generation, bargaining rules,
/// CheckoutItems + cart preservation, salaries / New Day, stats + JSON round trip).
/// Part 2: the real scene - rigged NPC-pack models (17 FBX + URP materials), scripted customers
/// walking / browsing / queueing, serve zone prompt, E key + touch SERVE button opening BargainUI,
/// modal movement + patience freeze, offer stepper, counter -> accept, accept ask, walkout, refuse,
/// tired walkout, X / ESC / talk later keeping the customer waiting, staff hiring from the STAFF tab
/// (cashier Priya auto-bills, helper Ramesh restocks on New Day), firing, save reset and the
/// distance-gated auto-spawn cap.
/// Writes Docs/Phase4/phase4_playtest_results.txt and p4_*.png (1280x720).
/// </summary>
public class Phase4TestDriver : MonoBehaviour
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
    CustomerDirector director;
    BargainUI bargain;
    HudToast toast;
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
        Debug.Log("PHASE4_TEST INFO " + msg);
        sb.AppendLine("INFO " + msg);
    }

    void Check(string name, bool ok, string detail)
    {
        if (ok) passCount++; else FailCount++;
        string line = (ok ? "PASS " : "FAIL ") + name + " | " + detail;
        Debug.Log("PHASE4_TEST " + line);
        sb.AppendLine(line);
    }

    static string V(Vector3 v) { return string.Format("({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z); }

    static float YawTo(Vector3 from, Vector3 to)
    {
        float y = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        if (y < 0f) y += 360f;
        return y;
    }

    static float YawOf(Transform t)
    {
        float y = t.eulerAngles.y;
        return y < 0f ? y + 360f : y;
    }

    static float YawDelta(float a, float b)
    {
        float d = Mathf.Repeat(a - b + 180f, 360f) - 180f;
        return Mathf.Abs(d);
    }

    static Transform FindDeep(Transform root, string name)
    {
        if (root == null) return null;
        if (root.name == name) return root;
        for (int i = 0; i < root.childCount; i++)
        {
            var r = FindDeep(root.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    static int CountDeep(Transform root, string name)
    {
        if (root == null) return 0;
        int n = root.name == name ? 1 : 0;
        for (int i = 0; i < root.childCount; i++) n += CountDeep(root.GetChild(i), name);
        return n;
    }

    /// <summary>Checks the visible NPC model under a character/staff root: real skinned mesh, URP material + texture, rig.</summary>
    bool InspectNpc(GameObject root, string modelId, out string detail)
    {
        detail = "";
        if (root == null) { detail = "root=null"; return false; }
        var wrapper = root.transform.Find("NpcModel_" + modelId);
        bool noFallback = CountDeep(root.transform, "FallbackCapsule") == 0;
        bool wrapperOk = wrapper != null;
        var smr = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
        var anim = root.GetComponent<NpcRigAnimator>();
        Material mat = NpcFactory.LoadMaterial(modelId);
        Texture tex = Resources.Load<Texture2D>("Customers/" + modelId + "_tex");
        bool rigOk = anim != null && anim.RigReady && anim.BoneCount == 19 && string.IsNullOrEmpty(anim.MissingSummary);
        bool meshOk = smr != null && smr.sharedMesh != null && smr.localBounds.size.y > 1.2f && !smr.updateWhenOffscreen;
        bool matOk = mat != null && tex != null && smr != null && smr.sharedMaterial == mat && mat.mainTexture == tex;
        // world-space bounds (localBounds of an imported SkinnedMeshRenderer is in the mesh node's own space,
        // so measure the AABB relative to the character root: feet must sit on the ground at the root)
        float h = 0f, feet = 99f;
        if (smr != null)
        {
            Bounds wb = smr.bounds;
            h = wb.size.y;
            feet = wb.min.y - root.transform.position.y;
        }
        bool boundsOk = h >= 1.35f && h <= 2.20f && feet > -0.25f && feet < 0.35f;
        string rends = "";
        var allRends = root.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < allRends.Length && i < 4; i++) rends += (i > 0 ? "," : "") + allRends[i].GetType().Name + ":" + allRends[i].name;
        detail = "model=" + modelId + " wrapper=" + wrapperOk + " smr=" + (smr != null) + " rends=[" + rends + "] height=" + h.ToString("F2") + " feetY=" + feet.ToString("F2") +
                 " bones=" + (anim != null ? anim.BoneCount : -1) + " rigReady=" + (anim != null && anim.RigReady) + " mat=" + (mat != null) +
                 " tex=" + (tex != null) + " matMatch=" + (smr != null && smr.sharedMaterial == mat) + " fallback=" + !noFallback + " boundsOk=" + boundsOk;
        return wrapperOk && noFallback && noFallback && rigOk && meshOk && matOk && boundsOk;
    }

    bool InCanvas(RectTransform rect, out string detail)
    {
        detail = "";
        if (rect == null || canvas == null) { detail = "rect/canvas null"; return false; }
        Rect cr = ((RectTransform)canvas.transform).rect;
        var wc = new Vector3[4];
        rect.GetWorldCorners(wc);
        Vector3 wmin = new Vector3(float.MaxValue, float.MaxValue, 0f), wmax = new Vector3(float.MinValue, float.MinValue, 0f);
        for (int i = 0; i < 4; i++)
        {
            Vector3 lp = canvas.transform.InverseTransformPoint(wc[i]);
            wmin = Vector3.Min(wmin, lp); wmax = Vector3.Max(wmax, lp);
        }
        bool inside = wmin.x >= cr.xMin - 1f && wmax.x <= cr.xMax + 1f && wmin.y >= cr.yMin - 1f && wmax.y <= cr.yMax + 1f;
        detail = "canvas=" + cr.width.ToString("F0") + "x" + cr.height.ToString("F0") +
                 " window=" + (wmax.x - wmin.x).ToString("F0") + "x" + (wmax.y - wmin.y).ToString("F0") +
                 " inside=" + inside + " scale=" + rect.localScale.x.ToString("F3");
        return inside;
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
        catch (Exception e) { Debug.LogWarning("PHASE4_TEST SHOT_REQ_WARN " + e.Message); }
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
        Debug.Log("PHASE4_TEST SHOT " + line);
        sb.AppendLine("SHOT " + line);
        Destroy(tex);
        rt.Release();
        Destroy(rt);
        yield return null;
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

    // ------------------------------------------------------------------ main
    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(outDir, "p4_*.png")) { try { File.Delete(f); } catch { } }
        }

        yield return null; yield return null; yield return null;

        pc = FindFirstObjectByType<PlayerController>();
        camRig = FindFirstObjectByType<ThirdPersonCamera>();
        am = FindFirstObjectByType<AreaManager>();
        hud = FindFirstObjectByType<GameHUD>();
        mgr = ShopManager.Instance != null ? ShopManager.Instance : FindFirstObjectByType<ShopManager>();
        ui = FindFirstObjectByType<ShopComputerUI>();
        director = CustomerDirector.Instance != null ? CustomerDirector.Instance : FindFirstObjectByType<CustomerDirector>();
        bargain = FindFirstObjectByType<BargainUI>();
        toast = FindFirstObjectByType<HudToast>();
        mainCam = Camera.main;
        if (mainCam == null && camRig != null) mainCam = camRig.GetComponent<Camera>();
        if (mainCam == null) mainCam = FindFirstObjectByType<Camera>();
        if (hud != null) canvas = hud.GetComponent<Canvas>();

        Check("p4_scene_refs",
            pc != null && camRig != null && am != null && hud != null && mgr != null && ui != null && mainCam != null && canvas != null &&
            director != null && bargain != null && toast != null && director.manager != null && director.bargain == bargain &&
            director.serveZone != null && director.Toast != null,
            "pc=" + (pc != null) + " camRig=" + (camRig != null) + " areaMgr=" + (am != null) + " hud=" + (hud != null) +
            " shopMgr=" + (mgr != null) + " shopUi=" + (ui != null) + " director=" + (director != null) + " bargain=" + (bargain != null) +
            " toast=" + (toast != null) + " camera=" + (mainCam != null) + " canvas=" + (canvas != null));
        if (pc == null || camRig == null || am == null || hud == null || mgr == null || ui == null || mainCam == null || canvas == null ||
            director == null || bargain == null || toast == null)
        {
            yield return Finish("missing scene references");
            yield break;
        }
        if (!ui.IsBuilt || !bargain.IsBuilt) { yield return null; yield return null; }
        if (!ui.IsBuilt || !bargain.IsBuilt)
        {
            yield return Finish("ShopComputerUI/BargainUI did not build built=" + ui.IsBuilt + "/" + bargain.IsBuilt);
            yield break;
        }

        // deterministic fresh start
        SaveSystem.Delete();
        mgr.ResetSave();
        yield return null; yield return null;
        var st = mgr.State;

        yield return RunPureLogic();

        yield return RunSceneFlows();

        yield return Finish(null);
    }

    // ================================================================== PART 1: pure logic
    IEnumerator RunPureLogic()
    {
        string err = "";

        // ---------------- staff catalog
        var staffAll = StaffCatalog.All;
        var cashierDef = StaffCatalog.Find(StaffCatalog.CashierId);
        var helperDef = StaffCatalog.Find(StaffCatalog.StockHelperId);
        bool staffOk = staffAll != null && staffAll.Length == 2 && StaffCatalog.Count == 2 &&
                       cashierDef != null && cashierDef.name == "Priya Nair" && cashierDef.role == "Cashier" && cashierDef.dailySalary == 350 &&
                       cashierDef.modelId == "NPC_08" && !string.IsNullOrEmpty(cashierDef.description) && !string.IsNullOrEmpty(cashierDef.perk) &&
                       helperDef != null && helperDef.name == "Ramesh Yadav" && helperDef.role == "Stock Helper" && helperDef.dailySalary == 250 &&
                       helperDef.modelId == "NPC_13" && !string.IsNullOrEmpty(helperDef.description) && !string.IsNullOrEmpty(helperDef.perk) &&
                       StaffCatalog.LowStockThreshold == 3 && StaffCatalog.HelperRestockQty == 10 &&
                       StaffCatalog.Find("nobody") == null && StaffCatalog.Find("") == null && StaffCatalog.Find(null) == null;
        Check("p4_staff_catalog", staffOk,
            "count=" + (staffAll != null ? staffAll.Length : -1) + " cashier=" + (cashierDef != null ? cashierDef.name + "/" + cashierDef.role + "/" + cashierDef.dailySalary + "/" + cashierDef.modelId : "<null>") +
            " helper=" + (helperDef != null ? helperDef.name + "/" + helperDef.role + "/" + helperDef.dailySalary + "/" + helperDef.modelId : "<null>") +
            " threshold=" + StaffCatalog.LowStockThreshold + " qty=" + StaffCatalog.HelperRestockQty);

        // ---------------- customer roster (15 civillians from the 20-NPC pack; staff + cops excluded)
        var custAll = CustomerCatalog.All;
        bool rosterOk = custAll != null && custAll.Length == 15 && CustomerCatalog.Count == 15;
        var cIds = new HashSet<string>();
        var cModels = new HashSet<string>();
        var staffModels = new HashSet<string> { "NPC_08", "NPC_13" };
        int accessoryOnly = 0, modelPresent = 0;
        string rosterBad = "";
        for (int i = 0; i < custAll.Length; i++)
        {
            var d = custAll[i];
            if (d == null) { rosterOk = false; rosterBad += "[null]"; continue; }
            if (string.IsNullOrEmpty(d.id) || !cIds.Add(d.id)) { rosterOk = false; rosterBad += "[id:" + d.id + "]"; }
            if (string.IsNullOrEmpty(d.modelId) || !cModels.Add(d.modelId)) { rosterOk = false; rosterBad += "[model:" + d.modelId + "]"; }
            if (staffModels.Contains(d.modelId) || d.modelId == "NPC_18" || d.modelId == "NPC_19" || d.modelId == "NPC_20") { rosterOk = false; rosterBad += "[excluded:" + d.modelId + "]"; }
            if (string.IsNullOrEmpty(d.name) || string.IsNullOrEmpty(d.personality) || string.IsNullOrEmpty(d.greeting)) { rosterOk = false; rosterBad += "[text:" + d.id + "]"; }
            if (d.patience < 15f || d.patience > 65f || d.askFactor <= 0f || d.minFactor <= 0f || d.minFactor >= d.askFactor) { rosterOk = false; rosterBad += "[tuning:" + d.id + "]"; }
            if (d.colorIndex < 0 || d.colorIndex > 3) { rosterOk = false; rosterBad += "[color:" + d.id + "]"; }
            if (d.prefersAccessory) accessoryOnly++;
            if (NpcFactory.HasModel(d.modelId)) modelPresent++;
            if (CustomerCatalog.Find(d.id) != d || CustomerCatalog.FindByModel(d.modelId) != d) { rosterOk = false; rosterBad += "[lookup:" + d.id + "]"; }
        }
        bool allPackCovered = true;
        foreach (var m in cModels) allPackCovered &= NpcFactory.HasModel(m);
        allPackCovered &= cModels.Contains("NPC_08") == false && cModels.Contains("NPC_13") == false;
        allPackCovered &= cModels.Count + staffModels.Count == 17;
        Check("p4_customer_roster", rosterOk && accessoryOnly == 2 && modelPresent == 15 && allPackCovered && CustomerCatalog.Find("nobody") == null && CustomerCatalog.FindByModel("NPC_08") == null,
            "count=" + (custAll != null ? custAll.Length : -1) + " uniqueIds=" + cIds.Count + " models=" + cModels.Count + " accessoryOnly=" + accessoryOnly +
            " modelsPresent=" + modelPresent + "/15 packCovered=" + allPackCovered + " bad=" + (rosterBad == "" ? "none" : rosterBad));

        // ---------------- CalcAsk rules
        int ask, min; bool askOk = true; string askDetail = "";
        CustomerCatalog.CalcAsk(3.9f, 0.6f, 0.3f, out ask, out min);
        askOk &= ask == 0 && min == 0; askDetail += "m3.9=(" + ask + "," + min + ") ";
        CustomerCatalog.CalcAsk(-10f, 0.6f, 0.3f, out ask, out min);
        askOk &= ask == 0 && min == 0; askDetail += "m-10=(" + ask + "," + min + ") ";
        CustomerCatalog.CalcAsk(4f, 0.01f, 0.01f, out ask, out min);
        askOk &= ask == 1 && min == 0; askDetail += "m4tiny=(" + ask + "," + min + ") ";
        CustomerCatalog.CalcAsk(80f, 0.6f, 0.2f, out ask, out min);
        askOk &= ask == 30 && min == 16; askDetail += "m80=(" + ask + "," + min + ") ";
        CustomerCatalog.CalcAsk(60f, 1.0f, 1.0f, out ask, out min);
        askOk &= ask == 30 && min == 30; askDetail += "m60full=(" + ask + "," + min + ") ";
        CustomerCatalog.CalcAsk(10f, 0.2f, 0.5f, out ask, out min);
        askOk &= ask == 2 && min == 2; askDetail += "minClamp=(" + ask + "," + min + ") ";
        var askRng = new Random(4242);
        int fuzzBad = 0;
        for (int i = 0; i < 1500; i++)
        {
            float margin = (float)(askRng.NextDouble() * 60.0 - 5.0);
            float af = (float)(0.05 + askRng.NextDouble() * 1.2);
            float mf = (float)(0.02 + askRng.NextDouble() * 0.9);
            CustomerCatalog.CalcAsk(margin, af, mf, out ask, out min);
            bool ok = ask >= 0 && ask <= 30 && min >= 0 && min <= ask;
            if (margin < 4f) ok &= ask == 0 && min == 0; else ok &= ask >= 1;
            if (!ok) fuzzBad++;
        }
        Check("p4_calc_ask_rules", askOk && fuzzBad == 0, askDetail + " fuzzBad=" + fuzzBad + "/1500");

        // ---------------- BuildRequest over the whole roster x 20 seeds (300 samples) on a fresh shop
        var freshShop = ShopState.NewGame();
        int samples = 0, nullReq = 0, badReq = 0, accOnlyBad = 0, withAccessory = 0, multiLine = 0, maxAsk = 0;
        bool lossMaking = false; string sampleSummary = "";
        for (int di = 0; di < custAll.Length; di++)
        {
            var def = custAll[di];
            for (int si = 0; si < 20; si++)
            {
                var rng = new Random(7000 + di * 131 + si * 17);
                var req = CustomerCatalog.BuildRequest(def, freshShop, rng);
                samples++;
                if (req == null) { nullReq++; badReq++; continue; }
                bool ok = req.def == def && req.lines != null && req.lines.Count >= 1 && req.lines.Count <= 2 &&
                          (req.paymentMode == "Cash" || req.paymentMode == "UPI") && req.counterCount == 0 && req.currentAskPct == req.askPct &&
                          req.askPct >= 0 && req.askPct <= 30 && req.minAcceptPct >= 0 && req.minAcceptPct <= req.askPct;
                int sub = 0, profBefore = 0, units = 0;
                bool hasPhone = false, allAcc = true;
                for (int li = 0; li < req.lines.Count; li++)
                {
                    var l = req.lines[li];
                    var p = ShopCatalog.Find(l.id);
                    if (p == null) { ok = false; continue; }
                    var it = freshShop.Item(l.id);
                    if (it == null || l.qty <= 0 || l.qty > it.stock) ok = false;
                    if (p.IsPhone) { hasPhone = true; allAcc = false; }
                    sub += l.qty * freshShop.PriceOf(l.id);
                    profBefore += l.qty * (freshShop.PriceOf(l.id) - p.cost);
                    units += l.qty;
                }
                if (def.prefersAccessory) { if (!allAcc && !hasPhone) accOnlyBad++; if (!allAcc) accOnlyBad++; }
                else if (!hasPhone) { ok = false; }
                if (sub != req.subtotal || units != req.units) ok = false;
                int expProfit = profBefore - (int)Math.Round(sub * req.askPct / 100.0, MidpointRounding.AwayFromZero);
                if (expProfit != req.profitAtAsk || expProfit < 0) { ok = false; lossMaking = true; }
                // independent check of the ask/min math on the request's own margin
                float marginPct = sub > 0 ? (profBefore * 100f) / sub : 0f;
                CustomerCatalog.CalcAsk(marginPct, def.askFactor, def.minFactor, out ask, out min);
                if (ask != req.askPct || min != req.minAcceptPct) ok = false;
                if (req.lines.Count > 1) multiLine++;
                bool hasAcc = false; foreach (var l in req.lines) { var p = ShopCatalog.Find(l.id); if (p != null && !p.IsPhone) hasAcc = true; }
                if (hasAcc) withAccessory++;
                if (req.askPct > maxAsk) maxAsk = req.askPct;
                if (!ok) { badReq++; if (sampleSummary.Length < 160) sampleSummary += "bad(" + def.id + ":" + req.askPct + "/" + req.minAcceptPct + "/" + req.profitAtAsk + ") "; }
            }
        }
        Check("p4_build_request_300", badReq == 0 && nullReq == 0 && accOnlyBad == 0 && !lossMaking && maxAsk <= 30,
            "samples=" + samples + " null=" + nullReq + " bad=" + badReq + " accessoryOnlyBad=" + accOnlyBad + " withAccessory=" + withAccessory +
            " multiLine=" + multiLine + " maxAsk=" + maxAsk + "% " + sampleSummary);

        // ---------------- request edge cases, Recalculate, Clone
        var emptyStock = ShopState.NewGame();
        foreach (var it in emptyStock.items) it.stock = 0;
        int emptyNulls = 0;
        for (int i = 0; i < custAll.Length; i++) if (CustomerCatalog.BuildRequest(custAll[i], emptyStock, new Random(i)) == null) emptyNulls++;
        var accOnlyState = ShopState.NewGame();
        foreach (var it in accOnlyState.items) { var p = ShopCatalog.Find(it.id); if (p != null && p.IsPhone) it.stock = 0; }
        var meeraDef = CustomerCatalog.Find("meera");
        var rohanDef = CustomerCatalog.Find("rohan");
        bool fallbackOk = true;
        for (int i = 0; i < 20; i++)
        {
            var rm = CustomerCatalog.BuildRequest(meeraDef, accOnlyState, new Random(50 + i));
            var rr = CustomerCatalog.BuildRequest(rohanDef, accOnlyState, new Random(80 + i));
            if (rm == null || rr == null) { fallbackOk = false; continue; }
            foreach (var l in rm.lines) { var p = ShopCatalog.Find(l.id); if (p == null || p.IsPhone) fallbackOk = false; }
            foreach (var l in rr.lines) { var p = ShopCatalog.Find(l.id); if (p == null || p.IsPhone) fallbackOk = false; }
        }
        var phoneOnlyState = ShopState.NewGame();
        foreach (var it in phoneOnlyState.items) { var p = ShopCatalog.Find(it.id); if (p != null && !p.IsPhone) it.stock = 0; }
        var meeraPhone = CustomerCatalog.BuildRequest(meeraDef, phoneOnlyState, new Random(9));
        bool phoneOnlyOk = meeraPhone != null && meeraPhone.lines.Count >= 1 && ShopCatalog.Find(meeraPhone.lines[0].id).IsPhone;

        // pinned request + Recalculate after a price change
        var pinState = ShopState.NewGame();
        var pinned = new CustomerRequest { def = rohanDef, paymentMode = "UPI" };
        pinned.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
        CustomerCatalog.Recalculate(pinned, pinState);
        bool pinOk = pinned.subtotal == 12999 && pinned.units == 1 && pinned.askPct == 8 && pinned.minAcceptPct == 3 &&
                     pinned.currentAskPct == 8 && pinned.counterCount == 0 && pinned.profitAtAsk == 3199 - 1040;
        pinned.counterCount = 2; pinned.currentAskPct = 1;
        pinState.SetPrice("nova_5g", 11000, out err);
        CustomerCatalog.Recalculate(pinned, pinState);
        bool recalcOk = pinned.subtotal == 11000 && pinned.askPct == 3 && pinned.minAcceptPct == 2 && pinned.currentAskPct == 3 &&
                        pinned.counterCount == 0 && pinned.profitAtAsk == 1200 - 330;
        var clone = pinned.Clone();
        clone.lines[0].qty = 5; clone.lines.Add(new CartLine { id = "acc_glass", qty = 1 }); clone.askPct = 30; clone.def = meeraDef;
        bool cloneOk = clone.lines.Count == 2 && clone.lines[0].qty == 5 && clone.askPct == 30 && clone.def == meeraDef &&
                       pinned.lines.Count == 1 && pinned.lines[0].qty == 1 && pinned.askPct == 3 && pinned.def == rohanDef;
        bool accOnlyOk = true;
        for (int i = 0; i < 40; i++)
        {
            var rm = CustomerCatalog.BuildRequest(meeraDef, freshShop, new Random(300 + i));
            var rk = CustomerCatalog.BuildRequest(CustomerCatalog.Find("kavya"), freshShop, new Random(400 + i));
            if (rm == null || rk == null) { accOnlyOk = false; continue; }
            for (int li = 0; li < rm.lines.Count; li++) { var p = ShopCatalog.Find(rm.lines[li].id); if (p == null || p.IsPhone) accOnlyOk = false; }
            for (int li = 0; li < rk.lines.Count; li++) { var p = ShopCatalog.Find(rk.lines[li].id); if (p == null || p.IsPhone) accOnlyOk = false; }
        }
        var sumReq = new CustomerRequest { def = rohanDef };
        sumReq.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
        sumReq.lines.Add(new CartLine { id = "acc_charger", qty = 2 });
        string itemsSum = sumReq.ItemsSummary();
        string shortSum = sumReq.ShortSummary(18);
        bool summaryOk = itemsSum == "Nova 5G + Volt 33W Charger x2" && shortSum.Length <= 18 && shortSum.EndsWith("\u2026") &&
                         pinned.profitAtAsk == 870 && pinOk;
        Check("p4_request_edges_recalc_clone", emptyNulls == 15 && fallbackOk && phoneOnlyOk && pinOk && recalcOk && cloneOk && summaryOk && accOnlyOk,
            "emptyNulls=" + emptyNulls + "/15 accFallback=" + fallbackOk + " phoneFallback=" + phoneOnlyOk + " accOnly=" + accOnlyOk + " pin=" + pinOk +
            " recalc=" + recalcOk + " profit=" + pinned.profitAtAsk + " clone=" + cloneOk + " items=\"" + itemsSum + "\" short=\"" + shortSum + "\"");

        // ---------------- EvaluateOffer rules
        var eDef = CustomerCatalog.Find("aarav");
        Func<int, int, int, int, CustomerRequest> mk = delegate (int askP, int minP, int curP, int counters)
        {
            var r = new CustomerRequest { def = eDef, askPct = askP, minAcceptPct = minP, currentAskPct = curP, counterCount = counters, paymentMode = "Cash" };
            r.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
            return r;
        };
        int pct; OfferResult res; bool offerOk = true; string offerDetail = "";

        var r1 = mk(12, 5, 12, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 5, out pct);
        offerOk &= res == OfferResult.Accept && pct == 5; offerDetail += "atMin=" + res + "/" + pct + " ";
        r1 = mk(12, 5, 12, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 8, out pct);
        offerOk &= res == OfferResult.Accept && pct == 8; offerDetail += "mid=" + res + "/" + pct + " ";
        r1 = mk(12, 5, 12, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 20, out pct);
        offerOk &= res == OfferResult.Accept && pct == 12; offerDetail += "aboveAsk=" + res + "/" + pct + " ";
        r1 = mk(12, 5, 12, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 80, out pct);
        offerOk &= res == OfferResult.Accept && pct == 12; offerDetail += "clamp30=" + res + "/" + pct + " ";
        r1 = mk(12, 5, 12, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 1, out pct);
        offerOk &= res == OfferResult.Counter && pct == 5 && r1.counterCount == 1 && r1.currentAskPct == 5 && r1.askPct == 12; offerDetail += "counter1=" + res + "/" + pct + "/ask" + r1.currentAskPct + " ";
        res = CustomerCatalog.EvaluateOffer(r1, 4, out pct);
        offerOk &= res == OfferResult.Walkout && pct == 0; offerDetail += "afterCounterLow=" + res + "/" + pct + " ";
        r1 = mk(12, 5, 12, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 0, out pct);
        offerOk &= res == OfferResult.Walkout && pct == 0 && r1.counterCount == 0; offerDetail += "tooLow=" + res + "/" + pct + " ";
        r1 = mk(12, 5, 12, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 2, out pct);
        offerOk &= res == OfferResult.Counter && pct == 5 && r1.currentAskPct == 5; offerDetail += "counter2=" + res + "/" + pct + " ";
        res = CustomerCatalog.EvaluateOffer(r1, 5, out pct);
        offerOk &= res == OfferResult.Accept && pct == 5; offerDetail += "acceptCountered=" + res + "/" + pct + " ";
        r1 = mk(6, 6, 6, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 3, out pct);
        offerOk &= res == OfferResult.Walkout && r1.counterCount == 0; offerDetail += "noCounterWhenEqual=" + res + " ";
        r1 = mk(6, 6, 6, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 6, out pct);
        offerOk &= res == OfferResult.Accept && pct == 6;
        r1 = mk(8, 0, 8, 0);
        res = CustomerCatalog.EvaluateOffer(r1, -5, out pct);
        offerOk &= res == OfferResult.Accept && pct == 0; offerDetail += "zeroMin=" + res + "/" + pct + " ";
        r1 = mk(8, 0, 8, 0);
        res = CustomerCatalog.EvaluateOffer(r1, 4, out pct);
        // minAcceptPct 0 means every offer (0..30%) is acceptable; 4% is below the 8% ask so the bill uses 4%
        offerOk &= res == OfferResult.Accept && pct == 4; offerDetail += "zeroMinMid=" + res + "/" + pct + " ";
        res = CustomerCatalog.EvaluateOffer(null, 5, out pct);
        offerOk &= res == OfferResult.Walkout && pct == 0;
        // realistic pinned requests: rohan/nova_5g = 8/3 (counter window = 0..2), bunty/kiran_12_pro = 13/7 (direct walkout below 3)
        var roReq = new CustomerRequest { def = rohanDef }; roReq.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
        CustomerCatalog.Recalculate(roReq, freshShop);
        res = CustomerCatalog.EvaluateOffer(roReq, roReq.minAcceptPct - 3, out pct);
        offerOk &= roReq.askPct == 8 && roReq.minAcceptPct == 3 && res == OfferResult.Counter && pct == 3;
        var buntyDef = CustomerCatalog.Find("bunty");
        var buReq = new CustomerRequest { def = buntyDef }; buReq.lines.Add(new CartLine { id = "kiran_12_pro", qty = 1 });
        CustomerCatalog.Recalculate(buReq, freshShop);
        res = CustomerCatalog.EvaluateOffer(buReq, 2, out pct);
        offerOk &= buReq.askPct == 13 && buReq.minAcceptPct == 7 && res == OfferResult.Walkout && pct == 0;
        Check("p4_offer_rules", offerOk, offerDetail + " buReq=" + buReq.askPct + "/" + buReq.minAcceptPct);

        // ---------------- bargaining flavour replies
        bool flavourOk = true;
        string flavourBad = "";
        foreach (var d in custAll)
        {
            string a0 = CustomerCatalog.AcceptReply(d, 0), a7 = CustomerCatalog.AcceptReply(d, 7);
            string c5 = CustomerCatalog.CounterReply(d, 5), w = CustomerCatalog.WalkoutReply(d), rf = CustomerCatalog.RefuseReply(d);
            if (string.IsNullOrEmpty(a0) || string.IsNullOrEmpty(a7) || !a7.Contains("7") || !c5.Contains("5") || string.IsNullOrEmpty(w) || string.IsNullOrEmpty(rf)) { flavourOk = false; flavourBad += d.id + ","; }
        }
        Check("p4_reply_flavour", flavourOk && CustomerCatalog.CounterReply(null, 4).Contains("4"), "bad=" + (flavourBad == "" ? "none" : flavourBad));

        // ---------------- CheckoutItems: bills explicit lines, leaves the player's POS cart alone
        var s = ShopState.NewGame();
        s.AddToCart("acc_cover", 2);              // 2 x 249 = 498 sitting in the player's cart
        int cash0 = s.cash, neo0 = s.StockOf("vayu_neo"), cover0 = s.StockOf("acc_cover");
        var lines = new List<CartLine> { new CartLine { id = "vayu_neo", qty = 1 } };
        var b1 = s.CheckoutItems(lines, "UPI", 7, "Test Buyer", out err);
        bool ciOk = b1 != null && err == "" && b1.invoiceCode == "INV-00001" && b1.invoiceNo == 1 && b1.day == 1 &&
                    b1.customer == "Test Buyer" && b1.paymentMode == "UPI" && b1.discountPct == 7 &&
                    b1.subtotal == 7999 && b1.discount == 560 && b1.grandTotal == 7439 && b1.gstIncluded == 1135 &&
                    b1.profit == 1839 && b1.itemCount == 1 && b1.lines.Count == 1 && b1.lines[0].name == "Vayu Neo" && b1.lines[0].unitPrice == 7999 &&
                    b1.shopName == "Phone Shop Simulator";
        bool ciState = s.cash == cash0 + 7439 && s.StockOf("vayu_neo") == neo0 - 1 && s.StockOf("acc_cover") == cover0 &&
                       s.CartQty("acc_cover") == 2 && s.CartUnits == 2 && s.cart.Count == 1 && s.bills.Count == 1 && s.bills[0] == b1 &&
                       s.lastBill == b1 && s.nextInvoiceNo == 2 && s.totalBills == 1 && s.totalRevenue == 7439 && s.totalProfit == 1839 && s.totalUnitsSold == 1;
        Check("p4_checkout_items_cart_preserved", ciOk && ciState,
            "bill=" + (b1 != null ? b1.invoiceCode + " sub=" + b1.subtotal + " disc=" + b1.discount + " grand=" + b1.grandTotal + " gst=" + b1.gstIncluded + " profit=" + b1.profit + " pay=" + b1.paymentMode : "<null>") +
            " err=\"" + err + "\" cartCover=" + s.CartQty("acc_cover") + " stock vayu " + neo0 + "->" + s.StockOf("vayu_neo") + " cash=" + s.cash);

        // rejections never touch stock, cash, bills or the cart
        int cashB = s.cash, stockB = s.StockOf("kiran_12_pro"), billsB = s.bills.Count, invB = s.nextInvoiceNo;
        var tooMany = new List<CartLine> { new CartLine { id = "kiran_12_pro", qty = 7 } };
        string eStock = "";
        var bFail = s.CheckoutItems(tooMany, "Cash", 0, "Fail Buyer", out eStock);
        var bEmpty = s.CheckoutItems(new List<CartLine>(), "Cash", 0, "Fail Buyer", out err);
        var bZero = s.CheckoutItems(new List<CartLine> { new CartLine { id = "acc_glass", qty = 0 } }, "Cash", 0, "Fail Buyer", out err);
        var bBadPay = s.CheckoutItems(lines, "Card", 0, "Fail Buyer", out err);
        var bUnknown = s.CheckoutItems(new List<CartLine> { new CartLine { id = "nokia_3310", qty = 1 } }, "Cash", 0, "Fail Buyer", out err);
        var bBadDisc = s.CheckoutItems(lines, "Cash", 31, "Fail Buyer", out err);
        bool rejOk = bFail == null && eStock.Contains("Not enough stock") && eStock.Contains("Kiran 12 Pro") &&
                     bEmpty == null && bZero == null && bBadPay == null && bUnknown == null && bBadDisc == null &&
                     s.cash == cashB && s.StockOf("kiran_12_pro") == stockB && s.StockOf("vayu_neo") == neo0 - 1 &&
                     s.bills.Count == billsB && s.nextInvoiceNo == invB && s.CartQty("acc_cover") == 2 && s.cart.Count == 1;
        Check("p4_checkout_items_rejections", rejOk, "insufficient=\"" + eStock + "\" cash=" + s.cash + " stock=" + s.StockOf("kiran_12_pro") +
            " bills=" + s.bills.Count + " cartCover=" + s.CartQty("acc_cover"));

        // customer name cleaning (blank -> Walk-in Customer, >28 chars trimmed) without touching the cart
        var bBlank = s.CheckoutItems(new List<CartLine> { new CartLine { id = "acc_glass", qty = 1 } }, "Cash", 0, "   ", out err);
        var bLong = s.CheckoutItems(new List<CartLine> { new CartLine { id = "acc_earphones", qty = 1 } }, "Cash", 0, new string('A', 30), out err);
        bool nameOk = bBlank != null && bBlank.customer == "Walk-in Customer" && bBlank.grandTotal == 149 &&
                      bLong != null && bLong.customer.Length == 28 && bLong.customer == new string('A', 28) &&
                      s.CartQty("acc_cover") == 2;
        Check("p4_customer_name_cleaning", nameOk, "blank=\"" + (bBlank != null ? bBlank.customer : "<null>") + "\" longLen=" + (bLong != null ? bLong.customer.Length : -1) + " cartCover=" + s.CartQty("acc_cover"));

        // ---------------- staff hire / fire rules
        var s2 = ShopState.NewGame();
        string e1 = "", e2 = "", e3 = "", e4 = "", e5 = "";
        bool h0 = s2.DailySalaryTotal == 0 && !s2.IsEmployed(StaffCatalog.CashierId);
        bool h1 = s2.HireEmployee(StaffCatalog.CashierId, out e1);
        bool hired1 = s2.IsEmployed(StaffCatalog.CashierId) && !s2.IsEmployed(StaffCatalog.StockHelperId) && s2.DailySalaryTotal == 350 && s2.employees.Count == 1;
        bool hDup = s2.HireEmployee(StaffCatalog.CashierId, out e2);
        bool dupRejected = !hDup && e2.Contains("already employed") && s2.employees.Count == 1;
        bool h2 = s2.HireEmployee(StaffCatalog.StockHelperId, out e3);
        bool hired2 = s2.IsEmployed(StaffCatalog.StockHelperId) && s2.DailySalaryTotal == 600 && s2.employees.Count == 2;
        bool hUnk = s2.HireEmployee("chowkidar", out e4);
        bool unkRejected = !hUnk && e4.Contains("Unknown staff member");
        bool f1 = s2.FireEmployee(StaffCatalog.StockHelperId, out e5);
        bool f2 = s2.FireEmployee(StaffCatalog.StockHelperId, out e5);
        bool f3 = s2.FireEmployee("chowkidar", out e5);
        bool fireOk = f1 && !s2.IsEmployed(StaffCatalog.StockHelperId) && s2.IsEmployed(StaffCatalog.CashierId) && s2.DailySalaryTotal == 350 && !f2 && !f3;
        Check("p4_staff_hire_fire_state", h0 && h1 && hired1 && dupRejected && h2 && hired2 && unkRejected && fireOk,
            "start=" + h0 + " hire1=" + h1 + " (" + e1 + ") hired1=" + hired1 + " dup=" + dupRejected + " (" + e2 + ") hire2=" + h2 + " total=" + s2.DailySalaryTotal +
            " unknownRejected=" + unkRejected + " fire=" + fireOk);

        // ---------------- New Day salaries (cash before/after, day, totals)
        bool rehire = s2.HireEmployee(StaffCatalog.StockHelperId, out err);
        int cashD = s2.cash;
        int exp1 = s2.NewDay();
        bool nd1 = exp1 == 800 && s2.day == 2 && s2.lastDayExpense == 800 && s2.lastSalaryPaid == 600 && s2.totalSalaryPaid == 600 && s2.cash == cashD - 1400;
        int cashD2 = s2.cash;
        int exp2 = s2.NewDay();
        bool nd2 = exp2 == 800 && s2.day == 3 && s2.lastSalaryPaid == 600 && s2.totalSalaryPaid == 1200 && s2.cash == cashD2 - 1400;
        s2.FireEmployee(StaffCatalog.CashierId, out err); s2.FireEmployee(StaffCatalog.StockHelperId, out err);
        int cashD3 = s2.cash;
        int exp3 = s2.NewDay();
        bool nd3 = exp3 == 800 && s2.day == 4 && s2.lastDayExpense == 800 && s2.lastSalaryPaid == 0 && s2.totalSalaryPaid == 1200 &&
                   s2.DailySalaryTotal == 0 && s2.cash == cashD3 - 800;
        Check("p4_new_day_salaries", rehire && nd1 && nd2 && nd3,
            "day1 cash " + cashD + "->" + (cashD - 1400) + " sal=" + s2.totalSalaryPaid + " day=" + s2.day + " nd1=" + nd1 + " nd2=" + nd2 + " nd3=" + nd3 + " cash=" + s2.cash);

        // ---------------- customer stats
        var s3 = ShopState.NewGame();
        s3.RecordCustomerServed(false, 1200);
        bool st1 = s3.customersServed == 1 && s3.staffSales == 0 && s3.staffRevenue == 0 && s3.customersWalkedOut == 0;
        s3.RecordCustomerServed(true, 900);
        s3.RecordCustomerServed(true, 1100);
        s3.RecordCustomerWalkout();
        bool st2 = s3.customersServed == 3 && s3.staffSales == 2 && s3.staffRevenue == 2000 && s3.customersWalkedOut == 1;
        Check("p4_customer_stats_state", st1 && st2, "served=" + s3.customersServed + " staffSales=" + s3.staffSales + " staffRev=" + s3.staffRevenue + " walkouts=" + s3.customersWalkedOut);

        // ---------------- JSON round trip (v2 fields)
        s3.HireEmployee(StaffCatalog.CashierId, out err);
        s3.HireEmployee(StaffCatalog.StockHelperId, out err);
        s3.NewDay();
        s3.RenameShop("Test Mobile Hub", out err);
        SaveData sv = s3.ToSave();
        string json = JsonUtility.ToJson(sv, true);
        SaveData back = JsonUtility.FromJson<SaveData>(json);
        ShopState r = back != null ? ShopState.FromSave(back) : null;
        bool rt = sv.version == 3 && SaveSystem.CurrentVersion == 3 && sv.employees != null && sv.employees.Count == 2 && back != null && r != null &&
                  r.shopName == "Test Mobile Hub" && r.day == 2 && r.day == s3.day && r.cash == s3.cash && r.totalSalaryPaid == 600 &&
                  r.employees.Count == 2 && r.IsEmployed(StaffCatalog.CashierId) && r.IsEmployed(StaffCatalog.StockHelperId) &&
                  r.DailySalaryTotal == 600 && r.customersServed == 3 && r.customersWalkedOut == 1 && r.staffSales == 2 && r.staffRevenue == 2000 &&
                  r.StockOf("vayu_neo") == s3.StockOf("vayu_neo") && r.bills.Count == s3.bills.Count && json.Contains("cashier_priya") && json.Contains("helper_ramesh");
        // legacy v1 save (no employees) still loads safely
        var legacy = new SaveData();
        legacy.version = 1; legacy.shopName = "Old Shop"; legacy.cash = 120000; legacy.day = 3; legacy.nextInvoiceNo = 5;
        legacy.items.Add(new StockItem { id = "nova_5g", stock = 4, price = 12999 });
        var rLegacy = ShopState.FromSave(legacy);
        bool legacyOk = rLegacy != null && rLegacy.shopName == "Old Shop" && rLegacy.cash == 120000 && rLegacy.day == 3 &&
                        rLegacy.employees.Count == 0 && rLegacy.DailySalaryTotal == 0 && rLegacy.customersServed == 0 && rLegacy.staffSales == 0 &&
                        rLegacy.StockOf("nova_5g") == 4 && rLegacy.StockOf("vayu_neo") == 14;
        Check("p4_json_roundtrip_v2", rt && legacyOk,
            "toSaveVersion=" + sv.version + " jsonBytes=" + json.Length + " employees=" + (r != null ? string.Join(",", r.employees.ToArray()) : "<null>") +
            " day=" + (r != null ? r.day : -1) + " salPaid=" + (r != null ? r.totalSalaryPaid : -1) + " staffSales=" + (r != null ? r.staffSales : -1) +
            " legacyOk=" + legacyOk);

        // ---------------- SaveSystem on disk accepts the Phase 4 payload
        bool saved = SaveSystem.Save(s3.ToSave());
        SaveData disk = SaveSystem.Load();
        ShopState diskState = disk != null ? ShopState.FromSave(disk) : null;
        bool diskOk = saved && disk != null && disk.version >= 1 && disk.version <= SaveSystem.CurrentVersion && diskState != null &&
                      diskState.IsEmployed(StaffCatalog.CashierId) && diskState.IsEmployed(StaffCatalog.StockHelperId) &&
                      diskState.staffSales == 2 && diskState.staffRevenue == 2000 && diskState.totalSalaryPaid == 600 && diskState.day == s3.day;
        // restore the live fresh shop on disk so the scene test starts from a clean save
        mgr.SaveNow();
        SaveData live = SaveSystem.Load();
        bool liveOk = live != null && live.employees != null && live.employees.Count == 0 && live.customersServed == 0 && live.staffSales == 0 && live.cash == 150000;
        Check("p4_savesystem_persists_phase4", diskOk && liveOk, "saved=" + saved + " disk=" + (disk != null ? "v" + disk.version + " emp=" + disk.employees.Count + " staffSales=" + disk.staffSales + " salPaid=" + disk.totalSalaryPaid : "<null>") +
            " path=" + SaveSystem.SavePath + " liveFresh=" + liveOk + " err=\"" + SaveSystem.LastError + "\"");
        yield return null;
    }

    // ================================================================== PART 2: real scene flows
    static readonly Vector3[] SpotViewers =
    {
        new Vector3(-44.3f, 0.32f, -16.3f),   // window display
        new Vector3(-40.0f, 0.32f, -15.6f),   // front glass counter
        new Vector3(-40.2f, 0.32f, -19.8f),   // side glass counter
        new Vector3(-42.2f, 0.32f, -18.2f),   // centre island 1
        new Vector3(-42.2f, 0.32f, -21.2f),   // centre island 2
        new Vector3(-40.2f, 0.32f, -20.4f),   // back shelves
        new Vector3(-48.8f, 0.32f, -19.6f),   // accessory wall
    };

    static readonly Vector3 CompSpot = new Vector3(-50.6f, 0.3f, -14.4f);
    static readonly Vector3 ServeSpot = new Vector3(-50.2f, 0.3f, -15.6f);

    void Place(Vector3 pos, float yaw)
    {
        pc.Teleport(pos, yaw);
        camRig.SnapToYaw(yaw);
    }

    void PlaceViewing(Vector3 pos, Vector3 lookAt)
    {
        Place(pos, YawTo(pos, lookAt));
    }

    CustomerAgent SpawnPinned(string defId, string productId, int qty = 1, string pay = "UPI")
    {
        var def = CustomerCatalog.Find(defId);
        if (def == null) return null;
        var req = new CustomerRequest { def = def, paymentMode = pay };
        req.lines.Add(new CartLine { id = productId, qty = qty });
        CustomerCatalog.Recalculate(req, mgr.State);
        return director.SpawnAgent(def, req);
    }

    IEnumerator WaitCustomerFront(CustomerAgent a, float timeout)
    {
        float t = 0f;
        while (a != null && !a.IsFrontWaiting && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        director.simSpeed = 1f;   // slow down to real time as soon as the shopper reaches the counter
    }

    IEnumerator WaitNoAgents(float timeout)
    {
        float t = 0f;
        while (director.agents.Count > 0 && t < timeout)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    IEnumerator RunSceneFlows()
    {
        var st = mgr.State;
        director.autoSpawn = false;
        director.simSpeed = 1f;
        director.ClearAllCustomers();
        hud.SetTouchLayout(false);
        Place(new Vector3(-41.0f, 0.32f, -4.2f), 180f);
        yield return null;
        yield return null;

        // ---------------- Phase 4 install: CustomerSystem, serve zone + preserved shop_computer zone
        GameObject sysGo = GameObject.Find("CustomerSystem");
        AreaZone compZone = null;
        bool serveRegistered = false;
        int zoneCount = 0;
        if (am.zones != null)
            foreach (var z in am.zones)
            {
                if (z == null) continue;
                zoneCount++;
                if (z.zoneId == "shop_computer") compZone = z;
                if (z == director.serveZone) serveRegistered = true;
            }
        var serve = director.serveZone;
        var serveCol = serve != null ? serve.GetComponent<SphereCollider>() : null;
        // Phase 2 (9 zones) + Phase 3 shop_computer + Phase 4 serve_customer = 11 (+ Phase 5 home_bed + home_computer = 13)
        bool zoneOk = sysGo != null && serveRegistered && compZone != null && zoneCount == 13 &&
                      serve.zoneId == "serve_customer" && serve.action == CustomerDirector.ServeAction && serve.priority == 20 && compZone.priority == 12 &&
                      serveCol != null && serveCol.isTrigger && Mathf.Abs(serveCol.radius - 1.15f) < 0.001f && serve.gameObject.layer == 2 &&
                      Vector3.Distance(serve.transform.position, CustomerPlaces.ServeCenter) < 0.01f && !serve.gameObject.activeSelf &&
                      sysGo.GetComponent<CustomerDirector>() == director && sysGo.GetComponent<BargainUI>() == bargain &&
                      sysGo.GetComponent<HudToast>() == toast && toast.Root != null && toast.Root.parent == canvas.transform;
        Check("p4_install_customer_system_and_serve_zone", zoneOk,
            "system=" + (sysGo != null) + " zones=" + zoneCount + " serveRegistered=" + serveRegistered + " shopComputer=" + (compZone != null) +
            " serveId=" + (serve != null ? serve.zoneId + "/" + serve.action + "/p" + serve.priority + "/r" + (serveCol != null ? serveCol.radius : -1f) + "/layer" + serve.gameObject.layer + "/active" + serve.gameObject.activeSelf + " @" + V(serve.transform.position) : "<null>") +
            " computerPriority=" + (compZone != null ? compZone.priority : -1));

        // ---------------- all 17 rigged NPC-pack models + URP materials are installed and loadable
        int modelsOk = 0; string badNpc = "";
        for (int i = 1; i <= 17; i++)
        {
            string id = "NPC_" + i.ToString("00");
            bool has = NpcFactory.HasModel(id);
            var root = new GameObject("Audit_" + id);
            NpcFactory.Create(id, root.transform);
            root.AddComponent<NpcRigAnimator>();
            string det = "";
            bool ok = has && InspectNpc(root, id, out det);
            if (ok) modelsOk++;
            else badNpc += "{" + det + "} ";
            Destroy(root);
        }
        bool noExtra = !NpcFactory.HasModel("NPC_18") && !NpcFactory.HasModel("NPC_00");
        Check("p4_npc_models_17_rigged_urp", modelsOk == 17 && noExtra && badNpc == "",
            "ok=" + modelsOk + "/17 noExtra=" + noExtra + " bad=" + (badNpc == "" ? "none" : badNpc));
        yield return null;

        // ================================================================ FLOW 1: Rohan - walk in, browse, queue, counter, counter-offer, accept, auto-close
        Place(new Vector3(-41.0f, 0.32f, -15.3f), 0f);
        yield return WaitSeconds(0.5f);
        int spawns0 = director.SpawnedTotal;
        director.simSpeed = 4f;
        var ro = SpawnPinned("rohan", "nova_5g");
        if (ro != null) ro.BrowseTarget = 1;
        yield return null;
        string roDet = "";
        bool roModel = ro != null && InspectNpc(ro.gameObject, "NPC_02", out roDet);
        Check("p4_spawn_scripted_customer",
            ro != null && ro.def.id == "rohan" && ro.request.askPct == 8 && ro.request.minAcceptPct == 3 && ro.Phase == CustomerPhase.Entering &&
            director.agents.Count == 1 && director.SpawnedTotal == spawns0 + 1 && director.ActiveShoppers == 1 &&
            Vector3.Distance(ro.transform.position, CustomerPlaces.StreetSpawns[0]) < 0.3f && roModel,
            "phase=" + (ro != null ? ro.Phase.ToString() : "<null>") + " ask/min=" + (ro != null ? ro.request.askPct + "/" + ro.request.minAcceptPct : "-") +
            " agents=" + director.agents.Count + " spawned=" + director.SpawnedTotal + " pos=" + (ro != null ? V(ro.transform.position) : "-") + " | " + roDet);
        if (ro == null) { yield return Finish("scripted customer failed to spawn"); yield break; }

        // walk through the shop door (camera inside the shop looking at the entrance)
        float wt = 0f;
        // walk through the door while measuring the live rig: thigh rotation must keep changing during the walk
        Transform upArm = FindDeep(ro.transform, "UpperArm_L"), handBone = FindDeep(ro.transform, "Hand_L"), thighBone = FindDeep(ro.transform, "Thigh_L");
        Quaternion prevLeg = thighBone != null ? thighBone.localRotation : Quaternion.identity;
        float legSwingSum = 0f, legSwingMax = 0f;
        while (ro != null && ro.Phase == CustomerPhase.Entering && ro.transform.position.z > -12.05f && wt < 10f)
        {
            wt += Time.unscaledDeltaTime;
            yield return null;
            if (thighBone != null)
            {
                Quaternion cur = thighBone.localRotation;
                float d = Quaternion.Angle(prevLeg, cur);
                legSwingSum += d;
                if (d > legSwingMax) legSwingMax = d;
                prevLeg = cur;
            }
        }
        // idle/walk pose lowers the arms (Hand bone well below the shoulder - a T-pose would have them level)
        float armDrop = (upArm != null && handBone != null) ? (upArm.position.y - handBone.position.y) : -99f;
        director.simSpeed = 0.2f;
        yield return null;
        yield return WaitSeconds(0.07f);
        Vector3 doorPos = ro.transform.position;
        var roRig = ro.GetComponent<NpcRigAnimator>();
        bool rigPoseOk = upArm != null && handBone != null && thighBone != null && armDrop > 0.25f && legSwingSum > 20f;
        bool doorOk = (ro.Phase == CustomerPhase.Entering || ro.Phase == CustomerPhase.ToBrowse) && ro.Phase != CustomerPhase.Browsing &&
                      doorPos.x > -42.4f && doorPos.x < -39.6f && doorPos.z > -12.62f && doorPos.z < -10.9f && Mathf.Abs(doorPos.y - 0.20f) < 0.035f &&
                      roRig != null && (roRig.WalkBlend > 0.12f || ro.Phase == CustomerPhase.Entering) && ro.TravelDistance > 8f && rigPoseOk;
        Check("p4_customer_walks_through_door_rig_animates", doorOk,
            "phase=" + ro.Phase + " pos=" + V(doorPos) + " traveled=" + ro.TravelDistance.ToString("F1") + " walkBlend=" + (roRig != null ? roRig.WalkBlend.ToString("F2") : "-") +
            " bones=" + (roRig != null ? roRig.BoneCount : -1) + " armDrop=" + armDrop.ToString("F2") + "m legSwingSum=" + legSwingSum.ToString("F1") + "deg maxFrame=" + legSwingMax.ToString("F2") + "deg");
        yield return TakeShot("p4_01_customer_entering.png");

        // browse a display (slow time, put the player camera on the active spot)
        director.simSpeed = 8f;
        wt = 0f;
        while (ro != null && !(ro.Phase == CustomerPhase.Browsing && ro.BrowseTimeLeft > 0.2f) && wt < 14f) { wt += Time.unscaledDeltaTime; yield return null; }
        int spot = ro != null ? ro.CurrentSpotIndex : -1;
        bool browseShotOk = false; string browseDet = "";
        if (ro != null && spot >= 0 && spot < CustomerPlaces.Spots.Length)
        {
            Vector3 sp = CustomerPlaces.Spots[spot].pos;
            Vector3 viewer = SpotViewers[spot];
            PlaceViewing(viewer, sp);
            director.simSpeed = 0.12f;
            yield return WaitSeconds(0.5f);
            Vector3 vp = mainCam.WorldToViewportPoint(ro.transform.position + Vector3.up * 1.0f);
            browseShotOk = ro.Phase == CustomerPhase.Browsing && ro.CurrentSpotIndex == spot && ro.BrowseCount == 1 &&
                           Vector3.Distance(ro.transform.position, sp) < 0.03f && Mathf.Abs(ro.transform.position.y - 0.20f) < 0.01f &&
                           roRig.WalkBlend < 0.25f && vp.z > 0f && vp.x > 0.05f && vp.x < 0.95f && vp.y > 0.04f && vp.y < 0.96f;
            browseDet = "spot=" + spot + " (" + CustomerPlaces.Spots[spot].label + ") pos=" + V(ro.transform.position) + " viewport=" + V(vp) +
                        " phase=" + ro.Phase + " walkBlend=" + roRig.WalkBlend.ToString("F2") + " browseLeft=" + ro.BrowseTimeLeft.ToString("F2");
            yield return TakeShot("p4_02_customer_browsing.png");
        }
        Check("p4_customer_browses_display_and_animated", browseShotOk, browseDet);

        // walk to the billing counter queue and wait
        director.simSpeed = 8f;
        yield return WaitCustomerFront(ro, 14f);
        yield return null;
        yield return WaitSeconds(0.35f);   // let the walk blend settle to idle at the counter
        float roYaw = YawOf(ro.transform);
        bool atCounter = ro != null && ro.IsFrontWaiting && ro.Phase == CustomerPhase.Waiting && ro.AtSlot && ro.queueIndex == 0 &&
                         director.FrontWaitingCustomer == ro && director.FrontCustomer == ro && director.QueuedCount == 1 &&
                         Vector3.Distance(ro.transform.position, CustomerPlaces.CounterSlots[0]) < 0.02f && Mathf.Abs(ro.transform.position.y - 0.20f) < 0.01f &&
                         YawDelta(roYaw, CustomerPlaces.CounterYaw) < 6f && ro.BrowseCount == 1 && director.BrowseRounds >= 1 && ro.patienceLeft > 20f && roRig.WalkBlend < 0.25f;
        Check("p4_customer_queues_at_counter", atCounter,
            "phase=" + ro.Phase + " atSlot=" + ro.AtSlot + " q=" + ro.queueIndex + " pos=" + V(ro.transform.position) + " yaw=" + roYaw.ToString("F1") +
            " front=" + (director.FrontWaitingCustomer == ro) + " browseCount=" + ro.BrowseCount + " rounds=" + director.BrowseRounds +
            " patience=" + ro.patienceLeft.ToString("F1") + " walkBlend=" + roRig.WalkBlend.ToString("F2"));

        // serve zone becomes active with a live prompt; both zones coexist for the player
        yield return null;
        string servePrompt = "Serve Rohan  \u2022  8% off";
        bool serveActive = serve != null && serve.gameObject.activeInHierarchy && serve.prompt == servePrompt && serve.buttonText == "SERVE";
        Place(CompSpot, 270f);
        yield return WaitSeconds(0.55f);
        bool atComputer = am.HasPrompt && am.ActivePromptZone == compZone && am.PromptText == "Open Shop Computer" && am.ButtonText == "OPEN" && am.CurrentAreaTitle == "Phone Shop";
        Place(ServeSpot, 270f);
        yield return WaitSeconds(0.55f);
        bool atServe = am.HasPrompt && am.ActivePromptZone == serve && am.PromptText == servePrompt && am.ButtonText == "SERVE" &&
                       am.CurrentAreaTitle == "Phone Shop" && hud.promptText.text == servePrompt && hud.buttonLabel.text == "SERVE" &&
                       hud.hintText.text == "E  \u2014  " + servePrompt && hud.hintText.text.Contains("E");
        Check("p4_serve_zone_prompt_coexists_with_computer", serveActive && atComputer && atServe && serve.priority == 20,
            "serveActive=" + serveActive + " prompt=\"" + (serve != null ? serve.prompt : "") + "\" atComputer=" + atComputer + " atServe=" + atServe +
            " hudPrompt=\"" + hud.promptText.text + "\" hudHint=\"" + hud.hintText.text + "\"");

        // mobile touch overlay: prompt pill + joystick + orange SERVE button, then tap SERVE
        hud.SetTouchLayout(true);
        float tt = 0f;
        while ((hud.interactGroup == null || hud.interactGroup.alpha < 0.9f) && tt < 3f) { tt += Time.unscaledDeltaTime; yield return null; }
        yield return null;
        float prefW = hud.promptText.preferredWidth;
        float rectW = ((RectTransform)hud.promptText.transform).rect.width;
        bool touchPrompt = hud.TouchControlsActive && hud.JoystickActive && hud.InteractUIActive && hud.interactGroup.alpha > 0.85f &&
                           hud.promptText.text == servePrompt && hud.buttonLabel.text == "SERVE" && hud.hintText.text == GameHUD.HintTouch && prefW <= rectW + 2f;
        Check("p4_touch_serve_prompt", touchPrompt,
            "alpha=" + hud.interactGroup.alpha.ToString("F2") + " prompt=\"" + hud.promptText.text + "\" prefWidth=" + prefW.ToString("F0") + "/" + rectW.ToString("F0") +
            " button=\"" + hud.buttonLabel.text + "\" hint=\"" + hud.hintText.text + "\"");
        yield return TakeShot("p4_03_counter_serve_prompt.png");

        int bOpen0 = bargain.OpenCount, bCancel0 = bargain.CancelledCount;
        hud.interactButton.onClick.Invoke();
        yield return null;
        yield return null;
        bool touchOpened = bargain.IsOpen && BargainUI.ModalOpen && bargain.OpenCount == bOpen0 + 1 && bargain.ActiveCustomer == ro &&
                           ro.Phase == CustomerPhase.Bargaining && bargain.OfferPct == 8 && bargain.PanelRoot.gameObject.activeSelf && !serve.gameObject.activeSelf;
        Check("p4_mobile_serve_button_opens_bargain", touchOpened,
            "open=" + bargain.IsOpen + " modal=" + BargainUI.ModalOpen + " opens=" + bargain.OpenCount + " active=" + (bargain.ActiveCustomer != null ? bargain.ActiveCustomer.def.id : "-") +
            " phase=" + ro.Phase + " offer=" + bargain.OfferPct + " serveActive=" + serve.gameObject.activeSelf);
        hud.SetTouchLayout(false);
        bargain.CloseButton.onClick.Invoke();          // X closes without a deal: customer keeps waiting
        yield return null;
        yield return null;
        bool xCancel = !bargain.IsOpen && !BargainUI.ModalOpen && bargain.CancelledCount == bCancel0 + 1 && ro.Phase == CustomerPhase.Waiting && ro.AtSlot &&
                       director.FrontWaitingCustomer == ro && serve.gameObject.activeInHierarchy && serve.prompt == servePrompt;
        Check("p4_x_close_keeps_customer_waiting", xCancel,
            "open=" + bargain.IsOpen + " cancelled=" + bargain.CancelledCount + " phase=" + ro.Phase + " serveActive=" + serve.gameObject.activeSelf + " prompt=\"" + serve.prompt + "\"");

        // desktop: E opens the bargaining panel
        int bOpen1 = bargain.OpenCount;
        yield return PressKey(Key.E);
        yield return null;
        string fitDet;
        bool fitOk = InCanvas(bargain.WindowRect, out fitDet);
        int bIdx = bargain.PanelRoot.GetSiblingIndex(), fadeIdx = hud.fadeImage.transform.GetSiblingIndex(),
            sIdx = ui.PanelRoot.GetSiblingIndex(), tIdx = toast.Root.GetSiblingIndex();
        bool sibOk = sIdx < bIdx && bIdx < fadeIdx && tIdx < sIdx && tIdx < bIdx && bargain.PanelRoot.parent == canvas.transform;
        bool openOk = bargain.IsOpen && BargainUI.ModalOpen && bargain.OpenCount == bOpen1 + 1 && bargain.ActiveCustomer == ro && ro.Phase == CustomerPhase.Bargaining &&
                      bargain.ActiveRequest == ro.request && bargain.OfferPct == 8 && !bargain.ResultActive && bargain.PanelRoot.gameObject.activeSelf &&
                      bargain.NameText.text == "Rohan Verma" && bargain.PersonalityText.text == "POLITE BUYER" &&
                      bargain.HeaderNameText.text == "Rohan Verma   \u2022   Polite Buyer" && bargain.PatienceText.text.Contains("34s") && bargain.PatienceText.text.Contains("NPC_02") &&
                      bargain.HeaderPatienceText.text == "Patience left  " + Mathf.CeilToInt(Mathf.Max(0f, ro.patienceLeft)) + "s" &&
                      bargain.GreetingText.text.Contains("Hello sir, I need a new phone") && bargain.PaymentText.text == "Pays by UPI   \u2022   1 item" &&
                      bargain.ItemsText.text.Contains("1 x Nova 5G") && bargain.ItemsText.text.Contains(Money.Format(12999)) &&
                      bargain.SubtotalText.text == Money.Format(12999) && bargain.DiscountCaptionText.text == "Discount (8%)" &&
                      bargain.DiscountValueText.text == "-" + Money.Format(1040) && bargain.GstText.text == Money.Format(1824) + "  (18% incl.)" &&
                      bargain.GrandText.text == Money.Format(11959) && bargain.ProfitText.text == "Estimated profit: " + Money.Format(2159) &&
                      bargain.StockNoteText.text.Contains("Nova 5G 12 \u2192 11") && bargain.OfferText.text == "8%" &&
                      bargain.OfferButtonLabel.text == "OFFER  8% OFF" && bargain.AcceptAskLabel.text == "ACCEPT ASK  \u2022  8% OFF" &&
                      bargain.StepHintText.text.Contains("0\u20138%") && bargain.ReplyText.text.Contains("Hello sir, I need a new phone") &&
                      bargain.ResultText.text.Contains("Make an offer") && bargain.MinusButton.interactable && bargain.PlusButton.interactable &&
                      bargain.ResetOfferButton.interactable && bargain.MatchAskButton.interactable && bargain.OfferButton.interactable &&
                      bargain.AcceptAskButton.interactable && bargain.RefuseButton.interactable && fitOk && sibOk;
        Check("p4_e_key_opens_bargain_panel", openOk && bIdx < fadeIdx && tIdx < sIdx,
            "open=" + bargain.IsOpen + " modal=" + BargainUI.ModalOpen + " opens=" + bargain.OpenCount + " phase=" + ro.Phase + " offer=" + bargain.OfferPct +
            " name=\"" + bargain.NameText.text + "\" items=\"" + bargain.ItemsText.text.Replace("\n", " / ") + "\" ask=\"" + bargain.AskText.text + "\" grand=" + bargain.GrandText.text +
            " profit=\"" + bargain.ProfitText.text + "\" stock=\"" + bargain.StockNoteText.text + "\" fit=" + fitOk + " [" + fitDet + "] siblings toast/shop/bargain/fade=" + tIdx + "/" + sIdx + "/" + bIdx + "/" + fadeIdx);

        // E is ignored while the panel is open; walking is frozen; patience + wait time are paused
        int bOpen2 = bargain.OpenCount;
        yield return PressKey(Key.E);
        yield return null;
        Vector3 fr0 = pc.Position;
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        float pat0 = ro.patienceLeft, wait0 = ro.waitTime;
        yield return WaitSeconds(0.9f);
        pc.ClearSimulatedInput();
        yield return null;
        float moved = Vector3.Distance(fr0, pc.Position);
        Check("p4_bargain_modal_blocks_e_and_walking", bargain.IsOpen && bargain.OpenCount == bOpen2 && moved < 0.03f && bargain.ActiveCustomer == ro && ro.Phase == CustomerPhase.Bargaining,
            "eOpens=" + bargain.OpenCount + "/" + bOpen2 + " moved=" + moved.ToString("F3") + " m pos=" + V(pc.Position));
        Check("p4_bargain_pauses_patience", Mathf.Abs(ro.patienceLeft - pat0) < 0.02f && Mathf.Abs(ro.waitTime - wait0) < 0.02f && ro.Phase == CustomerPhase.Bargaining,
            "patience " + pat0.ToString("F2") + "->" + ro.patienceLeft.ToString("F2") + " waitTime " + wait0.ToString("F2") + "->" + ro.waitTime.ToString("F2") + " phase=" + ro.Phase);
        yield return TakeShot("p4_04_bargain_panel.png");

        // offer stepper (- / + 1% steps, clamps, reset, match ask)
        int steps = 0;
        for (int i = 0; i < 12; i++) bargain.MinusButton.onClick.Invoke();
        if (bargain.OfferPct == 0 && bargain.OfferText.text == "0%" && bargain.OfferButtonLabel.text == "OFFER  0% OFF" &&
            bargain.DiscountValueText.text == Money.Format(0) && bargain.GrandText.text == Money.Format(12999)) steps++;
        bargain.MinusButton.onClick.Invoke();
        if (bargain.OfferPct == 0) steps++;
        bargain.PlusButton.onClick.Invoke();
        if (bargain.OfferPct == 1 && bargain.OfferText.text == "1%" && bargain.GrandText.text == Money.Format(12869)) steps++;
        for (int i = 0; i < 20; i++) bargain.PlusButton.onClick.Invoke();
        if (bargain.OfferPct == 8 && bargain.DiscountValueText.text == "-" + Money.Format(1040) && bargain.GrandText.text == Money.Format(11959)) steps++;
        bargain.ResetOfferButton.onClick.Invoke();
        if (bargain.OfferPct == 0) steps++;
        bargain.PlusButton.onClick.Invoke(); bargain.PlusButton.onClick.Invoke(); bargain.PlusButton.onClick.Invoke();
        if (bargain.OfferPct == 3 && bargain.DiscountValueText.text == "-" + Money.Format(390) && bargain.GrandText.text == Money.Format(12609) &&
            bargain.OfferButtonLabel.text == "OFFER  3% OFF") steps++;
        bargain.MatchAskButton.onClick.Invoke();
        if (bargain.OfferPct == 8) steps++;
        bargain.SetOffer(1);
        if (bargain.OfferPct == 1 && bargain.OfferButtonLabel.text == "OFFER  1% OFF" && bargain.GrandText.text == Money.Format(12869)) steps++;
        Check("p4_offer_stepper_clamps_and_preview", steps == 8 && ro.request.currentAskPct == 8 && ro.request.counterCount == 0 && !bargain.ResultActive,
            "steps=" + steps + "/8 offerNow=" + bargain.OfferPct + "% label=\"" + bargain.OfferButtonLabel.text + "\" grand=" + bargain.GrandText.text);

        // counter-offer once: offering 1% (min 3 - 2) -> customer counters at their final 3%
        int ctr0 = bargain.CounterCount, acc0 = bargain.AcceptedCount;
        bargain.OfferButton.onClick.Invoke();
        yield return null;
        bool counterOk = bargain.LastResult == OfferResult.Counter && !bargain.ResultActive && bargain.CounterCount == ctr0 + 1 &&
                         ro.request.counterCount == 1 && ro.request.currentAskPct == 3 && ro.request.askPct == 8 &&
                         bargain.OfferPct == 3 && bargain.OfferText.text == "3%" && bargain.AcceptAskLabel.text == "ACCEPT ASK  \u2022  3% OFF" &&
                         bargain.AskText.text.StartsWith("3% off") && bargain.AskText.text.Contains(Money.Format(390)) &&
                         bargain.AskHintText.text.Contains("Revised final ask") &&
                         bargain.LastReply == CustomerCatalog.CounterReply(rohanDef(), 3) && ro.LastReply == bargain.LastReply &&
                         bargain.ReplyText.text.Contains("3%") && bargain.ResultText.text.Contains("3%") &&
                         bargain.ResultText.text == ro.LastReply &&
                         bargain.GrandText.text == Money.Format(12609) && bargain.DiscountValueText.text == "-" + Money.Format(390) &&
                         ro.Phase == CustomerPhase.Bargaining && ro.AtSlot && bargain.AcceptedCount == acc0 && bargain.OfferButton.interactable;
        Check("p4_bargain_counter_once_at_final_price", counterOk,
            "result=" + bargain.LastResult + " offer=" + bargain.OfferPct + " ask=" + ro.request.currentAskPct + " counters=" + ro.request.counterCount +
            " uiCounters=" + bargain.CounterCount + " reply=\"" + bargain.LastReply + "\" result=\"" + bargain.ResultText.text + "\" grand=" + bargain.GrandText.text);
        yield return TakeShot("p4_05_bargain_counter.png");

        // offer 3% (= their final ask) -> accepted; bill, stock, cash, stats, toast, auto-close
        int cashS = st.cash, novaS = st.StockOf("nova_5g"), billsS = st.bills.Count, invNext = st.nextInvoiceNo;
        int servedP = director.ServedByPlayer, toastShows = toast.ShowCount, toastCountD = director.ToastCount, acc1 = bargain.AcceptedCount, cancelNow = bargain.CancelledCount;
        float defaultHold = bargain.ResultHoldSeconds;         // shipped default is 1.8s
        const float shotHold = 3.2f;                           // extended while the 1280x720 batch screenshots are captured
        bargain.ResultHoldSeconds = shotHold;
        float t0 = Time.unscaledTime;
        bargain.OfferButton.onClick.Invoke();
        yield return null;
        var bill = bargain.LastBill;
        var savedBill = st.bills.Count > 0 ? st.bills[0] : null;
        bool billOk = bill != null && bill == savedBill && bill == st.lastBill && bill.invoiceCode == "INV-00001" && bill.invoiceNo == invNext &&
                      bill.customer == "Rohan Verma" && bill.paymentMode == "UPI" && bill.discountPct == 3 && bill.subtotal == 12999 &&
                      bill.discount == 390 && bill.grandTotal == 12609 && bill.gstIncluded == 1923 && bill.profit == 2809 &&
                      bill.itemCount == 1 && bill.lines.Count == 1 && bill.lines[0].id == "nova_5g" && bill.lines[0].name == "Nova 5G" &&
                      bill.lines[0].qty == 1 && bill.lines[0].unitPrice == 12999 && bill.shopName == "Phone Shop Simulator" && bill.day == 1;
        bool saleState = st.cash == cashS + 12609 && st.StockOf("nova_5g") == novaS - 1 && st.cart.Count == 0 &&
                         st.bills.Count == billsS + 1 && st.nextInvoiceNo == invNext + 1 && st.totalBills == billsS + 1 &&
                         st.totalRevenue == 12609 && st.totalProfit == 2809 && st.totalUnitsSold == 1 && st.customersServed == 1 &&
                         st.customersWalkedOut == 0 && st.staffSales == 0 && st.staffRevenue == 0;
        bool resultUi = bargain.ResultActive && bargain.LastResult == OfferResult.Accept && bargain.AcceptedCount == acc1 + 1 &&
                        ro.Phase == CustomerPhase.Paying && ro.LastReply == CustomerCatalog.AcceptReply(rohanDef(), 3) &&
                        bargain.ResultText.text.StartsWith("DEAL DONE") && bargain.ResultText.text.Contains("INV-00001") &&
                        bargain.ResultText.text.Contains(Money.Format(12609)) && bargain.ResultText.text.Contains("via UPI") &&
                        bargain.ResultText.text.Contains("profit " + Money.Format(2809)) && bargain.ResultText.text.EndsWith("closing\u2026") &&
                        bargain.AskHintText.text.Contains("Agreed discount: 3% off") &&
                        !bargain.OfferButton.interactable && !bargain.AcceptAskButton.interactable && !bargain.RefuseButton.interactable && !bargain.MinusButton.interactable &&
                        bargain.ResultCloseRemaining > 0f && bargain.ResultCloseRemaining <= shotHold + 0.01f && bargain.OfferPct == 3 &&
                        Mathf.Abs(defaultHold - 1.8f) < 0.001f;
        string wantToast = "Sale closed  \u2022  INV-00001  \u2022  " + Money.Format(12609) + "  \u2022  profit " + Money.Format(2809);
        bool toastOk = director.ServedByPlayer == servedP + 1 && director.ServedByStaff == 0 && director.LastToast == wantToast &&
                       director.ToastCount == toastCountD + 1 && toast.LastMessage == wantToast && toast.LabelText.text == wantToast &&
                       toast.ShowCount == toastShows + 1 && toast.Remaining > 0f;
        Check("p4_offer_accept_bills_and_updates_shop", billOk && saleState && resultUi && toastOk,
            "bill=" + (bill != null ? bill.invoiceCode + " d" + bill.discountPct + "% sub=" + bill.subtotal + " disc=" + bill.discount + " grand=" + bill.grandTotal + " gst=" + bill.gstIncluded + " profit=" + bill.profit : "<null>") +
            " cash " + cashS + "->" + st.cash + " nova " + novaS + "->" + st.StockOf("nova_5g") + " bills=" + st.bills.Count +
            " uiOk=" + resultUi + " toast=\"" + director.LastToast + "\" servePhase=" + ro.Phase);
        yield return TakeShot("p4_06_bargain_result.png");

        float closed = 0f;
        while (bargain.IsOpen && closed < 8f) { closed += Time.unscaledDeltaTime; yield return null; }
        float elapsed = Time.unscaledTime - t0;
        bool autoClosed = !bargain.IsOpen && !BargainUI.ModalOpen && !bargain.PanelRoot.gameObject.activeSelf && !bargain.ResultActive &&
                          bargain.ActiveCustomer == null && bargain.CancelledCount == cancelNow && bargain.LastResult == OfferResult.Accept &&
                          bargain.LastBill == bill && elapsed >= shotHold - 0.15f && elapsed <= shotHold + 3f;
        bargain.ResultHoldSeconds = defaultHold;
        Check("p4_result_auto_closes_after_hold", autoClosed, "elapsed=" + elapsed.ToString("F2") + "s hold=" + shotHold + "s defaultHold=" + defaultHold + "s open=" + bargain.IsOpen +
            " modal=" + BargainUI.ModalOpen + " cancelled=" + bargain.CancelledCount + " active=" + (bargain.ActiveCustomer != null));

        // the sale toast is now visible above the world (it sits below modal panels, so it shows once the panel closes)
        float remNow = toast.Remaining;
        if (toast.Root == null || !toast.Root.gameObject.activeSelf || remNow < 0.6f)
        {
            // the 3.2s sale toast expired while the result panel was held open for its screenshot: re-show the same text for the shot
            Note("sale toast expired during result hold (rem=" + remNow.ToString("F2") + "s) - re-showing for the visible toast screenshot");
            toast.Show(wantToast, 3.2f);
            remNow = toast.Remaining;
        }
        bool toastVisible = toast.Root.gameObject.activeInHierarchy && toast.Root.gameObject.activeSelf && remNow > 0.2f;
        yield return WaitSeconds(0.25f);
        yield return TakeShot("p4_07_sale_closed_toast.png");

        // customer pays and walks out of the shop
        director.simSpeed = 8f;
        yield return WaitNoAgents(10f);
        director.simSpeed = 1f;
        yield return null;
        SaveData after1 = SaveSystem.Load();
        Check("p4_customer_leaves_after_paying", director.agents.Count == 0 && ro == null && director.SpawnedTotal == 1 && director.ServedByPlayer == 1 &&
            director.ActiveShoppers == 0 && toastVisible,
            "agents=" + director.agents.Count + " spawned=" + director.SpawnedTotal + " servedP=" + director.ServedByPlayer + " toastRemaining=" + remNow.ToString("F2") +
            " toastShownAfterClose=" + toastVisible + (after1 != null ? " saved(customers=" + after1.customersServed + ", bills=" + after1.bills.Count + ", cash=" + after1.cash + ")" : " saved=<null>"));

        yield return RunSceneFlowsPart2();
    }

    CustomerDef rohanDef() { return CustomerCatalog.Find("rohan"); }

    IEnumerator RunSceneFlowsPart2()
    {
        var st = mgr.State;
        var serve = director.serveZone;

        // ================================================================ FLOW 2: Meera - accessory-only shopper (Power Bank ask 22%, min 10%):
        // ESC / TALK LATER / X keep her waiting; ACCEPT ASK sells at 22%
        Place(ServeSpot, 270f);
        yield return null;
        director.simSpeed = 8f;
        var me = SpawnPinned("meera", "acc_powerbank");
        if (me == null) { yield return Finish("Meera failed to spawn"); yield break; }
        me.BrowseTarget = 1;
        yield return null;
        string meDet = "";
        bool meModel = InspectNpc(me.gameObject, "NPC_06", out meDet);
        bool meReqOk = me.def.id == "meera" && me.def.name == "Meera Patel" && me.request.paymentMode == "UPI" &&
                       me.request.lines.Count == 1 && me.request.lines[0].id == "acc_powerbank" && me.request.lines[0].qty == 1 &&
                       me.request.subtotal == 1099 && me.request.askPct == 22 && me.request.minAcceptPct == 10 && me.request.profitAtAsk == 237 &&
                       me.BrowseTarget == 1 && meModel && director.agents.Count == 1;
        Check("p4_meera_accessory_request_model", meReqOk,
            "ask/min=" + me.request.askPct + "/" + me.request.minAcceptPct + " sub=" + me.request.subtotal + " profitAtAsk=" + me.request.profitAtAsk +
            " items=\"" + me.request.ItemsSummary() + "\" target=" + me.BrowseTarget + " | " + meDet);

        yield return WaitCustomerFront(me, 24f);
        yield return null;
        yield return WaitSeconds(0.2f);
        string mePrompt = "Serve Meera  \u2022  22% off";
        bool meFront = me.IsFrontWaiting && me.Phase == CustomerPhase.Waiting && me.AtSlot && me.queueIndex == 0 && director.FrontWaitingCustomer == me &&
                       Vector3.Distance(me.transform.position, CustomerPlaces.CounterSlots[0]) < 0.02f && me.BrowseCount == 1 && me.CurrentSpotIndex == 6 &&
                       serve.gameObject.activeInHierarchy && serve.prompt == mePrompt && serve.buttonText == "SERVE" &&
                       am.HasPrompt && am.ActivePromptZone == serve && am.PromptText == mePrompt && am.ButtonText == "SERVE" &&
                       hud.promptText.text == mePrompt && hud.buttonLabel.text == "SERVE" && hud.hintText.text == "E  \u2014  " + mePrompt;
        Check("p4_meera_serve_prompt", meFront,
            "phase=" + me.Phase + " atSlot=" + me.AtSlot + " q=" + me.queueIndex + " pos=" + V(me.transform.position) + " browse=" + me.BrowseCount + "/spot" + me.CurrentSpotIndex +
            " serveActive=" + serve.gameObject.activeSelf + " prompt=\"" + serve.prompt + "\" amPrompt=\"" + am.PromptText + "\" hudPrompt=\"" + hud.promptText.text + "\" hudHint=\"" + hud.hintText.text + "\"");

        // E opens the bargain panel at her 22% opening ask
        int bOpenMe = bargain.OpenCount;
        yield return PressKey(Key.E);
        yield return null;
        bool meOpen = bargain.IsOpen && BargainUI.ModalOpen && bargain.OpenCount == bOpenMe + 1 && bargain.ActiveCustomer == me &&
                      me.Phase == CustomerPhase.Bargaining && bargain.OfferPct == 22 && bargain.OfferText.text == "22%" &&
                      bargain.NameText.text == "Meera Patel" && bargain.PersonalityText.text == "ACCESSORY SHOPPER" &&
                      bargain.HeaderNameText.text == "Meera Patel   \u2022   Accessory Shopper" &&
                      bargain.ItemsText.text.Contains("1 x Volt 10000mAh Power Bank") && bargain.ItemsText.text.Contains(Money.Format(1099)) &&
                      bargain.PaymentText.text == "Pays by UPI   \u2022   1 item" &&
                      bargain.SubtotalText.text == Money.Format(1099) && bargain.DiscountCaptionText.text == "Discount (22%)" &&
                      bargain.DiscountValueText.text == "-" + Money.Format(242) && bargain.GstText.text == Money.Format(131) + "  (18% incl.)" &&
                      bargain.GrandText.text == Money.Format(857) && bargain.ProfitText.text == "Estimated profit: " + Money.Format(237) &&
                      bargain.StockNoteText.text.Contains("Volt 10000mAh Power Bank 22 \u2192 21") &&
                      bargain.AskText.text == "22% off  (" + Money.Format(242) + ")" && bargain.OfferButtonLabel.text == "OFFER  22% OFF" &&
                      bargain.AcceptAskLabel.text == "ACCEPT ASK  \u2022  22% OFF" && bargain.StepHintText.text.Contains("0\u201322%") &&
                      bargain.ResultText.text.Contains("Make an offer") && !bargain.ResultActive && !serve.gameObject.activeSelf;
        Check("p4_meera_e_opens_bargain_22", meOpen,
            "open=" + bargain.IsOpen + " active=" + (bargain.ActiveCustomer != null ? bargain.ActiveCustomer.def.id : "-") + " phase=" + me.Phase + " offer=" + bargain.OfferPct +
            " items=\"" + bargain.ItemsText.text.Replace("\n", " / ") + "\" ask=\"" + bargain.AskText.text + "\" disc=\"" + bargain.DiscountValueText.text +
            "\" gst=\"" + bargain.GstText.text + "\" grand=" + bargain.GrandText.text + " profit=\"" + bargain.ProfitText.text + "\" stock=\"" + bargain.StockNoteText.text + "\"");
        if (bargain.IsOpen) yield return TakeShot("p4_08_meera_bargain.png");

        // ESC closes without a deal -> she keeps waiting at the counter, patience resumes
        int cancelMe = bargain.CancelledCount;
        yield return PressKey(Key.Escape);
        yield return null;
        yield return null;
        bool escOk = !bargain.IsOpen && !BargainUI.ModalOpen && bargain.CancelledCount == cancelMe + 1 && bargain.ActiveCustomer == null &&
                     me.Phase == CustomerPhase.Waiting && me.AtSlot && director.FrontWaitingCustomer == me &&
                     serve.gameObject.activeInHierarchy && serve.prompt == mePrompt && am.ActivePromptZone == serve && hud.promptText.text == mePrompt;

        // E -> TALK LATER closes without a deal and keeps her waiting
        yield return PressKey(Key.E);
        yield return null;
        bool reOpen1 = bargain.IsOpen && bargain.ActiveCustomer == me && me.Phase == CustomerPhase.Bargaining && bargain.OpenCount == bOpenMe + 2;
        int cancelMe2 = bargain.CancelledCount;
        bargain.TalkLaterButton.onClick.Invoke();
        yield return null;
        yield return null;
        bool talkLaterOk = reOpen1 && !bargain.IsOpen && !BargainUI.ModalOpen && bargain.CancelledCount == cancelMe2 + 1 && bargain.ActiveCustomer == null &&
                           me.Phase == CustomerPhase.Waiting && me.AtSlot && director.FrontWaitingCustomer == me &&
                           serve.gameObject.activeInHierarchy && serve.prompt == mePrompt;

        // E -> X button closes without a deal and keeps her waiting
        yield return PressKey(Key.E);
        yield return null;
        bool reOpen2 = bargain.IsOpen && bargain.ActiveCustomer == me && me.Phase == CustomerPhase.Bargaining && bargain.OpenCount == bOpenMe + 3;
        int cancelMe3 = bargain.CancelledCount;
        bargain.CloseButton.onClick.Invoke();
        yield return null;
        yield return null;
        bool xOk = reOpen2 && !bargain.IsOpen && !BargainUI.ModalOpen && bargain.CancelledCount == cancelMe3 + 1 && bargain.ActiveCustomer == null &&
                   me.Phase == CustomerPhase.Waiting && me.AtSlot && serve.gameObject.activeInHierarchy && serve.prompt == mePrompt;

        // patience only ticks while the panel is closed
        float patA = me.patienceLeft, waitA = me.waitTime;
        yield return WaitSeconds(0.5f);
        float patB = me.patienceLeft, waitB = me.waitTime;
        bool patTick = me.Phase == CustomerPhase.Waiting && patA - patB > 0.2f && patA - patB < 1.2f && waitB - waitA > 0.2f && me.patienceLeft > 20f;
        Check("p4_meera_esc_talk_later_x_keep_waiting", escOk && talkLaterOk && xOk && patTick,
            "esc=" + escOk + " talkLater=" + talkLaterOk + " x=" + xOk + " reOpen=" + reOpen1 + "/" + reOpen2 + " patTick=" + patTick +
            " patience " + patA.ToString("F2") + "->" + patB.ToString("F2") + " waitTime " + waitA.ToString("F2") + "->" + waitB.ToString("F2") +
            " cancelled=" + bargain.CancelledCount + " phase=" + me.Phase + " open=" + bargain.IsOpen);

        // E -> ACCEPT ASK at 22%: bill, stock, cash, stats, toast, auto-close
        yield return PressKey(Key.E);
        yield return null;
        bool meReOpen = bargain.IsOpen && bargain.ActiveCustomer == me && bargain.OfferPct == 22;
        int cashMe = st.cash, pbMe = st.StockOf("acc_powerbank"), billsMe = st.bills.Count, invMe = st.nextInvoiceNo;
        int servedPMe = director.ServedByPlayer, accMe = bargain.AcceptedCount;
        int toastShowsMe = toast.ShowCount, toastCntMe = director.ToastCount, cancelMe4 = bargain.CancelledCount;
        float tMe = Time.unscaledTime;
        bargain.AcceptAskButton.onClick.Invoke();
        yield return null;
        var meBill = bargain.LastBill;
        var meSaved = st.bills.Count > 0 ? st.bills[0] : null;
        bool meBillOk = meBill != null && meBill == meSaved && meBill == st.lastBill && meBill.invoiceCode == "INV-00002" && meBill.invoiceNo == invMe &&
                        meBill.customer == "Meera Patel" && meBill.paymentMode == "UPI" && meBill.discountPct == 22 && meBill.subtotal == 1099 &&
                        meBill.discount == 242 && meBill.grandTotal == 857 && meBill.gstIncluded == 131 && meBill.profit == 237 && meBill.itemCount == 1 &&
                        meBill.lines.Count == 1 && meBill.lines[0].id == "acc_powerbank" && meBill.lines[0].name == "Volt 10000mAh Power Bank" &&
                        meBill.lines[0].qty == 1 && meBill.lines[0].unitPrice == 1099 && meBill.lines[0].lineTotal == 1099 &&
                        meBill.shopName == "Phone Shop Simulator" && meBill.day == 1;
        bool meStateOk = st.cash == cashMe + 857 && st.StockOf("acc_powerbank") == pbMe - 1 && st.bills.Count == billsMe + 1 &&
                         st.nextInvoiceNo == invMe + 1 && st.totalBills == billsMe + 1 && st.totalRevenue == 13466 && st.totalProfit == 3046 &&
                         st.totalUnitsSold == 2 && st.customersServed == 2 && st.customersWalkedOut == 0 && st.staffSales == 0 && st.staffRevenue == 0 &&
                         !st.IsEmployed(StaffCatalog.CashierId) && !st.IsEmployed(StaffCatalog.StockHelperId);
        bool meResultUi = bargain.ResultActive && bargain.LastResult == OfferResult.Accept && bargain.AcceptedCount == accMe + 1 &&
                          me.Phase == CustomerPhase.Paying && me.LastReply == CustomerCatalog.AcceptReply(me.def, 22) &&
                          bargain.ResultText.text.StartsWith("DEAL DONE") && bargain.ResultText.text.Contains("INV-00002") &&
                          bargain.ResultText.text.Contains(Money.Format(857)) && bargain.ResultText.text.Contains("via UPI") &&
                          bargain.ResultText.text.Contains("profit " + Money.Format(237)) && bargain.ResultText.text.EndsWith("closing\u2026") &&
                          bargain.AskHintText.text.Contains("Agreed discount: 22% off") && bargain.AskText.text == "22% off  (" + Money.Format(242) + ")" &&
                          !bargain.OfferButton.interactable && !bargain.AcceptAskButton.interactable && !bargain.RefuseButton.interactable &&
                          bargain.ResultCloseRemaining > 0f && bargain.ResultCloseRemaining <= 1.81f;
        string meToast = "Sale closed  \u2022  INV-00002  \u2022  " + Money.Format(857) + "  \u2022  profit " + Money.Format(237);
        bool meToastOk = director.ServedByPlayer == servedPMe + 1 && director.ServedByStaff == 0 && director.LastToast == meToast &&
                         director.ToastCount == toastCntMe + 1 && toast.LastMessage == meToast && toast.LabelText.text == meToast &&
                         toast.ShowCount == toastShowsMe + 1 && toast.Remaining > 0f;
        Check("p4_meera_accept_ask_bills_857", meReOpen && meBillOk && meStateOk && meResultUi && meToastOk,
            "reOpen=" + meReOpen + " bill=" + (meBill != null ? meBill.invoiceCode + " d" + meBill.discountPct + "% sub=" + meBill.subtotal + " disc=" + meBill.discount + " grand=" + meBill.grandTotal + " gst=" + meBill.gstIncluded + " profit=" + meBill.profit + " pay=" + meBill.paymentMode : "<null>") +
            " billOk=" + meBillOk + " stateOk=" + meStateOk + " cash=" + st.cash + " pb=" + st.StockOf("acc_powerbank") + " uiOk=" + meResultUi + " toastOk=" + meToastOk + " toast=\"" + director.LastToast + "\"");

        float closedMe = 0f;
        while (bargain.IsOpen && closedMe < 5f) { closedMe += Time.unscaledDeltaTime; yield return null; }
        float elapsedMe = Time.unscaledTime - tMe;
        bool meAutoClose = !bargain.IsOpen && !BargainUI.ModalOpen && !bargain.ResultActive && bargain.ActiveCustomer == null &&
                           bargain.CancelledCount == cancelMe4 && bargain.LastResult == OfferResult.Accept && bargain.LastBill == meBill &&
                           elapsedMe >= 1.65f && elapsedMe <= 4.5f;
        Check("p4_meera_result_auto_close", meAutoClose, "elapsed=" + elapsedMe.ToString("F2") + "s open=" + bargain.IsOpen + " modal=" + BargainUI.ModalOpen +
            " cancelled=" + bargain.CancelledCount + "/" + cancelMe4 + " lastResult=" + bargain.LastResult + " lastBill=" + (bargain.LastBill != null ? bargain.LastBill.invoiceCode : "<null>") + " phase=" + me.Phase);

        director.simSpeed = 8f;
        yield return WaitNoAgents(12f);
        director.simSpeed = 1f;
        yield return null;
        yield return null;
        bool meLeft = director.agents.Count == 0 && me == null && director.SpawnedTotal == 2 && director.ServedByPlayer == 2 && director.ServedByStaff == 0 &&
                      director.WalkedOut == 0 && st.bills.Count == 2 && !bargain.IsOpen && !serve.gameObject.activeSelf;
        Check("p4_meera_pays_and_leaves", meLeft, "agents=" + director.agents.Count + " spawned=" + director.SpawnedTotal + " servedP=" + director.ServedByPlayer +
            " walkedOut=" + director.WalkedOut + " bills=" + st.bills.Count + " serveActive=" + serve.gameObject.activeSelf);

        // ================================================================ FLOW 3: Bunty - Tough Negotiator (Kiran 12 Pro, ask 13%, min 7%) - lowball 2% -> walks out
        Place(ServeSpot, 270f);
        yield return null;
        director.simSpeed = 8f;
        var bu = SpawnPinned("bunty", "kiran_12_pro", 1, "Cash");
        if (bu == null) { yield return Finish("Bunty failed to spawn"); yield break; }
        bu.BrowseTarget = 1;
        yield return null;
        string buDet = "";
        bool buModel = InspectNpc(bu.gameObject, "NPC_11", out buDet);
        bool buReqOk = bu.def.id == "bunty" && bu.def.name == "Bunty Chauhan" && bu.request.paymentMode == "Cash" && bu.request.units == 1 &&
                       bu.request.subtotal == 22499 && bu.request.askPct == 13 && bu.request.minAcceptPct == 7 && bu.request.profitAtAsk == 1774 && buModel;
        Check("p4_bunty_tough_request_model", buReqOk,
            "ask/min=" + bu.request.askPct + "/" + bu.request.minAcceptPct + " sub=" + bu.request.subtotal + " profitAtAsk=" + bu.request.profitAtAsk + " pay=" + bu.request.paymentMode + " | " + buDet);

        yield return WaitCustomerFront(bu, 24f);
        yield return null;
        yield return WaitSeconds(0.2f);
        string buPrompt = "Serve Bunty  \u2022  13% off";
        bool buFront = bu.IsFrontWaiting && director.FrontWaitingCustomer == bu && serve.gameObject.activeInHierarchy && serve.prompt == buPrompt &&
                       am.HasPrompt && am.ActivePromptZone == serve && hud.promptText.text == buPrompt;
        int bOpenBu = bargain.OpenCount;
        yield return PressKey(Key.E);
        yield return null;
        bool buOpen = buFront && bargain.IsOpen && bargain.ActiveCustomer == bu && bu.Phase == CustomerPhase.Bargaining &&
                      bargain.OfferPct == 13 && bargain.NameText.text == "Bunty Chauhan" && bargain.PersonalityText.text == "TOUGH NEGOTIATOR" &&
                      bargain.ItemsText.text.Contains("1 x Kiran 12 Pro") && bargain.PaymentText.text == "Pays by Cash   \u2022   1 item" &&
                      bargain.SubtotalText.text == Money.Format(22499) && bargain.GrandText.text == Money.Format(19574) &&
                      bargain.DiscountValueText.text == "-" + Money.Format(2925) && bargain.GstText.text == Money.Format(2986) + "  (18% incl.)" &&
                      bargain.ProfitText.text == "Estimated profit: " + Money.Format(1774) && bargain.AskText.text == "13% off  (" + Money.Format(2925) + ")" &&
                      bargain.OfferText.text == "13%" && bargain.OpenCount == bOpenBu + 1;
        bargain.SetOffer(2);
        bool buPreview = bargain.OfferPct == 2 && bargain.OfferText.text == "2%" && bargain.OfferButtonLabel.text == "OFFER  2% OFF" &&
                         bargain.DiscountValueText.text == "-" + Money.Format(450) && bargain.GrandText.text == Money.Format(22049) &&
                         bargain.ProfitText.text == "Estimated profit: " + Money.Format(4249);
        int walkBu = bargain.WalkoutCount, refBu = bargain.RefusedCount, ctrBu = bargain.CounterCount;
        int servedPBu = director.ServedByPlayer, toastShowsBu = toast.ShowCount, toastCntBu = director.ToastCount, walkStateBu = st.customersWalkedOut;
        int cashBu = st.cash, stockBu = st.StockOf("kiran_12_pro"), billsBu = st.bills.Count;
        float defaultHoldBu = bargain.ResultHoldSeconds;      // shipped default is 1.8s
        const float shotHoldBu = 3.2f;                        // extended while the 1280x720 walkout screenshot is captured
        bargain.ResultHoldSeconds = shotHoldBu;
        float tBu = Time.unscaledTime;
        bargain.OfferButton.onClick.Invoke();
        yield return null;
        bool buWalkUi = bargain.ResultActive && bargain.LastResult == OfferResult.Walkout && bargain.LastBill == null &&
                        bargain.WalkoutCount == walkBu + 1 && bargain.RefusedCount == refBu && bargain.CounterCount == ctrBu &&
                        bargain.ReplyText.text.Contains("That's a joke. I'll buy it somewhere else.") &&
                        bargain.LastReply == "That's a joke. I'll buy it somewhere else." &&
                        bargain.ResultText.text == "NO DEAL  \u2022  Bunty Chauhan is leaving the shop" &&
                        bargain.AskText.text == "13% off  (" + Money.Format(2925) + ")" &&
                        bargain.AskHintText.text == "The customer did not accept the price and has left." &&
                        bargain.HeaderPatienceText.text == "Deal closed" &&
                        !bargain.OfferButton.interactable && !bargain.AcceptAskButton.interactable && !bargain.RefuseButton.interactable &&
                        bargain.ResultCloseRemaining > 0f && bargain.ResultCloseRemaining <= shotHoldBu + 0.01f &&
                        Mathf.Abs(defaultHoldBu - 1.8f) < 0.001f;
        bool buWalkDirector = director.WalkedOut == 1 && director.TiredWalkouts == 0 && director.RefusedWalkouts == 1 &&
                              director.ServedByPlayer == servedPBu && director.ServedByStaff == 0 && bu.Phase == CustomerPhase.Leaving &&
                              !bu.AtSlot && bu.queueIndex == -1 && bu.LastReply == bargain.LastReply;
        bool buWalkState = st.customersWalkedOut == walkStateBu + 1 && st.customersServed == 2 && st.cash == cashBu && st.StockOf("kiran_12_pro") == stockBu &&
                           st.bills.Count == billsBu && st.customersWalkedOut == 1;
        string buToast = "Bunty walked out  \u2022  no sale";
        bool buWalkToast = director.LastToast == buToast && director.ToastCount == toastCntBu + 1 && toast.LastMessage == buToast &&
                           toast.LabelText.text == buToast && toast.ShowCount == toastShowsBu + 1 && toast.Remaining > 0f && toast.Root.gameObject.activeSelf;
        Check("p4_bunty_lowball_walkout", buOpen && buPreview && buWalkUi && buWalkDirector && buWalkState && buWalkToast,
            "open=" + buOpen + " preview=" + buPreview + " ui=" + buWalkUi + " result=\"" + bargain.ResultText.text + "\" reply=\"" + bargain.LastReply + "\" dir=" + buWalkDirector +
            " state=" + buWalkState + " walkedOut=" + director.WalkedOut + "/refused=" + director.RefusedWalkouts + "/tired=" + director.TiredWalkouts +
            " toast=" + buWalkToast + " toast=\"" + director.LastToast + "\" phase=" + bu.Phase + " cash=" + st.cash + " stock=" + st.StockOf("kiran_12_pro"));
        if (bargain.IsOpen) yield return TakeShot("p4_09_bunty_walkout.png");

        float closedBu = 0f;
        while (bargain.IsOpen && closedBu < 5f) { closedBu += Time.unscaledDeltaTime; yield return null; }
        float elapsedBu = Time.unscaledTime - tBu;
        bool buAutoClose = !bargain.IsOpen && !bargain.ResultActive && bargain.LastResult == OfferResult.Walkout && bargain.LastBill == null &&
                           bargain.RefusedCount == refBu && bargain.ResultCloseRemaining == 0f && elapsedBu >= shotHoldBu - 0.15f && elapsedBu <= shotHoldBu + 3f;
        bargain.ResultHoldSeconds = defaultHoldBu;
        Check("p4_bunty_result_auto_close", buAutoClose, "elapsed=" + elapsedBu.ToString("F2") + "s hold=" + shotHoldBu + "s open=" + bargain.IsOpen + " resultActive=" + bargain.ResultActive + " phase=" + bu.Phase);

        director.simSpeed = 8f;
        yield return WaitNoAgents(12f);
        director.simSpeed = 1f;
        yield return null;
        yield return null;

        // ================================================================ FLOW 4: Vikram - Tough Negotiator (Bharat S1, ask 17%, min 8%) - player REFUSES -> walks out, no sale
        Place(ServeSpot, 270f);
        yield return null;
        director.simSpeed = 8f;
        int spawnsBeforeVi = director.SpawnedTotal;
        var vi = SpawnPinned("vikram", "bharat_s1", 1, "UPI");
        if (vi == null) { yield return Finish("Vikram failed to spawn"); yield break; }
        vi.BrowseTarget = 1;
        yield return null;
        string viDet = "";
        bool viModel = InspectNpc(vi.gameObject, "NPC_04", out viDet);
        bool viReqOk = vi.def.id == "vikram" && vi.def.name == "Vikram Singh" && vi.def.personality == "Tough Negotiator" && vi.request.paymentMode == "UPI" &&
                       vi.request.lines.Count == 1 && vi.request.lines[0].id == "bharat_s1" && vi.request.lines[0].qty == 1 &&
                       vi.request.subtotal == 6499 && vi.request.askPct == 17 && vi.request.minAcceptPct == 8 && vi.request.profitAtAsk == 694 &&
                       viModel && director.agents.Count == 1 && director.SpawnedTotal == spawnsBeforeVi + 1;
        Check("p4_vikram_request_model", viReqOk,
            "ask/min=" + vi.request.askPct + "/" + vi.request.minAcceptPct + " sub=" + vi.request.subtotal + " profitAtAsk=" + vi.request.profitAtAsk +
            " items=\"" + vi.request.ItemsSummary() + "\" spawned=" + director.SpawnedTotal + "/" + (spawnsBeforeVi + 1) + " | " + viDet);

        yield return WaitCustomerFront(vi, 24f);
        yield return null;
        yield return WaitSeconds(0.2f);
        string viPrompt = "Serve Vikram  \u2022  17% off";
        bool viFront = vi.IsFrontWaiting && vi.Phase == CustomerPhase.Waiting && vi.AtSlot && vi.queueIndex == 0 && director.FrontWaitingCustomer == vi &&
                       director.agents.Count == 1 && serve.gameObject.activeInHierarchy && serve.prompt == viPrompt && serve.buttonText == "SERVE" &&
                       am.HasPrompt && am.ActivePromptZone == serve && am.PromptText == viPrompt && hud.promptText.text == viPrompt;
        yield return PressKey(Key.E);
        yield return null;
        bool viOpen = bargain.IsOpen && BargainUI.ModalOpen && bargain.ActiveCustomer == vi && vi.Phase == CustomerPhase.Bargaining && bargain.OfferPct == 17 &&
                      bargain.NameText.text == "Vikram Singh" && bargain.PersonalityText.text == "TOUGH NEGOTIATOR" &&
                      bargain.GreetingText.text.Contains("I know the wholesale rate") &&
                      bargain.ItemsText.text.Contains("1 x Bharat S1") && bargain.ItemsText.text.Contains(Money.Format(6499)) &&
                      bargain.PaymentText.text == "Pays by UPI   \u2022   1 item" &&
                      bargain.SubtotalText.text == Money.Format(6499) && bargain.DiscountCaptionText.text == "Discount (17%)" &&
                      bargain.DiscountValueText.text == "-" + Money.Format(1105) && bargain.GstText.text == Money.Format(823) + "  (18% incl.)" &&
                      bargain.GrandText.text == Money.Format(5394) && bargain.ProfitText.text == "Estimated profit: " + Money.Format(694) &&
                      bargain.StockNoteText.text.Contains("Bharat S1 16 \u2192 15") &&
                      bargain.AskText.text == "17% off  (" + Money.Format(1105) + ")" && bargain.OfferText.text == "17%" &&
                      bargain.OfferButtonLabel.text == "OFFER  17% OFF" && bargain.AcceptAskLabel.text == "ACCEPT ASK  \u2022  17% OFF" &&
                      bargain.StepHintText.text.Contains("0\u201317%") && bargain.ResultText.text.Contains("Make an offer");
        int ref0 = bargain.RefusedCount, walk0 = bargain.WalkoutCount, ctrBeforeVi = bargain.CounterCount, accBeforeVi = bargain.AcceptedCount;
        int walkD0 = director.WalkedOut, refusedD0 = director.RefusedWalkouts, tiredD0 = director.TiredWalkouts, walkedSt0 = st.customersWalkedOut;
        int servedP0 = director.ServedByPlayer, servedS0 = director.ServedByStaff;
        int toastShows0 = toast.ShowCount, toastCnt0 = director.ToastCount, cash0 = st.cash, stock0 = st.StockOf("bharat_s1"), bills0 = st.bills.Count;
        int cancelVi = bargain.CancelledCount;
        float tVi = Time.unscaledTime;
        bargain.RefuseButton.onClick.Invoke();
        yield return null;
        string viReply = CustomerCatalog.RefuseReply(vikramDef());
        string viToast = "Vikram walked out  \u2022  no sale";
        bool viRefuseUi = bargain.ResultActive && bargain.LastResult == OfferResult.Walkout && bargain.LastBill == null &&
                          bargain.RefusedCount == ref0 + 1 && bargain.WalkoutCount == walk0 + 1 && bargain.CounterCount == ctrBeforeVi && bargain.AcceptedCount == accBeforeVi &&
                          bargain.LastReply == viReply && vi.LastReply == viReply && viReply == "Hmph. Fine, I'll think about it." &&
                          bargain.ReplyText.text == "\u201C" + viReply + "\u201D" &&
                          bargain.ResultText.text == "NO DEAL  \u2022  Vikram Singh is leaving the shop" &&
                          bargain.AskHintText.text == "The customer did not accept the price and has left." &&
                          bargain.AskText.text == "17% off  (" + Money.Format(1105) + ")" &&
                          bargain.HeaderPatienceText.text == "Deal closed" &&
                          !bargain.OfferButton.interactable && !bargain.AcceptAskButton.interactable && !bargain.RefuseButton.interactable && !bargain.MinusButton.interactable &&
                          bargain.ResultCloseRemaining > 0f && bargain.ResultCloseRemaining <= 1.81f;
        bool viRefuseDir = director.WalkedOut == walkD0 + 1 && director.RefusedWalkouts == refusedD0 + 1 && director.TiredWalkouts == tiredD0 &&
                           vi.Phase == CustomerPhase.Leaving && !vi.AtSlot && vi.queueIndex == -1 && director.agents.Count == 1 &&
                           !serve.gameObject.activeSelf && director.ServedByPlayer == servedP0 && director.ServedByStaff == servedS0 &&
                           st.customersWalkedOut == walkedSt0 + 1 && st.customersServed == 2 && st.cash == cash0 && st.StockOf("bharat_s1") == stock0 &&
                           st.bills.Count == bills0 && st.totalRevenue == 13466 && st.totalProfit == 3046;
        bool viToastOk = director.LastToast == viToast && director.ToastCount == toastCnt0 + 1 && toast.LastMessage == viToast &&
                         toast.LabelText.text == viToast && toast.ShowCount == toastShows0 + 1 && toast.Remaining > 0f && toast.Root.gameObject.activeSelf;
        Check("p4_vikram_refuse_walkout_no_sale", viFront && viOpen && viRefuseUi && viRefuseDir && viToastOk,
            "front=" + viFront + " open=" + viOpen + " ui=" + viRefuseUi + " result=\"" + bargain.ResultText.text + "\" reply=\"" + bargain.LastReply + "\" dir=" + viRefuseDir +
            " phase=" + vi.Phase + " q=" + vi.queueIndex + " atSlot=" + vi.AtSlot + " toast=" + viToastOk + " \"" + director.LastToast + "\" toastCnt=" + director.ToastCount + "/" + (toastCnt0 + 1) +
            " walkedOut=" + director.WalkedOut + "/refused=" + director.RefusedWalkouts + "/tired=" + director.TiredWalkouts + " cash=" + st.cash + " bills=" + st.bills.Count);
        if (bargain.IsOpen) yield return TakeShot("p4_10_vikram_refused_walkout.png");

        float closedVi = 0f;
        while (bargain.IsOpen && closedVi < 5f) { closedVi += Time.unscaledDeltaTime; yield return null; }
        float elapsedVi = Time.unscaledTime - tVi;
        bool viAutoClose = !bargain.IsOpen && !BargainUI.ModalOpen && !bargain.ResultActive && bargain.ActiveCustomer == null &&
                           bargain.LastResult == OfferResult.Walkout && bargain.LastBill == null && bargain.RefusedCount == ref0 + 1 &&
                           bargain.CancelledCount == cancelVi && bargain.ResultCloseRemaining == 0f && elapsedVi >= 1.65f && elapsedVi <= 4.5f;
        Check("p4_vikram_result_auto_close", viAutoClose,
            "elapsed=" + elapsedVi.ToString("F2") + "s open=" + bargain.IsOpen + " modal=" + BargainUI.ModalOpen + " resultActive=" + bargain.ResultActive +
            " cancelled=" + bargain.CancelledCount + "/" + cancelVi + " lastResult=" + bargain.LastResult + " phase=" + vi.Phase);

        director.simSpeed = 8f;
        yield return WaitNoAgents(12f);
        director.simSpeed = 1f;
        yield return null;
        yield return null;

        // ================================================================ FLOW 5: Arjun - Impatient Techie (Zenith M6, 20s patience, ask 11%, min 5%) - patience runs out -> tired walkout
        Place(ServeSpot, 270f);
        yield return null;
        director.simSpeed = 8f;
        int spawnsBeforeAr = director.SpawnedTotal;
        var ar = SpawnPinned("arjun", "zenith_m6", 1, "UPI");
        if (ar == null) { yield return Finish("Arjun failed to spawn"); yield break; }
        ar.BrowseTarget = 1;
        yield return null;
        string arDet = "";
        bool arModel = InspectNpc(ar.gameObject, "NPC_09", out arDet);
        bool arReqOk = ar.def.id == "arjun" && ar.def.name == "Arjun Nair" && ar.def.personality == "Impatient Techie" && Mathf.Abs(ar.def.patience - 20f) < 0.01f &&
                       ar.request.lines.Count == 1 && ar.request.lines[0].id == "zenith_m6" && ar.request.lines[0].qty == 1 &&
                       ar.request.subtotal == 11999 && ar.request.askPct == 11 && ar.request.minAcceptPct == 5 && ar.request.profitAtAsk == 1779 &&
                       arModel && director.agents.Count == 1 && director.SpawnedTotal == spawnsBeforeAr + 1;
        Check("p4_arjun_impatient_request_model", arReqOk,
            "ask/min=" + ar.request.askPct + "/" + ar.request.minAcceptPct + " sub=" + ar.request.subtotal + " profitAtAsk=" + ar.request.profitAtAsk +
            " patience=" + ar.def.patience + " spawned=" + director.SpawnedTotal + " | " + arDet);

        yield return WaitCustomerFront(ar, 24f);
        director.simSpeed = 8f;   // fast-forward the 20s patience clock (it ticks with the simulation delta)
        yield return null;
        int tired0 = director.TiredWalkouts, walkAr0 = director.WalkedOut, refusedAr0 = director.RefusedWalkouts, walkedStAr0 = st.customersWalkedOut;
        int toastCntAr0 = director.ToastCount, toastShowsAr0 = toast.ShowCount, servedPAr0 = director.ServedByPlayer, billsAr0 = st.bills.Count;
        int cashAr0 = st.cash, stockAr0 = st.StockOf("zenith_m6");
        float patStart = ar != null ? ar.patienceLeft : 0f;
        float tw = 0f;
        while (ar != null && director.TiredWalkouts == tired0 && tw < 8f) { tw += Time.unscaledDeltaTime; yield return null; }
        float arToastRem = toast.Remaining;
        string arReply = "Bahut der ho gayi! I can't wait any longer.";
        string arToast = "Arjun walked out  \u2022  no sale";
        bool arTiredState = director.TiredWalkouts == tired0 + 1 && director.WalkedOut == walkAr0 + 1 && director.RefusedWalkouts == refusedAr0 &&
                            st.customersWalkedOut == walkedStAr0 + 1 && st.customersServed == 2 && director.ServedByPlayer == servedPAr0 && director.ServedByStaff == 0 &&
                            st.bills.Count == billsAr0 && st.cash == cashAr0 && st.StockOf("zenith_m6") == stockAr0 &&
                            ar != null && ar.Phase == CustomerPhase.Leaving && !ar.AtSlot && ar.queueIndex == -1 && ar.LastReply == arReply &&
                            !bargain.IsOpen && !serve.gameObject.activeSelf && tw >= 1.5f && tw <= 6f;
        bool arTiredToast = director.LastToast == arToast && director.ToastCount == toastCntAr0 + 1 && toast.LastMessage == arToast &&
                            toast.LabelText.text == arToast && toast.ShowCount == toastShowsAr0 + 1 && arToastRem > 0f && toast.Root.gameObject.activeSelf;
        Check("p4_arjun_tired_walkout", arTiredState && arTiredToast,
            "wait=" + tw.ToString("F2") + "s patienceAtFront=" + patStart.ToString("F1") + " dir=" + arTiredState + " phase=" + (ar != null ? ar.Phase.ToString() : "<null>") +
            " tired=" + director.TiredWalkouts + "/" + (tired0 + 1) + " walkedOut=" + director.WalkedOut + "/refused=" + director.RefusedWalkouts +
            " walkState=" + st.customersWalkedOut + "/" + (walkedStAr0 + 1) + " reply=\"" + (ar != null ? ar.LastReply : "-") + "\" toast=" + arTiredToast +
            " toastRem=" + arToastRem.ToString("F2") + " \"" + director.LastToast + "\"");
        if (ar != null && ar.Phase == CustomerPhase.Leaving) yield return TakeShot("p4_11_arjun_tired_walkout.png");

        director.simSpeed = 8f;
        yield return WaitNoAgents(12f);
        director.simSpeed = 1f;
        yield return null;
        yield return null;
        bool arLeft = director.agents.Count == 0 && ar == null && !serve.gameObject.activeSelf && director.WalkedOut == 3 && director.TiredWalkouts == 1;
        bool sessionTotals = director.SpawnedTotal == 5 && director.ServedByPlayer == 2 && director.ServedByStaff == 0 &&
                             director.WalkedOut == 3 && director.TiredWalkouts == 1 && director.RefusedWalkouts == 2 &&
                             st.bills.Count == 2 && st.totalBills == 2 && st.customersServed == 2 && st.customersWalkedOut == 3 &&
                             st.totalRevenue == 13466 && st.totalProfit == 3046 && st.cash == 150000 + 13466 && director.BrowseRounds >= 5;
        Check("p4_session_customer_totals", sessionTotals && arLeft,
            "spawned=" + director.SpawnedTotal + "/5 servedP=" + director.ServedByPlayer + "/2 servedS=" + director.ServedByStaff + "/0 walkedOut=" + director.WalkedOut +
            "/3 tired=" + director.TiredWalkouts + "/1 refused=" + director.RefusedWalkouts + "/2 browseRounds=" + director.BrowseRounds + " agents=" + director.agents.Count +
            " bills=" + st.bills.Count + "/" + st.totalBills + " served=" + st.customersServed + " walkState=" + st.customersWalkedOut + " rev=" + st.totalRevenue +
            " profit=" + st.totalProfit + " cash=" + st.cash + " arLeft=" + arLeft);

        // ================================================================ STAFF TAB: hire Priya (cashier, NPC_08) + Ramesh (stock helper, NPC_13)
        string cashierId = StaffCatalog.CashierId, helperId = StaffCatalog.StockHelperId;
        Place(CompSpot, 270f);
        yield return null;
        yield return WaitSeconds(0.35f);
        int uiOpens0 = ui.OpenCount;
        yield return PressKey(Key.E);
        yield return null;
        bool uiOpen = ui.IsOpen && ShopComputerUI.ModalOpen && ui.OpenCount == uiOpens0 + 1 && ui.PanelRoot.gameObject.activeSelf && BargainUI.ModalOpen == false;
        ui.TabStaffButton.onClick.Invoke();
        yield return null;
        bool staffInitial = uiOpen && ui.ActiveTab == ShopComputerUI.ShopTab.Staff && ui.StaffPage.activeSelf && !ui.StockPage.activeSelf &&
                            !ui.BillingPage.activeSelf && !ui.BillsPage.activeSelf &&
                            ui.StaffCountText.text == "0 / 2 hired" && ui.StaffDailySalaryText.text == "Salaries  " + Money.Format(0) + " / day" &&
                            ui.HelperInfoText.text == "Hire Ramesh Yadav to auto-restock products with 3 pcs or less (+10 pcs) every New Day." &&
                            ui.GetStaffStatusText(cashierId).text == "Not employed" && ui.GetStaffStatusText(helperId).text == "Not employed" &&
                            ui.GetStaffButtonLabel(cashierId).text == "HIRE  \u2022  " + Money.Format(350) + " / day" &&
                            ui.GetStaffButtonLabel(helperId).text == "HIRE  \u2022  " + Money.Format(250) + " / day" &&
                            ui.GetStaffInfoText(cashierId).text.Contains("Hire Priya to keep the counter open while you manage stock") &&
                            ui.GetStaffInfoText(cashierId).text.Contains("Salary: " + Money.Format(350) + " every New Day.") &&
                            ui.GetStaffInfoText(helperId).text.Contains("Hire Ramesh to keep low stock topped up automatically at the start of every day.") &&
                            ui.StaffStatsText.text == "Customers served: 2   \u2022   Walked out: 3\nSales closed by staff: 0   \u2022   Revenue: " + Money.Format(0) +
                                "\nSalaries paid so far: " + Money.Format(0) + "\nDaily expense: rent " + Money.Format(800) + " + salaries " + Money.Format(0) + " = " + Money.Format(800) +
                                "\nCash in hand: " + Money.Format(st.cash) &&
                            ui.GetStaffHireButton(cashierId).interactable && ui.GetStaffHireButton(helperId).interactable &&
                            director.CashierNpc == null && director.HelperNpc == null;
        Check("p4_staff_tab_initial_state", staffInitial,
            "uiOpen=" + uiOpen + " tab=" + ui.ActiveTab + " staffPage=" + ui.StaffPage.activeSelf + " count=\"" + ui.StaffCountText.text + "\" salary=\"" + ui.StaffDailySalaryText.text +
            "\" helperInfo=\"" + ui.HelperInfoText.text + "\" stats=\"" + ui.StaffStatsText.text.Replace("\n", " / ") + "\" hireBtn=" + ui.GetStaffHireButton(cashierId).interactable);
        if (!staffInitial && ui.IsOpen) yield return TakeShot("p4_12a_staff_tab_initial.png");

        // hire Priya Nair - cashier (NPC_08) spawns on duty behind the billing counter
        ui.GetStaffHireButton(cashierId).onClick.Invoke();
        yield return null;
        yield return null;
        var cs = director.CashierNpc;
        string csDet = "";
        bool csModel = cs != null && InspectNpc(cs, "NPC_08", out csDet);
        float csYaw = cs != null ? YawOf(cs.transform) : -1f;
        SaveData diskHire = SaveSystem.Load();
        bool hireDisk = diskHire != null && diskHire.employees != null && diskHire.employees.Contains(cashierId) && !diskHire.employees.Contains(helperId);
        bool hirePriya = st.IsEmployed(cashierId) && !st.IsEmployed(helperId) && st.DailySalaryTotal == 350 &&
                         ui.LastMessage == "Hired Priya Nair as Cashier  \u2022  " + Money.Format(350) + " / day  \u2022  salaries now " + Money.Format(350) + " / day" && !ui.LastMessageIsError &&
                         ui.StaffCountText.text == "1 / 2 hired" && ui.StaffDailySalaryText.text == "Salaries  " + Money.Format(350) + " / day" &&
                         ui.GetStaffButtonLabel(cashierId).text == "FIRE  \u2022  Priya" && ui.GetStaffStatusText(cashierId).text == "On duty  \u2022  Cashier" &&
                         ui.GetStaffInfoText(cashierId).text.Contains("On duty at the billing counter.") && ui.GetStaffInfoText(cashierId).text.Contains("Sales closed by Priya: 0") &&
                         ui.GetStaffInfoText(cashierId).text.Contains("No staff sales yet") &&
                         ui.GetStaffButtonLabel(helperId).text == "HIRE  \u2022  " + Money.Format(250) + " / day" &&
                         ui.StaffStatsText.text.Contains("Daily expense: rent " + Money.Format(800) + " + salaries " + Money.Format(350) + " = " + Money.Format(1150)) &&
                         cs != null && cs.name == "Staff_NPC_08_Cashier" && csModel && cs.activeInHierarchy &&
                         Vector3.Distance(cs.transform.position, CustomerPlaces.CashierPos) < 0.01f && Mathf.Abs(cs.transform.position.y - 0.20f) < 0.01f &&
                         YawDelta(csYaw, CustomerPlaces.CashierYaw) < 0.5f &&
                         director.CashierRig != null && director.CashierRig.RigReady && director.CashierRig.BoneCount == 19 &&
                         director.CashierOnDuty && director.HelperNpc == null && !director.HelperOnDuty && hireDisk;
        Check("p4_hire_cashier_priya_npc08", hirePriya,
            "msg=\"" + ui.LastMessage + "\" count=\"" + ui.StaffCountText.text + "\" salary=\"" + ui.StaffDailySalaryText.text + "\" label=\"" + ui.GetStaffButtonLabel(cashierId).text +
            "\" status=\"" + ui.GetStaffStatusText(cashierId).text + "\" cashier=" + (cs != null ? cs.name + "@" + V(cs.transform.position) + " yaw=" + csYaw.ToString("F1") : "<null>") +
            " disk=" + hireDisk + " | " + csDet);

        // hire Ramesh Yadav - stock helper (NPC_13) spawns near the stockroom doorway
        ui.GetStaffHireButton(helperId).onClick.Invoke();
        yield return null;
        yield return null;
        var hs = director.HelperNpc;
        string hsDet = "";
        bool hsModel = hs != null && InspectNpc(hs, "NPC_13", out hsDet);
        float hsYaw = hs != null ? YawOf(hs.transform) : -1f;
        SaveData diskHire2 = SaveSystem.Load();
        bool hireDisk2 = diskHire2 != null && diskHire2.employees != null && diskHire2.employees.Contains(cashierId) && diskHire2.employees.Contains(helperId);
        bool hireHelper = st.IsEmployed(cashierId) && st.IsEmployed(helperId) && st.DailySalaryTotal == 600 &&
                          ui.LastMessage == "Hired Ramesh Yadav as Stock Helper  \u2022  " + Money.Format(250) + " / day  \u2022  salaries now " + Money.Format(600) + " / day" && !ui.LastMessageIsError &&
                          ui.StaffCountText.text == "2 / 2 hired" && ui.StaffDailySalaryText.text == "Salaries  " + Money.Format(600) + " / day" &&
                          ui.GetStaffButtonLabel(helperId).text == "FIRE  \u2022  Ramesh" && ui.GetStaffStatusText(helperId).text == "On duty  \u2022  Stock Helper" &&
                          ui.GetStaffButtonLabel(cashierId).text == "FIRE  \u2022  Priya" &&
                          ui.GetStaffInfoText(helperId).text.Contains("Walks the shop floor near the stockroom doorway.") &&
                          ui.GetStaffInfoText(helperId).text.Contains("No items needed restocking on the last New Day.") &&
                          ui.StaffStatsText.text.Contains("Daily expense: rent " + Money.Format(800) + " + salaries " + Money.Format(600) + " = " + Money.Format(1400)) &&
                          hs != null && hs.name == "Staff_NPC_13_StockHelper" && hsModel && hs.activeInHierarchy &&
                          Vector3.Distance(hs.transform.position, CustomerPlaces.HelperPos) < 0.01f && Mathf.Abs(hs.transform.position.y - 0.20f) < 0.01f &&
                          YawDelta(hsYaw, CustomerPlaces.HelperYaw) < 0.5f &&
                          director.HelperRig != null && director.HelperRig.RigReady && director.HelperRig.BoneCount == 19 &&
                          director.HelperOnDuty && director.CashierNpc == cs && director.CashierRig != null && hireDisk2;
        Check("p4_hire_helper_ramesh_npc13", hireHelper,
            "msg=\"" + ui.LastMessage + "\" count=\"" + ui.StaffCountText.text + "\" salary=\"" + ui.StaffDailySalaryText.text + "\" label=\"" + ui.GetStaffButtonLabel(helperId).text +
            "\" status=\"" + ui.GetStaffStatusText(helperId).text + "\" helper=" + (hs != null ? hs.name + "@" + V(hs.transform.position) + " yaw=" + hsYaw.ToString("F1") : "<null>") +
            " disk=" + hireDisk2 + " | " + hsDet);
        yield return TakeShot("p4_12_staff_tab_hired.png");

        ui.CloseButton.onClick.Invoke();
        yield return null;
        bool uiClosed = !ui.IsOpen && !ShopComputerUI.ModalOpen && !ui.PanelRoot.gameObject.activeSelf;

        // ================================================================ CASHIER (Priya): auto-bills the waiting customer at their asking discount (Rohan / Nova 5G, 8% off)
        director.cashierDelay = 3.0f;
        director.payDuration = 2.2f;
        Place(new Vector3(-49.2f, 0.32f, -14.2f), 254f);
        yield return WaitSeconds(0.3f);
        director.simSpeed = 8f;
        int spawnsBeforeRo2 = director.SpawnedTotal;
        var ro2 = SpawnPinned("rohan", "nova_5g", 1, "UPI");
        if (ro2 == null) { yield return Finish("Rohan (cashier flow) failed to spawn"); yield break; }
        ro2.BrowseTarget = 1;
        yield return WaitCustomerFront(ro2, 16f);
        yield return null;
        bool ro2Front = ro2.IsFrontWaiting && director.FrontWaitingCustomer == ro2 && Vector3.Distance(ro2.transform.position, CustomerPlaces.CounterSlots[0]) < 0.02f &&
                        director.SpawnedTotal == spawnsBeforeRo2 + 1 && director.ServedByStaff == 0;
        int servedStaff0 = director.ServedByStaff, toastCntRo2 = director.ToastCount, toastShowsRo2 = toast.ShowCount;
        int cashRo2 = st.cash, novaRo2 = st.StockOf("nova_5g"), billsRo2 = st.bills.Count, invRo2 = st.nextInvoiceNo;
        float tw2 = 0f;
        while (ro2 != null && director.ServedByStaff == servedStaff0 && tw2 < 7f) { tw2 += Time.unscaledDeltaTime; yield return null; }
        string cashierBillToast = "Priya billed Rohan  \u2022  " + Money.Format(11959) + "  \u2022  INV-00003";
        string cashierReply = "Priya: " + CustomerCatalog.AcceptReply(rohanDef(), 8);
        var bill3 = st.bills.Count > 0 ? st.bills[0] : null;
        bool cashierBillOk = bill3 != null && bill3 == st.lastBill && bill3.invoiceCode == "INV-00003" && bill3.invoiceNo == invRo2 && invRo2 == 3 &&
                             bill3.day == 1 && bill3.customer == "Rohan Verma" && bill3.paymentMode == "UPI" && bill3.discountPct == 8 &&
                             bill3.subtotal == 12999 && bill3.discount == 1040 && bill3.grandTotal == 11959 && bill3.gstIncluded == 1824 && bill3.profit == 2159 &&
                             bill3.itemCount == 1 && bill3.lines.Count == 1 && bill3.lines[0].id == "nova_5g" && bill3.lines[0].name == "Nova 5G" &&
                             bill3.lines[0].qty == 1 && bill3.lines[0].unitPrice == 12999 && bill3.lines[0].lineTotal == 12999 &&
                             bill3.shopName == "Phone Shop Simulator";
        bool cashierState = st.cash == cashRo2 + 11959 && st.StockOf("nova_5g") == novaRo2 - 1 && st.bills.Count == billsRo2 + 1 && st.nextInvoiceNo == invRo2 + 1 &&
                            st.totalBills == 3 && st.totalRevenue == 25425 && st.totalProfit == 5205 && st.totalUnitsSold == 3 &&
                            st.staffSales == 1 && st.staffRevenue == 11959 && st.customersServed == 3 && director.ServedByPlayer == 2 && director.ServedByStaff == 1;
        bool cashierUi = ro2 != null && ro2.Phase == CustomerPhase.Paying && ro2.LastReply == cashierReply && cashierReply == "Priya: Thank you! 8% off is very fair." &&
                         director.CashierRig != null && director.CashierRig.IsTalking;
        bool cashierToast = director.LastToast == cashierBillToast && director.ToastCount == toastCntRo2 + 1 && toast.LastMessage == cashierBillToast &&
                            toast.LabelText.text == cashierBillToast && toast.ShowCount == toastShowsRo2 + 1 && toast.Remaining > 0f && toast.Root.gameObject.activeSelf;
        SaveData diskCash = SaveSystem.Load();
        bool cashierDisk = diskCash != null && diskCash.staffSales == 1 && diskCash.staffRevenue == 11959 && diskCash.customersServed == 3 && diskCash.bills.Count == 3;
        Check("p4_cashier_auto_bills_waiting_customer", uiClosed && ro2Front && cashierBillOk && cashierState && cashierUi && cashierToast && cashierDisk,
            "closed=" + uiClosed + " ro2Front=" + ro2Front + " wait=" + tw2.ToString("F2") + "s bill=" + (bill3 != null ? bill3.invoiceCode + " d" + bill3.discountPct + "% sub=" + bill3.subtotal +
            " disc=" + bill3.discount + " grand=" + bill3.grandTotal + " gst=" + bill3.gstIncluded + " profit=" + bill3.profit + " pay=" + bill3.paymentMode : "<null>") +
            " billOk=" + cashierBillOk + " stateOk=" + cashierState + " cash=" + st.cash + " nova=" + st.StockOf("nova_5g") + " rev=" + st.totalRevenue + " profit=" + st.totalProfit +
            " staffSales=" + st.staffSales + "/" + st.staffRevenue + " uiOk=" + cashierUi + " reply=\"" + (ro2 != null ? ro2.LastReply : "-") + "\" gesture=" + (director.CashierRig != null && director.CashierRig.IsTalking) +
            " toastOk=" + cashierToast + " \"" + director.LastToast + "\" disk=" + cashierDisk + " phase=" + (ro2 != null ? ro2.Phase.ToString() : "<null>"));
        yield return TakeShot("p4_13_cashier_auto_sale.png");

        director.simSpeed = 8f;
        yield return WaitNoAgents(14f);
        director.simSpeed = 1f;
        yield return null;
        yield return null;
        bool cashierLeft = director.agents.Count == 0 && ro2 == null && director.ServedByStaff == 1 && director.ServedByPlayer == 2 && !serve.gameObject.activeSelf;
        Check("p4_cashier_billed_customer_leaves", cashierLeft,
            "agents=" + director.agents.Count + " ro2Null=" + (ro2 == null) + " servedByStaff=" + director.ServedByStaff + " serveActive=" + serve.gameObject.activeSelf);

        // ================================================================ NEW DAY: Ramesh restocks low items (<= 3 pcs -> +10) and both salaries are paid
        st.Item("acc_glass").stock = 2;      // low -> Shield Tempered Glass 2 -> 12
        st.Item("trend_4g").stock = 1;       // low -> Trend 4G 1 -> 11
        int cashB = st.cash;                 // 150000 + 12609 + 857 + 11959 = 175425
        int toastShowsD = toast.ShowCount, toastCntD = director.ToastCount;
        Place(CompSpot, 270f);
        yield return null;
        yield return WaitSeconds(0.35f);
        yield return PressKey(Key.E);
        yield return null;
        bool uiReopen = ui.IsOpen && ShopComputerUI.ModalOpen;
        ui.TabStaffButton.onClick.Invoke();
        yield return null;
        ui.NewDayButton.onClick.Invoke();
        yield return null;
        yield return null;
        var st2 = mgr.State;
        string ndSummary = "Trend 4G +10, Shield Tempered Glass +10";
        string ndMsg = "Day 2 started  \u2022  daily expense -" + Money.Format(800) + "  \u2022  staff salaries -" + Money.Format(600) +
                       "  \u2022  Ramesh restocked 2 items for " + Money.Format(42350);
        string ndToast = "Ramesh restocked 2 items (+20 pcs) for " + Money.Format(42350);
        bool newDayState = st2.day == 2 && st2.lastDayExpense == 800 && st2.lastSalaryPaid == 600 && st2.totalSalaryPaid == 600 &&
                           cashB == 175425 && st2.cash == cashB - 43750 && st2.cash == 131675 &&
                           st2.StockOf("acc_glass") == 12 && st2.StockOf("trend_4g") == 11 &&
                           mgr.LastHelperRestockCount == 2 && mgr.LastHelperRestockUnits == 20 && mgr.LastHelperRestockSpend == 42350 && mgr.LastHelperRestockSummary == ndSummary &&
                           uiReopen && ui.LastMessage == ndMsg && !ui.LastMessageIsError &&
                           director.HelperRig != null && director.HelperRig.IsTalking;
        bool newDayToast = director.LastToast == ndToast && director.ToastCount == toastCntD + 1 && toast.LastMessage == ndToast &&
                           toast.LabelText.text == ndToast && toast.ShowCount == toastShowsD + 1 && toast.Remaining > 0f && toast.Root.gameObject.activeSelf;
        string statsDay2 = "Customers served: 3   \u2022   Walked out: 3\nSales closed by staff: 1   \u2022   Revenue: " + Money.Format(11959) +
                           "\nSalaries paid so far: " + Money.Format(600) + "\nDaily expense: rent " + Money.Format(800) + " + salaries " + Money.Format(600) + " = " + Money.Format(1400) +
                           "\nCash in hand: " + Money.Format(131675);
        string helperInfoDay2 = "Restocked 2 items (+20 pcs) for " + Money.Format(42350) + " on Day 2.\n" + ndSummary;
        string helperCardDay2 = "Walks the shop floor near the stockroom doorway.\nLast New Day: " + ndSummary + "  \u2022  spent " + Money.Format(42350);
        string cashierCard2 = "On duty at the billing counter.\nSales closed by Priya: 1  \u2022  Revenue: " + Money.Format(11959) +
                              "\nShe auto-bills the next customer who waits at the counter.";
        bool newDayUi = ui.DayText.text == "DAY 2" && ui.CashText.text == "CASH  " + Money.Format(131675) &&
                        ui.StaffCountText.text == "2 / 2 hired" && ui.StaffDailySalaryText.text == "Salaries  " + Money.Format(600) + " / day" &&
                        ui.StaffStatsText.text == statsDay2 && ui.HelperInfoText.text == helperInfoDay2 &&
                        ui.GetStaffInfoText(helperId).text == helperCardDay2 && ui.GetStaffInfoText(cashierId).text == cashierCard2 &&
                        ui.GetStaffStatusText(helperId).text == "On duty  \u2022  Stock Helper" && ui.GetStaffStatusText(cashierId).text == "On duty  \u2022  Cashier";
        SaveData diskND = SaveSystem.Load();
        bool newDayDisk = diskND != null && diskND.day == 2 && diskND.totalSalaryPaid == 600 && diskND.cash == 131675 && diskND.staffSales == 1 &&
                          diskND.customersServed == 3 && diskND.customersWalkedOut == 3 && diskND.bills.Count == 3;
        Check("p4_new_day_helper_restock_and_salaries", newDayState && newDayToast && newDayUi && newDayDisk,
            "state=" + newDayState + " day=" + st2.day + " cash=" + st2.cash + "/" + (cashB - 43750) + " glass=" + st2.StockOf("acc_glass") + " trend=" + st2.StockOf("trend_4g") +
            " restock=" + mgr.LastHelperRestockCount + "/" + mgr.LastHelperRestockUnits + "/" + mgr.LastHelperRestockSpend + " \"" + mgr.LastHelperRestockSummary + "\"" +
            " msg=\"" + ui.LastMessage + "\" helperTalking=" + (director.HelperRig != null && director.HelperRig.IsTalking) +
            " toast=" + newDayToast + " \"" + director.LastToast + "\" ui=" + newDayUi + " disk=" + newDayDisk +
            " uiStats=\"" + ui.StaffStatsText.text.Replace("\n", " / ") + "\" helperInfo=\"" + ui.HelperInfoText.text.Replace("\n", " / ") + "\" helperCard=\"" + ui.GetStaffInfoText(helperId).text.Replace("\n", " / ") +
            "\" cashierCard=\"" + ui.GetStaffInfoText(cashierId).text.Replace("\n", " / ") + "\"");
        yield return TakeShot("p4_14_staff_tab_restock.png");

        ui.CloseButton.onClick.Invoke();
        yield return null;

        // helper standing near the stockroom doorway, with the restock toast + restock details visible in the world view
        Place(new Vector3(-43.8f, 0.32f, -20.2f), 216.4f);
        yield return WaitSeconds(0.25f);
        if (toast.Root != null && (!toast.Root.gameObject.activeSelf || toast.Remaining < 1.0f))
        {
            Note("restock toast expired while the staff tab shot was taken (rem=" + toast.Remaining.ToString("F2") + "s) - re-showing the same text for the helper screenshot");
            toast.Show(ndToast, 3.2f);
        }
        yield return null;
        Vector3 helperPos = director.HelperNpc != null ? director.HelperNpc.transform.position : Vector3.zero;
        Vector3 hv = mainCam.WorldToViewportPoint(helperPos + Vector3.up * 1.0f);
        bool helperShotOk = director.HelperNpc != null && director.HelperNpc.activeInHierarchy && hv.z > 0f && hv.x > 0.05f && hv.x < 0.95f && hv.y > 0.05f && hv.y < 0.95f &&
                            toast.Root.gameObject.activeSelf && toast.Remaining > 0.2f && toast.LastMessage == ndToast && toast.LabelText.text == ndToast &&
                            director.HelperRig != null && director.HelperRig.RigReady;
        Check("p4_helper_visible_with_restock_toast", helperShotOk,
            "viewport=" + V(hv) + " helperPos=" + V(helperPos) + " camPos=" + V(mainCam.transform.position) + " toastRem=" + toast.Remaining.ToString("F2") +
            " toastActive=" + toast.Root.gameObject.activeSelf + " toast=\"" + toast.LastMessage + "\"");
        yield return TakeShot("p4_15_helper_restock_toast.png");

        // ================================================================ FIRE STAFF: both cards return to HIRE, both NPCs despawn immediately
        Place(CompSpot, 270f);
        yield return null;
        yield return WaitSeconds(0.35f);
        yield return PressKey(Key.E);
        yield return null;
        bool uiReopen2 = ui.IsOpen && ShopComputerUI.ModalOpen;
        ui.TabStaffButton.onClick.Invoke();
        yield return null;
        ui.GetStaffHireButton(helperId).onClick.Invoke();
        yield return null;
        yield return null;
        bool fireHelper = !st2.IsEmployed(helperId) && st2.IsEmployed(cashierId) && st2.DailySalaryTotal == 350 &&
                          director.HelperNpc == null && director.HelperRig == null && !director.HelperOnDuty && director.CashierNpc != null && director.CashierRig != null &&
                          ui.LastMessage == "Ramesh Yadav (Stock Helper) was let go  \u2022  salaries now " + Money.Format(350) + " / day" && !ui.LastMessageIsError &&
                          ui.StaffCountText.text == "1 / 2 hired" && ui.StaffDailySalaryText.text == "Salaries  " + Money.Format(350) + " / day" &&
                          ui.GetStaffStatusText(helperId).text == "Not employed" &&
                          ui.GetStaffButtonLabel(helperId).text == "HIRE  \u2022  " + Money.Format(250) + " / day" &&
                          ui.GetStaffInfoText(helperId).text.Contains("Hire Ramesh to keep low stock topped up automatically at the start of every day.") &&
                          ui.HelperInfoText.text == "Hire Ramesh Yadav to auto-restock products with 3 pcs or less (+10 pcs) every New Day." &&
                          ui.GetStaffButtonLabel(cashierId).text == "FIRE  \u2022  Priya" && ui.GetStaffStatusText(cashierId).text == "On duty  \u2022  Cashier";
        ui.GetStaffHireButton(cashierId).onClick.Invoke();
        yield return null;
        yield return null;
        SaveData diskFire = SaveSystem.Load();
        bool fireCashier = !st2.IsEmployed(cashierId) && !st2.IsEmployed(helperId) && st2.DailySalaryTotal == 0 && st2.employees.Count == 0 &&
                           director.CashierNpc == null && director.CashierRig == null && !director.CashierOnDuty &&
                           ui.LastMessage == "Priya Nair (Cashier) was let go  \u2022  salaries now " + Money.Format(0) + " / day" && !ui.LastMessageIsError &&
                           ui.StaffCountText.text == "0 / 2 hired" && ui.StaffDailySalaryText.text == "Salaries  " + Money.Format(0) + " / day" &&
                           ui.GetStaffStatusText(cashierId).text == "Not employed" &&
                           ui.GetStaffButtonLabel(cashierId).text == "HIRE  \u2022  " + Money.Format(350) + " / day" &&
                           ui.GetStaffInfoText(cashierId).text.Contains("Hire Priya to keep the counter open while you manage stock") &&
                           ui.StaffStatsText.text.Contains("Cash in hand: " + Money.Format(131675)) &&
                           diskFire != null && diskFire.employees != null && diskFire.employees.Count == 0;
        Check("p4_fire_staff_despawns_npcs", uiReopen2 && fireHelper && fireCashier,
            "reopen=" + uiReopen2 + " fireHelper=" + fireHelper + " fireCashier=" + fireCashier + " msg=\"" + ui.LastMessage + "\" count=\"" + ui.StaffCountText.text +
            "\" salary=\"" + ui.StaffDailySalaryText.text + "\" helperNull=" + (director.HelperNpc == null) + " cashierNull=" + (director.CashierNpc == null) +
            " employees=" + st2.employees.Count + " disk=" + (diskFire != null && diskFire.employees != null ? diskFire.employees.Count : -1));
        ui.CloseButton.onClick.Invoke();
        yield return null;

        // ================================================================ RESET SAVE: fresh shop + cash + stock, session stats ended, staff gone, panels closed
        float tw3 = 0f;
        while (toast.Root != null && toast.Root.gameObject.activeSelf && tw3 < 6f) { tw3 += Time.unscaledDeltaTime; yield return null; }
        mgr.ResetSave();
        yield return null;
        yield return null;
        var stR = mgr.State;
        bool resetState = !ReferenceEquals(stR, st2) && stR.cash == 150000 && stR.day == 1 && stR.shopName == "Phone Shop Simulator" &&
                          stR.employees.Count == 0 && stR.bills.Count == 0 && stR.totalBills == 0 && stR.totalRevenue == 0 && stR.totalProfit == 0 && stR.totalUnitsSold == 0 &&
                          stR.customersServed == 0 && stR.customersWalkedOut == 0 && stR.staffSales == 0 && stR.staffRevenue == 0 &&
                          stR.totalSalaryPaid == 0 && stR.lastSalaryPaid == 0 && stR.cart.Count == 0 &&
                          stR.StockOf("nova_5g") == 12 && stR.StockOf("acc_powerbank") == 22 && stR.StockOf("acc_glass") == 60 && stR.StockOf("trend_4g") == 18 &&
                          stR.StockOf("bharat_s1") == 16 && stR.StockOf("zenith_m6") == 11 && stR.StockOf("kiran_12_pro") == 6 &&
                          stR.Item("acc_glass").price == 149 && stR.Item("kiran_12_pro").price == 22499 &&
                          mgr.LastHelperRestockCount == 0 && mgr.LastHelperRestockUnits == 0 && mgr.LastHelperRestockSpend == 0 && mgr.LastHelperRestockSummary == "";
        bool resetSession = director.agents.Count == 0 && director.SpawnedTotal == 0 && director.ServedByPlayer == 0 && director.ServedByStaff == 0 &&
                            director.WalkedOut == 0 && director.TiredWalkouts == 0 && director.RefusedWalkouts == 0 && director.BrowseRounds == 0 &&
                            director.ToastCount == 0 && director.LastToast == "" && director.CashierNpc == null && director.HelperNpc == null &&
                            !director.CashierOnDuty && !director.HelperOnDuty && director.NextSpawnIn > 11.5f &&
                            !bargain.IsOpen && !BargainUI.ModalOpen && !bargain.ResultActive && bargain.ActiveCustomer == null &&
                            !ui.IsOpen && !ShopComputerUI.ModalOpen && !serve.gameObject.activeSelf &&
                            toast.Root != null && !toast.Root.gameObject.activeSelf &&
                            ui.StaffCountText.text == "0 / 2 hired" && ui.StaffDailySalaryText.text == "Salaries  " + Money.Format(0) + " / day" &&
                            ui.DayText.text == "DAY 1" && ui.CashText.text == "CASH  " + Money.Format(150000);
        SaveData diskReset = SaveSystem.Load();
        bool resetDisk = diskReset != null && diskReset.cash == 150000 && diskReset.day == 1 && diskReset.shopName == "Phone Shop Simulator" &&
                         diskReset.employees != null && diskReset.employees.Count == 0 && diskReset.bills != null && diskReset.bills.Count == 0 &&
                         diskReset.customersServed == 0 && diskReset.customersWalkedOut == 0 && diskReset.staffSales == 0 && diskReset.totalSalaryPaid == 0;
        Check("p4_reset_save_restores_fresh_state", resetState && resetSession && resetDisk,
            "state=" + resetState + " session=" + resetSession + " disk=" + resetDisk + " cash=" + stR.cash + " day=" + stR.day + " agents=" + director.agents.Count +
            " spawned=" + director.SpawnedTotal + " walkoutStat=" + stR.customersWalkedOut + " nextSpawn=" + director.NextSpawnIn.ToString("F2") +
            " staffUi=\"" + ui.StaffCountText.text + "\" dayUi=\"" + ui.DayText.text + "\" toastActive=" + toast.Root.gameObject.activeSelf);

        // ================================================================ AUTO-SPAWN: near the shop, max 3 live shoppers from the NPC pack (never staff NPC_08 / NPC_13)
        director.ClearAllCustomers();
        director.autoSpawn = true;
        director.initialSpawnDelay = 0.35f;
        director.minSpawnInterval = 0.5f;
        director.maxSpawnInterval = 0.7f;
        director.simSpeed = 6f;
        director.Reseed(777);
        Place(new Vector3(-45.6f, 0.32f, -16.2f), 270f);
        mgr.ResetSave();          // fresh session stats + spawnTimer = initialSpawnDelay (0.35s)
        int gateSpawn0 = director.SpawnedTotal;   // captured before the next frame: at simSpeed 6 a slow frame can spawn immediately
        yield return null;
        float gw = 0f;
        while (director.agents.Count < 3 && gw < 15f) { gw += Time.unscaledDeltaTime; yield return null; }
        var g3 = director.Agents;
        var gateIds = new HashSet<string>();
        bool gateModels = g3.Length == 3;
        string gateDet = "";
        for (int i = 0; i < g3.Length; i++)
        {
            var a = g3[i];
            if (a == null) { gateModels = false; continue; }
            gateIds.Add(a.def.id);
            string d;
            bool ok = InspectNpc(a.gameObject, a.def.modelId, out d) && a.def.modelId != "NPC_08" && a.def.modelId != "NPC_13";
            if (!ok) { gateModels = false; gateDet += "{" + a.def.id + ":" + d + "} "; }
        }
        bool gateCap = g3.Length == 3 && director.SpawnedTotal - gateSpawn0 == 3 && gateIds.Count == 3 && gateModels && director.ActiveShoppers == 3;
        Check("p4_auto_spawn_caps_at_3_pack_shoppers", gateCap,
            "agents=" + g3.Length + " spawned=" + (director.SpawnedTotal - gateSpawn0) + " active=" + director.ActiveShoppers + " distinct=" + gateIds.Count +
            " wait=" + gw.ToString("F2") + "s next=" + director.NextSpawnIn.ToString("F2") + " bad=" + (gateDet == "" ? "none" : gateDet));
        yield return WaitSeconds(1.2f);
        bool gateStill3 = director.agents.Count == 3 && director.SpawnedTotal - gateSpawn0 == 3 && director.NextSpawnIn > 0f && director.NextSpawnIn <= 5.01f;

        // walk far away (home) -> spawning pauses: nobody new spawns and the timer is held at <= 5s
        director.ClearAllCustomers();
        Place(new Vector3(57.9f, 0.32f, -29.0f), 0f);
        yield return null;
        yield return null;
        int farSpawn0 = director.SpawnedTotal;
        float farTimer0 = director.NextSpawnIn;
        yield return WaitSeconds(1.2f);
        bool gateFar = director.agents.Count == 0 && director.SpawnedTotal == farSpawn0 && farTimer0 >= 0f && farTimer0 <= 5.01f &&
                       Mathf.Abs(director.NextSpawnIn - farTimer0) < 0.01f && director.NextSpawnIn <= 5.01f;
        Check("p4_auto_spawn_pauses_when_player_far", gateStill3 && gateFar,
            "still3=" + gateStill3 + " agents=" + director.agents.Count + " spawned=" + director.SpawnedTotal + " farSpawn0=" + farSpawn0 +
            " nearNext=" + farTimer0.ToString("F2") + " farNext=" + director.NextSpawnIn.ToString("F2") + " player=" + V(pc.Position));

        // restore shipping defaults and leave a clean fresh state
        director.ClearAllCustomers();
        director.initialSpawnDelay = 12f;
        director.minSpawnInterval = 14f;
        director.maxSpawnInterval = 22f;
        director.simSpeed = 1f;
        director.cashierDelay = 1.2f;
        director.payDuration = 1.5f;
        director.autoSpawn = true;
        Place(new Vector3(-41f, 0.3f, -3.6f), 180f);
        mgr.ResetSave();
        yield return null;
        yield return null;
        Check("p4_shipping_defaults_restored", director.autoSpawn && Mathf.Abs(director.initialSpawnDelay - 12f) < 0.001f && Mathf.Abs(director.minSpawnInterval - 14f) < 0.001f &&
            Mathf.Abs(director.maxSpawnInterval - 22f) < 0.001f && Mathf.Abs(director.simSpeed - 1f) < 0.001f && Mathf.Abs(director.cashierDelay - 1.2f) < 0.001f &&
            Mathf.Abs(director.payDuration - 1.5f) < 0.001f && BargainUI.ModalOpen == false && ShopComputerUI.ModalOpen == false &&
            mgr.State.cash == 150000 && mgr.State.day == 1 && director.agents.Count == 0 && director.SpawnedTotal == 0 && director.NextSpawnIn > 11.5f,
            "autoSpawn=" + director.autoSpawn + " initialDelay=" + director.initialSpawnDelay + " interval=" + director.minSpawnInterval + "-" + director.maxSpawnInterval +
            " simSpeed=" + director.simSpeed + " cashierDelay=" + director.cashierDelay + " payDuration=" + director.payDuration +
            " nextSpawn=" + director.NextSpawnIn.ToString("F2") + " cash=" + mgr.State.cash + " day=" + mgr.State.day + " agents=" + director.agents.Count);
    }

    CustomerDef vikramDef() { return CustomerCatalog.Find("vikram"); }
    CustomerDef arjunDef() { return CustomerCatalog.Find("arjun"); }

    IEnumerator Finish(string fatal)
    {
        if (!string.IsNullOrEmpty(fatal)) Check("fatal", false, fatal);

        // screenshot sanity: at least 5 shots, each showing real rendered content (not a blank/background-only frame)
        int n = shotLog.Count;
        float minNonBg = n > 0 ? float.MaxValue : 0f;
        int minColors = n > 0 ? int.MaxValue : 0;
        for (int i = 0; i < n; i++)
        {
            if (shotNonBg[i] < minNonBg) minNonBg = shotNonBg[i];
            if (shotColors[i] < minColors) minColors = shotColors[i];
        }
        bool shotsOk = n >= 5 && minNonBg >= 0.20f && minColors >= 24;
        Check("p4_screenshots_render_world_and_ui", shotsOk, "shots=" + n + " minNonBg=" + minNonBg.ToString("P0") + " minColors=" + minColors);

        string summary = "PHASE4_TEST_SUMMARY pass=" + passCount + " fail=" + FailCount + " shots=" + shotLog.Count;
        sb.AppendLine(summary);
        sb.AppendLine("DONE");
        try
        {
            if (!string.IsNullOrEmpty(outDir))
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "phase4_playtest_results.txt"), sb.ToString());
            }
        }
        catch (Exception e) { Debug.LogWarning("PHASE4_TEST_RESULT_WRITE_FAIL " + e.Message); }
        Debug.Log(summary);
        Debug.Log("PHASE4_TEST_DONE");

        // never leave the test session's save behind - the player starts fresh
        SaveSystem.Delete();
        yield return null;
        IsFinished = true;
    }
}
