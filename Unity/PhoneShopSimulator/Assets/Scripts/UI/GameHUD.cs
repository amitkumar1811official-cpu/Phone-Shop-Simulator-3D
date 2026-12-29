using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Phase 2 - glues the uGUI HUD to the AreaManager.
/// Shared: location pill (Bazaar / Phone Shop / My Home / Warehouse) + black fade overlay.
/// Controls are platform-adaptive:
///   * Android / touch device (Application.isMobilePlatform): virtual joystick + Enter/Exit prompt pill + orange button.
///   * Unity Editor / desktop: NO touch overlay - the hint line doubles as the prompt ("E — Enter Phone Shop")
///     and the player uses WASD / arrow keys, mouse drag (TouchLookArea) and the E key.
/// </summary>
public class GameHUD : MonoBehaviour
{
    public AreaManager area;
    public Text locationText;
    /// <summary>Phase 5 - top-right clock + weather pill text, written every minute by DayNightWeather.</summary>
    public Text clockText;
    public Text promptText;
    public Text buttonLabel;
    public Text hintText;
    public CanvasGroup interactGroup;
    public Button interactButton;
    public Image fadeImage;
    public TouchJoystick joystick;

    public const string HintTouch = "Left stick: walk / turn   •   Drag screen: look   •   ENTER / EXIT: door";
    public const string HintDesktop = "WASD / Arrows: walk / turn   •   Drag mouse: look   •   E: door";
    public static readonly Color HintColor = new Color(1f, 1f, 1f, 0.9f);
    public static readonly Color HintPromptColor = new Color(1f, 0.82f, 0.35f, 1f);

    float groupAlpha;
    bool lastHasPrompt;
    string lastPrompt = "";
    string lastButton = "";
    float lastFade = -1f;
    bool touchControls;
    string lastHint = "";
    bool lastHintPromptState;
    Image hintBackdrop;
    float hintBackdropWidth = -1f;

    /// <summary>True on real touch devices (Android build). False in the Unity Editor / desktop builds.</summary>
    public bool IsTouchPlatform { get { return Application.isMobilePlatform; } }
    /// <summary>True while the mobile touch overlay (joystick + prompt pill + button) is active.</summary>
    public bool TouchControlsActive { get { return touchControls; } }
    public bool JoystickActive { get { return joystick != null && joystick.gameObject.activeInHierarchy; } }
    public bool InteractUIActive { get { return interactGroup != null && interactGroup.gameObject.activeInHierarchy; } }

    void Awake()
    {
        if (interactButton != null)
        {
            interactButton.onClick.RemoveAllListeners();
            interactButton.onClick.AddListener(OnInteractClicked);
        }
        ApplyLayout(Application.isMobilePlatform);
    }

    void OnEnable()
    {
        if (area != null)
        {
            area.AreaTitleChanged += OnAreaTitleChanged;
            area.PromptChanged += RefreshPrompt;
        }
    }

    void OnDisable()
    {
        if (area != null)
        {
            area.AreaTitleChanged -= OnAreaTitleChanged;
            area.PromptChanged -= RefreshPrompt;
        }
    }

    void Start()
    {
        if (area != null)
        {
            if (locationText != null) locationText.text = area.CurrentAreaTitle;
            RefreshPrompt();
        }
        groupAlpha = 0f;
        ApplyGroup(0f);
        RefreshHint();
    }

    /// <summary>Switch between the mobile touch overlay (true) and the desktop keyboard/mouse HUD (false).</summary>
    public void SetTouchLayout(bool touch)
    {
        ApplyLayout(touch);
        RefreshHint();
    }

    void ApplyLayout(bool touch)
    {
        touchControls = touch;
        if (joystick != null && joystick.gameObject.activeSelf != touch) joystick.gameObject.SetActive(touch);
        if (interactGroup != null && interactGroup.gameObject.activeSelf != touch) interactGroup.gameObject.SetActive(touch);
        if (!touch)
        {
            groupAlpha = 0f;
            ApplyGroup(0f);
        }
        lastHint = "";
        RefreshHint();
    }

    void RefreshHint()
    {
        if (hintText == null) return;
        bool has = area != null && area.HasPrompt;
        string hint;
        bool promptStyle = false;
        if (touchControls)
        {
            hint = HintTouch;
        }
        else if (has)
        {
            hint = "E  —  " + area.PromptText;
            promptStyle = true;
        }
        else
        {
            hint = HintDesktop;
        }
        if (hint != lastHint || promptStyle != lastHintPromptState)
        {
            lastHint = hint;
            lastHintPromptState = promptStyle;
            hintText.text = hint;
            hintText.color = promptStyle ? HintPromptColor : HintColor;
        }
        RefreshHintBackdrop();
    }

    /// <summary>Dark navy pill behind the hint line (same sprite as the location pill) so the desktop control
    /// hints / amber E-prompt stay readable over bright world surfaces such as the shop signboard.</summary>
    void RefreshHintBackdrop()
    {
        if (hintText == null) return;
        if (hintBackdrop == null)
        {
            var parent = hintText.transform.parent;
            if (parent == null) return;
            var go = new GameObject("HintBackdrop", typeof(RectTransform));
            go.layer = hintText.gameObject.layer;
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(hintText.transform.GetSiblingIndex());
            hintBackdrop = go.AddComponent<Image>();
            hintBackdrop.color = new Color(0.055f, 0.07f, 0.11f, 0.76f);
            hintBackdrop.raycastTarget = false;
            var pill = parent.Find("LocationPill");
            if (pill != null)
            {
                var src = pill.GetComponent<Image>();
                if (src != null)
                {
                    hintBackdrop.sprite = src.sprite;
                    hintBackdrop.type = src.type;
                    hintBackdrop.pixelsPerUnitMultiplier = src.pixelsPerUnitMultiplier;
                }
            }
            var brt = (RectTransform)go.transform;
            var trt = hintText.rectTransform;
            brt.anchorMin = trt.anchorMin;
            brt.anchorMax = trt.anchorMax;
            brt.pivot = trt.pivot;
            brt.anchoredPosition = trt.anchoredPosition;
            brt.sizeDelta = new Vector2(420f, 48f);
        }
        float w = Mathf.Clamp(hintText.preferredWidth + 72f, 240f, 1880f);
        if (Mathf.Abs(w - hintBackdropWidth) > 0.5f)
        {
            hintBackdropWidth = w;
            hintBackdrop.rectTransform.sizeDelta = new Vector2(w, 48f);
        }
        bool show = !string.IsNullOrEmpty(hintText.text);
        if (hintBackdrop.gameObject.activeSelf != show) hintBackdrop.gameObject.SetActive(show);
    }

    void OnAreaTitleChanged(string title)
    {
        if (locationText != null) locationText.text = title;
    }

    static bool ModalBlocking { get { return ShopComputerUI.ModalOpen || BargainUI.ModalOpen || MapUI.ModalOpen; } }

    void OnInteractClicked()
    {
        if (area == null || ModalBlocking) return;
        AudioDirector.ClickStatic();
        area.Interact();
    }

    void RefreshPrompt()
    {
        if (area == null) return;
        bool has = area.HasPrompt;
        string p = has ? area.PromptText : "";
        string b = has ? area.ButtonText : "";
        if (p != lastPrompt)
        {
            lastPrompt = p;
            if (promptText != null) promptText.text = p;
        }
        if (b != lastButton)
        {
            lastButton = b;
            if (buttonLabel != null) buttonLabel.text = b;
        }
        lastHasPrompt = has;
        RefreshHint();
    }

    void Update()
    {
        if (area == null) return;

        // keyboard shortcut for Unity Editor / desktop builds (touch devices use the orange button)
        if (!touchControls)
        {
            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame && !ModalBlocking) area.Interact();
        }

        // prompt state can change every frame via AreaManager zones
        bool has = area.HasPrompt;
        if (has != lastHasPrompt) RefreshPrompt();

        if (touchControls)
        {
            // interact button + prompt fade in/out
            float target = has ? 1f : 0f;
            float dt = Time.unscaledDeltaTime;
            if (groupAlpha != target)
            {
                groupAlpha = Mathf.MoveTowards(groupAlpha, target, dt * 6.5f);
                ApplyGroup(groupAlpha);
            }
        }
        // always cheap: no-op unless the prompt state changed
        RefreshHint();

        // fade overlay
        float fa = area.FadeAlpha;
        if (fadeImage != null && Mathf.Abs(fa - lastFade) > 0.001f)
        {
            lastFade = fa;
            Color c = fadeImage.color;
            c.a = fa;
            fadeImage.color = c;
            fadeImage.raycastTarget = fa > 0.05f;
            fadeImage.enabled = fa > 0.001f;
        }
    }

    void ApplyGroup(float a)
    {
        if (interactGroup == null) return;
        interactGroup.alpha = a;
        interactGroup.interactable = a > 0.5f;
        interactGroup.blocksRaycasts = a > 0.5f;
    }
}
