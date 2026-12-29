using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Phase 4 - the haggling panel shown when the player serves a customer waiting at the billing counter.
/// Built at runtime with uGUI on the shared HUD canvas (same 1920x1080 landscape scaling as the HUD &amp;
/// Shop Computer). While open, BargainUI.ModalOpen is true (player movement + E-key/touch interact pause)
/// and the customer's patience timer is paused (their agent stays in the Bargaining phase).
/// Flow: customer asks X% off -> player steps an offer (0..X, 1% steps) -> Offer:
///   offer &gt;= customer's hidden minimum -> SALE (bill printed, stock/cash/stats updated)
///   close to the minimum (within 4%) and first time -> customer counters once at their final price
///   otherwise -> customer walks out with no sale.
/// "ACCEPT ASK" closes the sale at the customer's current ask; "REFUSE" ends in a walkout.
/// Results stay on screen for 1.8s and close automatically; X / ESC / "TALK LATER" closes without a deal.
/// </summary>
public class BargainUI : MonoBehaviour
{
    // ------------------------------------------------------------ palette (matches ShopComputerUI)
    static readonly Color ColWindow = new Color(0.047f, 0.063f, 0.102f, 0.985f);
    static readonly Color ColHeader = new Color(0.030f, 0.042f, 0.072f, 1f);
    static readonly Color ColPanel = new Color(0.078f, 0.102f, 0.165f, 1f);
    static readonly Color ColPanelDark = new Color(0.052f, 0.070f, 0.115f, 1f);
    static readonly Color ColGold = new Color(1.0f, 0.80f, 0.34f, 1f);
    static readonly Color ColOrange = new Color(1.0f, 0.50f, 0.08f, 1f);
    static readonly Color ColGreen = new Color(0.16f, 0.62f, 0.36f, 1f);
    static readonly Color ColRed = new Color(0.86f, 0.30f, 0.27f, 1f);
    static readonly Color ColText = new Color(0.94f, 0.96f, 1f, 1f);
    static readonly Color ColMuted = new Color(0.62f, 0.68f, 0.80f, 1f);
    static readonly Color ColOkText = new Color(0.50f, 0.92f, 0.62f, 1f);
    static readonly Color ColErrText = new Color(1.0f, 0.50f, 0.44f, 1f);
    static readonly Color ColResultOk = new Color(0.08f, 0.26f, 0.17f, 1f);
    static readonly Color ColResultBad = new Color(0.30f, 0.11f, 0.11f, 1f);

    const float WinW = 1520f, WinH = 880f;

    [Header("Refs (wired by Phase4Setup)")]
    public CustomerDirector director;
    public ShopManager manager;
    public GameHUD hud;

    /// <summary>True while the bargaining panel is open (read by PlayerController / GameHUD / CustomerDirector).</summary>
    public static bool ModalOpen { get; private set; }

    public bool IsOpen { get; private set; }
    public bool IsBuilt { get { return built; } }
    public CustomerAgent ActiveCustomer { get; private set; }
    public CustomerRequest ActiveRequest { get { return ActiveCustomer != null ? ActiveCustomer.request : null; } }
    public int OfferPct { get; private set; }
    public bool ResultActive { get; private set; }
    public OfferResult LastResult { get; private set; }
    public BillRecord LastBill { get; private set; }
    public string LastReply { get; private set; }
    public string LastError { get; private set; }
    public float ResultCloseRemaining { get { return resultCloseRemaining; } }
    public int OpenCount { get; private set; }
    public int AcceptedCount { get; private set; }
    public int CounterCount { get; private set; }
    public int WalkoutCount { get; private set; }
    public int RefusedCount { get; private set; }
    public int CancelledCount { get; private set; }
    public float ResultHoldSeconds = 1.8f;

    // ------------------------------------------------------------ UI accessors (tests)
    public RectTransform PanelRoot { get { return panelRoot; } }
    public RectTransform WindowRect { get { return windowRect; } }
    public Text HeaderNameText { get { return headerNameText; } }
    public Text HeaderPatienceText { get { return headerPatienceText; } }
    public Text NameText { get { return nameText; } }
    public Text PersonalityText { get { return personalityText; } }
    public Text PatienceText { get { return patienceText; } }
    public Text GreetingText { get { return greetingText; } }
    public Text ItemsText { get { return itemsText; } }
    public Text PaymentText { get { return paymentText; } }
    public Text AskText { get { return askText; } }
    public Text AskHintText { get { return askHintText; } }
    public Text ReplyText { get { return replyText; } }
    public Text OfferText { get { return offerText; } }
    public Text StepHintText { get { return stepHintText; } }
    public Text SubtotalText { get { return subtotalValue; } }
    public Text DiscountCaptionText { get { return discountCaption; } }
    public Text DiscountValueText { get { return discountValue; } }
    public Text GstText { get { return gstValue; } }
    public Text GrandText { get { return grandValue; } }
    public Text ProfitText { get { return profitValue; } }
    public Text StockNoteText { get { return stockNote; } }
    public Text ResultText { get { return resultText; } }
    public Text OfferButtonLabel { get { return offerButtonLabel; } }
    public Text AcceptAskLabel { get { return acceptAskLabel; } }
    public Button MinusButton { get { return minusButton; } }
    public Button PlusButton { get { return plusButton; } }
    public Button ResetOfferButton { get { return resetButton; } }
    public Button MatchAskButton { get { return matchButton; } }
    public Button OfferButton { get { return offerButton; } }
    public Button AcceptAskButton { get { return acceptAskButton; } }
    public Button RefuseButton { get { return refuseButton; } }
    public Button TalkLaterButton { get { return talkLaterButton; } }
    public Button CloseButton { get { return closeButton; } }
    public Image ResultBoxImage { get { return resultBox; } }

    // ------------------------------------------------------------ runtime state
    bool built;
    Canvas canvas;
    Font font;
    Sprite roundSprite, circleSprite;
    RectTransform panelRoot, windowRect;
    Text headerNameText, headerPatienceText, nameText, personalityText, patienceText, greetingText, itemsText, paymentText;
    Text askText, askHintText, replyText, offerText, stepHintText, subtotalValue, discountCaption, discountValue, gstValue, grandValue, profitValue, stockNote, resultText;
    Text offerButtonLabel, acceptAskLabel;
    Button minusButton, plusButton, resetButton, matchButton, offerButton, acceptAskButton, refuseButton, talkLaterButton, closeButton;
    Image resultBox, avatarBack;
    Text initialsText;
    float resultCloseRemaining;

    static readonly Color[] AvatarColors =
    {
        new Color(0.86f, 0.38f, 0.16f, 1f), new Color(0.20f, 0.50f, 0.72f, 1f),
        new Color(0.24f, 0.60f, 0.38f, 1f), new Color(0.62f, 0.34f, 0.70f, 1f),
    };

    // ------------------------------------------------------------ lifecycle
    void Awake()
    {
        built = false;
        IsOpen = false;
        ModalOpen = false;
        ActiveCustomer = null;
        ResultActive = false;
        resultCloseRemaining = 0f;
    }

    void Start()
    {
        if (director == null) director = FindFirstObjectByType<CustomerDirector>();
        if (manager == null) manager = ShopManager.Instance != null ? ShopManager.Instance : FindFirstObjectByType<ShopManager>();
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        canvas = hud != null ? hud.GetComponent<Canvas>() : GetComponentInParent<Canvas>();
        BuildUi();
        if (panelRoot != null) panelRoot.gameObject.SetActive(false);
        IsOpen = false;
        ModalOpen = false;
    }

    void OnDestroy()
    {
        if (IsOpen) { IsOpen = false; ModalOpen = false; }
    }

    void Update()
    {
        if (!IsOpen) return;
        FitWindowToCanvas();
        if (ResultActive)
        {
            resultCloseRemaining -= Time.unscaledDeltaTime;
            if (resultCloseRemaining <= 0f) { CloseInternal(true); return; }
        }
        else if (ActiveCustomer == null || ActiveCustomer.Phase != CustomerPhase.Bargaining)
        {
            CloseInternal(true);   // customer was removed / reset while talking
            return;
        }
        var kb = Keyboard.current;
        if (kb != null && kb.escapeKey.wasPressedThisFrame) CloseInternal(false);
    }

    // ------------------------------------------------------------ open / close
    public bool Open(CustomerAgent agent)
    {
        if (agent == null || agent.request == null) return false;
        if (IsOpen) return false;
        if (manager == null) manager = ShopManager.Instance;
        if (manager != null) manager.EnsureLoaded();
        if (!built) BuildUi();
        if (panelRoot == null) return false;

        ActiveCustomer = agent;
        OfferPct = Mathf.Clamp(agent.request.currentAskPct, 0, MaxOfferPct());
        ResultActive = false;
        LastBill = null;
        LastReply = agent.def.greeting ?? "";
        LastError = "";
        resultCloseRemaining = 0f;
        IsOpen = true;
        ModalOpen = true;
        OpenCount++;
        panelRoot.gameObject.SetActive(true);
        agent.BeginBargaining();
        FitWindowToCanvas();
        RefreshAllUi();
        Debug.Log("BARGAIN_OPEN customer=" + agent.def.id + " model=" + agent.def.modelId + " ask=" + agent.request.askPct + " min=" + agent.request.minAcceptPct +
                  " items=\"" + agent.request.ItemsSummary() + "\"");
        return true;
    }

    /// <summary>Close without a deal (X button / ESC / "talk later"). The customer keeps waiting at the counter.</summary>
    public void Close() { CloseInternal(false); }

    void CloseInternal(bool fromResult)
    {
        if (!IsOpen) return;
        var agent = ActiveCustomer;
        bool wasResult = ResultActive;
        IsOpen = false;
        ModalOpen = false;
        ResultActive = false;
        resultCloseRemaining = 0f;
        ActiveCustomer = null;
        if (panelRoot != null) panelRoot.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        if (!fromResult && !wasResult) CancelledCount++;
        if (agent != null)
        {
            if (director != null) director.OnBargainClosed(agent, fromResult || wasResult);
            else agent.EndBargaining();
        }
        Debug.Log("BARGAIN_CLOSE fromResult=" + (fromResult || wasResult) + " result=" + LastResult + " cancelled=" + (!fromResult && !wasResult));
    }

    /// <summary>Force-close without touching the customer (save reset / teardown).</summary>
    public void ForceClose()
    {
        if (!IsOpen) return;
        IsOpen = false;
        ModalOpen = false;
        ResultActive = false;
        resultCloseRemaining = 0f;
        ActiveCustomer = null;
        if (panelRoot != null) panelRoot.gameObject.SetActive(false);
    }

    // ------------------------------------------------------------ player actions
    public void OnMinus() { SetOffer(OfferPct - 1); }
    public void OnPlus() { SetOffer(OfferPct + 1); }
    public void OnResetOffer() { SetOffer(0); }
    public void OnMatchAsk() { if (ActiveRequest != null) SetOffer(ActiveRequest.currentAskPct); }

    /// <summary>Phase 5 - highest offer % allowed: 30, or 35 when the shop owns Pro Billing Counter.</summary>
    int MaxOfferPct()
    {
        if (manager == null) manager = ShopManager.Instance;
        return manager != null && manager.State != null ? manager.State.MaxDiscountPct : ShopCatalog.MaxDiscountPct;
    }

    public void SetOffer(int pct)
    {
        if (!IsOpen || ResultActive || ActiveRequest == null) return;
        int max = Mathf.Clamp(ActiveRequest.currentAskPct, 0, MaxOfferPct());
        OfferPct = Mathf.Clamp(pct, 0, max);
        RefreshOfferUi();
    }

    public void OnOffer()
    {
        if (!IsOpen || ResultActive || ActiveCustomer == null || director == null) return;
        int pct; BillRecord bill; string err;
        LastError = "";
        var res = director.SubmitOffer(ActiveCustomer, OfferPct, out pct, out bill, out err);
        if (!string.IsNullOrEmpty(err)) { ShowError(err); return; }
        if (res == OfferResult.Accept)
        {
            AcceptedCount++;
            OfferPct = pct;
            ApplyResult(OfferResult.Accept, pct, bill, ActiveCustomer.LastReply);
        }
        else if (res == OfferResult.Counter)
        {
            CounterCount++;
            LastResult = OfferResult.Counter;
            LastReply = ActiveCustomer.LastReply ?? "";
            OfferPct = ActiveRequest.currentAskPct;
            RefreshAllUi();
            SetResultText(ActiveCustomer.LastReply ?? "The customer made a counter-offer.", ColOrange, ColPanelDark);
        }
        else
        {
            WalkoutCount++;
            ApplyResult(OfferResult.Walkout, 0, null, ActiveCustomer.LastReply);
        }
    }

    public void OnAcceptAsk()
    {
        if (!IsOpen || ResultActive || ActiveCustomer == null || director == null) return;
        int pct; BillRecord bill; string err;
        LastError = "";
        var res = director.AcceptAsk(ActiveCustomer, out pct, out bill, out err);
        if (!string.IsNullOrEmpty(err)) { ShowError(err); return; }
        if (res == OfferResult.Accept)
        {
            AcceptedCount++;
            OfferPct = pct;
            ApplyResult(OfferResult.Accept, pct, bill, ActiveCustomer.LastReply);
        }
        else
        {
            WalkoutCount++;
            ApplyResult(OfferResult.Walkout, pct, bill, ActiveCustomer.LastReply);
        }
    }

    public void OnRefuse()
    {
        if (!IsOpen || ResultActive || ActiveCustomer == null || director == null) return;
        LastError = "";
        RefusedCount++;
        WalkoutCount++;
        director.RefuseCustomer(ActiveCustomer);
        ApplyResult(OfferResult.Walkout, 0, null, ActiveCustomer.LastReply);
    }

    void ShowError(string err)
    {
        LastError = err ?? "Sale failed";
        SetResultText("SALE FAILED  \u2022  " + LastError, ColErrText, ColResultBad);
        Debug.LogWarning("BARGAIN_ERROR " + LastError);
    }

    void ApplyResult(OfferResult res, int pct, BillRecord bill, string reply)
    {
        ResultActive = true;
        LastResult = res;
        LastBill = bill;
        LastReply = reply ?? "";
        resultCloseRemaining = Mathf.Max(0.3f, ResultHoldSeconds);
        RefreshAllUi();
        if (res == OfferResult.Accept)
        {
            string head = "DEAL DONE  \u2022  " + (bill != null ? bill.invoiceCode + "  \u2022  " + Money.Format(bill.grandTotal) + " via " + bill.paymentMode + "  \u2022  profit " + Money.Format(bill.profit) : "Sale completed");
            SetResultText(head + "  \u2022  closing\u2026", ColOkText, ColResultOk);
            SetReply(reply, ColOkText);
        }
        else
        {
            SetResultText("NO DEAL  \u2022  " + (ActiveCustomer != null ? ActiveCustomer.def.name : "Customer") + " is leaving the shop", ColErrText, ColResultBad);
            SetReply(reply, ColErrText);
        }
        SetButtonsEnabled(!ResultActive);
        Debug.Log("BARGAIN_RESULT result=" + res + " customer=" + (ActiveCustomer != null ? ActiveCustomer.def.id : "?") + " pct=" + pct +
                  " bill=" + (bill != null ? bill.invoiceCode + ":" + bill.grandTotal : "-") + " reply=\"" + LastReply + "\"");
    }

    // ------------------------------------------------------------ refresh
    void RefreshAllUi()
    {
        if (!built || ActiveCustomer == null || manager == null || manager.State == null) return;
        var def = ActiveCustomer.def;
        var req = ActiveCustomer.request;
        if (nameText != null) nameText.text = def.name;
        if (personalityText != null) personalityText.text = def.personality.ToUpperInvariant();
        if (headerNameText != null) headerNameText.text = def.name + "   \u2022   " + def.personality;
        if (patienceText != null) patienceText.text = "Waits up to " + Mathf.RoundToInt(ActiveCustomer.patienceTotal) + "s at the counter  \u2022  " + def.modelId;
        if (headerPatienceText != null)
            headerPatienceText.text = ResultActive ? "Deal closed" : ("Patience left  " + Mathf.CeilToInt(Mathf.Max(0f, ActiveCustomer.patienceLeft)) + "s");
        if (greetingText != null) greetingText.text = "\u201C" + def.greeting + "\u201D";
        if (initialsText != null) initialsText.text = Initials(def.name);
        if (avatarBack != null) avatarBack.color = AvatarColors[Mathf.Abs(def.colorIndex) % AvatarColors.Length];
        if (paymentText != null) paymentText.text = "Pays by " + req.paymentMode + "   \u2022   " + req.units + (req.units == 1 ? " item" : " items");
        if (itemsText != null) itemsText.text = BuildItemsText(req);

        bool walkout = ResultActive && LastResult == OfferResult.Walkout;
        bool accept = ResultActive && LastResult == OfferResult.Accept;
        string askHead = walkout ? "NO DEAL" : (accept ? "SOLD" : (req.counterCount > 0 ? "FINAL ASK" : "CUSTOMER ASKS"));
        var state = manager.State;
        int shownPct = accept ? OfferPct : req.currentAskPct;
        var askTotals = state.CalcTotalsFor(req.lines, shownPct);
        if (askText != null)
        {
            askText.text = shownPct + "% off  (" + Money.Format(askTotals.discount) + ")";
            askText.color = walkout ? ColMuted : ColGold;
        }
        if (askHeadText != null) askHeadText.text = accept ? "DEAL CLOSED AT" : askHead;
        if (askHintText != null)
        {
            if (accept) askHintText.text = "Agreed discount: " + OfferPct + "% off the live price.";
            else if (walkout) askHintText.text = "The customer did not accept the price and has left.";
            else if (req.counterCount > 0) askHintText.text = "Revised final ask after your last offer. Accept it or offer again \u2014 they won't counter twice.";
            else askHintText.text = "Opening ask. Their lowest acceptable discount is for you to judge.";
        }
        if (!ResultActive)
        {
            string line = string.IsNullOrEmpty(LastReply) ? def.greeting : LastReply;
            SetReply(line, req.counterCount > 0 ? ColOrange : ColText);
            SetResultText(req.counterCount > 0 ? "They countered once. Offer their new ask or less \u2014 careful, too low and they walk out." : "Make an offer with \u2212 / + and press OFFER. They accept, counter once, or walk out.", ColMuted, ColPanelDark);
        }
        RefreshOfferUi();
        SetButtonsEnabled(!ResultActive);
    }

    void RefreshOfferUi()
    {
        if (!built || ActiveRequest == null || manager == null || manager.State == null) return;
        var req = ActiveRequest;
        var st = manager.State;
        int maxOffer = Mathf.Clamp(req.currentAskPct, 0, MaxOfferPct());
        OfferPct = Mathf.Clamp(OfferPct, 0, maxOffer);
        var t = st.CalcTotalsFor(req.lines, OfferPct);
        if (offerText != null) offerText.text = OfferPct + "%";
        if (stepHintText != null) stepHintText.text = "Tap \u2212 / + to change your offer (1% steps, 0\u2013" + maxOffer + "%)";
        if (subtotalValue != null) subtotalValue.text = Money.Format(t.subtotal);
        if (discountCaption != null) discountCaption.text = "Discount (" + OfferPct + "%)";
        if (discountValue != null) discountValue.text = t.discount > 0 ? "-" + Money.Format(t.discount) : Money.Format(0);
        if (gstValue != null) gstValue.text = Money.Format(t.gstIncluded) + "  (18% incl.)";
        if (grandValue != null) grandValue.text = Money.Format(t.grandTotal);
        if (profitValue != null)
        {
            if (t.valid)
            {
                profitValue.text = "Estimated profit: " + Money.Format(t.profit) + (t.profit < 0 ? "  (LOSS!)" : "");
                profitValue.color = t.profit < 0 ? ColErrText : ColOkText;
            }
            else { profitValue.text = t.error; profitValue.color = ColErrText; }
        }
        if (stockNote != null)
        {
            if (t.valid)
            {
                var parts = new System.Collections.Generic.List<string>();
                for (int i = 0; i < req.lines.Count; i++)
                {
                    var l = req.lines[i];
                    var p = ShopCatalog.Find(l.id);
                    if (p == null) continue;
                    parts.Add(p.DisplayName + " " + st.StockOf(l.id) + " \u2192 " + Mathf.Max(0, st.StockOf(l.id) - l.qty));
                }
                stockNote.text = "Stock after sale:  " + string.Join("   \u2022   ", parts.ToArray());
                stockNote.color = ColMuted;
            }
            else { stockNote.text = "Not enough stock to complete this sale."; stockNote.color = ColErrText; }
        }
        if (offerButtonLabel != null) offerButtonLabel.text = "OFFER  " + OfferPct + "% OFF";
        if (acceptAskLabel != null) acceptAskLabel.text = "ACCEPT ASK  \u2022  " + req.currentAskPct + "% OFF";
        RefreshButtonTint();
    }

    void RefreshButtonTint()
    {
        if (offerButton != null)
        {
            var img = offerButton.targetGraphic as Image;
            bool loss = false;
            if (ActiveRequest != null && manager != null && manager.State != null)
            {
                var t = manager.State.CalcTotalsFor(ActiveRequest.lines, OfferPct);
                loss = t.valid && t.profit < 0;
            }
            if (img != null) img.color = ResultActive ? new Color(0.20f, 0.32f, 0.27f, 1f) : (loss ? ColRed : ColGreen);
        }
        if (acceptAskButton != null)
        {
            var img = acceptAskButton.targetGraphic as Image;
            if (img != null) img.color = ResultActive ? new Color(0.36f, 0.28f, 0.18f, 1f) : ColOrange;
        }
    }

    void SetButtonsEnabled(bool on)
    {
        if (minusButton != null) minusButton.interactable = on;
        if (plusButton != null) plusButton.interactable = on;
        if (resetButton != null) resetButton.interactable = on;
        if (matchButton != null) matchButton.interactable = on;
        if (offerButton != null) offerButton.interactable = on;
        if (acceptAskButton != null) acceptAskButton.interactable = on;
        if (refuseButton != null) refuseButton.interactable = on;
    }

    void SetReply(string text, Color c)
    {
        if (replyText != null) { replyText.text = string.IsNullOrEmpty(text) ? "\u2026" : "\u201C" + text + "\u201D"; replyText.color = c; }
    }

    void SetResultText(string text, Color textColor, Color boxColor)
    {
        if (resultText != null) { resultText.text = text; resultText.color = textColor; }
        if (resultBox != null) resultBox.color = boxColor;
    }

    string BuildItemsText(CustomerRequest req)
    {
        var st = manager.State;
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < req.lines.Count; i++)
        {
            var l = req.lines[i];
            var p = ShopCatalog.Find(l.id);
            if (p == null) continue;
            int unit = st.PriceOf(l.id);
            if (sb.Length > 0) sb.Append("\n");
            sb.Append(l.qty + " x " + p.DisplayName + "   \u2014   " + Money.Format(unit * l.qty));
            if (l.qty > 1) sb.Append("   (" + Money.Format(unit) + " each)");
        }
        return sb.ToString();
    }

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

    // ------------------------------------------------------------ UI construction
    Text askHeadText;

    void BuildUi()
    {
        if (built) return;
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) { Debug.LogWarning("BARGAIN_UI_NO_CANVAS"); return; }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        try
        {
            if (font != null && font.dynamic && !font.HasCharacter('\u20B9')) { Money.Symbol = "Rs. "; Debug.Log("BARGAIN_UI_CURRENCY_FALLBACK font has no rupee glyph -> Rs."); }
        }
        catch (Exception) { }
        roundSprite = MakeRoundSprite(64, 18, "BargainRound");
        circleSprite = MakeRoundSprite(64, 31, "BargainCircle");

        panelRoot = NewUI("BargainPanel", canvas.transform);
        Fill(panelRoot, 0f, 0f, 0f, 0f);
        var dim = panelRoot.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.64f);
        dim.raycastTarget = true;
        if (hud != null && hud.fadeImage != null)
        {
            int idx = hud.fadeImage.transform.GetSiblingIndex();
            panelRoot.SetSiblingIndex(idx);
        }

        windowRect = NewUI("Window", panelRoot);
        CC(windowRect, 0f, 0f, WinW, WinH);
        var winImg = windowRect.gameObject.AddComponent<Image>();
        winImg.sprite = roundSprite; winImg.type = Image.Type.Sliced; winImg.pixelsPerUnitMultiplier = 1f;
        winImg.color = ColWindow; winImg.raycastTarget = true;

        // ---------------- header
        Box("Header", windowRect, roundSprite, ColHeader, 2f, 2f, WinW - 4f, 90f, false);
        Label("Title", windowRect, 28f, 8f, 290f, 44f, "BARGAINING", 34, ColText, TextAnchor.MiddleLeft, true);
        headerNameText = Label("HeaderName", windowRect, 300f, 12f, 720f, 40f, "", 27, ColGold, TextAnchor.MiddleLeft, true);
        Label("Sub", windowRect, 28f, 54f, 1180f, 28f, "Talk to the customer, make an offer, or accept their ask.  X / ESC = pause the talks \u2014 they keep waiting at the counter.", 16, ColMuted, TextAnchor.MiddleLeft, false);
        headerPatienceText = Label("HeaderPatience", windowRect, 0f, 0f, 380f, 56f, "", 20, ColText, TextAnchor.MiddleRight, true);
        TR(headerPatienceText.rectTransform, 92f, 18f, 380f, 56f);
        closeButton = MakeButton("CloseButton", windowRect, 0f, 0f, 56f, 56f, "X", 30, ColRed, Color.white, Close, circleSprite);
        TR((RectTransform)closeButton.transform, 18f, 17f, 56f, 56f);

        // ---------------- left card: the customer
        Box("CustomerCard", windowRect, roundSprite, ColPanel, 20f, 108f, 636f, 756f, true);
        avatarBack = Box("Avatar", windowRect, circleSprite, ColOrange, 42f, 130f, 86f, 86f, false);
        initialsText = Label("Initials", avatarBack.transform, 0f, 0f, 86f, 86f, "?", 32, Color.white, TextAnchor.MiddleCenter, true);
        Fill(initialsText.rectTransform, 0f, 0f, 0f, 0f);
        nameText = Label("Name", windowRect, 144f, 128f, 494f, 38f, "", 28, ColText, TextAnchor.MiddleLeft, true);
        personalityText = Label("Personality", windowRect, 144f, 168f, 494f, 28f, "", 21, ColOrange, TextAnchor.MiddleLeft, true);
        patienceText = Label("Patience", windowRect, 144f, 198f, 494f, 24f, "", 16, ColMuted, TextAnchor.MiddleLeft, false);
        greetingText = Label("Greeting", windowRect, 42f, 234f, 592f, 76f, "", 19, ColText, TextAnchor.UpperLeft, false, true, 1.06f);
        Box("Div1", windowRect, null, new Color(1f, 1f, 1f, 0.10f), 42f, 318f, 592f, 2f, false);
        Label("ItemsLabel", windowRect, 42f, 330f, 300f, 24f, "WANTS TO BUY", 16, ColMuted, TextAnchor.MiddleLeft, true);
        itemsText = Label("Items", windowRect, 42f, 358f, 592f, 116f, "", 21, ColText, TextAnchor.UpperLeft, false, true, 1.18f);
        Box("PayBox", windowRect, roundSprite, ColPanelDark, 42f, 494f, 592f, 44f, false);
        paymentText = Label("Payment", windowRect, 58f, 502f, 560f, 30f, "", 19, ColGold, TextAnchor.MiddleLeft, true);
        Box("Div2", windowRect, null, new Color(1f, 1f, 1f, 0.10f), 42f, 554f, 592f, 2f, false);
        askHeadText = Label("AskHead", windowRect, 42f, 566f, 400f, 24f, "CUSTOMER ASKS", 16, ColMuted, TextAnchor.MiddleLeft, true);
        askText = Label("Ask", windowRect, 42f, 590f, 592f, 56f, "", 40, ColGold, TextAnchor.MiddleLeft, true);
        askHintText = Label("AskHint", windowRect, 42f, 650f, 592f, 50f, "", 17, ColMuted, TextAnchor.UpperLeft, false, true, 1.04f);
        Box("ReplyBox", windowRect, roundSprite, ColPanelDark, 42f, 712f, 592f, 132f, false);
        replyText = Label("Reply", windowRect, 58f, 722f, 560f, 112f, "", 21, ColText, TextAnchor.MiddleLeft, false, true, 1.06f);

        // ---------------- right card: your offer + bill preview + actions
        const float rx = 676f, rw = 824f;
        Box("OfferCard", windowRect, roundSprite, ColPanel, rx, 108f, rw, 756f, true);
        float ox = rx + 24f;
        Label("OfferHead", windowRect, ox, 126f, 300f, 24f, "YOUR OFFER", 16, ColMuted, TextAnchor.MiddleLeft, true);

        minusButton = MakeButton("MinusBtn", windowRect, ox, 154f, 120f, 92f, "\u2212", 46, ColPanelDark, ColText, OnMinus);
        offerText = Label("OfferText", windowRect, ox + 126f, 154f, 248f, 92f, "0%", 54, ColText, TextAnchor.MiddleCenter, true);
        plusButton = MakeButton("PlusBtn", windowRect, ox + 380f, 154f, 120f, 92f, "+", 46, ColPanelDark, ColText, OnPlus);
        resetButton = MakeButton("ResetBtn", windowRect, ox + 520f, 154f, 124f, 42f, "0%", 20, ColPanelDark, ColText, OnResetOffer);
        matchButton = MakeButton("MatchBtn", windowRect, ox + 652f, 154f, 124f, 42f, "AT ASK", 19, ColPanelDark, ColGold, OnMatchAsk);
        stepHintText = Label("StepHint", windowRect, ox + 520f, 202f, 256f, 44f, "", 14, ColMuted, TextAnchor.UpperLeft, false, true, 1.02f);

        Box("Div3", windowRect, null, new Color(1f, 1f, 1f, 0.10f), ox, 262f, 776f, 2f, false);
        Label("PreviewHead", windowRect, ox, 274f, 300f, 24f, "BILL PREVIEW AT YOUR OFFER", 16, ColMuted, TextAnchor.MiddleLeft, true);

        Label("SubLabel", windowRect, ox, 304f, 420f, 28f, "Items subtotal (your live prices)", 21, ColText, TextAnchor.MiddleLeft, false);
        subtotalValue = Label("SubValue", windowRect, ox + 420f, 304f, 356f, 28f, "", 21, ColText, TextAnchor.MiddleRight, true);
        discountCaption = Label("DiscLabel", windowRect, ox, 338f, 420f, 28f, "Discount (0%)", 21, ColText, TextAnchor.MiddleLeft, false);
        discountValue = Label("DiscValue", windowRect, ox + 420f, 338f, 356f, 28f, "", 21, ColText, TextAnchor.MiddleRight, true);
        Label("GstLabel", windowRect, ox, 372f, 420f, 28f, "GST included", 21, ColMuted, TextAnchor.MiddleLeft, false);
        gstValue = Label("GstValue", windowRect, ox + 420f, 372f, 356f, 28f, "", 21, ColMuted, TextAnchor.MiddleRight, false);
        Box("Div4", windowRect, null, new Color(1f, 1f, 1f, 0.10f), ox, 408f, 776f, 2f, false);
        Label("GrandLabel", windowRect, ox, 418f, 300f, 44f, "CUSTOMER PAYS", 22, ColMuted, TextAnchor.MiddleLeft, true);
        grandValue = Label("GrandValue", windowRect, ox + 376f, 414f, 400f, 50f, "", 34, ColGold, TextAnchor.MiddleRight, true);
        profitValue = Label("ProfitValue", windowRect, ox, 470f, 776f, 30f, "", 22, ColOkText, TextAnchor.MiddleLeft, true);
        stockNote = Label("StockNote", windowRect, ox, 502f, 776f, 26f, "", 17, ColMuted, TextAnchor.MiddleLeft, false);

        Box("Div5", windowRect, null, new Color(1f, 1f, 1f, 0.10f), ox, 538f, 776f, 2f, false);
        resultBox = Box("ResultBox", windowRect, roundSprite, ColPanelDark, ox, 552f, 776f, 78f, false);
        resultText = Label("ResultText", windowRect, ox + 16f, 560f, 744f, 62f, "", 21, ColMuted, TextAnchor.MiddleLeft, true, true, 1.04f);

        offerButton = MakeButton("OfferBtn", windowRect, ox, 646f, 380f, 88f, "OFFER  0% OFF", 25, ColGreen, Color.white, OnOffer);
        offerButtonLabel = offerButton.GetComponentInChildren<Text>(true);
        acceptAskButton = MakeButton("AcceptAskBtn", windowRect, ox + 396f, 646f, 380f, 88f, "ACCEPT ASK", 25, ColOrange, Color.white, OnAcceptAsk);
        acceptAskLabel = acceptAskButton.GetComponentInChildren<Text>(true);
        refuseButton = MakeButton("RefuseBtn", windowRect, ox, 746f, 380f, 58f, "REFUSE  \u2022  CUSTOMER LEAVES", 19, ColRed, Color.white, OnRefuse);
        talkLaterButton = MakeButton("TalkLaterBtn", windowRect, ox + 396f, 746f, 380f, 58f, "TALK LATER  (X)", 20, ColPanelDark, ColText, Close);
        Label("Foot", windowRect, ox, 814f, 776f, 36f, "The customer waits while this panel is open. Close it and their patience timer resumes.", 15, ColMuted, TextAnchor.MiddleLeft, false, true);

        built = true;
        FitWindowToCanvas();
    }

    static string Initials(string name)
    {
        if (string.IsNullOrEmpty(name)) return "?";
        var parts = name.Split(' ');
        if (parts.Length >= 2) return (parts[0].Substring(0, 1) + parts[1].Substring(0, 1)).ToUpperInvariant();
        return name.Substring(0, 1).ToUpperInvariant();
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

    static void TL(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f); rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y); rt.sizeDelta = new Vector2(w, h);
    }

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

    Button MakeButton(string name, Transform parent, float x, float y, float w, float h, string label, int fontSize, Color bg, Color textColor, UnityEngine.Events.UnityAction onClick, Sprite sprite = null, bool bold = true)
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
        var t = Label("Label", img.transform, 0f, 0f, w, h, label, fontSize, textColor, TextAnchor.MiddleCenter, bold);
        Fill(t.rectTransform, 4f, 0f, 4f, 0f);
        return btn;
    }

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
}
