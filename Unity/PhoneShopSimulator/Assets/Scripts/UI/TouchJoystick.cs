using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Phase 2 - virtual joystick for uGUI + Input System UI module.
/// Put on the joystick base Image; assign the knob RectTransform. Values are normalized (-1..1).
/// </summary>
public class TouchJoystick : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public static TouchJoystick Instance { get; private set; }

    public RectTransform baseRect;
    public RectTransform knob;
    public float deadZone = 0.12f;
    public float radiusFactor = 0.72f;   // fraction of half the base width the knob can travel
    public bool IsHeld { get; private set; }

    RectTransform rt;
    Canvas canvas;
    int activePointer = int.MinValue;
    Vector2 value;

    public Vector2 Value { get { return value; } }

    void Awake()
    {
        rt = (RectTransform)transform;
        if (baseRect == null) baseRect = rt;
        canvas = GetComponentInParent<Canvas>();
        Instance = this;
    }

    void OnEnable()
    {
        Instance = this;
    }

    void OnDisable()
    {
        if (Instance == this) Instance = null;
        ResetStick();
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void ResetStick()
    {
        activePointer = int.MinValue;
        IsHeld = false;
        value = Vector2.zero;
        if (knob != null) knob.anchoredPosition = Vector2.zero;
    }

    public void OnPointerDown(PointerEventData e)
    {
        activePointer = e.pointerId;
        IsHeld = true;
        UpdateValue(e);
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId != activePointer) return;
        UpdateValue(e);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId != activePointer) return;
        ResetStick();
    }

    void UpdateValue(PointerEventData e)
    {
        Camera cam = null;
        if (canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay)
            cam = canvas.worldCamera;

        Vector2 local;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(baseRect, e.position, cam, out local))
            return;

        float maxR = baseRect.rect.width * 0.5f * radiusFactor;
        if (maxR < 1f) return;

        Vector2 clamped = Vector2.ClampMagnitude(local, maxR);
        if (knob != null) knob.anchoredPosition = clamped;

        Vector2 v = clamped / maxR;
        float m = v.magnitude;
        if (m <= deadZone) value = Vector2.zero;
        else value = v / m * Mathf.Clamp01((m - deadZone) / (1f - deadZone));
    }
}
