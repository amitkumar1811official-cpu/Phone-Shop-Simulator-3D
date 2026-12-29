using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering;
using UnityEngine.UI;

/// <summary>
/// Phase 2 - automated play-mode verification driver.
/// Lives in the scene only during the batchmode test (added by Phase2PlayTest.Run, never saved).
/// Drives the player through simulated joystick input, clicks the Enter/Exit UI button,
/// checks colliders / zones / animator / HUD and captures composite screenshots
/// (Main Camera renders the 3D world + the Screen Space canvas into one 1280x720 = 16:9 RenderTexture).
/// </summary>
public class Phase2TestDriver : MonoBehaviour
{
    public string outDir = "";
    public int shotWidth = 1280;
    public int shotHeight = 720;
    public bool editorOrientationOk;
    public string editorOrientationDetail = "";

    public bool IsFinished { get; private set; }
    public int FailCount { get; private set; }

    PlayerController pc;
    ThirdPersonCamera camRig;
    AreaManager am;
    GameHUD hud;
    Camera mainCam;
    Camera uiCam;
    Canvas canvas;
    readonly StringBuilder sb = new StringBuilder();
    int passCount;
    readonly List<string> shotLog = new List<string>();
    readonly List<float> shotNonBg = new List<float>();
    readonly List<int> shotColors = new List<int>();

    // ------------------------------------------------------------------ helpers
    void Note(string msg)
    {
        Debug.Log("PHASE2_TEST INFO " + msg);
        sb.AppendLine("INFO " + msg);
    }

    void Check(string name, bool ok, string detail)
    {
        if (ok) passCount++; else FailCount++;
        string line = (ok ? "PASS " : "FAIL ") + name + " | " + detail;
        Debug.Log("PHASE2_TEST " + line);
        sb.AppendLine(line);
    }

    static string V(Vector3 v)
    {
        return string.Format("({0:F2},{1:F2},{2:F2})", v.x, v.y, v.z);
    }

    IEnumerator WaitSeconds(float s)
    {
        float t = 0f;
        int guard = 0;
        while (t < s && guard++ < 20000)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
    }

    IEnumerator WaitNotTransitioning(float timeout)
    {
        float t = 0f;
        int guard = 0;
        while (am.IsTransitioning && t < timeout && guard++ < 20000)
        {
            t += Time.unscaledDeltaTime;
            yield return null;
        }
        yield return null;
        yield return null;
    }

    IEnumerator TakeShot(string fileName)
    {
        var rt = new RenderTexture(shotWidth, shotHeight, 24, RenderTextureFormat.ARGB32);
        rt.antiAliasing = 1;
        rt.Create();
        var prevMain = mainCam.targetTexture;
        mainCam.targetTexture = rt;
        yield return null;
        yield return null;
        // batchmode has no automatic end-of-frame rendering (WaitForEndOfFrame never fires),
        // so rebuild the canvas for the 720x1280 target and submit a render request for the
        // Main Camera - it renders the 3D world AND the Screen Space - Camera canvas in one pass.
        if (canvas != null) Canvas.ForceUpdateCanvases();
        yield return null;
        if (canvas != null) Canvas.ForceUpdateCanvases();
        yield return null;

        bool rendered = false;
        string renderPath = "none";
        try
        {
            var req = new RenderPipeline.StandardRequest();
            req.destination = rt;
            if (RenderPipeline.SupportsRenderRequest(mainCam, req))
            {
                RenderPipeline.SubmitRenderRequest(mainCam, req);
                rendered = true;
                renderPath = "SubmitRenderRequest";
            }
        }
        catch (System.Exception e) { Debug.LogWarning("PHASE2_TEST SHOT_REQ_WARN " + e.Message); }
        if (!rendered)
        {
            mainCam.Render();   // fallback: base camera only (URP stack may not be included)
            renderPath = "Camera.Render";
        }
        var prevActive = RenderTexture.active;
        RenderTexture.active = rt;
        var tex = new Texture2D(shotWidth, shotHeight, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, shotWidth, shotHeight), 0, 0);
        tex.Apply();
        RenderTexture.active = prevActive;
        mainCam.targetTexture = prevMain;
        byte[] png = tex.EncodeToPNG();
        string path = Path.Combine(outDir, fileName);
        File.WriteAllBytes(path, png);
        var px = tex.GetPixels32();
        Color32 bg = px[0];             // bottom-left corner = raw 3D world pixel (no HUD there)
        long sum = 0; int nonBlack = 0, nonBg = 0, samples = 0;
        var seen = new HashSet<int>();
        for (int i = 0; i < px.Length; i += 17)
        {
            Color32 c = px[i];
            int lum = c.r + c.g + c.b;
            sum += lum;
            if (lum > 24) nonBlack++;
            int d = Mathf.Abs(c.r - bg.r) + Mathf.Abs(c.g - bg.g) + Mathf.Abs(c.b - bg.b);
            if (d > 36) nonBg++;
            seen.Add(((c.r >> 4) << 8) | ((c.g >> 4) << 4) | (c.b >> 4));
            samples++;
        }
        float mean = (float)sum / (3f * Mathf.Max(1, samples));
        float nonBlackPct = (float)nonBlack / Mathf.Max(1, samples);
        float nonBgPct = (float)nonBg / Mathf.Max(1, samples);
        int colors = seen.Count;
        shotNonBg.Add(nonBgPct);
        shotColors.Add(colors);
        string line = string.Format("{0} meanLum={1:F1} nonBlack={2:P0} worldPx={3:P0} colors={4} bytes={5} via={6}",
            fileName, mean, nonBlackPct, nonBgPct, colors, png.Length, renderPath);
        shotLog.Add(line);
        Debug.Log("PHASE2_TEST SHOT " + line);
        sb.AppendLine("SHOT " + line);
        Destroy(tex);
        rt.Release();
        Destroy(rt);
        yield return null;
    }

    // ------------------------------------------------------------------ main
    void Start()
    {
        StartCoroutine(Run());
    }

    IEnumerator PressEKey()
    {
        // simulates a real keyboard tap through the Input System so GameHUD.Update handles it.
        // batchmode has no focused Game View, so temporarily ignore focus for the queued event.
        var st = InputSystem.settings;
        var prevBg = st.backgroundBehavior;
        var prevEd = st.editorInputBehaviorInPlayMode;
        st.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        st.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
        var kb = Keyboard.current;
        if (kb == null) kb = InputSystem.AddDevice<Keyboard>();
        Debug.Log("PHASE2_TEST INFO pressE kb=" + (kb != null) + " enabled=" + (kb != null && kb.enabled) + " bg=" + st.backgroundBehavior + " ed=" + st.editorInputBehaviorInPlayMode);
        InputSystem.QueueStateEvent(kb, new KeyboardState(Key.E));
        yield return null;
        yield return null;
        yield return null;
        InputSystem.QueueStateEvent(kb, new KeyboardState());
        yield return null;
        st.backgroundBehavior = prevBg;
        st.editorInputBehaviorInPlayMode = prevEd;
    }

    IEnumerator Run()
    {
        if (!string.IsNullOrEmpty(outDir))
        {
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(outDir, "p2_*.png")) { try { File.Delete(f); } catch { } }
        }

        yield return null;
        yield return null;
        yield return null;

        pc = FindFirstObjectByType<PlayerController>();
        camRig = FindFirstObjectByType<ThirdPersonCamera>();
        am = FindFirstObjectByType<AreaManager>();
        hud = FindFirstObjectByType<GameHUD>();
        mainCam = Camera.main;
        if (mainCam == null && camRig != null) mainCam = camRig.GetComponent<Camera>();
        if (mainCam == null) mainCam = FindFirstObjectByType<Camera>(); // last resort (scene has main + UI camera; UI cam has depth 10)
        if (hud != null) canvas = hud.GetComponent<Canvas>();
        if (canvas != null) uiCam = canvas.worldCamera;

        Check("scene_refs", pc != null && camRig != null && am != null && hud != null && mainCam != null && uiCam != null && canvas != null,
            "pc=" + (pc != null) + " camRig=" + (camRig != null) + " areaMgr=" + (am != null) + " hud=" + (hud != null) +
            " mainCam=" + (mainCam != null) + " uiCam=" + (uiCam != null) + " canvas=" + (canvas != null));
        if (pc == null || camRig == null || am == null || hud == null || mainCam == null || uiCam == null || canvas == null)
        {
            yield return Finish("missing scene references");
            yield break;
        }

        int meshCols = FindObjectsByType<MeshCollider>(FindObjectsSortMode.None).Length;
        int boxCols = FindObjectsByType<BoxCollider>(FindObjectsSortMode.None).Length;
        int capsCols = FindObjectsByType<CapsuleCollider>(FindObjectsSortMode.None).Length;
        Check("collider_counts", meshCols >= 60 && boxCols >= 170 && capsCols == 100,
            "mesh=" + meshCols + " box=" + boxCols + " capsule=" + capsCols);

        int worldLayer = LayerMask.NameToLayer("World");
        int playerLayer = LayerMask.NameToLayer("Player");
        Check("layers", worldLayer == 6 && playerLayer == 7 && pc.gameObject.layer == 7,
            "World=" + worldLayer + " Player=" + playerLayer + " playerGoLayer=" + pc.gameObject.layer + " camMask=" + camRig.collisionMask.value);

        // 16:9 landscape: project orientation is landscape-only and captures are 1280x720 (16:9)
        Check("landscape_16_9_view", editorOrientationOk && shotWidth == 1280 && shotHeight == 720 && shotWidth * 9 == shotHeight * 16,
            "projectOrientation=[" + editorOrientationDetail + "] capture=" + shotWidth + "x" + shotHeight + " ratio=16:9");

        // platform-adaptive HUD: the Unity Editor / desktop run must NOT show the touch overlay
        Check("editor_hud_hides_touch_controls",
            !hud.IsTouchPlatform && !hud.TouchControlsActive && !hud.JoystickActive && !hud.InteractUIActive &&
            hud.hintText.text.Contains("WASD") && hud.hintText.text.Contains("E: door"),
            "isTouchPlatform=" + hud.IsTouchPlatform + " touchControls=" + hud.TouchControlsActive +
            " joystickActive=" + hud.JoystickActive + " interactUIActive=" + hud.InteractUIActive + " hint=\"" + hud.hintText.text + "\"");

        // ---------------- settle at spawn
        yield return WaitSeconds(0.7f);
        Vector3 spawnPos = pc.Position;
        Check("spawn_position", Mathf.Abs(spawnPos.x + 41f) < 0.5f && Mathf.Abs(spawnPos.z + 3.6f) < 0.6f && spawnPos.y > -0.05f && spawnPos.y < 0.35f,
            "pos=" + V(spawnPos) + " grounded=" + pc.IsGrounded + " camDist=" + camRig.Distance.ToString("F2"));
        Check("spawn_title_bazaar", am.CurrentAreaTitle == "Bazaar" && !am.HasPrompt,
            "title=" + am.CurrentAreaTitle + " prompt=" + (am.HasPrompt ? am.PromptText : "<none>") + " hudLoc=" + (hud.locationText != null ? hud.locationText.text : "<null>"));
        Vector3 toCam = mainCam.transform.position - spawnPos;
        Check("camera_behind_player", toCam.magnitude > 2.0f && toCam.magnitude < 7.5f && toCam.z > 1.0f,
            "camPos=" + V(mainCam.transform.position) + " delta=" + V(toCam));
        Check("animator_start_idle", pc.animator != null && pc.animator.runtimeAnimatorController != null &&
            pc.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle"),
            "ctrl=" + (pc.animator != null && pc.animator.runtimeAnimatorController != null ? pc.animator.runtimeAnimatorController.name : "<none>") +
            " state=" + (pc.animator != null ? pc.animator.GetCurrentAnimatorStateInfo(0).shortNameHash.ToString() : "n/a"));

        yield return TakeShot("p2_01_spawn_street.png");

        // ---------------- solid wall collision: walk into shop window off the doorway axis
        pc.Teleport(new Vector3(-46f, 0.3f, -9.3f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.5f);
        Vector3 wallStart = pc.Position;
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitSeconds(1.9f);
        pc.ClearSimulatedInput();
        yield return WaitSeconds(0.25f);
        Vector3 wallEnd = pc.Position;
        float wallMoved = wallStart.z - wallEnd.z;
        Check("wall_blocks_player", wallMoved > 0.35f && wallEnd.z > -10.95f,
            "start=" + V(wallStart) + " end=" + V(wallEnd) + " movedTowardShop=" + wallMoved.ToString("F2") + " (front wall Unity z=-11.00)");

        // ---------------- shop: approach prompt (desktop HUD), then mobile touch layout preview
        pc.Teleport(new Vector3(-41f, 0.28f, -8.0f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.7f);
        Check("shop_enter_prompt", am.HasPrompt && am.PromptText == "Enter Phone Shop" && am.ButtonText == "ENTER",
            "has=" + am.HasPrompt + " prompt=" + am.PromptText + " button=" + am.ButtonText + " title=" + am.CurrentAreaTitle);
        Check("desktop_hint_shows_prompt", !hud.InteractUIActive && !hud.JoystickActive &&
            hud.hintText.text.Contains("E") && hud.hintText.text.Contains("Enter Phone Shop"),
            "hint=\"" + hud.hintText.text + "\" interactUIActive=" + hud.InteractUIActive + " joystickActive=" + hud.JoystickActive);
        yield return TakeShot("p2_02_shop_prompt.png");

        // mobile layout preview (what the Android APK shows): joystick + prompt pill + orange ENTER button
        hud.SetTouchLayout(true);
        // wait for the pill + orange button fade-in to finish (slow frames right after play-mode start can cap deltaTime)
        {
            float alphaWait = 0f;
            while ((hud.interactGroup == null || hud.interactGroup.alpha < 0.9f) && alphaWait < 3.0f) { alphaWait += Time.unscaledDeltaTime; yield return null; }
            yield return null;
        }
        Check("touch_layout_shows_controls", hud.TouchControlsActive && hud.JoystickActive && hud.InteractUIActive &&
            hud.interactGroup.alpha > 0.85f && hud.promptText.text == "Enter Phone Shop" && hud.buttonLabel.text == "ENTER" &&
            hud.interactGroup.blocksRaycasts && hud.hintText.text == GameHUD.HintTouch,
            "alpha=" + hud.interactGroup.alpha.ToString("F2") + " promptText=" + hud.promptText.text + " btn=" + hud.buttonLabel.text +
            " hint=\"" + hud.hintText.text + "\"");
        // every touch element must sit fully inside the canvas and must not overlap another control
        {
            Rect rtCanvas = ((RectTransform)canvas.transform).rect;
            Vector2 half = rtCanvas.size * 0.5f;
            Bounds bPill = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, hud.promptText.transform.parent);
            Bounds bBtn = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, hud.interactButton.transform);
            Bounds bJoy = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, hud.joystick.transform);
            Bounds bLoc = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, hud.locationText.transform.parent);
            Bounds bHint = RectTransformUtility.CalculateRelativeRectTransformBounds(canvas.transform, hud.hintText.transform);
            bool Inside(Bounds b) { return b.min.x >= -half.x + 0.5f && b.max.x <= half.x - 0.5f && b.min.y >= -half.y + 0.5f && b.max.y <= half.y - 0.5f; }
            bool Apart(Bounds a, Bounds b) { return a.max.x < b.min.x || b.max.x < a.min.x || a.max.y < b.min.y || b.max.y < a.min.y; }
            bool ok = Inside(bPill) && Inside(bBtn) && Inside(bJoy) && Inside(bLoc) && Inside(bHint) &&
                      Apart(bPill, bBtn) && Apart(bJoy, bBtn) && Apart(bLoc, bHint);
            string desc = "canvas=" + rtCanvas.width.ToString("F0") + "x" + rtCanvas.height.ToString("F0") +
                " pillX=" + bPill.min.x.ToString("F0") + ".." + bPill.max.x.ToString("F0") + " btnX=" + bBtn.min.x.ToString("F0") + ".." + bBtn.max.x.ToString("F0") +
                " half=" + half.x.ToString("F0") + "x" + half.y.ToString("F0");
            Check("touch_controls_fit_without_overlap", ok, desc);
        }
        yield return TakeShot("p2_03_shop_prompt_touch.png");

        // virtual joystick pointer math on the active touch layout (real OnPointerDown/Drag/Up path)
        yield return TestJoystick();

        int beforeTp = am.TeleportCount;
        hud.interactButton.onClick.Invoke();   // real uGUI button listener (mobile ENTER button)
        yield return null;
        yield return WaitNotTransitioning(4f);
        yield return WaitSeconds(0.35f);
        Vector3 inPos = pc.Position;
        Check("shop_enter_teleport", am.TeleportCount == beforeTp + 1 && am.LastTeleportZoneId == "shop_enter" &&
            Vector3.Distance(new Vector3(inPos.x, 0f, inPos.z), new Vector3(-41f, 0f, -12.45f)) < 0.7f && inPos.y > 0.0f && inPos.y < 0.45f,
            "tp=" + am.TeleportCount + " zone=" + am.LastTeleportZoneId + " pos=" + V(inPos) + " fade=" + am.FadeAlpha.ToString("F2"));
        Check("shop_inside_state", am.CurrentAreaTitle == "Phone Shop" && hud.locationText.text == "Phone Shop" &&
            am.HasPrompt && am.PromptText == "Exit Phone Shop" && am.ButtonText == "EXIT",
            "title=" + am.CurrentAreaTitle + " hudLoc=" + hud.locationText.text + " prompt=" + (am.HasPrompt ? am.PromptText : "<none>") + " button=" + am.ButtonText);
        Check("player_facing_into_shop", Mathf.Abs(Mathf.DeltaAngle(pc.transform.eulerAngles.y, 180f)) < 8f,
            "yaw=" + pc.transform.eulerAngles.y.ToString("F1"));
        Check("touch_layout_shows_exit", hud.InteractUIActive && hud.interactGroup.alpha > 0.85f &&
            hud.promptText.text == "Exit Phone Shop" && hud.buttonLabel.text == "EXIT",
            "alpha=" + hud.interactGroup.alpha.ToString("F2") + " prompt=" + hud.promptText.text + " btn=" + hud.buttonLabel.text);
        Check("single_camera_world_plus_ui", canvas.renderMode == RenderMode.ScreenSpaceCamera && canvas.worldCamera == mainCam &&
            (mainCam.cullingMask & (1 << 5)) != 0 && canvas.planeDistance < camRig.minCollisionDistance && canvas.planeDistance > mainCam.nearClipPlane,
            "canvasCam=" + (canvas.worldCamera != null ? canvas.worldCamera.name : "<null>") + " camMask=" + mainCam.cullingMask +
            " planeDistance=" + canvas.planeDistance.ToString("F2") + " near=" + mainCam.nearClipPlane.ToString("F2"));
        yield return TakeShot("p2_04_shop_inside_touch.png");

        // back to the desktop/editor HUD: touch overlay disappears, hint line carries the E prompt
        hud.SetTouchLayout(false);
        yield return WaitSeconds(0.35f);
        Check("desktop_hides_touch_controls", !hud.TouchControlsActive && !hud.JoystickActive && !hud.InteractUIActive &&
            hud.hintText.text.Contains("E") && hud.hintText.text.Contains("Exit Phone Shop"),
            "touchControls=" + hud.TouchControlsActive + " joystickActive=" + hud.JoystickActive + " interactUIActive=" + hud.InteractUIActive +
            " hint=\"" + hud.hintText.text + "\"");
        yield return TakeShot("p2_05_shop_inside_desktop.png");

        // ---------------- walk inside the shop with simulated joystick + animator states
        Vector3 walkStart = pc.Position;
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        // walk until the exit prompt clears (leaving the exit sphere), max 2.5s
        float walkUntilClear = 0f;
        while (am.HasPrompt && walkUntilClear < 2.5f) { walkUntilClear += Time.unscaledDeltaTime; yield return null; }
        yield return null;
        yield return WaitSeconds(0.3f);
        float speedMoving = pc.CurrentSpeed;
        float animSpeedParam = pc.animator.GetFloat("Speed");
        bool walkState = pc.animator.GetCurrentAnimatorStateInfo(0).IsName("Walk");
        bool promptCleared = !am.HasPrompt;
        bool hintReset = hud.hintText.text.Contains("WASD") && hud.hintText.text.Contains("E: door");
        string hintWhileCleared = hud.hintText.text;
        float posAtCheck = pc.Position.z;
        yield return TakeShot("p2_06_shop_walk.png");
        yield return WaitSeconds(0.5f);
        pc.ClearSimulatedInput();
        Vector3 walkEnd = pc.Position;
        float walkMoved = Vector2.Distance(new Vector2(walkStart.x, walkStart.z), new Vector2(walkEnd.x, walkEnd.z));
        Check("shop_walk_moves", walkMoved > 2.0f && walkEnd.z < walkStart.z - 2.0f,
            "start=" + V(walkStart) + " end=" + V(walkEnd) + " moved=" + walkMoved.ToString("F2"));
        Check("animator_walk_state", walkState && animSpeedParam > 0.15f && speedMoving > 0.8f,
            "stateWalk=" + walkState + " param=" + animSpeedParam.ToString("F2") + " currentSpeed=" + speedMoving.ToString("F2"));
        Check("shop_prompt_clears_when_deeper", promptCleared && hintReset,
            "promptClearedAtZ=" + posAtCheck.ToString("F2") + " wait=" + walkUntilClear.ToString("F2") + "s hint=\"" + hintWhileCleared + "\"");
        yield return WaitSeconds(0.9f);
        float idleParam = pc.animator.GetFloat("Speed");
        bool idleState = pc.animator.GetCurrentAnimatorStateInfo(0).IsName("Idle");
        Check("animator_returns_idle", idleState && idleParam < 0.05f,
            "stateIdle=" + idleState + " param=" + idleParam.ToString("F3"));
        Check("camera_inside_shop_range", camRig.Distance > 0.5f && camRig.Distance <= 4.15f && mainCam.transform.position.y > 0.4f,
            "camDist=" + camRig.Distance.ToString("F2") + " camPos=" + V(mainCam.transform.position) + " player=" + V(pc.Position));

        // ---------------- exit shop via AreaManager.Interact() (E key path)
        pc.Teleport(new Vector3(-41f, 0.28f, -12.5f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.5f);
        bool exitPromptOk = am.HasPrompt && am.PromptText == "Exit Phone Shop";
        beforeTp = am.TeleportCount;
        bool interacted = am.Interact();
        yield return null;
        yield return WaitNotTransitioning(4f);
        yield return WaitSeconds(0.35f);
        Vector3 outPos = pc.Position;
        Check("shop_exit_teleport", exitPromptOk && interacted && am.TeleportCount == beforeTp + 1 && am.LastTeleportZoneId == "shop_exit" &&
            Vector3.Distance(new Vector3(outPos.x, 0f, outPos.z), new Vector3(-41f, 0f, -8.4f)) < 0.6f,
            "promptOk=" + exitPromptOk + " interacted=" + interacted + " zone=" + am.LastTeleportZoneId + " pos=" + V(outPos));
        Check("shop_exit_back_to_bazaar", am.CurrentAreaTitle == "Bazaar" && hud.locationText.text == "Bazaar",
            "title=" + am.CurrentAreaTitle + " hudLoc=" + hud.locationText.text);

        // ---------------- physical doorway walk-through (no teleport): shop front doors are open
        pc.Teleport(new Vector3(-41f, 0.28f, -7.8f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.5f);
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitSeconds(2.6f);
        pc.ClearSimulatedInput();
        yield return WaitSeconds(0.3f);
        Vector3 doorPos = pc.Position;
        Check("shop_doorway_walkthrough", doorPos.z < -12.8f && am.CurrentAreaTitle == "Phone Shop",
            "pos=" + V(doorPos) + " title=" + am.CurrentAreaTitle + " (doorway Unity x -42.6..-39.4, z=-11.0)");

        // ---------------- home
        pc.Teleport(new Vector3(57.9f, 0.28f, -36.2f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.8f);
        Check("home_enter_prompt", am.HasPrompt && am.PromptText == "Enter Home" && am.CurrentAreaTitle == "Bazaar",
            "has=" + am.HasPrompt + " prompt=" + am.PromptText + " title=" + am.CurrentAreaTitle + " pos=" + V(pc.Position));
        Check("desktop_hint_home_prompt", !hud.InteractUIActive && hud.hintText.text.Contains("E") && hud.hintText.text.Contains("Enter Home"),
            "hint=\"" + hud.hintText.text + "\"");
        yield return TakeShot("p2_07_home_prompt.png");
        beforeTp = am.TeleportCount;
        yield return PressEKey();               // real keyboard E path through GameHUD.Update
        yield return WaitSeconds(0.05f);
        bool eKeyStarted = am.IsTransitioning || am.TeleportCount == beforeTp + 1;
        if (!eKeyStarted && am.HasPrompt && am.PromptText == "Enter Home") am.Interact();   // fallback so the rest still runs
        yield return null;
        yield return WaitNotTransitioning(4f);
        yield return WaitSeconds(0.35f);
        Vector3 homeIn = pc.Position;
        Check("home_enter_teleport", am.TeleportCount == beforeTp + 1 && am.LastTeleportZoneId == "home_enter" &&
            Vector3.Distance(new Vector3(homeIn.x, 0f, homeIn.z), new Vector3(58.2f, 0f, -41.45f)) < 0.7f && homeIn.y > 0.0f && homeIn.y < 0.45f,
            "zone=" + am.LastTeleportZoneId + " pos=" + V(homeIn));
        Check("pc_e_key_enters_home", eKeyStarted, "eKeyStarted=" + eKeyStarted + " zone=" + am.LastTeleportZoneId);
        Check("home_inside_state", am.CurrentAreaTitle == "My Home" && hud.locationText.text == "My Home" &&
            am.HasPrompt && am.PromptText == "Exit Home" && am.ButtonText == "EXIT" && !hud.InteractUIActive &&
            hud.hintText.text.Contains("Exit Home"),
            "title=" + am.CurrentAreaTitle + " hudLoc=" + hud.locationText.text + " prompt=" + (am.HasPrompt ? am.PromptText : "<none>") +
            " hint=\"" + hud.hintText.text + "\"");
        yield return TakeShot("p2_08_home_inside.png");
        beforeTp = am.TeleportCount;
        am.Interact();
        yield return null;
        yield return WaitNotTransitioning(4f);
        yield return WaitSeconds(0.35f);
        Vector3 homeOut = pc.Position;
        Check("home_exit_teleport", am.TeleportCount == beforeTp + 1 && am.LastTeleportZoneId == "home_exit" &&
            Vector3.Distance(new Vector3(homeOut.x, 0f, homeOut.z), new Vector3(57.9f, 0f, -36.0f)) < 0.6f && am.CurrentAreaTitle == "Bazaar",
            "zone=" + am.LastTeleportZoneId + " pos=" + V(homeOut) + " title=" + am.CurrentAreaTitle);

        // ---------------- warehouse (south side, Unity z +14..+42)
        pc.Teleport(new Vector3(115.5f, 0.30f, 11.6f), 0f);
        camRig.SnapToYaw(0f);
        yield return WaitSeconds(0.8f);
        Check("ware_enter_prompt", am.HasPrompt && am.PromptText == "Enter Warehouse" && am.CurrentAreaTitle == "Bazaar" &&
            hud.hintText.text.Contains("Enter Warehouse"),
            "has=" + am.HasPrompt + " prompt=" + am.PromptText + " title=" + am.CurrentAreaTitle + " pos=" + V(pc.Position) + " hint=\"" + hud.hintText.text + "\"");
        yield return TakeShot("p2_09_warehouse_prompt.png");
        beforeTp = am.TeleportCount;
        am.Interact();   // E-key path
        yield return null;
        yield return WaitNotTransitioning(4f);
        yield return WaitSeconds(0.35f);
        Vector3 wareIn = pc.Position;
        Check("ware_enter_teleport", am.TeleportCount == beforeTp + 1 && am.LastTeleportZoneId == "ware_enter" &&
            Vector3.Distance(new Vector3(wareIn.x, 0f, wareIn.z), new Vector3(115.5f, 0f, 16.6f)) < 0.7f && wareIn.y > 0.0f && wareIn.y < 0.45f,
            "zone=" + am.LastTeleportZoneId + " pos=" + V(wareIn));
        Check("ware_inside_state", am.CurrentAreaTitle == "Warehouse" && hud.locationText.text == "Warehouse" &&
            am.HasPrompt && am.PromptText == "Exit Warehouse" && am.ButtonText == "EXIT",
            "title=" + am.CurrentAreaTitle + " hudLoc=" + hud.locationText.text + " prompt=" + (am.HasPrompt ? am.PromptText : "<none>"));
        Check("ware_facing_into_building", Mathf.Abs(Mathf.DeltaAngle(pc.transform.eulerAngles.y, 0f)) < 8f,
            "yaw=" + pc.transform.eulerAngles.y.ToString("F1"));
        yield return TakeShot("p2_10_warehouse_inside.png");

        // walk deeper into the warehouse
        Vector3 wStart = pc.Position;
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitSeconds(1.2f);
        yield return TakeShot("p2_11_warehouse_walk.png");
        // keep walking until 2.5 m deeper (or a generous timeout) so slow startup frames can't cause a false fail
        float wWalkTimeout = 1.0f;
        while (Vector2.Distance(new Vector2(wStart.x, wStart.z), new Vector2(pc.Position.x, pc.Position.z)) < 2.5f && wWalkTimeout < 6.0f)
        {
            wWalkTimeout += Time.unscaledDeltaTime;
            yield return null;
        }
        pc.ClearSimulatedInput();
        yield return null;
        Vector3 wEnd = pc.Position;
        float wMoved = Vector2.Distance(new Vector2(wStart.x, wStart.z), new Vector2(wEnd.x, wEnd.z));
        Check("warehouse_walk_moves", wMoved > 2.0f && wEnd.z > wStart.z + 2.0f,
            "start=" + V(wStart) + " end=" + V(wEnd) + " moved=" + wMoved.ToString("F2") + " camDist=" + camRig.Distance.ToString("F2"));

        // exit warehouse
        pc.Teleport(new Vector3(115.5f, 0.28f, 16.5f), 0f);
        camRig.SnapToYaw(0f);
        yield return WaitSeconds(0.5f);
        beforeTp = am.TeleportCount;
        am.Interact();
        yield return null;
        yield return WaitNotTransitioning(4f);
        yield return WaitSeconds(0.35f);
        Vector3 wareOut = pc.Position;
        Check("ware_exit_teleport", am.TeleportCount == beforeTp + 1 && am.LastTeleportZoneId == "ware_exit" &&
            Vector3.Distance(new Vector3(wareOut.x, 0f, wareOut.z), new Vector3(115.5f, 0f, 11.5f)) < 0.6f && am.CurrentAreaTitle == "Bazaar",
            "zone=" + am.LastTeleportZoneId + " pos=" + V(wareOut) + " title=" + am.CurrentAreaTitle);

        // ---------------- physical shutter walkthrough into the warehouse (no teleport)
        pc.Teleport(new Vector3(115.5f, 0.30f, 11.6f), 0f);
        camRig.SnapToYaw(0f);
        yield return WaitSeconds(0.5f);
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitSeconds(2.4f);
        pc.ClearSimulatedInput();
        yield return WaitSeconds(0.3f);
        Vector3 shutterPos = pc.Position;
        Check("warehouse_shutter_walkthrough", shutterPos.z > 15.2f && am.CurrentAreaTitle == "Warehouse",
            "pos=" + V(shutterPos) + " title=" + am.CurrentAreaTitle + " (shutter Unity x 109.5..121.5, z=+14.0)");

        // ---------------- physical home gate/door walkthrough (from yard into house)
        pc.Teleport(new Vector3(58.2f, 0.28f, -38.3f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.5f);
        pc.SetSimulatedInput(new Vector2(0f, 1f));
        yield return WaitSeconds(1.8f);
        pc.ClearSimulatedInput();
        yield return WaitSeconds(0.3f);
        Vector3 houseDoorPos = pc.Position;
        Check("house_door_walkthrough", houseDoorPos.z < -39.9f && am.CurrentAreaTitle == "My Home",
            "pos=" + V(houseDoorPos) + " title=" + am.CurrentAreaTitle + " (house door Unity x 58.2, z=-39.6)");

        // ---------------- tree + car colliders block
        var treeCol = FindFirstObjectByType<CapsuleCollider>();
        if (treeCol != null)
        {
            Vector3 tp = treeCol.transform.position;
            Vector3 rp = tp + new Vector3(1.3f, 0.3f, 0f);
            pc.Teleport(rp, 270f);   // face -X toward the tree trunk
            camRig.SnapToYaw(270f);
            yield return WaitSeconds(0.4f);
            pc.SetSimulatedInput(new Vector2(0f, 1f));
            yield return WaitSeconds(1.2f);
            pc.ClearSimulatedInput();
            yield return WaitSeconds(0.2f);
            float dTree = Vector2.Distance(new Vector2(pc.Position.x, pc.Position.z), new Vector2(tp.x, tp.z));
            bool notPastTrunk = pc.Position.x > tp.x + 0.3f;
            Check("tree_blocks_player", dTree > 0.5f && notPastTrunk,
                "tree=" + treeCol.gameObject.name + " at=" + V(tp) + " playerEnd=" + V(pc.Position) + " dist=" + dTree.ToString("F2") +
                " notPastTrunk=" + notPastTrunk + " (capsule r=0.42 + player r=0.28)");
        }
        else Check("tree_blocks_player", false, "no capsule collider found");

        // ---------------- camera orbit via drag delta
        pc.Teleport(new Vector3(-41f, 0.28f, -6.5f), 180f);
        camRig.SnapToYaw(180f);
        yield return WaitSeconds(0.5f);
        float yawBefore = camRig.Yaw;
        camRig.AddOrbit(new Vector2(140f, 0f));
        yield return WaitSeconds(0.7f);
        float yawAfter = camRig.Yaw;
        Check("camera_orbit_drag", Mathf.Abs(Mathf.DeltaAngle(yawBefore, yawAfter)) > 5f,
            "yaw " + yawBefore.ToString("F1") + " -> " + yawAfter.ToString("F1"));

        // ---------------- player face: eyelash/hair materials must alpha-clip (no opaque black streak over eyes)
        {
            string Detail(Material m)
            {
                return m == null ? "<none>" : m.name + " alphaClip=" + m.GetFloat("_AlphaClip").ToString("F0") +
                    " alphatest=" + m.IsKeywordEnabled("_ALPHATEST_ON") + " baseMap=" + (m.GetTexture("_BaseMap") != null);
            }
            Material eyelashMat = null, scalpMat = null;
            foreach (var r in pc.GetComponentsInChildren<Renderer>(true))
            {
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    if (m.name.IndexOf("Eyelash", StringComparison.OrdinalIgnoreCase) >= 0) eyelashMat = m;
                    if (m.name.IndexOf("Scalp", StringComparison.OrdinalIgnoreCase) >= 0) scalpMat = m;
                }
            }
            bool ClipOk(Material m) { return m != null && m.GetFloat("_AlphaClip") > 0.5f && m.IsKeywordEnabled("_ALPHATEST_ON") && m.GetTexture("_BaseMap") != null; }
            Check("player_eyelash_alpha_clip", ClipOk(eyelashMat), Detail(eyelashMat));
            Check("player_scalp_alpha_clip", ClipOk(scalpMat), Detail(scalpMat));

            // front-facing close shot: player faces yaw 180 (-Z), camera yaw 0 sits in front and zooms in
            pc.Teleport(new Vector3(-41f, 0.28f, -3.6f), 180f);
            yield return WaitSeconds(0.5f);
            camRig.SnapToYaw(0f);
            camRig.ZoomBy(-3f);   // clamps to minDistance
            yield return WaitSeconds(0.9f);
            yield return TakeShot("p2_12_player_front.png");
        }

        // ---------------- chase camera: always behind the character, follows every turn, recenters after a look-drag
        {
            pc.Teleport(new Vector3(-41f, 0.28f, -2.0f), 180f);
            camRig.SnapToYaw(180f);
            camRig.ZoomBy(10f);   // restore normal zoom after the close-up front shot
            yield return WaitSeconds(0.6f);

            // 1) turning the character in place rotates the camera with it (camera ends up directly behind)
            float yawStart = pc.transform.eulerAngles.y;
            Vector3 turnPos0 = pc.Position;
            pc.SetSimulatedInput(new Vector2(1f, 0f));     // right turn in place
            yield return WaitSeconds(0.38f);
            pc.ClearSimulatedInput();
            yield return WaitSeconds(0.35f);
            float yawTurned = pc.transform.eulerAngles.y;
            float camYawAfterTurn = camRig.Yaw;
            float camPlayerDiffTurn = Mathf.Abs(Mathf.DeltaAngle(camYawAfterTurn, yawTurned));
            Vector3 facingTurn = new Vector3(pc.transform.forward.x, 0f, pc.transform.forward.z).normalized;
            Vector3 toCamTurn = mainCam.transform.position - pc.Position; toCamTurn.y = 0f;
            float behindDotTurn = Vector3.Dot(toCamTurn.normalized, -facingTurn);
            float planarTurnMoved = new Vector2(pc.Position.x - turnPos0.x, pc.Position.z - turnPos0.z).magnitude;
            Check("chase_cam_turns_with_player",
                Mathf.Abs(Mathf.DeltaAngle(yawStart, yawTurned)) > 25f && camPlayerDiffTurn < 6f && behindDotTurn > 0.985f && planarTurnMoved < 0.05f,
                "playerYaw " + yawStart.ToString("F1") + " -> " + yawTurned.ToString("F1") + " camYaw=" + camYawAfterTurn.ToString("F1") +
                " diff=" + camPlayerDiffTurn.ToString("F2") + " behindDot=" + behindDotTurn.ToString("F3") + " movedXZ=" + planarTurnMoved.ToString("F3"));

            // 2) walking forward goes along the character's facing, camera follows behind
            Vector3 chaseP0 = pc.Position;
            pc.SetSimulatedInput(new Vector2(0f, 1f));
            yield return WaitSeconds(0.55f);
            pc.ClearSimulatedInput();
            yield return WaitSeconds(0.35f);
            Vector3 chaseP1 = pc.Position;
            Vector3 chaseDelta = new Vector3(chaseP1.x - chaseP0.x, 0f, chaseP1.z - chaseP0.z);
            float chaseWalkMoved = chaseDelta.magnitude;
            Vector3 facingNow = new Vector3(pc.transform.forward.x, 0f, pc.transform.forward.z).normalized;
            float alongFacingDot = chaseWalkMoved > 0.01f ? Vector3.Dot(chaseDelta / chaseWalkMoved, facingNow) : 0f;
            float camPlayerDiffWalk = Mathf.Abs(Mathf.DeltaAngle(camRig.Yaw, pc.transform.eulerAngles.y));
            Vector3 toCamWalk = mainCam.transform.position - pc.Position; toCamWalk.y = 0f;
            float behindDotWalk = Vector3.Dot(toCamWalk.normalized, -facingNow);
            Check("chase_cam_follows_walk_forward",
                chaseWalkMoved > 0.9f && alongFacingDot > 0.97f && camPlayerDiffWalk < 6f && behindDotWalk > 0.985f,
                "moved=" + chaseWalkMoved.ToString("F2") + "m alongFacing=" + alongFacingDot.ToString("F3") + " facingYaw=" + pc.transform.eulerAngles.y.ToString("F1") +
                " camYaw=" + camRig.Yaw.ToString("F1") + " diff=" + camPlayerDiffWalk.ToString("F2") + " behindDot=" + behindDotWalk.ToString("F3") + " pos=" + V(pc.Position));

            // 3) steering with a diagonal stick input curves the character and the camera keeps following behind
            float steerYaw0 = pc.transform.eulerAngles.y;
            Vector3 steerP0 = pc.Position;
            pc.SetSimulatedInput(new Vector2(0.5f, 1f));
            yield return WaitSeconds(0.45f);
            pc.ClearSimulatedInput();
            yield return WaitSeconds(0.35f);
            float steerYawDelta = Mathf.Abs(Mathf.DeltaAngle(steerYaw0, pc.transform.eulerAngles.y));
            float steerMoved = new Vector2(pc.Position.x - steerP0.x, pc.Position.z - steerP0.z).magnitude;
            float camPlayerDiffSteer = Mathf.Abs(Mathf.DeltaAngle(camRig.Yaw, pc.transform.eulerAngles.y));
            Vector3 facingSteer = new Vector3(pc.transform.forward.x, 0f, pc.transform.forward.z).normalized;
            Vector3 toCamSteer = mainCam.transform.position - pc.Position; toCamSteer.y = 0f;
            float behindDotSteer = Vector3.Dot(toCamSteer.normalized, -facingSteer);
            Check("chase_cam_steers_with_curve",
                steerYawDelta > 12f && steerMoved > 0.5f && camPlayerDiffSteer < 6f && behindDotSteer > 0.985f,
                "yawTurned=" + steerYawDelta.ToString("F1") + " moved=" + steerMoved.ToString("F2") + "m camYaw=" + camRig.Yaw.ToString("F1") +
                " playerYaw=" + pc.transform.eulerAngles.y.ToString("F1") + " diff=" + camPlayerDiffSteer.ToString("F2") + " behindDot=" + behindDotSteer.ToString("F3"));

            // 4) manual look-drag still orbits, then the camera eases back behind the character after the drag
            camRig.SnapToYaw(pc.transform.eulerAngles.y);
            yield return WaitSeconds(0.25f);
            float yawBase = pc.transform.eulerAngles.y;
            camRig.AddOrbit(new Vector2(170f, 0f));
            yield return WaitSeconds(0.45f);
            float lookOffset = Mathf.Abs(Mathf.DeltaAngle(camRig.Yaw, yawBase));
            yield return WaitSeconds(1.9f);
            float recentered = Mathf.Abs(Mathf.DeltaAngle(camRig.Yaw, yawBase));
            Vector3 facingLook = new Vector3(pc.transform.forward.x, 0f, pc.transform.forward.z).normalized;
            Vector3 toCamLook = mainCam.transform.position - pc.Position; toCamLook.y = 0f;
            float behindDotLook = Vector3.Dot(toCamLook.normalized, -facingLook);
            Check("chase_cam_free_look_then_recenters",
                lookOffset > 6f && recentered < 3f && behindDotLook > 0.99f,
                "lookOffset=" + lookOffset.ToString("F1") + "deg afterDrag, recentered=" + recentered.ToString("F2") + "deg after 2.35s behindDot=" + behindDotLook.ToString("F3"));

            // 5) turn the character right after looking away: the camera follows the turn and ends up behind again
            camRig.AddOrbit(new Vector2(160f, 0f));
            yield return WaitSeconds(0.3f);
            float lookOff2 = Mathf.Abs(Mathf.DeltaAngle(camRig.Yaw, pc.transform.eulerAngles.y));
            float turnYaw0 = pc.transform.eulerAngles.y;
            pc.SetSimulatedInput(new Vector2(-0.7f, 0f));   // left turn right after looking away
            yield return WaitSeconds(0.4f);
            pc.ClearSimulatedInput();
            yield return WaitSeconds(0.35f);
            float turnYawDelta2 = Mathf.Abs(Mathf.DeltaAngle(turnYaw0, pc.transform.eulerAngles.y));
            float camPlayerDiff2 = Mathf.Abs(Mathf.DeltaAngle(camRig.Yaw, pc.transform.eulerAngles.y));
            Vector3 facing2 = new Vector3(pc.transform.forward.x, 0f, pc.transform.forward.z).normalized;
            Vector3 toCam2 = mainCam.transform.position - pc.Position; toCam2.y = 0f;
            float behindDot2 = Vector3.Dot(toCam2.normalized, -facing2);
            Check("chase_cam_turn_beats_look_offset",
                lookOff2 > 5f && turnYawDelta2 > 20f && camPlayerDiff2 < 6f && behindDot2 > 0.985f,
                "lookOffset=" + lookOff2.ToString("F1") + "deg turnYaw=" + turnYawDelta2.ToString("F1") + "deg camDiff=" + camPlayerDiff2.ToString("F2") + " behindDot=" + behindDot2.ToString("F3"));

            // 6) stepping back keeps the character facing forward, camera stays behind
            pc.Teleport(new Vector3(-45f, 0.28f, -2.0f), 180f);
            camRig.SnapToYaw(180f);
            yield return WaitSeconds(0.45f);
            Vector3 backP0 = pc.Position;
            float backYaw0 = pc.transform.eulerAngles.y;
            pc.SetSimulatedInput(new Vector2(0f, -1f));
            yield return WaitSeconds(0.5f);
            pc.ClearSimulatedInput();
            yield return WaitSeconds(0.35f);
            Vector3 backDelta = new Vector3(pc.Position.x - backP0.x, 0f, pc.Position.z - backP0.z);
            float backMoved = backDelta.magnitude;
            Vector3 facingBack = new Vector3(pc.transform.forward.x, 0f, pc.transform.forward.z).normalized;
            float facingBackDot = backMoved > 0.01f ? Vector3.Dot(backDelta / backMoved, facingBack) : 0f;
            float backYawDrift = Mathf.Abs(Mathf.DeltaAngle(backYaw0, pc.transform.eulerAngles.y));
            float camPlayerDiffBack = Mathf.Abs(Mathf.DeltaAngle(camRig.Yaw, pc.transform.eulerAngles.y));
            Vector3 toCamBack = mainCam.transform.position - pc.Position; toCamBack.y = 0f;
            float behindDotBack = Vector3.Dot(toCamBack.normalized, -facingBack);
            Check("chase_cam_backpedal_stays_behind",
                backMoved > 0.5f && facingBackDot < -0.9f && backYawDrift < 4f && camPlayerDiffBack < 6f && behindDotBack > 0.985f,
                "backMoved=" + backMoved.ToString("F2") + "m alongFacing=" + facingBackDot.ToString("F2") + " yawDrift=" + backYawDrift.ToString("F2") +
                " camDiff=" + camPlayerDiffBack.ToString("F2") + " behindDot=" + behindDotBack.ToString("F3") + " pos=" + V(pc.Position));
        }

        // ---------------- final summary
        float minWorld = 1f; int minColors = int.MaxValue;
        for (int i = 0; i < shotNonBg.Count; i++) { if (shotNonBg[i] < minWorld) minWorld = shotNonBg[i]; if (shotColors[i] < minColors) minColors = shotColors[i]; }
        Check("screenshots_render_world_and_ui", shotLog.Count >= 8 && minWorld >= 0.20f && minColors >= 24,
            "shots=" + shotLog.Count + " minWorldPx=" + minWorld.ToString("P0") + " minColors=" + minColors + " (fails if world missing / blank background)");

        yield return Finish(null);
    }

    IEnumerator TestJoystick()
    {
        var joy = TouchJoystick.Instance;
        Check("joystick_exists", joy != null && joy.baseRect != null && joy.knob != null,
            "instance=" + (joy != null));
        if (joy == null || joy.baseRect == null) yield break;

        Vector2 baseCenterLocal = joy.baseRect.rect.center;
        Vector2 half = joy.baseRect.rect.size * 0.5f;
        Vector3 cWorld = joy.baseRect.TransformPoint(baseCenterLocal);
        Vector3 rWorld = joy.baseRect.TransformPoint(baseCenterLocal + new Vector2(half.x * 0.8f, 0f));
        Vector3 uWorld = joy.baseRect.TransformPoint(baseCenterLocal + new Vector2(0f, half.y * 0.8f));
        Vector2 cScreen = RectTransformUtility.WorldToScreenPoint(uiCam, cWorld);
        Vector2 rScreen = RectTransformUtility.WorldToScreenPoint(uiCam, rWorld);
        Vector2 uScreen = RectTransformUtility.WorldToScreenPoint(uiCam, uWorld);

        var es = EventSystem.current;
        var ped = new PointerEventData(es);
        ped.pointerId = 77;
        ped.position = rScreen;
        joy.OnPointerDown(ped);
        yield return null;
        Vector2 vRight = joy.Value;
        Vector2 knobRight = joy.knob.anchoredPosition;
        joy.OnDrag(ped);
        yield return null;
        joy.OnPointerUp(ped);
        yield return null;
        Vector2 vReleased = joy.Value;
        Vector2 knobAfter = joy.knob.anchoredPosition;

        ped.pointerId = 78;
        ped.position = uScreen;
        joy.OnPointerDown(ped);
        yield return null;
        Vector2 vUp = joy.Value;
        joy.OnPointerUp(ped);
        yield return null;

        Check("joystick_pointer_right", vRight.x > 0.6f && Mathf.Abs(vRight.y) < 0.35f && knobRight.x > 20f,
            "screen=" + Screen.width + "x" + Screen.height + " c=" + cScreen.ToString("F0") + " r=" + rScreen.ToString("F0") +
            " value=" + vRight.ToString("F2") + " knob=" + knobRight.ToString("F1"));
        Check("joystick_pointer_up", vUp.y > 0.6f && Mathf.Abs(vUp.x) < 0.35f,
            "u=" + uScreen.ToString("F0") + " value=" + vUp.ToString("F2"));
        Check("joystick_release_resets", vReleased.sqrMagnitude < 0.001f && knobAfter.sqrMagnitude < 0.5f && !joy.IsHeld,
            "value=" + vReleased.ToString("F2") + " knob=" + knobAfter.ToString("F1"));
    }

    IEnumerator Finish(string fatal)
    {
        if (fatal != null) Check("fatal", false, fatal);
        string summary = "PHASE2_TEST_SUMMARY pass=" + passCount + " fail=" + FailCount + " shots=" + shotLog.Count;
        Debug.Log(summary);
        sb.AppendLine(summary);
        sb.AppendLine("DONE");
        try
        {
            if (!string.IsNullOrEmpty(outDir))
                File.WriteAllText(Path.Combine(outDir, "phase2_playtest_results.txt"), sb.ToString());
        }
        catch (System.Exception e) { Debug.LogWarning("PHASE2_TEST write results failed: " + e.Message); }
        yield return null;
        IsFinished = true;
    }
}
