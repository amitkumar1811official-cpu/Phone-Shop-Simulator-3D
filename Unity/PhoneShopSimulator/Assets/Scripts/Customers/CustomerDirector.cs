using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Phase 4 - runs the shop's customer &amp; staff life in the scene.
///   * Spawns shoppers (user's 20-NPC pack, rigged FBX under Resources/Customers) while the player is near the shop,
///     up to 3 at a time: enter -> browse 1-2 displays -> queue at the billing counter -> waiting / bargaining / paying -> leave.
///   * Drives the SERVE action zone in front of the counter: opens BargainUI for the waiting customer and handles
///     offers / counter-offers / walkouts / sales through ShopManager (bills, stock, cash, stats, auto-save).
///   * Hires the two staff NPCs (cashier Priya + stock helper Ramesh) when the player hires them in the STAFF tab:
///     Priya auto-bills waiting customers at their asking discount; Ramesh restocks low items on New Day (ShopManager).
///   * Shows short toasts for sales, walkouts and restocks.
/// </summary>
public class CustomerDirector : MonoBehaviour
{
    public const string ServeAction = "serve_customer";

    public static CustomerDirector Instance { get; private set; }

    [Header("Refs (wired by Phase4Setup)")]
    public ShopManager manager;
    public GameHUD hud;
    public AreaManager area;
    public BargainUI bargain;
    public AreaZone serveZone;

    [Header("Spawning")]
    public bool autoSpawn = true;
    public int maxActive = 3;
    public float initialSpawnDelay = 12f;
    public float minSpawnInterval = 14f;
    public float maxSpawnInterval = 22f;
    public int rngSeed = 20261224;

    [Header("Movement & timing")]
    public float walkSpeed = 1.25f;
    public float leaveSpeed = 1.5f;
    public float cashierDelay = 1.2f;
    public float payDuration = 1.5f;
    [Tooltip("Simulation speed multiplier for tests (1 = normal).")]
    public float simSpeed = 1f;

    // ------------------------------------------------------------ read-only state / test accessors
    public readonly List<CustomerAgent> agents = new List<CustomerAgent>();
    public int SpawnedTotal { get; private set; }
    public int ServedByPlayer { get; private set; }
    public int ServedByStaff { get; private set; }
    public int WalkedOut { get; private set; }
    public int TiredWalkouts { get; private set; }
    public int RefusedWalkouts { get; private set; }
    public int BrowseRounds { get; private set; }
    public int ToastCount { get; private set; }
    public string LastToast { get; private set; }
    public float NextSpawnIn { get { return spawnTimer; } }
    public GameObject CashierNpc { get; private set; }
    public GameObject HelperNpc { get; private set; }
    public NpcRigAnimator CashierRig { get; private set; }
    public NpcRigAnimator HelperRig { get; private set; }
    public HudToast Toast { get; private set; }
    public bool CashierOnDuty { get { return CashierNpc != null; } }
    public bool HelperOnDuty { get { return HelperNpc != null; } }
    public CustomerAgent[] Agents { get { return agents.ToArray(); } }

    /// <summary>The customer standing at the front counter slot (waiting or bargaining).</summary>
    public CustomerAgent FrontCustomer
    {
        get
        {
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (a != null && a.queueIndex == 0 && a.AtSlot && (a.Phase == CustomerPhase.Waiting || a.Phase == CustomerPhase.Bargaining)) return a;
            }
            return null;
        }
    }

    /// <summary>Front customer who is idle-waiting (not bargaining yet) - the only one who can be served / billed.</summary>
    public CustomerAgent FrontWaitingCustomer
    {
        get
        {
            var a = FrontCustomer;
            return (a != null && a.Phase == CustomerPhase.Waiting) ? a : null;
        }
    }

    public int QueuedCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < agents.Count; i++) if (agents[i] != null && agents[i].IsQueued) n++;
            return n;
        }
    }

    public int ActiveShoppers
    {
        get
        {
            int n = 0;
            for (int i = 0; i < agents.Count; i++)
            {
                var a = agents[i];
                if (a != null && a.Phase != CustomerPhase.Leaving && a.Phase != CustomerPhase.Done) n++;
            }
            return n;
        }
    }

    // ------------------------------------------------------------ runtime state
    System.Random rng;
    PlayerController player;
    bool subscribed;
    bool started;
    float spawnTimer;
    int nextSerial;

    // ------------------------------------------------------------ lifecycle
    void Awake()
    {
        Instance = this;
        rng = new System.Random(rngSeed);
        spawnTimer = initialSpawnDelay;
    }

    void Start()
    {
        Init();
    }

    public void Init()
    {
        if (started) return;
        started = true;
        if (manager == null) manager = ShopManager.Instance != null ? ShopManager.Instance : FindFirstObjectByType<ShopManager>();
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        if (area == null) area = FindFirstObjectByType<AreaManager>();
        if (bargain == null) bargain = FindFirstObjectByType<BargainUI>();
        if (bargain != null) bargain.director = this;
        if (manager != null) manager.EnsureLoaded();

        if (Toast == null) Toast = FindFirstObjectByType<HudToast>();
        if (Toast == null) Toast = gameObject.AddComponent<HudToast>();
        Toast.EnsureBuilt();   // built early so it sits below the HUD fade overlay and modal panels

        Subscribe();
        spawnTimer = initialSpawnDelay;
        SyncStaff();
    }

    void Subscribe()
    {
        if (subscribed) return;
        subscribed = true;
        if (manager != null)
        {
            manager.StaffChanged += OnStaffChanged;
            manager.DayChanged += OnDayChanged;
            manager.SaveReset += OnSaveReset;
        }
        if (area != null) area.ZoneAction += OnZoneAction;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (manager != null)
        {
            manager.StaffChanged -= OnStaffChanged;
            manager.DayChanged -= OnDayChanged;
            manager.SaveReset -= OnSaveReset;
        }
        if (area != null) area.ZoneAction -= OnZoneAction;
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (Instance == this) Instance = null;
    }

    public void Reseed(int seed)
    {
        rngSeed = seed;
        rng = new System.Random(seed);
    }

    // ------------------------------------------------------------ main loop
    void Update()
    {
        if (manager == null) manager = ShopManager.Instance;
        if (manager == null || manager.State == null) return;
        float dt = Time.deltaTime * Mathf.Max(0f, simSpeed);

        UpdateSpawning(dt);

        for (int i = agents.Count - 1; i >= 0; i--)
        {
            if (i >= agents.Count) continue;
            var a = agents[i];
            if (a == null) { agents.RemoveAt(i); continue; }
            a.Tick(dt);
        }

        UpdateCashier(dt);
        UpdateServeZone();
    }

    // ------------------------------------------------------------ spawning
    void UpdateSpawning(float dt)
    {
        if (!autoSpawn || maxActive <= 0) return;
        if (ActiveShoppers >= maxActive) { spawnTimer = Mathf.Min(spawnTimer, 5f); return; }
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player != null)
        {
            Vector3 d = player.Position - CustomerPlaces.ShopCenter;
            d.y = 0f;
            if (d.magnitude > CustomerPlaces.SpawnGateDistance) { spawnTimer = Mathf.Min(spawnTimer, 5f); return; }
        }
        spawnTimer -= dt;
        if (spawnTimer > 0f) return;
        var a = TrySpawnRandom();
        float scale = SpawnIntervalScale();
        spawnTimer = a != null ? UnityEngine.Random.Range(minSpawnInterval, maxSpawnInterval) * scale : 8f;
    }

    /// <summary>
    /// Phase 5 - interval multiplier for the next walk-in: LED signboard (x0.85) and day/night/weather
    /// (night x0.65, cloudy x0.95, rain x0.65). Returns 1 with no upgrades, sunny daytime weather.
    /// </summary>
    public float SpawnIntervalScale()
    {
        float s = 1f;
        if (manager != null && manager.State != null) s *= UpgradeCatalog.SpawnIntervalMult(manager.State);
        var env = DayNightWeather.Instance;
        if (env != null) s *= env.SpawnIntervalMult;
        return s;
    }

    /// <summary>Phase 5 - highest discount % allowed on bills (30, or 35 with Billing Pro).</summary>
    public int MaxDiscountPct()
    {
        return manager != null && manager.State != null ? UpgradeCatalog.MaxDiscountPct(manager.State) : ShopCatalog.MaxDiscountPct;
    }

    /// <summary>Auto-spawn: picks a customer not already in the shop and a request that the current stock can fulfil.</summary>
    public CustomerAgent TrySpawnRandom()
    {
        if (manager == null || manager.State == null) return null;
        var all = CustomerCatalog.All;
        var order = new List<CustomerDef>();
        var activeIds = new HashSet<string>();
        for (int i = 0; i < agents.Count; i++) if (agents[i] != null && agents[i].def != null) activeIds.Add(agents[i].def.id);
        for (int i = 0; i < all.Length; i++) if (!activeIds.Contains(all[i].id)) order.Add(all[i]);
        if (order.Count == 0) for (int i = 0; i < all.Length; i++) order.Add(all[i]);
        for (int i = order.Count - 1; i > 0; i--)
        {
            int j = rng.Next(i + 1);
            var tmp = order[i]; order[i] = order[j]; order[j] = tmp;
        }
        for (int i = 0; i < order.Count; i++)
        {
            var req = CustomerCatalog.BuildRequest(order[i], manager.State, rng);
            if (req != null) return SpawnAgent(order[i], req);
        }
        return null;
    }

    /// <summary>Test / scripted spawn: immediately spawns the given customer def (id like "aarav" or model "NPC_01").</summary>
    public CustomerAgent SpawnScripted(string defId)
    {
        var def = CustomerCatalog.Find(defId);
        if (def == null) def = CustomerCatalog.FindByModel(defId);
        if (def == null) { Debug.LogWarning("CUSTOMER_SPAWN_UNKNOWN " + defId); return null; }
        if (manager == null) manager = ShopManager.Instance;
        if (manager == null || manager.State == null) return null;
        var req = CustomerCatalog.BuildRequest(def, manager.State, rng);
        if (req == null) { Debug.LogWarning("CUSTOMER_SPAWN_NOSTOCK " + defId); return null; }
        return SpawnAgent(def, req);
    }

    /// <summary>Spawns a customer with an explicit request (tests can pin the items/ask).</summary>
    public CustomerAgent SpawnAgent(CustomerDef def, CustomerRequest req)
    {
        if (def == null || req == null) return null;
        int serial = nextSerial++;
        int side = serial % 2;   // 0 = left sidewalk spawn, 1 = right
        var root = new GameObject("Customer_" + def.modelId + "_" + serial);
        root.transform.SetParent(transform, false);
        root.SetActive(false);

        NpcFactory.Create(def.modelId, root.transform);
        var anim = root.AddComponent<NpcRigAnimator>();
        anim.CacheRig();

        var agent = root.AddComponent<CustomerAgent>();
        agent.Setup(this, def, req, anim, serial);
        agent.BrowseTarget = def.prefersAccessory ? 1 : (rng.Next(100) < 40 ? 2 : 1);

        Vector3 pos = CustomerPlaces.StreetSpawns[side];
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, CustomerPlaces.StreetSpawnYaws[side], 0f);
        root.SetActive(true);
        agents.Add(agent);
        SpawnedTotal++;
        agent.BeginEnter(pos, CustomerPlaces.StreetSpawnYaws[side]);
        Debug.Log("CUSTOMER_SPAWN #" + serial + " id=" + def.id + " model=" + def.modelId + " items=\"" + req.ItemsSummary() + "\" ask=" + req.askPct +
                  " min=" + req.minAcceptPct + " subtotal=" + req.subtotal + " profitAtAsk=" + req.profitAtAsk + " patience=" + agent.patienceTotal +
                  " side=" + side + " bones=" + anim.BoneCount + " rigReady=" + anim.RigReady + " targetStops=" + agent.BrowseTarget);
        return agent;
    }

    // ------------------------------------------------------------ customer callbacks (called from CustomerAgent.Tick)
    public void OnCustomerInside(CustomerAgent agent)
    {
        if (agent == null) return;
        int first;
        if (agent.def.prefersAccessory) first = 6;   // accessory shoppers head for the accessory wall
        else first = PickBrowseSpot(-1, agent);
        float dur = BrowseDuration(agent);
        agent.WalkToBrowse(first, CustomerPlaces.BuildBrowsePath(first), dur);
        AudioDirector.PlayStatic(AudioDirector.DoorbellKey);
        Debug.Log("CUSTOMER_ENTERED " + agent.def.id + " -> " + CustomerPlaces.Spots[first].label + " (" + dur.ToString("F1") + "s)");
    }

    float BrowseDuration(CustomerAgent agent)
    {
        float lo = 3.2f, hi = 5.8f;
        if (agent.def.patience <= 24f) { lo = 2.4f; hi = 3.8f; }
        return UnityEngine.Random.Range(lo, hi);
    }

    int PickBrowseSpot(int exclude, CustomerAgent forAgent)
    {
        int n = CustomerPlaces.Spots.Length;
        int start = rng.Next(n);
        int fallback = -1;
        for (int k = 0; k < n; k++)
        {
            int i = (start + k) % n;
            if (i == exclude) continue;
            if (fallback < 0) fallback = i;
            if (!SpotOccupied(i, forAgent)) return i;
        }
        return fallback >= 0 ? fallback : 0;
    }

    bool SpotOccupied(int spot, CustomerAgent except)
    {
        for (int i = 0; i < agents.Count; i++)
        {
            var a = agents[i];
            if (a == null || a == except) continue;
            if (a.Phase == CustomerPhase.Browsing && a.CurrentSpotIndex == spot) return true;
            if (a.Phase == CustomerPhase.ToBrowse && a.PendingSpotIndex == spot) return true;
        }
        return false;
    }

    public void OnBrowseFinished(CustomerAgent agent)
    {
        if (agent == null) return;
        BrowseRounds++;
        bool queueHasRoom = QueuedCount < CustomerPlaces.CounterSlots.Length;
        if (agent.BrowseCount < agent.BrowseTarget && queueHasRoom)
        {
            int next = PickBrowseSpot(agent.CurrentSpotIndex, agent);
            agent.WalkToBrowse(next, CustomerPlaces.BuildBrowsePath(next), BrowseDuration(agent));
            Debug.Log("CUSTOMER_BROWSE_NEXT " + agent.def.id + " stop=" + (agent.BrowseCount + 1) + "/" + agent.BrowseTarget + " -> " + CustomerPlaces.Spots[next].label);
            return;
        }
        if (!queueHasRoom)
        {
            // counter is busy: look around a little longer and try again
            agent.ExtendBrowse(UnityEngine.Random.Range(2.5f, 4.2f));
            return;
        }
        int index = QueuedCount;
        var path = CustomerPlaces.BuildPathToSlot(agent.CurrentSpotIndex, index);
        agent.QueueToCounter(index, path);
        Debug.Log("CUSTOMER_TO_COUNTER " + agent.def.id + " queue=" + index + " from=" + agent.CurrentSpotLabel + " afterStops=" + agent.BrowseCount);
    }

    /// <summary>Called by the agent the moment it steps onto the front counter slot.</summary>
    public void OnFrontArrived(CustomerAgent agent)
    {
        if (agent == null || agent.request == null) return;
        // prices may have changed while the customer was browsing: re-read live margin (only before any bargaining)
        if (agent.request.counterCount == 0 && manager != null && manager.State != null) CustomerCatalog.Recalculate(agent.request, manager.State);
        Debug.Log("CUSTOMER_AT_COUNTER id=" + agent.def.id + " items=\"" + agent.request.ItemsSummary() + "\" ask=" + agent.request.currentAskPct +
                  " min=" + agent.request.minAcceptPct + " subtotal=" + agent.request.subtotal + " profitAtAsk=" + agent.request.profitAtAsk +
                  " patience=" + agent.def.patience);
    }

    public void OnCustomerWaited(float seconds, CustomerAgent agent) { }

    public void SendToExit(CustomerAgent agent)
    {
        if (agent == null) return;
        bool exitRight = (agent.SpawnSerial % 2) == 1;
        var path = CustomerPlaces.BuildExitPath(agent.transform.position, exitRight);
        agent.BeginLeave(path, null);
        Debug.Log("CUSTOMER_EXIT " + agent.def.id + " pos=" + agent.transform.position.ToString("F1"));
    }

    public void RemoveCustomer(CustomerAgent agent)
    {
        if (agent == null) return;
        agents.Remove(agent);
        if (bargain != null && bargain.ActiveCustomer == agent) bargain.ForceClose();
        Debug.Log("CUSTOMER_GONE id=" + (agent.def != null ? agent.def.id : "?") + " inShop=" + agents.Count);
        Destroy(agent.gameObject);
    }

    // ------------------------------------------------------------ queue helpers
    void RemoveFromQueue(CustomerAgent agent)
    {
        if (agent == null) return;
        bool wasQueued = agent.queueIndex >= 0;
        agent.SetQueueIndex(-1);
        if (wasQueued) RebalanceQueue();
    }

    void RebalanceQueue()
    {
        var queued = new List<CustomerAgent>();
        for (int i = 0; i < agents.Count; i++)
        {
            var a = agents[i];
            if (a != null && a.queueIndex >= 0 && (a.Phase == CustomerPhase.ToCounter || a.Phase == CustomerPhase.Waiting || a.Phase == CustomerPhase.Bargaining)) queued.Add(a);
        }
        queued.Sort((x, y) => x.queueIndex.CompareTo(y.queueIndex));
        for (int i = 0; i < queued.Count; i++) queued[i].SetQueueIndex(i);
    }

    // ------------------------------------------------------------ bargaining API (BargainUI -> here)
    public bool IsBargainingWith(CustomerAgent agent)
    {
        return bargain != null && bargain.IsOpen && bargain.ActiveCustomer == agent;
    }

    public bool OpenBargainFor(CustomerAgent agent)
    {
        if (agent == null || bargain == null) return false;
        if (ShopComputerUI.ModalOpen || bargain.IsOpen) return false;
        if (agent.Phase != CustomerPhase.Waiting || !agent.AtSlot || agent.queueIndex != 0) return false;
        return bargain.Open(agent);
    }

    public void OnBargainClosed(CustomerAgent agent, bool hadResult)
    {
        if (agent == null) return;
        if (agent.Phase == CustomerPhase.Bargaining) agent.EndBargaining();   // no deal yet: keeps waiting at the counter
    }

    /// <summary>Player offer from the bargain panel. pct = accepted discount / counter amount. error non-empty on failure.</summary>
    public OfferResult SubmitOffer(CustomerAgent agent, int offerPct, out int pct, out BillRecord bill, out string error)
    {
        pct = 0; bill = null; error = "";
        if (agent == null || agent.request == null) { error = "Customer is no longer available"; return OfferResult.Walkout; }
        if (agent.Phase != CustomerPhase.Bargaining) { error = "Customer is not bargaining right now"; return OfferResult.Walkout; }
        var res = CustomerCatalog.EvaluateOffer(agent.request, offerPct, MaxDiscountPct(), out pct);
        Debug.Log("BARGAIN_EVAL customer=" + agent.def.id + " offer=" + offerPct + " -> " + res + " pct=" + pct + " ask=" + agent.request.currentAskPct + " min=" + agent.request.minAcceptPct + " counters=" + agent.request.counterCount);
        if (res == OfferResult.Accept)
        {
            if (!TryCompleteSale(agent, pct, false, out bill, out error)) return OfferResult.Counter;   // error path: UI shows error, customer stays
            string reply = CustomerCatalog.AcceptReply(agent.def, pct);
            agent.BeginPaying(payDuration, reply);
            return OfferResult.Accept;
        }
        if (res == OfferResult.Counter)
        {
            agent.SetReply(CustomerCatalog.CounterReply(agent.def, pct));
            return OfferResult.Counter;
        }
        WalkoutCustomer(agent, CustomerCatalog.WalkoutReply(agent.def), "refused");
        return OfferResult.Walkout;
    }

    public OfferResult AcceptAsk(CustomerAgent agent, out int pct, out BillRecord bill, out string error)
    {
        pct = 0; bill = null; error = "";
        if (agent == null || agent.request == null) { error = "Customer is no longer available"; return OfferResult.Walkout; }
        if (agent.Phase != CustomerPhase.Bargaining) { error = "Customer is not bargaining right now"; return OfferResult.Walkout; }
        pct = Mathf.Clamp(agent.request.currentAskPct, 0, MaxDiscountPct());
        if (!TryCompleteSale(agent, pct, false, out bill, out error)) return OfferResult.Walkout;
        string reply = CustomerCatalog.AcceptReply(agent.def, pct);
        Debug.Log("BARGAIN_ACCEPT_ASK customer=" + agent.def.id + " pct=" + pct + " total=" + (bill != null ? bill.grandTotal : 0));
        agent.BeginPaying(payDuration, reply);
        return OfferResult.Accept;
    }

    public void RefuseCustomer(CustomerAgent agent)
    {
        if (agent == null) return;
        WalkoutCustomer(agent, CustomerCatalog.RefuseReply(agent.def), "refused");
    }

    /// <summary>Patience ran out (agent calls this from TickWaiting with reason "tired").</summary>
    public void CustomerWalkout(CustomerAgent agent, string reason)
    {
        if (agent == null || agent.Phase == CustomerPhase.Leaving || agent.Phase == CustomerPhase.Done) return;
        string reply = reason == "tired" ? "Bahut der ho gayi! I can't wait any longer." : CustomerCatalog.WalkoutReply(agent.def);
        WalkoutCustomer(agent, reply, reason);
    }

    void WalkoutCustomer(CustomerAgent agent, string reply, string reason)
    {
        if (agent == null) return;
        bool counts = agent.Phase != CustomerPhase.Leaving && agent.Phase != CustomerPhase.Done;
        RemoveFromQueue(agent);
        if (counts)
        {
            WalkedOut++;
            if (reason == "tired") TiredWalkouts++; else RefusedWalkouts++;
            if (manager != null) manager.RecordCustomerWalkout();
            AudioDirector.PlayStatic(AudioDirector.ErrorKey);
            ShowToast(FirstName(agent.def) + " walked out  \u2022  no sale", 2.6f);
        }
        string line = string.IsNullOrEmpty(reply) ? CustomerCatalog.WalkoutReply(agent.def) : reply;
        bool exitRight = (agent.SpawnSerial % 2) == 1;
        var path = CustomerPlaces.BuildExitPath(agent.transform.position, exitRight);
        agent.BeginLeave(path, line);
        Debug.Log("CUSTOMER_WALKOUT customer=" + agent.def.id + " reason=" + reason + " reply=\"" + line + "\"");
    }

    /// <summary>Books the sale for the customer's requested items at discountPct without touching the POS cart.</summary>
    bool TryCompleteSale(CustomerAgent agent, int discountPct, bool byStaff, out BillRecord bill, out string error)
    {
        bill = null; error = "";
        if (manager == null || agent == null || agent.request == null) { error = "Shop is not ready"; return false; }
        var b = manager.CheckoutCustomer(agent.def.name, agent.request.lines, discountPct, agent.request.paymentMode, out error);
        if (b == null) { if (string.IsNullOrEmpty(error)) error = "Sale failed"; Debug.LogWarning("CUSTOMER_SALE_FAIL " + agent.def.id + " err=" + error); return false; }
        bill = b;
        RemoveFromQueue(agent);
        manager.RecordCustomerServed(byStaff, b.grandTotal);
        AudioDirector.PlayStatic(AudioDirector.SuccessKey);
        if (byStaff)
        {
            ServedByStaff++;
            ShowToast("Priya billed " + FirstName(agent.def) + "  \u2022  " + Money.Format(b.grandTotal) + "  \u2022  " + b.invoiceCode, 3.2f);
        }
        else
        {
            ServedByPlayer++;
            ShowToast("Sale closed  \u2022  " + b.invoiceCode + "  \u2022  " + Money.Format(b.grandTotal) + "  \u2022  profit " + Money.Format(b.profit), 3.2f);
        }
        Debug.Log("CUSTOMER_SALE customer=" + agent.def.id + " by=" + (byStaff ? "staff" : "player") + " invoice=" + b.invoiceCode + " subtotal=" + b.subtotal +
                  " discountPct=" + b.discountPct + " discount=" + b.discount + " grand=" + b.grandTotal + " profit=" + b.profit + " pay=" + b.paymentMode);
        return true;
    }

    // ------------------------------------------------------------ cashier (Priya)
    void UpdateCashier(float dt)
    {
        bool employed = manager != null && manager.State != null && manager.State.IsEmployed(StaffCatalog.CashierId) && CashierNpc != null;
        CustomerAgent front = employed ? FrontWaitingCustomer : null;
        if (bargain != null && bargain.IsOpen) front = null;
        for (int i = 0; i < agents.Count; i++)
        {
            var a = agents[i];
            if (a == null) continue;
            if (!employed || a != front)
            {
                if (a.cashierTimer >= 0f) a.CashierTimerReset();
                continue;
            }
            if (a.cashierTimer < 0f)
            {
                a.cashierTimer = Mathf.Max(0.05f, cashierDelay);
                Debug.Log("CASHIER_START customer=" + a.def.id + " delay=" + cashierDelay.ToString("F2"));
            }
            a.cashierTimer -= dt;
            if (a.cashierTimer <= 0f) CashierSell(a);
        }
    }

    void CashierSell(CustomerAgent a)
    {
        int ask = Mathf.Clamp(a.request.currentAskPct, 0, MaxDiscountPct());
        BillRecord bill; string err;
        if (!TryCompleteSale(a, ask, true, out bill, out err))
        {
            a.cashierTimer = 2.5f;   // try again later (e.g. stock changed)
            return;
        }
        string reply = "Priya: " + CustomerCatalog.AcceptReply(a.def, ask);
        a.BeginPaying(payDuration, reply);
        if (CashierRig != null) CashierRig.PlayGesture(1.3f);
        Debug.Log("CASHIER_SOLD customer=" + a.def.id + " invoice=" + bill.invoiceCode + " grand=" + bill.grandTotal + " discountPct=" + ask);
    }

    // ------------------------------------------------------------ serve zone
    void OnZoneAction(AreaZone zone)
    {
        if (zone == null || serveZone == null || zone != serveZone) return;
        if (zone.action != ServeAction) return;
        OpenBargainFor(FrontWaitingCustomer);
    }

    void UpdateServeZone()
    {
        if (serveZone == null) return;
        var front = FrontWaitingCustomer;
        bool show = front != null && (bargain == null || !bargain.IsOpen) && !ShopComputerUI.ModalOpen;
        if (show)
        {
            string prompt = "Serve " + FirstName(front.def) + "  \u2022  " + front.request.currentAskPct + "% off";
            bool promptChanged = serveZone.prompt != prompt;
            if (promptChanged) serveZone.prompt = prompt;
            if (serveZone.buttonText != "SERVE") serveZone.buttonText = "SERVE";
            if (!serveZone.gameObject.activeSelf)
            {
                serveZone.gameObject.SetActive(true);
            }
            else if (promptChanged && area != null && area.ActivePromptZone == serveZone)
            {
                area.NotifyPromptChanged();
            }
        }
        else if (serveZone.gameObject.activeSelf)
        {
            serveZone.gameObject.SetActive(false);
        }
    }

    // ------------------------------------------------------------ staff NPCs
    void OnStaffChanged() { SyncStaff(); }

    public void SyncStaff()
    {
        if (manager == null) manager = ShopManager.Instance;
        if (manager == null || manager.State == null) return;

        bool needCashier = manager.State.IsEmployed(StaffCatalog.CashierId);
        if (needCashier && CashierNpc == null)
        {
            GameObject npc; NpcRigAnimator rig;
            SpawnStaff(StaffCatalog.Find(StaffCatalog.CashierId), CustomerPlaces.CashierPos, CustomerPlaces.CashierYaw, out npc, out rig);
            CashierNpc = npc; CashierRig = rig;
        }
        else if (!needCashier && CashierNpc != null)
        {
            Destroy(CashierNpc);
            CashierNpc = null; CashierRig = null;
            Debug.Log("STAFF_DESPAWN id=" + StaffCatalog.CashierId);
        }

        bool needHelper = manager.State.IsEmployed(StaffCatalog.StockHelperId);
        if (needHelper && HelperNpc == null)
        {
            GameObject npc; NpcRigAnimator rig;
            SpawnStaff(StaffCatalog.Find(StaffCatalog.StockHelperId), CustomerPlaces.HelperPos, CustomerPlaces.HelperYaw, out npc, out rig);
            HelperNpc = npc; HelperRig = rig;
        }
        else if (!needHelper && HelperNpc != null)
        {
            Destroy(HelperNpc);
            HelperNpc = null; HelperRig = null;
            Debug.Log("STAFF_DESPAWN id=" + StaffCatalog.StockHelperId);
        }
    }

    void SpawnStaff(EmployeeDef def, Vector3 pos, float yaw, out GameObject npc, out NpcRigAnimator rig)
    {
        npc = null; rig = null;
        if (def == null) return;
        var root = new GameObject("Staff_" + def.modelId + "_" + def.role.Replace(" ", ""));
        root.transform.SetParent(transform, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        root.SetActive(false);
        NpcFactory.Create(def.modelId, root.transform);
        var anim = root.AddComponent<NpcRigAnimator>();
        anim.CacheRig();
        root.SetActive(true);
        npc = root; rig = anim;
        Debug.Log("STAFF_SPAWN id=" + def.id + " name=" + def.name + " model=" + def.modelId + " pos=" + V(pos) + " yaw=" + yaw + " bones=" + anim.BoneCount + " rigReady=" + anim.RigReady);
    }

    static string V(Vector3 p) { return string.Format("({0:F2},{1:F2},{2:F2})", p.x, p.y, p.z); }

    // ------------------------------------------------------------ toasts / events
    public void ShowToast(string msg, float seconds = 2.8f)
    {
        if (string.IsNullOrEmpty(msg)) return;
        LastToast = msg;
        ToastCount++;
        if (Toast != null) Toast.Show(msg, seconds);
    }

    void OnDayChanged()
    {
        if (HelperRig != null)
        {
            HelperRig.PlayGesture(1.6f);
            if (manager != null && manager.LastHelperRestockCount > 0 && Toast != null)
                ShowToast("Ramesh restocked " + manager.LastHelperRestockCount + (manager.LastHelperRestockCount == 1 ? " item" : " items") + " (+" + manager.LastHelperRestockUnits + " pcs) for " + Money.Format(manager.LastHelperRestockSpend), 3.6f);
        }
    }

    void OnSaveReset()
    {
        if (bargain != null) bargain.ForceClose();
        ClearAllCustomers();
        ResetSessionStats();
        nextSerial = 0;
        spawnTimer = initialSpawnDelay;
        SyncStaff();
        Debug.Log("CUSTOMER_SESSION_RESET");
    }

    public void ResetSessionStats()
    {
        SpawnedTotal = 0; ServedByPlayer = 0; ServedByStaff = 0; WalkedOut = 0; TiredWalkouts = 0; RefusedWalkouts = 0; BrowseRounds = 0; ToastCount = 0; LastToast = "";
    }

    public void ClearAllCustomers()
    {
        for (int i = agents.Count - 1; i >= 0; i--)
        {
            var a = agents[i];
            if (a != null) Destroy(a.gameObject);
        }
        agents.Clear();
    }

    static string FirstName(CustomerDef def)
    {
        if (def == null || string.IsNullOrEmpty(def.name)) return "Customer";
        int sp = def.name.IndexOf(' ');
        return sp > 0 ? def.name.Substring(0, sp) : def.name;
    }
}
