using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Phase 2 - full-screen invisible drag layer behind the HUD controls.
/// Dragging anywhere that is not the joystick / buttons orbits the third-person camera.
/// </summary>
public class TouchLookArea : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public ThirdPersonCamera cameraRig;
    public float dragScale = 1f;
    int activePointer = int.MinValue;

    public void OnPointerDown(PointerEventData e)
    {
        if (activePointer != int.MinValue) return;
        activePointer = e.pointerId;
    }

    public void OnDrag(PointerEventData e)
    {
        if (e.pointerId != activePointer) return;
        if (cameraRig != null) cameraRig.AddOrbit(e.delta * dragScale);
    }

    public void OnPointerUp(PointerEventData e)
    {
        if (e.pointerId == activePointer) activePointer = int.MinValue;
    }
}
