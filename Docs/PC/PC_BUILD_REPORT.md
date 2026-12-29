# Windows PC Build — Phone Shop Simulator

**Status: COMPLETE ✅** (26 December 2026 — rebuilt with Phase 7 town map + chase-camera fix)
**Goal:** "game mera pc ma chalna layak banwo" — a ready-to-play Windows 64-bit build of the complete game (Phase 1–7), in addition to the Android APK.

**Build output:** `Builds/PC/PhoneShopSimulator_Win64/PhoneShopSimulator.exe` (294.5 MB = 294,543,524 bytes, 194 files — keep the whole `PhoneShopSimulator_Win64` folder together).
**How to play:** double-click `PhoneShopSimulator.exe`. The game opens fullscreen (16:9, native resolution) with the title **Phone Shop Simulator**.

---

## 1. Build setup (`Unity/PhoneShopSimulator/Assets/Editor/PCBuild.cs`)

| Setting | Value |
|---|---|
| Target | `BuildTarget.StandaloneWindows64` (Windows 64-bit) |
| Scene | `Assets/Scenes/Game.unity` (current scene: town, shop, customers/staff, upgrades/home/weather/audio, deliveries, Phase 7 town map + HUD MAP button, chase camera) |
| Scripting backend | Mono (no extra runtime/DLL dependencies; fast builds) |
| Graphics API | **Direct3D 11 only** (`PlayerSettings.SetGraphicsAPIs` → `Direct3D11`). Supported by every Windows 10/11 x64 GPU including the Intel UHD integrated GPU on this laptop; skipping DX12 halves shader-variant compile time on the 2-core i3. |
| Resolution | Default 1280×720 (16:9), fullscreen mode `FullScreenWindow` at native resolution (`defaultIsNativeResolution = true`), resizable window, Alt+Enter fullscreen toggle allowed |
| Player | `runInBackground = true`, `visibleInBackground = true`, `usePlayerLog = true`, `forceSingleInstance = true` |
| Product / company | `Phone Shop Simulator` / `DefaultCompany` |
| Build method | `PCBuild.BuildWindows` (`Unity.exe -batchmode -quit -executeMethod PCBuild.BuildWindows`) |

**Build command (one line):**

```powershell
powershell -ExecutionPolicy Bypass -File Unity\build_pc.ps1
```

Log: `Blender/exports/unity_pc_build.log`.

Final Phase 7 build log result (26 Dec 2026):

```
UNITY_EXIT 0 elapsed=451.5s
PC_BUILD_SETTINGS product=Phone Shop Simulator size=1280x720 fullscreen=FullScreenWindow nativeRes=True backend=Mono2x
PC_BUILD_OK exe=...\Builds\PC\PhoneShopSimulator_Win64\PhoneShopSimulator.exe exeExists=True result=Succeeded reportSize=294543524 dirBytes=294543524 files=194 wall=216.1s errors=0 warnings=91
```

- 0 errors; the 91 warnings are benign (mostly `CS0618` `FindFirstObjectByType<T>()` obsolete notices + `UAL0010` AutoStaticsCleanup notice on `SaveSystem`).
- The first cold build took ~9 minutes because URP's ~1500 shader variants were compiled from scratch for the 2-core CPU; incremental rebuilds with a warm shader cache take **~50–450 s** depending on disk paging load.

---

## 2. Runtime verification (built `.exe` actually launched)

To verify the built player **without stealing the user's desktop focus**, a tiny dev-only hook `Assets/Scripts/Dev/DevCapture.cs` is used: when the player is started with `-pcscreenshot <file> -pcscreenshot2 <file2> -pcscreenshotdelay <sec> -pcscreenshotextra <sec>` it waits, saves real back-buffer frames with `ScreenCapture.CaptureScreenshot` and quits with code 0. Without those arguments nothing is created and the game runs normally.

Test run (26 Dec 2026, `-screen-fullscreen 0 -screen-width 1280 -screen-height 720 -pcscreenshotdelay 12 -pcscreenshotextra 4`; window opened unfocused behind other windows):

| Check | Result |
|---|---|
| Player starts & stays alive | ✅ process running, window `Phone Shop Simulator` created |
| Scene / save load | ✅ `SHOP_LOADED fromSave=False name="Phone Shop Simulator" cash=150000 day=1 items=17 bills=0` |
| Environment | ✅ `ENV_START hour=8.00 phase=Day weather=Sunny lights=20 sun=True audio=True rainMat=True` |
| Rendered frames | ✅ two 1280×720 PNGs captured 4 s apart — both bright/clean, clock `08:03 → 08:07 • Sunny • Day` |
| HUD (Phase 7) | ✅ top-left **MAP** button visible, hint `WASD / Arrows: walk / turn • Drag mouse: look • E: door`, no touch overlay on PC |
| Chase camera | ✅ character seen from behind, camera directly behind the player at spawn |
| Clean exit | ✅ `EXITED=True CODE=0 ELAPSED=25.4s SHOT1=True SHOT2=True` |
| Errors / exceptions | ✅ none in `pc_player_test_p7.log` |

Runtime log: `Blender/exports/pc_player_test_p7.log`.

### Screenshots (`Docs/PC/`, 1280×720, captured inside the built `.exe`)

| File | Shows |
|---|---|
| `pc_p7_01_start.png` | Built PC player (Phase 7 build): Jake in front of the phone shop seen from behind (chase camera), big "PHONE SHOP SIMULATOR" signboard, parked scooters, HUD — location pill **Bazaar**, hint pill `WASD / Arrows: walk / turn • Drag mouse: look • E: door`, clock pill `08:03 • Sunny • Day`, **MAP** button top-left. No touch overlay (desktop layout). |
| `pc_p7_02_later.png` | Same view 4 s later: clock `08:07 • Sunny • Day`. |

Earlier build screenshots kept for history: `pc_01_start_street.png`, `pc_02_four_sec_later.png` (first PC build), `pc_p6_01_start.png`, `pc_p6_02_later.png` (Phase 6 build).

---

## 3. Controls on PC (desktop layout — `Application.isMobilePlatform == false`)

| Input | Action |
|---|---|
| `W` / `↑` | Walk forward (along the character's facing) |
| `S` / `↓` | Step back slowly without turning around |
| `A` / `←` | Turn character left — camera swings with the character and stays behind |
| `D` / `→` | Turn character right — camera swings with the character and stays behind |
| Mouse drag | Peek / orbit around the character (eases back behind after ~1.1 s idle or as soon as you walk/turn) |
| Mouse wheel | Zoom (1.6–6.6 m) |
| `E` | Interact — doors, Shop Computer, home computer, Sleep (bed), SERVE (counter), ENTER / EXIT / OPEN / SLEEP |
| `M` or top-left **MAP** button | Open / close the in-game town map |
| `Esc` | Close the map / Shop Computer / Bargain panel |
| Alt+Enter | Toggle fullscreen ↔ resizable 1280×720 window |

The amber hint line shows `E  —  <prompt>` when standing in an interaction zone. The virtual joystick / orange button overlay is **not** shown on PC — it only appears on Android touch devices.

**Save file (PC):** `C:\Users\<user>\AppData\LocalLow\DefaultCompany\Phone Shop Simulator\phone_shop_save.json` (save v3). Delete it to reset to a fresh shop (₹1,50,000, Day 1, 08:00 Sunny).

---

## 4. HUD readability fix found during earlier verification

- The desktop hint line was drawn in white directly over the bright white signboard letters, which made it practically unreadable in the PC frame.
- **Fix (`GameHUD.RefreshHintBackdrop`):** a dark navy rounded pill (same 9-sliced sprite as the `Bazaar` location pill, 76% opacity, `raycastTarget = false`) is created at runtime just behind `HintText` and resized to the current text width (`preferredWidth + 72`, height 48) whenever the hint changes (desktop hint, amber `E — prompt`, or mobile hint). No scene re-setup needed; works in Editor, PC and Android build.

---

## 5. Files

| Path | Purpose |
|---|---|
| `Unity/PhoneShopSimulator/Assets/Editor/PCBuild.cs` | Build script (`PCBuild.BuildWindows`), standalone settings, DX11-only, output path |
| `Unity/build_pc.ps1` | One-command batch runner (log `Blender/exports/unity_pc_build.log`) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/DevCapture.cs` | Dev-only `-pcscreenshot` capture hook for verifying built players (Windows/Editor only, inactive without the argument) |
| `Unity/PhoneShopSimulator/Assets/Scripts/UI/GameHUD.cs` | Hint backdrop pill, MAP button, updated hint texts, modal blocking |
| `Builds/PC/PhoneShopSimulator_Win64/` | **Playable Windows 64-bit build** (`PhoneShopSimulator.exe` + data) |
| `Docs/PC/pc_p7_01_start.png`, `pc_p7_02_later.png` | Real frames captured from the running Phase 7 `.exe` |
| `Docs/PC/PC_BUILD_REPORT.md` | This report |
| `Blender/exports/unity_pc_build.log` | Final Phase 7 build log |
| `Blender/exports/pc_player_test_p7.log` | Player runtime log (Phase 7 build) |

---

## 6. Notes / limitations

- Fullscreen mode (`FullScreenWindow` at native resolution) is the standard Unity Windows fullscreen path and was set + verified in build settings (`fullscreen=FullScreenWindow nativeRes=True`); the visual capture test ran in a 1280×720 window so it would not take over the user's screen. On a 1920×1080 monitor the game fills the screen at 1920×1080 (16:9); on non-16:9 monitors it fills the screen without letterboxing (the HUD uses a 1920×1080 reference canvas with width/height match 0.5).
- The build folder contains Unity's `PhoneShopSimulator_BackUpThisFolder_ButDontShipItWithYourGame` symbols folder and a `D3D12` runtime folder (unused with DX11-only); both are harmless and can be ignored when copying.
- `DevCapture` is compiled only for `UNITY_STANDALONE_WIN || UNITY_EDITOR`; it has no effect on normal launches or the Android build.
- Automated play-mode tests for the code inside this build: Phase 7 **40/40**, Phase 2 **57/57** (with 6 chase-camera checks) — both PASS. See `Docs/Phase7/PHASE7_REPORT.md`.
- Android APK build status: see `Docs/Android/ANDROID_BUILD_REPORT.md`.
