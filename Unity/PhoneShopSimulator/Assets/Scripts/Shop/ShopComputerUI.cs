using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Phase 3 - the in-shop "Shop Computer" POS panel (stock &amp; pricing, billing, bills/receipts, shop settings).
/// The panel is built at runtime with uGUI and parented to the existing Screen Space - Camera GameUI canvas,
/// so it shares the 1920x1080 landscape scaling and renders through the single Main Camera (same as the HUD).
/// Editor/desktop: E near the billing counter opens it, ESC or X closes it. Android: orange OPEN button, X closes it.
/// While open, ShopComputerUI.ModalOpen is true and player movement + E-key interaction are paused.
/// (UI construction lives in ShopComputerUI.Build.cs, page builders in ShopComputerUI.Pages.cs.)
/// </summary>
public partial class ShopComputerUI : MonoBehaviour
{
    public enum ShopTab { Stock = 0, Billing = 1, Bills = 2, Staff = 3, Upgrades = 4, Orders = 5 }

    [Header("Refs (wired by Phase3Setup / Phase5Setup)")]
    public ShopManager manager;
    public GameHUD hud;
    public AreaManager area;
    public string openZoneAction = "shop_computer";
    /// <summary>Phase 5 - home study desk zone: opens this panel on the UPGRADES tab.</summary>
    public string homeComputerAction = "home_computer";

    /// <summary>True while the shop computer panel is open (read by PlayerController / GameHUD).</summary>
    public static bool ModalOpen { get; private set; }

    public bool IsOpen { get; private set; }
    public ShopTab ActiveTab { get; private set; }
    public string LastMessage { get; private set; }
    public bool LastMessageIsError { get; private set; }
    public int SelectedBillIndex { get; private set; }
    public int DiscountPct { get; private set; }
    public string PaymentMode { get; private set; }
    public int OpenCount { get; private set; }
    public int CompletedSales { get; private set; }
    public bool IsBuilt { get { return built; } }
    public RectTransform PanelRoot { get { return panelRoot; } }
    public RectTransform WindowRect { get { return windowRect; } }
    public GameObject StockPage { get { return stockPage; } }
    public GameObject BillingPage { get { return billingPage; } }
    public GameObject BillsPage { get { return billsPage; } }
    public GameObject StaffPage { get { return staffPage; } }
    public GameObject UpgradesPage { get { return upgradesPage; } }
    public Text HeaderShopText { get { return headerShopText; } }
    public Text HeaderInfoText { get { return headerInfoText; } }
    public Text CashText { get { return cashText; } }
    public Text DayText { get { return dayText; } }
    public Text MessageText { get { return messageText; } }
    public Text StatusMessageText { get { return statusMsgText; } }
    public Text ReceiptText { get { return receiptText; } }
    public Text StatsText { get { return statsText; } }
    public Text DiscountValueText { get { return discountValue; } }
    public Text DiscountPctText { get { return discountText; } }
    public Text GrandTotalText { get { return grandValue; } }
    public Text SubtotalText { get { return subtotalValue; } }
    public Text GstText { get { return gstValue; } }
    public Text ProfitText { get { return profitValue; } }
    public Text CartEmptyText { get { return cartEmptyText; } }
    public InputField ShopNameInput { get { return shopNameInput; } }
    public InputField CustomerInput { get { return customerInput; } }
    public Button CloseButton { get { return closeButton; } }
    public Button RenameButton { get { return renameButton; } }
    public Button NewDayButton { get { return newDayButton; } }
    public Button SaveButton { get { return saveButton; } }
    public Button ResetButton { get { return resetButton; } }
    public Button CompleteSaleButton { get { return completeSaleButton; } }
    public Button TabStockButton { get { return tabStockButton; } }
    public Button TabBillingButton { get { return tabBillingButton; } }
    public Button TabBillsButton { get { return tabBillsButton; } }
    public Button TabStaffButton { get { return tabStaffButton; } }
    public Button TabUpgradesButton { get { return tabUpgradesButton; } }
    public Button GetUpgradeBuyButton(string id) { UpgradeCardUi c; return upgradeCards.TryGetValue(id, out c) ? c.button : null; }
    public Text GetUpgradeButtonLabel(string id) { UpgradeCardUi c; return upgradeCards.TryGetValue(id, out c) ? c.buttonLabel : null; }
    public Text GetUpgradeStatusText(string id) { UpgradeCardUi c; return upgradeCards.TryGetValue(id, out c) ? c.statusText : null; }
    public Text GetUpgradePerkText(string id) { UpgradeCardUi c; return upgradeCards.TryGetValue(id, out c) ? c.perkText : null; }
    public Text UpgradeCountText { get { return upgradeCountText; } }
    public Text UpgradeStatsText { get { return upgradeStatsText; } }
    public Text MusicValueText { get { return musicValueText; } }
    public Text SfxValueText { get { return sfxValueText; } }
    public Button MusicMinusButton { get { return musicMinusButton; } }
    public Button MusicPlusButton { get { return musicPlusButton; } }
    public Button MusicToggleButton { get { return musicToggleButton; } }
    public Button SfxMinusButton { get { return sfxMinusButton; } }
    public Button SfxPlusButton { get { return sfxPlusButton; } }
    public Button SfxToggleButton { get { return sfxToggleButton; } }
    public Text StaffDailySalaryText { get { return staffDailySalaryText; } }
    public Text StaffCountText { get { return staffCountText; } }
    public Text StaffPaidText { get { return staffPaidText; } }
    public Text HelperInfoText { get { return helperInfoText; } }
    public Text StaffStatsText { get { return staffStatsText; } }
    public Text StaffHowText { get { return staffHowText; } }
    public Button GetStaffHireButton(string id) { StaffCardUi c; return staffCards.TryGetValue(id, out c) ? c.button : null; }
    public Text GetStaffStatusText(string id) { StaffCardUi c; return staffCards.TryGetValue(id, out c) ? c.statusText : null; }
    public Text GetStaffButtonLabel(string id) { StaffCardUi c; return staffCards.TryGetValue(id, out c) ? c.buttonLabel : null; }
    public Text GetStaffInfoText(string id) { StaffCardUi c; return staffCards.TryGetValue(id, out c) ? c.infoText : null; }
    public Button DiscountMinusButton { get { return discMinusButton; } }
    public Button DiscountPlusButton { get { return discPlusButton; } }
    public Button CashButton { get { return cashButton; } }
    public Button UpiButton { get { return upiButton; } }
    public int BillRowCount { get { return billRowButtons.Count; } }
    public Button TabOrdersButton { get { return tabOrdersButton; } }
    public GameObject OrdersPage { get { return ordersPage; } }
    public Text OrdersStatusText { get { return ordersStatusText; } }
    public ScrollRect OrdersScroll { get { return ordersScroll; } }
    public RectTransform OrdersContent { get { return ordersContent; } }
    public int OrderRowCount { get { return orderRows.Count; } }
    public Button GetOrderButton(string id) { OrderRowUi r; return orderRows.TryGetValue(id, out r) ? r.orderButton : null; }
    public Text GetOrderQtyText(string id) { OrderRowUi r; return orderRows.TryGetValue(id, out r) ? r.qtyText : null; }
    public Text GetOrderPriceText(string id) { OrderRowUi r; return orderRows.TryGetValue(id, out r) ? r.priceText : null; }
    public Text GetOrderStockText(string id) { OrderRowUi r; return orderRows.TryGetValue(id, out r) ? r.stockText : null; }
    public Button GetOrderQtyPlusButton(string id) { OrderRowUi r; return orderRows.TryGetValue(id, out r) ? r.plusButton : null; }
    public Button GetOrderQtyMinusButton(string id) { OrderRowUi r; return orderRows.TryGetValue(id, out r) ? r.minusButton : null; }

    // ------------------------------------------------------------ runtime state
    bool built;
    bool subscribed;
    Canvas canvas;
    Font font;
    Sprite roundSprite, circleSprite;

    // ------------------------------------------------------------ UI references
    RectTransform panelRoot, windowRect;
    Text headerShopText, headerInfoText, cashText, dayText;
    Button closeButton, tabStockButton, tabBillingButton, tabBillsButton, tabStaffButton, tabUpgradesButton, tabOrdersButton;
    GameObject stockPage, billingPage, billsPage, staffPage, upgradesPage, ordersPage;
    ScrollRect stockScroll, pickerScroll, cartScroll, billListScroll, upgradeScroll;
    RectTransform stockContent, pickerContent, cartContent, billListContent, upgradeContent;
    Text cartEmptyText, billsEmptyText;
    Text subtotalValue, discountLabel, discountValue, gstValue, cgstSgstText, grandValue, profitValue, discountText, messageText, discCtlLabel;
    Text cashButtonLabel, upiButtonLabel;
    Button discMinusButton, discPlusButton, cashButton, upiButton, completeSaleButton;
    InputField customerInput;
    Text receiptText, receiptMetaText, statsText, statusMsgText, saveInfoText, newDayLabel;
    InputField shopNameInput;
    Button renameButton, saveButton, newDayButton, resetButton;

    readonly Dictionary<string, StockRowUi> stockRows = new Dictionary<string, StockRowUi>();
    readonly Dictionary<string, PickerRowUi> pickerRows = new Dictionary<string, PickerRowUi>();
    readonly Dictionary<string, CartRowUi> cartRows = new Dictionary<string, CartRowUi>();
    readonly Dictionary<string, StaffCardUi> staffCards = new Dictionary<string, StaffCardUi>();
    Text staffDailySalaryText, staffCountText, staffPaidText, helperInfoText, staffStatsText, staffHowText;
    // Phase 6 - ORDERS tab (supplier deliveries)
    Text ordersStatusText;
    ScrollRect ordersScroll;
    RectTransform ordersContent;
    readonly Dictionary<string, OrderRowUi> orderRows = new Dictionary<string, OrderRowUi>();
    readonly Dictionary<string, int> orderQty = new Dictionary<string, int>();
    // Phase 5 - UPGRADES tab + audio settings
    readonly Dictionary<string, UpgradeCardUi> upgradeCards = new Dictionary<string, UpgradeCardUi>();
    Text upgradeCountText, upgradeStatsText, musicValueText, sfxValueText;
    Button musicMinusButton, musicPlusButton, musicToggleButton, sfxMinusButton, sfxPlusButton, sfxToggleButton;
    readonly List<Button> billRowButtons = new List<Button>();
    readonly List<Image> billRowImages = new List<Image>();

    class StockRowUi
    {
        public string id;
        public Text nameText, specText, costText, mrpText, priceText, stockText, marginText, restockLabel;
        public Button minusButton, plusButton, restockButton;
    }
    class PickerRowUi
    {
        public string id;
        public Text nameText, infoText, addLabel;
        public Button addButton;
    }
    class CartRowUi
    {
        public string id;
        public Text nameText, unitText, qtyText, totalText;
        public Button minusButton, plusButton, removeButton;
    }
    class StaffCardUi
    {
        public string id;
        public Text statusText, infoText, buttonLabel, badgeText, perkText;
        public Button button;
    }
    class UpgradeCardUi
    {
        public string id;
        public Image cardBg, avatar;
        public Text statusText, perkText, buttonLabel;
        public Button button;
    }
    class OrderRowUi
    {
        public string id;
        public Text nameText, specText, stockText, qtyText, priceText, buttonLabel;
        public Button minusButton, plusButton, orderButton;
    }

    // ------------------------------------------------------------ row accessors (tests / other systems)
    public Text GetPriceText(string id) { StockRowUi r; return stockRows.TryGetValue(id, out r) ? r.priceText : null; }
    public Text GetStockText(string id) { StockRowUi r; return stockRows.TryGetValue(id, out r) ? r.stockText : null; }
    public Text GetMarginText(string id) { StockRowUi r; return stockRows.TryGetValue(id, out r) ? r.marginText : null; }
    public Button GetPricePlusButton(string id) { StockRowUi r; return stockRows.TryGetValue(id, out r) ? r.plusButton : null; }
    public Button GetPriceMinusButton(string id) { StockRowUi r; return stockRows.TryGetValue(id, out r) ? r.minusButton : null; }
    public Button GetRestockButton(string id) { StockRowUi r; return stockRows.TryGetValue(id, out r) ? r.restockButton : null; }
    public Button GetAddButton(string id) { PickerRowUi r; return pickerRows.TryGetValue(id, out r) ? r.addButton : null; }
    public Text GetPickerInfoText(string id) { PickerRowUi r; return pickerRows.TryGetValue(id, out r) ? r.infoText : null; }
    public Button GetCartPlusButton(string id) { CartRowUi r; return cartRows.TryGetValue(id, out r) ? r.plusButton : null; }
    public Button GetCartMinusButton(string id) { CartRowUi r; return cartRows.TryGetValue(id, out r) ? r.minusButton : null; }
    public Button GetCartRemoveButton(string id) { CartRowUi r; return cartRows.TryGetValue(id, out r) ? r.removeButton : null; }
    public Button GetBillRowButton(int index) { return index >= 0 && index < billRowButtons.Count ? billRowButtons[index] : null; }

    // ------------------------------------------------------------ lifecycle
    void Awake()
    {
        built = false;
        IsOpen = false;
        ModalOpen = false;
        DiscountPct = 0;
        PaymentMode = "Cash";
        LastMessage = "";
        if (manager == null) manager = ShopManager.Instance;
    }

    void Start()
    {
        if (manager == null) manager = ShopManager.Instance;
        if (manager != null) { manager.EnsureLoaded(); manager.ApplyNameToWorld(); }
        if (area == null) area = FindFirstObjectByType<AreaManager>();
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        canvas = hud != null ? hud.GetComponent<Canvas>() : GetComponentInParent<Canvas>();
        Subscribe();
        BuildUi();
        if (panelRoot != null) panelRoot.gameObject.SetActive(false);
        IsOpen = false;
        ModalOpen = false;
        RefreshAll();
    }

    void OnDestroy()
    {
        Unsubscribe();
        if (IsOpen) { IsOpen = false; ModalOpen = false; }
    }

    void Subscribe()
    {
        if (subscribed || manager == null) return;
        subscribed = true;
        manager.StateChanged += OnStateChanged;
        manager.ShopNameChanged += OnShopNameChanged;
        manager.BillCompleted += OnBillCompleted;
        if (area != null) area.ZoneAction += OnZoneAction;
    }

    void Unsubscribe()
    {
        if (!subscribed) return;
        subscribed = false;
        if (manager != null)
        {
            manager.StateChanged -= OnStateChanged;
            manager.ShopNameChanged -= OnShopNameChanged;
            manager.BillCompleted -= OnBillCompleted;
        }
        if (area != null) area.ZoneAction -= OnZoneAction;
    }

    void OnStateChanged() { if (built) RefreshAll(); }
    void OnShopNameChanged(string name) { if (built) RefreshHeader(); }
    void OnBillCompleted(BillRecord bill) { CompletedSales++; }
    void OnZoneAction(AreaZone zone)
    {
        if (zone == null || IsOpen) return;
        if (zone.action == openZoneAction) Open();
        else if (zone.action == homeComputerAction) OpenOnTab(ShopTab.Upgrades);
    }

    void Update()
    {
        if (!IsOpen) return;
        FitWindowToCanvas();
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Close();
    }

    /// <summary>Keep the 1700x930 design window fully on screen for narrow (4:3) or tall (20:9) displays.</summary>
    void FitWindowToCanvas()
    {
        if (windowRect == null || canvas == null) return;
        var crt = canvas.transform as RectTransform;
        if (crt == null) return;
        float cw = crt.rect.width, ch = crt.rect.height;
        if (cw < 10f || ch < 10f) return;
        float s = Mathf.Min(1f, Mathf.Min(cw / (WinW + 44f), ch / (WinH + 32f)));
        if (float.IsNaN(s) || s <= 0.05f) s = 1f;
        windowRect.localScale = new Vector3(s, s, 1f);
    }

    // ------------------------------------------------------------ open / close
    public void Open()
    {
        if (MapUI.ModalOpen) return;   // the town map overlay owns the screen while it is open
        if (manager == null) manager = ShopManager.Instance;
        if (manager != null) { manager.EnsureLoaded(); }
        if (!built) BuildUi();
        if (panelRoot == null) return;
        if (IsOpen) { SelectTab(ActiveTab); return; }
        IsOpen = true;
        ModalOpen = true;
        OpenCount++;
        panelRoot.gameObject.SetActive(true);
        FitWindowToCanvas();
        RefreshAll();
        SelectTab(ActiveTab);
        Debug.Log("SHOP_UI_OPEN tab=" + ActiveTab + " shop=" + (manager != null && manager.State != null ? manager.State.shopName : "?"));
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        ModalOpen = false;
        if (panelRoot != null) panelRoot.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        Debug.Log("SHOP_UI_CLOSE");
    }

    public void Toggle() { if (IsOpen) Close(); else Open(); }

    /// <summary>Phase 5 - opens the panel directly on the given tab (used by the home computer zone).</summary>
    public void OpenOnTab(ShopTab tab)
    {
        ActiveTab = tab;
        Open();
    }

    public void SelectTab(ShopTab tab)
    {
        ActiveTab = tab;
        if (!built) return;
        RefreshTabs();
        if (tab == ShopTab.Stock && stockContent != null) { stockContent.anchoredPosition = Vector2.zero; if (stockScroll != null) stockScroll.verticalNormalizedPosition = 1f; }
        if (tab == ShopTab.Billing && pickerContent != null) { pickerContent.anchoredPosition = Vector2.zero; if (cartContent != null) cartContent.anchoredPosition = Vector2.zero; }
        if (tab == ShopTab.Bills && billListContent != null) { billListContent.anchoredPosition = Vector2.zero; }
        if (tab == ShopTab.Upgrades && upgradeScroll != null) upgradeScroll.verticalNormalizedPosition = 1f;
    }

    public void SelectTab(string tabName)
    {
        string t = (tabName ?? "").Trim().ToLowerInvariant();
        if (t == "billing" || t == "pos" || t == "bill") SelectTab(ShopTab.Billing);
        else if (t == "bills" || t == "records" || t == "shop") SelectTab(ShopTab.Bills);
        else if (t == "staff" || t == "employees" || t == "team") SelectTab(ShopTab.Staff);
        else if (t == "upgrades" || t == "upgrade" || t == "shop upgrades") SelectTab(ShopTab.Upgrades);
        else if (t == "orders" || t == "online orders" || t == "online" || t == "order") SelectTab(ShopTab.Orders);
        else SelectTab(ShopTab.Stock);
    }

    void SetMessage(string msg, bool error)
    {
        LastMessage = msg ?? "";
        LastMessageIsError = error;
        Color c = error ? ColErrText : ColOkText;
        if (messageText != null) { messageText.text = LastMessage; messageText.color = c; }
        if (statusMsgText != null) { statusMsgText.text = LastMessage; statusMsgText.color = c; }
    }

    /// <summary>Lets other systems (e.g. world kiosks) show feedback in the panel.</summary>
    public void ShowMessage(string msg, bool error) { SetMessage(msg, error); }

    // ------------------------------------------------------------ refresh
    public void RefreshAll()
    {
        if (!built || manager == null || manager.State == null) return;
        RefreshHeader();
        RefreshTabs();
        RefreshStock();
        RefreshBilling();
        RefreshBills();
        RefreshStaff();
        RefreshUpgrades();
        RefreshOrders();
    }

    void RefreshHeader()
    {
        var st = manager.State;
        if (headerShopText != null) headerShopText.text = st.shopName.ToUpperInvariant();
        if (headerInfoText != null) headerInfoText.text = "Saved " + (string.IsNullOrEmpty(st.savedAt) ? "-" : st.savedAt) + "   \u2022   " + st.items.Count + " products   \u2022   " + st.bills.Count + " bills";
        if (cashText != null) cashText.text = "CASH  " + Money.Format(st.cash);
        if (dayText != null) dayText.text = "DAY " + st.day;
        if (shopNameInput != null && !shopNameInput.isFocused) shopNameInput.text = st.shopName;
        if (newDayLabel != null)
        {
            int sal = st.DailySalaryTotal;
            int exp = st.EffectiveDailyExpense;   // 800, or 500 with Rooftop Solar (Phase 5)
            if (sal > 0) { newDayLabel.text = "NEW DAY  (-" + Money.Format(exp + sal) + ")"; newDayLabel.fontSize = 18; }
            else { newDayLabel.text = "NEW DAY  (RENT -" + Money.Format(exp) + ")"; newDayLabel.fontSize = 21; }
        }
        if (receiptMetaText != null && manager != null && manager.State != null)
            receiptMetaText.text = manager.State.bills.Count > 0 ? manager.State.bills[Mathf.Clamp(SelectedBillIndex, 0, manager.State.bills.Count - 1)].invoiceCode + "  \u2022  saved" : "";
    }

    void RefreshTabs()
    {
        if (stockPage != null) stockPage.SetActive(ActiveTab == ShopTab.Stock);
        if (billingPage != null) billingPage.SetActive(ActiveTab == ShopTab.Billing);
        if (billsPage != null) billsPage.SetActive(ActiveTab == ShopTab.Bills);
        if (staffPage != null) staffPage.SetActive(ActiveTab == ShopTab.Staff);
        if (upgradesPage != null) upgradesPage.SetActive(ActiveTab == ShopTab.Upgrades);
        if (ordersPage != null) ordersPage.SetActive(ActiveTab == ShopTab.Orders);
        StyleTab(tabStockButton, ActiveTab == ShopTab.Stock);
        StyleTab(tabBillingButton, ActiveTab == ShopTab.Billing);
        StyleTab(tabBillsButton, ActiveTab == ShopTab.Bills);
        StyleTab(tabStaffButton, ActiveTab == ShopTab.Staff);
        StyleTab(tabUpgradesButton, ActiveTab == ShopTab.Upgrades);
        StyleTab(tabOrdersButton, ActiveTab == ShopTab.Orders);
    }

    void StyleTab(Button b, bool active)
    {
        if (b == null) return;
        var img = b.targetGraphic as Image;
        if (img != null) img.color = active ? ColOrange : ColPanel;
        var t = b.GetComponentInChildren<Text>(true);
        if (t != null) t.color = active ? Color.white : ColMuted;
    }

    void RefreshStock()
    {
        var st = manager.State;
        foreach (var p in ShopCatalog.Products)
        {
            StockRowUi r;
            if (!stockRows.TryGetValue(p.id, out r) || r == null) continue;
            var it = st.Item(p.id);
            if (it == null) continue;
            r.nameText.text = p.DisplayName;
            r.specText.text = p.spec + "  \u2022  " + p.category;
            r.costText.text = Money.Format(p.cost);
            r.mrpText.text = Money.Format(p.mrp);
            r.priceText.text = Money.Format(it.price);
            r.stockText.text = it.stock + " pcs";
            r.stockText.color = it.stock <= 0 ? ColRed : (it.stock <= 3 ? ColOrange : ColGreen);
            int qty = 10;
            r.restockLabel.text = "+" + qty + "  " + Money.Format(p.cost * qty);
            int profit = it.price - p.cost;
            int pct = p.cost > 0 ? (int)Math.Round(profit * 100.0 / p.cost) : 0;
            r.marginText.text = profit > 0 ? ("Margin " + Money.Format(profit) + " (" + pct + "%)") : "No margin";
            r.marginText.color = profit > 0 ? ColMuted : ColRed;
        }
    }

    void RefreshBilling()
    {
        var st = manager.State;
        foreach (var p in ShopCatalog.Products)
        {
            PickerRowUi r;
            if (!pickerRows.TryGetValue(p.id, out r) || r == null) continue;
            var it = st.Item(p.id);
            if (it == null) continue;
            r.nameText.text = p.DisplayName;
            bool outOfStock = it.stock <= 0;
            r.infoText.text = Money.Format(it.price) + "   \u2022   " + (outOfStock ? "OUT OF STOCK" : it.stock + " left");
            r.infoText.color = outOfStock ? ColRed : ColMuted;
            r.addButton.interactable = !outOfStock;
        }
        RebuildCartRows();
        RefreshTotals();
    }

    void RefreshOrders()
    {
        var st = manager.State;
        var dm = DeliveryManager.Instance;
        foreach (var p in ShopCatalog.Products)
        {
            OrderRowUi r;
            if (!orderRows.TryGetValue(p.id, out r) || r == null) continue;
            var it = st.Item(p.id);
            if (it == null) continue;
            r.nameText.text = p.DisplayName;
            r.specText.text = p.spec + "  \u2022  cost " + Money.Format(p.cost);
            r.stockText.text = it.stock + " pcs";
            r.stockText.color = it.stock <= 0 ? ColRed : (it.stock <= 3 ? ColOrange : ColGreen);
            int qty = OrderQtyOf(p.id);
            r.qtyText.text = qty.ToString();
            int total = p.cost * qty + DeliveryCatalog.DeliveryFee;
            r.priceText.text = qty + " x " + Money.Format(p.cost) + " + " + Money.Format(DeliveryCatalog.DeliveryFee) + " fee  =  " + Money.Format(total);
            bool busy = dm != null && dm.QueuedCount >= DeliveryCatalog.MaxQueued;
            bool afford = st.cash >= total;
            r.orderButton.interactable = afford && !busy;
            r.buttonLabel.text = busy ? "VAN BUSY" : (afford ? "PLACE ORDER" : "NEED " + Money.Format(total - st.cash));
            var img = r.orderButton.targetGraphic as Image;
            if (img != null) img.color = (afford && !busy) ? ColGreen : new Color(0.22f, 0.34f, 0.30f, 1f);
        }
        if (ordersStatusText != null)
        {
            string s;
            if (dm == null) s = "Delivery system not available";
            else if (dm.Active != null)
                s = "NOW DELIVERING  " + dm.Active.code + ": " + dm.Active.productName + " x" + dm.Active.qty + "  \u2014  " +
                    (dm.Active.status == "Unloading" ? "unloading at the warehouse" : "van on the way") +
                    "  (" + Mathf.RoundToInt(dm.Active.progress01 * 100f) + "%)";
            else if (dm.QueuedCount > 0)
                s = dm.QueuedCount + " order" + (dm.QueuedCount == 1 ? "" : "s") + " queued \u2014 the van will arrive shortly";
            else
                s = "No delivery in progress. Order stock below and the van brings the boxes to your warehouse.";
            if (dm != null && dm.DeliveredTotal > 0) s += "   \u2022   delivered today: " + dm.DeliveredTotal;
            ordersStatusText.text = s;
        }
    }

    int OrderQtyOf(string id)
    {
        int q;
        return orderQty.TryGetValue(id, out q) ? q : DeliveryCatalog.QtyMin;
    }

    void RefreshTotals()
    {
        var st = manager.State;
        int maxDisc = st.MaxDiscountPct;
        if (DiscountPct > maxDisc) DiscountPct = maxDisc;
        if (discCtlLabel != null) discCtlLabel.text = "DISCOUNT %  (max " + maxDisc + "%)";
        var t = st.CalcTotals(DiscountPct);
        if (discountValue != null) discountValue.text = t.discount > 0 ? "-" + Money.Format(t.discount) : Money.Format(0);
        if (discountLabel != null) discountLabel.text = "Discount (" + DiscountPct + "%)";
        if (subtotalValue != null) subtotalValue.text = Money.Format(t.subtotal);
        if (gstValue != null) gstValue.text = Money.Format(t.gstIncluded);
        if (cgstSgstText != null) cgstSgstText.text = "CGST 9% " + Money.Format(t.cgst) + "   +   SGST 9% " + Money.Format(t.sgst);
        if (grandValue != null) grandValue.text = Money.Format(t.grandTotal);
        if (profitValue != null)
        {
            profitValue.text = t.units > 0 ? ("Est. profit: " + Money.Format(t.profit) + (t.profit < 0 ? "  (loss)" : "")) : "Est. profit: " + Money.Format(0);
            profitValue.color = t.profit < 0 ? ColRed : ColGreen;
        }
        if (discountText != null) discountText.text = DiscountPct + "%";
        StyleChoice(cashButton, cashButtonLabel, PaymentMode == "Cash");
        StyleChoice(upiButton, upiButtonLabel, PaymentMode == "UPI");
        if (completeSaleButton != null)
        {
            var img = completeSaleButton.targetGraphic as Image;
            if (img != null) img.color = st.cart.Count > 0 ? ColGreen : new Color(0.22f, 0.34f, 0.30f, 1f);
        }
    }

    void StyleChoice(Button b, Text label, bool selected)
    {
        if (b == null) return;
        var img = b.targetGraphic as Image;
        if (img != null) img.color = selected ? ColGreen : ColPanelDark;
        if (label != null) label.color = selected ? Color.white : ColMuted;
    }

    void RefreshBills()
    {
        var st = manager.State;
        ClearChildren(billListContent);
        billRowButtons.Clear();
        billRowImages.Clear();
        int n = st.bills.Count;
        if (SelectedBillIndex < 0 || SelectedBillIndex >= n) SelectedBillIndex = 0;
        float y = 0f;
        const float rowH = 62f, gap = 4f, rowW = 396f;
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            var b = st.bills[i];
            var img = Box("BillRow_" + i, billListContent, roundSprite, i == SelectedBillIndex ? ColRowSelected : ColPanelDark, 0f, y, rowW, rowH, true);
            var btn = img.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
            btn.onClick.AddListener(() => OnShowBill(idx));
            Label("Invoice", img.transform, 14f, 7f, 220f, 26f, b.invoiceCode, 21, ColText, TextAnchor.MiddleLeft, true);
            Label("Info", img.transform, 14f, 33f, 250f, 24f, "Day " + b.day + "  \u2022  " + b.paymentMode + "  \u2022  " + b.customer, 16, ColMuted, TextAnchor.MiddleLeft, false);
            Label("Total", img.transform, 236f, 8f, 146f, 28f, Money.Format(b.grandTotal), 21, ColGold, TextAnchor.MiddleRight, true);
            billRowButtons.Add(btn);
            billRowImages.Add(img);
            y += rowH + gap;
        }
        billListContent.sizeDelta = new Vector2(0f, Mathf.Max(0f, y));
        billListContent.anchoredPosition = Vector2.zero;
        if (billsEmptyText != null) billsEmptyText.gameObject.SetActive(n == 0);
        if (billCountText != null) billCountText.text = n == 0 ? "" : (n + (n == 1 ? " bill" : " bills"));
        RefreshReceipt();
        RefreshStats();
    }

    void RefreshReceipt()
    {
        var st = manager.State;
        if (receiptText == null) return;
        int n = st.bills.Count;
        if (n == 0)
        {
            receiptText.text = "No bills yet.\n\nComplete a sale in the BILLING tab and the printed receipt will appear here.";
            receiptText.fontSize = 22;
            receiptText.color = new Color(0.36f, 0.36f, 0.42f, 1f);
        }
        else
        {
            SelectedBillIndex = Mathf.Clamp(SelectedBillIndex, 0, n - 1);
            var b = st.bills[SelectedBillIndex];
            receiptText.text = ReceiptBuilder.Build(b);
            receiptText.color = ColInk;
            int lines = 1;
            foreach (char c in receiptText.text) if (c == '\n') lines++;
            receiptText.fontSize = lines <= 28 ? 18 : (lines <= 34 ? 16 : (lines <= 42 ? 14 : 12));
        }
        if (receiptMetaText != null) receiptMetaText.text = n > 0 ? st.bills[Mathf.Clamp(SelectedBillIndex, 0, n - 1)].invoiceCode + "  \u2022  saved" : "";
    }

    void RefreshStats()
    {
        var st = manager.State;
        if (statsText != null)
        {
            long stockValue = 0;
            foreach (var it in st.items)
            {
                var p = st.Def(it.id);
                if (p != null) stockValue += (long)it.stock * p.cost;
            }
            statsText.text =
                "Cash in hand: " + Money.Format(st.cash) + "\n" +
                "Day " + st.day + "   \u2022   Invoices " + st.totalBills + "   \u2022   Units sold " + st.totalUnitsSold + "\n" +
                "Revenue: " + Money.Format(st.totalRevenue) + "   \u2022   Est. profit: " + Money.Format(st.totalProfit) + "\n" +
                "Stock value (at cost): " + Money.Format(stockValue) + "\n" +
                "Next invoice: INV-" + st.nextInvoiceNo.ToString("00000");
        }
        if (saveInfoText != null)
            saveInfoText.text = "Auto-save: " + (manager.autoSave ? "ON" : "OFF") + "\nLast saved: " + (string.IsNullOrEmpty(st.savedAt) ? "-" : st.savedAt) + "\n" + SaveSystem.SavePath;
    }

    public void ClearAllRows()
    {
        stockRows.Clear();
        pickerRows.Clear();
        cartRows.Clear();
    }

    // ------------------------------------------------------------ actions (UI button callbacks)
    public void OnPriceMinus(string id) { StepPrice(id, -1); }
    public void OnPricePlus(string id) { StepPrice(id, 1); }

    void StepPrice(string id, int dir)
    {
        var st = manager.State;
        var p = st.Def(id);
        if (p == null) return;
        int step = p.IsPhone ? 100 : 10;
        int cur = st.PriceOf(id);
        string err;
        if (manager.SetPrice(id, cur + dir * step, out err))
            SetMessage(p.DisplayName + " price set to " + Money.Format(st.PriceOf(id)) + "  (cost " + Money.Format(p.cost) + " / MRP " + Money.Format(p.mrp) + ")", false);
        else
            SetMessage(err, true);
    }

    public void OnRestock(string id)
    {
        var p = manager.State.Def(id);
        if (p == null) return;
        int paid; string err;
        if (manager.Restock(id, 10, out paid, out err))
            SetMessage("Restocked +10 " + p.DisplayName + " for " + Money.Format(paid) + "  (stock " + manager.State.StockOf(id) + ")", false);
        else
            SetMessage(err, true);
    }

    public void OnAddToCart(string id)
    {
        var st = manager.State;
        var p = st.Def(id);
        if (p == null) return;
        int stock = st.StockOf(id);
        if (stock <= 0) { SetMessage(p.DisplayName + " is out of stock \u2014 restock it in STOCK & PRICING", true); return; }
        int before = st.CartQty(id);
        int after = st.AddToCart(id, 1);
        if (after == before) SetMessage("Only " + stock + " pcs of " + p.DisplayName + " in stock", true);
        else SetMessage("Added " + p.DisplayName + "  (" + after + " in cart)", false);
        RefreshBilling();
    }

    public void OnCartMinus(string id)
    {
        var st = manager.State;
        var p = st.Def(id);
        if (p == null) return;
        int q = st.CartQty(id) - 1;
        if (q <= 0) { st.RemoveFromCart(id); SetMessage("Removed " + p.DisplayName + " from cart", false); }
        else st.SetCartQty(id, q);
        RefreshBilling();
    }

    public void OnCartPlus(string id)
    {
        var st = manager.State;
        var p = st.Def(id);
        if (p == null) return;
        int cur = st.CartQty(id);
        int after = st.AddToCart(id, 1);
        if (after == cur) SetMessage("Only " + st.StockOf(id) + " pcs of " + p.DisplayName + " in stock", true);
        RefreshBilling();
    }

    public void OnCartRemove(string id)
    {
        var st = manager.State;
        var p = st.Def(id);
        st.RemoveFromCart(id);
        if (p != null) SetMessage("Removed " + p.DisplayName + " from cart", false);
        RefreshBilling();
    }

    public void OnDiscountMinus() { SetDiscount(DiscountPct - 5); }
    public void OnDiscountPlus() { SetDiscount(DiscountPct + 5); }

    void SetDiscount(int pct)
    {
        int max = manager != null && manager.State != null ? manager.State.MaxDiscountPct : ShopCatalog.MaxDiscountPct;
        DiscountPct = Mathf.Clamp(pct, 0, max);
        RefreshTotals();
    }

    public void OnSetPayment(string mode) { PaymentMode = mode == "UPI" ? "UPI" : "Cash"; RefreshTotals(); }

    public void OnCompleteSale()
    {
        string err = "";
        string cust = customerInput != null ? customerInput.text : "";
        var bill = manager.Checkout(PaymentMode, DiscountPct, cust, out err);
        if (bill == null) { SetMessage(err, true); RefreshTotals(); return; }
        DiscountPct = 0;
        if (customerInput != null) customerInput.text = "";
        SelectedBillIndex = 0;
        RefreshAll();
        SelectTab(ShopTab.Bills);
        SetMessage("Sale complete: " + bill.invoiceCode + "  \u2022  " + Money.Format(bill.grandTotal) + " received via " + bill.paymentMode, false);
    }

    public void OnShowBill(int index)
    {
        var st = manager.State;
        if (st == null || index < 0 || index >= st.bills.Count) return;
        SelectedBillIndex = index;
        RefreshBills();
    }

    public void OnRename()
    {
        string raw = shopNameInput != null ? shopNameInput.text : "";
        string err;
        if (manager.SetShopName(raw, out err))
            SetMessage("Shop renamed to \"" + manager.State.shopName + "\" \u2014 signboards, bills, receipts & online store updated", false);
        else
            SetMessage(err, true);
    }

    public void OnNewDay()
    {
        var st = manager.State;
        if (st.cart.Count > 0) { SetMessage("Complete or clear the current cart before starting a new day", true); return; }
        int exp = manager.NewDay();
        RefreshAll();
        string msg = "Day " + st.day + " started  \u2022  daily expense -" + Money.Format(exp);
        if (st.lastSalaryPaid > 0) msg += "  \u2022  staff salaries -" + Money.Format(st.lastSalaryPaid);
        if (manager.LastHelperRestockCount > 0)
            msg += "  \u2022  Ramesh restocked " + manager.LastHelperRestockCount + (manager.LastHelperRestockCount == 1 ? " item" : " items") + " for " + Money.Format(manager.LastHelperRestockSpend);
        SetMessage(msg, false);
    }

    public void OnSaveNow()
    {
        manager.SaveNow();
        RefreshAll();
        SetMessage("Game saved \u2022 " + SaveSystem.SavePath, false);
    }

    public void OnResetSave()
    {
        manager.ResetSave();
        DiscountPct = 0;
        PaymentMode = "Cash";
        SelectedBillIndex = 0;
        if (customerInput != null) customerInput.text = "";
        RefreshAll();
        SetMessage("Save reset \u2014 fresh shop with default name, cash, stock & prices", false);
    }

    public void OnPlaceOrder(string productId)
    {
        var dm = DeliveryManager.Instance;
        var p = manager.State.Def(productId);
        if (dm == null || p == null) { SetMessage("Delivery system not ready", true); return; }
        int qty = OrderQtyOf(productId);
        string error;
        if (dm.PlaceOrder(productId, qty, out error))
        {
            SetMessage("Order placed: " + p.DisplayName + " x" + qty + " for " +
                       Money.Format(p.cost * qty + DeliveryCatalog.DeliveryFee) +
                       " \u2014 van dispatched to the warehouse", false);
            RefreshAll();
        }
        else SetMessage(error, true);
    }

    void OnOrderQtyStep(string id, int dir)
    {
        int q = OrderQtyOf(id) + dir * DeliveryCatalog.QtyStep;
        q = Mathf.Clamp(q, DeliveryCatalog.QtyMin, DeliveryCatalog.QtyMax);
        orderQty[id] = q;
        RefreshOrders();
    }
}
