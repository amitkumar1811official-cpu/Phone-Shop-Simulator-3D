using System;
using System.Collections.Generic;

/// <summary>
/// Phase 3 - static product catalog + serializable save / bill records.
/// All money is whole Indian Rupees (int). Phone models are fictional brands (no real trademarks).
/// </summary>
[Serializable]
public class ProductDef
{
    public string id;
    public string brand;
    public string name;
    public string spec;
    public string category;   // "Phone" or "Accessory"
    public int cost;          // wholesale / restock price
    public int mrp;           // printed MRP - legal ceiling for the selling price
    public int defaultPrice;  // price on a fresh save
    public int defaultStock;

    public string DisplayName { get { return brand + " " + name; } }
    public bool IsPhone { get { return category == "Phone"; } }
}

[Serializable]
public class StockItem
{
    public string id;
    public int stock;
    public int price;
}

[Serializable]
public class BillLine
{
    public string id;
    public string name;
    public int qty;
    public int unitPrice;
    public int lineTotal;
}

[Serializable]
public class BillRecord
{
    public int invoiceNo;
    public string invoiceCode;
    public int day;
    public string dateText;
    public string shopName;
    public string customer;
    public string paymentMode;
    public int discountPct;
    public List<BillLine> lines = new List<BillLine>();
    public int itemCount;
    public int subtotal;
    public int discount;
    public int grandTotal;
    public int gstIncluded;
    public int profit;
}

[Serializable]
public class SaveData
{
    public int version = 1;
    public string shopName = ShopCatalog.DefaultShopName;
    public int cash = ShopCatalog.StartingCash;
    public int day = 1;
    public int nextInvoiceNo = 1;
    public List<StockItem> items = new List<StockItem>();
    public List<BillRecord> bills = new List<BillRecord>();
    public int totalUnitsSold;
    public int totalRevenue;
    public int totalProfit;
    public int totalBills;
    public string savedAt = "";
    // Phase 4 - hired employees (ids from StaffCatalog), lifetime salary spend & customer stats
    public List<string> employees = new List<string>();
    public int totalSalaryPaid;
    public int customersServed;
    public int customersWalkedOut;
    public int staffSales;
    public int staffRevenue;
    // Phase 5 - owned upgrades (ids from UpgradeCatalog), audio settings & environment state (save v3; optional for older saves)
    public List<string> upgrades = new List<string>();
    public float musicVolume = 0.7f;
    public float sfxVolume = 0.85f;
    public bool musicOn = true;
    public bool sfxOn = true;
    public float timeOfDay = 8f;
    public string weather = "Sunny";
    // Phase 6 - pending supplier delivery orders (optional; older saves simply have none)
    public List<DeliveryOrder> orders = new List<DeliveryOrder>();
}

/// <summary>Indian rupee formatting without depending on OS culture data.</summary>
public static class Money
{
    /// <summary>Rupee sign; ShopComputerUI falls back to "Rs. " if the UI font has no rupee glyph.</summary>
    public static string Symbol = "\u20B9";

    /// <summary>1234567 -> "12,34,567" (Indian 2-2-3 grouping).</summary>
    public static string Group(long amount)
    {
        bool neg = amount < 0;
        string s = Math.Abs(amount).ToString();
        string outp;
        if (s.Length <= 3) outp = s;
        else
        {
            string last3 = s.Substring(s.Length - 3);
            string rest = s.Substring(0, s.Length - 3);
            var groups = new List<string>();
            while (rest.Length > 2)
            {
                groups.Insert(0, rest.Substring(rest.Length - 2));
                rest = rest.Substring(0, rest.Length - 2);
            }
            if (rest.Length > 0) groups.Insert(0, rest);
            outp = string.Join(",", groups.ToArray()) + "," + last3;
        }
        return (neg ? "-" : "") + outp;
    }

    public static string Format(int amount) { return Symbol + Group(amount); }
    public static string Format(long amount) { return Symbol + Group(amount); }
    public static string Plain(int amount) { return Group(amount); }
}

public static class ShopCatalog
{
    public const string DefaultShopName = "Phone Shop Simulator";
    public const string Tagline = "Mobiles \u2022 Accessories \u2022 Service";
    public const int StartingCash = 150000;
    public const int DailyExpense = 800;
    public const int GstPercent = 18;
    public const int MaxDiscountPct = 30;
    public const int MaxNameLength = 28;
    public const int MaxBillHistory = 200;

    public static readonly ProductDef[] Products = Build();

    static ProductDef[] Build()
    {
        // id, brand, name, spec, category, cost, mrp, defaultPrice, defaultStock
        return new[]
        {
            P("nova_5g",       "Nova",   "5G",       "6GB + 128GB",  "Phone", 9800, 12999, 12999, 12),
            P("nova_lite",     "Nova",   "Lite",     "4GB + 64GB",   "Phone", 6100,  8499,  8499, 10),
            P("vayu_x2",       "Vayu",   "X2",       "8GB + 128GB",  "Phone", 12500, 15999, 15499,  8),
            P("vayu_neo",      "Vayu",   "Neo",      "4GB + 64GB",   "Phone", 5600,  7999,  7999, 14),
            P("kiran_12_pro",  "Kiran",  "12 Pro",   "8GB + 256GB",  "Phone", 17800, 22999, 22499,  6),
            P("kiran_12",      "Kiran",  "12",       "6GB + 128GB",  "Phone", 11900, 14999, 14999,  9),
            P("zenith_m6",     "Zenith", "M6",       "6GB + 128GB",  "Phone", 8900, 11999, 11999, 11),
            P("zenith_m6_pro", "Zenith", "M6 Pro",   "8GB + 256GB",  "Phone", 15400, 19999, 19499,  7),
            P("bharat_s1",     "Bharat", "S1",       "4GB + 64GB",   "Phone", 4700,  6499,  6499, 16),
            P("bharat_s1_max", "Bharat", "S1 Max",   "6GB + 128GB",  "Phone", 7600,  9999,  9999, 10),
            P("trend_4g",      "Trend",  "4G",       "3GB + 32GB",   "Phone", 4200,  5999,  5999, 18),
            P("trend_max",     "Trend",  "Max",      "6GB + 128GB",  "Phone", 8200, 10999, 10999,  9),
            P("acc_charger",   "Volt",   "33W Charger",      "Type-C fast charging", "Accessory", 380,  699,  649, 35),
            P("acc_earphones", "Sound",  "Wired Earphones",  "In-line mic, 3.5mm",   "Accessory", 140,  299,  299, 50),
            P("acc_glass",     "Shield", "Tempered Glass",   "9H full cover",        "Accessory",  35,  149,  149, 60),
            P("acc_cover",     "Wrap",   "Silicone Cover",   "Soft-touch back cover","Accessory",  70,  249,  249, 45),
            P("acc_powerbank", "Volt",   "10000mAh Power Bank", "22.5W fast charge", "Accessory", 620, 1099, 1099, 22),
        };
    }

    static ProductDef P(string id, string brand, string name, string spec, string cat, int cost, int mrp, int price, int stock)
    {
        return new ProductDef { id = id, brand = brand, name = name, spec = spec, category = cat, cost = cost, mrp = mrp, defaultPrice = price, defaultStock = stock };
    }

    public static ProductDef Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < Products.Length; i++)
            if (Products[i].id == id) return Products[i];
        return null;
    }

    public static int Count { get { return Products.Length; } }
}
