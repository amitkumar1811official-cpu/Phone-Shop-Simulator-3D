# Phase 7 — In-Game Town Map + Chase Camera Fix

**Status: COMPLETE ✅** (26 December 2026)
**Automated play-mode test:** **40 / 40 PASS**, 0 failed (`Docs/Phase7/phase7_playtest_results.txt`, log `Blender/exports/unity_phase7_test.log`).
**Phase 2 play-mode test (with 6 new chase-camera checks):** **57 / 57 PASS** (`Docs/Phase2/phase2_playtest_results.txt`, log `Blender/exports/unity_phase2_test.log`).

---

## 1. What Phase 7 adds — TOWN MAP VIEW

Request: *"game ma game ka map add karo … map location sara gaha ka gaha hai ham dakh sakta"*.

| Feature | Detail |
|---|---|
| Map view | Press **M** (desktop) or tap the **MAP** button (top-left HUD pill, desktop + touch) → full-town map overlay opens. `ESC`, the red **X** or the MAP button again closes it. |
| Map image | `Assets/Resources/Map/town_map.png` — 1214×764 north-up orthographic render of the real town (Blender `render_town_map.py`), covering Blender X ±161.87 m, Y ±101.87 m. Imported as Default / sRGB / no mips / Clamp / Bilinear / Compressed. |
| 20 landmark chips | Colour-coded chips: **PHONE SHOP**, MY HOME, WAREHOUSE, BAZAAR / MARKET ROW, SOUTH ROW SHOPS, MALL, PARKING, PARK, AUTO STAND, BUS STAND, MANDI, HOSPITAL, SCHOOL, GOKUL HEIGHTS, SHANTI RESIDENCY, GANPATI RESIDENCY, SAI RESIDENCY, BALAJI HOMES, KRISHNA APTS, ROW HOUSES. Every chip is inside the map and no chip/road label overlaps another. |
| 14 road labels | MAIN BAZAAR ROAD (×2), MARKET ROAD, STATION ROAD, EAST ROAD, NORTH RING ROAD, GALI No. 1–4, etc. — printed over the roads (vertical ones rotated 90°). |
| Live "YOU ARE HERE" marker | White disc + orange arrow that follows the player's real position every frame. Arrow rotation `z = 180 − playerYaw` (0° = facing north/up on the map). The sidebar shows the nearest landmark name, its tagline, and the current zone (e.g. `ZONE • Bazaar`). |
| Compass, legend, tips | North compass, 5-category legend (+ you marker row = 6 rows), footer `M — open / close map • ESC — close • White disc + orange arrow = you (live)`. |
| Category legend | Shops & Market (orange), Homes & Apartments (green), Supply & Work (sky blue), Public & Transport (gold), Fun & Parks (violet). |
| Modal behaviour | While the map is open `MapUI.ModalOpen == true`: the player cannot walk/turn, `E` / touch interact is blocked, the door/computer interactions are blocked, and the Shop Computer cannot open. The map cannot be opened while the Shop Computer is open. |

### Coordinate mapping
- Blender town coords (X east, Y north) → Unity: `unity.x = -blenderX`, `unity.z = -blenderY` (so Unity +x points west, Unity −z points north).
- `TownMapData.UnityToNorm(worldPos)` maps a Unity XZ position to normalized map coordinates (0..1, bottom-left origin) inside the 1194.9×752.0 reference map area.
- Verified at 6 live locations (spawn / Home / Warehouse / Bus Stand / Park / Hospital): marker pixel error ≤ 0.01 px, nearest landmark 6/6 correct, arrow rotation error 0.00°.

## 2. Test results (40/40 PASS) — `Docs/Phase7/phase7_playtest_results.txt`

| Group | Checks | Result |
|---|---|---|
| Scene wiring | `p7_scene_refs` | PASS — MapUI, HUD button, texture, AreaManager, player, camera all wired in `Game.unity` |
| Town data | `p7_town_data`, `p7_nearest_landmark_mapping`, `p7_coordinate_mapping` | PASS — 20 places, 14 roads, unique ids, 5 categories, 20/20 nearest mapping, corner/spawn mapping exact |
| Map texture/area | `p7_map_texture_and_area` | PASS — 1214×764, Clamp/Bilinear, map area 1194.9×752.0, mask present |
| HUD MAP button | `p7_hud_map_button`, `p7_hud_button_no_overlap` | PASS — anchor top-left, pos (20, −22), size 172×62, sibling 7 (below Fade), no overlap in desktop or touch layout |
| Open/close | `p7_initially_closed`, `p7_m_key_opens_map`, `p7_esc_closes_map`, `p7_hud_button_opens_map`, `p7_x_button_closes_map`, `p7_m_key_toggles_map`, `p7_map_panel_sibling_below_fade` | PASS — M opens, ESC closes, X closes, button opens (double-click guarded), M toggles |
| Layout | `p7_window_fits_canvas`, `p7_place_chips`, `p7_road_labels`, `p7_labels_inside_map`, `p7_labels_no_overlap`, `p7_legend_compass_tips` | PASS — 20/20 chips, 14/14 road labels, 34/34 label boxes inside, 0 overlaps, 6 legend rows |
| Live marker | `p7_marker_at_spawn`, `p7_live_home`, `p7_live_warehouse`, `p7_live_bus_stand`, `p7_live_park`, `p7_live_hospital` | PASS — exact nearest landmark + arrow rotation at all 6 positions |
| Modal blocking | `p7_map_blocks_walking`, `p7_walking_resumes_when_closed`, `p7_map_blocks_e_interact`, `p7_map_blocks_touch_interact`, `p7_map_blocks_shop_computer`, `p7_shop_opens_after_map_closed`, `p7_map_blocked_while_shop_open`, `p7_modal_sibling_order` | PASS — walking XZ 0.000 m while map open (only ground snap y), resumes 1.88 m after ESC; E / touch / computer blocked while open; map blocked while Shop Computer open |
| Screenshots | `p7_screenshots_render_map_and_hud` | PASS — 5 shots, min world pixels 62 %, min colours 258 |

Run log summary: `PHASE7_TEST_SUMMARY pass=40 fail=0 shots=5`, `PHASE7_TEST_EXIT code=0 fails=0 elapsed=39s`.

### Screenshots (1280×720, 16:9)

| File | Shows |
|---|---|
| `Docs/Phase7/p7_01_map_spawn.png` | Map opened at spawn — Phone Shop chip highlighted, live marker at Phone Shop, sidebar `Phone Shop`, legend, compass |
| `Docs/Phase7/p7_02_map_home.png` | After teleport to Home — marker moved to MY HOME, sidebar `My Home`, zone pill updated |
| `Docs/Phase7/p7_03_map_warehouse.png` | After teleport to Warehouse — marker at WAREHOUSE, arrow pointing the right way |
| `Docs/Phase7/p7_04_hud_map_button.png` | Normal desktop gameplay view — top-left **MAP** button, updated hint `WASD / Arrows: walk / turn • Drag mouse: look • E: door`, character seen from behind (chase camera) |
| `Docs/Phase7/p7_05_touch_hud.png` | Touch layout — joystick, orange **ENTER** button, hint `Left stick: walk / turn • Drag screen: look • ENTER / EXIT: door`, MAP button |

---

## 3. Camera fix — chase camera always behind the character

Request: *"game ma chacter ka camera chacter ka picha hamesha hona chiya ush ka follow karna chiya aur jhar bhi chacter ghuma camera bhi ghumna chiya"*.

### Controls (tank / steer style)
| Input (PC / Editor) | Input (Android) | Action |
|---|---|---|
| `W` / `↑` | Joystick up | Walk forward along the character's facing |
| `S` / `↓` | Joystick down | Step back (0.62× speed) without turning around |
| `A` / `←` | Joystick left | Turn the character left (165°/s) |
| `D` / `→` | Joystick right | Turn the character right (165°/s) |
| Diagonal (`W`+`A`/`D`, stick diagonal) | diagonal stick | Walk forward while curving |
| Mouse drag / drag screen | drag screen | Peek/orbit around temporarily |
| Mouse wheel / pinch | pinch | Zoom |
| `M` or **MAP** button | **MAP** button | Open/close town map |

### Behaviour
- **Always behind:** `ThirdPersonCamera` (`autoBehind = true`) auto-aligns its yaw to the character's yaw every frame while there is control input (`behindSmooth = 18`), so turning the character swings the camera with it and the character is always viewed from behind.
- **Manual look peek:** dragging orbits the camera immediately (`lookDragHold = 0.12 s`); the camera stays where dragged while idle, then after `lookRecenterDelay = 1.1 s` eases back behind the character (`lookRecenterSmooth = 4`). Starting to walk/turn immediately overrides the peek and re-aligns behind.
- **Shortcuts:** `Teleport` still calls `SnapToYaw(yaw)`; `SnapToYaw` clears any pending look offset.
- **Unchanged:** zoom limits (1.6–6.6 m, default 4.1), pitch limits, wall collision sphere-cast on the World layer, single camera for world + UI.

### New automated checks (in `Phase2TestDriver.cs`, run: **57/57 PASS**)
| Check | Result |
|---|---|
| `chase_cam_turns_with_player` | PASS — playerYaw 180.0 → 116.6, camYaw 116.6, diff 0.00°, behindDot 1.000, movedXZ 0.000 |
| `chase_cam_follows_walk_forward` | PASS — moved 1.85 m, alongFacing 1.000, diff 0.00°, behindDot 1.000 |
| `chase_cam_steers_with_curve` | PASS — yawTurned 33.7°, moved 1.37 m, diff 0.00°, behindDot 1.000 |
| `chase_cam_free_look_then_recenters` | PASS — lookOffset 45.9° after drag, recentered 0.10° after 2.35 s, behindDot 1.000 |
| `chase_cam_turn_beats_look_offset` | PASS — lookOffset 43.1° then turn 46.2° → camDiff 0.00°, behindDot 1.000 |
| `chase_cam_backpedal_stays_behind` | PASS — backMoved 1.06 m, alongFacing −1.00, yawDrift 0.00°, diff 0.00°, behindDot 1.000 |
| existing `camera_orbit_drag` | PASS — yaw 180.0 → 217.8 during drag |
| existing `p2_12_player_front.png` front-shot | PASS — `SnapToYaw(0)` still shows the character's front while idle |

### Hint text updates (`GameHUD.cs`)
- Desktop: `WASD / Arrows: walk / turn   •   Drag mouse: look   •   E: door`
- Touch: `Left stick: walk / turn   •   Drag screen: look   •   ENTER / EXIT: door`

---

## 4. Files

| Path | Purpose |
|---|---|
| `Unity/PhoneShopSimulator/Assets/Scripts/Map/TownMapData.cs` | 20 places, 14 roads, categories, palette, `UnityToNorm`, half extents |
| `Unity/PhoneShopSimulator/Assets/Scripts/Map/MapUI.cs` | Runtime uGUI map overlay: panel, map area, chips, road labels, live marker, sidebar, legend, compass, modal state |
| `Unity/PhoneShopSimulator/Assets/Resources/Map/town_map.png` | 1214×764 top-down town map render |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase7Setup.cs` | Installs `MapSystem` + HUD `MAP` button in `Game.unity` (`Phase7Setup.SetupAll`) |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase7PlayTest.cs` | Batch play-mode test launcher (`Phase7PlayTest.Run`) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/Phase7TestDriver.cs` | 40-check map play-mode test + 5 screenshots |
| `Unity/run_phase7.ps1` | `-Step setup` / `-Step test` runner (log `Blender/exports/unity_phase7_<step>.log`) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Camera/ThirdPersonCamera.cs` | Chase camera: auto-behind, look peek + recenter, zoom, collision |
| `Unity/PhoneShopSimulator/Assets/Scripts/Player/PlayerController.cs` | Tank/steer controls, `HasControlInput`, `Yaw`, `CurrentSpeed`, modal guard |
| `Unity/PhoneShopSimulator/Assets/Scripts/UI/GameHUD.cs` | `ModalBlocking` includes `MapUI.ModalOpen`; updated hint constants |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI.cs` | `Open()` blocked while `MapUI.ModalOpen` |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/Phase2TestDriver.cs` | 6 new chase-camera checks (57 total) |
| `Docs/Phase7/` | This report, `phase7_playtest_results.txt`, 5 screenshots |

## 5. Re-run

```powershell
# Phase 7 map setup (already applied to Game.unity) + 40-check play-mode test
powershell -ExecutionPolicy Bypass -File Unity\run_phase7.ps1 -Step setup
powershell -ExecutionPolicy Bypass -File Unity\run_phase7.ps1 -Step test
# Phase 2 play-mode test with chase-camera checks (57 checks)
powershell -ExecutionPolicy Bypass -File Unity\run_phase2.ps1 -Step test
# PC build -> Builds\PC\PhoneShopSimulator_Win64\PhoneShopSimulator.exe
powershell -ExecutionPolicy Bypass -File Unity\build_pc.ps1
# Android APK -> Builds\Android\PhoneShopSimulator.apk
powershell -ExecutionPolicy Bypass -File Unity\build_android.ps1
```

## 6. Builds

- **Windows PC EXE** (`Builds/PC/PhoneShopSimulator_Win64/PhoneShopSimulator.exe`): rebuilt with Phase 7 + camera fix — see `Docs/PC/PC_BUILD_REPORT.md` and `Docs/PC/pc_p7_*.png`.
- **Android APK** (`Builds/Android/PhoneShopSimulator.apk`): see `Docs/Android/ANDROID_BUILD_REPORT.md`.
