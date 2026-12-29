# Phase 6 — Supplier Deliveries (Online Orders → Delivery Van → Warehouse Worker → Boxes)

**Status: COMPLETE ✅** (26 December 2026)
**Automated play-mode test:** **25 / 25 PASS**, 0 failed (`Docs/Phase6/phase6_playtest_results.txt`, log `Blender/exports/unity_phase6_test.log`).

## What Phase 6 adds

Home delivery to customers was **removed** (per requirement). Instead the shop orders stock from the supplier:

1. **Shop Computer → `ONLINE ORDERS` tab (6th tab)** — every one of the 17 products has a row with its stock, an order quantity stepper (5 → 25, step 5, default 5), the live cost line (`qty × cost + ₹500 delivery fee`) and a green **PLACE ORDER** button. A status strip at the top shows the active delivery / queued orders / delivered count. Orders are queued (van carries **one order at a time**, up to **3** can wait) and the cash is deducted the moment the order is placed.
2. **Delivery van** (user-supplied European delivery van model, `Assets/Delivery/Models/Van/Van_European_Delivery.fbx`) — rebuilt by `Phase6Setup` into `Assets/Delivery/VanDelivery.prefab`: scaled to 5.40 m long × 2.67 m wide × 2.53 m high, wheels on the ground (y = 0), URP Lit material assets textured from the pack (`body`, `trim`, `wheels`, `undercarriage`, dark tinted `glass`) — 61 renderers re-materialised. The van spawns on the east street (146, 0, 4.5), drives to the approach point (124, 0, 4.5), parks at the warehouse shutter (117.5, 0, 6.6) facing the building, and after unloading drives off east and despawns. Its **4 road wheels** (FBX nodes `wheel_front_ply`, `wheel_front_ply2`, `wheel_front_ply4`, `wheel_front_ply5`; the fbX `steeringWheel_ply` is excluded) are collected at runtime by `DeliveryVan.EnsureWheels()` and spin around the van's right axle (`radius 0.34 m`).
3. **Warehouse worker** — the permanent NPC `NPC_15` (19-bone `NpcRigAnimator`, `NpcFactory`) stands beside the shutter at (111.0, 0.30, 9.8), walks to the rear of the parked van, picks up one cardboard box at a time (plain cube boxes with packing-tape stripes), carries it inside the warehouse (walk animation via `SetMotion`) and stacks it at (114.4, 0.30, 17.4) — 3 boxes per row, up to 18 kept in the world — then walks back to his post.
4. **Stock arrival** — when the last box of an order is stacked, `FinishOrder` adds `qty` to the product's stock, saves and raises a toast (`Delivered: <product> x<qty> stocked in your warehouse`). Boxes per order = `Clamp(Ceil(qty / 5), 1, 6)` (5–25 qty → 1–5 boxes).
5. **Persistence** — pending orders (Placed / Arriving / Unloading) are stored in `ShopState.pendingOrders` → `SaveData.orders` (save format stays **v3**, the field is optional so old saves still load). On load `DeliveryManager.Start()` resumes the queue. A failed cash check shows an error in the tab, disables the button and never queues anything.

## Test results (25/25 PASS) — `Docs/Phase6/phase6_playtest_results.txt`

| Check | Result | Detail |
|---|---|---|
| `p6_scene_refs` | PASS | pc, camRig, hud, shop, ui, DeliveryManager, van prefab, all route points, worker rig ready, `DeliverySystem` root present |
| `p6_van_prefab` | PASS | 61 renderers, size `(2.67, 2.53, 5.40)` |
| `p6_orders_tab_active` | PASS | Orders page active after `SelectTab(Orders)` |
| `p6_orders_rows` | PASS | 17 / 17 product rows |
| `p6_orders_qty_default` | PASS | `5` |
| `p6_orders_qty_step` | PASS | plus → `10` |
| `p6_orders_price` | PASS | `10 x ₹9,800 + ₹500 fee = ₹98,500` |
| `p6_order_button_enabled` | PASS | interactable |
| `p6_order_placed` | PASS | cash 150,000 → 51,500 (−98,500), active order created |
| `p6_van_spawned` | PASS | spawned immediately |
| `p6_van_arrived` | PASS | status `Unloading`, van at `(117.50, 0.00, 6.60)` |
| `p6_van_wheels` | PASS | 4 wheels, radius 0.34, nodes `wheel_front_ply, wheel_front_ply2, wheel_front_ply4, wheel_front_ply5` |
| `p6_order2_queued` | PASS | placed while unloading → `queued=1` |
| `p6_worker_at_van` | PASS | worker moved 7.19 m toward the van |
| `p6_boxes_unloaded` | PASS | first box stacked |
| `p6_delivery1_done` | PASS | Nova 5G stock 12 → 22 |
| `p6_delivery2_done` | PASS | queued order delivered, Volt 33W Charger 35 → 40 |
| `p6_van_left_worker_home` | PASS | van despawned, worker back at his post (dist 0.00), 3 boxes in world |
| `p6_boxes_inside_warehouse` | PASS | 3 boxes, first at `(115.08, 0.49, 17.40)` (inside the shutter, z > 15.2) |
| `p6_order_button_disabled_when_broke` | PASS | cash 300 → button not interactable |
| `p6_no_cash_rejected` | PASS | direct call rejected: `Not enough cash: need ₹89,500 for Kiran 12 Pro x5 (incl. ₹500 delivery)` |
| `p6_order3_placed` | PASS | Bharat S1 x5 via UI click, ₹24,000 |
| `p6_pending_saved` | PASS | `pendingOrders.Count = 1`, active `ORD-00003` |
| `p6_delivery3_done` | PASS | Bharat S1 stock 16 → 21 |
| `p6_screenshots_render_world_and_ui` | PASS | 4 shots, min world pixels 26 %, min colours 189 |

Run log summary: `PHASE6_TEST_SUMMARY pass=25 fail=0 shots=4`, `PHASE6_TEST_EXIT code=0 fails=0 elapsed=73s`.

## Screenshots (1280×720, 16:9)

| File | Shows |
|---|---|
| `Docs/Phase6/p6_01_orders_tab.png` | Shop Computer **ONLINE ORDERS** tab — 6 tabs, 17 product rows, qty steppers, live price lines, PLACE ORDER buttons, scroll bar |
| `Docs/Phase6/p6_02_van_arrived.png` | Yellow European delivery van parked at the warehouse street with the warehouse worker (NPC_15) at its rear, HUD toast `Delivery van arriving: Nova 5G x10 (Day 1, ORD-00001)` |
| `Docs/Phase6/p6_03_carrying_box.png` | The van unloading while the worker carries boxes across the forecourt (toast `Order placed: Volt 33W Charger x5…` from the queued 2nd order) |
| `Docs/Phase6/p6_04_boxes_warehouse.png` | Inside the warehouse: the 3 delivered cardboard boxes (with packing tape) stacked near the entrance |

## PC build (Phase 1–6) — rebuilt + verified

- `powershell -ExecutionPolicy Bypass -File Unity\build_pc.ps1` → **`PC_BUILD_OK`** `result=Succeeded reportSize=291691620 dirBytes=291691620 files=194 wall=47.7s errors=0` (`Blender/exports/unity_pc_build.log`).
- Built player launched with the `DevCapture` hook (`-pcscreenshot … -pcscreenshotdelay 7 -pcscreenshotextra 4`, 1280×720 window): exit code 0, `SHOP_LOADED fromSave=False`, `ENV_START hour=8.00 … lights=20`, `DELIVERY_WORKER_SPAWN model=NPC_15 bones=19 rigReady=True`, `DELIVERY_START resumed=0 workerReady=True prefab=True`. Runtime log: `Blender/exports/pc_player_test_p6.log`.
- Real frames from the built `.exe`: `Docs/PC/pc_p6_01_start.png` (clock `08:01 • Sunny • Day`) and `Docs/PC/pc_p6_02_later.png` (clock `08:05`).
- **Playable build:** `Builds/PC/PhoneShopSimulator_Win64/PhoneShopSimulator.exe` (291.7 MB folder, 194 files).

## Files

| Path | Purpose |
|---|---|
| `Unity/PhoneShopSimulator/Assets/Scripts/Delivery/OrderData.cs` | `DeliveryOrder` (fields, progress, status strings) + `DeliveryCatalog` (fee ₹500, max 3 queued, box count formula, worker model id) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Delivery/DeliveryManager.cs` | `DeliveryManager` (order queue, van pipeline, worker spawn/walk/carry, box stacking, `FinishOrder`, save/resume) + `DeliveryVan` (waypoint driving, wheel spin, `EnsureWheels`) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI.cs` / `.Build.cs` / `.Pages.cs` | 6-tab layout (`ONLINE ORDERS` at x 1105), orders page, qty stepper, price line, `RefreshOrders`, `OnPlaceOrder`, `OnOrderQtyStep`, accessors |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopState.cs`, `ShopData.cs` | `pendingOrders` persistence in `SaveData.orders` (save v3, optional field) |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase6Setup.cs` | Batch installer `Phase6Setup.SetupAll` (van prefab + URP material assets + `DeliverySystem` root + route points) |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase6PlayTest.cs` | Batch play-mode test launcher (`Phase6PlayTest.Run`) |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/Phase6TestDriver.cs` | 25-check play-mode test driver + 4 screenshots |
| `Unity/run_phase6.ps1` | `-Step setup` / `-Step test` runner (log `Blender/exports/unity_phase6_<step>.log`) |
| `Unity/build_phase6.ps1` | Rebuilds the Windows build (delegates to `Unity/build_pc.ps1`) |
| `Unity/PhoneShopSimulator/Assets/Delivery/` | `VanDelivery.prefab`, `Materials/P6_Van_{body,trim,wheels,undercarriage,glass}.mat`, `Models/Van/Van_European_Delivery.fbx` + `Textures/` |
| `Docs/Phase6/` | This report, `phase6_playtest_results.txt`, 4 screenshots |

## Re-run

```powershell
powershell -ExecutionPolicy Bypass -File Unity\run_phase6.ps1 -Step setup   # idempotent: rebuilds van prefab + DeliverySystem
powershell -ExecutionPolicy Bypass -File Unity\run_phase6.ps1 -Step test    # 25 checks + 4 screenshots
powershell -ExecutionPolicy Bypass -File Unity\build_phase6.ps1             # PC build
```

## Notes

- Cross-prefab `Transform` references (wheels) are not kept when the van prefab is rebuilt by script, so `DeliveryVan.Awake()` auto-collects the 4 road wheels by node name at runtime (steering wheel excluded) — verified by `p6_van_wheels`.
- The FBX's embedded materials imported as plain URP Lit without textures (flat grey van); `Phase6Setup.EnsureUrpMaterials` now force-rebuilds every renderer's material from the pack textures into project `.mat` assets (the pack has no glass texture → tinted dark glass material).
- Boxes are runtime-created primitives with a packing-tape stripe (top + front/back bands), no colliders; world boxes are capped at 18 (`maxBoxesInWorld`), oldest removed first.
- `DeliveryManager.timeScale` only fast-forwards the worker (tests use 2.5); the van drives in real seconds (≈ 4 s in, ≈ 5 s out).
- Save version stays 3; `SaveData.orders` is optional (older saves load with an empty queue).
