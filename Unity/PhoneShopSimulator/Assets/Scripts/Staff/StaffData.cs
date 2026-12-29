using System;
using System.Collections.Generic;

/// <summary>Phase 4 - one hireable employee type (static catalog, never saved directly - only the id is saved).</summary>
[Serializable]
public class EmployeeDef
{
    public string id;
    public string name;
    public string role;
    public int dailySalary;
    public string description;
    public string perk;
    public string modelId;    // rigged NPC model under Resources/Customers
    public string initials;
    public string shift;      // where they stand in the shop
}

/// <summary>Phase 4 - two employees the player can hire from the Shop Computer STAFF tab.</summary>
public static class StaffCatalog
{
    public const string CashierId = "cashier_priya";
    public const string StockHelperId = "helper_ramesh";
    public const int LowStockThreshold = 3;
    public const int HelperRestockQty = 10;

    static readonly EmployeeDef[] defs = new[]
    {
        new EmployeeDef
        {
            id = CashierId,
            name = "Priya Nair",
            role = "Cashier",
            dailySalary = 350,
            description = "Handles the billing counter on her own. Whenever a customer is waiting, she closes the sale at the customer's asking price and prints the bill.",
            perk = "Auto-bills waiting customers \u2022 accepts their asking discount",
            modelId = "NPC_08",
            initials = "PN",
            shift = "Billing counter",
        },
        new EmployeeDef
        {
            id = StockHelperId,
            name = "Ramesh Yadav",
            role = "Stock Helper",
            dailySalary = 250,
            description = "Checks the shelves every morning. At the start of each New Day he restocks every product that has 3 pieces or less, adding 10 pieces when the shop has enough cash.",
            perk = "Every New Day: restocks items at \u2264 3 pcs (+10 pcs, paid from cash)",
            modelId = "NPC_13",
            initials = "RY",
            shift = "Shop floor / stockroom",
        },
    };

    public static EmployeeDef[] All { get { return defs; } }
    public static int Count { get { return defs.Length; } }

    public static EmployeeDef Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < defs.Length; i++) if (defs[i].id == id) return defs[i];
        return null;
    }
}
