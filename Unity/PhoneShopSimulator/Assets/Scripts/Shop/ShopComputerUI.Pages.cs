using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>ShopComputerUI (partial) - page builders: Stock &amp; Pricing, Billing / POS, Bills &amp; Shop.</summary>
public partial class ShopComputerUI
{
    Text billCountText;

    // ================================================================ STOCK & PRICING
    void BuildStockPage(RectTransform page)
    {
        stockRows.Clear();
        Color hc = ColMuted;
        Label("H_Name", page, 24f, 4f, 420f, 28f, "PRODUCT", 17, hc, TextAnchor.MiddleLeft, true);
        Label("H_Cost", page, 452f, 4f, 124f, 28f, "COST", 17, hc, TextAnchor.MiddleRight, true);
        Label("H_Mrp", page, 582f, 4f, 124f, 28f, "MRP", 17, hc, TextAnchor.MiddleRight, true);
        Label("H_Price", page, 720f, 4f, 230f, 28f, "SELLING PRICE", 17, hc, TextAnchor.MiddleCenter, true);
        Label("H_Stock", page, 958f, 4f, 116f, 28f, "STOCK", 17, hc, TextAnchor.MiddleCenter, true);
        Label("H_Restock", page, 1088f, 4f, 214f, 28f, "RESTOCK (+10)", 17, hc, TextAnchor.MiddleCenter, true);
        Label("H_Margin", page, 1318f, 4f, 294f, 28f, "MARGIN", 17, hc, TextAnchor.MiddleLeft, true);

        stockScroll = MakeScroll("StockScroll", page, 8f, 38f, 1648f, 712f, out stockContent);
        float y = 0f;
        const float rowW = 1620f, rowH = 66f, gap = 6f;
        foreach (var p in ShopCatalog.Products)
        {
            string id = p.id;
            var r = new StockRowUi();
            r.id = id;
            var bg = Box("StockRow_" + id, stockContent, roundSprite, ColPanel, 0f, y, rowW, rowH, false);
            r.nameText = Label("Name", bg.transform, 16f, 7f, 420f, 28f, p.DisplayName, 23, ColText, TextAnchor.MiddleLeft, true);
            r.specText = Label("Spec", bg.transform, 16f, 36f, 420f, 22f, p.spec, 17, ColMuted, TextAnchor.MiddleLeft, false);
            r.costText = Label("Cost", bg.transform, 452f, 18f, 124f, 30f, "", 21, ColMuted, TextAnchor.MiddleRight, false);
            r.mrpText = Label("Mrp", bg.transform, 582f, 18f, 124f, 30f, "", 21, ColMuted, TextAnchor.MiddleRight, false);
            r.minusButton = MakeButton("Minus", bg.transform, 720f, 13f, 40f, 40f, "-", 26, ColPanelDark, ColText, () => OnPriceMinus(id));
            r.priceText = Label("Price", bg.transform, 764f, 14f, 142f, 38f, "", 25, ColGold, TextAnchor.MiddleCenter, true);
            r.plusButton = MakeButton("Plus", bg.transform, 910f, 13f, 40f, 40f, "+", 26, ColPanelDark, ColText, () => OnPricePlus(id));
            r.stockText = Label("Stock", bg.transform, 958f, 18f, 116f, 30f, "", 22, ColGreen, TextAnchor.MiddleCenter, true);
            r.restockButton = MakeButton("Restock", bg.transform, 1088f, 11f, 214f, 44f, "", 19, ColPanelDark, ColText, () => OnRestock(id));
            r.restockLabel = r.restockButton.GetComponentInChildren<Text>(true);
            r.marginText = Label("Margin", bg.transform, 1318f, 18f, 294f, 30f, "", 18, ColMuted, TextAnchor.MiddleLeft, false);
            stockRows[id] = r;
            y += rowH + gap;
        }
        stockContent.sizeDelta = new Vector2(0f, y);
        stockContent.anchoredPosition = Vector2.zero;
    }

    // ================================================================ BILLING / POS
    void BuildBillingPage(RectTransform page)
    {
        // ---------------- left: product picker
        Box("PickerCard", page, roundSprite, ColPanel, 0f, 0f, 780f, 754f, true);
        Label("PickerTitle", page, 20f, 12f, 360f, 30f, "ADD PRODUCTS TO BILL", 19, ColMuted, TextAnchor.MiddleLeft, true);
        Label("PickerHint", page, 360f, 13f, 400f, 28f, "Tap ADD to add 1 pc \u2022 prices from STOCK & PRICING", 15, ColMuted, TextAnchor.MiddleRight, false);
        pickerScroll = MakeScroll("PickerScroll", page, 12f, 50f, 756f, 692f, out pickerContent);
        pickerRows.Clear();
        float py = 0f;
        const float pRowW = 728f, pRowH = 52f, pGap = 4f;
        foreach (var p in ShopCatalog.Products)
        {
            string id = p.id;
            var r = new PickerRowUi();
            r.id = id;
            var bg = Box("PickerRow_" + id, pickerContent, roundSprite, ColPanelDark, 0f, py, pRowW, pRowH, false);
            r.nameText = Label("Name", bg.transform, 14f, 10f, 420f, 32f, p.DisplayName, 22, ColText, TextAnchor.MiddleLeft, false);
            r.infoText = Label("Info", bg.transform, 424f, 12f, 204f, 28f, "", 18, ColMuted, TextAnchor.MiddleRight, false);
            r.addButton = MakeButton("Add", bg.transform, 640f, 6f, 78f, 40f, "ADD", 20, ColOrange, Color.white, () => OnAddToCart(id));
            r.addLabel = r.addButton.GetComponentInChildren<Text>(true);
            pickerRows[id] = r;
            py += pRowH + pGap;
        }
        pickerContent.sizeDelta = new Vector2(0f, py);
        pickerContent.anchoredPosition = Vector2.zero;

        // ---------------- right: cart + bill
        Box("CartCard", page, roundSprite, ColPanel, 796f, 0f, 864f, 754f, true);
        Label("CartTitle", page, 816f, 12f, 220f, 30f, "CART / BILL", 19, ColMuted, TextAnchor.MiddleLeft, true);
        Label("CustLabel", page, 1070f, 16f, 120f, 28f, "Customer", 17, ColMuted, TextAnchor.MiddleRight, false);
        customerInput = MakeInput("CustomerInput", page, 1200f, 8f, 444f, 44f, "Walk-in Customer", 21, 28);

        cartScroll = MakeScroll("CartScroll", page, 808f, 62f, 840f, 320f, out cartContent);
        cartEmptyText = Label("CartEmpty", page, 824f, 172f, 800f, 84f, "Cart is empty.\nAdd a phone or accessory from the list on the left.", 22, ColMuted, TextAnchor.MiddleCenter, false, true, 1.1f);

        // totals (x 820..1230)
        const float tx = 820f, tw = 410f;
        Label("SubLabel", page, tx, 398f, tw, 30f, "Subtotal", 21, ColText, TextAnchor.MiddleLeft, false);
        subtotalValue = Label("SubVal", page, tx, 398f, tw, 30f, "", 21, ColText, TextAnchor.MiddleRight, true);
        discountLabel = Label("DiscLabel", page, tx, 432f, tw, 30f, "Discount (0%)", 21, ColText, TextAnchor.MiddleLeft, false);
        discountValue = Label("DiscVal", page, tx, 432f, tw, 30f, "", 21, ColText, TextAnchor.MiddleRight, true);
        Label("GstLabel", page, tx, 466f, tw, 30f, "GST 18% (incl.)", 21, ColText, TextAnchor.MiddleLeft, false);
        gstValue = Label("GstVal", page, tx, 466f, tw, 30f, "", 21, ColText, TextAnchor.MiddleRight, true);
        cgstSgstText = Label("CgstSgst", page, tx, 496f, tw, 24f, "", 16, ColMuted, TextAnchor.MiddleLeft, false);
        Box("TotalsDivider", page, null, new Color(1f, 1f, 1f, 0.12f), tx, 532f, tw, 2f, false);
        Label("GrandLabel", page, tx, 544f, 220f, 46f, "GRAND TOTAL", 25, ColText, TextAnchor.MiddleLeft, true);
        grandValue = Label("GrandVal", page, tx, 538f, tw, 52f, "", 36, ColGold, TextAnchor.MiddleRight, true);
        profitValue = Label("ProfitVal", page, tx, 600f, tw, 28f, "", 19, ColGreen, TextAnchor.MiddleLeft, false);

        // controls (x 1264..1644)
        const float cx = 1264f, cw = 380f;
        discCtlLabel = Label("DiscCtlLabel", page, cx, 398f, cw, 28f, "DISCOUNT %  (max 30%)", 17, ColMuted, TextAnchor.MiddleLeft, true);
        discMinusButton = MakeButton("DiscMinus", page, cx, 432f, 44f, 44f, "-", 26, ColPanelDark, ColText, OnDiscountMinus);
        discountText = Label("DiscText", page, cx + 48f, 434f, 96f, 40f, "0%", 26, ColGold, TextAnchor.MiddleCenter, true);
        discPlusButton = MakeButton("DiscPlus", page, cx + 148f, 432f, 44f, 44f, "+", 26, ColPanelDark, ColText, OnDiscountPlus);
        Label("DiscHint", page, cx + 208f, 438f, 172f, 32f, "5% steps", 17, ColMuted, TextAnchor.MiddleLeft, false);

        Label("PayLabel", page, cx, 488f, cw, 26f, "PAYMENT MODE", 17, ColMuted, TextAnchor.MiddleLeft, true);
        cashButton = MakeButton("CashBtn", page, cx, 518f, 182f, 44f, "CASH", 21, ColGreen, ColMuted, () => OnSetPayment("Cash"));
        upiButton = MakeButton("UpiBtn", page, cx + 194f, 518f, 186f, 44f, "UPI", 21, ColPanelDark, ColMuted, () => OnSetPayment("UPI"));
        cashButtonLabel = cashButton.GetComponentInChildren<Text>(true);
        upiButtonLabel = upiButton.GetComponentInChildren<Text>(true);

        completeSaleButton = MakeButton("CompleteSale", page, cx, 576f, cw, 78f, "COMPLETE SALE", 30, ColGreen, Color.white, OnCompleteSale);
        messageText = Label("Message", page, cx, 662f, cw, 84f, "", 19, ColMuted, TextAnchor.UpperLeft, false, true, 1.05f);
    }

    CartRowUi BuildCartRow(Transform parent, string id, ProductDef p, float y, float w, float h)
    {
        var r = new CartRowUi();
        r.id = id;
        var bg = Box("CartRow_" + id, parent, roundSprite, ColPanelDark, 0f, y, w, h, false);
        r.nameText = Label("Name", bg.transform, 12f, 9f, 300f, 30f, p.DisplayName, 21, ColText, TextAnchor.MiddleLeft, false);
        r.unitText = Label("Unit", bg.transform, 316f, 11f, 190f, 26f, "", 18, ColMuted, TextAnchor.MiddleLeft, false);
        r.minusButton = MakeButton("Minus", bg.transform, 512f, 5f, 38f, 38f, "-", 24, ColPanel, ColText, () => OnCartMinus(id));
        r.qtyText = Label("Qty", bg.transform, 552f, 9f, 40f, 30f, "1", 22, ColText, TextAnchor.MiddleCenter, true);
        r.plusButton = MakeButton("Plus", bg.transform, 594f, 5f, 38f, 38f, "+", 24, ColPanel, ColText, () => OnCartPlus(id));
        r.totalText = Label("Total", bg.transform, 636f, 10f, 116f, 28f, "", 21, ColGold, TextAnchor.MiddleRight, true);
        r.removeButton = MakeButton("Remove", bg.transform, 770f, 6f, 36f, 36f, "x", 20, ColRed, Color.white, () => OnCartRemove(id), circleSprite);
        cartRows[id] = r;
        return r;
    }

    void RebuildCartRows()
    {
        if (cartContent == null) return;
        ClearChildren(cartContent);
        cartRows.Clear();
        var st = manager.State;
        float y = 0f;
        const float rowH = 48f, gap = 4f, rowW = 812f;
        for (int i = 0; i < st.cart.Count; i++)
        {
            var line = st.cart[i];
            var p = st.Def(line.id);
            var it = st.Item(line.id);
            if (p == null || it == null) continue;
            var r = BuildCartRow(cartContent, line.id, p, y, rowW, rowH);
            r.unitText.text = line.qty + " x " + Money.Format(it.price);
            r.qtyText.text = line.qty.ToString();
            r.totalText.text = Money.Format(line.qty * it.price);
            r.plusButton.interactable = line.qty < it.stock;
            y += rowH + gap;
        }
        cartContent.sizeDelta = new Vector2(0f, Mathf.Max(0f, y));
        cartContent.anchoredPosition = Vector2.zero;
        if (cartEmptyText != null) cartEmptyText.gameObject.SetActive(st.cart.Count == 0);
    }

    // ================================================================ BILLS & SHOP
    void BuildBillsPage(RectTransform page)
    {
        // ---------------- bill history
        Box("HistoryCard", page, roundSprite, ColPanel, 0f, 0f, 448f, 754f, true);
        Label("HistoryTitle", page, 20f, 12f, 280f, 30f, "BILL HISTORY", 19, ColMuted, TextAnchor.MiddleLeft, true);
        billCountText = Label("HistoryCount", page, 250f, 13f, 180f, 28f, "", 16, ColMuted, TextAnchor.MiddleRight, false);
        billListScroll = MakeScroll("BillListScroll", page, 12f, 50f, 424f, 692f, out billListContent);
        billsEmptyText = Label("BillsEmpty", page, 24f, 170f, 400f, 90f, "No bills yet.\nComplete a sale in BILLING.", 20, ColMuted, TextAnchor.MiddleCenter, false, true, 1.1f);

        // ---------------- receipt paper
        Box("ReceiptCard", page, roundSprite, ColPanel, 466f, 0f, 560f, 754f, true);
        Label("ReceiptTitle", page, 486f, 12f, 280f, 30f, "RECEIPT", 19, ColMuted, TextAnchor.MiddleLeft, true);
        receiptMetaText = Label("ReceiptMeta", page, 790f, 14f, 218f, 28f, "", 16, ColMuted, TextAnchor.MiddleRight, false);
        var paper = Box("ReceiptPaper", page, roundSprite, ColPaper, 484f, 52f, 524f, 684f, true);
        receiptText = Label("ReceiptText", paper.transform, 22f, 16f, 486f, 656f, "", 18, ColInk, TextAnchor.UpperLeft, false, false, 1.02f);

        // ---------------- shop & save
        Box("ShopCard", page, roundSprite, ColPanel, 1042f, 0f, 618f, 754f, true);
        Label("ShopTitle", page, 1066f, 12f, 300f, 30f, "SHOP & SAVE", 19, ColMuted, TextAnchor.MiddleLeft, true);
        Label("NameLabel", page, 1066f, 60f, 300f, 24f, "SHOP NAME", 17, ColMuted, TextAnchor.MiddleLeft, true);
        shopNameInput = MakeInput("ShopNameInput", page, 1066f, 88f, 404f, 52f, "Phone Shop Simulator", 24, ShopCatalog.MaxNameLength);
        renameButton = MakeButton("RenameBtn", page, 1482f, 88f, 154f, 52f, "RENAME", 22, ColOrange, Color.white, OnRename);
        Label("NameHint", page, 1066f, 150f, 570f, 52f, "Updates the main signboard, showroom sign, warehouse sign, bills, receipts & online store.", 17, ColMuted, TextAnchor.UpperLeft, false, true, 1.05f);
        Box("ShopDiv1", page, null, new Color(1f, 1f, 1f, 0.12f), 1066f, 212f, 570f, 2f, false);
        Label("StatsLabel", page, 1066f, 224f, 300f, 24f, "SHOP STATS", 17, ColMuted, TextAnchor.MiddleLeft, true);
        statsText = Label("StatsText", page, 1066f, 254f, 570f, 152f, "", 20, ColText, TextAnchor.UpperLeft, false, false, 1.18f);

        saveButton = MakeButton("SaveBtn", page, 1066f, 424f, 178f, 60f, "SAVE GAME", 21, ColPanelDark, ColText, OnSaveNow);
        newDayButton = MakeButton("NewDayBtn", page, 1256f, 424f, 254f, 60f, "NEW DAY", 21, ColOrange, Color.white, OnNewDay);
        newDayLabel = newDayButton.GetComponentInChildren<Text>(true);
        resetButton = MakeButton("ResetBtn", page, 1522f, 424f, 114f, 60f, "RESET", 20, ColRed, Color.white, OnResetSave);

        statusMsgText = Label("StatusMsg", page, 1066f, 496f, 570f, 58f, "", 19, ColMuted, TextAnchor.UpperLeft, false, true, 1.05f);
        Box("ShopDiv2", page, null, new Color(1f, 1f, 1f, 0.12f), 1066f, 564f, 570f, 2f, false);
        Label("SaveLabel", page, 1066f, 576f, 300f, 24f, "SAVE FILE", 17, ColMuted, TextAnchor.MiddleLeft, true);
        saveInfoText = Label("SaveInfo", page, 1066f, 604f, 570f, 84f, "", 16, ColMuted, TextAnchor.UpperLeft, false, true, 1.1f);
        Label("ShopTip", page, 1066f, 716f, 570f, 28f, "Every sale, rename, restock & price change auto-saves.", 16, ColMuted, TextAnchor.MiddleLeft, false, true);
    }

    // ================================================================ STAFF & CUSTOMERS
    static readonly Color[] StaffAvatarColors =
    {
        new Color(0.86f, 0.38f, 0.16f, 1f), new Color(0.20f, 0.50f, 0.72f, 1f),
        new Color(0.24f, 0.60f, 0.38f, 1f), new Color(0.62f, 0.34f, 0.70f, 1f),
    };

    void BuildStaffPage(RectTransform page)
    {
        var all = StaffCatalog.All;
        for (int i = 0; i < all.Length; i++)
        {
            var def = all[i];
            float x = i * 512f;
            const float w = 496f, h = 754f;
            Box("StaffCard_" + def.id, page, roundSprite, ColPanel, x, 0f, w, h, true);

            // header band
            Box("Band", page, roundSprite, ColPanelDark, x + 10f, 10f, w - 20f, 140f, false);
            Color accent = StaffAvatarColors[i % StaffAvatarColors.Length];
            var avatar = Box("Avatar", page, circleSprite, accent, x + 24f, 36f, 88f, 88f, false);
            Label("Initials", avatar.transform, 0f, 0f, 88f, 88f, def.initials, 34, Color.white, TextAnchor.MiddleCenter, true);

            Label("Name", page, x + 128f, 30f, w - 148f, 36f, def.name, 28, ColText, TextAnchor.MiddleLeft, true);
            Label("Role", page, x + 128f, 68f, w - 148f, 28f, def.role.ToUpperInvariant(), 20, ColOrange, TextAnchor.MiddleLeft, true);
            Label("Shift", page, x + 128f, 98f, w - 148f, 24f, def.shift + "  \u2022  " + def.modelId, 16, ColMuted, TextAnchor.MiddleLeft, false);

            var badge = Box("Badge", page, roundSprite, ColPanel, x + w - 136f, 18f, 118f, 32f, false);
            var badgeText = Label("BadgeText", badge.transform, 0f, 0f, 118f, 32f, "NOT HIRED", 15, ColMuted, TextAnchor.MiddleCenter, true);
            Fill(badgeText.rectTransform, 0f, 0f, 0f, 0f);

            // salary line
            Label("SalaryLabel", page, x + 22f, 166f, 200f, 26f, "DAILY SALARY", 16, ColMuted, TextAnchor.MiddleLeft, true);
            Label("Salary", page, x + 22f, 190f, w - 44f, 44f, Money.Format(def.dailySalary) + "  / day", 34, ColGold, TextAnchor.MiddleLeft, true);
            Box("Div1", page, null, new Color(1f, 1f, 1f, 0.10f), x + 22f, 244f, w - 44f, 2f, false);

            // description
            Label("AboutLabel", page, x + 22f, 256f, 240f, 24f, "WHAT THEY DO", 16, ColMuted, TextAnchor.MiddleLeft, true);
            Label("Desc", page, x + 22f, 282f, w - 44f, 100f, def.description, 19, ColText, TextAnchor.UpperLeft, false, true, 1.08f);

            // perk box
            Box("PerkBox", page, roundSprite, ColPanelDark, x + 22f, 388f, w - 44f, 92f, false);
            Label("PerkLabel", page, x + 40f, 398f, 240f, 22f, "STAFF PERK", 15, ColGreen, TextAnchor.MiddleLeft, true);
            var perkText = Label("PerkText", page, x + 40f, 422f, w - 80f, 48f, def.perk, 18, ColText, TextAnchor.UpperLeft, false, true, 1.05f);

            // live status
            Label("InfoLabel", page, x + 22f, 494f, 240f, 24f, "LIVE STATUS", 16, ColMuted, TextAnchor.MiddleLeft, true);
            var status = Label("Status", page, x + 22f, 520f, w - 44f, 28f, "Not employed", 21, ColMuted, TextAnchor.MiddleLeft, true);
            var info = Label("Info", page, x + 22f, 552f, w - 44f, 72f, "", 17, ColMuted, TextAnchor.UpperLeft, false, true, 1.06f);

            // hire / fire button
            string id = def.id;
            Button btn = MakeButton("StaffBtn_" + def.id, page, x + 22f, 634f, w - 44f, 62f, "HIRE", 24, ColGreen, Color.white, () => OnToggleStaff(id));
            var btnLabel = btn.GetComponentInChildren<Text>(true);

            Label("Foot", page, x + 22f, 708f, w - 44f, 34f, "Salary is deducted automatically when you start a New Day.", 15, ColMuted, TextAnchor.MiddleLeft, false, true);

            var ui = new StaffCardUi { id = def.id, statusText = status, infoText = info, buttonLabel = btnLabel, badgeText = badgeText, perkText = perkText, button = btn };
            staffCards[def.id] = ui;
        }

        // ---------------- right summary card
        const float sx = 1024f, sw = 636f;
        Box("SummaryCard", page, roundSprite, ColPanel, sx, 0f, sw, 754f, true);
        Label("SummaryTitle", page, sx + 24f, 12f, 360f, 30f, "STAFF & CUSTOMERS", 19, ColMuted, TextAnchor.MiddleLeft, true);
        staffCountText = Label("StaffCount", page, sx + 24f, 44f, 300f, 46f, "0 / 2 hired", 34, ColText, TextAnchor.MiddleLeft, true);
        staffDailySalaryText = Label("DailySalary", page, sx + 316f, 50f, 296f, 38f, "Salaries  \u20B90 / day", 22, ColGold, TextAnchor.MiddleRight, true);
        Label("SummarySub", page, sx + 24f, 92f, sw - 48f, 24f, "Staff work automatically every day - hire them from the cards on the left.", 16, ColMuted, TextAnchor.MiddleLeft, false, true);
        Box("SumDiv1", page, null, new Color(1f, 1f, 1f, 0.12f), sx + 24f, 124f, sw - 48f, 2f, false);

        Label("StatsHead", page, sx + 24f, 136f, 300f, 24f, "BUSINESS STATS", 16, ColMuted, TextAnchor.MiddleLeft, true);
        staffStatsText = Label("StaffStats", page, sx + 24f, 164f, sw - 48f, 196f, "", 20, ColText, TextAnchor.UpperLeft, false, false, 1.22f);

        Box("HelperBox", page, roundSprite, ColPanelDark, sx + 24f, 368f, sw - 48f, 84f, false);
        Label("HelperHead", page, sx + 42f, 377f, 300f, 22f, "RAMESH'S LAST RESTOCK", 15, ColGreen, TextAnchor.MiddleLeft, true);
        helperInfoText = Label("HelperInfo", page, sx + 42f, 401f, sw - 84f, 44f, "", 17, ColText, TextAnchor.UpperLeft, false, true, 1.04f);

        Box("SumDiv2", page, null, new Color(1f, 1f, 1f, 0.12f), sx + 24f, 466f, sw - 48f, 2f, false);
        Label("HowHead", page, sx + 24f, 478f, 300f, 24f, "HOW CUSTOMERS & BARGAINING WORK", 16, ColMuted, TextAnchor.MiddleLeft, true);
        staffHowText = Label("StaffHow", page, sx + 24f, 506f, sw - 48f, 236f,
            "\u2022  Shoppers walk in from the bazaar when you are near the shop, browse the displays and queue at the billing counter.\n" +
            "\u2022  Go to the waiting customer and press SERVE (or E) to open the bargain panel. Offer a discount, accept their ask, or refuse.\n" +
            "\u2022  Offer too low and they counter once, then walk out. If the counter is too slow, they leave on their own.\n" +
            "\u2022  Hired staff are paid at New Day. Fire them any time - they leave the shop immediately.",
            17, ColMuted, TextAnchor.UpperLeft, false, true, 1.08f);
    }

    void OnToggleStaff(string id)
    {
        var def = StaffCatalog.Find(id);
        if (def == null || manager == null) return;
        if (manager.State.IsEmployed(id))
        {
            string err;
            if (manager.FireEmployee(id, out err))
                SetMessage(def.name + " (" + def.role + ") was let go  \u2022  salaries now " + Money.Format(manager.State.DailySalaryTotal) + " / day", false);
            else
                SetMessage(err, true);
        }
        else
        {
            string err;
            if (manager.HireEmployee(id, out err))
                SetMessage("Hired " + def.name + " as " + def.role + "  \u2022  " + Money.Format(def.dailySalary) + " / day  \u2022  salaries now " + Money.Format(manager.State.DailySalaryTotal) + " / day", false);
            else
                SetMessage(err, true);
        }
        RefreshAll();
    }

    void RefreshStaff()
    {
        if (manager == null || manager.State == null) return;
        var st = manager.State;
        var all = StaffCatalog.All;
        int hired = 0;
        for (int i = 0; i < all.Length; i++)
        {
            var def = all[i];
            StaffCardUi c;
            if (!staffCards.TryGetValue(def.id, out c) || c == null) continue;
            bool emp = st.IsEmployed(def.id);
            if (emp) hired++;
            if (c.badgeText != null)
            {
                c.badgeText.text = emp ? "HIRED" : "NOT HIRED";
                c.badgeText.color = emp ? ColOkText : ColMuted;
                var badgeImg = c.badgeText.transform.parent != null ? c.badgeText.transform.parent.GetComponent<Image>() : null;
                if (badgeImg != null) badgeImg.color = emp ? new Color(0.10f, 0.30f, 0.20f, 1f) : ColPanel;
            }
            if (c.statusText != null)
            {
                c.statusText.text = emp ? ("On duty  \u2022  " + def.role) : "Not employed";
                c.statusText.color = emp ? ColOkText : ColMuted;
            }
            if (c.infoText != null)
            {
                if (def.id == StaffCatalog.CashierId)
                {
                    if (emp)
                    {
                        string lastSale = st.staffSales > 0 ? "She auto-bills the next customer who waits at the counter." : "No staff sales yet - a customer waiting at the counter will be billed by Priya.";
                        c.infoText.text = "On duty at the billing counter.\nSales closed by Priya: " + st.staffSales + "  \u2022  Revenue: " + Money.Format(st.staffRevenue) + "\n" + lastSale;
                    }
                    else
                    {
                        c.infoText.text = "Hire Priya to keep the counter open while you manage stock or help other customers.\nSalary: " + Money.Format(def.dailySalary) + " every New Day.";
                    }
                }
                else
                {
                    if (emp)
                    {
                        string last = string.IsNullOrEmpty(manager.LastHelperRestockSummary) ? "No items needed restocking on the last New Day." : ("Last New Day: " + manager.LastHelperRestockSummary + "  \u2022  spent " + Money.Format(manager.LastHelperRestockSpend));
                        c.infoText.text = "Walks the shop floor near the stockroom doorway.\n" + last;
                    }
                    else
                    {
                        c.infoText.text = "Hire Ramesh to keep low stock topped up automatically at the start of every day.\nSalary: " + Money.Format(def.dailySalary) + " every New Day.";
                    }
                }
            }
            if (c.button != null)
            {
                c.buttonLabel.text = emp ? "FIRE  \u2022  " + def.name.Split(' ')[0] : "HIRE  \u2022  " + Money.Format(def.dailySalary) + " / day";
                var img = c.button.targetGraphic as Image;
                if (img != null) img.color = emp ? ColRed : ColGreen;
            }
        }
        if (staffCountText != null) staffCountText.text = hired + " / " + all.Length + " hired";
        if (staffDailySalaryText != null) staffDailySalaryText.text = "Salaries  " + Money.Format(st.DailySalaryTotal) + " / day";
        if (staffStatsText != null)
        {
            staffStatsText.text =
                "Customers served: " + st.customersServed + "   \u2022   Walked out: " + st.customersWalkedOut + "\n" +
                "Sales closed by staff: " + st.staffSales + "   \u2022   Revenue: " + Money.Format(st.staffRevenue) + "\n" +
                "Salaries paid so far: " + Money.Format(st.totalSalaryPaid) + "\n" +
                "Daily expense: rent " + Money.Format(st.EffectiveDailyExpense) + " + salaries " + Money.Format(st.DailySalaryTotal) + " = " + Money.Format(st.EffectiveDailyExpense + st.DailySalaryTotal) + "\n" +
                "Cash in hand: " + Money.Format(st.cash);
        }
        if (helperInfoText != null)
        {
            if (!st.IsEmployed(StaffCatalog.StockHelperId))
                helperInfoText.text = "Hire Ramesh Yadav to auto-restock products with 3 pcs or less (+10 pcs) every New Day.";
            else if (manager.LastHelperRestockCount > 0)
                helperInfoText.text = "Restocked " + manager.LastHelperRestockCount + (manager.LastHelperRestockCount == 1 ? " item" : " items") + " (+" + manager.LastHelperRestockUnits + " pcs) for " + Money.Format(manager.LastHelperRestockSpend) + " on Day " + st.day + ".\n" + manager.LastHelperRestockSummary;
            else
                helperInfoText.text = "On duty. Products with 3 pcs or less will be restocked (+10 pcs) automatically next New Day.";
        }
    }

    // ================================================================ ORDERS (supplier deliveries)
    void BuildOrdersPage(RectTransform page)
    {
        ordersStatusText = Label("OrdersStatus", page, 24f, 4f, 1600f, 28f, "Order stock and the van delivers the boxes to your warehouse", 17, ColGold, TextAnchor.MiddleLeft, false);

        Color hc = ColMuted;
        Label("H_Product", page, 24f, 34f, 430f, 26f, "PRODUCT", 16, hc, TextAnchor.MiddleLeft, true);
        Label("H_Stock", page, 470f, 34f, 100f, 26f, "STOCK", 16, hc, TextAnchor.MiddleCenter, true);
        Label("H_Qty", page, 580f, 34f, 210f, 26f, "ORDER QTY", 16, hc, TextAnchor.MiddleCenter, true);
        Label("H_Total", page, 800f, 34f, 330f, 26f, "TOTAL (INCL. " + Money.Format(DeliveryCatalog.DeliveryFee) + " FEE)", 16, hc, TextAnchor.MiddleRight, true);
        Label("H_Action", page, 1180f, 34f, 250f, 26f, "PLACE ORDER", 16, hc, TextAnchor.MiddleCenter, true);

        ordersScroll = MakeScroll("OrdersScroll", page, 8f, 66f, 1648f, 686f, out ordersContent);
        float y = 0f;
        const float rowW = 1620f, rowH = 62f, gap = 6f;
        foreach (var p in ShopCatalog.Products)
        {
            string id = p.id;
            var r = new OrderRowUi();
            r.id = id;
            var bg = Box("OrderRow_" + id, ordersContent, roundSprite, ColPanel, 0f, y, rowW, rowH, false);
            r.nameText = Label("Name", bg.transform, 16f, 6f, 430f, 26f, p.DisplayName, 21, ColText, TextAnchor.MiddleLeft, true);
            r.specText = Label("Spec", bg.transform, 16f, 33f, 430f, 20f, p.spec, 15, ColMuted, TextAnchor.MiddleLeft, false);
            r.stockText = Label("Stock", bg.transform, 470f, 18f, 100f, 26f, "", 19, ColGreen, TextAnchor.MiddleCenter, true);
            r.minusButton = MakeButton("Minus", bg.transform, 580f, 11f, 44f, 40f, "-", 24, ColPanelDark, ColText, () => OnOrderQtyStep(id, -1));
            r.qtyText = Label("Qty", bg.transform, 632f, 14f, 96f, 34f, DeliveryCatalog.QtyMin.ToString(), 22, ColGold, TextAnchor.MiddleCenter, true);
            r.plusButton = MakeButton("Plus", bg.transform, 736f, 11f, 44f, 40f, "+", 24, ColPanelDark, ColText, () => OnOrderQtyStep(id, 1));
            r.priceText = Label("Price", bg.transform, 800f, 18f, 330f, 26f, "", 17, ColMuted, TextAnchor.MiddleRight, false);
            r.orderButton = MakeButton("Order", bg.transform, 1180f, 9f, 250f, 44f, "PLACE ORDER", 17, ColGreen, Color.white, () => OnPlaceOrder(id));
            r.buttonLabel = r.orderButton.GetComponentInChildren<Text>(true);
            orderRows[id] = r;
            y += rowH + gap;
        }
        ordersContent.sizeDelta = new Vector2(0f, y);
        ordersContent.anchoredPosition = Vector2.zero;
    }
}
