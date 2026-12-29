using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Third-person chase camera.
/// Default behaviour: the camera sits BEHIND the character, follows every step, and swings with
/// every turn so the character is always seen from behind. Look-dragging (mouse / touch) lets the
/// player peek around; once the drag ends (or the character starts walking / turning) the camera
/// eases back in behind the character. Pinch / mouse wheel zooms, and a sphere-cast against the
/// World layer keeps walls from blocking the view.
/// </summary>
public class ThirdPersonCamera : MonoBehaviour
{
    [Header("Target")]
    public Transform target;
    public float pivotHeight = 1.42f;
    public Vector3 pivotOffset = Vector3.zero;

    [Header("Orbit")]
    public float distance = 4.1f;
    public float minDistance = 1.6f;
    public float maxDistance = 6.6f;
    public float yaw = 180f;
    public float pitch = 14f;
    public float minPitch = -10f;
    public float maxPitch = 58f;
    public float yawSensitivity = 0.16f;   // degrees per screen pixel (at ~1080 wide)
    public float pitchSensitivity = 0.12f;
    public bool invertY = false;

    [Header("Follow")]
    public bool autoBehind = true;          // keep the camera behind the character (turns + walking)
    public float behindSmooth = 18f;        // how fast the camera swings in behind while walking / turning
    public float lookRecenterDelay = 1.1f;  // idle seconds after a look-drag before the camera eases back behind
    public float lookRecenterSmooth = 4f;   // how gentle that automatic return is
    public float lookDragHold = 0.12f;      // manual look wins this long after the last drag sample

    [Header("Smoothing")]
    public float orbitSmooth = 22f;
    public float followSmooth = 16f;
    public float zoomSmooth = 10f;

    [Header("Collision")]
    public LayerMask collisionMask;
    public float collisionRadius = 0.22f;
    public float minCollisionDistance = 0.55f;

    float targetYaw, targetPitch, targetDistance;
    float curYaw, curPitch, curDist;
    Vector3 curPivot;
    bool snapped;
    PlayerController player;
    bool lookPending;                       // a look-drag happened and the camera has not returned behind yet
    float lastLookInputTime = -999f;

    // pinch state
    bool pinchActive;
    float pinchPrevDist;

    public float Yaw { get { return curYaw; } }
    public float Distance { get { return curDist; } }
    /// <summary>True while a look-drag is still actively holding the camera away from the behind view.</summary>
    public bool IsFreeLooking { get { return lookPending && (Time.unscaledTime - lastLookInputTime) < lookDragHold; } }

    void Awake()
    {
        if (collisionMask.value == 0) collisionMask = 1 << LayerMask.NameToLayer("World");
        targetYaw = curYaw = yaw;
        targetPitch = curPitch = pitch;
        targetDistance = distance;
        curDist = distance;
    }

    void Start()
    {
        if (target == null)
        {
            var pc = Object.FindFirstObjectByType<PlayerController>();
            if (pc != null) target = pc.transform;
        }
        if (target != null)
        {
            player = target.GetComponent<PlayerController>();
            curPivot = target.position + Vector3.up * pivotHeight + pivotOffset;
            yaw = targetYaw = curYaw = target.eulerAngles.y;
            snapped = true;
            ApplyTransform();
        }
    }

    /// <summary>Manual look: add orbit from a drag delta in screen pixels. The camera returns behind the character afterwards.</summary>
    public void AddOrbit(Vector2 pixelDelta)
    {
        float k = Mathf.Clamp(Screen.width / 1080f, 0.55f, 1.5f);
        targetYaw += pixelDelta.x * yawSensitivity / k;
        targetPitch += (invertY ? -1f : 1f) * pixelDelta.y * pitchSensitivity / k;
        targetPitch = Mathf.Clamp(targetPitch, minPitch, maxPitch);
        lookPending = true;
        lastLookInputTime = Time.unscaledTime;
    }

    public void ZoomBy(float delta)
    {
        targetDistance = Mathf.Clamp(targetDistance + delta, minDistance, maxDistance);
    }

    /// <summary>Snap directly behind a player facing yawDeg (camera looks the same way as the player).</summary>
    public void SnapToYaw(float yawDeg)
    {
        targetYaw = curYaw = yawDeg;
        yaw = yawDeg;
        targetPitch = curPitch = Mathf.Clamp(pitch, minPitch, maxPitch);
        targetDistance = Mathf.Clamp(distance, minDistance, maxDistance);
        curDist = targetDistance;
        lookPending = false;
        if (target != null)
        {
            curPivot = target.position + Vector3.up * pivotHeight + pivotOffset;
            snapped = true;
            ApplyTransform();
        }
    }

    void Update()
    {
        // pinch zoom (two fingers)
        var ts = Touchscreen.current;
        if (ts != null)
        {
            Vector2 p0 = Vector2.zero, p1 = Vector2.zero;
            int n = 0;
            var touches = ts.touches;
            for (int i = 0; i < touches.Count && n < 2; i++)
            {
                if (!touches[i].press.isPressed) continue;
                Vector2 p = touches[i].position.ReadValue();
                if (n == 0) p0 = p; else p1 = p;
                n++;
            }
            if (n == 2)
            {
                float d = Vector2.Distance(p0, p1);
                if (pinchActive)
                {
                    float delta = (pinchPrevDist - d) * 0.012f;
                    ZoomBy(delta);
                }
                pinchPrevDist = d;
                pinchActive = true;
            }
            else pinchActive = false;
        }
        var mouse = Mouse.current;
        if (mouse != null)
        {
            float sc = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(sc) > 0.01f) ZoomBy(-sc * 0.0025f);
        }
    }

    void LateUpdate()
    {
        if (target == null) return;
        float dt = Time.unscaledDeltaTime;
        if (dt <= 0f) return;
        if (!snapped)
        {
            curYaw = targetYaw = yaw;
            curPitch = targetPitch = pitch;
            curDist = targetDistance = distance;
            curPivot = target.position + Vector3.up * pivotHeight + pivotOffset;
            snapped = true;
        }

        float yawSmooth = orbitSmooth;
        if (autoBehind)
        {
            if (player == null) player = target.GetComponent<PlayerController>();
            float playerYaw = target.eulerAngles.y;
            float sinceLook = Time.unscaledTime - lastLookInputTime;
            bool manualLookNow = lookPending && sinceLook < lookDragHold;

            if (player != null && player.HasControlInput && !manualLookNow)
            {
                // walking or turning: swing in and stay directly behind the character (follows every turn)
                targetYaw = playerYaw;
                yawSmooth = behindSmooth;
                lookPending = false;
            }
            else if (lookPending && !manualLookNow && sinceLook >= lookRecenterDelay)
            {
                // look-drag released while standing still: ease back behind the character
                targetYaw = playerYaw;
                yawSmooth = lookRecenterSmooth;
                if (Mathf.Abs(Mathf.DeltaAngle(curYaw, playerYaw)) < 0.4f && Mathf.Abs(Mathf.DeltaAngle(targetYaw, playerYaw)) < 0.4f)
                    lookPending = false;
            }
        }

        curYaw = Mathf.LerpAngle(curYaw, targetYaw, 1f - Mathf.Exp(-yawSmooth * dt));
        curPitch = Mathf.Lerp(curPitch, targetPitch, 1f - Mathf.Exp(-orbitSmooth * dt));
        Vector3 pivotGoal = target.position + Vector3.up * pivotHeight + pivotOffset;
        curPivot = Vector3.Lerp(curPivot, pivotGoal, 1f - Mathf.Exp(-followSmooth * dt));

        // collision: cast from pivot toward the camera
        Quaternion rot = Quaternion.Euler(curPitch, curYaw, 0f);
        Vector3 dir = rot * Vector3.back; // pivot -> camera
        float allowed = targetDistance;
        RaycastHit hit;
        if (Physics.SphereCast(curPivot, collisionRadius, dir, out hit, targetDistance, collisionMask, QueryTriggerInteraction.Ignore))
            allowed = Mathf.Max(minCollisionDistance, hit.distance - 0.06f);
        // pull in quickly when blocked, ease back out slowly
        float zs = allowed < curDist ? 45f : zoomSmooth;
        curDist = Mathf.Lerp(curDist, allowed, 1f - Mathf.Exp(-zs * dt));
        ApplyTransform();
    }

    void ApplyTransform()
    {
        if (target == null) return;
        Quaternion rot = Quaternion.Euler(curPitch, curYaw, 0f);
        Vector3 dir = rot * Vector3.back;
        Vector3 pos = curPivot + dir * curDist;
        transform.position = pos;
        Vector3 look = curPivot + Vector3.up * 0.12f;
        transform.rotation = Quaternion.LookRotation(look - pos, Vector3.up);
    }
}
