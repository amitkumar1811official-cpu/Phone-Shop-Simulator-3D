# Phase 2 — Playable Player, Third-Person Camera, Enterable Buildings & Adaptive HUD

**Status: COMPLETE ✅** (23 December 2026)
**Scope:** Turn the Phase 1 town into a playable third-person game in `Assets/Scenes/Game.unity`: rigged player from `Jake.fbx`, walk/idle animation, touch joystick + camera, keyboard/mouse controls in the Unity Editor, colliders for the whole town, enter/exit for Phone Shop, Home and Warehouse, a platform-adaptive HUD and a 16:9 landscape game view.

---

## 1. Game view / orientation (16:9 landscape)

- Android orientation is **landscape only**: `PlayerSettings.defaultInterfaceOrientation = AutoRotation` with auto-rotate allowed only for **LandscapeLeft / LandscapeRight** (portrait + portrait-upside-down disabled). Setup log:
  `PHASE2_ORIENTATION default=AutoRotation portrait=False portraitUD=False landscapeLeft=True landscapeRight=True osAutorotate=True`
- HUD canvas reference resolution is **1920×1080 (16:9)**; captures are rendered at **1280×720 (16:9)** — same ratio as the game on a 16:9 phone.
- `Assets/Editor/EditorStartupGameScene.cs`: when the project is opened in the Unity Editor, it automatically loads `Assets/Scenes/Game.unity` (instead of the empty *Untitled* / *SampleScene*) and tries to preselect the 16:9 Game view size. If the Game view still says `Free Aspect`, pick **16:9** once from the dropdown.
- `Unity/Open_Editor.bat` opens the project directly in Unity **6000.7.0f1** (bypasses Unity Hub version/lock issues).

## 2. Player, camera & controls

| | Android APK (touch build) | Unity Editor / PC |
|---|---|---|
| Walk | Virtual joystick (bottom-left) | `W A S D` / Arrow keys |
| Camera | Drag anywhere on screen | Drag mouse (invisible full-screen LookArea) |
| Zoom | Two-finger pinch | Mouse wheel |
| Enter / Exit | Prompt pill + orange **ENTER / EXIT** button (bottom-right) | `E` key — hint line turns amber: `E — Enter Phone Shop` |
| HUD hint | `Left stick: walk • Drag screen: look • ENTER / EXIT: door` | `WASD / Arrows: walk • Drag mouse: look • E: door` |

- **The touch overlay (joystick + prompt pill + orange button) only exists in the mobile/Android build.** `GameHUD` decides at runtime with `Application.isMobilePlatform` (true on Android, false in the Editor / Windows) and also exposes `SetTouchLayout(bool)` for tests. In the Editor/PC the joystick object and the interact button group are deactivated and the hint line carries the prompt instead.
- Player: `Jake.fbx` rig re-exported from Blender as `Models/player-jake/build/JakePlayer.fbx` with two baked animation takes: `Idle` (2.00 s) and `Walk` (1.00 s, 24 fps). Materials remapped to URP/Lit with the supplied 39 textures (max 1024 px, mipmaps, clamp). `PlayerAnimator.controller` switches Idle ↔ Walk from `PlayerController.CurrentSpeed`.
- `PlayerController.cs`: `CharacterController` (r 0.28, h 1.72, step 0.32), walk 3.4 m/s, gravity −22, camera-relative movement, yaw follows move direction, test hooks `SetSimulatedInput/ClearSimulatedInput/Teleport`.
- `ThirdPersonCamera.cs`: pivot height 1.42, distance 4.1, pitch 14°, SphereCast collision against the `World` layer (min distance 0.55), orbit clamp, zoom, `SnapToYaw`.
- `TouchJoystick.cs` (pointer-driven on the joystick rect, returns −1..1 `Value`), `TouchLookArea.cs` (drag → `ThirdPersonCamera.AddOrbit`).

## 3. Colliders (whole town)

- **Real MeshColliders (372 parts)** for the enterable buildings: `SHOP_*`, `HOUSE_*`, `WARE_*` structural parts plus all `*_Slab__*` pavement/road slabs and walkway meshes. Decorative bands across doorways (`HOUSE_Exterior`, `WARE_Exterior`) are excluded from MeshColliders so the door and shutter openings are physically walkable.
- **Proxy colliders**: 147 box colliders for non-enterable buildings/props, 40 box colliders for parked cars, 100 capsule colliders for trees (r 0.42, h 3.6), one ground BoxCollider, 4 world-boundary walls.
- Layers: `World = 6`, `Player = 7` (player root layer 7, camera mask = World only).
- Geometry data: `Blender/exports/TownCollision.json` from `Blender/scripts/build_collision.py`.

## 4. Enter / exit zones & buildings

`AreaZone` (sphere or box trigger) + `AreaManager` (evaluates zones every frame, tracks area title, exposes prompt/button text, performs fade-out → teleport → fade-in, freezes prompts during the fade). `GameHUD` listens to `AreaTitleChanged` / `PromptChanged` and drives the location pill, prompt pill, button label, hint and fade overlay.

| Place | Title | Enter zone → teleport | Exit zone → teleport |
|---|---|---|---|
| Phone Shop (x −41, z −11 front) | `Phone Shop` | sphere (−41, 1, −8.6) r 2.1 → (−41, 0.28, −12.45) yaw 180 | sphere (−41, 1, −12.5) r 1.45 → (−41, 0.32, −8.4) yaw 0 |
| My Home (x 58, z −39.6 door) | `My Home` | sphere (57.9, 1, −36.0) r 2.25 → (58.2, 0.28, −41.45) yaw 180 | sphere (58.2, 1, −41.3) r 1.35 → (57.9, 0.32, −36.0) yaw 0 |
| Warehouse (x 115.5, z +14 shutter) | `Warehouse` | sphere (115.5, 1, 11.7) r 2.4 → (115.5, 0.28, 16.6) yaw 0 | sphere (115.5, 1, 16.4) r 2.2 → (115.5, 0.36, 11.5) yaw 180 |

Outside all title zones the location pill shows `Bazaar`. All three interiors can also be entered/exited physically through their real doorways (open shop front, open house door, open warehouse shutter) — verified by walk-through tests.

## 5. Rendering setup

- One camera only: **Main Camera** (URP Base, culling mask `~0`, FOV 52, near 0.15, far 700, HDR off, URP post-processing off, shadows on) renders both the 3D world and the Screen Space – Camera canvas (`GameUI`, layer 5, `planeDistance = 0.3`).
- A second UI camera was removed: in URP a second Base camera cleared the world, and an Overlay camera in a stack did not contribute the UI when rendering to a RenderTexture.
- `EventSystem` uses `InputSystemUIInputModule` with `DefaultInputActions` (project uses the new Input System only).

## 6. Files

**Runtime scripts** (`Unity/PhoneShopSimulator/Assets/Scripts/`)
- `Player/PlayerController.cs`, `Camera/ThirdPersonCamera.cs`
- `Zones/AreaZone.cs`, `Zones/AreaManager.cs`
- `UI/TouchJoystick.cs`, `UI/TouchLookArea.cs`, `UI/GameHUD.cs`
- `Dev/Phase2TestDriver.cs` (automated play-mode test driver, only added at runtime by the test)

**Editor scripts** (`Unity/PhoneShopSimulator/Assets/Editor/`)
- `Phase2Setup.cs` — copies/imports player + collisions, builds `Game.unity` (idempotent, `-Step setup`)
- `Phase2PlayTest.cs` — batchmode play-mode launcher/poller (`-Step test`)
- `EditorStartupGameScene.cs` — opens `Game.unity` + tries 16:9 Game view when the Editor starts

**Runners / tools**
- `Unity/run_phase2.ps1 -Step setup | test`
- `Unity/Open_Editor.bat`
- `Blender/scripts/jake_anim_build.py`, `Blender/scripts/build_collision.py`

**Scene:** `Assets/Scenes/Game.unity` (the playable scene; `TownPreview.unity` stays as the Phase 1 import preview).

## 7. Automated play-mode test

`powershell -ExecutionPolicy Bypass -File Unity\run_phase2.ps1 -Step test` → **`PHASE2_TEST_SUMMARY pass=49 fail=0 shots=11`**, exit code 0.
Full log: `Docs/Phase2/phase2_playtest_results.txt` (raw Unity log: `Blender/exports/unity_phase2_test.log`).

What was verified in the running game (Play mode in the real `Game.unity` scene):
- Scene refs, collider counts (`mesh=372 box=195 capsule=100`), layers, `World=6 Player=7`.
- 16:9 landscape project orientation + 1280×720 captures.
- Editor HUD hides the touch controls; hint shows `WASD … E: door`.
- Spawn position/grounding, title `Bazaar`, camera behind player, Idle animator state.
- Solid wall blocks the player (shop front wall, z = −11).
- Shop prompt `Enter Phone Shop / ENTER`; desktop hint `E — Enter Phone Shop`; touch layout (`SetTouchLayout(true)`) shows joystick + prompt pill + orange button, alpha 1.0, raycasts active; all touch controls inside the screen and not overlapping.
- Joystick pointer math through real `OnPointerDown/OnDrag/OnPointerUp`: right → (1, 0), up → (0, 1), release resets.
- Mobile ENTER button click → fade/teleport into the shop; title `Phone Shop`, prompt `Exit Phone Shop / EXIT`, player facing into the shop.
- Desktop layout again → touch controls hidden, hint `E — Exit Phone Shop`.
- Walk with simulated joystick: moves 4.4 m, animator in `Walk` (Speed 3.4), prompt clears after leaving the exit sphere and hint returns to `WASD …`, animator back to `Idle`.
- Camera collision distance inside the shop, orbit drag changes yaw.
- Exit shop, physical doorway walk-through into the shop without teleport.
- Home: prompt `Enter Home`, desktop hint, **real `E` key event via Input System** enters the home (`pc_e_key_enters_home`), inside state `My Home` / `Exit Home`, exit teleport back to Bazaar.
- Warehouse: prompt, entry, inside state `Warehouse` / `Exit Warehouse`, walk 5.1 m inside, exit teleport, physical shutter walk-through into the warehouse.
- Physical walk-through through the house door.
- Tree capsule collider blocks the player.
- All 11 screenshots contain rendered 3D world + HUD (world pixels ≥ 67 %, ≥ 140 distinct colours).

## 8. Screenshots (1280×720, 16:9)

| File | Shows |
|---|---|
| `p2_01_spawn_street.png` | Spawn on the street facing the shop — **Editor/PC HUD** (no joystick/button, `WASD…` hint) |
| `p2_02_shop_prompt.png` | PC HUD prompt: `E — Enter Phone Shop` |
| `p2_03_shop_prompt_touch.png` | **Android layout preview**: joystick + `Enter Phone Shop` pill + orange ENTER button |
| `p2_04_shop_inside_touch.png` | Inside the shop, touch layout: `Exit Phone Shop` / EXIT |
| `p2_05_shop_inside_desktop.png` | Inside the shop, PC layout |
| `p2_06_shop_walk.png` | Walking deeper into the shop (Walk animation), hint back to `WASD…` |
| `p2_07_home_prompt.png` | Home entrance, PC hint `E — Enter Home` |
| `p2_08_home_inside.png` | Inside My Home |
| `p2_09_warehouse_prompt.png` | Warehouse entrance, PC hint `E — Enter Warehouse` |
| `p2_10_warehouse_inside.png` | Inside the Warehouse |
| `p2_11_warehouse_walk.png` | Walking deeper into the Warehouse |

## 9. Problems found during the phase and how they were fixed

| Problem | Fix |
|---|---|
| Screenshots in batchmode showed only blue background + UI | Batchmode has no end-of-frame render; the test now renders through `RenderPipeline.SubmitRenderRequest` (fallback `Camera.Render()`), and a single Main Camera renders world + canvas |
| Second UI camera (Base or Overlay stack) cleared / lost the world or UI in RenderTexture | Removed the UI camera; canvas uses `Screen Space - Camera` with Main Camera and `planeDistance 0.3` |
| Player could not walk through the house door / warehouse shutter | Decorative exterior bands (`HOUSE_Exterior`, `WARE_Exterior`) had MeshColliders spanning the openings; excluded them (real envelope `HOUSE_Shell` / `WARE_Shell` remains) |
| Prompt pill and orange button clipped at the right edge (portrait) | HUD relaid out for the 16:9 landscape canvas (1920×1080 reference); verified by `touch_controls_fit_without_overlap` |
| Test reported the hint as "stale" while walking in the shop | Test read the hint ~0.2 s before the player actually left the exit sphere; the test now waits until the prompt clears (game logic was correct) |
| Opening the project showed an empty "Untitled" scene | `EditorStartupGameScene.cs` auto-opens `Game.unity` on Editor load; `Unity/Open_Editor.bat` opens the right editor version |
| Prompt showed `ENTER / E: door` on mobile hint | Touch hint now reads `ENTER / EXIT: door`; E-key shortcut only runs in desktop layout |

## 10. Known notes / not verified yet

- Touch controls were verified in the Editor through the runtime touch layout (`SetTouchLayout(true)`, real joystick pointer events, real button `onClick`) — **not yet on a real Android device/APK** (APK build comes in the final phase).
- Automatic selection of the 16:9 Game view size is best-effort (Unity internal API); if the Game view shows `Free Aspect`, choose `16:9` from the dropdown.
- Android SDK is present (`C:\Users\satya\AppData\Local\Android\Sdk`, platforms 35/36, build-tools 35/36); **NDK and OpenJDK 17 are not located yet** — to be resolved before the APK build.
- Phase 3 (shop core loop: inventory, pricing, billing, customers, save/load) is next.
