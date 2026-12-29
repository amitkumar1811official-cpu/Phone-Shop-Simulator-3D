using UnityEngine;

/// <summary>
/// Phase 2 - a named trigger volume around doors / interiors.
/// If "prompt" is set, an Enter/Exit action appears while the player stands inside;
/// activating it fades and teleports the player to teleportPosition (with teleportYaw).
/// If "areaTitle" is set, the HUD location pill shows it while inside (highest titlePriority wins).
/// </summary>
public class AreaZone : MonoBehaviour
{
    public string zoneId;
    [Header("HUD title (optional)")]
    public string areaTitle;
    public int titlePriority;
    [Header("Interaction (optional)")]
    public string prompt;
    public string buttonText = "ENTER";
    public int priority;
    [Header("Teleport target")]
    public Vector3 teleportPosition;
    public float teleportYaw = 180f;
    [Header("Action zone (optional, Phase 3+)")]
    [Tooltip("If set, Interact() raises AreaManager.ZoneAction instead of teleporting. e.g. \"shop_computer\".")]
    public string action = "";

    SphereCollider sphere;
    BoxCollider box;

    void Awake()
    {
        sphere = GetComponent<SphereCollider>();
        box = GetComponent<BoxCollider>();
    }

    /// <summary>Is the world-space test point (player torso) inside this zone?</summary>
    public bool Contains(Vector3 worldPoint)
    {
        if (sphere == null) sphere = GetComponent<SphereCollider>();
        if (box == null) box = GetComponent<BoxCollider>();
        Vector3 local = transform.InverseTransformPoint(worldPoint);
        if (sphere != null)
        {
            return (local - sphere.center).sqrMagnitude <= sphere.radius * sphere.radius;
        }
        if (box != null)
        {
            Vector3 h = box.size * 0.5f;
            Vector3 d = local - box.center;
            return Mathf.Abs(d.x) <= h.x && Mathf.Abs(d.y) <= h.y && Mathf.Abs(d.z) <= h.z;
        }
        return false;
    }
}
