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
/// Phase 5 - automated play-mode verification driver.
/// Added at runtime by Phase5PlayTest.Run (never saved to the scene).
/// Part 1: pure logic - upgrade catalog, buy rules, owned effects, solar daily expense,
///         35% discount cap, premium-rack ask reduction, maxPct bargaining overload,
///         AC accessory attach rate (seeded), save v3 round trip + legacy v2 migration.
/// Part 2: DayNightWeather - morning/noon/night/dawn/dusk phases, rain particles + fog +
///         audio, cloudy in-between, spawn interval scales, auto-advancing clock.
/// Part 3: AudioDirector - clip loading, BGM, click/UI hooks, register/upgrade/day/doorbell
///         event hooks, music/sfx toggles + volume steps persisted to the save.
/// Part 4: home - bed + study zones installed (13 zones), sleep blocked by POS cart,
///         E-key sleep at the bed starts the next day (solar 500 expense) with fresh 08:00.
/// Part 5: UPGRADES tab via the home computer (touch button + click SFX), 6 upgrade cards,
///         buying LED, insufficient-cash rejection, 30->35% POS discount cap, audio buttons,
///         upgrade world visuals (6 on -> reset 0 -> re-buy for shots).
/// Part 6: screenshots - day clock, night LED glow, rain street, upgrades tab, bedroom sleep
///         prompt, cozy home makeover at night.
/// Writes Docs/Phase5/phase5_playtest_results.txt and p5_*.png (1280x720).
/// </summary>
public class Phase5TestDriver : MonoBehaviour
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
    HudToast toast;
    Camera mainCam;
    Canvas canvas;
    DayNightWeather env;
    AudioDirector audio;
    HomeController home;
    UpgradeVisuals visuals;

    readonly StringBuilder sb = new StringBuilder();
    int passCount;
    readonly List<string> shotLog = new List<string>();
    readonly List<float> shotNonBg = new List<float>();
    readonly List<int> shotColors = new List<int>();

    // ------------------------------------------------------------------ helpers
    void Note(string msg)
    {
        Debug.Log("PHASE5_TEST INFO " + msg);
        sb.AppendLine("INFO " + msg);
    }

    void Check(string name, bool ok, string detail)
    {
        if (ok) passCount++; else FailCount++;
        string line = (ok ? "PASS " : "FAIL ") + name + " | " + detail;
        Debug.Log("PHASE5_TEST " + line);
        sb.AppendLine(line);
    }

    static string V(Vector3 v) { return string.Format("({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z); }

    static float YawTo(Vector3 from, Vector3 to)
    {
        float y = Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
        if (y < 0f) y += 360f;
        return y;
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

    AreaZone FindZone(string zoneId)
    {
        if (am == null || am.zones == null) return null;
        for (int i = 0; i < am.zones.Length; i++)
        {
            var z = am.zones[i];
            if (z != null && z.zoneId == zoneId) return z;
        }
        return null;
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
        catch (Exception e) { Debug.LogWarning("PHASE5_TEST SHOT_REQ_WARN " + e.Message); }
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
        Debug.Log("PHASE5_TEST SHOT " + line);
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
            foreach (var f in Directory.GetFiles(outDir, "p5_*.png")) { try { File.Delete(f); } catch { } }
        }

        yield return null; yield return null; yield return null;

        pc = FindFirstObjectByType<PlayerController>();
        camRig = FindFirstObjectByType<ThirdPersonCamera>();
        am = FindFirstObjectByType<AreaManager>();
        hud = FindFirstObjectByType<GameHUD>();
        mgr = ShopManager.Instance != null ? ShopManager.Instance : FindFirstObjectByType<ShopManager>();
        ui = FindFirstObjectByType<ShopComputerUI>();
        director = CustomerDirector.Instance != null ? CustomerDirector.Instance : FindFirstObjectByType<CustomerDirector>();
        toast = FindFirstObjectByType<HudToast>();
        env = DayNightWeather.Instance != null ? DayNightWeather.Instance : FindFirstObjectByType<DayNightWeather>();
        audio = AudioDirector.Instance != null ? AudioDirector.Instance : FindFirstObjectByType<AudioDirector>();
        home = FindFirstObjectByType<HomeController>();
        visuals = FindFirstObjectByType<UpgradeVisuals>();
        mainCam = Camera.main;
        if (mainCam == null && camRig != null) mainCam = camRig.GetComponent<Camera>();
        if (mainCam == null) mainCam = FindFirstObjectByType<Camera>();
        if (hud != null) canvas = hud.GetComponent<Canvas>();

        int bindingRoots = 0;
        if (visuals != null && visuals.bindings != null)
            foreach (var b in visuals.bindings) if (b != null && b.root != null) bindingRoots++;
        bool refsOk = pc != null && camRig != null && am != null && hud != null && mgr != null && ui != null && mainCam != null &&
                      canvas != null && director != null && toast != null && env != null && audio != null && home != null && visuals != null &&
                      env.manager == mgr && env.hud == hud && env.sun != null && env.audioDirector == audio &&
                      env.interiorLights != null && env.interiorLights.Length >= 18 && env.rainMaterial != null &&
                      audio.manager == mgr && home.env == env && home.area == am && home.toast == toast && home.sleepAction == "home_sleep" &&
                      visuals.manager == mgr && visuals.BindingCount == 6 && bindingRoots == 6 && hud.clockText != null &&
                      GameObject.Find("EnvironmentSystem") != null && GameObject.Find("AudioSystem") != null &&
                      GameObject.Find("HomeSystem") != null && GameObject.Find("UpgradeVisuals") != null && GameObject.Find("Phase5Lights") != null;
        Check("p5_scene_refs", refsOk,
            "pc=" + (pc != null) + " camRig=" + (camRig != null) + " area=" + (am != null) + " hud=" + (hud != null) +
            " shop=" + (mgr != null) + " ui=" + (ui != null) + " director=" + (director != null) + " toast=" + (toast != null) +
            " env=" + (env != null) + " audio=" + (audio != null) + " home=" + (home != null) + " visuals=" + (visuals != null) +
            " cam=" + (mainCam != null) + " canvas=" + (canvas != null) + " lights=" + (env != null && env.interiorLights != null ? env.interiorLights.Length : -1) +
            " clockText=" + (hud != null && hud.clockText != null) + " bindingRoots=" + bindingRoots + "/" + (visuals != null ? visuals.BindingCount : -1));
        if (pc == null || camRig == null || am == null || hud == null || mgr == null || ui == null || mainCam == null || canvas == null ||
            env == null || audio == null || home == null || visuals == null)
        {
            yield return Finish("missing scene references");
            yield break;
        }
        if (!ui.IsBuilt) { yield return null; yield return null; }
        if (!ui.IsBuilt)
        {
            yield return Finish("ShopComputerUI did not build");
            yield break;
        }

        // deterministic fresh start
        SaveSystem.Delete();
        mgr.ResetSave();
        yield return null; yield return null;

        // freeze time / weather / spawns for the logic checks
        env.autoAdvance = false;
        env.autoWeather = false;
        director.autoSpawn = false;
        director.simSpeed = 1f;
        hud.SetTouchLayout(false);
        yield return null;

        yield return RunPureLogic();
        yield return RunEnvironment();
        yield return RunAudio();
        yield return RunHomeFlows();
        yield return RunUpgradeUiAndVisuals();
        yield return RunShots();

        yield return Finish(null);
    }

    // ================================================================== PART 1: pure logic
    IEnumerator RunPureLogic()
    {
        string err = "";

        // ---------------- upgrade catalog
        var all = UpgradeCatalog.All;
        string[] expectIds = { "led_signboard", "ac_comfort", "premium_racks", "billing_pro", "solar_roof", "home_makeover" };
        int[] expectCosts = { 12000, 18000, 22000, 15000, 30000, 10000 };
        bool catOk = all != null && all.Length == 6 && UpgradeCatalog.Count == 6;
        string catBad = "";
        if (catOk)
        {
            for (int i = 0; i < all.Length; i++)
            {
                var d = all[i];
                if (d == null || d.id != expectIds[i] || d.cost != expectCosts[i] ||
                    string.IsNullOrEmpty(d.name) || string.IsNullOrEmpty(d.tagline) || string.IsNullOrEmpty(d.description) ||
                    string.IsNullOrEmpty(d.perk) || string.IsNullOrEmpty(d.initials))
                { catOk = false; catBad += "[" + (d != null ? d.id + "/" + d.cost : "null") + "]"; }
            }
        }
        var ledDef = UpgradeCatalog.Find("led_signboard");
        bool findOk = ledDef != null && ledDef.name == "LED Glow Signboard" && UpgradeCatalog.Find("nope") == null &&
                      UpgradeCatalog.Find("") == null && UpgradeCatalog.Find(null) == null;
        Check("p5_upgrade_catalog", catOk && findOk,
            "count=" + (all != null ? all.Length : -1) + " led=" + (ledDef != null ? ledDef.name + "/$" + ledDef.cost : "<null>") + " bad=" + (catBad == "" ? "none" : catBad));

        // ---------------- neutral values on a fresh state (fresh save == Phase 4 behaviour)
        var fresh = ShopState.NewGame();
        bool neutralOk = UpgradeCatalog.SpawnIntervalMult(fresh) == 1f && UpgradeCatalog.PatienceMult(fresh) == 1f &&
                         UpgradeCatalog.AccessoryAttachMult(fresh) == 1f && UpgradeCatalog.BargainAskReduction(fresh) == 0 &&
                         UpgradeCatalog.MaxDiscountPct(fresh) == 30 && UpgradeCatalog.DailyExpenseFor(fresh) == 800 &&
                         fresh.MaxDiscountPct == 30 && fresh.EffectiveDailyExpense == 800 && !fresh.HasUpgrade("led_signboard") &&
                         fresh.upgrades.Count == 0 && Mathf.Abs(fresh.musicVolume - 0.7f) < 0.001f && Mathf.Abs(fresh.sfxVolume - 0.85f) < 0.001f &&
                         fresh.musicOn && fresh.sfxOn && Mathf.Abs(fresh.timeOfDay - 8f) < 0.001f && fresh.weather == "Sunny";
        Check("p5_upgrade_neutral_fresh_state", neutralOk,
            "spawn=" + UpgradeCatalog.SpawnIntervalMult(fresh) + " patience=" + UpgradeCatalog.PatienceMult(fresh) +
            " attach=" + UpgradeCatalog.AccessoryAttachMult(fresh) + " askBonus=" + UpgradeCatalog.BargainAskReduction(fresh) +
            " maxDisc=" + UpgradeCatalog.MaxDiscountPct(fresh) + " expense=" + UpgradeCatalog.DailyExpenseFor(fresh));

        // ---------------- buy rules
        var s = ShopState.NewGame();
        bool b1 = s.BuyUpgrade("led_signboard", out err);
        bool bought = b1 && err == "" && s.cash == 150000 - 12000 && s.HasUpgrade("led_signboard") && s.upgrades.Count == 1;
        bool b2 = s.BuyUpgrade("led_signboard", out err);
        bool dupRej = !b2 && err.Contains("already owned") && s.cash == 138000 && s.upgrades.Count == 1;
        bool b3 = s.BuyUpgrade("mars_rocket", out err);
        bool unkRej = !b3 && err == "Unknown upgrade" && s.upgrades.Count == 1;
        var poor = ShopState.NewGame();
        poor.cash = 5000;
        bool b4 = poor.BuyUpgrade("solar_roof", out err);
        bool cashRej = !b4 && err.Contains("Not enough cash") && poor.cash == 5000 && !poor.HasUpgrade("solar_roof") && poor.upgrades.Count == 0;
        Check("p5_upgrade_buy_rules", bought && dupRej && unkRej && cashRej,
            "buy=" + b1 + " cash=" + s.cash + " dup=\"" + (b2 ? "" : err) + "\" unknown=" + !b3 + " poorRej=" + cashRej + " poorCash=" + poor.cash);

        // ---------------- owned effects
        var s6 = ShopState.NewGame();
        s6.BuyUpgrade("led_signboard", out err); s6.BuyUpgrade("ac_comfort", out err); s6.BuyUpgrade("premium_racks", out err);
        s6.BuyUpgrade("billing_pro", out err); s6.BuyUpgrade("solar_roof", out err); s6.BuyUpgrade("home_makeover", out err);
        bool effOk = UpgradeCatalog.SpawnIntervalMult(s6) == 0.85f && UpgradeCatalog.PatienceMult(s6) == 1.25f &&
                     UpgradeCatalog.AccessoryAttachMult(s6) == 1.15f && UpgradeCatalog.BargainAskReduction(s6) == 4 &&
                     UpgradeCatalog.MaxDiscountPct(s6) == 35 && s6.MaxDiscountPct == 35 &&
                     UpgradeCatalog.DailyExpenseFor(s6) == 500 && s6.EffectiveDailyExpense == 500 && s6.upgrades.Count == 6;
        var sBill = ShopState.NewGame();
        sBill.BuyUpgrade("billing_pro", out err);
        bool soloOk = UpgradeCatalog.MaxDiscountPct(sBill) == 35 && UpgradeCatalog.DailyExpenseFor(sBill) == 800 &&
                      UpgradeCatalog.SpawnIntervalMult(sBill) == 1f && UpgradeCatalog.PatienceMult(sBill) == 1f;
        Check("p5_upgrade_owned_effects", effOk && soloOk,
            "spawn=" + UpgradeCatalog.SpawnIntervalMult(s6) + " patience=" + UpgradeCatalog.PatienceMult(s6) +
            " attach=" + UpgradeCatalog.AccessoryAttachMult(s6) + " askBonus=" + UpgradeCatalog.BargainAskReduction(s6) +
            " maxDisc=" + s6.MaxDiscountPct + " expense=" + s6.EffectiveDailyExpense + " owned=" + s6.upgrades.Count +
            " billingSoloDisc=" + UpgradeCatalog.MaxDiscountPct(sBill) + " billingSoloExp=" + UpgradeCatalog.DailyExpenseFor(sBill));

        // ---------------- solar New Day expense
        var sSolar = ShopState.NewGame();
        sSolar.BuyUpgrade("solar_roof", out err);
        int cashA = sSolar.cash;
        int expSolar = sSolar.NewDay();
        bool solarOk = expSolar == 500 && sSolar.day == 2 && sSolar.lastDayExpense == 500 && sSolar.lastSalaryPaid == 0 && sSolar.cash == cashA - 500;
        var sPlain = ShopState.NewGame();
        int cashB = sPlain.cash;
        int expPlain = sPlain.NewDay();
        bool plainOk = expPlain == 800 && sPlain.day == 2 && sPlain.lastDayExpense == 800 && sPlain.cash == cashB - 800;
        Check("p5_solar_new_day_expense", solarOk && plainOk,
            "solarExpense=" + expSolar + " solarCash=" + sSolar.cash + " plainExpense=" + expPlain + " plainCash=" + sPlain.cash + " day=" + sSolar.day + "/" + sPlain.day);

        // ---------------- 35% discount cap (Billing Pro)
        var lines = new List<CartLine> { new CartLine { id = "nova_5g", qty = 1 } };
        var t35 = sBill.CalcTotalsFor(lines, 35);
        var t36 = sBill.CalcTotalsFor(lines, 36);
        bool cap35 = t35.error == "" && t35.subtotal == 12999 && t35.discount > 0 && t35.grandTotal == t35.subtotal - t35.discount;
        bool cap36 = t36.error != "" && t36.error.Contains("0% and 35%");
        var tPlain = fresh.CalcTotalsFor(lines, 35);
        bool cap30 = tPlain.error != "" && tPlain.error.Contains("0% and 30%");
        Check("p5_discount_cap_35", cap35 && cap36 && cap30,
            "t35=" + (t35.error == "" ? "ok d" + t35.discount + " g" + t35.grandTotal : t35.error) + " t36=\"" + t36.error + "\" tNoUpgrade=\"" + tPlain.error + "\"");

        // ---------------- Premium racks: opening ask -4 pts (pinned rohan/nova_5g = 8/3 without upgrades)
        int ask, min;
        CustomerCatalog.CalcAsk(24.61f, 0.32f, 0.14f, out ask, out min, 4, 35);
        bool askBonus = ask == 4 && min == 3;
        CustomerCatalog.CalcAsk(24.61f, 0.32f, 0.14f, out ask, out min);
        bool askNeutral = ask == 8 && min == 3;
        var rohanDef = CustomerCatalog.Find("rohan");
        var stRacks = ShopState.NewGame();
        stRacks.BuyUpgrade("premium_racks", out err);
        var reqRacks = new CustomerRequest { def = rohanDef };
        reqRacks.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
        CustomerCatalog.Recalculate(reqRacks, stRacks);
        bool recalcRacks = reqRacks.askPct == 4 && reqRacks.minAcceptPct == 3 && reqRacks.currentAskPct == 4;
        var reqPlain = new CustomerRequest { def = rohanDef };
        reqPlain.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
        CustomerCatalog.Recalculate(reqPlain, ShopState.NewGame());
        bool recalcPlain = reqPlain.askPct == 8 && reqPlain.minAcceptPct == 3;
        Check("p5_calc_ask_premium_racks", askBonus && askNeutral && recalcRacks && recalcPlain,
            "calcAsk(4,35)=" + ask + "/" + min + " calcAsk(0,30)=" + (askNeutral ? "8/3" : "?") +
            " pinned racks=" + reqRacks.askPct + "/" + reqRacks.minAcceptPct + " pinned plain=" + reqPlain.askPct + "/" + reqPlain.minAcceptPct);

        // ---------------- EvaluateOffer maxPct overload
        var reqOffer = new CustomerRequest { def = rohanDef };
        reqOffer.minAcceptPct = 30; reqOffer.currentAskPct = 35; reqOffer.counterCount = 0;
        int pct;
        var res35 = CustomerCatalog.EvaluateOffer(reqOffer, 35, 35, out pct);
        bool off35 = res35 == OfferResult.Accept && pct == 35;
        reqOffer.minAcceptPct = 30; reqOffer.currentAskPct = 35; reqOffer.counterCount = 0;
        var res30 = CustomerCatalog.EvaluateOffer(reqOffer, 35, 30, out pct);
        bool off30 = res30 == OfferResult.Accept && pct == 30;
        reqOffer.minAcceptPct = 30; reqOffer.currentAskPct = 35; reqOffer.counterCount = 0;
        var resDef = CustomerCatalog.EvaluateOffer(reqOffer, 35, out pct);
        bool offDef = resDef == OfferResult.Accept && pct == 30;
        Check("p5_offer_maxpct_35", off35 && off30 && offDef,
            "max35=" + res35 + "/" + pct + " max30=" + res30 + " default=" + resDef);

        // ---------------- AC accessory attach rate (seeded, deterministic)
        var stNoAc = ShopState.NewGame();
        var stAc = ShopState.NewGame();
        stAc.BuyUpgrade("ac_comfort", out err);
        var arjun = CustomerCatalog.Find("arjun");   // accessoryChance 0.50, phone shopper
        int accNo = 0, accAc = 0;
        const int samplesN = 3000;
        var rngA = new Random(20261224);
        for (int i = 0; i < samplesN; i++)
        {
            var q = CustomerCatalog.BuildRequest(arjun, stNoAc, rngA);
            if (q != null && q.lines.Count >= 2) accNo++;
        }
        var rngB = new Random(20261224);
        for (int i = 0; i < samplesN; i++)
        {
            var q = CustomerCatalog.BuildRequest(arjun, stAc, rngB);
            if (q != null && q.lines.Count >= 2) accAc++;
        }
        bool statOk = accAc > accNo + 100 && accAc < accNo * 2 && accNo > samplesN / 3 && accAc > samplesN / 3;
        Check("p5_buildrequest_ac_attach_mult", statOk,
            "samples=" + samplesN + " noAc=" + accNo + " withAc=" + accAc + " ratio=" + (accNo > 0 ? ((float)accAc / accNo).ToString("F3") : "-"));

        // ---------------- save v3 JSON round trip
        var sv = ShopState.NewGame();
        sv.BuyUpgrade("led_signboard", out err);
        sv.BuyUpgrade("ac_comfort", out err);
        sv.musicVolume = 0.4f; sv.sfxVolume = 0.6f; sv.musicOn = false; sv.sfxOn = true;
        sv.timeOfDay = 21.5f; sv.weather = "Rain";
        sv.NewDay();
        SaveData svData = sv.ToSave();
        string json = JsonUtility.ToJson(svData, true);
        bool jsonOk = svData.version == 3 && SaveSystem.CurrentVersion == 3 && json.Contains("\"upgrades\"") && json.Contains("led_signboard") &&
                      json.Contains("\"musicVolume\"") && json.Contains("\"timeOfDay\"") && json.Contains("\"weather\"") && json.Contains("\"version\"");
        SaveData back = JsonUtility.FromJson<SaveData>(json);
        ShopState r = back != null ? ShopState.FromSave(back) : null;
        bool rtOk = r != null && r.HasUpgrade("led_signboard") && r.HasUpgrade("ac_comfort") && r.upgrades.Count == 2 &&
                    Mathf.Abs(r.musicVolume - 0.4f) < 0.001f && Mathf.Abs(r.sfxVolume - 0.6f) < 0.001f && !r.musicOn && r.sfxOn &&
                    Mathf.Abs(r.timeOfDay - 21.5f) < 0.001f && r.weather == "Rain" && r.day == 2 && r.shopName == "Phone Shop Simulator";
        Check("p5_save_v3_roundtrip", jsonOk && rtOk,
            "version=" + svData.version + "/" + SaveSystem.CurrentVersion + " upgrades=" + (r != null ? r.upgrades.Count : -1) +
            " music=" + (r != null ? r.musicVolume.ToString("F1") + "/" + r.musicOn : "?") + " time=" + (r != null ? r.timeOfDay.ToString("F1") : "?") +
            " weather=" + (r != null ? r.weather : "?") + " day=" + (r != null ? r.day : -1) + " jsonBytes=" + json.Length);

        // ---------------- SaveSystem on disk (v3) + legacy v2 migration (Phase-5 fields ignored)
        bool diskSaved = SaveSystem.Save(svData);
        SaveData disk = SaveSystem.Load();
        bool diskOk = diskSaved && disk != null && disk.version == 3 && disk.upgrades != null && disk.upgrades.Count == 2 &&
                      !disk.musicOn && Mathf.Abs(disk.timeOfDay - 21.5f) < 0.001f && disk.weather == "Rain";
        string diskText = "";
        try { diskText = File.ReadAllText(SaveSystem.SavePath); } catch { }
        bool diskTextOk = diskText.Contains("\"upgrades\"") && diskText.Contains("\"musicVolume\"") && diskText.Contains("\"timeOfDay\"") && diskText.Contains("\"weather\"");

        var legacy = new SaveData();
        legacy.version = 2; legacy.shopName = "Legacy Bazaar Shop"; legacy.cash = 111000; legacy.day = 4;
        legacy.items.Add(new StockItem { id = "nova_5g", stock = 5, price = 12999 });
        // these Phase 5 fields sit in the file, but version 2 must IGNORE them:
        legacy.upgrades = new List<string> { "solar_roof" };
        legacy.musicVolume = 0.3f; legacy.sfxVolume = 0.2f; legacy.musicOn = false; legacy.sfxOn = false;
        legacy.timeOfDay = 23f; legacy.weather = "Rain";
        try { File.WriteAllText(SaveSystem.SavePath, JsonUtility.ToJson(legacy), System.Text.Encoding.UTF8); }
        catch (Exception e) { Debug.LogWarning("PHASE5_TEST LEGACY_WRITE_FAIL " + e.Message); }
        SaveData lv = SaveSystem.Load();
        ShopState ls = lv != null ? ShopState.FromSave(lv) : null;
        bool legacyOk = ls != null && ls.shopName == "Legacy Bazaar Shop" && ls.cash == 111000 && ls.day == 4 &&
                        ls.upgrades.Count == 0 && !ls.HasUpgrade("solar_roof") &&
                        Mathf.Abs(ls.musicVolume - 0.7f) < 0.001f && Mathf.Abs(ls.sfxVolume - 0.85f) < 0.001f && ls.musicOn && ls.sfxOn &&
                        Mathf.Abs(ls.timeOfDay - 8f) < 0.001f && ls.weather == "Sunny" &&
                        ls.EffectiveDailyExpense == 800 && ls.StockOf("nova_5g") == 5 && ls.StockOf("vayu_neo") == 14;
        // restore the live fresh shop on disk so the scene sections start from a clean save
        mgr.SaveNow();
        SaveData live = SaveSystem.Load();
        bool liveOk = live != null && live.version == 3 && live.upgrades != null && live.upgrades.Count == 0 && live.cash == 150000;
        Check("p5_save_v3_disk_and_legacy_v2", diskOk && diskTextOk && legacyOk && liveOk,
            "disk=" + (disk != null ? "v" + disk.version + " upg=" + disk.upgrades.Count + " musicOn=" + disk.musicOn : "<null>") +
            " diskText=" + diskTextOk + " legacy=" + legacyOk + " legacyUpg=" + (ls != null ? ls.upgrades.Count : -1) +
            " legacyMusic=" + (ls != null ? ls.musicVolume.ToString("F1") + "/" + ls.musicOn : "?") +
            " legacyTime=" + (ls != null ? ls.timeOfDay.ToString("F1") + "/" + ls.weather : "?") + " liveFresh=" + liveOk);
        yield return null;
    }

    // ================================================================== PART 2: day / night + weather
    IEnumerator RunEnvironment()
    {
        env.SetTimeOfDay(8f);
        env.SetWeather(DayNightWeather.Sunny);
        yield return null;

        // ---------------- fresh morning defaults
        bool mOk = Mathf.Abs(env.Hour - 8f) < 0.001f && env.weather == DayNightWeather.Sunny && env.CurrentPhase == "Day" &&
                   !env.IsNight && !env.InteriorLightsOn && env.HudClockText.StartsWith("08:00") && env.HudClockText.Contains("Sunny") &&
                   Mathf.Abs(mgr.State.timeOfDay - 8f) < 0.01f && mgr.State.weather == "Sunny";
        Check("p5_env_morning_defaults", mOk,
            "hour=" + env.Hour.ToString("F2") + " phase=" + env.CurrentPhase + " weather=" + env.weather + " lights=" + env.InteriorLightsOn + " hud=\"" + env.HudClockText + "\"");

        // ---------------- noon
        env.SetTimeOfDay(12f);
        float noonSun = env.SunIntensity, noonFog = env.FogDensity, noonExposure = env.SkyExposure;
        Color noonAmbient = env.AmbientSky;
        bool noonOk = env.CurrentPhase == "Day" && env.Daylight > 0.9f && noonSun > 1.0f && noonExposure > 0.9f &&
                      !env.InteriorLightsOn && env.HudClockText.Contains("12:00") && env.HudClockText.Contains("\u2022") &&
                      Mathf.Abs(mgr.State.timeOfDay - 12f) < 0.01f && env.sun != null && env.sun.enabled && env.sun.intensity > 1.0f;
        Check("p5_env_noon", noonOk,
            "phase=" + env.CurrentPhase + " daylight=" + env.Daylight.ToString("F2") + " sun=" + noonSun.ToString("F2") +
            " exposure=" + noonExposure.ToString("F2") + " fog=" + noonFog.ToString("F4") + " lights=" + env.InteriorLightsOn + " hud=\"" + env.HudClockText + "\"");

        // ---------------- night
        env.SetTimeOfDay(22f);
        yield return null;
        int lightsEnabled = 0, lightsActiveGo = 0;
        if (env.interiorLights != null)
            foreach (var l in env.interiorLights)
            {
                if (l == null) continue;
                if (l.enabled) lightsEnabled++;
                if (l.gameObject.activeInHierarchy) lightsActiveGo++;
            }
        bool nightOk = env.IsNight && env.CurrentPhase == "Night" && env.SunIntensity < 0.1f && env.SkyExposure < 0.4f &&
                       env.InteriorLightsOn && lightsEnabled == env.InteriorLightCount && lightsActiveGo == env.InteriorLightCount &&
                       env.InteriorLightCount >= 18 && env.HudClockText.Contains("22:00") && env.HudClockText.Contains("Night") &&
                       Mathf.Abs(mgr.State.timeOfDay - 22f) < 0.01f && env.AmbientSky.grayscale < noonAmbient.grayscale * 0.5f &&
                       env.sun != null && env.sun.intensity < 0.1f;
        Check("p5_env_night", nightOk,
            "phase=" + env.CurrentPhase + " sun=" + env.SunIntensity.ToString("F2") + " exposure=" + env.SkyExposure.ToString("F2") +
            " ambient=" + env.AmbientSky.grayscale.ToString("F2") + " (noon " + noonAmbient.grayscale.ToString("F2") + ")" +
            " lights=" + lightsEnabled + "/" + env.InteriorLightCount + " activeGo=" + lightsActiveGo + " hud=\"" + env.HudClockText + "\"");

        // ---------------- dawn / dusk
        env.SetTimeOfDay(6f);
        bool dawnOk = env.CurrentPhase == "Dawn" && !env.IsNight;
        env.SetTimeOfDay(18f);
        bool duskOk = env.CurrentPhase == "Dusk" && !env.IsNight;
        Check("p5_env_dawn_dusk", dawnOk && duskOk, "dawn=" + dawnOk + " dusk=" + duskOk);

        // ---------------- rain at 15:00
        int changes0 = env.WeatherChanges;
        env.SetTimeOfDay(15f);
        env.SetWeather(DayNightWeather.Rain);
        yield return WaitSeconds(0.35f);
        float rainFog = env.FogDensity, rainSun = env.SunIntensity;
        bool rainOk = env.IsRaining && env.weather == DayNightWeather.Rain && env.RainEmitting && env.RainParticleCount > 0 &&
                      rainFog > noonFog * 3f && rainSun < noonSun * 0.5f && env.InteriorLightsOn &&
                      env.SpawnIntervalMult > 0.6f && env.SpawnIntervalMult < 0.7f &&
                      env.HudClockText.Contains("Rain") && mgr.State.weather == "Rain" &&
                      env.WeatherChanges == changes0 + 1 && audio.RainAudioActive;
        Check("p5_env_rain", rainOk,
            "raining=" + env.IsRaining + " particles=" + env.RainParticleCount + " emitting=" + env.RainEmitting +
            " fog=" + rainFog.ToString("F4") + " (noon " + noonFog.ToString("F4") + ")" + " sun=" + rainSun.ToString("F2") +
            " lights=" + env.InteriorLightsOn + " spawnMult=" + env.SpawnIntervalMult.ToString("F2") +
            " rainAudio=" + audio.RainAudioActive + " hud=\"" + env.HudClockText + "\"");

        // ---------------- cloudy in between, then back to sunny
        env.SetWeather(DayNightWeather.Cloudy);
        yield return null;
        bool cloudyOk = !env.IsRaining && env.IsCloudy && env.FogDensity > noonFog && env.FogDensity < rainFog &&
                        env.SunIntensity < noonSun && env.SunIntensity > rainSun &&
                        Mathf.Abs(env.SpawnIntervalMult - 0.95f) < 0.001f && env.HudClockText.Contains("Cloudy");
        float cloudyFog = env.FogDensity;
        env.SetWeather(DayNightWeather.Sunny);
        yield return WaitSeconds(0.3f);
        bool sunnyOk = !env.IsRaining && !env.RainEmitting && env.RainParticleCount == 0 && !audio.RainAudioActive &&
                       Mathf.Abs(env.SpawnIntervalMult - 1f) < 0.001f && env.FogDensity < 0.003f && env.HudClockText.Contains("Sunny");
        Check("p5_env_cloudy_then_sunny", cloudyOk && sunnyOk,
            "cloudyFog=" + cloudyFog.ToString("F4") + " between=" + (cloudyFog > noonFog && cloudyFog < rainFog) +
            " sunCloudy=" + env.SunIntensity.ToString("F2") + " afterSunnyParticles=" + env.RainParticleCount + " rainAudio=" + audio.RainAudioActive);

        // ---------------- customer spawn interval scales (fresh upgrades, then LED)
        bool scaleOk = Mathf.Abs(director.SpawnIntervalScale() - 1f) < 0.001f;
        env.SetWeather(DayNightWeather.Cloudy);
        scaleOk &= Mathf.Abs(director.SpawnIntervalScale() - 0.95f) < 0.001f;
        env.SetWeather(DayNightWeather.Rain);
        scaleOk &= Mathf.Abs(director.SpawnIntervalScale() - 0.65f) < 0.001f;
        env.SetWeather(DayNightWeather.Sunny);
        env.SetTimeOfDay(22f);
        scaleOk &= Mathf.Abs(director.SpawnIntervalScale() - 0.65f) < 0.001f;
        env.SetTimeOfDay(12f);
        string err;
        bool ledBought = mgr.BuyUpgrade(UpgradeCatalog.LedSignboard, out err);
        scaleOk &= ledBought && Mathf.Abs(director.SpawnIntervalScale() - 0.85f) < 0.001f;
        env.SetTimeOfDay(22f);
        scaleOk &= Mathf.Abs(director.SpawnIntervalScale() - 0.5525f) < 0.002f;
        env.SetTimeOfDay(12f);
        Check("p5_env_spawn_interval_scales", scaleOk,
            "day=" + director.SpawnIntervalScale().ToString("F3") + " led=" + ledBought + " night+led=" + director.SpawnIntervalScale().ToString("F3") +
            " envMult=" + env.SpawnIntervalMult.ToString("F2") + " hour=" + env.Hour.ToString("F1"));

        // ---------------- auto-advancing clock (1 game hour = 60 real seconds)
        env.SetTimeOfDay(12f);
        env.autoAdvance = true;
        float t0 = env.timeOfDay;
        yield return WaitSeconds(1.2f);
        float advanced = env.timeOfDay - t0;
        env.autoAdvance = false;
        bool advOk = advanced > 0.005f && advanced < 0.1f && env.Hour > 12f && env.Hour < 12.5f && env.HudClockText.StartsWith("12:0");
        env.SetTimeOfDay(12f);
        Check("p5_env_clock_auto_advance", advOk,
            "advanced=" + advanced.ToString("F3") + "h in 1.2s hour=" + env.Hour.ToString("F2") + " hud=\"" + env.HudClockText + "\"");
        yield return null;
    }

    // ================================================================== PART 3: audio
    IEnumerator RunAudio()
    {
        // ---------------- director ready + clips loaded
        bool aOk = AudioDirector.Instance == audio && audio.manager == mgr &&
                   audio.SfxClipCount == 9 && audio.HasClip("bgm_shop") && audio.HasClip("sfx_click") && audio.HasClip("sfx_register") &&
                   audio.HasClip("sfx_doorbell") && audio.HasClip("sfx_success") && audio.HasClip("sfx_error") &&
                   audio.HasClip("sfx_upgrade") && audio.HasClip("sfx_day") && audio.HasClip("sfx_rain_loop") &&
                   audio.bgmSource != null && audio.bgmSource.clip != null && audio.bgmSource.loop &&
                   audio.MusicEnabled && audio.SfxEnabled &&
                   Mathf.Abs(audio.BgmVolume - 0.7f * 0.55f) < 0.01f && Mathf.Abs(audio.SfxVolume - 0.85f) < 0.01f;
        Check("p5_audio_director_ready", aOk,
            "clips=" + audio.SfxClipCount + " keys=" + audio.LoadedKeys + " bgmClip=" + (audio.bgmSource != null && audio.bgmSource.clip != null) +
            " musicEnabled=" + audio.MusicEnabled + " sfxEnabled=" + audio.SfxEnabled +
            " bgmVol=" + audio.BgmVolume.ToString("F3") + " sfxVol=" + audio.SfxVolume.ToString("F2"));

        // ---------------- BGM actually plays
        bool bgmOk = audio.BgmPlaying && !audio.bgmSource.mute;
        Check("p5_audio_bgm_plays", bgmOk, "playing=" + audio.BgmPlaying + " mute=" + (audio.bgmSource != null && audio.bgmSource.mute));

        // ---------------- click SFX + UI button hook
        int clicks0 = audio.SfxPlayCount, clickCnt0 = audio.GetSfxCount("sfx_click");
        audio.PlayClick();
        bool clickOk = audio.SfxPlayCount == clicks0 + 1 && audio.GetSfxCount("sfx_click") == clickCnt0 + 1 && audio.LastSfx == "sfx_click";
        int clicks1 = audio.SfxPlayCount;
        ui.TabUpgradesButton.onClick.Invoke();   // MakeButton auto-adds the click SFX listener
        bool tabClick = audio.SfxPlayCount >= clicks1 + 1 && audio.LastSfx == "sfx_click";
        Check("p5_audio_click_hooks", clickOk && tabClick,
            "playClick=" + clickOk + " lastSfx=" + audio.LastSfx + " uiClick=" + tabClick + " count=" + audio.SfxPlayCount);

        // ---------------- event hooks: BillCompleted / UpgradeChanged / DayChanged
        int reg0 = audio.GetSfxCount("sfx_register"), up0 = audio.GetSfxCount("sfx_upgrade"), day0 = audio.GetSfxCount("sfx_day");
        string err;
        var saleLines = new List<CartLine> { new CartLine { id = "acc_glass", qty = 1 } };
        var bill = mgr.CheckoutCustomer("Audio Test", saleLines, 0, "Cash", out err);
        bool regOk = bill != null && err == "" && audio.GetSfxCount("sfx_register") == reg0 + 1;
        bool upBought = mgr.BuyUpgrade(UpgradeCatalog.HomeMakeover, out err);
        bool upOk = upBought && audio.GetSfxCount("sfx_upgrade") == up0 + 1;
        int dayBefore = mgr.State.day;
        int dayExp = mgr.NewDay();
        bool dayOk = dayExp == 800 && mgr.State.day == dayBefore + 1 && audio.GetSfxCount("sfx_day") == day0 + 1;
        Check("p5_audio_event_hooks", regOk && upOk && dayOk,
            "bill=" + (bill != null ? bill.invoiceCode + " " + bill.grandTotal : "<null> " + err) + " register=" + (audio.GetSfxCount("sfx_register") - reg0) +
            " upgrade=" + (audio.GetSfxCount("sfx_upgrade") - up0) + " day=" + (audio.GetSfxCount("sfx_day") - day0) + " newDay=" + mgr.State.day);
        env.SetTimeOfDay(12f);   // NewDay reset the clock to 08:00

        // ---------------- doorbell when a scripted customer enters the shop
        int bell0 = audio.GetSfxCount("sfx_doorbell");
        var def = CustomerCatalog.Find("arjun");
        var req = new CustomerRequest { def = def, paymentMode = "UPI" };
        req.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
        CustomerCatalog.Recalculate(req, mgr.State);
        director.simSpeed = 6f;
        var agent = director.SpawnAgent(def, req);
        float wt = 0f;
        while (agent != null && agent.Phase == CustomerPhase.Entering && wt < 25f) { wt += Time.unscaledDeltaTime; yield return null; }
        bool bellOk = agent != null && agent.Phase != CustomerPhase.Entering && agent.Phase != CustomerPhase.Leaving &&
                      audio.GetSfxCount("sfx_doorbell") >= bell0 + 1;
        director.simSpeed = 12f;
        float wt2 = 0f;
        while (director.agents.Count > 0 && wt2 < 30f) { wt2 += Time.unscaledDeltaTime; yield return null; }
        director.simSpeed = 1f;
        bellOk &= director.agents.Count == 0;
        Check("p5_audio_doorbell_on_enter", bellOk,
            "bell=" + (audio.GetSfxCount("sfx_doorbell") - bell0) + " phase=" + (agent != null ? agent.Phase.ToString() : "<null>") +
            " waited=" + wt.ToString("F1") + "s agentsLeft=" + director.agents.Count);

        // ---------------- music / sfx toggles + volume steps (saved)
        ui.OnToggleMusic();
        SaveData svOff = SaveSystem.Load();
        bool musicOff = !audio.MusicEnabled && !audio.BgmPlaying && audio.bgmSource.mute && Mathf.Abs(audio.BgmVolume) < 0.001f &&
                        !mgr.State.musicOn && svOff != null && !svOff.musicOn;
        ui.OnToggleMusic();
        bool musicOn = audio.MusicEnabled && mgr.State.musicOn && !audio.bgmSource.mute &&
                       Mathf.Abs(audio.BgmVolume - 0.7f * 0.55f) < 0.01f;
        ui.OnMusicMinus();
        bool volStep = Mathf.Abs(mgr.State.musicVolume - 0.6f) < 0.001f && Mathf.Abs(audio.BgmVolume - 0.6f * 0.55f) < 0.01f &&
                       ui.MusicValueText.text == "60%";
        ui.OnMusicPlus();
        bool volBack = Mathf.Abs(mgr.State.musicVolume - 0.7f) < 0.001f && ui.MusicValueText.text == "70%";
        ui.OnToggleSfx();
        int c0 = audio.SfxPlayCount;
        audio.PlayClick();
        bool sfxOff = !audio.SfxEnabled && audio.SfxPlayCount == c0 && !mgr.State.sfxOn && ui.SfxValueText.text.Contains("OFF");
        ui.OnToggleSfx();
        int c1 = audio.SfxPlayCount;
        audio.PlayClick();
        bool sfxOn = audio.SfxEnabled && audio.SfxPlayCount == c1 + 1 && mgr.State.sfxOn && !ui.SfxValueText.text.Contains("OFF");
        Check("p5_audio_settings_toggles", musicOff && musicOn && volStep && volBack && sfxOff && sfxOn,
            "off=" + musicOff + " on=" + musicOn + " vol60=" + volStep + " volBack=" + volBack + " sfxOff=" + sfxOff + " sfxOn=" + sfxOn +
            " bgmPlaying=" + audio.BgmPlaying + " music=" + mgr.State.musicVolume.ToString("F1") + " sfx=" + mgr.State.sfxVolume.ToString("F2"));
        yield return null;
    }

    // ================================================================== PART 4: home (bed sleep + study computer)
    IEnumerator RunHomeFlows()
    {
        // ---------------- 13 zones with the two Phase 5 home zones
        AreaZone bedZone = null, pcZone = null;
        int zoneCount = 0;
        if (am.zones != null)
            foreach (var z in am.zones)
            {
                if (z == null) continue;
                zoneCount++;
                if (z.zoneId == "home_bed") bedZone = z;
                if (z.zoneId == "home_computer") pcZone = z;
            }
        var bedCol = bedZone != null ? bedZone.GetComponent<SphereCollider>() : null;
        var pcCol = pcZone != null ? pcZone.GetComponent<SphereCollider>() : null;
        bool zonesOk = zoneCount == 13 && bedZone != null && pcZone != null &&
                       bedZone.gameObject.name == "Zone_home_bed" && bedZone.action == "home_sleep" &&
                       bedZone.prompt == "Sleep \u2014 start next day" && bedZone.buttonText == "SLEEP" && bedZone.priority == 15 &&
                       bedCol != null && bedCol.isTrigger && Mathf.Abs(bedCol.radius - 1.7f) < 0.001f &&
                       Vector3.Distance(bedZone.transform.position, new Vector3(64.4f, 1f, -52.4f)) < 0.01f &&
                       pcZone.gameObject.name == "Zone_home_computer" && pcZone.action == "home_computer" &&
                       pcZone.prompt == "Use Home Computer" && pcZone.buttonText == "OPEN" && pcZone.priority == 15 &&
                       pcCol != null && pcCol.isTrigger && Mathf.Abs(pcCol.radius - 1.6f) < 0.001f &&
                       Vector3.Distance(pcZone.transform.position, new Vector3(52.6f, 1f, -54.6f)) < 0.01f;
        Check("p5_home_zone_install", zonesOk,
            "zones=" + zoneCount + " bed=" + (bedZone != null ? bedZone.zoneId + "/" + bedZone.action + "/p" + bedZone.priority + "/r" + (bedCol != null ? bedCol.radius : -1f) + " @" + V(bedZone.transform.position) : "<null>") +
            " pc=" + (pcZone != null ? pcZone.zoneId + "/" + pcZone.action + "/p" + pcZone.priority + "/r" + (pcCol != null ? pcCol.radius : -1f) + " @" + V(pcZone.transform.position) : "<null>"));
        if (bedZone == null || pcZone == null) { yield return Finish("home zones missing"); yield break; }

        // ---------------- sleep blocked while the POS cart has items
        mgr.State.ClearCart();
        mgr.State.AddToCart("acc_glass", 1);
        int day0 = mgr.State.day;
        bool blocked = !home.Sleep("home_bed") && home.SleepBlockedCount == 1 && mgr.State.day == day0 &&
                       mgr.State.cart.Count == 1 && home.LastMessage.Contains("POS cart") && home.LastSleepZoneId == "home_bed";
        mgr.State.ClearCart();
        Check("p5_home_sleep_blocked_by_cart", blocked,
            "slept=" + false + " blockedCount=" + home.SleepBlockedCount + " day=" + mgr.State.day + " msg=\"" + home.LastMessage + "\"");

        // ---------------- buy solar (daily expense 800 -> 500), then sleep at the bed with the E key
        string err;
        bool solarBought = mgr.BuyUpgrade(UpgradeCatalog.SolarRoof, out err);
        int dayBefore = mgr.State.day, cashBefore = mgr.State.cash;
        int daySfx0 = audio.GetSfxCount("sfx_day");
        int expBefore = mgr.State.EffectiveDailyExpense;
        Place(new Vector3(64.4f, 0.28f, -52.4f), 90f);
        yield return WaitSeconds(0.4f);
        bool promptOk = am.HasPrompt && am.ActivePromptZone == bedZone && am.PromptText == "Sleep \u2014 start next day" &&
                        am.ButtonText == "SLEEP" && hud.promptText.text == "Sleep \u2014 start next day" &&
                        bedZone.Contains(pc.Position);
        yield return PressKey(Key.E);
        yield return null; yield return null;
        bool slept = home.SleepCount == 1 && mgr.State.day == dayBefore + 1 && mgr.State.cash == cashBefore - 500 &&
                     mgr.State.lastDayExpense == 500 && expBefore == 500 && solarBought &&
                     Mathf.Abs(env.Hour - 8f) < 0.001f && env.weather == DayNightWeather.Sunny && !env.InteriorLightsOn &&
                     home.LastMessage.Contains("Good morning! Day ") && home.LastMessage.Contains(Money.Format(500)) &&
                     home.LastSleepZoneId == "home_bed" && env.HudClockText.StartsWith("08:00") &&
                     audio.GetSfxCount("sfx_day") >= daySfx0 + 1 && toast.LastMessage == home.LastMessage;
        Check("p5_home_sleep_via_bed_zone", promptOk && slept,
            "solar=" + solarBought + " prompt=" + promptOk + " sleepCount=" + home.SleepCount + " day=" + dayBefore + "->" + mgr.State.day +
            " cash=" + cashBefore + "->" + mgr.State.cash + " expense=" + mgr.State.lastDayExpense + " hour=" + env.Hour.ToString("F2") +
            " weather=" + env.weather + " lights=" + env.InteriorLightsOn + " msg=\"" + home.LastMessage + "\"");
        yield return null;
    }

    // ================================================================== PART 5: UPGRADES tab (home computer) + world visuals
    IEnumerator RunUpgradeUiAndVisuals()
    {
        mgr.ResetSave();
        yield return null; yield return null;
        env.autoAdvance = false;
        env.autoWeather = false;
        yield return null;

        // ---------------- fresh save: every upgrade visual hidden
        bool visOff = visuals.ActiveVisualCount == 0 && visuals.BindingCount == 6 &&
                      !visuals.IsVisualOn("led_signboard") && !visuals.IsVisualOn("home_makeover") && !visuals.IsVisualOn("solar_roof");
        Check("p5_visuals_reset_off", visOff,
            "active=" + visuals.ActiveVisualCount + " bindings=" + visuals.BindingCount + " ids=" + visuals.ActiveIds());

        // ---------------- home computer zone -> UPGRADES tab (touch button path + click SFX)
        var pcZone = FindZone("home_computer");
        Place(new Vector3(52.6f, 0.28f, -54.6f), 180f);
        yield return WaitSeconds(0.4f);
        bool pcPrompt = am.HasPrompt && am.ActivePromptZone == pcZone && am.PromptText == "Use Home Computer" &&
                        am.ButtonText == "OPEN" && hud.promptText.text == "Use Home Computer";
        int opens0 = ui.OpenCount, clicks0 = audio.SfxPlayCount;
        hud.interactButton.onClick.Invoke();   // the mobile orange button (plays click SFX, then interacts)
        yield return null; yield return null;
        bool opened = ui.IsOpen && ShopComputerUI.ModalOpen && ui.ActiveTab == ShopComputerUI.ShopTab.Upgrades &&
                      ui.UpgradesPage != null && ui.UpgradesPage.activeSelf && ui.OpenCount == opens0 + 1 &&
                      !ui.StockPage.activeSelf && !ui.BillingPage.activeSelf && audio.SfxPlayCount >= clicks0 + 1;
        Check("p5_home_computer_zone_opens_upgrades_tab", pcPrompt && opened,
            "prompt=" + pcPrompt + " open=" + ui.IsOpen + " tab=" + ui.ActiveTab + " page=" + (ui.UpgradesPage != null && ui.UpgradesPage.activeSelf) +
            " opens=" + ui.OpenCount + " clickSfx=" + (audio.SfxPlayCount - clicks0));

        // ---------------- 6 fresh upgrade cards
        string[] ids = { "led_signboard", "ac_comfort", "premium_racks", "billing_pro", "solar_roof", "home_makeover" };
        int[] costs = { 12000, 18000, 22000, 15000, 30000, 10000 };
        bool cardsOk = ui.UpgradeCountText.text == "0 / 6 owned";
        string cardsBad = "";
        for (int i = 0; i < ids.Length; i++)
        {
            var btn = ui.GetUpgradeBuyButton(ids[i]);
            var lbl = ui.GetUpgradeButtonLabel(ids[i]);
            var stat = ui.GetUpgradeStatusText(ids[i]);
            var perk = ui.GetUpgradePerkText(ids[i]);
            bool one = btn != null && btn.interactable && lbl != null && lbl.text == "BUY\n" + Money.Format(costs[i]) &&
                       stat != null && !stat.text.Contains("OWNED") && !string.IsNullOrEmpty(stat.text) &&
                       perk != null && !string.IsNullOrEmpty(perk.text);
            if (!one) cardsOk = false;
            cardsBad += ids[i] + "=" + one + " ";
        }
        Check("p5_ui_upgrade_cards_fresh", cardsOk, ui.UpgradeCountText.text + " | " + cardsBad);

        // ---------------- buy LED through the UI; then insufficient cash rejected
        int cash0 = mgr.State.cash;
        ui.OnBuyUpgrade("led_signboard");
        bool buyOk = mgr.State.cash == cash0 - 12000 && mgr.HasUpgrade("led_signboard") &&
                     ui.GetUpgradeButtonLabel("led_signboard").text == "OWNED" && !ui.GetUpgradeBuyButton("led_signboard").interactable &&
                     ui.GetUpgradeStatusText("led_signboard").text.Contains("OWNED") &&
                     ui.UpgradeCountText.text == "1 / 6 owned" && ui.LastMessage.Contains("installed") && !ui.LastMessageIsError &&
                     visuals.IsVisualOn("led_signboard");
        mgr.State.cash = 5000;
        ui.RefreshAll();
        ui.OnBuyUpgrade("solar_roof");
        bool insufOk = !mgr.HasUpgrade("solar_roof") && mgr.State.cash == 5000 && ui.LastMessageIsError &&
                       ui.LastMessage.Contains("Not enough cash");
        mgr.State.cash = 400000;
        mgr.SaveNow();
        ui.RefreshAll();
        Check("p5_ui_buy_led_and_insufficient", buyOk && insufOk,
            "buy=" + buyOk + " cash=" + cash0 + "->" + mgr.State.cash + " ledLabel=\"" + ui.GetUpgradeButtonLabel("led_signboard").text.Replace("\n", " ") + "\"" +
            " count=" + ui.UpgradeCountText.text + " ledVisual=" + visuals.IsVisualOn("led_signboard") + " insuf=" + insufOk + " msg=\"" + ui.LastMessage + "\"");

        // ---------------- POS discount cap 30 -> 35 after Billing Pro (Billing tab)
        ui.SelectTab(ShopComputerUI.ShopTab.Billing);
        ui.OnAddToCart("nova_5g");
        for (int i = 0; i < 7; i++) ui.OnDiscountPlus();
        bool cap30 = ui.DiscountPct == 30;
        ui.OnBuyUpgrade("billing_pro");
        ui.OnDiscountPlus();
        var totals35 = mgr.CalcTotals(35);
        string maxLabel = "";
        if (ui.BillingPage != null)
            foreach (var t in ui.BillingPage.GetComponentsInChildren<Text>(true))
                if (!string.IsNullOrEmpty(t.text) && t.text.StartsWith("DISCOUNT %")) { maxLabel = t.text; break; }
        bool cap35 = ui.DiscountPct == 35 && ui.DiscountPctText.text == "35%" && totals35.error == "" &&
                    ui.DiscountValueText.text == "-" + Money.Format(totals35.discount) && maxLabel.Contains("max 35%");
        for (int i = 0; i < 7; i++) ui.OnDiscountMinus();
        mgr.State.ClearCart();
        ui.RefreshAll();
        Check("p5_ui_discount_35_after_billing_pro", cap30 && cap35,
            "cap30=" + cap30 + " cap35=" + cap35 + " pct=" + ui.DiscountPct + " label=\"" + maxLabel + "\" discValue=\"" + ui.DiscountValueText.text + "\"");

        // ---------------- audio buttons on the UPGRADES tab
        ui.SelectTab(ShopComputerUI.ShopTab.Upgrades);
        ui.OnMusicMinus();
        bool m60 = ui.MusicValueText.text == "60%" && Mathf.Abs(mgr.State.musicVolume - 0.6f) < 0.001f;
        ui.OnMusicPlus();
        bool m70 = ui.MusicValueText.text == "70%" && Mathf.Abs(mgr.State.musicVolume - 0.7f) < 0.001f;
        ui.OnToggleSfx();
        bool sfxOff = ui.SfxValueText.text.Contains("OFF") && !mgr.State.sfxOn;
        ui.OnToggleSfx();
        bool sfxOn = !ui.SfxValueText.text.Contains("OFF") && mgr.State.sfxOn;
        Check("p5_ui_audio_buttons", m60 && m70 && sfxOff && sfxOn,
            "music=" + ui.MusicValueText.text + " sfx=" + ui.SfxValueText.text);

        // ---------------- buy every upgrade -> all 6 visuals on; reset -> all off; re-buy 2 for shots
        string err;
        mgr.State.cash = 400000;
        mgr.SaveNow();
        bool allBought = mgr.BuyUpgrade("ac_comfort", out err) && mgr.BuyUpgrade("premium_racks", out err) &&
                         mgr.BuyUpgrade("solar_roof", out err) && mgr.BuyUpgrade("home_makeover", out err);
        bool allOn = allBought && visuals.ActiveVisualCount == 6 &&
                     visuals.IsVisualOn("led_signboard") && visuals.IsVisualOn("ac_comfort") && visuals.IsVisualOn("premium_racks") &&
                     visuals.IsVisualOn("billing_pro") && visuals.IsVisualOn("solar_roof") && visuals.IsVisualOn("home_makeover");
        string ownedIds = visuals.ActiveIds();
        mgr.ResetSave();
        yield return null; yield return null;
        env.autoAdvance = false;
        bool allOff = visuals.ActiveVisualCount == 0 && !visuals.IsVisualOn("home_makeover") && !visuals.IsVisualOn("led_signboard");
        bool rebuy = mgr.BuyUpgrade("led_signboard", out err) && mgr.BuyUpgrade("home_makeover", out err) &&
                     visuals.IsVisualOn("led_signboard") && visuals.IsVisualOn("home_makeover") && visuals.ActiveVisualCount == 2;
        Check("p5_visuals_buy_all_and_reset", allOn && allOff && rebuy,
            "bought=" + allBought + " allOn=" + visuals.ActiveVisualCount + " ids=[" + ownedIds + "] afterReset=" + allOff +
            " reBought=" + visuals.ActiveVisualCount + " (" + visuals.ActiveIds() + ")");
        yield return null;
    }

    // ================================================================== PART 6: screenshots
    IEnumerator RunShots()
    {
        ui.Close();
        director.autoSpawn = false;
        director.simSpeed = 1f;
        env.autoAdvance = false;
        env.autoWeather = false;
        mgr.State.ClearCart();

        // ---- 1) shop front at 12:00 sunny with the HUD clock pill
        env.SetTimeOfDay(12f);
        env.SetWeather(DayNightWeather.Sunny);
        Place(new Vector3(-41.0f, 0.32f, -4.2f), 180f);
        yield return WaitSeconds(0.6f);
        bool dayShotOk = env.HudClockText.Contains("12:00") && env.HudClockText.Contains("Sunny") && env.HudClockText.Contains("Day") &&
                         !env.InteriorLightsOn && !env.IsRaining;
        Check("p5_shot_day_state", dayShotOk, "hud=\"" + env.HudClockText + "\" lights=" + env.InteriorLightsOn + " rain=" + env.IsRaining);
        yield return TakeShot("p5_01_shop_day_clock.png");

        // ---- 2) night 22:00 with the LED glow signboard + interior lights
        env.SetTimeOfDay(22f);
        yield return WaitSeconds(0.4f);
        bool nightShotOk = env.CurrentPhase == "Night" && env.InteriorLightsOn && visuals.IsVisualOn("led_signboard") &&
                           env.HudClockText.Contains("22:00") && env.HudClockText.Contains("Night");
        Check("p5_shot_night_led_state", nightShotOk,
            "phase=" + env.CurrentPhase + " lights=" + env.InteriorLightsOn + " ledVisual=" + visuals.IsVisualOn("led_signboard") + " hud=\"" + env.HudClockText + "\"");
        yield return TakeShot("p5_02_shop_night_led.png");

        // ---- 3) rain on the street at 15:00
        env.SetTimeOfDay(15f);
        env.SetWeather(DayNightWeather.Rain);
        yield return WaitSeconds(0.6f);
        bool rainShotOk = env.IsRaining && env.RainEmitting && env.RainParticleCount > 50 && env.HudClockText.Contains("Rain");
        Check("p5_shot_rain_state", rainShotOk,
            "particles=" + env.RainParticleCount + " emitting=" + env.RainEmitting + " hud=\"" + env.HudClockText + "\"");
        yield return TakeShot("p5_03_rain_street.png");

        // ---- 4) UPGRADES tab (panel over the world)
        env.SetWeather(DayNightWeather.Sunny);
        env.SetTimeOfDay(12f);
        yield return WaitSeconds(0.3f);
        ui.OpenOnTab(ShopComputerUI.ShopTab.Upgrades);
        yield return WaitSeconds(0.3f);
        bool uiShotOk = ui.IsOpen && ui.ActiveTab == ShopComputerUI.ShopTab.Upgrades && ui.UpgradesPage.activeSelf &&
                        ui.UpgradeCountText.text == "2 / 6 owned";
        Check("p5_shot_upgrades_tab_state", uiShotOk, "open=" + ui.IsOpen + " tab=" + ui.ActiveTab + " owned=" + ui.UpgradeCountText.text);
        yield return TakeShot("p5_04_upgrades_tab.png");
        ui.Close();
        yield return null;

        // ---- 5) bedroom bed zone at night with the SLEEP prompt
        env.SetTimeOfDay(22f);
        Place(new Vector3(64.4f, 0.28f, -52.4f), YawTo(new Vector3(64.4f, 0.28f, -52.4f), new Vector3(66.55f, 0.2f, -52.5f)));
        yield return WaitSeconds(0.6f);
        bool bedShotOk = am.HasPrompt && am.PromptText == "Sleep \u2014 start next day" && hud.promptText.text == "Sleep \u2014 start next day" &&
                         env.InteriorLightsOn && visuals.IsVisualOn("home_makeover");
        Check("p5_shot_bed_prompt_state", bedShotOk,
            "prompt=" + am.PromptText + " hintPrompt=" + bedShotOk + " lights=" + env.InteriorLightsOn + " makeover=" + visuals.IsVisualOn("home_makeover"));
        yield return TakeShot("p5_05_home_bedroom_sleep.png");

        // ---- 6) cozy home makeover at night (living room)
        Place(new Vector3(61.5f, 0.28f, -44.6f), YawTo(new Vector3(61.5f, 0.28f, -44.6f), new Vector3(63.4f, 0.2f, -42.45f)));
        yield return WaitSeconds(0.5f);
        bool homeShotOk = env.CurrentPhase == "Night" && env.InteriorLightsOn && visuals.IsVisualOn("home_makeover");
        Check("p5_shot_home_makeover_state", homeShotOk,
            "phase=" + env.CurrentPhase + " lights=" + env.InteriorLightsOn + " makeover=" + visuals.IsVisualOn("home_makeover"));
        yield return TakeShot("p5_06_home_makeover.png");
    }

    // ================================================================== finish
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
        Check("p5_screenshots_render_world_and_ui", shotsOk, "shots=" + n + " minNonBg=" + minNonBg.ToString("P0") + " minColors=" + minColors);

        string summary = "PHASE5_TEST_SUMMARY pass=" + passCount + " fail=" + FailCount + " shots=" + shotLog.Count;
        sb.AppendLine(summary);
        sb.AppendLine("DONE");
        try
        {
            if (!string.IsNullOrEmpty(outDir))
            {
                Directory.CreateDirectory(outDir);
                File.WriteAllText(Path.Combine(outDir, "phase5_playtest_results.txt"), sb.ToString());
            }
        }
        catch (Exception e) { Debug.LogWarning("PHASE5_TEST_RESULT_WRITE_FAIL " + e.Message); }
        Debug.Log(summary);
        Debug.Log("PHASE5_TEST_DONE");

        // never leave the test session's save behind - the player starts fresh
        SaveSystem.Delete();
        yield return null;
        IsFinished = true;
    }
}
