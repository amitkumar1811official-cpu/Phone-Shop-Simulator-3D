using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Phase 4 - small top-centre notification banner (sale closed, walkout, staff restock, new day).
/// Built at runtime on the HUD canvas; uses unscaled time so it also animates while the game is paused.
/// </summary>
public class HudToast : MonoBehaviour
{
    public string LastMessage { get; private set; }
    public int ShowCount { get; private set; }
    public float Alpha { get { return group != null ? group.alpha : 0f; } }
    public float Remaining { get { return remaining; } }
    public float Duration { get { return duration; } }
    public Text LabelText { get { return label; } }
    public RectTransform Root { get { return root; } }

    RectTransform root;
    Text label;
    Image bg;
    CanvasGroup group;
    float remaining;
    float duration = 2.8f;
    bool built;

    public void EnsureBuilt() { Build(); }

    public void Show(string msg, float seconds = 2.8f)
    {
        if (string.IsNullOrEmpty(msg)) return;
        Build();
        if (root == null) return;
        LastMessage = msg;
        ShowCount++;
        duration = Mathf.Max(0.4f, seconds);
        remaining = duration;
        if (label != null) label.text = msg;
        root.gameObject.SetActive(true);
        if (group != null) group.alpha = 0.01f;
        Debug.Log("TOAST " + msg);
    }

    void Build()
    {
        if (built) return;
        built = true;
        var hud = FindFirstObjectByType<GameHUD>();
        var canvas = hud != null ? hud.GetComponent<Canvas>() : null;
        if (canvas == null) return;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var sprite = MakeRoundSprite(64, 18, "ToastRound");

        root = NewUI("Toast", canvas.transform);
        root.anchorMin = new Vector2(0.5f, 1f);
        root.anchorMax = new Vector2(0.5f, 1f);
        root.pivot = new Vector2(0.5f, 1f);
        root.anchoredPosition = new Vector2(0f, -164f);
        root.sizeDelta = new Vector2(920f, 54f);
        group = root.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.interactable = false;
        group.blocksRaycasts = false;
        bg = root.gameObject.AddComponent<Image>();
        bg.sprite = sprite;
        bg.type = Image.Type.Sliced;
        bg.pixelsPerUnitMultiplier = 1f;
        bg.color = new Color(0.055f, 0.075f, 0.125f, 0.94f);
        bg.raycastTarget = false;

        var lrt = NewUI("Label", root);
        lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.pivot = new Vector2(0.5f, 0.5f);
        lrt.offsetMin = new Vector2(18f, 2f); lrt.offsetMax = new Vector2(-18f, -2f);
        label = lrt.gameObject.AddComponent<Text>();
        label.font = font;
        label.fontSize = 23;
        label.fontStyle = FontStyle.Bold;
        label.color = Color.white;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.verticalOverflow = VerticalWrapMode.Overflow;
        label.raycastTarget = false;
        label.supportRichText = false;
        label.text = "";

        // sit above the regular HUD widgets but below modal panels (ShopPanel / BargainPanel) and the fade overlay
        if (hud != null && hud.fadeImage != null)
        {
            int idx = hud.fadeImage.transform.GetSiblingIndex();
            for (int i = 0; i < canvas.transform.childCount; i++)
            {
                string n = canvas.transform.GetChild(i).name;
                if (n == "ShopPanel" || n == "BargainPanel") { idx = Mathf.Min(idx, i); break; }
            }
            root.SetSiblingIndex(idx);
        }
        root.gameObject.SetActive(false);
    }

    void Update()
    {
        if (!built || root == null || remaining <= 0f) return;
        remaining -= Time.unscaledDeltaTime;
        if (remaining <= 0f)
        {
            remaining = 0f;
            if (group != null) group.alpha = 0f;
            root.gameObject.SetActive(false);
            return;
        }
        if (group != null)
        {
            float fadeIn = Mathf.Clamp01((duration - remaining) / 0.16f);
            float fadeOut = Mathf.Clamp01(remaining / 0.4f);
            group.alpha = Mathf.Min(fadeIn, fadeOut);
        }
    }

    // ------------------------------------------------------------ tiny UI helpers
    static RectTransform NewUI(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = 5;
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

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
}
