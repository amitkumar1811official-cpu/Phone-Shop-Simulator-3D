using System.Collections;
using UnityEngine;

/// <summary>
/// Phase 2 - evaluates AreaZones every frame: tracks current area title (Bazaar / Phone Shop / My Home / Warehouse),
/// exposes the active prompt (Enter/Exit) and performs the fade-out -> teleport -> fade-in transition.
/// </summary>
public class AreaManager : MonoBehaviour
{
    public static AreaManager Instance { get; private set; }

    public PlayerController player;
    public ThirdPersonCamera followCamera;
    public AreaZone[] zones;
    public string defaultAreaTitle = "Bazaar";

    public float fadeOutDuration = 0.20f;
    public float fadeInDuration = 0.24f;

    AreaZone activePromptZone;
    float fadeAlpha;
    bool transitioning;

    public AreaZone ActivePromptZone { get { return activePromptZone; } }
    public bool HasPrompt { get { return activePromptZone != null && !transitioning; } }
    public string PromptText { get { return activePromptZone != null ? activePromptZone.prompt : ""; } }
    public string ButtonText { get { return activePromptZone != null && !string.IsNullOrEmpty(activePromptZone.buttonText) ? activePromptZone.buttonText : "ENTER"; } }
    public string CurrentAreaTitle { get; private set; }
    public float FadeAlpha { get { return fadeAlpha; } }
    public bool IsTransitioning { get { return transitioning; } }
    public int TeleportCount { get; private set; }
    public string LastTeleportZoneId { get; private set; }

    public event System.Action<string> AreaTitleChanged;
    public event System.Action PromptChanged;
    /// <summary>Raised by Interact() for zones whose "action" is set (non-teleport zones, e.g. shop_computer).</summary>
    public event System.Action<AreaZone> ZoneAction;

    void Awake()
    {
        Instance = this;
        CurrentAreaTitle = defaultAreaTitle;
        if (zones == null) zones = new AreaZone[0];
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void SetZones(AreaZone[] z)
    {
        zones = z ?? new AreaZone[0];
    }

    void Update()
    {
        if (player == null) return;
        Vector3 test = player.Position + Vector3.up * 0.9f;

        AreaZone best = null;
        string title = defaultAreaTitle;
        int bestTitlePrio = 0;
        bool hasTitle = false;

        if (!transitioning)
        {
            for (int i = 0; i < zones.Length; i++)
            {
                var z = zones[i];
                if (z == null || !z.isActiveAndEnabled || string.IsNullOrEmpty(z.zoneId)) continue;
                if (!z.Contains(test)) continue;

                if (!string.IsNullOrEmpty(z.prompt) && (best == null || z.priority > best.priority))
                    best = z;

                if (!string.IsNullOrEmpty(z.areaTitle) && (!hasTitle || z.titlePriority > bestTitlePrio))
                {
                    title = z.areaTitle;
                    bestTitlePrio = z.titlePriority;
                    hasTitle = true;
                }
            }
        }
        else
        {
            // freeze prompt during a fade to avoid flicker
            best = activePromptZone;
            title = CurrentAreaTitle;
        }

        if (best != activePromptZone)
        {
            activePromptZone = best;
            if (PromptChanged != null) PromptChanged();
        }
        if (title != CurrentAreaTitle)
        {
            CurrentAreaTitle = title;
            if (AreaTitleChanged != null) AreaTitleChanged(title);
        }
    }

    /// <summary>Activate the current prompt (Enter / Exit button, E key). Returns false if nothing to do.</summary>
    /// <summary>Lets a system (e.g. CustomerDirector) re-notify the HUD after editing the active zone's prompt text.</summary>
    public void NotifyPromptChanged()
    {
        if (PromptChanged != null) PromptChanged();
    }

    public bool Interact()
    {
        if (transitioning || activePromptZone == null) return false;
        var zone = activePromptZone;
        if (!string.IsNullOrEmpty(zone.action))
        {
            if (ZoneAction != null) ZoneAction(zone);
            return true;
        }
        StartCoroutine(TeleportRoutine(zone));
        return true;
    }

    IEnumerator TeleportRoutine(AreaZone zone)
    {
        transitioning = true;
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / fadeOutDuration;
            fadeAlpha = Mathf.Clamp01(t);
            yield return null;
        }
        fadeAlpha = 1f;
        yield return null;

        if (player != null) player.Teleport(zone.teleportPosition, zone.teleportYaw);
        if (followCamera != null && player != null) followCamera.SnapToYaw(zone.teleportYaw);
        TeleportCount++;
        LastTeleportZoneId = zone.zoneId;

        // let physics settle one frame behind the black screen
        yield return null;

        t = 1f;
        while (t > 0f)
        {
            t -= Time.unscaledDeltaTime / fadeInDuration;
            fadeAlpha = Mathf.Clamp01(t);
            yield return null;
        }
        fadeAlpha = 0f;
        transitioning = false;
    }

    void OnDisable()
    {
        StopAllCoroutines();
        transitioning = false;
        fadeAlpha = 0f;
    }
}
