# Phase 4 — Customers, Bargaining & Staff (Shop Life)

**Status: COMPLETE ✅** (24 December 2026)
**Scope:** Bring the phone shop to life with the user's 20-NPC pack: animated rigged shoppers who walk in from the bazaar street, browse real displays, queue at the billing counter and bargain with you; a full bargaining panel (offer steps, counter-offer, accept, refuse, customer walkout); and two hireable staff NPCs — cashier **Priya Nair** (auto-bills waiting customers) and stock helper **Ramesh Yadav** (restocks low stock every New Day) — with salaries, stats and a v2 save file.

**Automated play-test result:** `phase4_playtest_results.txt` — **63 / 63 checks PASS, 0 failures, 15 screenshots** (`PHASE4_TEST_SUMMARY pass=63 fail=0 shots=15`, `PHASE4_TEST_EXIT code=0`).
**Regression after Phase 4:** Phase 3 test **43 / 43 PASS** (`pass=43 fail=0 shots=5`); Phase 2 test **51 / 51 PASS**.

---

## 1. What was built

### 1.1 Customers — the user's NPC pack, properly rigged and animated

- Every shopper and staff member is a real `SkinnedMeshRenderer` instance of the user's **20-NPC pack** (17 installed: 15 civilians for customers + `NPC_08` and `NPC_13` for staff), imported from `Models/20-npc-characters-pack-lowpoly/build` into `Assets/Resources/Customers/NPC_XX.fbx` with its 1024×1024 texture and URP material (`Assets/Resources/Customers/Materials/NPC_XX_Mat.mat`).
- **Rig fix that made them visible:** FBX files were re-imported with `animationType = Generic` (instead of None, which produced static `MeshRenderer`s with no skin); all 17 now instantiate as `SkinnedMeshRenderer` with 19 bones, correct pack texture and standing height 1.78–1.93 m. NPC_08/13 are staff, never part of the customer spawn pool.
- **Procedural animator** (`NpcRigAnimator.cs`, 19 bones): Idle (arms lowered, breathing, weight sway), Walk (opposite arm/leg swing, knee bend, foot roll, blended by speed), Talk (right-hand gesture + head nods, used in bargaining and by the cashier when billing) and short `PlayGesture(seconds)`. No AnimatorController needed — cheap for low-end phones.
- **Fallback safety:** if a model/texture is ever missing, `NpcFactory` falls back to a capsule and logs a warning; the test audits that no fallback is used for any of the 17 NPCs.

**Customer roster (15 civilians, `CustomerCatalog`):**

| id | Name | Model | Personality | Opening ask factor | Min accept factor | Patience (s) | Notes |
|---|---|---|---|---|---|---|---|
| aarav | Aarav Sharma | NPC_01 | Bargain Hunter | 0.56 | 0.24 | 40 | accessory chance 35% |
| rohan | Rohan Verma | NPC_02 | Polite Buyer | 0.32 | 0.14 | 34 | UPI/open fair deals |
| suresh | Suresh Gupta | NPC_03 | Loyal Regular | 0.34 | 0.22 | 48 | accessory chance 25% |
| vikram | Vikram Singh | NPC_04 | Tough Negotiator | 0.62 | 0.30 | 38 | hard bargain |
| mahesh | Mahesh Kulkarni | NPC_05 | Loyal Regular | 0.36 | 0.22 | 46 | — |
| meera | Meera Patel | NPC_06 | Accessory Shopper | 0.50 | 0.22 | 36 | accessories only |
| sneha | Sneha Reddy | NPC_07 | Budget Saver | 0.52 | 0.22 | 38 | accessory chance 40% |
| arjun | Arjun Nair | NPC_09 | Impatient Techie | 0.42 | 0.20 | 20 | accessory chance 50% |
| deepak | Deepak Yadav | NPC_10 | Budget Saver | 0.56 | 0.24 | 42 | — |
| bunty | Bunty Chauhan | NPC_11 | Tough Negotiator | 0.64 | 0.32 | 34 | lowball = instant walkout |
| karan | Karan Mehta | NPC_12 | Impatient Techie | 0.44 | 0.22 | 22 | accessory chance 55% |
| pooja | Pooja Joshi | NPC_14 | Bargain Hunter | 0.54 | 0.22 | 36 | accessory chance 40% |
| rahul | Rahul Das | NPC_15 | Polite Buyer | 0.34 | 0.16 | 34 | — |
| manoj | Manoj Tiwari | NPC_16 | Bargain Hunter | 0.52 | 0.24 | 40 | — |
| kavya | Kavya Menon | NPC_17 | Accessory Shopper | 0.48 | 0.20 | 30 | accessories only |

**Request & bargaining rules (`CustomerCatalog`, pure C#):**
- A request is built from **live sellable stock** (price > 0); phones for regular shoppers, accessories for accessory-only shoppers, with a chance of adding accessories. `Recalculate` keeps the subtotal/profit in sync with the shop's live prices. Rejects empty/invalid requests when out of stock.
- Discounts are derived from the product's **margin (price − cost)** and clamped to `ShopCatalog.MaxDiscountPct` (30%): opening ask = `askFactor × margin%`, lowest accepted = `minFactor × margin%`, so a deal never sells at a loss.
- `EvaluateOffer(offerPct)` outcomes:
  - offer ≥ opening ask → **Accept** at their ask;
  - offer ≥ min accept → **Accept** at your offer;
  - first offer below min (and above 0) → **Counter** once: they lower their ask to the min (reply e.g. “That's a bit low. Make it 3% and it's yours.”);
  - after the counter: offer ≥ lowered ask → **Accept**; lower → **Walkout** (refused). Offering 0% → walkout.
- Reply flavours by personality (polite, tough, impatient, loyal, budget, accessory) for accept, counter and walkout.
- If the customer waits too long at the front of the counter, patience runs out → walkout “tired” with a reply (`Bahut der ho gayi! I can't wait any longer.`). Patience only ticks when they have reached the front of the queue, and **pauses while the bargain panel is open**.

### 1.2 In-shop customer life (`CustomerDirector`, `CustomerAgent`, `CustomerPlaces`)

- `CustomerSystem` (scene object) runs `CustomerDirector`:
  - **Auto-spawn:** initial delay 12 s, then every 14–22 s, max **3 shoppers** at once, only while the player is within 38 m of the shop centre; the spawn timer pauses (and is clamped to ≤5 s) when you are far away. Customers pick an unused model from the 15-civilian pool.
  - **Route:** spawn on the bazaar side of the street → walk through the shop doorway (clear of the door frame) → browse 1–2 real display spots (`Front glass counter`, `Accessory wall`, `Centre island 1/2`, `Back shelves`, `Side glass counter`) → walk to the billing counter queue spot → wait at slot facing the counter (`CounterSlots` x = −50.90 / −49.85 / −48.80, z = −16.0).
  - **Queue:** up to 3 waiting slots; `IsFrontWaiting` / `queueIndex` drive who can be served; the next customer moves up automatically when the front leaves.
  - **Paying:** after a sale the customer plays a short paying phase (1.5 s, cash/UPI reply), then walks out through the door and is removed.
  - **Session stats:** customers spawned, served, walked out, refused, tired, browse rounds, bill totals — reset on New Game / Reset.
- Walk routes use hand-authored waypoints that stay clear of the counter, window plinth, centre islands, partition wall, water dispenser and plant.

### 1.3 Bargaining panel (`BargainUI`, uGUI on the single HUD camera canvas)

- **Serve zone** `Zone_serve_customer` at `(-50.90, 1.00, -16.00)` r = 1.15, priority 20, action `serve_customer`. When the front customer waits, the HUD prompt switches to **“Serve <Name> — <ask>% off”** and the orange button reads **SERVE** (touch) / amber hint **`E  —  Serve <Name>  —  <ask>% off`** (Editor/PC). The Shop Computer zone stays available when nobody is waiting. Zones total **11**.
- **Open:** E / orange SERVE. Opens a modal panel (1520×880 fitted in the 1920×1080 reference canvas) — player movement and other interaction are blocked while open (`BargainUI.ModalOpen` uses the same gating as the Shop Computer).
- **Left column:** customer card (colour avatar initials, name, personality, model id, “Waits up to Ns at the counter.”, greeting quote), **WANTS TO BUY** (items with qty and live subtotal), payment mode + item count, **FINAL ASK** with current ask, discount in ₹ and reply text.
- **Right column:** **YOUR OFFER** with − / + steppers (1% steps, clamped 1–30%, plus an **AT ASK** button), big percentage, **BILL PREVIEW AT YOUR OFFER** (items subtotal, discount at offer %, GST 18% inclusive, customer pays, estimated profit, stock after sale), and the customer's reply box.
- **Actions:**
  - **OFFER X% OFF** — evaluates the offer: accept, counter (then the button becomes **OFFER X% OFF** at/above the lowered ask), or walkout;
  - **ACCEPT ASK · X% OFF** — accepts the customer's current ask;
  - **REFUSE · CUSTOMER LEAVES** — walkout, no sale;
  - **TALK LATER (X)** / header **X** / **ESC** — closes the panel, cancels nothing: the customer keeps their place and patience resumes when reopened.
- **Result banner:** shows “DEAL CLOSED”, “COUNTER-OFFER” or “NO DEAL — <Name> is leaving the shop” with the reply; auto-closes after the hold (`ResultHoldSeconds = 1.8 s` default; test overrides to 3.2 s).
- **Billing:** accepted deals go through `ShopManager.CheckoutCustomer(...)` → real invoice (`INV-xxxxx`), stock reduced, cash added, bill history + receipt (readable in the Shop Computer), profit & revenue stats updated, auto-save, and a toast.
- **Walkout:** no bill, no stock change, customer exits, toast `"<Name> walked out  —  no sale"`; stats increment refused/tired.
- **Toasts** (`HudToast`): top-centre pill banner under the hint line, 2.8 s default: `Sale closed  —  INV-00001  —  ₹12,609  —  profit ₹2,809`, `Priya billed Rohan  —  ₹11,959  —  INV-00003`, `Ramesh restocked 2 items (+20 pcs) for ₹42,350`, etc.

### 1.4 Staff — hire, fire, salaries, perks

- **Staff tab** in the Shop Computer (4th tab, orange when active: **STAFF & CUSTOMERS**) with two staff cards, hire/fire buttons, business stats and live status.
- **Priya Nair — Cashier** (`cashier_priya`, `NPC_08`, **₹350/day**, billing counter): spawns behind the counter at `(-54.10, 0.20, -14.50)` yaw 90. When on duty she auto-bills the next waiting front customer (short 1.2 s delay) at their asking discount, plays a billing gesture + reply (`Priya: Thank you! 8% off is very fair.`), shows the staff-sale toast, and the customer pays and leaves.
- **Ramesh Yadav — Stock Helper** (`helper_ramesh`, `NPC_13`, **₹250/day**, shop floor near the stockroom door): spawns at `(-45.90, 0.20, -23.05)` yaw 0. On every **New Day**, every product with **stock ≤ 3** is restocked **+10 pcs** at cost from cash; he gestures, shows a toast `Ramesh restocked N items (+20 pcs) for ₹…` (up to items he can afford), and the Staff tab lists his last restock.
- **Salaries:** starting a New Day deducts **rent ₹800 + all daily salaries** from cash; if cash is short, salaries are paid only as far as cash allows (recorded in `totalSalaryPaid`). The New Day message shows the breakdown.
- **Hire/Fire:** hiring saves immediately, spawns the NPC and updates salary totals; firing despawns the NPC immediately and is saved. Buttons show `FIRE · Priya` / `FIRE · Ramesh`, status `On duty · Cashier / Stock Helper`.
- **Stats:** Customers served / Walked out; Sales closed by staff, staff revenue, salaries paid so far; daily expense (rent + salaries) and cash in hand.

### 1.5 Save file v2 (`SaveSystem.CurrentVersion = 2`)

- New saved fields: `version = 2`, `employees[]` (ids + per-employee stats such as last restock), `totalSalaryPaid`, `staffSales`, `staffRevenue`, `staffSalesBy…` counters; `ShopState.ToSave()` stamps `version = 2`.
- **Backward compatible:** v1 saves load fine (missing staff fields default to 0/empty) and are re-saved as v2. Round-trip, on-disk persistence and legacy load are all tested.
- Save path unchanged: `Application.persistentDataPath/phone_shop_save.json`; atomic write; auto-save after every change.

### 1.6 UI z-order & HUD

- Stack below the fade overlay: `toast` → `ShopPanel` → `BargainPanel` → `fade` → `interactGroup` (verified sibling indices 5/6/7/8); Shop Computer panels stay below BargainUI.
- Toast moved down (`anchoredPosition.y = −164`) so it never overlaps the HUD hint line. HUD prompt switches between “Open Shop Computer”, “Serve <Name>” and door/enter prompts as the player moves (zone `OnTriggerEnter/Exit` + `NotifyPromptChanged()`).
- Touch layout (mobile only) shows the prompt pill + orange **SERVE** button for customers and opens the same bargain panel on tap.

---

## 2. Verification (automated play-mode test)

`Unity/run_phase4.ps1 -Step setup` installed the NPC assets + `CustomerSystem` + serve zone into `Game.unity` (`PHASE4_SETUP_OK saved=True zones=11 hasComputer=True serveZone=(-50.90, 1.00, -16.00) r=1.15 serveActive=False assets=[fbx=17 tex=17 importedFbx=17 importedTex=17 mats=17 ...]`).
`Unity/run_phase4.ps1 -Step test` runs `Phase4PlayTest.Run` → `Phase4TestDriver` in Play Mode on `Assets/Scenes/Game.unity`, writes `Docs/Phase4/phase4_playtest_results.txt` + 15 screenshots (1280×720), and exits.

**Result: 63 / 63 PASS, 15 shots, 0 fails (`elapsed=71 s`).**

| Area | Checks (count) | Highlights |
|---|---|---|
| Scene + rules | 8 | refs, staff catalog (2, ₹350/₹250, threshold 3, +10), customer roster 15 unique defs / 15 models present, ask/min rules fuzzed 1500× with 0 errors, BuildRequest edges, EvaluateOffer matrix (atMin, mid, aboveAsk, clamp 30, counter 1, after-counter low, second counter, zero-min variants), replies |
| Checkout & state | 6 | customer checkout keeps cart, rejects empty/over-stock/over-quantity, name cleaning; hire/fire; New Day salary deduction; customer stats; JSON round-trip v2 + legacy; SaveSystem disk persistence |
| Install + rigs | 3 | 11 zones, serve zone + computer zone both registered; **17/17 NPCs** `SkinnedMeshRenderer` with pack material/texture, 19 bones, height 1.78–1.93 m, feet on floor, no fallback, no extra models |
| Flow 1 — Rohan (polite) | 16 | spawn → walk through door with live rig (armDrop 0.49 m, leg swing sum 166° while walking) → browse display → queue at counter → serve prompt (serve zone + Shop Computer coexist, HUD + touch prompt, SERVE button) → E opens panel (z-order, layout fits) → modal blocks E + walking (0.000 m) → patience paused → stepper clamps 1–30% + live preview → offer 1% gets counter “Make it 3%” (single counter) → accept → bill `INV-00001`, ₹12,999 sub, 3% disc ₹390, GST ₹1,923, grand ₹12,609, profit ₹2,809, stock 12→11, cash 150000→162609, toast, auto-close after hold (1.8 s default) → pays & leaves, toast shown |
| Flow 2 — Meera (accessory, UPI) | 8 | `NPC_06`, accessories-only request (Volt power bank ₹1,099, ask 22% / min 10%), serve prompt “Serve Meera — 22% off”, E opens with 22%, ESC / TALK LATER / X close keep her waiting & patience ticking only outside, ACCEPT ASK bills `INV-00002` 22% off → ₹857 grand, ₹237 profit, stock 22→21, toast, auto-close, pays & leaves |
| Flow 3 — Bunty (tough, lowball) | 4 | `NPC_11` Kiran 12 Pro (ask 13% / min 7%), offer 2% → Walkout reply “That's a joke. I'll buy it somewhere else.”, result banner, no bill, cash/stock unchanged, toast, auto-close, leaves, walkedOut/refused counters |
| Flow 4 — Vikram (refuse) | 3 | `NPC_04` Bharat S1 (ask 17% / min 8%), REFUSE button → “Hmph. Fine, I'll think about it.”, no sale, toast, queue slot freed, auto-close |
| Flow 5 — Arjun (tired) | 4 | `NPC_09` Zenith M6 (patience 20 s), front-wait patience runs out in 2.5 s simulated → walkout “tired” with reply, toast, leaves, `tired=1`, session totals (spawned 5, served 2, walkedOut 3, refused 2, tired 1) |
| Staff | 11 | Staff tab initial state; hire Priya (`NPC_08`, ₹350/day, staff sale stats live), hire Ramesh (`NPC_13`, ₹250/day, threshold info, ₹600/day); Priya auto-bills waiting Rohan (`INV-00003`, 8% ₹1,040, grand ₹11,959, profit ₹2,159, ₹1,25,425 cash, staffSales 1, gesture, toast, saved, customer leaves); New Day (day 2, rent ₹800 + salaries ₹600 deducted, Ramesh restocks Trend 4G +10 and Shield Tempered Glass +10 = 20 pcs for ₹42,350, toast, Staff tab/UI/card updated, disk saved); Ramesh rendered on-screen at viewport (0.50, 0.52) with restock toast; fire both → despawn + salary ₹0 + disk 0; reset save → fresh state (cash 150000, day 1, 0 agents, 0 spawned, staff UI reset) |
| Auto-spawn | 3 | caps at 3 concurrent pack shoppers, distinct models, pauses when player far away (no spawn, timer not burning), shipping defaults restored after reset |
| Screenshots | 1 | 15 shots rendered via `SubmitRenderRequest`, min non-background 86%, min colours 204 |

### Bugs found and fixed during verification

1. **NPCs were static `MeshRenderer`s (no skin):** FBX imported with `animationType = None`. Fixed in `Phase4Setup.ImportNpcAssets()` by setting `ModelImporterAnimationType.Generic` for all 17 NPCs → all instantiate as `SkinnedMeshRenderer` with 19 bones.
2. **NPCs stood in T-pose (animator barely moving bones):** `NpcRigAnimator.Rx/Ry/Rz` passed `deg * Mathf.Deg2Rad` to `Quaternion.AngleAxis`, but Unity's `AngleAxis` takes **degrees** — every pose was ~57× too small. Fixed to pass degrees; all poses now bend properly. Verified visually (arms down / walk) and in tests (`armDrop = 0.49 m`, thigh swing sum `166°` during the walk, max `9.07°/frame`).
3. **`p4_npc_models_17_rigged_urp` + 8 NPC checks failed on `boundsOk`:** the height/feet check used `smr.localBounds` of the imported mesh node (centre ~0, feet ≈ −0.95) although the characters stood correctly on the floor. Changed to world bounds relative to the character root (`smr.bounds`), checking height 1.35–2.20 m and feet within ±0.25 m of the root.
4. **Bargain panel hidden behind the Shop Computer panel / fade:** z-order enforced so `ShopPanel` stays below `BargainPanel` and both below the fade overlay (final siblings: toast 5, shop 6, bargain 7, fade 8).
5. **`colorIndex` out of range for the 4-slot UI avatar palette:** `CustomerCatalog` now stores `((colorIndex % 4) + 4) % 4`.
6. **Zero-min-ask edge case in `EvaluateOffer`:** a customer whose min accept is 0% now accepts any offer 0–30% at the first ask (test expectation fixed to `Accept/4`).
7. **Test-only fixes:** wrong `day == 4` expectations after a single New Day (should be day 2, aligned to `s3.day`); door-route loop exited before the door plane; leg-swing check sampled only 3 frames (~0.3°) — now accumulates rotation over the whole walk (166° total).
8. **Toast overlapped the HUD hint line:** moved toast to `anchoredPosition = (0, −164)`; verified in screenshot `p4_15_helper_restock_toast.png`.
9. **Save version:** `SaveSystem.CurrentVersion = 2`, `ShopState.ToSave()` stamps v2, legacy v1 still loads (Phase 3 test updated to expect v2).

---

## 3. How to use (current build)

1. Open `Unity/Open_Editor.bat` (or run `Unity/run_phase4.ps1 -Step test` for the automated run) and press **Play** in `Assets/Scenes/Game.unity` (16:9 landscape).
2. Walk toward the shop and wait a few seconds — shoppers from the user's NPC pack enter from the bazaar street, browse displays and queue at the billing counter. Up to 3 at a time; they only spawn while you are near the shop.
3. Stand at the counter when the hint shows **`E — Serve <Name> — <ask>% off`** (Editor/PC) or the orange **SERVE** button shows (Android) and press **E** / tap **SERVE**.
4. In the **BARGAINING** panel: adjust your **OFFER** with − / + (or **AT ASK**), watch the live bill preview (discount, GST, customer pays, estimated profit, stock after sale), then **OFFER X% OFF**. Too low and they counter once, then walk out; **ACCEPT ASK** closes the deal immediately; **REFUSE · CUSTOMER LEAVES** ends it with no sale; **TALK LATER (X)** / **X** / **ESC** closes while the customer keeps waiting. Sales create real bills/receipts and auto-save.
5. Open the **Shop Computer** (billing counter) → **STAFF & CUSTOMERS** tab → **HIRE** Priya Nair (Cashier) / Ramesh Yadav (Stock Helper). Start a **NEW DAY** (Bills & Shop) to see salaries deducted and Ramesh restock low-stock items (+10 pcs each). Fire staff any time with **FIRE**.
6. Walkout / restock / sale events appear as toasts at the top centre.

---

## 4. Files

| Path | Purpose |
|---|---|
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/CustomerData.cs` | 15-customer roster, request generation, bargain rules (`EvaluateOffer`), replies |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/CustomerAgent.cs` | Per-shopper state machine: enter, browse, queue, bargain, pay, leave |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/CustomerDirector.cs` | Spawner, queue at the counter, serve zone, auto-bills (cashier), New Day restock (helper), stats, toasts |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/CustomerPlaces.cs` | Walking lanes, display markers, counter slots, spawn points |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/BargainUI.cs` | Bargaining panel (state, offer stepper, bill preview, result banner, modal gating) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/NpcFactory.cs` | Instantiates a pack NPC prefab, applies material, rigs `SkinnedMeshRenderer` settings, fallback capsule |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/NpcRigAnimator.cs` | 19-bone procedural animator (Idle / Walk / Talk / gesture) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Customers/HudToast.cs` | Top-centre toast banner |
| `Unity/PhoneShopSimulator/Assets/Scripts/Staff/StaffData.cs` | `EmployeeDef` + `StaffCatalog` (Priya Nair / Ramesh Yadav, salaries, thresholds) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopState.cs` | + employee hire/fire, salaries, customer checkout, staff sales stats, restock via helper, save v2 mapping |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopManager.cs` | + `CheckoutCustomer`, hiring API, events |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/SaveSystem.cs` | `CurrentVersion = 2`, loads v1 & v2 |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI*.cs` | + **STAFF & CUSTOMERS** tab, employee cards, staff stats, z-order |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopData.cs` | Save DTO additions (employees, staff stats, salary total) |
| `Unity/PhoneShopSimulator/Assets/Resources/Customers/NPC_XX.fbx` (+ textures/materials) | 17 NPC pack models with URP materials |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase4Setup.cs` | Installs NPC assets (Generic rig), CustomerSystem, serve zone, wiring, saves scene |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase4PlayTest.cs` | Batch play-test launcher (`Phase4PlayTest.Run`) |
| `Unity/PhoneShopSimulator/Assets/Editor/NpcDiag2.cs` | — (temporary diagnostic, deleted) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/Phase4TestDriver.cs` | 63-check play-mode test driver |
| `Blender/scripts/npc_rig_build.py` | Blender script that builds the 19-bone armature + skin weights and exports NPC FBX |
| `Unity/run_phase4.ps1` | `-Step setup` / `-Step test` runner (logs `Blender/exports/unity_phase4_*.log`) |
| `Docs/Phase4/phase4_playtest_results.txt` | Full test log (63 PASS) |
| `Docs/Phase4/p4_01…15_*.png` | 15 screenshots (1280×720) |

---

## 5. Commands

```powershell
# NOTE: Game.unity must already contain Phase 2 + Phase 3. Correct order after a Phase 2 rebuild:
powershell -ExecutionPolicy Bypass -File Unity\run_phase2.ps1 -Step setup
powershell -ExecutionPolicy Bypass -File Unity\run_phase3.ps1 -Step setup
powershell -ExecutionPolicy Bypass -File Unity\run_phase4.ps1 -Step setup

# automated play-mode tests
powershell -ExecutionPolicy Bypass -File Unity\run_phase4.ps1 -Step test   # 63 checks + 15 shots
powershell -ExecutionPolicy Bypass -File Unity\run_phase3.ps1 -Step test   # 43 checks + 5 shots (regression)
powershell -ExecutionPolicy Bypass -File Unity\run_phase2.ps1 -Step test   # 51 checks + 12 shots (regression)
```

---

## 6. Screenshot list (`Docs/Phase4/`, 1280×720)

| File | Shows |
|---|---|
| `p4_01_customer_entering.png` | Rohan (NPC_02) walking in through the door, arms down / mid-stride, player inside |
| `p4_02_customer_browsing.png` | Customer browsing a display inside the shop |
| `p4_03_counter_serve_prompt.png` | Customer waiting at the billing counter, hint “E — Serve Rohan — 8% off” |
| `p4_04_bargain_panel.png` | Bargaining panel opened at 8% ask, bill preview, reply, timer |
| `p4_05_bargain_counter.png` | Counter-offer state: offer 3%, “Make it 3% and it's yours.” |
| `p4_06_bargain_result.png` | Deal-closed result banner |
| `p4_07_sale_closed_toast.png` | World view with “Sale closed — INV-00001 — ₹12,609 — profit ₹2,809” toast |
| `p4_08_meera_bargain.png` | Meera (NPC_06) accessory-only bargain panel (22% ask) |
| `p4_09_bunty_walkout.png` | Bunty (NPC_11) lowball walkout result |
| `p4_10_vikram_refused_walkout.png` | Vikram (NPC_04) refused walkout result |
| `p4_11_arjun_tired_walkout.png` | Arjun (NPC_09) patience-tired walkout + toast |
| `p4_12_staff_tab_hired.png` | Shop Computer STAFF & CUSTOMERS tab with Priya + Ramesh hired |
| `p4_13_cashier_auto_sale.png` | Priya at the billing counter after auto-billing Rohan (toast visible) |
| `p4_14_staff_tab_restock.png` | Staff tab after New Day: Ramesh's restock log + salary/rent stats |
| `p4_15_helper_restock_toast.png` | Ramesh at the stockroom door with “Ramesh restocked 2 items (+20 pcs) for ₹42,350” toast |

---

## 7. Notes for next phases

- **Android build readiness (not yet built):** Android SDK at `C:\Users\satya\AppData\Local\Android\Sdk` (platforms android-35, build-tools 35.0.0/36.0.0, cmdline-tools, platform-tools, emulator), JDK 17 at `C:\Users\satya\.jdks\jdk-17.0.21.1+2`, AndroidPlayer module has Gradle + bundletool. **NDK is absent** → use Mono scripting backend + ARM64 unless NDK is installed (IL2CPP needs NDK).
- Save format is now **v2**; any future save changes must keep loading v1/v2 or bump `SaveSystem.CurrentVersion` with a migration.
- New modal UIs (online store, delivery, vehicle) should keep the same gating pattern (`BargainUI.ModalOpen` / `ShopComputerUI.ModalOpen` → combined check in `PlayerController`/`GameHUD`) and stay below the fade overlay; keep toasts clear of the hint line.
- Customer/staff NPCs are all the user's pack models; the NPC pack has 20 models total, 17 installed (3 unused spares remain available for future roles, e.g. delivery boy / warehouse staff).
- Debug save file location: `C:/Users/<user>/AppData/LocalLow/DefaultCompany/PhoneShopSimulator/phone_shop_save.json` (test runs clear it at the end; reset via the Shop Computer RESET button or delete the file).
