using System;
using System.Collections.Generic;

/// <summary>Phase 4 - one shopper from the user's 20-NPC pack (pool = 15 civilians; NPC_08 &amp; NPC_13 are staff).</summary>
[Serializable]
public class CustomerDef
{
    public string id;
    public string name;
    public string modelId;          // NPC_XX - rigged FBX under Resources/Customers
    public string personality;      // shown in the bargaining panel + STAFF tab
    public string greeting;         // first line when you talk to them at the counter
    public float askFactor;         // opening discount = share of the product margin
    public float minFactor;         // lowest discount they will accept = share of the margin
    public float patience;          // seconds they wait at the counter before walking out
    public float accessoryChance;   // 0..1 chance to add an accessory to a phone
    public bool prefersAccessory;   // accessory-only shopper
    public int colorIndex;          // accent colour for UI avatars
}

/// <summary>What a customer wants to buy + their bargaining position (not saved - only the finished bill is).</summary>
public class CustomerRequest
{
    public CustomerDef def;
    public List<CartLine> lines = new List<CartLine>();
    public string paymentMode = "Cash";
    public int askPct;              // opening ask (%)
    public int minAcceptPct;        // lowest discount (%) the customer accepts
    public int currentAskPct;       // live ask (drops after a counter-offer)
    public int counterCount;        // how many times the customer already countered
    public int subtotal;            // at the shop's live prices when calculated
    public int profitAtAsk;         // gross margin if the customer gets the opening ask
    public int units;

    public string ItemsSummary()
    {
        var parts = new List<string>();
        for (int i = 0; i < lines.Count; i++)
        {
            var p = ShopCatalog.Find(lines[i].id);
            if (p == null) continue;
            parts.Add(lines[i].qty > 1 ? p.DisplayName + " x" + lines[i].qty : p.DisplayName);
        }
        return string.Join(" + ", parts.ToArray());
    }

    public string ShortSummary(int maxLen = 30)
    {
        string s = ItemsSummary();
        if (s.Length > maxLen) s = s.Substring(0, maxLen - 1).TrimEnd() + "\u2026";
        return s;
    }

    public CustomerRequest Clone()
    {
        var r = new CustomerRequest();
        r.def = def;
        for (int i = 0; i < lines.Count; i++) r.lines.Add(new CartLine { id = lines[i].id, qty = lines[i].qty });
        r.paymentMode = paymentMode;
        r.askPct = askPct;
        r.minAcceptPct = minAcceptPct;
        r.currentAskPct = currentAskPct;
        r.counterCount = counterCount;
        r.subtotal = subtotal;
        r.profitAtAsk = profitAtAsk;
        r.units = units;
        return r;
    }
}

public enum OfferResult { Accept, Counter, Walkout }

/// <summary>
/// Phase 4 - customer roster, product-request generation and bargaining rules.
/// Pure C# (no scene objects) so every rule is unit-testable and deterministic with a seeded Random.
/// Discounts are derived from the product's margin (price - cost) so a customer never asks for so much
/// that the shop would sell at a loss, and every value stays inside ShopCatalog.MaxDiscountPct (30%).
/// </summary>
public static class CustomerCatalog
{
    public const int MaxQueue = 3;

    static readonly CustomerDef[] defs = Build();

    static CustomerDef[] Build()
    {
        return new[]
        {
            C("aarav",   "Aarav Sharma",   "NPC_01", "Bargain Hunter",   "Namaste! I saw the offer outside. Best price for me?", 0.56f, 0.24f, 40f, 0.35f, false, 0),
            C("rohan",   "Rohan Verma",    "NPC_02", "Polite Buyer",     "Hello sir, I need a new phone. What do you suggest?",  0.32f, 0.14f, 34f, 0.30f, false, 1),
            C("suresh",  "Suresh Gupta",   "NPC_03", "Loyal Regular",    "I always buy from this shop. Show me something good.", 0.34f, 0.22f, 48f, 0.25f, false, 2),
            C("vikram",  "Vikram Singh",   "NPC_04", "Tough Negotiator", "I know the wholesale rate. Give me a real discount.",  0.62f, 0.30f, 38f, 0.30f, false, 3),
            C("mahesh",  "Mahesh Kulkarni","NPC_05", "Loyal Regular",    "Beta, my old phone is gone. Suggest a nice handset.",  0.36f, 0.22f, 46f, 0.20f, false, 4),
            C("meera",   "Meera Patel",    "NPC_06", "Accessory Shopper","I only need accessories today. Any discount?",          0.50f, 0.22f, 36f, 1.00f, true,  5),
            C("sneha",   "Sneha Reddy",    "NPC_07", "Budget Saver",     "Under my budget only! What offer can you give?",        0.52f, 0.22f, 38f, 0.40f, false, 6),
            C("arjun",   "Arjun Nair",     "NPC_09", "Impatient Techie", "I'm in a hurry. Show me the best spec and final price.",0.42f, 0.20f, 20f, 0.50f, false, 7),
            C("deepak",  "Deepak Yadav",   "NPC_10", "Budget Saver",     "Bhaiya, sasta mein do na. Kya best de sakte ho?",       0.56f, 0.24f, 42f, 0.30f, false, 0),
            C("bunty",   "Bunty Chauhan",  "NPC_11", "Tough Negotiator", "Paisa vasool deal chahiye. Last price batao.",          0.64f, 0.32f, 34f, 0.20f, false, 1),
            C("karan",   "Karan Mehta",    "NPC_12", "Impatient Techie", "Quick, quick - I have a cab waiting outside.",          0.44f, 0.22f, 22f, 0.55f, false, 2),
            C("pooja",   "Pooja Joshi",    "NPC_14", "Bargain Hunter",   "That's too costly! Give me a proper discount.",         0.54f, 0.22f, 36f, 0.40f, false, 3),
            C("rahul",   "Rahul Das",      "NPC_15", "Polite Buyer",     "Hi, could you show me something within my budget?",     0.34f, 0.16f, 34f, 0.35f, false, 4),
            C("manoj",   "Manoj Tiwari",   "NPC_16", "Bargain Hunter",   "Sir ji, festival offer chal raha hai na? Discount do.", 0.52f, 0.24f, 40f, 0.30f, false, 5),
            C("kavya",   "Kavya Menon",    "NPC_17", "Accessory Shopper","Just a charger and cover, nothing fancy. Price?",        0.48f, 0.20f, 30f, 1.00f, true,  6),
        };
    }

    static CustomerDef C(string id, string name, string modelId, string personality, string greeting,
        float askFactor, float minFactor, float patience, float accessoryChance, bool prefersAccessory, int colorIndex)
    {
        return new CustomerDef
        {
            id = id, name = name, modelId = modelId, personality = personality, greeting = greeting,
            askFactor = askFactor, minFactor = minFactor, patience = patience,
            accessoryChance = accessoryChance, prefersAccessory = prefersAccessory, colorIndex = ((colorIndex % 4) + 4) % 4,
        };
    }

    public static CustomerDef[] All { get { return defs; } }
    public static int Count { get { return defs.Length; } }

    public static CustomerDef Find(string id)
    {
        if (string.IsNullOrEmpty(id)) return null;
        for (int i = 0; i < defs.Length; i++) if (defs[i].id == id) return defs[i];
        return null;
    }

    public static CustomerDef FindByModel(string modelId)
    {
        if (string.IsNullOrEmpty(modelId)) return null;
        for (int i = 0; i < defs.Length; i++) if (defs[i].modelId == modelId) return defs[i];
        return null;
    }

    // ------------------------------------------------------------ request generation
    /// <summary>Builds a shopping request from what is currently in stock. Returns null when nothing can be sold.</summary>
    public static CustomerRequest BuildRequest(CustomerDef def, ShopState state, Random rng)
    {
        if (def == null || state == null) return null;
        if (rng == null) rng = new Random();
        var phones = new List<ProductDef>();
        var accs = new List<ProductDef>();
        foreach (var p in ShopCatalog.Products)
        {
            var it = state.Item(p.id);
            if (it == null || it.stock <= 0) continue;
            if (p.IsPhone) phones.Add(p); else accs.Add(p);
        }
        if (phones.Count == 0 && accs.Count == 0) return null;

        var req = new CustomerRequest();
        req.def = def;
        if (def.prefersAccessory || phones.Count == 0)
        {
            if (accs.Count > 0)
            {
                var a = accs[rng.Next(accs.Count)];
                req.lines.Add(new CartLine { id = a.id, qty = 1 });
                if (accs.Count > 1 && rng.Next(100) < 35)
                {
                    ProductDef b = null;
                    for (int guard = 0; guard < 8 && b == null; guard++)
                    {
                        var c = accs[rng.Next(accs.Count)];
                        if (c.id != a.id) b = c;
                    }
                    if (b != null) req.lines.Add(new CartLine { id = b.id, qty = 1 });
                }
            }
            else
            {
                var ph = phones[rng.Next(phones.Count)];
                req.lines.Add(new CartLine { id = ph.id, qty = 1 });
            }
        }
        else
        {
            var ph = phones[rng.Next(phones.Count)];
            req.lines.Add(new CartLine { id = ph.id, qty = 1 });
            // AC showroom (UpgradeCatalog.AcComfort) raises the accessory add-on chance by 15% (neutral x1 without it)
            if (accs.Count > 0 && rng.Next(100) < Math.Round(def.accessoryChance * UpgradeCatalog.AccessoryAttachMult(state) * 100f))
            {
                var a = accs[rng.Next(accs.Count)];
                req.lines.Add(new CartLine { id = a.id, qty = 1 });
            }
        }
        if (req.lines.Count == 0) return null;
        req.paymentMode = rng.Next(100) < 55 ? "UPI" : "Cash";
        Recalculate(req, state);
        return req;
    }

    /// <summary>Re-reads live prices/margins and resets the bargaining position (ask + counters).</summary>
    public static void Recalculate(CustomerRequest req, ShopState state)
    {
        if (req == null || state == null) return;
        int subtotal = 0, profitBefore = 0, units = 0;
        for (int i = 0; i < req.lines.Count; i++)
        {
            var l = req.lines[i];
            var p = ShopCatalog.Find(l.id);
            if (p == null) continue;
            int price = state.PriceOf(l.id);
            subtotal += l.qty * price;
            profitBefore += l.qty * (price - p.cost);
            units += l.qty;
        }
        float marginPct = subtotal > 0 ? (profitBefore * 100f) / subtotal : 0f;
        int ask, min;
        // Phase 5 upgrades: Premium racks lower the opening ask by 4 points, Billing Pro raises the discount cap to 35%.
        // Without upgrades bonus = 0 and maxPct = 30, so the Phase 4 numbers are unchanged.
        int bonus = UpgradeCatalog.BargainAskReduction(state);
        int maxPct = UpgradeCatalog.MaxDiscountPct(state);
        CalcAsk(marginPct, req.def != null ? req.def.askFactor : 0.4f, req.def != null ? req.def.minFactor : 0.2f, out ask, out min, bonus, maxPct);
        req.subtotal = subtotal;
        req.units = units;
        req.askPct = ask;
        req.minAcceptPct = min;
        req.currentAskPct = ask;
        req.counterCount = 0;
        req.profitAtAsk = profitBefore - (int)Math.Round(subtotal * ask / 100.0, MidpointRounding.AwayFromZero);
    }

    /// <summary>Opening ask and lowest acceptable discount from the product margin (%). Always 0..30 and min &lt;= ask.</summary>
    public static void CalcAsk(float marginPct, float askFactor, float minFactor, out int askPct, out int minPct)
    {
        CalcAsk(marginPct, askFactor, minFactor, out askPct, out minPct, 0, ShopCatalog.MaxDiscountPct);
    }

    /// <summary>
    /// Phase 5 overload: askBonus knocks percentage points off the opening ask (Premium racks: 4),
    /// maxPct caps the ask (30, or 35 with Billing Pro). askBonus = 0 &amp; maxPct = 30 reproduce Phase 4 exactly.
    /// </summary>
    public static void CalcAsk(float marginPct, float askFactor, float minFactor, out int askPct, out int minPct, int askBonus, int maxPct)
    {
        if (maxPct < 1) maxPct = ShopCatalog.MaxDiscountPct;
        if (marginPct < 4f) { askPct = 0; minPct = 0; return; }
        int ask = (int)Math.Round(marginPct * askFactor, MidpointRounding.AwayFromZero) - Math.Max(0, askBonus);
        if (ask < 1) ask = 1;
        if (ask > maxPct) ask = maxPct;
        int min = (int)Math.Round(marginPct * minFactor, MidpointRounding.AwayFromZero);
        if (min < 0) min = 0;
        if (min > ask) min = ask;
        askPct = ask;
        minPct = min;
    }

    // ------------------------------------------------------------ bargaining rules
    /// <summary>
    /// Customer reaction to the shop's counter-offer (%).
    ///   Accept  -> pct = final discount to bill (never more than the customer's current ask)
    ///   Counter -> pct = the customer's revised (final) ask; the player can accept it or offer again
    ///   Walkout -> pct = 0; the customer leaves without buying
    /// </summary>
    public static OfferResult EvaluateOffer(CustomerRequest req, int offerPct, out int pct)
    {
        return EvaluateOffer(req, offerPct, ShopCatalog.MaxDiscountPct, out pct);
    }

    /// <summary>Phase 5 overload: maxPct is the highest bill discount the shop may offer (30, or 35 with Billing Pro).</summary>
    public static OfferResult EvaluateOffer(CustomerRequest req, int offerPct, int maxPct, out int pct)
    {
        pct = 0;
        if (req == null) return OfferResult.Walkout;
        if (maxPct < 1) maxPct = ShopCatalog.MaxDiscountPct;
        int offer = Clamp(offerPct, 0, maxPct);
        if (offer >= req.minAcceptPct)
        {
            pct = Math.Min(offer, req.currentAskPct);
            if (pct < req.minAcceptPct) pct = Math.Min(req.minAcceptPct, req.currentAskPct);
            return OfferResult.Accept;
        }
        // close to the customer's limit -> one polite counter at their final price
        if (req.counterCount == 0 && req.currentAskPct > req.minAcceptPct && offer >= req.minAcceptPct - 4)
        {
            req.counterCount++;
            req.currentAskPct = req.minAcceptPct;
            pct = req.minAcceptPct;
            return OfferResult.Counter;
        }
        return OfferResult.Walkout;
    }

    static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }

    // ------------------------------------------------------------ flavour text
    public static string AcceptReply(CustomerDef def, int pct)
    {
        string who = def != null ? def.personality : "";
        if (who == "Tough Negotiator") return pct > 0 ? ("Hmm... okay, " + pct + "% off. Deal!") : "Fine, full price. But it better be good!";
        if (who == "Impatient Techie") return pct > 0 ? ("Done! " + pct + "% off, pack it fast please.") : "Okay okay, full price. Just pack it quickly!";
        if (who == "Bargain Hunter") return pct > 0 ? ("Arre " + pct + "%? Chalo theek hai, deal!") : "No discount at all? Chalo, I'll still take it.";
        if (who == "Budget Saver") return pct > 0 ? ("Perfect! " + pct + "% off fits my budget.") : "Okay, I'll manage at full price.";
        if (who == "Loyal Regular") return pct > 0 ? ("Thank you! " + pct + "% off, I'll tell everyone about your shop.") : "Full price is fine for a trusted shop like yours.";
        return pct > 0 ? ("Thank you! " + pct + "% off is very fair.") : "That's fair, thank you!";
    }

    public static string CounterReply(CustomerDef def, int pct)
    {
        string who = def != null ? def.personality : "";
        if (who == "Impatient Techie") return "Too low! Make it " + pct + "% and I'll pay right now.";
        if (who == "Tough Negotiator") return "Not enough. " + pct + "% is my final price.";
        if (who == "Bargain Hunter") return "Arre itna kam? " + pct + "% karo, phir baat banti hai.";
        return "That's a bit low. Make it " + pct + "% and it's yours.";
    }

    public static string WalkoutReply(CustomerDef def)
    {
        string who = def != null ? def.personality : "";
        if (who == "Impatient Techie") return "Forget it, I don't have time for this. Bye!";
        if (who == "Tough Negotiator") return "That's a joke. I'll buy it somewhere else.";
        if (who == "Bargain Hunter") return "Bahut mehnga hai! I'll check the other shop.";
        return "Sorry, that's too low for me. I'll look elsewhere.";
    }

    public static string RefuseReply(CustomerDef def)
    {
        string who = def != null ? def.personality : "";
        if (who == "Impatient Techie") return "Wasted my time! I'm leaving.";
        if (who == "Polite Buyer") return "Oh... okay. Thank you anyway.";
        return "Hmph. Fine, I'll think about it.";
    }
}
