using System;

/// <summary>Phase 5 - one shop/home upgrade that can be bought once from the Shop Computer (UPGRADES tab) or the home computer.</summary>
[Serializable]
public class UpgradeDef
{
    public string id;
    public string name;
    public string tagline;      // short one-liner under the name
    public string description;  // what it does (2-3 lines in the card)
    public string perk;         // exact effect shown in the EFFECT box
    public string initials;     // 2-3 letters for the round icon
    public int cost;            // one-time price in rupees
    public int accentIndex;     // card colour index (ShopComputerUI.UpgradeAccentColors)
}

/// <summary>
/// Phase 5 - catalog of upgrades + their pure gameplay effects.
/// Every effect getter returns the neutral value when the upgrade is not owned, so a fresh save behaves
/// exactly like Phase 4 (spawn interval x1, patience x1, ask bonus 0, max discount 30%, daily expense 800).
/// </summary>
public static class UpgradeCatalog
{
    public const string LedSignboard = "led_signboard";
    public const string AcComfort = "ac_comfort";
    public const string PremiumRacks = "premium_racks";
    public const string BillingPro = "billing_pro";
    public const string SolarRoof = "solar_roof";
    public const string HomeMakeover = "home_makeover";

    public const float LedSpawnIntervalMult = 0.85f;   // 15% faster walk-ins
    public const float AcPatienceMult = 1.25f;         // shoppers wait 25% longer
    public const float AcAccessoryAttachMult = 1.15f;  // 15% more accessory add-ons
    public const int PremiumAskReduction = 4;          // customers open 4% lower
    public const int BillingMaxDiscountPct = 35;       // POS discount cap 30 -> 35
    public const int SolarDailyExpense = 500;          // electricity bill 800 -> 500

    static readonly UpgradeDef[] defs = Build();

    static UpgradeDef[] Build()
    {
        return new[]
        {
            U(LedSignboard, "LED Glow Signboard", "More walk-in customers", "LED", 0, 12000,
                "A bright LED name board above the shop entrance that lights up the street after dark and pulls in 15% more walk-in shoppers.",
                "Walk-in spawn interval -15%  \u2022  glows at night"),
            U(AcComfort, "Air-Conditioned Showroom", "Cool, happy shoppers", "AC", 1, 18000,
                "Split ACs keep the showroom cool even in summer. Happy shoppers wait 25% longer and add accessories 15% more often.",
                "Shopper patience +25%  \u2022  accessory add-ons +15%"),
            U(PremiumRacks, "Premium Display Racks", "Better displays, better deals", "VIP", 2, 22000,
                "Lit glass pedestals with demo phones make the showroom look premium. Impressed customers open with a 4% smaller discount ask.",
                "Customer opening discount ask -4%"),
            U(BillingPro, "Pro Billing Counter", "Bigger offers at checkout", "POS", 3, 15000,
                "Thermal receipt printer, card reader and a customer-facing display let you give up to 35% discount on POS bills.",
                "Max bill discount 30% \u2192 35%"),
            U(SolarRoof, "Rooftop Solar Panels", "Lower daily expense", "SOL", 4, 30000,
                "A solar panel array on the shop roof cuts the electricity bill. Your fixed daily expense drops from \u20B9800 to \u20B9500.",
                "Daily expense \u20B9800 \u2192 \u20B9500"),
            U(HomeMakeover, "Cozy Home Makeover", "A home you love", "HOME", 5, 10000,
                "A warm rug, sofa cushions, potted plants, framed wall art, a glowing floor lamp and new bed linen give your home a complete makeover.",
                "Home decor makeover (cosmetic)"),
        };
    }

    static UpgradeDef U(string id, string name, string tagline, string initials, int accent, int cost, string description, string perk)
    {
        return new UpgradeDef { id = id, name = name, tagline = tagline, initials = initials, accentIndex = accent, cost = cost, description = description, perk = perk };
    }

    public static UpgradeDef[] All { get { return defs; } }
    public static int Count { get { return defs.Length; } }

    public static UpgradeDef Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < defs.Length; i++) if (defs[i].id == id) return defs[i];
        return null;
    }

    // ------------------------------------------------------------ pure effect getters (neutral when not owned)
    public static bool Owned(ShopState s, string id) { return s != null && s.HasUpgrade(id); }

    /// <summary>Multiplier for the customer spawn interval (LED signboard: 0.85).</summary>
    public static float SpawnIntervalMult(ShopState s) { return Owned(s, LedSignboard) ? LedSpawnIntervalMult : 1f; }

    /// <summary>Multiplier for how long shoppers wait at the counter (AC: 1.25).</summary>
    public static float PatienceMult(ShopState s) { return Owned(s, AcComfort) ? AcPatienceMult : 1f; }

    /// <summary>Multiplier for the chance a phone request adds an accessory (AC: 1.15).</summary>
    public static float AccessoryAttachMult(ShopState s) { return Owned(s, AcComfort) ? AcAccessoryAttachMult : 1f; }

    /// <summary>Percentage points knocked off the customer's opening ask &amp; minimum (Premium racks: 4).</summary>
    public static int BargainAskReduction(ShopState s) { return Owned(s, PremiumRacks) ? PremiumAskReduction : 0; }

    /// <summary>Highest discount % allowed on POS bills (30, or 35 with Billing Pro).</summary>
    public static int MaxDiscountPct(ShopState s) { return Owned(s, BillingPro) ? BillingMaxDiscountPct : ShopCatalog.MaxDiscountPct; }

    /// <summary>Base daily expense after upgrades (800, or 500 with Rooftop Solar).</summary>
    public static int DailyExpenseFor(ShopState s)
    {
        int baseExp = s != null && s.dailyExpense > 0 ? s.dailyExpense : ShopCatalog.DailyExpense;
        if (Owned(s, SolarRoof)) return Math.Min(baseExp, SolarDailyExpense);
        return baseExp;
    }
}
