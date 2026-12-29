# Phone Shop Simulator 3D

**A 3D Indian-town phone shop simulator built with Unity 6 — walk into your shop, price the stock, bargain with customers, and grow the business.**

> **Hinglish:** Apna phone shop chalao — stock aur price set karo, customers se bargain karo, staff hire karo, upgrades lo, supplier se maal mangwao aur poore shehar ka map dekho.

![Unity 6](https://img.shields.io/badge/Unity-6000.7.0f1-000000?logo=unity&logoColor=white)
![Render pipeline](https://img.shields.io/badge/render%20pipeline-URP%2017.7-5C2D91)
![Platforms](https://img.shields.io/badge/platform-Windows%20%7C%20Android-0078D4)
![Play-mode checks](https://img.shields.io/badge/play--mode%20checks-271%20passing-brightgreen)
[![Licence: MIT](https://img.shields.io/badge/licence-MIT-blue)](LICENSE)

[![Phone Shop Simulator 3D — morning outside the shop, captured from the Windows build](Docs/PC/pc_p7_01_start.png)](Docs/PC/pc_p7_01_start.png)

**Contents:** [What it does](#what-it-does) · [Screenshots](#screenshots) · [Play it](#play-it) · [Controls](#controls) · [Build it yourself](#build-it-yourself) · [Project layout](#project-layout) · [Tests](#tests) · [Known limits](#known-limits) · [Credits](#credits) · [Licence](#licence)

It is free and open source. Everything — the procedural Blender town, gameplay scripts, POS screens, UI, automated tests and build scripts — lives in this repository.

## What it does

- **A living Indian town** — a 440 m × 320 m town generated in Blender (2,582 mesh objects, 19 collections): main bazaar road, market row shops, mall, hospital, school, bus stand, sabzi mandi, park, auto stand, apartments and row houses — with **100 real-3D oak trees** and **40 cars**, and Hindi signboards. You can walk into your **phone shop**, your **home (Sharma Niwas)** and your **warehouse**.

- **Run the shop** — the in-world **Shop Computer** gives you six tabs:
  - **Stock & Pricing** — 17 fictional phones and accessories; set selling prices (never below cost, never above MRP), restock +10, live margin per product.
  - **Billing / POS** — cart, customer name, 0–30% discount, inclusive 18% GST (CGST/SGST split), CASH/UPI, estimated profit, **COMPLETE SALE**.
  - **Bills & Shop** — bill history, printed receipt with invoice number, rename the shop (world signboards update), save game, new day (rent −₹800), reset.
  - **Staff & Customers**, **Upgrades**, **Online Orders** — described below.
  - Auto-save to `phone_shop_save.json` (save v3; old saves still load).

- **Customers who bargain** — 15 rigged NPC shoppers, each with a personality (polite, tough, impatient, loyal, budget, accessory shopper), an opening ask, a lowest accepted discount and a patience timer. They spawn on the bazaar street, walk in, browse real displays, queue at the billing counter, and barter with you: offer too low and they give one counter-offer; lowball again and they walk out. Hire **Priya Nair** (cashier, ₹350/day — auto-bills waiting customers) and **Ramesh Yadav** (stock helper, ₹250/day — restocks low stock every new day).

- **Home, upgrades, days & weather** — sleep in your bed to start the next day (daily expense, salaries, helper restock). Buy **6 upgrades** with real gameplay effects and matching world visuals: LED Glow Signboard, Air-Conditioned Showroom, Premium Display Racks, Pro Billing Counter, Rooftop Solar Panels and Cozy Home Makeover. The town has a **day/night cycle** (1 game hour = 60 s), **Sunny / Cloudy / Rain** weather with rain particles, fog and a rain loop, 20 interior lights that switch on at night or in rain, background music and 8 sound effects with saved volumes.

- **Supplier deliveries** — open **ONLINE ORDERS** in the Shop Computer: pick a product and quantity (5–25), pay `qty × cost + ₹500` delivery fee. A yellow delivery van drives to the warehouse, the warehouse worker carries boxes inside one by one and stacks them, and when the last box is down the stock arrives. Up to 3 orders can queue, and pending orders survive save/load.

- **In-game town map** — press **M** (or the **MAP** button): a north-up map of the real town with 20 landmark chips, 14 road labels, legend, compass and a live "you are here" marker that follows your position and facing.

- **Chase camera & two control schemes** — the camera always stays behind your character; drag to peek around and it eases back. Tank-style walking on Windows / Editor (`W`/`S` forward/back, `A`/`D` turn), and a virtual joystick + big orange action button on Android (landscape 16:9).

## Screenshots

| Shop Computer — stock & pricing | Bargaining with a customer |
|---|---|
| [![Shop Computer stock and pricing tab](Docs/Phase3/p3_01_stock_panel.png)](Docs/Phase3/p3_01_stock_panel.png) | [![Bargaining panel with a customer](Docs/Phase4/p4_04_bargain_panel.png)](Docs/Phase4/p4_04_bargain_panel.png) |
| **Night — LED signboard & clock** | **Supplier delivery van at the warehouse** |
| [![Night view of the shop with LED signboard](Docs/Phase5/p5_02_shop_night_led.png)](Docs/Phase5/p5_02_shop_night_led.png) | [![Delivery van parked at the warehouse](Docs/Phase6/p6_03_carrying_box.png)](Docs/Phase6/p6_03_carrying_box.png) |
| **Town map — 20 landmarks, live marker** | **Android touch controls** |
| [![Town map overlay](Docs/Phase7/p7_01_map_spawn.png)](Docs/Phase7/p7_01_map_spawn.png) | [![Android touch layout with joystick and ENTER button](Docs/Phase7/p7_05_touch_hud.png)](Docs/Phase7/p7_05_touch_hud.png) |

Every phase has its own screenshots and report in [`Docs/`](Docs) — 73 screenshots in total.

## Play it

**Windows 10 / 11 (64-bit, DirectX 11)** — download `PhoneShopSimulator_Win64.zip` from the [latest release](https://github.com/amitkumar1811official-cpu/Phone-Shop-Simulator-3D/releases/latest), unzip the whole folder and run `PhoneShopSimulator.exe`. It opens fullscreen at 16:9 (native resolution); `Alt+Enter` toggles a resizable 1280×720 window.

Your save is stored at `%USERPROFILE%\AppData\LocalLow\DefaultCompany\Phone Shop Simulator\phone_shop_save.json` — delete it to start fresh (₹1,50,000, Day 1, 08:00 Sunny).

**Android** — the Android build script (`Unity/build_android.ps1`, IL2CPP + ARM64, Android 8.0+, landscape) is in the repo, but no APK is attached to the releases yet. See [Build it yourself](#build-it-yourself).

**From the Unity Editor** — open `Unity/PhoneShopSimulator` with Unity **6000.7.0f1**, open `Assets/Scenes/Game.unity` and press **Play**.

## Controls

| Input (Windows / Editor) | Action |
|---|---|
| `W` / `↑` | Walk forward along your facing |
| `S` / `↓` | Step back (slower, without turning around) |
| `A` / `←` · `D` / `→` | Turn left / right — the camera swings with you |
| Mouse drag | Peek / orbit around the character (eases back behind after ~1.1 s) |
| Mouse wheel | Zoom |
| `E` | Interact — doors, Shop Computer, home computer, bed (sleep), serve a customer |
| `M` or the **MAP** button | Open / close the town map |
| `Esc` | Close the map / Shop Computer / Bargaining panel |
| `Alt+Enter` | Toggle fullscreen ↔ window |

**Android touch:** virtual joystick (bottom-left) = walk / turn, drag screen = look, pinch = zoom, orange action button (bottom-right) = ENTER / EXIT / OPEN / SERVE / SLEEP, top-left **MAP** button.

## Build it yourself

You need **Unity 6 (6000.7.0f1)** with Windows build support. For the APK you also need Android Build Support with OpenJDK 17, Android SDK and NDK r27c under Unity's `AndroidPlayer` folder.

```powershell
git clone https://github.com/amitkumar1811official-cpu/Phone-Shop-Simulator-3D.git
cd Phone-Shop-Simulator-3D

# Open Unity/PhoneShopSimulator in Unity 6000.7.0f1 (or run Unity\Open_Editor.bat on Windows),
# open Assets/Scenes/Game.unity and press Play.

# Windows build -> Builds\PC\PhoneShopSimulator_Win64\PhoneShopSimulator.exe
powershell -ExecutionPolicy Bypass -File Unity\build_pc.ps1

# Android APK -> Builds\Android\PhoneShopSimulator.apk
powershell -ExecutionPolicy Bypass -File Unity\build_android.ps1
```

The runners look for Unity in the standard Unity Hub folders (and `%USERPROFILE%\UnityEditors\6000.7.0f1\Editor\Unity.exe`). If yours is somewhere else, set the `UNITY_EXE` environment variable to your `Unity.exe` path.

**Automated play-mode tests** — each runner opens the project in Unity batch mode, plays the game through a scripted test, saves screenshots and writes a results file under `Docs/`:

```powershell
powershell -ExecutionPolicy Bypass -File Unity\run_phase2.ps1 -Step test   # 57 checks: player, camera, zones, HUD
powershell -ExecutionPolicy Bypass -File Unity\run_phase3.ps1 -Step test   # 43 checks: shop computer, billing, save/load
powershell -ExecutionPolicy Bypass -File Unity\run_phase4.ps1 -Step test   # 63 checks: customers, bargaining, staff
powershell -ExecutionPolicy Bypass -File Unity\run_phase5.ps1 -Step test   # 43 checks: home, upgrades, day/night, weather, audio
powershell -ExecutionPolicy Bypass -File Unity\run_phase6.ps1 -Step test   # 25 checks: orders, van, warehouse worker
powershell -ExecutionPolicy Bypass -File Unity\run_phase7.ps1 -Step test   # 40 checks: town map, chase camera
```

**Blender town pipeline** — the town is generated by the Python scripts in `Blender/scripts/` (Blender 5.3) with the procedural textures in `Blender/textures/`. Rebuilding it needs the raw source packs that used to live in `Models/` (20-NPC pack, car pack, player, delivery van, stylized oak); those raw packs are **not** in this repository, but their imported copies are already inside the Unity project. Step-by-step commands: [Docs/README.md](Docs/README.md).

## Project layout

| Path | What is inside |
|---|---|
| `Unity/PhoneShopSimulator/` | Unity 6 URP project — `Assets/Scenes/Game.unity`, scripts, prefabs, materials, imported town |
| `Unity/PhoneShopSimulator/Assets/Scripts/` | 60 C# files: `Shop/`, `Customers/`, `Staff/`, `Delivery/`, `Environment/`, `Audio/`, `Map/`, `Player/`, `Camera/`, `Zones/`, `UI/`, `Dev/` |
| `Unity/PhoneShopSimulator/Assets/Editor/` | Per-phase setup scripts, play-mode test launchers, `PCBuild.cs`, `AndroidBuild.cs` |
| `Unity/*.ps1`, `Unity/Open_Editor.bat` | One-command runners: phase setup, tests, PC / Android builds |
| `Blender/scripts/`, `Blender/textures/` | Procedural town generator (32 Python scripts) and generated textures + signboards |
| `Docs/Phase1/` … `Docs/Phase7/` | Report, test results and screenshots for every phase |
| `Docs/PC/` | Windows build report + frames captured from the running `.exe` |
| `Docs/README.md` | Detailed project guide — every feature, tab, control and pipeline command |
| `CHANGELOG.md` | What each phase added |

## Tests

Every phase is verified by an automated play-mode test that runs inside the Unity Editor (batch mode) and checks real gameplay state, not just compilation:

| Phase | What it covers | Checks | Report |
|---|---|---|---|
| 1 | Indian town built in Blender and imported into Unity URP | — (renders verified) | [PHASE1_REPORT.md](Docs/Phase1/PHASE1_REPORT.md) |
| 2 | Player, chase camera, town colliders, enter/exit, adaptive HUD | **57 / 57** | [PHASE2_REPORT.md](Docs/Phase2/PHASE2_REPORT.md) |
| 3 | Shop Computer: stock, pricing, billing, receipts, save/load | **43 / 43** | [PHASE3_REPORT.md](Docs/Phase3/PHASE3_REPORT.md) |
| 4 | Customers, bargaining, walkouts, staff, save v2 | **63 / 63** | [PHASE4_REPORT.md](Docs/Phase4/PHASE4_REPORT.md) |
| 5 | Home & sleep, upgrades, day/night, weather, audio, save v3 | **43 / 43** | [PHASE5_REPORT.md](Docs/Phase5/PHASE5_REPORT.md) |
| 6 | Online orders, delivery van, warehouse worker, boxes | **25 / 25** | [PHASE6_REPORT.md](Docs/Phase6/PHASE6_REPORT.md) |
| 7 | Town map, live marker, modal blocking, chase camera | **40 / 40** | [PHASE7_REPORT.md](Docs/Phase7/PHASE7_REPORT.md) |

**271 / 271 checks pass.** The Windows build itself was launched and verified — see [PC_BUILD_REPORT.md](Docs/PC/PC_BUILD_REPORT.md).

## Known limits

- Developed and tested on one Windows 11 laptop (2-core i3, Intel UHD integrated graphics). The Windows build targets DirectX 11 only.
- The Blender rebuild pipeline needs the raw third-party source packs in `Models/`, which are not in this repository.
- Android build support is scripted but no APK has been published yet; building it needs OpenJDK 17, Android SDK and NDK r27c.
- No multiplayer, no cloud saves — progress lives in one local save file.
- All phone brands, prices and customers are fictional.

## Credits

- Built with **Unity 6 (6000.7.0f1)** — URP 17.7, Input System, uGUI — and **Blender 5.3**.
- Third-party asset packs used inside the Unity project are listed in [NOTICE.md](NOTICE.md).

## Licence

The code, Blender scripts, procedural textures and documentation are under the [MIT licence](LICENSE). Third-party asset packs are **not** covered by MIT — read [NOTICE.md](NOTICE.md) before reusing them.
