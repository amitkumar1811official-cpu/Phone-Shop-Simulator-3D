using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>ShopComputerUI (partial) - palette, runtime sprites, layout helpers, window frame, header &amp; tabs.</summary>
public partial class ShopComputerUI
{
    // ------------------------------------------------------------ palette
    static readonly Color ColWindow = new Color(0.047f, 0.063f, 0.102f, 0.985f);
    static readonly Color ColHeader = new Color(0.030f, 0.042f, 0.072f, 1f);
    static readonly Color ColPanel = new Color(0.078f, 0.102f, 0.165f, 1f);
    static readonly Color ColPanelDark = new Color(0.052f, 0.070f, 0.115f, 1f);
    static readonly Color ColRowSelected = new Color(0.16f, 0.23f, 0.38f, 1f);
    static readonly Color ColGold = new Color(1.0f, 0.80f, 0.34f, 1f);
    static readonly Color ColOrange = new Color(1.0f, 0.50f, 0.08f, 1f);
    static readonly Color ColGreen = new Color(0.16f, 0.62f, 0.36f, 1f);
    static readonly Color ColRed = new Color(0.86f, 0.30f, 0.27f, 1f);
    static readonly Color ColText = new Color(0.94f, 0.96f, 1f, 1f);
    static readonly Color ColMuted = new Color(0.62f, 0.68f, 0.80f, 1f);
    static readonly Color ColOkText = new Color(0.50f, 0.92f, 0.62f, 1f);
    static readonly Color ColErrText = new Color(1.0f, 0.50f, 0.44f, 1f);
    static readonly Color ColPaper = new Color(0.965f, 0.945f, 0.90f, 1f);
    static readonly Color ColInk = new Color(0.09f, 0.09f, 0.11f, 1f);
    static readonly Color ColInputBg = new Color(0.030f, 0.042f, 0.072f, 1f);

    const float WinW = 1700f, WinH = 930f, HeaderH = 86f, ContentX = 20f, ContentY = 158f, ContentW = 1660f, ContentH = 754f;

    // ------------------------------------------------------------ runtime sprites
    Sprite MakeRoundSprite(int size, int radius, string spriteName)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = spriteName;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float half = size * 0.5f;
        float r = Mathf.Min(radius, half - 1f);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - half) - (half - 1f - r);
                float dy = Mathf.Abs(y + 0.5f - half) - (half - 1f - r);
                float ox = Mathf.Max(dx, 0f), oy = Mathf.Max(dy, 0f);
                float dist = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(dx, dy), 0f) - r;
                float a = Mathf.Clamp01(0.5f - dist);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        float b = Mathf.Min(r + 1.5f, half);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
    }

    // ------------------------------------------------------------ layout helpers
    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Fill(RectTransform rt, float l, float b, float r, float t)
    {
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(l, b); rt.offsetMax = new Vector2(-r, -t);
    }

    /// <summary>Anchor to the top-left of the parent; y grows DOWN from the parent's top edge.</summary>
    static void TL(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
    }

    /// <summary>Anchor to the top-right of the parent; right = distance from the right edge, y grows DOWN.</summary>
    static void TR(RectTransform rt, float right, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(1f, 1f); rt.anchorMax = new Vector2(1f, 1f); rt.pivot = new Vector2(1f, 1f);
        rt.anchoredPosition = new Vector2(-right, -y); rt.sizeDelta = new Vector2(w, h);
    }

    static void CC(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
    }

    static void ClearChildren(Transform t)
    {
        if (t == null) return;
        for (int i = t.childCount - 1; i >= 0; i--)
        {
            var c = t.GetChild(i).gameObject;
            c.SetActive(false);
            UnityEngine.Object.Destroy(c);
        }
    }

    Image Box(string name, Transform parent, Sprite sprite, Color color, float x, float y, float w, float h, bool raycast)
    {
        var rt = NewUI(name, parent);
        TL(rt, x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.raycastTarget = raycast;
        if (sprite != null) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
        return img;
    }

    Text Label(string name, Transform parent, float x, float y, float w, float h, string text, int size, Color color, TextAnchor align, bool bold, bool wrap = false, float lineSpacing = 1f)
    {
        var rt = NewUI(name, parent);
        TL(rt, x, y, w, h);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        t.raycastTarget = false;
        t.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        t.lineSpacing = lineSpacing;
        return t;
    }

    Button MakeButton(string name, Transform parent, float x, float y, float w, float h, string label, int fontSize, Color bg, Color textColor, UnityAction onClick, Sprite sprite = null, bool bold = true)
    {
        var img = Box(name, parent, sprite != null ? sprite : roundSprite, bg, x, y, w, h, true);
        var btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var cb = btn.colors;
        cb.normalColor = Color.white;
        cb.highlightedColor = new Color(1.10f, 1.10f, 1.10f, 1f);
        cb.pressedColor = new Color(0.78f, 0.78f, 0.78f, 1f);
        cb.selectedColor = Color.white;
        cb.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
        cb.fadeDuration = 0.06f;
        btn.colors = cb;
        var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
        if (onClick != null) btn.onClick.AddListener(onClick);
        btn.onClick.AddListener(AudioDirector.ClickStatic);   // Phase 5 - UI click SFX
        var t = Label("Label", img.transform, 0f, 0f, w, h, label, fontSize, textColor, TextAnchor.MiddleCenter, bold);
        Fill(t.rectTransform, 2f, 0f, 2f, 0f);
        return btn;
    }

    InputField MakeInput(string name, Transform parent, float x, float y, float w, float h, string placeholderText, int fontSize, int charLimit)
    {
        var bg = Box(name, parent, roundSprite, ColInputBg, x, y, w, h, true);
        var input = bg.gameObject.AddComponent<InputField>();
        input.targetGraphic = bg;
        var ph = Label("Placeholder", bg.transform, 0f, 0f, w, h, placeholderText, fontSize, new Color(0.48f, 0.54f, 0.66f, 0.9f), TextAnchor.MiddleLeft, false);
        Fill(ph.rectTransform, 16f, 0f, 12f, 0f);
        ph.fontStyle = FontStyle.Italic;
        var txt = Label("Text", bg.transform, 0f, 0f, w, h, "", fontSize, ColText, TextAnchor.MiddleLeft, false);
        Fill(txt.rectTransform, 16f, 0f, 12f, 0f);
        txt.supportRichText = false;
        txt.horizontalOverflow = HorizontalWrapMode.Wrap;
        input.textComponent = txt;
        input.placeholder = ph;
        input.characterLimit = charLimit;
        input.lineType = InputField.LineType.SingleLine;
        input.contentType = InputField.ContentType.Standard;
        input.caretWidth = 2;
        input.customCaretColor = true;
        input.caretColor = ColGold;
        input.selectionColor = new Color(1f, 0.6f, 0.2f, 0.35f);
        input.text = "";
        return input;
    }

    ScrollRect MakeScroll(string name, Transform parent, float x, float y, float w, float h, out RectTransform content)
    {
        var rootRt = NewUI(name, parent);
        TL(rootRt, x, y, w, h);
        var rootImg = rootRt.gameObject.AddComponent<Image>();
        rootImg.color = new Color(0f, 0f, 0f, 0f);
        rootImg.raycastTarget = true;
        var scroll = rootRt.gameObject.AddComponent<ScrollRect>();

        var viewport = NewUI("Viewport", rootRt);
        Fill(viewport, 0f, 0f, 22f, 0f);
        viewport.gameObject.AddComponent<RectMask2D>();

        content = NewUI("Content", viewport);
        content.anchorMin = new Vector2(0f, 1f);
        content.anchorMax = new Vector2(1f, 1f);
        content.pivot = new Vector2(0.5f, 1f);
        content.anchoredPosition = Vector2.zero;
        content.sizeDelta = new Vector2(0f, 0f);

        var sbRt = NewUI("Scrollbar", rootRt);
        sbRt.anchorMin = new Vector2(1f, 0f); sbRt.anchorMax = new Vector2(1f, 1f); sbRt.pivot = new Vector2(1f, 0.5f);
        sbRt.sizeDelta = new Vector2(12f, 0f); sbRt.anchoredPosition = new Vector2(-2f, 0f);
        var sbBg = sbRt.gameObject.AddComponent<Image>();
        sbBg.sprite = roundSprite; sbBg.type = Image.Type.Sliced; sbBg.pixelsPerUnitMultiplier = 1f;
        sbBg.color = new Color(1f, 1f, 1f, 0.07f); sbBg.raycastTarget = true;
        var sb = sbRt.gameObject.AddComponent<Scrollbar>();
        var area = NewUI("SlidingArea", sbRt);
        Fill(area, 0f, 0f, 0f, 0f);
        var handle = NewUI("Handle", area);
        Fill(handle, 0f, 0f, 0f, 0f);
        var hImg = handle.gameObject.AddComponent<Image>();
        hImg.sprite = roundSprite; hImg.type = Image.Type.Sliced; hImg.pixelsPerUnitMultiplier = 1f;
        hImg.color = new Color(1f, 1f, 1f, 0.30f); hImg.raycastTarget = true;
        sb.handleRect = handle; sb.targetGraphic = hImg; sb.direction = Scrollbar.Direction.BottomToTop;

        scroll.content = content;
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 42f;
        scroll.inertia = true;
        scroll.verticalScrollbar = sb;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.Permanent;
        scroll.verticalScrollbarSpacing = 2f;
        return scroll;
    }

    // ------------------------------------------------------------ window
    void BuildUi()
    {
        if (built) return;
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) { Debug.LogWarning("SHOP_UI_NO_CANVAS"); return; }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        try
        {
            if (font != null && font.dynamic && !font.HasCharacter('\u20B9')) { Money.Symbol = "Rs. "; Debug.Log("SHOP_UI_CURRENCY_FALLBACK font has no rupee glyph -> Rs."); }
        }
        catch (Exception) { }
        roundSprite = MakeRoundSprite(64, 18, "ShopRound");
        circleSprite = MakeRoundSprite(64, 31, "ShopCircle");

        panelRoot = NewUI("ShopPanel", canvas.transform);
        Fill(panelRoot, 0f, 0f, 0f, 0f);
        var dim = panelRoot.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.64f);
        dim.raycastTarget = true;
        if (hud != null && hud.fadeImage != null)
        {
            int idx = hud.fadeImage.transform.GetSiblingIndex();
            for (int i = 0; i < canvas.transform.childCount; i++)
            {
                if (canvas.transform.GetChild(i).name == "BargainPanel" && i < idx) { idx = i; break; }
            }
            panelRoot.SetSiblingIndex(idx);   // below the fade overlay and any BargainPanel, above all HUD elements
        }

        windowRect = NewUI("Window", panelRoot);
        CC(windowRect, 0f, 0f, WinW, WinH);
        var winImg = windowRect.gameObject.AddComponent<Image>();
        winImg.sprite = roundSprite; winImg.type = Image.Type.Sliced; winImg.pixelsPerUnitMultiplier = 1f;
        winImg.color = ColWindow; winImg.raycastTarget = true;

        BuildHeader();
        BuildTabs();

        var sp = NewUI("StockPage", windowRect);
        Fill(sp, ContentX, WinH - ContentY - ContentH, ContentX, ContentY);
        stockPage = sp.gameObject;
        BuildStockPage(sp);

        var bp = NewUI("BillingPage", windowRect);
        Fill(bp, ContentX, WinH - ContentY - ContentH, ContentX, ContentY);
        billingPage = bp.gameObject;
        BuildBillingPage(bp);

        var rp = NewUI("BillsPage", windowRect);
        Fill(rp, ContentX, WinH - ContentY - ContentH, ContentX, ContentY);
        billsPage = rp.gameObject;
        BuildBillsPage(rp);

        var stf = NewUI("StaffPage", windowRect);
        Fill(stf, ContentX, WinH - ContentY - ContentH, ContentX, ContentY);
        staffPage = stf.gameObject;
        BuildStaffPage(stf);

        var upg = NewUI("UpgradesPage", windowRect);
        Fill(upg, ContentX, WinH - ContentY - ContentH, ContentX, ContentY);
        upgradesPage = upg.gameObject;
        BuildUpgradesPage(upg);

        var ord = NewUI("OrdersPage", windowRect);
        Fill(ord, ContentX, WinH - ContentY - ContentH, ContentX, ContentY);
        ordersPage = ord.gameObject;
        BuildOrdersPage(ord);

        built = true;
        FitWindowToCanvas();
    }

    void BuildHeader()
    {
        Box("Header", windowRect, roundSprite, ColHeader, 2f, 2f, WinW - 4f, HeaderH - 4f, false);
        Label("Title", windowRect, 28f, 10f, 330f, 42f, "SHOP COMPUTER", 34, ColText, TextAnchor.MiddleLeft, true);
        headerShopText = Label("HeaderShop", windowRect, 356f, 13f, 760f, 38f, "PHONE SHOP SIMULATOR", 28, ColGold, TextAnchor.MiddleLeft, true);
        headerInfoText = Label("HeaderInfo", windowRect, 28f, 52f, 820f, 24f, "", 16, ColMuted, TextAnchor.MiddleLeft, false);

        closeButton = MakeButton("CloseButton", windowRect, 0f, 0f, 56f, 56f, "X", 30, ColRed, Color.white, Close, circleSprite);
        TR((RectTransform)closeButton.transform, 20f, 15f, 56f, 56f);

        var cashPill = Box("CashPill", windowRect, roundSprite, ColPanel, 0f, 0f, 330f, 48f, false);
        TR((RectTransform)cashPill.transform, 92f, 19f, 330f, 48f);
        cashText = Label("CashText", cashPill.transform, 0f, 0f, 330f, 48f, "CASH  \u20B90", 23, ColText, TextAnchor.MiddleCenter, true);
        Fill(cashText.rectTransform, 0f, 0f, 0f, 0f);

        var dayPill = Box("DayPill", windowRect, roundSprite, ColPanel, 0f, 0f, 180f, 48f, false);
        TR((RectTransform)dayPill.transform, 436f, 19f, 180f, 48f);
        dayText = Label("DayText", dayPill.transform, 0f, 0f, 180f, 48f, "DAY 1", 23, ColGold, TextAnchor.MiddleCenter, true);
        Fill(dayText.rectTransform, 0f, 0f, 0f, 0f);
    }

    void BuildTabs()
    {
        // Phase 6: six tabs (ONLINE ORDERS added) - compressed to stay clear of the right-aligned tip.
        tabStockButton = MakeButton("TabStock", windowRect, 20f, 96f, 212f, 48f, "STOCK & PRICING", 16, ColPanel, ColMuted, () => SelectTab(ShopTab.Stock));
        tabBillingButton = MakeButton("TabBilling", windowRect, 237f, 96f, 212f, 48f, "BILLING / POS", 16, ColPanel, ColMuted, () => SelectTab(ShopTab.Billing));
        tabBillsButton = MakeButton("TabBills", windowRect, 454f, 96f, 212f, 48f, "BILLS & SHOP", 16, ColPanel, ColMuted, () => SelectTab(ShopTab.Bills));
        tabStaffButton = MakeButton("TabStaff", windowRect, 671f, 96f, 212f, 48f, "STAFF & CUSTOMERS", 14, ColPanel, ColMuted, () => SelectTab(ShopTab.Staff));
        tabUpgradesButton = MakeButton("TabUpgrades", windowRect, 888f, 96f, 212f, 48f, "UPGRADES", 16, ColPanel, ColMuted, () => SelectTab(ShopTab.Upgrades));
        tabOrdersButton = MakeButton("TabOrders", windowRect, 1105f, 96f, 212f, 48f, "ONLINE ORDERS", 16, ColPanel, ColMuted, () => SelectTab(ShopTab.Orders));
        string tip = (hud != null && hud.IsTouchPlatform) ? "Tap a tab  \u2022  Tap X to close" : "E: open  \u2022  ESC or X: close  \u2022  Click tabs";
        var t = Label("TabTip", windowRect, 0f, 0f, 320f, 48f, tip, 15, ColMuted, TextAnchor.MiddleRight, false);
        TR(t.rectTransform, 26f, 96f, 320f, 48f);
    }
}
