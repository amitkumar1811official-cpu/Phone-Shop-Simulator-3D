using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Phase 3 - automated play-mode verification driver.
/// Added at runtime by Phase3PlayTest.Run (never saved). Tests the pure shop logic (catalog, pricing,
/// restock, cart, GST/discount totals, checkout, receipt, JSON save/load, rename) and then plays the
/// real Shop Computer UI through its uGUI buttons: E-key open at the billing counter, stock/pricing
/// edits, POS sale with UPI + discount, receipt, bills &amp; shop (rename / save / new day / reset),
/// modal movement freeze, mobile touch layout prompt, and the world signboard.
/// Writes Docs/Phase3/phase3_playtest_results.txt and p3_*.png (1280x720).
/// </summary>
public class Phase3TestDriver : MonoBehaviour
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
        Debug.Log("PHASE3_TEST INFO " + msg);
        sb.AppendLine("INFO " + msg);
    }

    void Check(string name, bool ok, string detail)
    {
        if (ok) passCount++; else FailCount++;
        string line = (ok ? "PASS " : "FAIL ") + name + " | " + detail;
        Debug.Log("PHASE3_TEST " + line);
        sb.AppendLine(line);
    }

    static string V(Vector3 v) { return string.Format("({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z); }

    IEnumerator WaitSeconds(float s)
    {
        float t = 0f;
        int guard = 0;
        while (t < s && guard++ < 20000)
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
        catch (Exception e) { Debug.LogWarning("PHASE3_TEST SHOT_REQ_WARN " + e.Message); }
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
        Debug.Log("PHASE3_TEST SHOT " + line);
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

    string SignText(string id)
    {
        if (mgr == null || mgr.signs == null) return "";
        foreach (var s in mgr.signs)
            if (s != null && s.signId == id && s.label != null) return s.label.text;
        return "";
    }

    bool SignsShow(string shopName, out string detail)
    {
        string up = shopName.ToUpperInvariant();
        string hero = SignText("HeroSignboard");
        string show = SignText("ShowroomSign");
        string ware = SignText("WarehouseSign");
        bool ok = hero == up && show == up && ware.StartsWith(up) && ware.ToUpperInvariant().Contains("WAREHOUSE");
        detail = "hero=\"" + hero + "\" showroom=\"" + show + "\" warehouse=\"" + ware + "\"";
        return ok;
    }

    // ------------------------------------------------------------------ main
    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(outDir, "p3_*.png")) { try { File.Delete(f); } catch { } }
        }

        yield return null; yield return null; yield return null;

        pc = FindFirstObjectByType<PlayerController>();
        camRig = FindFirstObjectByType<ThirdPersonCamera>();
        am = FindFirstObjectByType<AreaManager>();
        hud = FindFirstObjectByType<GameHUD>();
        mgr = ShopManager.Instance != null ? ShopManager.Instance : FindFirstObjectByType<ShopManager>();
        ui = FindFirstObjectByType<ShopComputerUI>();
        mainCam = Camera.main;
        if (mainCam == null && camRig != null) mainCam = camRig.GetComponent<Camera>();
        if (mainCam == null) mainCam = FindFirstObjectByType<Camera>();
        if (hud != null) canvas = hud.GetComponent<Canvas>();

        Check("scene_refs",
            pc != null && camRig != null && am != null && hud != null && mgr != null && ui != null && mainCam != null && canvas != null && ui.IsBuilt,
            "pc=" + (pc != null) + " camRig=" + (camRig != null) + " areaMgr=" + (am != null) + " hud=" + (hud != null) +
            " shopMgr=" + (mgr != null) + " shopUi=" + (ui != null) + " built=" + (ui != null && ui.IsBuilt) +
            " mainCam=" + (mainCam != null) + " canvas=" + (canvas != null));
        if (pc == null || camRig == null || am == null || hud == null || mgr == null || ui == null || mainCam == null || canvas == null)
        {
            yield return Finish("missing scene references");
            yield break;
        }
        if (!ui.IsBuilt) { yield return null; yield return null; }
        if (!ui.IsBuilt) { yield return Finish("ShopComputerUI did not build"); yield break; }

        // deterministic fresh start
        SaveSystem.Delete();
        mgr.ResetSave();
        yield return null; yield return null;
        var st = mgr.State;

        // ============================================================ 1) pure logic
        bool signsDefault = SignsShow("Phone Shop Simulator", out string signDetail);
        Check("default_shop_name_and_signs",
            st.shopName == "Phone Shop Simulator" && ShopCatalog.DefaultShopName == "Phone Shop Simulator" &&
            mgr.signs != null && mgr.signs.Length == 3 && signsDefault && ui.HeaderShopText.text == "PHONE SHOP SIMULATOR",
            "shopName=\"" + st.shopName + "\" signs=" + (mgr.signs != null ? mgr.signs.Length : 0) + " " + signDetail + " header=\"" + ui.HeaderShopText.text + "\"");

        // catalog
        int phones = 0, accessories = 0; bool catalogOk = ShopCatalog.Products.Length == 17;
        var ids = new HashSet<string>();
        foreach (var p in ShopCatalog.Products)
        {
            if (p.IsPhone) phones++; else if (p.category == "Accessory") accessories++;
            if (!ids.Add(p.id)) catalogOk = false;
            if (!(p.cost > 0 && p.cost < p.mrp && p.defaultPrice >= p.cost && p.defaultPrice <= p.mrp && p.defaultStock > 0)) catalogOk = false;
            if (string.IsNullOrEmpty(p.brand) || string.IsNullOrEmpty(p.name) || string.IsNullOrEmpty(p.spec)) catalogOk = false;
        }
        Check("catalog_17_products", catalogOk && phones == 12 && accessories == 5 && ids.Count == 17,
            "count=" + ShopCatalog.Products.Length + " phones=" + phones + " accessories=" + accessories + " valid=" + catalogOk);

        // new game defaults
        bool stockDefaults = st.items.Count == 17;
        foreach (var p in ShopCatalog.Products)
        {
            var it = st.Item(p.id);
            if (it == null || it.stock != p.defaultStock || it.price != p.defaultPrice) stockDefaults = false;
        }
        Check("new_game_defaults",
            st.cash == 150000 && ShopCatalog.StartingCash == 150000 && st.day == 1 && st.bills.Count == 0 && st.nextInvoiceNo == 1 &&
            st.dailyExpense == 800 && ShopCatalog.GstPercent == 18 && ShopCatalog.MaxDiscountPct == 30 && stockDefaults,
            "cash=" + st.cash + " day=" + st.day + " items=" + st.items.Count + " bills=" + st.bills.Count + " stockDefaults=" + stockDefaults);

        // Indian money grouping
        bool moneyOk = Money.Group(1234567) == "12,34,567" && Money.Group(150000) == "1,50,000" && Money.Group(999) == "999" &&
                       Money.Group(12345) == "12,345" && Money.Group(-1500) == "-1,500" && Money.Format(150000) == Money.Symbol + "1,50,000";
        Check("money_grouping_indian", moneyOk,
            "1234567=" + Money.Group(1234567) + " 150000=" + Money.Group(150000) + " 999=" + Money.Group(999) + " -1500=" + Money.Group(-1500) + " fmt=" + Money.Format(150000));

        // pricing rules (cost <= price <= MRP)
        string err = "";
        bool pOk = mgr.SetPrice("vayu_x2", 15500, out err) && st.PriceOf("vayu_x2") == 15500;
        string eLow = "", eHigh = "", eUnknown = "";
        bool pLow = mgr.SetPrice("vayu_x2", 12499, out eLow);
        bool pHigh = mgr.SetPrice("vayu_x2", 16000, out eHigh);
        bool pUnk = mgr.SetPrice("no_such_phone", 5000, out eUnknown);
        mgr.SetPrice("vayu_x2", 15499, out err);
        Check("price_validation",
            pOk && !pLow && !pHigh && !pUnk && st.PriceOf("vayu_x2") == 15499 && eLow.Contains("below cost") && eHigh.Contains("above MRP"),
            "valid=" + pOk + " belowCost=" + pLow + " (" + eLow + ") aboveMrp=" + pHigh + " (" + eHigh + ") unknown=" + pUnk + " priceNow=" + st.PriceOf("vayu_x2"));

        // restock
        int cash0 = st.cash, stockGlass0 = st.StockOf("acc_glass"), paid = 0;
        bool rOk = mgr.Restock("acc_glass", 10, out paid, out err);
        bool afterStock = st.StockOf("acc_glass") == stockGlass0 + 10 && paid == 350 && st.cash == cash0 - 350;
        int cash1 = st.cash, kiranStock = st.StockOf("kiran_12_pro");
        int paid2 = 0; string eCash = "";
        bool rFail = mgr.Restock("kiran_12_pro", 100, out paid2, out eCash);
        bool insufficientOk = !rFail && st.cash == cash1 && st.StockOf("kiran_12_pro") == kiranStock && paid2 == 0 && eCash.Contains("Not enough cash");
        Check("restock", rOk && afterStock && insufficientOk,
            "paid=" + paid + " stock " + stockGlass0 + "->" + st.StockOf("acc_glass") + " cash=" + st.cash + " insufficientRejected=" + insufficientOk + " (" + eCash + ")");

        // cart operations + stock clamp
        var c = st;
        c.ClearCart();
        int a1 = c.AddToCart("nova_5g", 1);
        int a2 = c.AddToCart("nova_5g", 20);            // clamps to stock 12
        c.SetCartQty("nova_5g", 2);
        int sub = c.CartSubtotal;
        c.RemoveFromCart("nova_5g");
        c.AddToCart("acc_charger", 2);
        bool removed = c.CartQty("acc_charger") == 2 && c.CartQty("nova_5g") == 0;
        c.ClearCart();
        Check("cart_ops",
            a1 == 1 && a2 == 12 && sub == 2 * 12999 && removed && c.cart.Count == 0 && c.CartUnits == 0,
            "add1=" + a1 + " addClamped=" + a2 + " subtotal2=" + sub + " removedOk=" + removed + " cleared=" + (c.cart.Count == 0));

        // totals: discount, GST 18% inclusive (CGST 9 + SGST 9), profit, limits
        c.AddToCart("nova_5g", 1);
        c.AddToCart("acc_charger", 1);
        var t0 = c.CalcTotals(0);
        var t10 = c.CalcTotals(10);
        var tBad = c.CalcTotals(35);
        // stock-exceeded guard: put more in the cart than the shop has
        c.AddToCart("acc_glass", c.StockOf("acc_glass"));
        c.Item("acc_glass").stock = 5;
        var tStock = c.CalcTotals(0);
        c.Item("acc_glass").stock = stockGlass0 + 10;
        c.RemoveFromCart("acc_glass");
        var tEmpty = new ShopState().CalcTotals(0);
        bool totalsOk = t0.valid && t0.subtotal == 13648 && t0.discount == 0 && t0.grandTotal == 13648 && t0.gstIncluded == 2082 &&
                        t0.cgst == 1041 && t0.sgst == 1041 && t0.profit == 3468 && t0.units == 2 &&
                        t10.valid && t10.discount == 1365 && t10.grandTotal == 12283 && t10.gstIncluded == 1874 && t10.profit == 2103 &&
                        !tBad.valid && tBad.error.Contains("30%") && !tStock.valid && tStock.error.Contains("Not enough stock") && !tEmpty.valid;
        Check("totals_discount_gst_profit", totalsOk,
            "base=(" + t0.subtotal + "," + t0.gstIncluded + " gst " + t0.cgst + "+" + t0.sgst + ",profit " + t0.profit + ") " +
            "10%=(" + t10.discount + "," + t10.grandTotal + "," + t10.gstIncluded + ",profit " + t10.profit + ") " +
            "35%Err=\"" + tBad.error + "\" stockErr=\"" + tStock.error + "\" emptyErr=\"" + tEmpty.error + "\"");

        // checkout: stock deducted, cash added, invoice, stats, cart cleared, bill history
        int cashB = st.cash, novaB = st.StockOf("nova_5g"), chgB = st.StockOf("acc_charger");
        BillRecord bill1 = mgr.Checkout("Cash", 10, "Ravi Kumar", out err);
        bool bill1Ok = bill1 != null && bill1.invoiceCode == "INV-00001" && bill1.invoiceNo == 1 && bill1.day == 1 &&
                       bill1.customer == "Ravi Kumar" && bill1.paymentMode == "Cash" && bill1.discountPct == 10 &&
                       bill1.subtotal == 13648 && bill1.discount == 1365 && bill1.grandTotal == 12283 && bill1.gstIncluded == 1874 &&
                       bill1.profit == 2103 && bill1.itemCount == 2 && bill1.lines.Count == 2 && bill1.shopName == "Phone Shop Simulator" &&
                       bill1.lines[0].name == "Nova 5G" && bill1.lines[1].qty == 1 && bill1.lines[1].lineTotal == 649;
        bool statsOk = st.StockOf("nova_5g") == novaB - 1 && st.StockOf("acc_charger") == chgB - 1 && st.cash == cashB + 12283 &&
                       st.nextInvoiceNo == 2 && st.totalBills == 1 && st.totalRevenue == 12283 && st.totalProfit == 2103 && st.totalUnitsSold == 2 &&
                       st.cart.Count == 0 && st.bills.Count == 1 && st.bills[0] == bill1 && st.lastBill == bill1;
        Check("checkout_sale", bill1Ok && statsOk,
            "bill=" + (bill1 != null ? bill1.invoiceCode + " grand=" + bill1.grandTotal + " gst=" + bill1.gstIncluded + " profit=" + bill1.profit + " lines=" + bill1.lines.Count : "<null>") +
            " stock nova " + novaB + "->" + st.StockOf("nova_5g") + " charger " + chgB + "->" + st.StockOf("acc_charger") +
            " cash=" + st.cash + " nextInv=" + st.nextInvoiceNo + " statsOk=" + statsOk);

        // invalid checkouts must not change anything
        string e1 = "", e2 = "", e3 = "";
        BillRecord bEmpty = mgr.Checkout("Cash", 0, "", out e1);
        c.AddToCart("acc_cover", 1);
        int cashC = st.cash;
        BillRecord bPay = mgr.Checkout("Card", 0, "", out e2);
        BillRecord bDisc = mgr.Checkout("Cash", 40, "", out e3);
        c.ClearCart();
        Check("checkout_rejections", bEmpty == null && bPay == null && bDisc == null && st.cash == cashC && st.totalBills == 1,
            "empty=\"" + e1 + "\" badPay=\"" + e2 + "\" badDisc=\"" + e3 + "\"");

        // receipt text
        string receipt1 = ReceiptBuilder.Build(bill1);
        bool rcOk = receipt1.Contains("PHONE SHOP SIMULATOR") && receipt1.Contains("INV-00001") && receipt1.Contains("Ravi Kumar") &&
                    receipt1.Contains("Nova 5G") && receipt1.Contains("Volt 33W Charger") && receipt1.Contains("GST 18%") &&
                    receipt1.Contains("GRAND TOTAL") && receipt1.Contains(Money.Format(12283)) && receipt1.Contains("CGST") && receipt1.Contains("SGST");
        Check("receipt_text", rcOk, "len=" + receipt1.Length + " hasShop=" + receipt1.Contains("PHONE SHOP SIMULATOR") + " hasInvoice=" + receipt1.Contains("INV-00001") +
            " hasGst=" + receipt1.Contains("GST 18%") + " hasGrand=" + receipt1.Contains("GRAND TOTAL"));

        // save file + JSON round trip
        SaveData saved = SaveSystem.Load();
        ShopState reloaded = saved != null ? ShopState.FromSave(saved) : null;
        string json = SaveSystem.Exists ? File.ReadAllText(SaveSystem.SavePath) : "";
        bool rtOk = saved != null && reloaded != null && saved.version == SaveSystem.CurrentVersion && SaveSystem.CurrentVersion == 3 && json.Contains("Phone Shop Simulator") && json.Contains("INV-00001") &&
                    reloaded.shopName == st.shopName && reloaded.cash == st.cash && reloaded.day == st.day && reloaded.nextInvoiceNo == st.nextInvoiceNo &&
                    reloaded.totalBills == st.totalBills && reloaded.totalRevenue == st.totalRevenue && reloaded.totalProfit == st.totalProfit &&
                    reloaded.bills.Count == 1 && reloaded.bills[0].invoiceCode == "INV-00001" && reloaded.bills[0].lines.Count == 2 &&
                    reloaded.StockOf("nova_5g") == st.StockOf("nova_5g") && reloaded.PriceOf("vayu_x2") == 15499 && reloaded.items.Count == 17;
        Check("save_load_roundtrip", SaveSystem.Exists && SaveCountOk() && rtOk,
            "path=" + SaveSystem.SavePath + " exists=" + SaveSystem.Exists + " bytes=" + json.Length + " saves=" + mgr.SaveCount +
            " loaded=" + (saved != null) + " cash=" + (reloaded != null ? reloaded.cash : -1) + " bills=" + (reloaded != null ? reloaded.bills.Count : -1));

        // corrupted save is rejected safely
        string backup = json;
        File.WriteAllText(SaveSystem.SavePath, "{ this is not valid json");
        SaveData bad = SaveSystem.Load();
        File.WriteAllText(SaveSystem.SavePath, backup);
        Check("corrupt_save_rejected", bad == null && !string.IsNullOrEmpty(SaveSystem.LastError), "loadNull=" + (bad == null) + " err=\"" + SaveSystem.LastError + "\"");

        // new day charges daily expense
        st.ClearCart();
        int cashD = st.cash;
        int exp = mgr.NewDay();
        Check("new_day_expense", exp == 800 && st.day == 2 && st.cash == cashD - 800 && SaveSystem.Load().day == 2,
            "expense=" + exp + " day=" + st.day + " cash=" + st.cash);

        // ============================================================ 2) world zone + modal + UI flow
        pc.Teleport(new Vector3(-50.6f, 0.3f, -14.4f), 270f);
        camRig.SnapToYaw(270f);
        yield return WaitSeconds(0.7f);
        var compZone = am.ActivePromptZone;
        Check("shop_computer_zone_prompt",
            compZone != null && compZone.zoneId == "shop_computer" && compZone.action == "shop_computer" &&
            am.HasPrompt && am.PromptText == "Open Shop Computer" && am.ButtonText == "OPEN" && am.CurrentAreaTitle == "Phone Shop" &&
            hud.hintText.text.Contains("E") && hud.hintText.text.Contains("Open Shop Computer") && !ui.IsOpen,
            "zone=" + (compZone != null ? compZone.zoneId + "/" + compZone.action : "<none>") + " prompt=\"" + am.PromptText + "\" button=\"" + am.ButtonText +
            "\" title=" + am.CurrentAreaTitle + " hint=\"" + hud.hintText.text + "\"");

        int opens0 = ui.OpenCount, tp0 = am.TeleportCount;
        yield return PressKey(Key.E);
        yield return null;
        Check("e_key_opens_shop_computer",
            ui.IsOpen && ShopComputerUI.ModalOpen && ui.OpenCount == opens0 + 1 && tp0 == am.TeleportCount && ui.PanelRoot.gameObject.activeInHierarchy &&
            ui.ActiveTab == ShopComputerUI.ShopTab.Stock && ui.StockPage.activeSelf && !ui.BillingPage.activeSelf && !ui.BillsPage.activeSelf &&
            ui.PanelRoot.GetSiblingIndex() < hud.fadeImage.transform.GetSiblingIndex(),
            "open=" + ui.IsOpen + " modal=" + ShopComputerUI.ModalOpen + " opens=" + ui.OpenCount + " tab=" + ui.ActiveTab +
            " panelSibling=" + ui.PanelRoot.GetSiblingIndex() + " fadeSibling=" + hud.fadeImage.transform.GetSiblingIndex() + " tp=" + am.TeleportCount);

        // window fits inside the canvas (scaled for narrow/tall ratios)
        {
            // measure the window rect itself (CalculateRelativeRectTransformBounds would include the
            // masked scroll content, which intentionally extends below the window inside its viewport)
            Rect cr = ((RectTransform)canvas.transform).rect;
            var wc = new Vector3[4];
            ui.WindowRect.GetWorldCorners(wc);
            Vector3 wmin = new Vector3(float.MaxValue, float.MaxValue, 0f), wmax = new Vector3(float.MinValue, float.MinValue, 0f);
            for (int i = 0; i < 4; i++)
            {
                Vector3 lp = canvas.transform.InverseTransformPoint(wc[i]);
                wmin = Vector3.Min(wmin, lp); wmax = Vector3.Max(wmax, lp);
            }
            bool inside = wmin.x >= cr.xMin - 1f && wmax.x <= cr.xMax + 1f && wmin.y >= cr.yMin - 1f && wmax.y <= cr.yMax + 1f;
            Check("panel_fits_canvas", inside, "canvas=" + cr.width.ToString("F0") + "x" + cr.height.ToString("F0") +
                " window=" + (wmax.x - wmin.x).ToString("F0") + "x" + (wmax.y - wmin.y).ToString("F0") +
                " center=(" + ((wmin.x + wmax.x) * 0.5f).ToString("F0") + "," + ((wmin.y + wmax.y) * 0.5f).ToString("F0") + ")" +
                " inside=" + inside + " scale=" + ui.WindowRect.localScale.x.ToString("F3"));
        }

        // player cannot walk while the modal is open
        Vector3 fr0 = pc.Position;
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitSeconds(0.6f);
        pc.ClearSimulatedInput();
        yield return WaitSeconds(0.1f);
        float movedWhileOpen = Vector3.Distance(fr0, pc.Position);
        Check("modal_blocks_player_movement", movedWhileOpen < 0.03f, "moved=" + movedWhileOpen.ToString("F3") + "m pos=" + V(pc.Position));

        // E key must not re-trigger the zone while the panel is open
        yield return PressKey(Key.E);
        yield return null;
        Check("modal_blocks_e_key_interact", ui.IsOpen && ui.OpenCount == opens0 + 1 && am.TeleportCount == tp0,
            "open=" + ui.IsOpen + " opens=" + ui.OpenCount + " tp=" + am.TeleportCount);

        // ---- Stock & Pricing tab (17 rows)
        bool rowsOk = ui.StockPage.activeSelf && ui.GetPriceText("nova_5g") != null && ui.GetPriceText("nova_5g").text == Money.Format(12999) &&
                      ui.GetStockText("acc_glass").text == (stockGlass0 + 10) + " pcs" && ui.GetRestockButton("acc_glass") != null;
        Check("stock_tab_rows", rowsOk, "price[nova_5g]=" + (ui.GetPriceText("nova_5g") != null ? ui.GetPriceText("nova_5g").text : "<null>") +
            " stock[acc_glass]=" + (ui.GetStockText("acc_glass") != null ? ui.GetStockText("acc_glass").text : "<null>"));
        yield return TakeShot("p3_01_stock_panel.png");

        // price +/- through the real row buttons (vayu_x2: cost 12500, price 15499, MRP 15999)
        int priceStepsOk = 0;
        if (ui.GetPricePlusButton("vayu_x2") != null) { ui.GetPricePlusButton("vayu_x2").onClick.Invoke(); if (st.PriceOf("vayu_x2") == 15599) priceStepsOk++; }
        string uiPriceText1 = ui.GetPriceText("vayu_x2").text;
        string uiMargin1 = ui.GetMarginText("vayu_x2").text;
        if (ui.GetPriceMinusButton("vayu_x2") != null) { ui.GetPriceMinusButton("vayu_x2").onClick.Invoke(); ui.GetPriceMinusButton("vayu_x2").onClick.Invoke(); if (st.PriceOf("vayu_x2") == 15399) priceStepsOk++; }
        if (ui.GetPricePlusButton("vayu_x2") != null) { ui.GetPricePlusButton("vayu_x2").onClick.Invoke(); if (st.PriceOf("vayu_x2") == 15499) priceStepsOk++; }
        Check("price_buttons_ui", priceStepsOk == 3 && uiPriceText1 == Money.Format(15599) && uiMargin1.Contains(Money.Format(3099)) && ui.GetPriceText("vayu_x2").text == Money.Format(15499),
            "steps=" + priceStepsOk + "/3 plusText=" + uiPriceText1 + " marginAt15599=\"" + uiMargin1 + "\" now=" + ui.GetPriceText("vayu_x2").text);

        // + would exceed MRP on nova_5g (price == MRP 12999) -> rejected with message
        ui.GetPricePlusButton("nova_5g").onClick.Invoke();
        Check("price_above_mrp_ui_rejected", st.PriceOf("nova_5g") == 12999 && ui.LastMessageIsError && ui.LastMessage.Contains("above MRP") && ui.GetPriceText("nova_5g").text == Money.Format(12999),
            "price=" + st.PriceOf("nova_5g") + " err=" + ui.LastMessageIsError + " msg=\"" + ui.LastMessage + "\"");

        // restock +10 through the real button
        int cashR = st.cash, glassBefore = st.StockOf("acc_glass");
        ui.GetRestockButton("acc_glass").onClick.Invoke();
        Check("restock_button_ui", st.StockOf("acc_glass") == glassBefore + 10 && st.cash == cashR - 350 &&
            ui.GetStockText("acc_glass").text == (glassBefore + 10) + " pcs" && !ui.LastMessageIsError && ui.LastMessage.Contains("Restocked"),
            "stock " + glassBefore + "->" + st.StockOf("acc_glass") + " cash=" + st.cash + " text=" + ui.GetStockText("acc_glass").text + " msg=\"" + ui.LastMessage + "\"");

        // ---- Billing / POS tab
        ui.TabBillingButton.onClick.Invoke();
        yield return null;
        Check("billing_tab_switch", ui.ActiveTab == ShopComputerUI.ShopTab.Billing && ui.BillingPage.activeSelf && !ui.StockPage.activeSelf && !ui.BillsPage.activeSelf,
            "tab=" + ui.ActiveTab + " billingActive=" + ui.BillingPage.activeSelf);

        ui.GetAddButton("vayu_x2").onClick.Invoke();
        ui.GetAddButton("vayu_x2").onClick.Invoke();
        ui.GetAddButton("acc_charger").onClick.Invoke();
        yield return null;
        bool cartOk = st.CartQty("vayu_x2") == 2 && st.CartQty("acc_charger") == 1 && st.CartUnits == 3 &&
                      ui.GetCartPlusButton("vayu_x2") != null && ui.GetCartRemoveButton("vayu_x2") != null;

        // cart +/- and remove through row buttons
        ui.GetCartPlusButton("vayu_x2").onClick.Invoke();         // 3
        int qPlus = st.CartQty("vayu_x2");
        ui.GetCartMinusButton("vayu_x2").onClick.Invoke();        // 2
        int qMinus = st.CartQty("vayu_x2");
        ui.GetCartRemoveButton("acc_charger").onClick.Invoke();   // remove charger
        bool removedCharger = st.CartQty("acc_charger") == 0 && st.CartQty("vayu_x2") == 2;
        ui.GetAddButton("acc_charger").onClick.Invoke();          // add it back
        yield return null;
        Check("cart_buttons_ui", cartOk && qPlus == 3 && qMinus == 2 && removedCharger && st.CartQty("acc_charger") == 1 && st.cart.Count == 2,
            "initial=" + cartOk + " plus=" + qPlus + " minus=" + qMinus + " removeOk=" + removedCharger + " lines=" + st.cart.Count);

        // totals on screen: 2 x 15499 + 649 = 31647, GST included 4828
        bool tot0Ok = ui.SubtotalText.text == Money.Format(31647) && ui.GrandTotalText.text == Money.Format(31647) &&
                      ui.GstText.text == Money.Format(4828) && ui.DiscountValueText.text == Money.Format(0);
        // discount +/-: 5% -> 30% clamp -> back to 5%
        ui.DiscountPlusButton.onClick.Invoke();
        yield return null;
        bool d5 = ui.DiscountPct == 5 && ui.DiscountValueText.text == "-" + Money.Format(1582) && ui.GrandTotalText.text == Money.Format(30065);
        for (int i = 0; i < 6; i++) ui.DiscountPlusButton.onClick.Invoke();   // clamps at 30%
        int dMax = ui.DiscountPct;
        for (int i = 0; i < 5; i++) ui.DiscountMinusButton.onClick.Invoke();  // 30 -> 5
        yield return null;
        Check("totals_and_discount_ui", tot0Ok && d5 && dMax == 30 && ui.DiscountPct == 5 && ui.GrandTotalText.text == Money.Format(30065) &&
            ui.DiscountValueText.text == "-" + Money.Format(1582) && ui.GstText.text == Money.Format(4586),
            "totals0=" + tot0Ok + " d5=" + d5 + " max=" + dMax + " now=" + ui.DiscountPct + "% disc=" + ui.DiscountValueText.text +
            " gst=" + ui.GstText.text + " grand=" + ui.GrandTotalText.text);

        // payment mode + customer name
        ui.UpiButton.onClick.Invoke();
        ui.CustomerInput.text = "Anita Sharma";
        yield return null;
        Check("payment_and_customer_ui", ui.PaymentMode == "UPI" && ui.CustomerInput.text == "Anita Sharma" && ui.CashButton != null && ui.UpiButton != null,
            "payment=" + ui.PaymentMode + " customer=\"" + ui.CustomerInput.text + "\"");
        yield return TakeShot("p3_02_billing_cart.png");

        // complete the sale through the real button
        int cashS = st.cash, vayuS = st.StockOf("vayu_x2"), chgS = st.StockOf("acc_charger"), invBefore = st.totalBills;
        ui.CompleteSaleButton.onClick.Invoke();
        yield return null;
        yield return null;
        BillRecord bill2 = st.bills.Count > 0 ? st.bills[0] : null;
        string receipt2 = ui.ReceiptText.text;
        bool saleOk = bill2 != null && bill2.invoiceCode == "INV-00002" && bill2.invoiceNo == 2 && bill2.day == 2 && bill2.customer == "Anita Sharma" &&
                      bill2.paymentMode == "UPI" && bill2.discountPct == 5 && bill2.subtotal == 31647 && bill2.discount == 1582 &&
                      bill2.grandTotal == 30065 && bill2.gstIncluded == 4586 && bill2.profit == 4685 && bill2.itemCount == 3 && bill2.lines.Count == 2;
        bool stateOk = st.totalBills == invBefore + 1 && st.bills.Count == 2 && st.cash == cashS + 30065 &&
                       st.StockOf("vayu_x2") == vayuS - 2 && st.StockOf("acc_charger") == chgS - 1 && st.cart.Count == 0 &&
                       st.totalRevenue == 12283 + 30065 && st.nextInvoiceNo == 3;
        bool uiOk = ui.ActiveTab == ShopComputerUI.ShopTab.Bills && ui.BillsPage.activeSelf && ui.BillRowCount == 2 &&
                    ui.DiscountPct == 0 && ui.CustomerInput.text == "" && ui.CompletedSales >= 2 && ui.SelectedBillIndex == 0 &&
                    receipt2.Contains("PHONE SHOP SIMULATOR") && receipt2.Contains("INV-00002") && receipt2.Contains("Anita Sharma") &&
                    receipt2.Contains("UPI") && receipt2.Contains("Vayu X2") && receipt2.Contains("Volt 33W Charger") &&
                    receipt2.Contains("GST 18%") && receipt2.Contains("GRAND TOTAL") && receipt2.Contains(Money.Format(30065));
        Check("complete_sale_ui", saleOk && stateOk && uiOk,
            "bill=" + (bill2 != null ? bill2.invoiceCode + " day=" + bill2.day + " grand=" + bill2.grandTotal + " gst=" + bill2.gstIncluded + " profit=" + bill2.profit : "<null>") +
            " cash=" + st.cash + " stock vayu " + vayuS + "->" + st.StockOf("vayu_x2") + " chg " + chgS + "->" + st.StockOf("acc_charger") +
            " tab=" + ui.ActiveTab + " rows=" + ui.BillRowCount + " receiptOk=" + (receipt2.Contains("INV-00002") && receipt2.Contains("Anita Sharma")));
        yield return TakeShot("p3_03_receipt.png");

        // bill history row click selects the older bill and shows its receipt
        var oldRow = ui.GetBillRowButton(1);
        if (oldRow != null) oldRow.onClick.Invoke();
        yield return null;
        Check("bill_history_select", ui.SelectedBillIndex == 1 && ui.ReceiptText.text.Contains("INV-00001") && ui.ReceiptText.text.Contains("Ravi Kumar"),
            "selected=" + ui.SelectedBillIndex + " receiptHasInv1=" + ui.ReceiptText.text.Contains("INV-00001"));
        if (ui.GetBillRowButton(0) != null) ui.GetBillRowButton(0).onClick.Invoke();

        // ---- rename from Bills & Shop tab -> signs, header, save
        ui.ShopNameInput.text = "Sharma Mobile Hub";
        ui.RenameButton.onClick.Invoke();
        yield return null;
        bool signsRenamed = SignsShow("Sharma Mobile Hub", out string signDetail2);
        SaveData sv1 = SaveSystem.Load();
        Check("rename_updates_everything",
            st.shopName == "Sharma Mobile Hub" && signsRenamed && ui.HeaderShopText.text == "SHARMA MOBILE HUB" &&
            !ui.LastMessageIsError && sv1 != null && sv1.shopName == "Sharma Mobile Hub" && File.ReadAllText(SaveSystem.SavePath).Contains("Sharma Mobile Hub"),
            "name=\"" + st.shopName + "\" header=\"" + ui.HeaderShopText.text + "\" " + signDetail2 + " savedName=\"" + (sv1 != null ? sv1.shopName : "<null>") + "\"");

        ui.ShopNameInput.text = "AB";
        ui.RenameButton.onClick.Invoke();
        yield return null;
        bool shortRejected = st.shopName == "Sharma Mobile Hub" && ui.LastMessageIsError && ui.LastMessage.Contains("at least 3");
        // the input box itself caps typing at 28 chars (characterLimit); lift it for one click to exercise
        // the manager-side >28 rejection path through the real RENAME button
        int savedLimit = ui.ShopNameInput.characterLimit;
        bool limitOk = savedLimit == 28;
        ui.ShopNameInput.characterLimit = 0;
        ui.ShopNameInput.text = new string('A', 30);
        ui.RenameButton.onClick.Invoke();
        yield return null;
        bool longRejected = st.shopName == "Sharma Mobile Hub" && ui.LastMessageIsError && ui.LastMessage.Contains("28");
        ui.ShopNameInput.characterLimit = savedLimit;
        Check("rename_validation_ui", shortRejected && longRejected && limitOk, "shortRejected=" + shortRejected + " longRejected=" + longRejected +
            " inputLimit=" + savedLimit + " name=\"" + st.shopName + "\"");

        ui.ShopNameInput.text = "Phone Shop Simulator";
        ui.RenameButton.onClick.Invoke();
        yield return null;
        bool signsBack = SignsShow("Phone Shop Simulator", out string signDetail3);
        Check("rename_back_to_default", st.shopName == "Phone Shop Simulator" && signsBack && ui.HeaderShopText.text == "PHONE SHOP SIMULATOR",
            "name=\"" + st.shopName + "\" " + signDetail3);

        // save button / new day button / reset button
        int scBefore = mgr.SaveCount;
        ui.SaveButton.onClick.Invoke();
        yield return null;
        Check("save_button_ui", mgr.SaveCount == scBefore + 1 && !ui.LastMessageIsError && ui.LastMessage.Contains("Game saved"),
            "saves " + scBefore + "->" + mgr.SaveCount + " msg=\"" + ui.LastMessage + "\"");

        int dayB = st.day, cashN = st.cash;
        ui.NewDayButton.onClick.Invoke();
        yield return null;
        Check("new_day_button_ui", st.day == dayB + 1 && st.cash == cashN - 800 && SaveSystem.Load().day == dayB + 1 && !ui.LastMessageIsError,
            "day " + dayB + "->" + st.day + " cash=" + st.cash + " savedDay=" + SaveSystem.Load().day + " msg=\"" + ui.LastMessage + "\"");

        ui.ResetButton.onClick.Invoke();
        yield return null;
        st = mgr.State;   // ResetSave replaces the state object
        SaveData svR = SaveSystem.Load();
        ShopState fresh = svR != null ? ShopState.FromSave(svR) : null;
        bool signsReset = SignsShow("Phone Shop Simulator", out string signDetail4);
        Check("reset_save_ui",
            st.shopName == "Phone Shop Simulator" && st.cash == 150000 && st.day == 1 && st.bills.Count == 0 && st.nextInvoiceNo == 1 &&
            st.totalRevenue == 0 && st.totalProfit == 0 && st.StockOf("vayu_x2") == 8 && st.PriceOf("vayu_x2") == 15499 &&
            ui.HeaderShopText.text == "PHONE SHOP SIMULATOR" && signsReset && ui.GetPriceText("vayu_x2").text == Money.Format(15499) &&
            ui.GetStockText("acc_glass").text == "60 pcs" && ui.BillRowCount == 0 && svR != null && fresh != null && fresh.cash == 150000 && fresh.bills.Count == 0,
            "cash=" + st.cash + " day=" + st.day + " bills=" + st.bills.Count + " vayuStock=" + st.StockOf("vayu_x2") + " " + signDetail4 + " uiRows=" + ui.BillRowCount);

        // ---- close with ESC, reopen with E, close with X
        yield return PressKey(Key.Escape);
        yield return null;
        Check("escape_closes_panel", !ui.IsOpen && !ShopComputerUI.ModalOpen && !ui.PanelRoot.gameObject.activeSelf,
            "open=" + ui.IsOpen + " modal=" + ShopComputerUI.ModalOpen + " active=" + ui.PanelRoot.gameObject.activeSelf);

        int opens1 = ui.OpenCount;
        yield return PressKey(Key.E);
        yield return null;
        bool reopened = ui.IsOpen && ShopComputerUI.ModalOpen && ui.OpenCount == opens1 + 1;
        ui.CloseButton.onClick.Invoke();
        yield return null;
        Check("x_button_closes_panel", reopened && !ui.IsOpen && !ShopComputerUI.ModalOpen && !ui.PanelRoot.gameObject.activeSelf,
            "reopened=" + reopened + " openAfterX=" + ui.IsOpen);

        // player can walk again after closing (wait until actually moved, slow first frames can cap deltaTime)
        Vector3 mv0 = pc.Position;
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        float mvT = 0f;
        while (Vector3.Distance(mv0, pc.Position) < 0.35f && mvT < 2.5f) { mvT += Time.unscaledDeltaTime; yield return null; }
        pc.ClearSimulatedInput();
        yield return WaitSeconds(0.15f);
        float movedAfterClose = Vector3.Distance(mv0, pc.Position);
        Check("movement_resumes_after_close", movedAfterClose > 0.15f, "moved=" + movedAfterClose.ToString("F2") + "m pos=" + V(pc.Position) + " after=" + mvT.ToString("F2") + "s");

        // ---- mobile touch layout at the counter: prompt pill + orange OPEN button opens the panel
        pc.Teleport(new Vector3(-50.6f, 0.3f, -14.4f), 270f);
        camRig.SnapToYaw(270f);
        yield return WaitSeconds(0.6f);
        hud.SetTouchLayout(true);
        float tpWait = 0f;
        while ((hud.interactGroup == null || hud.interactGroup.alpha < 0.9f) && tpWait < 3.0f) { tpWait += Time.unscaledDeltaTime; yield return null; }
        yield return null;
        Check("touch_prompt_shop_computer",
            hud.TouchControlsActive && hud.JoystickActive && hud.InteractUIActive && hud.interactGroup.alpha > 0.85f &&
            hud.promptText.text == "Open Shop Computer" && hud.buttonLabel.text == "OPEN" && hud.hintText.text == GameHUD.HintTouch,
            "alpha=" + hud.interactGroup.alpha.ToString("F2") + " prompt=\"" + hud.promptText.text + "\" button=\"" + hud.buttonLabel.text + "\" hint=\"" + hud.hintText.text + "\"");
        yield return TakeShot("p3_05_touch_prompt.png");

        int opens2 = ui.OpenCount;
        hud.interactButton.onClick.Invoke();
        yield return null;
        yield return WaitSeconds(0.15f);
        bool touchOpened = ui.IsOpen && ShopComputerUI.ModalOpen && ui.OpenCount == opens2 + 1;
        hud.interactButton.onClick.Invoke();   // blocked while modal is open
        yield return null;
        Check("touch_open_button_opens_panel", touchOpened && ui.IsOpen && ui.OpenCount == opens2 + 1,
            "opened=" + touchOpened + " opens=" + ui.OpenCount + " modal=" + ShopComputerUI.ModalOpen);
        ui.CloseButton.onClick.Invoke();
        yield return null;
        hud.SetTouchLayout(false);
        yield return null;

        // ============================================================ 3) world signboard (fresh default shop)
        pc.Teleport(new Vector3(-45f, 0.28f, 4.5f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.9f);
        Text heroLabel = null;
        foreach (var s in mgr.signs) if (s != null && s.signId == "HeroSignboard") heroLabel = s.label;
        Vector3 vp = heroLabel != null ? mainCam.WorldToViewportPoint(heroLabel.transform.position) : new Vector3(-1f, -1f, -1f);
        bool signOnScreen = heroLabel != null && heroLabel.IsActive() && vp.z > 0f && vp.x > 0.03f && vp.x < 0.97f && vp.y > 0.05f && vp.y < 0.97f;
        GameObject heroGo = GameObject.Find("WorldSign_Hero");
        GameObject showGo = GameObject.Find("WorldSign_Showroom");
        GameObject wareGo = GameObject.Find("WorldSign_Warehouse");
        Check("world_signs_in_scene_and_visible",
            signOnScreen && heroGo != null && showGo != null && wareGo != null && heroLabel.text == "PHONE SHOP SIMULATOR" &&
            heroGo.GetComponent<Canvas>() != null && heroGo.GetComponent<Canvas>().renderMode == RenderMode.WorldSpace &&
            Mathf.Abs(heroGo.transform.position.x + 45f) < 0.3f && Mathf.Abs(heroGo.transform.position.y - 4.09f) < 0.3f,
            "heroViewport=(" + vp.x.ToString("F2") + "," + vp.y.ToString("F2") + "," + vp.z.ToString("F1") + ") text=\"" + heroLabel.text + "\" heroPos=" + V(heroGo.transform.position));
        yield return TakeShot("p3_04_world_sign.png");

        // leave no save behind so the first real launch starts a brand-new shop (same state as the UI shows)
        SaveSystem.Delete();
        Note("save file removed after tests; state remains fresh reset shop");

        // ---------------- final summary
        float minWorld = 1f; int minColors = int.MaxValue;
        for (int i = 0; i < shotNonBg.Count; i++) { if (shotNonBg[i] < minWorld) minWorld = shotNonBg[i]; if (shotColors[i] < minColors) minColors = shotColors[i]; }
        Check("screenshots_render_world_and_ui", shotLog.Count >= 5 && minWorld >= 0.20f && minColors >= 24,
            "shots=" + shotLog.Count + " minWorldPx=" + minWorld.ToString("P0") + " minColors=" + minColors);

        yield return Finish(null);
    }

    bool SaveCountOk() { return mgr.SaveCount > 0; }

    IEnumerator Finish(string fatal)
    {
        if (fatal != null) Check("fatal", false, fatal);
        string summary = "PHASE3_TEST_SUMMARY pass=" + passCount + " fail=" + FailCount + " shots=" + shotLog.Count;
        Debug.Log(summary);
        sb.AppendLine(summary);
        sb.AppendLine("DONE");
        try
        {
            if (!string.IsNullOrEmpty(outDir))
                File.WriteAllText(Path.Combine(outDir, "phase3_playtest_results.txt"), sb.ToString());
        }
        catch (Exception e) { Debug.LogWarning("PHASE3_TEST write results failed: " + e.Message); }
        yield return null;
        IsFinished = true;
    }
}
