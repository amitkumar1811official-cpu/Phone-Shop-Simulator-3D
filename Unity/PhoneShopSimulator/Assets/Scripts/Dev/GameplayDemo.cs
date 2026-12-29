#if UNITY_STANDALONE_WIN || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

/// <summary>
/// Dev-only gameplay demo driver (showcase recording of the REAL build). Dormant in normal play:
///   PhoneShopSimulator.exe -demoplay [-demowait "C:\path\go.flag"] [-demoout "C:\path\events.txt"] -logFile demo.log
/// Resets to a fresh shop, waits idle at the Bazaar spawn until the go-flag file exists, then plays a short
/// scripted tour using the real systems (simulated movement input, queued Input System key taps for E / ESC / M,
/// real UI button callbacks): street look-peek, walk to the door, E to enter, walk inside, Shop Computer
/// (Stock tab -> Billing/POS cart + discount + UPI + complete sale -> receipt), serve Rohan at the counter
/// (bargain 8% -> 5%, deal done, sale toast), Town Map (M) and the closing street shot. Every beat is logged as
///   DEMO_EVENT t=<sec> wall=<HH:mm:ss.fff> label=<name> ...
/// so an external recorder (ffmpeg gdigrab) can be cut and captioned. The save file is removed at the end so
/// the next normal launch starts with a fresh shop. Nothing here runs unless -demoplay is passed.
/// </summary>
public static class GameplayDemo
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        string[] args = Environment.GetCommandLineArgs();
        bool demo = false;
        string waitFile = null, outFile = null;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "-demoplay") demo = true;
            else if (args[i] == "-demowait" && i + 1 < args.Length) waitFile = args[i + 1];
            else if (args[i] == "-demoout" && i + 1 < args.Length) outFile = args[i + 1];
        }
        if (!demo) return;
        var go = new GameObject("GameplayDemo");
        UnityEngine.Object.DontDestroyOnLoad(go);
        var runner = go.AddComponent<GameplayDemoRunner>();
        runner.waitFile = waitFile;
        runner.outFile = outFile;
    }
}

public class GameplayDemoRunner : MonoBehaviour
{
    public string waitFile;
    public string outFile;

    PlayerController pc;
    ThirdPersonCamera camRig;
    AreaManager am;
    GameHUD hud;
    MapUI map;
    ShopComputerUI ui;
    BargainUI bargain;
    ShopManager mgr;
    DayNightWeather env;
    CustomerDirector director;

    CustomerAgent rohan;
    bool rohanAtFront;

    float t0;
    bool started;
    readonly List<string> lines = new List<string>();

    static readonly Vector3 SpawnSpot = new Vector3(-41f, 0.28f, -3.6f);
    static readonly Vector3 CompSpot = new Vector3(-50.6f, 0.3f, -14.4f);
    static readonly Vector3 ServeSpot = new Vector3(-50.2f, 0.3f, -15.6f);

    // ------------------------------------------------------------------ helpers
    static T FindAny<T>() where T : UnityEngine.Object
    {
        return FindFirstObjectByType<T>(FindObjectsInactive.Include);
    }

    static string Fmt(Vector3 v)
    {
        return string.Format(CultureInfo.InvariantCulture, "({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z);
    }

    static string F2(float f) { return f.ToString("F2", CultureInfo.InvariantCulture); }

    void Ev(string label, string extra = "")
    {
        float t = started ? Time.unscaledTime - t0 : -1f;
        string line = string.Format(CultureInfo.InvariantCulture, "DEMO_EVENT t={0:F2} wall={1} label={2}{3}",
            t, DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture), label,
            string.IsNullOrEmpty(extra) ? "" : " " + extra);
        lines.Add(line);
        Debug.Log(line);
        try { if (!string.IsNullOrEmpty(outFile)) File.AppendAllText(outFile, line + "\n"); } catch { }
    }

    IEnumerator Wait(float s)
    {
        float t = 0f;
        int guard = 0;
        while (t < s && guard++ < 300000) { t += Time.unscaledDeltaTime; yield return null; }
    }

    IEnumerator WaitUntil(Func<bool> cond, float timeout)
    {
        float t = 0f;
        while (!cond() && t < timeout) { t += Time.unscaledDeltaTime; yield return null; }
    }

    IEnumerator PressKey(Key key)
    {
        // real Input System key tap (same pattern the phase test drivers use)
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

    /// <summary>Walks Rohan (nova 5G, UPI) in from the street at 8x while the shop computer is open, then
    /// drops back to real-time speed the moment he reaches the counter so his patience clock is not burned.</summary>
    IEnumerator SpawnRohan()
    {
        if (director == null || mgr == null || mgr.State == null) yield break;
        var def = CustomerCatalog.Find("rohan");
        if (def == null) { Debug.LogWarning("DEMO_ROHAN missing def"); yield break; }
        var req = new CustomerRequest { def = def, paymentMode = "UPI" };
        req.lines.Add(new CartLine { id = "nova_5g", qty = 1 });
        CustomerCatalog.Recalculate(req, mgr.State);
        director.simSpeed = 8f;
        rohan = director.SpawnAgent(def, req);
        if (rohan != null) rohan.BrowseTarget = 1;
        float w = 0f;
        while (rohan != null && !rohan.IsFrontWaiting && w < 25f) { w += Time.unscaledDeltaTime; yield return null; }
        director.simSpeed = 1f;
        rohanAtFront = rohan != null && rohan.IsFrontWaiting;
        Ev("rohan_front", "atFront=" + rohanAtFront + " waited=" + F2(w) + " ask=" + req.currentAskPct + " min=" + req.minAcceptPct +
                          " phase=" + (rohan != null ? rohan.Phase.ToString() : "null"));
    }

    // ------------------------------------------------------------------ main
    void Start() { StartCoroutine(Run()); }

    IEnumerator Run()
    {
        yield return null; yield return null; yield return null;

        pc = FindAny<PlayerController>();
        camRig = FindAny<ThirdPersonCamera>();
        am = FindAny<AreaManager>();
        hud = FindAny<GameHUD>();
        map = FindAny<MapUI>();
        ui = FindAny<ShopComputerUI>();
        bargain = FindAny<BargainUI>();
        mgr = ShopManager.Instance != null ? ShopManager.Instance : FindAny<ShopManager>();
        env = DayNightWeather.Instance != null ? DayNightWeather.Instance : FindAny<DayNightWeather>();
        director = CustomerDirector.Instance != null ? CustomerDirector.Instance : FindAny<CustomerDirector>();
        if (pc == null || camRig == null || am == null || hud == null || map == null || ui == null || bargain == null || mgr == null)
        {
            Debug.LogError("DEMO_ABORT missing scene references pc=" + (pc != null) + " cam=" + (camRig != null) + " am=" + (am != null) +
                           " hud=" + (hud != null) + " map=" + (map != null) + " ui=" + (ui != null) + " bargain=" + (bargain != null) + " mgr=" + (mgr != null));
            Application.Quit(2);
            yield break;
        }
        for (int i = 0; i < 30 && (!map.IsBuilt || !bargain.IsBuilt || !ui.IsBuilt); i++) yield return null;

        // fresh, deterministic state: new shop (day 1, 08:00 Sunny), no customers, frozen clock/weather
        SaveSystem.Delete();
        mgr.ResetSave();
        yield return null; yield return null;
        if (env != null) { env.autoAdvance = false; env.autoWeather = false; }
        if (director != null) { director.autoSpawn = false; director.simSpeed = 1f; director.ClearAllCustomers(); }
        hud.SetTouchLayout(false);
        pc.ClearSimulatedInput();
        pc.Teleport(SpawnSpot, 180f);
        camRig.SnapToYaw(180f);
        yield return Wait(0.6f);

        // wait for the external recorder: touch "<waitFile>.ready", then idle until the go flag exists
        if (!string.IsNullOrEmpty(waitFile))
        {
            try { File.WriteAllText(waitFile + ".ready", DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture)); } catch { }
            Debug.Log("DEMO_READY");
            float waited = 0f;
            while (!File.Exists(waitFile) && waited < 180f) { waited += Time.unscaledDeltaTime; yield return null; }
        }

        t0 = Time.unscaledTime;
        started = true;
        Ev("go", "pos=" + Fmt(pc.Position) + " yaw=" + pc.Yaw.ToString("F0", CultureInfo.InvariantCulture) + " area=" + am.CurrentAreaTitle +
                 " clock=\"" + (hud.clockText != null ? hud.clockText.text : "") + "\"");

        // ============================================================ 1) Bazaar street: look around, walk to the door, E to enter
        Ev("street_look");
        for (int i = 0; i < 32; i++)
        {
            camRig.AddOrbit(new Vector2(14f, 0.22f));
            yield return null;
        }
        yield return Wait(1.95f);   // look-peek holds ~1.1s then eases back behind the player

        Ev("street_walk");
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitUntil(() => am.HasPrompt && am.PromptText == "Enter Phone Shop", 5f);
        if (am.HasPrompt && am.PromptText == "Enter Phone Shop") yield return Wait(0.16f);
        pc.ClearSimulatedInput();
        yield return Wait(0.65f);
        Ev("door_prompt", "pos=" + Fmt(pc.Position) + " has=" + am.HasPrompt + " prompt=\"" + am.PromptText + "\" area=" + am.CurrentAreaTitle);
        yield return Wait(0.5f);

        Ev("door_press_e");
        int tpBefore = am.TeleportCount;
        yield return PressKey(Key.E);
        yield return WaitUntil(() => am.TeleportCount > tpBefore, 1.5f);
        if (am.TeleportCount == tpBefore) { am.Interact(); yield return WaitUntil(() => am.TeleportCount > tpBefore, 2f); }
        yield return WaitUntil(() => !am.IsTransitioning, 3.5f);
        yield return Wait(0.45f);
        Ev("shop_entered", "area=" + am.CurrentAreaTitle + " pos=" + Fmt(pc.Position) + " prompt=\"" + am.PromptText + "\"");

        // ============================================================ 2) inside the showroom: real walk down the aisle
        Ev("showroom_walk");
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return Wait(1.15f);
        pc.ClearSimulatedInput();
        yield return Wait(0.55f);
        Ev("showroom_stop", "pos=" + Fmt(pc.Position) + " area=" + am.CurrentAreaTitle + " prompt=\"" + (am.HasPrompt ? am.PromptText : "") + "\"");
        yield return Wait(0.2f);

        // ============================================================ 3) Shop Computer (cut to the billing counter):
        //    Stock tab -> Billing/POS sale -> receipt. Rohan walks in from the street meanwhile.
        pc.Teleport(CompSpot, 270f);
        camRig.SnapToYaw(270f);
        StartCoroutine(SpawnRohan());
        yield return Wait(0.95f);
        Ev("computer_prompt", "has=" + am.HasPrompt + " prompt=\"" + am.PromptText + "\" pos=" + Fmt(pc.Position));
        yield return Wait(0.45f);

        Ev("computer_press_e");
        yield return PressKey(Key.E);
        yield return WaitUntil(() => ui.IsOpen, 1.2f);
        if (!ui.IsOpen) ui.Open();
        yield return Wait(2.2f);
        Ev("computer_open", "tab=" + ui.ActiveTab + " open=" + ui.IsOpen);

        ui.TabBillingButton.onClick.Invoke();
        yield return Wait(1.2f);
        Ev("billing_tab", "tab=" + ui.ActiveTab);

        if (ui.GetAddButton("vayu_x2") != null) ui.GetAddButton("vayu_x2").onClick.Invoke();
        yield return Wait(0.75f);
        if (ui.GetAddButton("acc_charger") != null) ui.GetAddButton("acc_charger").onClick.Invoke();
        yield return Wait(0.8f);
        Ev("cart_items", "rows=" + mgr.State.cart.Count + " units=" + mgr.State.CartUnits);

        ui.DiscountPlusButton.onClick.Invoke();
        yield return Wait(0.8f);
        ui.UpiButton.onClick.Invoke();
        yield return Wait(0.45f);
        ui.CustomerInput.text = "Anita Sharma";
        yield return Wait(1.5f);
        Ev("cart_ready", "grand=" + (ui.GrandTotalText != null ? ui.GrandTotalText.text : "?") + " payment=" + ui.PaymentMode +
                         " discount=" + ui.DiscountPct + " customer=\"" + ui.CustomerInput.text + "\"");

        ui.CompleteSaleButton.onClick.Invoke();
        yield return WaitUntil(() => ui.ActiveTab == ShopComputerUI.ShopTab.Bills, 2.0f);
        yield return Wait(0.3f);
        Ev("sale_done", "tab=" + ui.ActiveTab + " bills=" + mgr.State.bills.Count +
                        " invoice=" + (mgr.State.lastBill != null ? mgr.State.lastBill.invoiceCode : "?") +
                        " grand=" + (mgr.State.lastBill != null ? mgr.State.lastBill.grandTotal : 0));
        yield return Wait(3.3f);   // receipt + bill saved message stays readable

        // make sure Rohan reached the counter before cutting to him (the receipt stays on screen meanwhile)
        if (director != null)
        {
            yield return WaitUntil(() => director.FrontWaitingCustomer != null, 20f);
            director.simSpeed = 1f;
        }
        Ev("front_customer", "waiting=" + (director != null && director.FrontWaitingCustomer != null) + " rohanAtFront=" + rohanAtFront +
                             " simSpeed=" + (director != null ? director.simSpeed : 0f));
        yield return Wait(0.35f);

        Ev("computer_close");
        yield return PressKey(Key.Escape);
        yield return WaitUntil(() => !ui.IsOpen, 1.0f);
        if (ui.IsOpen) ui.Close();
        yield return Wait(0.5f);

        // ============================================================ 4) counter: serve Rohan, bargain, close the deal
        pc.Teleport(ServeSpot, 270f);
        camRig.SnapToYaw(270f);
        yield return Wait(1.05f);
        Ev("serve_prompt", "has=" + am.HasPrompt + " prompt=\"" + am.PromptText + "\"");
        yield return Wait(0.75f);

        Ev("serve_press_e");
        yield return PressKey(Key.E);
        yield return WaitUntil(() => bargain.IsOpen, 1.2f);
        if (!bargain.IsOpen) { am.Interact(); yield return WaitUntil(() => bargain.IsOpen, 1.0f); }
        yield return Wait(2.6f);
        Ev("bargain_open", "open=" + bargain.IsOpen + " offer=" + bargain.OfferPct +
                           " ask=" + (bargain.ActiveRequest != null ? bargain.ActiveRequest.currentAskPct : -1) +
                           " min=" + (bargain.ActiveRequest != null ? bargain.ActiveRequest.minAcceptPct : -1) +
                           " name=\"" + (bargain.NameText != null ? bargain.NameText.text : "?") + "\"");

        for (int i = 0; i < 3; i++)
        {
            if (bargain.MinusButton != null) bargain.MinusButton.onClick.Invoke();
            yield return Wait(0.55f);
        }
        yield return Wait(1.0f);
        Ev("offer_set", "offer=" + bargain.OfferPct + " grand=" + (bargain.GrandText != null ? bargain.GrandText.text : "?") +
                        " offerLabel=\"" + (bargain.OfferButtonLabel != null ? bargain.OfferButtonLabel.text : "?") + "\"");

        bargain.ResultHoldSeconds = 2.5f;   // keep the DEAL DONE result on screen long enough to read
        if (bargain.OfferButton != null) bargain.OfferButton.onClick.Invoke();
        yield return Wait(0.3f);
        Ev("deal_result", "result=" + bargain.LastResult + " open=" + bargain.IsOpen + " resultActive=" + bargain.ResultActive +
                          " bill=" + (bargain.LastBill != null ? bargain.LastBill.invoiceCode + ":" + bargain.LastBill.grandTotal : "-") +
                          " reply=\"" + bargain.LastReply + "\"");
        yield return Wait(1.9f);
        yield return WaitUntil(() => !bargain.IsOpen, 3f);
        yield return Wait(0.12f);
        Ev("bargain_closed", "open=" + bargain.IsOpen + " accepted=" + bargain.AcceptedCount +
                             " toast=\"" + (director != null ? director.LastToast : "") + "\" remaining=" +
                             (director != null && director.Toast != null ? F2(director.Toast.Remaining) : "n/a"));

        // the sale toast sits under the panel while the result is shown, so re-show the same real toast briefly
        string toastMsg = director != null ? director.LastToast : null;
        if (director != null && !string.IsNullOrEmpty(toastMsg) && (director.Toast == null || director.Toast.Remaining < 1.6f))
        {
            director.ShowToast(toastMsg, 3.8f);
            Ev("toast_reshow", "\"" + toastMsg + "\"");
        }
        else Ev("toast_natural", "\"" + (toastMsg ?? "") + "\"");
        yield return Wait(1.6f);
        if (director != null) director.simSpeed = 2.4f;   // let Rohan finish paying and walk out at a livelier pace
        yield return Wait(2.3f);
        if (director != null) director.simSpeed = 1f;
        Ev("sale_toast_done", "agents=" + (director != null ? director.agents.Count : -1));

        // ============================================================ 5) Town Map with the live location marker
        Ev("map_press_m");
        yield return PressKey(Key.M);
        yield return WaitUntil(() => map.IsOpen, 1.0f);
        if (!map.IsOpen) map.Open();
        yield return Wait(4.2f);
        Ev("map_open", "open=" + map.IsOpen + " nearest=" + (map.NearestPlace != null ? map.NearestPlace.id : "?"));
        yield return PressKey(Key.M);
        yield return WaitUntil(() => !map.IsOpen, 1.0f);
        if (map.IsOpen) map.Close();
        yield return Wait(0.45f);
        Ev("map_closed");

        // ============================================================ 6) closing shot: back on Main Bazaar Road in front of the shop
        Ev("outro_start");
        pc.Teleport(SpawnSpot, 180f);
        camRig.SnapToYaw(180f);
        yield return Wait(1.05f);
        Ev("outro_walk");
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitUntil(() => am.HasPrompt && am.PromptText == "Enter Phone Shop", 5f);
        yield return Wait(0.12f);
        pc.ClearSimulatedInput();
        yield return Wait(0.55f);
        Ev("outro_hold", "pos=" + Fmt(pc.Position) + " prompt=\"" + am.PromptText + "\" area=" + am.CurrentAreaTitle);
        yield return Wait(1.65f);

        Ev("finish");
        started = false;
        yield return Wait(1.0f);

        // leave the machine as a fresh install: no demo save, no leftover customers or UI
        try { if (director != null) { director.simSpeed = 1f; director.ClearAllCustomers(); } } catch { }
        try { if (map != null && map.IsOpen) map.Close(); } catch { }
        try { if (ui != null && ui.IsOpen) ui.Close(); } catch { }
        try { SaveSystem.Delete(); } catch { }
        try { if (!string.IsNullOrEmpty(outFile)) File.AppendAllText(outFile, "DEMO_DONE\n"); } catch { }
        Application.Quit(0);
    }
}
#endif
