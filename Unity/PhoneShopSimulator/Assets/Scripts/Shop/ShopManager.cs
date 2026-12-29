using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Phase 3 - scene-level shop service. Owns the ShopState, loads/saves it on every change,
/// broadcasts change events to the UI and keeps every in-world shop name label in sync
/// (main signboard, showroom sign, warehouse sign) so renaming the shop updates them all.
/// </summary>
public class ShopManager : MonoBehaviour
{
    [Serializable]
    public class SignBinding
    {
        public string signId;
        public Text label;
        [Tooltip("Format applied to the shop name. {0} = shop name.")]
    public string format = "{0}";
        public bool upper = true;
    }

    public static ShopManager Instance { get; private set; }

    [Header("World signboards that show the shop name")]
    public SignBinding[] signs = new SignBinding[0];

    [Header("Rules")]
    public int startingCash = ShopCatalog.StartingCash;
    public int dailyExpense = ShopCatalog.DailyExpense;

    [Header("Startup")]
    public bool autoLoadOnStart = true;
    public bool autoSave = true;

    public ShopState State { get; private set; }
    public bool LoadedFromSave { get; private set; }
    public bool IsLoaded { get { return State != null; } }
    public int SaveCount { get; private set; }

    public event Action StateChanged;
    public event Action<string> ShopNameChanged;
    public event Action<BillRecord> BillCompleted;
    public event Action DayChanged;
    public event Action StaffChanged;
    public event Action SaveReset;
    /// <summary>Phase 5 - raised after an upgrade is bought (arg = upgrade id).</summary>
    public event Action<string> UpgradeChanged;

    /// <summary>Result of the Stock Helper's automatic restock during the last NewDay() call.</summary>
    public int LastHelperRestockSpend { get; private set; }
    public int LastHelperRestockCount { get; private set; }
    public int LastHelperRestockUnits { get; private set; }
    public string LastHelperRestockSummary { get; private set; }

    void Awake()
    {
        Instance = this;
        EnsureLoaded();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void EnsureLoaded()
    {
        if (State != null) return;
        LoadOrCreate();
    }

    /// <summary>Loads the JSON save if valid, otherwise starts a fresh shop with the default name and stock.</summary>
    public void LoadOrCreate()
    {
        SaveData data = autoLoadOnStart ? SaveSystem.Load() : null;
        if (data != null)
        {
            State = ShopState.FromSave(data);
            LoadedFromSave = true;
        }
        else
        {
            State = ShopState.NewGame();
            LoadedFromSave = false;
        }
        State.dailyExpense = dailyExpense;
        ApplyNameToWorld();
        Debug.Log("SHOP_LOADED fromSave=" + LoadedFromSave + " name=\"" + State.shopName + "\" cash=" + State.cash +
                  " day=" + State.day + " items=" + State.items.Count + " bills=" + State.bills.Count + " path=" + SaveSystem.SavePath);
    }

    // ------------------------------------------------------------ name
    public bool SetShopName(string name, out string error)
    {
        EnsureLoaded();
        string old = State.shopName;
        if (!State.RenameShop(name, out error)) return false;
        ApplyNameToWorld();
        SaveNow();
        if (ShopNameChanged != null) ShopNameChanged(State.shopName);
        RaiseChanged();
        return true;
    }

    public bool SetShopName(string name) { string e; return SetShopName(name, out e); }

    public void ApplyNameToWorld()
    {
        if (State == null) return;
        string n = State.shopName ?? ShopCatalog.DefaultShopName;
        if (signs != null)
        {
            for (int i = 0; i < signs.Length; i++)
            {
                var b = signs[i];
                if (b == null || b.label == null) continue;
                string txt = string.Format(string.IsNullOrEmpty(b.format) ? "{0}" : b.format, n);
                b.label.text = b.upper ? txt.ToUpperInvariant() : txt;
            }
        }
    }

    // ------------------------------------------------------------ pricing / stock
    public bool SetPrice(string id, int price, out string error)
    {
        EnsureLoaded();
        if (!State.SetPrice(id, price, out error)) return false;
        SaveNow();
        RaiseChanged();
        return true;
    }

    public bool Restock(string id, int qty, out int paid, out string error)
    {
        EnsureLoaded();
        if (!State.Restock(id, qty, out paid, out error)) return false;
        SaveNow();
        RaiseChanged();
        return true;
    }

    public BillTotals CalcTotals(int discountPct)
    {
        EnsureLoaded();
        return State.CalcTotals(discountPct);
    }

    /// <summary>Completes the sale of the current cart. Returns null and sets error when the sale is not allowed.</summary>
    public BillRecord Checkout(string paymentMode, int discountPct, string customer, out string error)
    {
        EnsureLoaded();
        var bill = State.Checkout(paymentMode, discountPct, customer, out error);
        if (bill == null) return null;
        SaveNow();
        if (BillCompleted != null) BillCompleted(bill);
        RaiseChanged();
        return bill;
    }

    /// <summary>Completes a customer/employee sale for explicit items without disturbing the POS cart.</summary>
    public BillRecord CheckoutCustomer(string customer, System.Collections.Generic.List<CartLine> items, int discountPct, string paymentMode, out string error)
    {
        EnsureLoaded();
        var bill = State.CheckoutItems(items, paymentMode, discountPct, customer, out error);
        if (bill == null) return null;
        SaveNow();
        if (BillCompleted != null) BillCompleted(bill);
        RaiseChanged();
        return bill;
    }

    // ------------------------------------------------------------ staff (Phase 4)
    public bool HireEmployee(string id, out string error)
    {
        EnsureLoaded();
        if (!State.HireEmployee(id, out error)) return false;
        SaveNow();
        if (StaffChanged != null) StaffChanged();
        RaiseChanged();
        return true;
    }

    public bool FireEmployee(string id, out string error)
    {
        EnsureLoaded();
        if (!State.FireEmployee(id, out error)) return false;
        SaveNow();
        if (StaffChanged != null) StaffChanged();
        RaiseChanged();
        return true;
    }

    // ------------------------------------------------------------ upgrades (Phase 5)
    public bool HasUpgrade(string id)
    {
        EnsureLoaded();
        return State.HasUpgrade(id);
    }

    /// <summary>Buys a one-time upgrade from UpgradeCatalog. Saves immediately and raises UpgradeChanged + StateChanged.</summary>
    public bool BuyUpgrade(string id, out string error)
    {
        EnsureLoaded();
        if (!State.BuyUpgrade(id, out error)) return false;
        SaveNow();
        if (UpgradeChanged != null) UpgradeChanged(id);
        RaiseChanged();
        return true;
    }

    public void RecordCustomerServed(bool byStaff, int billTotal)
    {
        EnsureLoaded();
        State.RecordCustomerServed(byStaff, billTotal);
        SaveNow();
        RaiseChanged();
    }

    public void RecordCustomerWalkout()
    {
        EnsureLoaded();
        State.RecordCustomerWalkout();
        SaveNow();
        RaiseChanged();
    }

    public int NewDay()
    {
        EnsureLoaded();
        int expense = State.NewDay();
        LastHelperRestockSpend = 0;
        LastHelperRestockCount = 0;
        LastHelperRestockUnits = 0;
        LastHelperRestockSummary = "";

        // Stock Helper perk: after salaries are charged, top up every low item (+10) while cash allows
        if (State.IsEmployed(StaffCatalog.StockHelperId))
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (var p in ShopCatalog.Products)
            {
                var it = State.Item(p.id);
                if (it == null || it.stock > StaffCatalog.LowStockThreshold) continue;
                int paid; string err;
                if (State.Restock(p.id, StaffCatalog.HelperRestockQty, out paid, out err))
                {
                    LastHelperRestockSpend += paid;
                    LastHelperRestockCount++;
                    LastHelperRestockUnits += StaffCatalog.HelperRestockQty;
                    parts.Add(p.DisplayName + " +" + StaffCatalog.HelperRestockQty);
                }
            }
            if (parts.Count > 0) LastHelperRestockSummary = string.Join(", ", parts.ToArray());
        }

        SaveNow();
        if (DayChanged != null) DayChanged();
        RaiseChanged();
        return expense;
    }

    public void SaveNow()
    {
        if (!autoSave || State == null) return;
        if (SaveSystem.Save(State.ToSave())) { SaveCount++; State.savedAt = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"); }
    }

    /// <summary>Deletes the save file and starts over with the default shop name and fresh stock.</summary>
    public void ResetSave()
    {
        SaveSystem.Delete();
        State = ShopState.NewGame();
        State.dailyExpense = dailyExpense;
        LoadedFromSave = false;
        LastHelperRestockSpend = 0;
        LastHelperRestockCount = 0;
        LastHelperRestockUnits = 0;
        LastHelperRestockSummary = "";
        ApplyNameToWorld();
        SaveNow();
        if (SaveReset != null) SaveReset();
        if (ShopNameChanged != null) ShopNameChanged(State.shopName);
        if (StaffChanged != null) StaffChanged();
        RaiseChanged();
    }

    public void RaiseChanged()
    {
        if (StateChanged != null) StateChanged();
    }
}
