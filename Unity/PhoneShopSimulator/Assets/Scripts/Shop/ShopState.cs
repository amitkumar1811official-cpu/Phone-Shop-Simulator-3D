using System;
using System.Collections.Generic;
using System.Text;

/// <summary>One line in the POS cart (not saved - only the finished bill is persisted).</summary>
[Serializable]
public class CartLine
{
    public string id;
    public int qty;
}

/// <summary>Computed totals for the current cart + discount.</summary>
public struct BillTotals
{
    public bool valid;
    public string error;
    public int subtotal;      // before discount
    public int discount;      // rupee value of discount %
    public int grandTotal;    // payable
    public int gstIncluded;   // GST already inside grandTotal (18% inclusive)
    public int cgst;
    public int sgst;
    public int profit;        // gross margin after discount
    public int units;
}

/// <summary>
/// Phase 3 - pure C# shop simulation state (no Unity scene dependencies, easy to test):
/// catalog stock + selling prices, cash, day, cart, discount, GST, invoices and shop name.
/// </summary>
public class ShopState
{
    public string shopName = ShopCatalog.DefaultShopName;
    public int cash = ShopCatalog.StartingCash;
    public int day = 1;
    public int nextInvoiceNo = 1;
    public int dailyExpense = ShopCatalog.DailyExpense;
    public List<StockItem> items = new List<StockItem>();
    public List<BillRecord> bills = new List<BillRecord>();
    public int totalUnitsSold;
    public int totalRevenue;
    public int totalProfit;
    public int totalBills;
    public string savedAt = "";

    // Phase 4 - staff (ids from StaffCatalog) + customer / staff sales stats
    public List<string> employees = new List<string>();
    public int totalSalaryPaid;
    public int customersServed;
    public int customersWalkedOut;
    public int staffSales;
    public int staffRevenue;

    // Phase 5 - owned upgrades (ids from UpgradeCatalog), audio settings and environment state (saved since v3)
    public List<string> upgrades = new List<string>();
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.85f;
    public bool musicOn = true;
    public bool sfxOn = true;
    public float timeOfDay = 8f;
    public string weather = "Sunny";

    // Phase 6 - pending supplier delivery orders (queued + in-progress); delivered ones are dropped
    public List<DeliveryOrder> pendingOrders = new List<DeliveryOrder>();

    // transient (not saved)
    public readonly List<CartLine> cart = new List<CartLine>();
    public BillRecord lastBill;
    public int lastDayExpense;
    public int lastSalaryPaid;

    public static ShopState NewGame()
    {
        var s = new ShopState();
        s.shopName = ShopCatalog.DefaultShopName;
        s.cash = ShopCatalog.StartingCash;
        s.day = 1;
        s.nextInvoiceNo = 1;
        s.dailyExpense = ShopCatalog.DailyExpense;
        foreach (var p in ShopCatalog.Products)
            s.items.Add(new StockItem { id = p.id, stock = p.defaultStock, price = p.defaultPrice });
        return s;
    }

    // ------------------------------------------------------------ persistence
    public SaveData ToSave()
    {
        var d = new SaveData();
        d.version = 3;
        d.shopName = shopName;
        d.cash = cash;
        d.day = day;
        d.nextInvoiceNo = nextInvoiceNo;
        d.items = new List<StockItem>();
        foreach (var it in items) d.items.Add(new StockItem { id = it.id, stock = it.stock, price = it.price });
        d.bills = new List<BillRecord>(bills);
        d.totalUnitsSold = totalUnitsSold;
        d.totalRevenue = totalRevenue;
        d.totalProfit = totalProfit;
        d.totalBills = totalBills;
        d.savedAt = savedAt;
        d.employees = new List<string>(employees);
        d.totalSalaryPaid = totalSalaryPaid;
        d.customersServed = customersServed;
        d.customersWalkedOut = customersWalkedOut;
        d.staffSales = staffSales;
        d.staffRevenue = staffRevenue;
        d.upgrades = new List<string>(upgrades);
        d.musicVolume = musicVolume;
        d.sfxVolume = sfxVolume;
        d.musicOn = musicOn;
        d.sfxOn = sfxOn;
        d.timeOfDay = timeOfDay;
        d.weather = weather;
        d.orders = new List<DeliveryOrder>(pendingOrders);
        return d;
    }

    public static ShopState FromSave(SaveData d)
    {
        var s = new ShopState();
        if (d == null) return s;
        s.shopName = !string.IsNullOrEmpty(d.shopName) ? d.shopName : ShopCatalog.DefaultShopName;
        s.cash = d.cash;
        s.day = Math.Max(1, d.day);
        s.nextInvoiceNo = Math.Max(1, d.nextInvoiceNo);
        s.totalUnitsSold = Math.Max(0, d.totalUnitsSold);
        s.totalRevenue = Math.Max(0, d.totalRevenue);
        s.totalProfit = d.totalProfit;
        s.totalBills = Math.Max(0, d.totalBills);
        s.savedAt = d.savedAt ?? "";
        s.totalSalaryPaid = Math.Max(0, d.totalSalaryPaid);
        s.customersServed = Math.Max(0, d.customersServed);
        s.customersWalkedOut = Math.Max(0, d.customersWalkedOut);
        s.staffSales = Math.Max(0, d.staffSales);
        s.staffRevenue = Math.Max(0, d.staffRevenue);
        if (d.employees != null)
            foreach (var id in d.employees)
                if (StaffCatalog.Find(id) != null && !s.employees.Contains(id)) s.employees.Add(id);

        // Phase 5 fields: only present in save v3+. Older v1/v2 saves get fresh defaults (full volume, 8:00, Sunny).
        if (d.version >= 3)
        {
            if (d.upgrades != null)
                foreach (var id in d.upgrades)
                    if (UpgradeCatalog.Find(id) != null && !s.upgrades.Contains(id)) s.upgrades.Add(id);
            s.musicVolume = Clamp01(d.musicVolume, 0.7f);
            s.sfxVolume = Clamp01(d.sfxVolume, 0.85f);
            s.musicOn = d.musicOn;
            s.sfxOn = d.sfxOn;
            s.timeOfDay = NormalizeHour(d.timeOfDay, 8f);
            s.weather = NormalizeWeather(d.weather);
        }

        // Phase 6 - pending delivery orders (only saves written by Phase 6+ carry them)
        if (d.orders != null)
        {
            foreach (var o in d.orders)
            {
                if (o == null || o.qty < 1) continue;
                if (ShopCatalog.Find(o.productId) == null) continue;
                if (o.status == "Delivered") continue;
                s.pendingOrders.Add(o);
            }
        }

        // start from catalog defaults, then apply saved values; unknown ids are dropped,
        // catalog ids missing from the save (older save / new product) get defaults.
        var saved = new Dictionary<string, StockItem>();
        if (d.items != null)
            foreach (var it in d.items)
                if (it != null && !string.IsNullOrEmpty(it.id)) saved[it.id] = it;

        foreach (var p in ShopCatalog.Products)
        {
            StockItem it;
            if (saved.TryGetValue(p.id, out it))
            {
                int price = Mathf_clamp(it.price, p.cost, p.mrp);
                s.items.Add(new StockItem { id = p.id, stock = Math.Max(0, it.stock), price = price });
            }
            else s.items.Add(new StockItem { id = p.id, stock = p.defaultStock, price = p.defaultPrice });
        }
        if (d.bills != null)
        {
            foreach (var b in d.bills)
            {
                if (b == null) continue;
                if (b.lines == null) b.lines = new List<BillLine>();
                s.bills.Add(b);
                if (s.bills.Count >= ShopCatalog.MaxBillHistory) break;
            }
        }
        return s;
    }

    static int Mathf_clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
    static float Clamp01(float v, float fallback)
    {
        if (float.IsNaN(v)) return fallback;
        return v < 0f ? 0f : (v > 1f ? 1f : v);
    }
    static float NormalizeHour(float h, float fallback)
    {
        if (float.IsNaN(h) || float.IsInfinity(h)) return fallback;
        h %= 24f;
        if (h < 0f) h += 24f;
        return h;
    }
    public static string NormalizeWeather(string w)
    {
        if (w == "Cloudy") return "Cloudy";
        if (w == "Rain") return "Rain";
        return "Sunny";
    }

    // ------------------------------------------------------------ lookups
    public StockItem Item(string id)
    {
        for (int i = 0; i < items.Count; i++) if (items[i].id == id) return items[i];
        return null;
    }

    public ProductDef Def(string id) { return ShopCatalog.Find(id); }
    public int PriceOf(string id) { var it = Item(id); return it != null ? it.price : 0; }
    public int StockOf(string id) { var it = Item(id); return it != null ? it.stock : 0; }
    public bool HasPhoneOrAccessory(string category)
    {
        foreach (var p in ShopCatalog.Products) if (p.category == category) return true;
        return false;
    }

    // ------------------------------------------------------------ shop name
    public static string CleanName(string raw)
    {
        if (raw == null) return "";
        var sb = new StringBuilder();
        bool lastSpace = true;
        foreach (char c in raw)
        {
            if (char.IsControl(c)) continue;
            char ch = char.IsWhiteSpace(c) ? ' ' : c;
            if (ch == ' ') { if (!lastSpace) sb.Append(' '); lastSpace = true; }
            else { sb.Append(ch); lastSpace = false; }
        }
        return sb.ToString().Trim();
    }

    public bool RenameShop(string raw, out string error)
    {
        string clean = CleanName(raw);
        if (clean.Length < 3) { error = "Shop name must be at least 3 characters"; return false; }
        if (clean.Length > ShopCatalog.MaxNameLength) { error = "Shop name must be " + ShopCatalog.MaxNameLength + " characters or less"; return false; }
        shopName = clean;
        error = "";
        return true;
    }

    // ------------------------------------------------------------ pricing
    public bool SetPrice(string id, int price, out string error)
    {
        var p = Def(id);
        if (p == null) { error = "Unknown product"; return false; }
        if (price <= 0) { error = "Enter a valid price"; return false; }
        if (price < p.cost) { error = p.DisplayName + ": price cannot be below cost " + Money.Format(p.cost); return false; }
        if (price > p.mrp) { error = p.DisplayName + ": price cannot be above MRP " + Money.Format(p.mrp); return false; }
        Item(id).price = price;
        error = "";
        return true;
    }

    // ------------------------------------------------------------ restock
    public bool Restock(string id, int qty, out int paid, out string error)
    {
        paid = 0;
        var p = Def(id);
        if (p == null) { error = "Unknown product"; return false; }
        if (qty <= 0 || qty > 100) { error = "Restock quantity must be 1-100"; return false; }
        int total = p.cost * qty;
        if (cash < total) { error = "Not enough cash: need " + Money.Format(total) + " to restock " + qty + " x " + p.DisplayName; return false; }
        cash -= total;
        Item(id).stock += qty;
        paid = total;
        error = "";
        return true;
    }

    // ------------------------------------------------------------ cart
    public int CartQty(string id)
    {
        for (int i = 0; i < cart.Count; i++) if (cart[i].id == id) return cart[i].qty;
        return 0;
    }

    public int CartUnits
    {
        get { int n = 0; for (int i = 0; i < cart.Count; i++) n += cart[i].qty; return n; }
    }

    public int CartSubtotal
    {
        get { int n = 0; for (int i = 0; i < cart.Count; i++) n += cart[i].qty * PriceOf(cart[i].id); return n; }
    }

    public int CartLineTotal(string id)
    {
        int q = CartQty(id);
        return q * PriceOf(id);
    }

    /// <summary>Adds qty to the cart (clamped to available stock). Returns the qty actually in cart after the call.</summary>
    public int AddToCart(string id, int qty = 1)
    {
        var it = Item(id);
        if (it == null || it.stock <= 0 || qty <= 0) return CartQty(id);
        var line = cart.Find(c => c.id == id);
        if (line == null) { line = new CartLine { id = id, qty = 0 }; cart.Add(line); }
        line.qty = Math.Min(it.stock, line.qty + qty);
        return line.qty;
    }

    public void SetCartQty(string id, int qty)
    {
        var it = Item(id);
        var line = cart.Find(c => c.id == id);
        if (line == null) return;
        if (it == null || qty <= 0) { cart.Remove(line); return; }
        line.qty = Math.Min(it.stock, qty);
    }

    public void RemoveFromCart(string id) { cart.RemoveAll(c => c.id == id); }
    public void ClearCart() { cart.Clear(); }

    // ------------------------------------------------------------ billing
    public BillTotals CalcTotals(int discountPct)
    {
        return CalcTotalsFor(cart, discountPct);
    }

    /// <summary>Same totals math as CalcTotals, for any explicit list of lines (customer bargaining previews, staff sales).</summary>
    public BillTotals CalcTotalsFor(List<CartLine> lines, int discountPct)
    {
        var t = new BillTotals();
        int maxDiscount = MaxDiscountPct;
        if (discountPct < 0 || discountPct > maxDiscount)
        {
            t.error = "Discount must be between 0% and " + maxDiscount + "%";
            return t;
        }
        if (lines == null || lines.Count == 0) { t.error = "Cart is empty"; return t; }

        int subtotal = 0, profitBeforeDiscount = 0, units = 0;
        for (int i = 0; i < lines.Count; i++)
        {
            var line = lines[i];
            var it = Item(line.id);
            var p = Def(line.id);
            if (it == null || p == null) { t.error = "Cart has an unknown item"; return t; }
            if (line.qty <= 0) { t.error = "Cart has an invalid quantity"; return t; }
            if (line.qty > it.stock) { t.error = "Not enough stock for " + p.DisplayName + " (in stock: " + it.stock + ")"; return t; }
            subtotal += line.qty * it.price;
            profitBeforeDiscount += line.qty * (it.price - p.cost);
            units += line.qty;
        }
        int discount = (int)Math.Round(subtotal * (discountPct / 100.0), MidpointRounding.AwayFromZero);
        int grand = subtotal - discount;
        int gst = (int)Math.Round(grand * ShopCatalog.GstPercent / (100.0 + ShopCatalog.GstPercent), MidpointRounding.AwayFromZero);
        t.valid = true;
        t.subtotal = subtotal;
        t.discount = discount;
        t.grandTotal = grand;
        t.gstIncluded = gst;
        t.cgst = gst - gst / 2;
        t.sgst = gst / 2;
        t.profit = profitBeforeDiscount - discount;
        t.units = units;
        t.error = "";
        return t;
    }

    /// <summary>Finalises the current cart as an invoice: deducts stock, adds cash, records the bill and updates stats.</summary>
    public BillRecord Checkout(string paymentMode, int discountPct, string customer, out string error)
    {
        if (paymentMode != "Cash" && paymentMode != "UPI") { error = "Choose payment mode: Cash or UPI"; return null; }
        var t = CalcTotals(discountPct);
        if (!t.valid) { error = t.error; return null; }

        string cust = CleanName(customer);
        if (cust.Length == 0) cust = "Walk-in Customer";
        if (cust.Length > 28) cust = cust.Substring(0, 28).Trim();

        var bill = new BillRecord();
        bill.invoiceNo = nextInvoiceNo;
        bill.invoiceCode = "INV-" + nextInvoiceNo.ToString("00000");
        bill.day = day;
        bill.dateText = DateTime.Now.ToString("dd-MM-yyyy HH:mm");
        bill.shopName = shopName;
        bill.customer = cust;
        bill.paymentMode = paymentMode;
        bill.discountPct = discountPct;
        bill.subtotal = t.subtotal;
        bill.discount = t.discount;
        bill.grandTotal = t.grandTotal;
        bill.gstIncluded = t.gstIncluded;
        bill.profit = t.profit;
        bill.itemCount = t.units;
        bill.lines = new List<BillLine>();

        for (int i = 0; i < cart.Count; i++)
        {
            var line = cart[i];
            var it = Item(line.id);
            var p = Def(line.id);
            int unit = it.price;
            bill.lines.Add(new BillLine { id = line.id, name = p.DisplayName, qty = line.qty, unitPrice = unit, lineTotal = unit * line.qty });
            it.stock -= line.qty;
        }

        cash += bill.grandTotal;
        totalUnitsSold += bill.itemCount;
        totalRevenue += bill.grandTotal;
        totalProfit += bill.profit;
        totalBills += 1;
        nextInvoiceNo += 1;
        bills.Insert(0, bill);
        if (bills.Count > ShopCatalog.MaxBillHistory) bills.RemoveRange(ShopCatalog.MaxBillHistory, bills.Count - ShopCatalog.MaxBillHistory);
        cart.Clear();
        lastBill = bill;
        error = "";
        return bill;
    }

    /// <summary>
    /// Completes a sale for an explicit set of items (customer bargaining / employee billing) without
    /// touching whatever cart the player is currently building in the POS. Stock, cash, stats and the
    /// bill history are updated exactly like a manual Checkout.
    /// </summary>
    public BillRecord CheckoutItems(List<CartLine> lines, string paymentMode, int discountPct, string customer, out string error)
    {
        if (lines == null || lines.Count == 0) { error = "Cart is empty"; return null; }
        // validate availability first so a failed sale never disturbs the live cart
        for (int i = 0; i < lines.Count; i++)
        {
            var l = lines[i];
            if (l == null || l.qty <= 0) { error = "Cart has an invalid quantity"; return null; }
            var p = Def(l.id);
            if (p == null) { error = "Cart has an unknown item"; return null; }
            int stock = StockOf(l.id);
            if (l.qty > stock) { error = "Not enough stock for " + p.DisplayName + " (in stock: " + stock + ")"; return null; }
        }
        var backup = new List<CartLine>();
        for (int i = 0; i < cart.Count; i++) backup.Add(new CartLine { id = cart[i].id, qty = cart[i].qty });
        cart.Clear();
        for (int i = 0; i < lines.Count; i++) AddToCart(lines[i].id, lines[i].qty);
        BillRecord bill = Checkout(paymentMode, discountPct, customer, out error);
        // always restore the player's own in-progress cart
        cart.Clear();
        for (int i = 0; i < backup.Count; i++) cart.Add(backup[i]);
        return bill;
    }

    // ------------------------------------------------------------ staff (Phase 4)
    public bool IsEmployed(string id) { return !string.IsNullOrEmpty(id) && employees.Contains(id); }

    public int DailySalaryTotal
    {
        get
        {
            int n = 0;
            for (int i = 0; i < employees.Count; i++)
            {
                var d = StaffCatalog.Find(employees[i]);
                if (d != null) n += d.dailySalary;
            }
            return n;
        }
    }

    public bool HireEmployee(string id, out string error)
    {
        var d = StaffCatalog.Find(id);
        if (d == null) { error = "Unknown staff member"; return false; }
        if (employees.Contains(id)) { error = d.name + " is already employed"; return false; }
        employees.Add(id);
        error = "";
        return true;
    }

    public bool FireEmployee(string id, out string error)
    {
        var d = StaffCatalog.Find(id);
        if (d == null) { error = "Unknown staff member"; return false; }
        if (!employees.Remove(id)) { error = d.name + " is not employed"; return false; }
        error = "";
        return true;
    }

    // ------------------------------------------------------------ customer stats (Phase 4)
    public void RecordCustomerServed(bool byStaff, int billTotal)
    {
        customersServed += 1;
        if (byStaff) { staffSales += 1; staffRevenue += billTotal; }
    }

    public void RecordCustomerWalkout() { customersWalkedOut += 1; }

    // ------------------------------------------------------------ upgrades (Phase 5)
    public bool HasUpgrade(string id) { return !string.IsNullOrEmpty(id) && upgrades != null && upgrades.Contains(id); }

    /// <summary>Base daily expense after upgrades: rent/electricity 800, or 500 with Rooftop Solar.</summary>
    public int EffectiveDailyExpense { get { return UpgradeCatalog.DailyExpenseFor(this); } }

    /// <summary>Highest discount % allowed on POS bills: 30, or 35 with Billing Pro.</summary>
    public int MaxDiscountPct { get { return UpgradeCatalog.MaxDiscountPct(this); } }

    public bool BuyUpgrade(string id, out string error)
    {
        var d = UpgradeCatalog.Find(id);
        if (d == null) { error = "Unknown upgrade"; return false; }
        if (HasUpgrade(id)) { error = d.name + " is already owned"; return false; }
        if (cash < d.cost) { error = "Not enough cash: need " + Money.Format(d.cost) + " for " + d.name; return false; }
        cash -= d.cost;
        if (upgrades == null) upgrades = new List<string>();
        upgrades.Add(id);
        error = "";
        return true;
    }

    // ------------------------------------------------------------ day cycle
    /// <summary>Advances to the next day and charges the effective daily shop expense (rent + electricity, after upgrades) + staff salaries.</summary>
    public int NewDay()
    {
        day += 1;
        int exp = EffectiveDailyExpense;
        lastDayExpense = exp;
        lastSalaryPaid = DailySalaryTotal;
        cash -= exp + lastSalaryPaid;
        totalSalaryPaid += lastSalaryPaid;
        return exp;
    }
}

/// <summary>Plain-text thermal-style receipt for a BillRecord.</summary>
public static class ReceiptBuilder
{
    public const string Divider = "----------------------------------------";

    public static string Build(BillRecord b)
    {
        if (b == null) return "";
        var sb = new StringBuilder();
        sb.AppendLine("        " + b.shopName.ToUpperInvariant());
        sb.AppendLine("   " + ShopCatalog.Tagline);
        sb.AppendLine(Divider);
        sb.AppendLine("Bill No : " + b.invoiceCode + "    Day " + b.day);
        sb.AppendLine("Date    : " + b.dateText);
        sb.AppendLine("Customer: " + b.customer);
        sb.AppendLine("Payment : " + b.paymentMode);
        sb.AppendLine(Divider);
        for (int i = 0; i < b.lines.Count; i++)
        {
            var l = b.lines[i];
            sb.AppendLine((i + 1) + ". " + l.name);
            sb.AppendLine("   " + l.qty + " x " + Money.Format(l.unitPrice) + " = " + Money.Format(l.lineTotal));
        }
        sb.AppendLine(Divider);
        sb.AppendLine("Items        : " + b.itemCount);
        sb.AppendLine("Subtotal     : " + Money.Format(b.subtotal));
        sb.AppendLine("Discount " + b.discountPct + "% : -" + Money.Format(b.discount));
        sb.AppendLine("GST 18% (incl.) : " + Money.Format(b.gstIncluded));
        sb.AppendLine("  CGST  9%   : " + Money.Format((b.gstIncluded - b.gstIncluded / 2)));
        sb.AppendLine("  SGST  9%   : " + Money.Format(b.gstIncluded / 2));
        sb.AppendLine("GRAND TOTAL  : " + Money.Format(b.grandTotal));
        sb.AppendLine(Divider);
        sb.AppendLine("  Thank you! Please visit again.");
        sb.AppendLine("  GSTIN: 27ABCDE1234F1Z5");
        return sb.ToString();
    }
}
