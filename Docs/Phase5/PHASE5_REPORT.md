# Phase 5 — House, Upgrades, Day/Night, Weather & Audio

**Status: COMPLETE ✅** (24 December 2026)
**Scope:** Sleep in your house to start the next day, a home-study computer, 6 one-time shop upgrades with real gameplay effects and world visuals, a day/night cycle with sunrise/sunset, three weather states (Sunny / Cloudy / Rain) with rain particles + fog, interior lights that switch on after dark or in rain, and background music + 8 sound effects with saved volume/mute settings (save file v3).

**Automated play-test result:** `phase5_playtest_results.txt` — **43 / 43 checks PASS, 0 failures, 6 screenshots** (`PHASE5_TEST_SUMMARY pass=43 fail=0 shots=6`, `PHASE5_TEST_EXIT code=0`).
**Regressions after Phase 5:** Phase 4 **63 / 63 PASS** (15 shots); Phase 3 **43 / 43 PASS**; Phase 2 **51 / 51 PASS**.

---

## 1. What was built

### 1.1 Upgrades (`UpgradeCatalog`, `ShopState`, `ShopManager`, `UpgradeVisuals`)

Six one-time purchases, saved with the shop. When nothing is owned every effect is neutral (spawn ×1, patience ×1, accessory ×1, ask bonus 0, max discount 30%, daily expense ₹800), so the Phase 4 balance is untouched.

| id | Upgrade | Cost | Gameplay effect | World visual |
|---|---|---|---|---|
| `led_signboard` | LED Glow Signboard | ₹12,000 | Walk-in spawn interval **×0.85** (−15% faster shoppers); glows at night | Amber emissive frame + 11 warm bulbs around the main signboard + warm glow point light |
| `ac_comfort` | Air-Conditioned Showroom | ₹18,000 | Shopper patience **×1.25** (+25%); accessory add-on chance **×1.15** | 2 outdoor AC units on the east wall + 2 indoor split units with vents |
| `premium_racks` | Premium Display Racks | ₹22,000 | Customer opening discount ask **−4 pts** (`CalcAsk` bonus) | 2 lit glass display pedestals with demo phones just inside the entrance |
| `billing_pro` | Pro Billing Counter | ₹15,000 | Max POS bill discount **30% → 35%** (discount label updates live) | Card reader + thermal printer with paper + barcode scanner on the counter top |
| `solar_roof` | Rooftop Solar Panels | ₹30,000 | Fixed daily expense **₹800 → ₹500** on every New Day | 9 tilted solar panels + rails on the shop roof + inverter with green LED on the east wall |
| `home_makeover` | Cozy Home Makeover | ₹10,000 | Cosmetic | Floor lamp (with warm light), 3 sofa cushions, 2 potted plants, 2 framed wall art pieces, coral bed throw + 2 fresh pillows |

- `ShopManager.BuyUpgrade(id, out err)` checks cash, rejects duplicates ("Already owned"), unknown ids and insufficient funds (`Not enough cash: need ₹30,000 for Rooftop Solar Panels`), deducts cash, saves immediately and raises `UpgradeChanged`.
- `UpgradeVisuals` (on the `UpgradeVisuals` scene root, **6 bindings**) shows each world group only while its upgrade is owned; refreshes on `UpgradeChanged`, `StateChanged` and `SaveReset`.
- **UPGRADES tab** (5th tab, orange when active) + **AUDIO & EFFECTS** side card:
  - 6 upgrade cards: colour avatar with initials, name, tagline (`OWNED  •  …` in green when owned), description, effect box, and a button that shows `BUY\n₹cost` (orange when affordable, grey when not) or green `OWNED`;
  - live "YOUR UPGRADES" summary: spawn interval, patience, accessory add-ons, opening discount ask, max bill discount, daily expense (with "(solar)"), cash in hand;
  - music & SFX controls: − / + (10% steps) and ON/OFF toggles with saved values (70% / 85% defaults).
- The home study computer opens the **same UPGRADES tab** directly (`OpenOnTab(ShopTab.Upgrades)`).

### 1.2 Day/Night + Weather (`DayNightWeather`)

- **Clock:** 1 game hour = 60 real seconds, fresh save starts at **08:00**. Phases: Night (≥19:00 or <05:00), Dawn (05–07), Day (07–17), Dusk (17–19). Auto-advances in Update; `timeOfDay` is persisted with the save. Every new day / sleep resets the clock to 08:00 Sunny.
- **HUD clock pill** (top-right): `HH:MM  •  Weather  •  Phase`, e.g. `12:00  •  Sunny  •  Day`, `22:00  •  Sunny  •  Night`, `15:00  •  Rain  •  Day`.
- **Lighting driven by the clock:** `Sun` rotation (sunrise 06:00 → noon → sunset 18:00), intensity (noon 1.45 → night 0.055 cool moon key light), colour (warm horizon → white noon → cool night), trilight ambient (noon sky 0.77 → night 0.15), skybox exposure (noon 1.15 → night 0.30), sky tint with warm dawn/dusk glow, and exponential fog.
- **Weather:** `Sunny` / `Cloudy` / `Rain` (auto-changes every 3–5 game hours, or set directly with `SetWeather`). Weather dims the sun (×0.55 cloudy, ×0.32 rain), thickens fog (0.0022 sunny → 0.0060 cloudy → 0.0150 rain), tints ambient/sky/fog, and scales the customer spawn interval (Cloudy ×0.95, Rain ×0.65, Night ×0.65 – multiplied with the LED upgrade).
- **Rain:** a runtime particle system (`RainParticles`, `AlwaysSimulate`, 26×13 m box floating 10.5 m above the camera and 8.5 m ahead of it, rotated to the camera yaw) emits 950 stretched streaks/s that fall 8–14 m to street level — thin streaks in view, no giant near-camera bars — plus a looping rain ambience (`sfx_rain_loop`).
- **Interior lights (`Phase5Lights`, 20 point lights):** 7 shop + 6 home + 7 warehouse, stored `enabled = false` in the scene and switched on together when it is Night, raining, or cloudy with daylight < 0.25. GameObjects stay active (no spawn/despawn cost).
- `DayNightWeather` exposes read-only state for other systems: `Hour`, `CurrentPhase`, `IsNight`, `IsRaining`, `IsCloudy`, `Daylight`, `SunIntensity`, `SkyExposure`, `FogDensity`, `InteriorLightsOn`, `SpawnIntervalMult`, `RainParticleCount`, `RainEmitting`, `HudClockText`, plus `DayChanged`-style hooks through `ShopManager`.

### 1.3 Home (`HomeController` + 2 new zones, total **13**)

- **`Zone_home_bed`** — `(64.40, 1.00, −52.40)`, r 1.7, priority 15, prompt **“Sleep — start next day”**, touch button **SLEEP**, action `home_sleep`.
  - E / SERVE / SLEEP → `HomeController.Sleep()`: blocked if the POS cart has items (`Complete or clear the POS cart before sleeping`), otherwise calls `ShopManager.StartNewDay()` (rent + salaries or solar ₹500 deducted; Ramesh restocks; day++), resets the clock to 08:00 Sunny, shows toast `Good morning! Day 3 started  •  daily expense -₹500` and logs `HOME_SLEEP_OK`.
- **`Zone_home_computer`** — `(52.60, 1.00, −54.60)`, r 1.6, priority 15, prompt **“Use Home Computer”**, touch button **OPEN**, action `home_computer` → opens the Shop Computer directly on the **UPGRADES** tab.
- Both are normal `AreaZone` triggers (layer 2, SphereCollider trigger) wired into `AreaManager.zones` so the existing prompt/HUD system handles them.

### 1.4 Audio (`AudioDirector` + `Assets/Resources/Audio/`)

- 9 clips imported by `Phase5Setup` (BGM `bgm_shop.ogg` 54.94 s streaming Vorbis; SFX decompress-on-load): `sfx_click`, `sfx_register` 0.80 s, `sfx_doorbell` 1.00 s, `sfx_success`, `sfx_error`, `sfx_upgrade` 1.05 s, `sfx_day` 1.25 s, `sfx_rain_loop` 6.00 s.
- `AudioSystem` root with `AudioDirector` (DontDestroyOnLoad-free, lives in the scene): dedicated BGM source (loop, gain 0.55 → default volume 0.7 × 0.55 = **0.385**), SFX one-shot source, rain loop source.
- **Hooks:** billing complete → `sfx_register`; upgrade bought → `sfx_upgrade`; new day → `sfx_day`; customer entering the shop → `sfx_doorbell`; every Shop Computer button (auto via `MakeButton`) and the HUD interact button → `sfx_click`; rain → rain loop.
- **Settings** (`musicOn`, `musicVolume`, `sfxOn`, `sfxVolume`) live in `ShopState`, saved immediately, applied live (`RefreshSettings`). With SFX off, `PlaySfx` is a no-op (no sound, no counter increment). Muting music stops BGM (`mute` + volume 0); unmuting restarts it.

### 1.5 Save file v3 (`SaveSystem.CurrentVersion = 3`)

- New fields: `upgrades[]`, `musicVolume`, `sfxVolume`, `musicOn`, `sfxOn`, `timeOfDay`, `weather`.
- **Backward compatible:** v1 and v2 saves load with Phase-5 defaults (no upgrades, music 0.7 on, SFX 0.85 on, 08:00 Sunny) and are re-saved as v3. Round-trip, on-disk JSON (`phone_shop_save.json`) and legacy v2 load are tested. `ResetSave` restores fresh defaults and resets the clock to 08:00 Sunny.

### 1.6 UI polish

- Upgrades tab avatar initials fixed (`LED` instead of an overflowing string).
- HUD clock pill added top-right (`ClockPill` + `clockText`), sibling above the panel stack.
- Gameplay UI text is unchanged in the rest of the game; toasts clear of the HUD hint line.

---

## 2. Verification (automated play-mode test)

`Unity/run_phase5.ps1 -Step setup` installed audio importers, `AudioSystem`, `EnvironmentSystem`, `Phase5Lights` (20 lights), `UpgradeVisuals` (6 bindings), `HomeSystem`, both home zones and the HUD clock pill into `Game.unity`:

```
PHASE5_SETUP_OK saved=True zones=13 lights=20 visualBindings=6 env=True audio=True home=True clock=True sun=True ui=True rainMat=True
audio=[bgm_shop=54.94s sfx_click=0.07s sfx_register=0.80s sfx_doorbell=1.00s sfx_success=0.62s sfx_error=0.34s sfx_upgrade=1.05s sfx_day=1.25s sfx_rain_loop=6.00s]
```

`Unity/run_phase5.ps1 -Step test` runs `Phase5PlayTest.Run` → `Phase5TestDriver` in Play Mode on `Assets/Scenes/Game.unity`, writes `Docs/Phase5/phase5_playtest_results.txt` + 6 screenshots (1280×720), and exits.

**Result: 43 / 43 PASS, 6 shots, 0 fails (`PHASE5_TEST_EXIT code=0 fails=0 elapsed=21s`).**

| Area | Checks (count) | Highlights |
|---|---|---|
| Scene refs | 1 | all 13 scene references present (player, camera rig, area, HUD, shop, UI, director, toast, env, audio, home, visuals), 20 lights, clock text, 6/6 binding roots |
| Upgrade rules (pure) | 9 | catalog 6 with costs/names; neutral fresh-state values; buy rules (cash deducted, duplicate rejected, unknown rejected, insufficient rejected); owned effects (spawn 0.85, patience 1.25, attach 1.15, ask +4, max discount 35, expense 500, solo billing discount 35 / expense 800); solar New Day (expense 500 → cash −500 vs 800 → −800); discount cap 35 (`t35=ok`, 45→50 clamps, 36 rejected, no-upgrade 30 cap); `CalcAsk` with racks (4/3 vs 8/3); `EvaluateOffer` with maxPct 35; AC accessory attach statistical (seed 20261224, 3000 samples: 1509 vs 1698, ratio 1.125, bounds ok) |
| Save v3 | 2 | round-trip of upgrades/music/sfx/time/weather/day (JSON 2409 bytes, version 3); on-disk v3 + legacy v2 loads with defaults + live fresh state |
| Day/Night + Weather | 9 | 08:00 morning defaults (HUD `08:00 • Sunny • Day`); noon (sun 1.45, exposure 1.15, fog 0.0022, lights off); night 22:00 (phase Night, sun 0.06, exposure 0.30, ambient 0.15 vs noon 0.77, 20/20 lights enabled with 20/20 active GOs, HUD `22:00 • Sunny • Night`); dawn/dusk phases; rain at 15:00 (particles 340+, emitting, fog 0.0150, sun 0.39, lights on, spawn ×0.65, rain audio active, HUD `15:00 • Rain • Day`); cloudy then sunny (fog between, particles 0, rain audio off, HUD Sunny); spawn interval scales (`SpawnIntervalScale` day 1.0, LED 0.85, night+LED 0.85, env multiplier); clock auto-advance (+0.020 h in 1.2 s at noon) |
| Audio | 7 | director ready (9 clips, all keys, BGM clip, defaults on, bgmVol 0.385, sfxVol 0.85); BGM plays & unmuted; click hooks (PlayClick + UI button → sfx_click, count 3); event hooks (bill → register, upgrade → upgrade, New Day → day, day 1→2); doorbell on customer entering (scripted Arjun, bell=1); settings toggles (music OFF stops/mutes & saved, ON restores & audibly 0.385, volume 0.7→0.6→0.7, SFX OFF suppresses clicks & saves, ON plays again) |
| Home | 4 | zone install (13 zones, bed + home PC zone properties/positions/prompts/priorities); sleep blocked by POS cart (1 blocked, message); E-key sleep at the bed zone with solar (day 2→3, cash −₹500, 08:00 Sunny, lights off, toast); visuals reset off (0 active, 6 bindings) |
| Upgrades UI + visuals | 6 | home computer zone via prompt + interact button click opens UPGRADES tab (click SFX 1); fresh 6 cards; buy LED (₹12,000, own visual on, `OWNED`, count 1/6) + insufficient solar message; discount label updates 30% → 35% after Billing Pro, stepper cap; audio buttons (music 70→60→70, SFX OFF/ON); buy all 6 → 6 visuals on, reset → 0, re-buy LED + home_makeover → 2 on |
| Screenshots | 4 | 6 shots rendered via `SubmitRenderRequest` (day clock, night LED, rain street, upgrades tab 2/6 owned, bedroom sleep prompt, home makeover), min non-background 51%, min colours 144 |

### Bugs found and fixed during verification

1. **`Phase5TestDriver.cs` compile error `CS0103: ShopTab does not exist`:** the tab enum is nested (`ShopComputerUI.ShopTab`). Qualified all 5 uses.
2. **Rain particles `particleCount = 0` in batchmode despite emitting:** default `ParticleSystemCullingMode.Automatic` pauses simulation when no camera renders. Set `main.cullingMode = ParticleSystemCullingMode.AlwaysSimulate`.
3. **`p5_audio_settings_toggles` failed `sfxOn`:** the test looked for `"ON"` in the SFX value label, but the label only shows `"85%"` when on (and `"85%  OFF"` when off). Test now checks `!Contains("OFF")`.
4. **Ghost text “Glowing LED sign” over the first upgrade card:** `UpgradeCatalog` had `initials = "Glowing LED sign"` instead of `"LED"`; the 80×80 avatar overflowed. Fixed to `"LED"`.
5. **Rain streaks too thick near the lens (first pass) / invisible (second pass):** final solution floats a 26×13 m rain box 10.5 m above and 8.5 m ahead of the camera (rotated to camera yaw) with lifetime 0.60–0.85 s, size 0.022–0.036, lengthScale 1.5, velocityScale 0.055 — natural thin streaks across the storefront with no giant near-camera bars.
6. **Night too dark in screenshots:** night key light 0.02 → 0.055, ambient sky (0.085, 0.115, 0.22) → (0.115, 0.15, 0.27), exposure 0.20 → 0.30 (all within the test limits), LED glow light 2.8 → 4.2 / range 16, bedroom light moved from (62.0, 3.05, −52.3) to (64.2, 3.05, −52.2) with intensity 2.2 / range 8.5.
7. **Phase 4 regression `p4_auto_spawn_caps_at_3_pack_shoppers` flaky:** the test captured `gateSpawn0` one frame after `mgr.ResetSave()`; at `simSpeed = 6` a slow frame can spawn the first customer before the baseline is read. Baseline is now captured synchronously right after `ResetSave()` (before `yield return null`). 63/63 after the fix.

---

## 3. How to use (current build)

1. Walk into the shop: the HUD clock (top-right) starts at `08:00  •  Sunny  •  Day` and advances one game hour per minute.
2. Open the **Shop Computer** at the billing counter (E / OPEN) → **UPGRADES** tab: buy upgrades with your cash, watch the summary on the right update, and see the world visuals appear (LED frame, AC units, pedestals, pro counter props, solar panels, home decor). Music/SFX −/+ and ON/OFF buttons are on the same tab.
3. Walk **left out of the shop, down the street to your house** (larger building on the east side of the town): the living room, bedroom and study are enterable. In the **study**, the home computer opens the UPGRADES tab directly.
4. Stand at the **bed** in the bedroom → hint `E  —  Sleep — start next day` (touch: **SLEEP**) → press **E**: daily expense is deducted, staff restock runs, day++, clock jumps to 08:00 Sunny, and a toast confirms it. If the POS cart has items, sleeping is blocked with a message.
5. Weather changes on its own every few game hours (Sunny / Cloudy / Rain). At night, in rain or on dark cloudy mornings the 20 interior lights switch on; rain shows falling streaks and plays the rain loop.
6. Saved automatically: upgrades, music/SFX settings, time of day and weather (save v3). Older v1/v2 saves still load.

---

## 4. Files

| Path | Purpose |
|---|---|
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/UpgradeData.cs` | `UpgradeDef` + `UpgradeCatalog` (6 upgrades, costs, effect getters) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/UpgradeVisuals.cs` | Shows/hides the 6 upgrade world visual groups from `ShopState.upgrades` |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI.Upgrades.cs` | UPGRADES tab page, cards refresh, audio settings UI, `OnBuyUpgrade` |
| `Unity/PhoneShopSimulator/Assets/Scripts/Environment/DayNightWeather.cs` | Clock, sun/sky/ambient/fog, phases, weather, rain particles, interior lights, HUD clock |
| `Unity/PhoneShopSimulator/Assets/Scripts/Environment/HomeController.cs` | Bed sleep flow (cart guard, New Day, morning reset, toast), home computer zone → Upgrades |
| `Unity/PhoneShopSimulator/Assets/Scripts/Audio/AudioDirector.cs` | BGM, 7 SFX, rain loop, settings apply, click/register/upgrade/day/doorbell hooks |
| `Unity/PhoneShopSimulator/Assets/Resources/Audio/*` | 9 audio clips (BGM ogg + 8 wav) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopData.cs`, `SaveSystem.cs`, `ShopState.cs`, `ShopManager.cs` | Save v3 fields, upgrade ownership, daily expense, buy rules, events |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI.cs`, `.Build.cs`, `.Pages.cs` | 5th tab, accessors, message/audio helpers |
| `Unity/PhoneShopSimulator/Assets/Scripts/UI/GameHUD.cs` | Clock label, interact click SFX |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/CustomerData.cs`, `CustomerDirector.cs`, `CustomerAgent.cs`, `BargainUI.cs` | Ask bonus, AC attach multiplier, max discount 35, spawn scale, doorbell hook |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase5Setup.cs` | Idempotent installer (audio, environment, lights, visuals, home, zones, clock) |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase5PlayTest.cs` | Batch play-test launcher (`Phase5PlayTest.Run`) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/Phase5TestDriver.cs` | 43-check play-mode test driver |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/Phase4TestDriver.cs`, `Phase3TestDriver.cs` | Updated for v3 save / 13 zones / spawn baseline |
| `Unity/run_phase5.ps1` | `-Step setup` / `-Step test` runner (logs `Blender/exports/unity_phase5_*.log`) |
| `Docs/Phase5/phase5_playtest_results.txt` | Full test log (43 PASS) |
| `Docs/Phase5/p5_01…06_*.png` | 6 screenshots (1280×720) |

---

## 5. Commands

```powershell
# Correct order after a Phase 2 rebuild (Phase 2 wipes Phase 3+ scene objects):
powershell -ExecutionPolicy Bypass -File Unity\run_phase2.ps1 -Step setup
powershell -ExecutionPolicy Bypass -File Unity\run_phase3.ps1 -Step setup
powershell -ExecutionPolicy Bypass -File Unity\run_phase4.ps1 -Step setup
powershell -ExecutionPolicy Bypass -File Unity\run_phase5.ps1 -Step setup

# automated play-mode tests
powershell -ExecutionPolicy Bypass -File Unity\run_phase5.ps1 -Step test   # 43 checks + 6 shots
powershell -ExecutionPolicy Bypass -File Unity\run_phase4.ps1 -Step test   # 63 checks + 15 shots (regression)
powershell -ExecutionPolicy Bypass -File Unity\run_phase3.ps1 -Step test   # 43 checks + 5 shots (regression)
powershell -ExecutionPolicy Bypass -File Unity\run_phase2.ps1 -Step test   # 51 checks + 12 shots (regression)
```

---

## 6. Screenshot list (`Docs/Phase5/`, 1280×720)

| File | Shows |
|---|---|
| `p5_01_shop_day_clock.png` | Shop entrance at 12:00 Sunny Day with the HUD clock pill `12:00 • Sunny • Day` |
| `p5_02_shop_night_led.png` | Same street at 22:00 Night with the LED Glow Signboard frame glowing, shop interior lit, readable night exterior |
| `p5_03_rain_street.png` | 15:00 Rain Day: thin falling rain streaks across the storefront, overcast fog, HUD `15:00 • Rain • Day` |
| `p5_04_upgrades_tab.png` | Shop Computer UPGRADES tab: 6 upgrade cards (LED + Cozy Home owned = `2 / 6 owned`), BUY buttons with prices, audio controls and live effect summary |
| `p5_05_home_bedroom_sleep.png` | Bedroom at night with the hint `E — Sleep — start next day` above the bed, makeover rug/linen visible, HUD `22:00 • Sunny • Night` |
| `p5_06_home_makeover.png` | Living room at night with the Cozy Home Makeover: glowing floor lamp, cushions, rug, wall panels/curtains, plant, bookshelf |

---

## 7. Notes for next phases

- Save format is now **v3**; any future save changes must keep loading v1/v2/v3 or bump `SaveSystem.CurrentVersion` with a migration.
- Still unbuilt from the original plan: warehouse gameplay, online ordering, deliveries + vehicles, and the final **Android APK** (Android SDK + JDK 17 are present; NDK is absent → Mono scripting backend + ARM64 unless NDK is installed).
- PC: desktop controls (WASD/Arrows, mouse drag, wheel zoom, E key) are already active whenever `Application.isMobilePlatform` is false; a Windows standalone build of the current scene is produced separately (see the PC build report).
- New modal UIs (online store, delivery, vehicle) should keep the same gating pattern (`ShopComputerUI.ModalOpen` / `BargainUI.ModalOpen` → `GameHUD.ModalBlocking`) and stay below the fade overlay and clock pill.
- `Batchmode` notes: `ParticleSystem` needs `AlwaysSimulate` to simulate when no camera renders; `AudioSource.isPlaying` works in batchmode; keep an eye on free RAM before launching Unity batch runs (a 3.6 GB `SysInfoCap` spike once starved Unity's UDS shared memory).
- Debug save file location: `C:/Users/<user>/AppData/LocalLow/DefaultCompany/Phone Shop Simulator/phone_shop_save.json` (test runs clear it at the end). Note: after this report the product name was polished to **"Phone Shop Simulator"** in the PC build settings, so the player data folder is `Phone Shop Simulator` (the save file name is unchanged).
