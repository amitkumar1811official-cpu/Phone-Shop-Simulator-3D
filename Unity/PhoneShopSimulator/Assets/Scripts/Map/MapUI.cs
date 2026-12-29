using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Phase 7 - in-game TOWN MAP view. Shows the whole Indian town as a north-up top-down map
/// (Blender-rendered texture Resources/Map/town_map.png) with colour-coded chips for all 20 landmarks,
/// road labels, a compass and a live "YOU" marker (white disc + orange arrow) that follows the player's
/// position and facing direction, plus a sidebar with the nearest landmark and a legend.
///
/// Opens/closes with: desktop -> M key (MAP button click works too), touch -> MAP button; ESC or X closes.
/// While open MapUI.ModalOpen is true: PlayerController stops walking and GameHUD blocks E / interact.
/// The panel is built at runtime and parented to the existing ScreenSpaceCamera GameUI canvas (same scaling as the HUD).
/// </summary>
public class MapUI : MonoBehaviour
{
    [Header("Refs (wired by Phase7Setup)")]
    public GameHUD hud;
    public AreaManager area;
    public PlayerController player;
    public ThirdPersonCamera cameraRig;
    /// <summary>HUD MAP button (top-left pill, created by Phase7Setup).</summary>
    public Button mapButton;
    public Text mapButtonLabel;
    public string textureResource = TownMapData.TextureResource;

    /// <summary>True while the map overlay is open (read by PlayerController / GameHUD).</summary>
    public static bool ModalOpen { get; private set; }

    public bool IsOpen { get; private set; }
    public bool IsBuilt { get { return built; } }
    public int OpenCount { get; private set; }

    public RectTransform PanelRoot { get { return panelRoot; } }
    public RectTransform WindowRect { get { return windowRect; } }
    public RectTransform MapArea { get { return mapArea; } }
    public RectTransform PlacesLayer { get { return placesLayer; } }
    public RectTransform RoadsLayer { get { return roadsLayer; } }
    public RectTransform PlayerMarker { get { return markerRoot; } }
    public Image PlayerArrow { get { return arrowImage; } }
    public Image PulseRingA { get { return pulseA; } }
    public Button CloseButton { get { return closeButton; } }
    public Button HudMapButton { get { return mapButton; } }
    public Text HudMapButtonLabel { get { return mapButtonLabel; } }
    public Text LivePlaceText { get { return livePlaceText; } }
    public Text LiveSubText { get { return liveSubText; } }
    public Text LiveAreaText { get { return liveAreaText; } }
    public Text FooterText { get { return footerText; } }
    public Text TipText { get { return tipText; } }
    public Texture2D MapTexture { get { return mapTexture; } }
    public Vector2 MapSize { get { return new Vector2(mapW, MapH); } }
    public MapPlace NearestPlace { get; private set; }
    public string NearestTitle { get { return NearestPlace != null ? NearestPlace.title : ""; } }
    /// <summary>Normalized map position of the live player marker (0..1, bottom-left origin).</summary>
    public Vector2 MarkerNorm { get; private set; }
    public int PlaceChipCount { get { return placeOrder.Count; } }
    public int RoadLabelCount { get { return roadRoots.Count; } }
    public int LegendRowCount { get { return legendRows; } }

    public RectTransform GetPlaceChip(string id) { PlaceUi p; return places.TryGetValue(id, out p) ? p.root : null; }
    public Image GetPlaceBorder(string id) { PlaceUi p; return places.TryGetValue(id, out p) ? p.border : null; }
    public Text GetPlaceLabel(string id) { PlaceUi p; return places.TryGetValue(id, out p) ? p.label : null; }
    public RectTransform GetRoadLabel(int index) { return index >= 0 && index < roadRoots.Count ? roadRoots[index] : null; }
    public Text GetRoadText(int index) { return index >= 0 && index < roadTexts.Count ? roadTexts[index] : null; }
    public RectTransform GetLegendRow(int index) { return index >= 0 && index < legendRowRects.Count ? legendRowRects[index] : null; }

    // ------------------------------------------------------------ palette (matches GameHUD / ShopComputerUI)
    static readonly Color ColWindow = new Color(0.047f, 0.063f, 0.102f, 0.985f);
    static readonly Color ColHeader = new Color(0.030f, 0.042f, 0.072f, 1f);
    static readonly Color ColPanel = new Color(0.078f, 0.102f, 0.165f, 1f);
    static readonly Color ColPanelDark = new Color(0.052f, 0.070f, 0.115f, 1f);
    static readonly Color ColGold = new Color(1.0f, 0.80f, 0.34f, 1f);
    static readonly Color ColOrange = new Color(1.0f, 0.50f, 0.08f, 1f);
    static readonly Color ColText = new Color(0.94f, 0.96f, 1f, 1f);
    static readonly Color ColMuted = new Color(0.62f, 0.68f, 0.80f, 1f);
    static readonly Color ColRed = new Color(0.86f, 0.30f, 0.27f, 1f);
    static readonly Color ColChipBg = new Color(0.047f, 0.067f, 0.118f, 0.94f);
    static readonly Color ColChipText = new Color(0.965f, 0.975f, 1f, 1f);
    static readonly Color ColRoadBg = new Color(0.039f, 0.055f, 0.10f, 0.66f);

    // ------------------------------------------------------------ layout (1920x1080 reference px)
    public const float WinW = 1620f, WinH = 904f;
    public const float MapTop = 92f, MapH = 752f;
    const float HeaderH = 80f;
    const float SidebarGap = 18f;

    // ------------------------------------------------------------ runtime state
    bool built;
    Canvas canvas;
    Font font;
    Sprite roundSprite, circleSprite, ringSprite, arrowSprite, mapSprite;
    Texture2D mapTexture;
    float mapW = 1195f, sidebarX = 1233f, sidebarW = 367f;

    RectTransform panelRoot, windowRect, mapArea, roadsLayer, placesLayer, markerRoot;
    Button closeButton;
    Image pulseA, pulseB, discImage, arrowImage;
    Text livePlaceText, liveSubText, liveAreaText, footerText, tipText;
    readonly Dictionary<string, PlaceUi> places = new Dictionary<string, PlaceUi>();
    readonly List<string> placeOrder = new List<string>();
    readonly List<RectTransform> roadRoots = new List<RectTransform>();
    readonly List<Text> roadTexts = new List<Text>();
    readonly List<RectTransform> legendRowRects = new List<RectTransform>();
    int legendRows;
    bool buttonHooked;
    float pulseT;
    string lastPlaceId = "", lastArea = "";

    class PlaceUi
    {
        public MapPlace place;
        public RectTransform root;
        public Image border, bg;
        public Text label;
    }

    // ------------------------------------------------------------ lifecycle
    void Awake()
    {
        IsOpen = false;
        ModalOpen = false;
    }

    void Start()
    {
        if (hud == null) hud = FindFirstObjectByType<GameHUD>();
        if (area == null) area = FindFirstObjectByType<AreaManager>();
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (cameraRig == null) cameraRig = FindFirstObjectByType<ThirdPersonCamera>();
        canvas = hud != null ? hud.GetComponent<Canvas>() : GetComponentInParent<Canvas>();
        HookButton();
        BuildUi();
        if (panelRoot != null) panelRoot.gameObject.SetActive(false);
        IsOpen = false;
        ModalOpen = false;
    }

    void OnDestroy()
    {
        if (IsOpen) { IsOpen = false; ModalOpen = false; }
    }

    void OnDisable()
    {
        if (IsOpen)
        {
            IsOpen = false;
            ModalOpen = false;
            if (panelRoot != null) panelRoot.gameObject.SetActive(false);
        }
    }

    void HookButton()
    {
        if (buttonHooked || mapButton == null) return;
        buttonHooked = true;
        mapButton.onClick.RemoveListener(OnMapButtonClicked);
        mapButton.onClick.AddListener(OnMapButtonClicked);
        mapButton.onClick.AddListener(AudioDirector.ClickStatic);
    }

    // ------------------------------------------------------------ update (hotkeys, live marker, pulse)
    void Update()
    {
        if (!built) return;
        HandleHotkeys();
        if (!IsOpen) return;
        FitWindowToCanvas();
        UpdateLive(false);
        AnimatePulse();
    }

    void HandleHotkeys()
    {
        var kb = Keyboard.current;
        if (kb == null) return;
        if (kb.escapeKey.wasPressedThisFrame && IsOpen) { Close(); return; }
        if (kb.mKey.wasPressedThisFrame)
        {
            if (IsOpen) Close();
            else if (!ShopComputerUI.ModalOpen && !BargainUI.ModalOpen) Open();
        }
    }

    void AnimatePulse()
    {
        pulseT += Time.unscaledDeltaTime * 0.85f;
        if (pulseT > 10f) pulseT -= 10f;
        ApplyPulse(pulseA, Mathf.Repeat(pulseT, 1f));
        ApplyPulse(pulseB, Mathf.Repeat(pulseT + 0.5f, 1f));
    }

    static void ApplyPulse(Image ring, float t)
    {
        if (ring == null) return;
        float s = Mathf.Lerp(0.55f, 1.55f, t);
        ring.rectTransform.localScale = new Vector3(s, s, 1f);
        Color c = TownMapData.PlayerColor;
        c.a = Mathf.Lerp(0.62f, 0.0f, t);
        ring.color = c;
    }

    /// <summary>Moves the player marker to the live player position, rotates the arrow to the facing direction
    /// and refreshes the sidebar "You are here" text.</summary>
    void UpdateLive(bool force)
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (player == null || markerRoot == null) return;
        Vector3 p = player.Position;
        Vector2 norm = TownMapData.UnityToNorm(p.x, p.z);
        Vector2 clamped = new Vector2(Mathf.Clamp01(norm.x), Mathf.Clamp01(norm.y));
        MarkerNorm = clamped;
        markerRoot.anchoredPosition = new Vector2(clamped.x * mapW, clamped.y * MapH);
        float yaw = player.transform.eulerAngles.y;
        if (arrowImage != null) arrowImage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f - yaw);

        MapPlace near = TownMapData.NearestPlace(p);
        NearestPlace = near;
        if (near != null && (force || near.id != lastPlaceId))
        {
            lastPlaceId = near.id;
            if (livePlaceText != null) livePlaceText.text = near.title;
            if (liveSubText != null) liveSubText.text = near.tagline;
        }
        string zone = "ZONE  \u2022  " + (area != null && !string.IsNullOrEmpty(area.CurrentAreaTitle) ? area.CurrentAreaTitle : "Bazaar");
        if (force || zone != lastArea)
        {
            lastArea = zone;
            if (liveAreaText != null) liveAreaText.text = zone;
        }
    }

    // ------------------------------------------------------------ open / close
    public void OnMapButtonClicked()
    {
        if (!built) return;
        if (IsOpen) return;
        if (ShopComputerUI.ModalOpen || BargainUI.ModalOpen) return;
        Open();
    }

    public void Toggle()
    {
        if (IsOpen) Close();
        else { if (!ShopComputerUI.ModalOpen && !BargainUI.ModalOpen) Open(); }
    }

    public void Open()
    {
        if (ShopComputerUI.ModalOpen || BargainUI.ModalOpen) return;
        if (!built) BuildUi();
        if (panelRoot == null) return;
        if (IsOpen) return;
        IsOpen = true;
        ModalOpen = true;
        OpenCount++;
        pulseT = 0f;
        panelRoot.gameObject.SetActive(true);
        FitWindowToCanvas();
        UpdateLive(true);
        AnimatePulse();
        Debug.Log("MAP_UI_OPEN nearest=" + NearestTitle + " player=" + player.Position.ToString("F2") + " norm=(" + MarkerNorm.x.ToString("F3") + "," + MarkerNorm.y.ToString("F3") + ")");
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        ModalOpen = false;
        if (panelRoot != null) panelRoot.gameObject.SetActive(false);
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
        Debug.Log("MAP_UI_CLOSE");
    }

    /// <summary>Keep the 1620x904 design window fully on screen for narrow (4:3) or wide (20:9) displays.</summary>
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

    // ============================================================ UI construction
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

    static void Centered(RectTransform rt, float w, float h)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f); rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero; rt.sizeDelta = new Vector2(w, h);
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

    Button MakeButton(string name, Transform parent, float w, float h, string label, int fontSize, Color bg, Color textColor, UnityAction onClick, Sprite sprite)
    {
        var rt = NewUI(name, parent);
        TL(rt, 0f, 0f, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = bg;
        img.raycastTarget = true;
        if (sprite != null) { img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1f; }
        var btn = rt.gameObject.AddComponent<Button>();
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
        btn.onClick.AddListener(AudioDirector.ClickStatic);
        var t = Label("Label", rt, 0f, 0f, w, h, label, fontSize, textColor, TextAnchor.MiddleCenter, true);
        Fill(t.rectTransform, 2f, 0f, 2f, 0f);
        return btn;
    }

    // ------------------------------------------------------------ runtime sprites
    static Sprite MakeRoundSprite(int size, int radius, string spriteName)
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

    static Sprite MakeRingSprite(int size, string spriteName)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = spriteName;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float c = size * 0.5f;
        float outer = size * 0.5f - 2f, inner = size * 0.5f - 8f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - c, dy = y + 0.5f - c;
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(outer - dist + 0.5f) * Mathf.Clamp01(dist - inner + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(a * 255f));
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>Navigation arrow pointing UP (local +Y); rotate its RectTransform to show facing.</summary>
    static Sprite MakeArrowSprite(int size, string spriteName)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.name = spriteName;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float[] xs = { 0.50f * size, 0.12f * size, 0.50f * size, 0.88f * size };
        float[] ys = { 0.97f * size, 0.07f * size, 0.30f * size, 0.07f * size };
        const int SS = 3;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                int hits = 0;
                for (int sy = 0; sy < SS; sy++)
                {
                    for (int sx = 0; sx < SS; sx++)
                    {
                        float pxx = x + (sx + 0.5f) / SS, pyy = y + (sy + 0.5f) / SS;
                        if (InPoly(xs, ys, pxx, pyy)) hits++;
                    }
                }
                byte a = (byte)Mathf.RoundToInt(255f * hits / (SS * SS));
                px[y * size + x] = new Color32(255, 255, 255, a);
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, true);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
    }

    static bool InPoly(float[] xs, float[] ys, float px, float py)
    {
        bool inside = false;
        int n = xs.Length;
        for (int i = 0, j = n - 1; i < n; j = i++)
        {
            if (((ys[i] > py) != (ys[j] > py)) && (px < (xs[j] - xs[i]) * (py - ys[i]) / (ys[j] - ys[i]) + xs[i]))
                inside = !inside;
        }
        return inside;
    }

    // ------------------------------------------------------------ build
    void BuildUi()
    {
        if (built) return;
        if (canvas == null) canvas = GetComponentInParent<Canvas>();
        if (canvas == null) { Debug.LogWarning("MAP_UI_NO_CANVAS"); return; }

        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null) font = Font.CreateDynamicFontFromOSFont("Arial", 24);
        roundSprite = MakeRoundSprite(64, 18, "MapRound");
        circleSprite = MakeRoundSprite(64, 31, "MapCircle");
        ringSprite = MakeRingSprite(64, "MapRing");
        arrowSprite = MakeArrowSprite(64, "MapArrow");

        mapTexture = Resources.Load<Texture2D>(textureResource);
        if (mapTexture == null) Debug.LogWarning("MAP_UI_TEXTURE_MISSING " + textureResource);
        if (mapTexture != null) mapW = MapH * ((float)mapTexture.width / mapTexture.height);
        else mapW = MapH * (TownMapData.TexWidth / (float)TownMapData.TexHeight);
        sidebarX = 20f + mapW + SidebarGap;
        sidebarW = WinW - 20f - sidebarX;

        // root overlay (full-screen dim, catches all touches/drags so HUD + joystick stay inactive behind it)
        panelRoot = NewUI("MapPanel", canvas.transform);
        Fill(panelRoot, 0f, 0f, 0f, 0f);
        var dim = panelRoot.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.66f);
        dim.raycastTarget = true;
        if (hud != null && hud.fadeImage != null)
        {
            int idx = hud.fadeImage.transform.GetSiblingIndex();
            for (int i = 0; i < canvas.transform.childCount; i++)
            {
                string n = canvas.transform.GetChild(i).name;
                if ((n == "BargainPanel" || n == "ShopPanel") && i < idx) { idx = i; break; }
            }
            panelRoot.SetSiblingIndex(idx);   // below ShopPanel / BargainPanel and the fade overlay, above all HUD widgets
        }

        // window
        windowRect = NewUI("Window", panelRoot);
        CC(windowRect, 0f, 0f, WinW, WinH);
        var winImg = windowRect.gameObject.AddComponent<Image>();
        winImg.sprite = roundSprite; winImg.type = Image.Type.Sliced; winImg.pixelsPerUnitMultiplier = 1f;
        winImg.color = ColWindow; winImg.raycastTarget = true;

        BuildHeader();
        BuildMapArea();
        BuildSidebar();
        BuildFooter();

        built = true;
        FitWindowToCanvas();
    }

    void BuildHeader()
    {
        Box("Header", windowRect, roundSprite, ColHeader, 2f, 2f, WinW - 4f, HeaderH - 4f, false);
        Label("Title", windowRect, 28f, 8f, 420f, 44f, "TOWN MAP", 36, ColText, TextAnchor.MiddleLeft, true);
        Label("Subtitle", windowRect, 30f, 50f, 900f, 24f, "Indian Phone Shop Town  \u2022  all landmarks, roads & your live location", 17, ColMuted, TextAnchor.MiddleLeft, false);
        Box("TitleAccent", windowRect, null, ColOrange, 30f, 79f, 190f, 3f, false);
        closeButton = MakeButton("CloseButton", windowRect, 58f, 58f, "X", 30, ColRed, Color.white, Close, circleSprite);
        TR((RectTransform)closeButton.transform, 18f, 12f, 58f, 58f);
    }

    void BuildMapArea()
    {
        // rounded frame behind the rectangular map image
        Box("MapFrame", windowRect, roundSprite, ColHeader, 16f, MapTop - 4f, mapW + 8f, MapH + 8f, false);

        mapArea = NewUI("MapArea", windowRect);
        TL(mapArea, 20f, MapTop, mapW, MapH);
        var mapImg = mapArea.gameObject.AddComponent<Image>();
        if (mapTexture != null)
        {
            mapSprite = Sprite.Create(mapTexture, new Rect(0, 0, mapTexture.width, mapTexture.height), new Vector2(0.5f, 0.5f), 100f);
            mapImg.sprite = mapSprite;
        }
        mapImg.color = mapTexture != null ? Color.white : new Color(0.10f, 0.14f, 0.20f, 1f);
        mapImg.raycastTarget = true;
        mapArea.gameObject.AddComponent<RectMask2D>();

        // 1) road names (under the place chips)
        roadsLayer = NewUI("Roads", mapArea);
        Fill(roadsLayer, 0f, 0f, 0f, 0f);
        for (int i = 0; i < TownMapData.Roads.Length; i++) BuildRoadLabel(i, TownMapData.Roads[i]);

        // 2) place chips
        placesLayer = NewUI("Places", mapArea);
        Fill(placesLayer, 0f, 0f, 0f, 0f);
        for (int i = 0; i < TownMapData.Places.Length; i++) BuildPlaceChip(TownMapData.Places[i]);

        // 3) live player marker
        var markerLayer = NewUI("YouLayer", mapArea);
        Fill(markerLayer, 0f, 0f, 0f, 0f);
        markerRoot = NewUI("PlayerMarker", markerLayer);
        markerRoot.anchorMin = new Vector2(0f, 0f); markerRoot.anchorMax = new Vector2(0f, 0f); markerRoot.pivot = new Vector2(0.5f, 0.5f);
        markerRoot.anchoredPosition = Vector2.zero; markerRoot.sizeDelta = new Vector2(44f, 44f);

        pulseA = NewUI("PulseA", markerRoot).gameObject.AddComponent<Image>();
        pulseA.sprite = ringSprite; pulseA.color = new Color(1f, 0.5f, 0.08f, 0.6f); pulseA.raycastTarget = false;
        pulseA.rectTransform.anchorMin = pulseA.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); pulseA.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        pulseA.rectTransform.anchoredPosition = Vector2.zero; pulseA.rectTransform.sizeDelta = new Vector2(64f, 64f);

        pulseB = NewUI("PulseB", markerRoot).gameObject.AddComponent<Image>();
        pulseB.sprite = ringSprite; pulseB.color = new Color(1f, 0.5f, 0.08f, 0.3f); pulseB.raycastTarget = false;
        pulseB.rectTransform.anchorMin = pulseB.rectTransform.anchorMax = new Vector2(0.5f, 0.5f); pulseB.rectTransform.pivot = new Vector2(0.5f, 0.5f);
        pulseB.rectTransform.anchoredPosition = Vector2.zero; pulseB.rectTransform.sizeDelta = new Vector2(64f, 64f);

        var shadowRt = NewUI("Shadow", markerRoot);
        Centered(shadowRt, 42f, 42f);
        shadowRt.anchoredPosition = new Vector2(0f, -2f);
        var shadowImg = shadowRt.gameObject.AddComponent<Image>();
        shadowImg.sprite = circleSprite; shadowImg.color = new Color(0f, 0f, 0f, 0.45f); shadowImg.raycastTarget = false;

        var discRt = NewUI("Disc", markerRoot);
        Centered(discRt, 36f, 36f);
        discImage = discRt.gameObject.AddComponent<Image>();
        discImage.sprite = circleSprite; discImage.color = new Color(0.98f, 0.985f, 1f, 0.99f); discImage.raycastTarget = false;

        var arrowRt = NewUI("Arrow", markerRoot);
        Centered(arrowRt, 27f, 27f);
        arrowImage = arrowRt.gameObject.AddComponent<Image>();
        arrowImage.sprite = arrowSprite; arrowImage.color = TownMapData.PlayerColor; arrowImage.raycastTarget = false;

        // 4) compass badge (top-right corner of the map)
        var comp = NewUI("Compass", mapArea);
        TR(comp, 10f, 10f, 68f, 68f);
        var compImg = comp.gameObject.AddComponent<Image>();
        compImg.sprite = circleSprite; compImg.color = new Color(0.047f, 0.063f, 0.102f, 0.88f); compImg.raycastTarget = false;
        var nLetter = Label("N", comp, 0f, 5f, 68f, 20f, "N", 16, ColGold, TextAnchor.MiddleCenter, true);
        TL(nLetter.rectTransform, 0f, 5f, 68f, 20f);
        var compArrowRt = NewUI("NorthArrow", comp);
        Centered(compArrowRt, 30f, 30f);
        compArrowRt.anchoredPosition = new Vector2(0f, -11f);
        var compArrow = compArrowRt.gameObject.AddComponent<Image>();
        compArrow.sprite = arrowSprite; compArrow.color = ColOrange; compArrow.raycastTarget = false;
    }

    void BuildRoadLabel(int index, MapRoad road)
    {
        var root = NewUI("RoadLabel_" + index, roadsLayer);
        root.anchorMin = new Vector2(0f, 0f); root.anchorMax = new Vector2(0f, 0f); root.pivot = new Vector2(0.5f, 0.5f);
        Vector2 n = TownMapData.BlenderToNorm(road.x, road.y);
        root.anchoredPosition = new Vector2(n.x * mapW, n.y * MapH);

        var bg = NewUI("Bg", root);
        Fill(bg, 0f, 0f, 0f, 0f);
        var bgImg = bg.gameObject.AddComponent<Image>();
        bgImg.sprite = roundSprite; bgImg.type = Image.Type.Sliced; bgImg.pixelsPerUnitMultiplier = 1f;
        bgImg.color = ColRoadBg; bgImg.raycastTarget = false;

        var txt = NewUI("Text", root);
        Fill(txt, 0f, 0f, 0f, 0f);
        var t = txt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = road.label;
        t.fontSize = road.fontSize;
        t.fontStyle = FontStyle.Bold;
        t.color = TownMapData.RoadTextColor;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;
        float tw = Mathf.Ceil(t.preferredWidth);
        root.sizeDelta = new Vector2(tw + 14f, road.fontSize + 8f);
        if (road.vertical) root.localEulerAngles = new Vector3(0f, 0f, 90f);

        roadRoots.Add(root);
        roadTexts.Add(t);
    }

    void BuildPlaceChip(MapPlace place)
    {
        var root = NewUI("Place_" + place.id, placesLayer);
        root.anchorMin = new Vector2(0f, 0f); root.anchorMax = new Vector2(0f, 0f); root.pivot = new Vector2(0.5f, 0.5f);
        Vector2 n = TownMapData.BlenderToNorm(place.labelAt.x, place.labelAt.y);
        root.anchoredPosition = new Vector2(n.x * mapW, n.y * MapH);

        float h = place.fontSize + 12f;
        float w = 100f;

        var borderRt = NewUI("Border", root);
        Centered(borderRt, w + 4f, h + 4f);
        var border = borderRt.gameObject.AddComponent<Image>();
        border.sprite = roundSprite; border.type = Image.Type.Sliced; border.pixelsPerUnitMultiplier = 1f;
        border.color = TownMapData.CategoryColor(place.category); border.raycastTarget = false;

        var bgRt = NewUI("Bg", root);
        Centered(bgRt, w, h);
        var bg = bgRt.gameObject.AddComponent<Image>();
        bg.sprite = roundSprite; bg.type = Image.Type.Sliced; bg.pixelsPerUnitMultiplier = 1f;
        bg.color = ColChipBg; bg.raycastTarget = false;

        var txt = NewUI("Label", root);
        Fill(txt, 0f, 0f, 0f, 0f);
        var t = txt.gameObject.AddComponent<Text>();
        t.font = font;
        t.text = place.label;
        t.fontSize = place.fontSize;
        t.fontStyle = FontStyle.Bold;
        t.color = ColChipText;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.raycastTarget = false;
        t.supportRichText = false;

        float tw = Mathf.Ceil(t.preferredWidth);
        w = tw + 18f;
        root.sizeDelta = new Vector2(w, h);
        bgRt.sizeDelta = new Vector2(w, h);
        borderRt.sizeDelta = new Vector2(w + 4f, h + 4f);

        var ui = new PlaceUi { place = place, root = root, border = border, bg = bg, label = t };
        places[place.id] = ui;
        placeOrder.Add(place.id);
    }

    void BuildSidebar()
    {
        Box("Sidebar", windowRect, roundSprite, ColPanel, sidebarX, MapTop, sidebarW, MapH, true);
        var side = windowRect.Find("Sidebar");
        float sw = sidebarW;

        Label("YouAreHere", side, 18f, 14f, sw - 36f, 22f, "YOU ARE HERE", 16, ColOrange, TextAnchor.MiddleLeft, true);
        livePlaceText = Label("LivePlace", side, 18f, 36f, sw - 36f, 42f, "\u2014", 30, ColText, TextAnchor.MiddleLeft, true);
        liveSubText = Label("LiveTagline", side, 18f, 80f, sw - 36f, 48f, "", 16, ColMuted, TextAnchor.UpperLeft, false, true, 1.02f);

        var zonePill = Box("ZonePill", side, roundSprite, ColPanelDark, 18f, 134f, sw - 36f, 38f, false);
        liveAreaText = Label("ZoneText", zonePill.transform, 0f, 0f, sw - 36f, 38f, "ZONE  \u2022  Bazaar", 17, ColGold, TextAnchor.MiddleCenter, true);
        Fill(liveAreaText.rectTransform, 0f, 0f, 0f, 0f);

        Box("Div1", side, null, new Color(1f, 1f, 1f, 0.08f), 18f, 186f, sw - 36f, 2f, false);
        Label("LegendTitle", side, 18f, 198f, 200f, 22f, "LEGEND", 16, ColGold, TextAnchor.MiddleLeft, true);

        for (int c = 0; c < TownMapData.CategoryNames.Length; c++)
        {
            float y = 228f + c * 33f;
            var row = NewUI("LegendRow_" + c, side);
            TL(row, 0f, y, sw, 28f);
            Box("Dot", row, circleSprite, TownMapData.CategoryColor((MapCategory)c), 18f, 3f, 20f, 20f, false);
            Label("Name", row, 48f, 0f, sw - 66f, 26f, TownMapData.CategoryNames[c], 17, ColText, TextAnchor.MiddleLeft, false);
            legendRowRects.Add(row);
            legendRows++;
        }
        {
            float y = 228f + TownMapData.CategoryNames.Length * 33f + 4f;
            var row = NewUI("LegendRow_you", side);
            TL(row, 0f, y, sw, 28f);
            var disc = Box("Disc", row, circleSprite, new Color(0.98f, 0.985f, 1f, 0.99f), 17f, 2f, 22f, 22f, false);
            var arrRt = NewUI("Arrow", disc.transform);
            Centered(arrRt, 15f, 15f);
            var arr = arrRt.gameObject.AddComponent<Image>();
            arr.sprite = arrowSprite; arr.color = TownMapData.PlayerColor; arr.raycastTarget = false;
            Label("Name", row, 48f, 0f, sw - 66f, 26f, "You are here  \u2022  live", 17, ColText, TextAnchor.MiddleLeft, false);
            legendRowRects.Add(row);
            legendRows++;
        }

        float div2 = 228f + (TownMapData.CategoryNames.Length + 1) * 33f + 12f;
        Box("Div2", side, null, new Color(1f, 1f, 1f, 0.08f), 18f, div2, sw - 36f, 2f, false);
        Label("HowTitle", side, 18f, div2 + 12f, 240f, 22f, "HOW TO READ", 16, ColGold, TextAnchor.MiddleLeft, true);
        Label("How1", side, 18f, div2 + 38f, sw - 36f, 22f, "\u2022  Arrow = your position & facing", 15, ColMuted, TextAnchor.MiddleLeft, false);
        Label("How2", side, 18f, div2 + 60f, sw - 36f, 22f, "\u2022  Chip colour = type of place", 15, ColMuted, TextAnchor.MiddleLeft, false);
        Label("How3", side, 18f, div2 + 82f, sw - 36f, 22f, "\u2022  North is up (compass N)", 15, ColMuted, TextAnchor.MiddleLeft, false);

        Label("GlanceTitle", side, 18f, div2 + 118f, 300f, 22f, "TOWN AT A GLANCE", 16, ColGold, TextAnchor.MiddleLeft, true);
        Label("GlanceLine", side, 18f, div2 + 142f, sw - 36f, 22f, TownMapData.Places.Length + " landmarks  \u2022  " + TownMapData.Roads.Length + " road labels  \u2022  ~324 \u00d7 204 m", 14, ColMuted, TextAnchor.MiddleLeft, false);

        bool touch = hud != null && hud.IsTouchPlatform;
        var tipBox = Box("TipBox", side, roundSprite, ColPanelDark, 16f, MapH - 142f, sw - 32f, 126f, false);
        string tip = touch
            ? "Tip: Tap MAP to open the map and X to close it. The white disc with the orange arrow is you \u2014 it follows where you walk and the way you face."
            : "Tip: Press M to open or close the map, or click MAP. ESC also closes it. The white disc with the orange arrow is you \u2014 it follows where you walk and the way you face.";
        tipText = Label("TipText", tipBox.transform, 14f, 9f, sw - 60f, 108f, tip, 15, ColMuted, TextAnchor.UpperLeft, false, true, 1.03f);
    }

    void BuildFooter()
    {
        bool touch = hud != null && hud.IsTouchPlatform;
        string s = touch
            ? "Tap X to close the map     \u2022     White disc + orange arrow = you (live)"
            : "M  \u2014  open / close map     \u2022     ESC  \u2014  close     \u2022     White disc + orange arrow = you (live)";
        footerText = Label("FooterTip", windowRect, 26f, MapTop + MapH + 12f, mapW + 400f, 30f, s, 18, ColMuted, TextAnchor.MiddleLeft, false);
    }
}
