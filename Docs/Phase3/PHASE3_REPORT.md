# Phase 3 — Core Shop Loop: Stock, Pricing, Billing, Receipts, Save/Load & Shop Renaming

**Status: COMPLETE ✅** (24 December 2026)
**Scope:** Make the phone shop actually run like a business. An in-world **Shop Computer** at the billing counter opens a full POS panel (stock & pricing, billing with GST/discount, bill history + printed receipt, shop settings). A pure-C# shop state with 17 fictional products is saved to disk automatically. Renaming the shop updates every signboard and the save file.

**Automated play-test result:** `phase3_playtest_results.txt` — **43 / 43 checks PASS, 0 failures, 5 screenshots** (`PHASE3_TEST_SUMMARY pass=43 fail=0 shots=5`, `PHASE3_TEST_EXIT code=0`). Phase 2 regression test re-run after Phase 3: **51 / 51 PASS** (`pass=51 fail=0 shots=12`).

---

## 1. What was built

### 1.1 Shop Computer (in-shop POS panel)

A runtime-built uGUI panel (`ShopComputerUI`, 3 partial files, ~1700 lines) parented to the existing single GameUI camera canvas, so it renders through the one Main Camera and uses the same 1920×1080 landscape scaling as the HUD.

- **Open:** walk to the billing counter inside the shop. New sphere zone `Zone_shop_computer` at Unity `(-51.25, 1.0, -14.4)` radius 1.9, prompt **“Open Shop Computer”**, button **“OPEN”**.
  - Editor / PC: press **E**.
  - Android: tap the orange **OPEN** button.
- **Close:** red **X** button (top-right), or **ESC** on PC (Android back button is reserved for OS).
- **While open:** `ShopComputerUI.ModalOpen` is true — the player cannot walk, and E / touch interact is blocked. A dim overlay blocks clicks to the world.
- Design size **1700×930** inside a 1920×1080 reference canvas. `FitWindowToCanvas()` scales the window down to fit narrow/tall screens (e.g. 4:3 editor batch view, 20:9 phones) while staying centred and inside the canvas.
- Built-in layout: header (title, shop name, last-saved info, cash pill, day pill, X), 3 tabs, footer message line.

**Tab 1 — STOCK & PRICING** (screenshot `p3_01_stock_panel.png`)
- Table of all 17 products: name + spec/category, cost, MRP, selling price with **− / +** buttons, stock (green / orange ≤3 / red 0), restock button **+10 <cost>**, live margin (`Margin ₹3,099 (25%)`).
- Price steps: ₹100 for phones, ₹10 for accessories. Price is validated: never below cost, never above MRP (message explains why, e.g. `Nova 5G: price cannot be above MRP ₹12,999`).
- Restock +10 deducts `cost × 10` from cash; rejected if cash is not enough.

**Tab 2 — BILLING / POS** (screenshot `p3_02_billing_cart.png`)
- Left: scrollable product picker with price, stock left and orange **ADD** button (disabled when out of stock).
- Right: cart lines with **−  qty  +** and **x** remove, customer name field (optional, defaults to “Walk-in Customer”), subtotal, discount row, GST row with CGST/SGST split, estimated profit, big **GRAND TOTAL**.
- Discount: **− / +** in 5% steps, clamped **0–30%**. Discount is applied on the subtotal; GST 18% is inclusive and computed on the discounted total; round half away from zero.
- Payment mode: **CASH** / **UPI** toggle. **COMPLETE SALE** creates the invoice, deducts stock, adds the grand total to cash, clears the cart, resets discount/customer, jumps to the receipt and shows a confirmation message.
- Rejections are explicit: empty cart, invalid payment mode, discount out of range, quantity above stock.

**Tab 3 — BILLS & SHOP** (screenshot `p3_03_receipt.png`)
- Bill history list (newest first, up to 200 bills), click any row to show its receipt.
- Paper receipt (cream card, auto font size by line count): shop name, tagline, invoice code `INV-00001`, day, date, customer, payment mode, numbered line items with qty × unit price, items count, subtotal, discount %, GST 18% (incl.), CGST 9% + SGST 9%, GRAND TOTAL, thank-you line, demo GSTIN.
- **Shop & Save:** shop-name input (max 28 chars) + **RENAME** (3–28 chars after whitespace cleanup). Rename updates the panel header, save file, the hero signboard, showroom sign, warehouse sign and any future binding (bills, receipts, online store, delivery boxes read the live shop name from `ShopManager.State.shopName`).
- **SAVE GAME** (manual save), **NEW DAY (RENT −₹800)** (blocked while cart has items; deducts daily expense, increments day, auto-saves), **RESET** (deletes save, fresh shop defaults, default name, updates all signs).
- Shop stats (cash, day, invoices, units sold, revenue, profit, stock value at cost, next invoice) and save-file path.

### 1.2 Shop logic (`Assets/Scripts/Shop/`)

- `ShopData.cs` — `ProductDef`, `StockItem`, `BillLine`, `BillRecord`, `SaveData` DTOs; `Money` (Indian grouping `12,34,567`, `₹` symbol with fallback to `Rs. ` if the font lacks the glyph); `ShopCatalog` with **17 fictional-brand products** (12 phones + 5 accessories, no real trademarks).

| id | Product | Spec | Cost | MRP | Start price | Start stock |
|---|---|---|---|---|---|---|
| nova_5g | Nova 5G | 6GB + 128GB | 9,800 | 12,999 | 12,999 | 12 |
| nova_lite | Nova Lite | 4GB + 64GB | 6,100 | 8,499 | 8,499 | 10 |
| vayu_x2 | Vayu X2 | 8GB + 128GB | 12,500 | 15,999 | 15,499 | 8 |
| vayu_neo | Vayu Neo | 4GB + 64GB | 5,600 | 7,999 | 7,999 | 14 |
| kiran_12_pro | Kiran 12 Pro | 8GB + 256GB | 17,800 | 22,999 | 22,499 | 6 |
| kiran_12 | Kiran 12 | 6GB + 128GB | 11,900 | 14,999 | 14,999 | 9 |
| zenith_m6 | Zenith M6 | 6GB + 128GB | 8,900 | 11,999 | 11,999 | 11 |
| zenith_m6_pro | Zenith M6 Pro | 8GB + 256GB | 15,400 | 19,999 | 19,499 | 7 |
| bharat_s1 | Bharat S1 | 4GB + 64GB | 4,700 | 6,499 | 6,499 | 16 |
| bharat_s1_max | Bharat S1 Max | 6GB + 128GB | 7,600 | 9,999 | 9,999 | 10 |
| trend_4g | Trend 4G | 3GB + 32GB | 4,200 | 5,999 | 5,999 | 18 |
| trend_max | Trend Max | 6GB + 128GB | 8,200 | 10,999 | 10,999 | 9 |
| acc_charger | Volt 33W Charger | Type-C fast charging | 380 | 699 | 649 | 35 |
| acc_earphones | Sound Wired Earphones | In-line mic, 3.5mm | 140 | 299 | 299 | 50 |
| acc_glass | Shield Tempered Glass | 9H full cover | 35 | 149 | 149 | 60 |
| acc_cover | Wrap Silicone Cover | Soft-touch back cover | 70 | 249 | 249 | 45 |
| acc_powerbank | Volt 10000mAh Power Bank | 22.5W fast charge | 620 | 1,099 | 1,099 | 22 |

- New game defaults: cash **₹1,50,000**, day 1, daily expense ₹800, GST 18% inclusive (CGST 9% + SGST 9%), max discount 30%, max shop-name 28 chars, invoice `INV-00001`…
- `ShopState.cs` — pure C# state (no MonoBehaviour): items, cart, bills, stats, `CalcTotals`, `Checkout`, `Restock`, `SetPrice`, `NewDay`, `RenameShop`, `ToSave`/`FromSave` (defensive against corrupt/missing items: unknown ids dropped, price clamped, stock ≥ 0).
- `SaveSystem.cs` — JSON save at `Application.persistentDataPath/phone_shop_save.json` (editor: `C:/Users/<user>/AppData/LocalLow/DefaultCompany/PhoneShopSimulator/phone_shop_save.json`), atomic write (temp file + replace), corrupt JSON rejected with error message and no crash, `Delete()`.
- `ShopManager.cs` — singleton `ShopManager.Instance`; loads save on boot (fresh state if none), exposes `SetPrice`, `Restock`, `Checkout`, `NewDay`, `SetShopName` (updates signs + save), `SaveNow`, `ResetSave`, events `StateChanged`, `ShopNameChanged`, `BillCompleted`; auto-saves after every change.

### 1.3 World integration

- **Signboards** (`ShopSigns` root, rebuilt by `Phase3Setup`):
  - `WorldSign_Hero` — shop front sign at Unity `(-45.0, 4.09, -10.62)`, 20.86 × 1.16 m, navy panel + gold trim, title + tagline, world-space canvas, covers the old painted sign panel.
  - `WorldSign_Showroom` — interior showroom sign at Unity `(-45.8, 3.64, -24.32)`, 3.24 × 0.62 m.
  - `WorldSign_Warehouse` — warehouse front at Unity `(115.5, 5.50, 13.90)`, 9.44 × 0.80 m, format `{0}  •  WAREHOUSE`.
  - All three bound in `ShopManager.signs` (`SignBinding` with `Text label`, `format`, `upper`); rename updates them immediately and persists.
- **Zone** `Zone_shop_computer`: action `shop_computer` (no teleport). `AreaZone.action` + `AreaManager.ZoneAction` event added; `Interact()` raises the event instead of teleporting when an action is set.
- **Input gating:** `PlayerController.Update` zeroes movement while `ModalOpen`; `GameHUD` blocks E-key and touch interact while `ModalOpen`; HUD prompt stays “Open Shop Computer / OPEN”.
- **Touch layout preview** in editor shows `Open Shop Computer` + orange `OPEN` button (`p3_05_touch_prompt.png`).

---

## 2. Verification (automated play-mode test)

`Unity/run_phase3.ps1 -Step setup` installs the Phase 3 objects (`PHASE3_SETUP_OK saved=True signs=3 zones=10 ...`).
`Unity/run_phase3.ps1 -Step test` runs `Phase3PlayTest.Run` → `Phase3TestDriver` in Play Mode on `Assets/Scenes/Game.unity`, writes `Docs/Phase3/phase3_playtest_results.txt` + screenshots, then exits.

**Result: 43 / 43 PASS, 5 shots (1280×720).** Highlights:

| Area | Checks |
|---|---|
| Scene + UI | refs wired, panel built at Start, hidden initially; E opens modal on Stock tab below the fade overlay; window 1621×887 centered inside 1663×1247 canvas (`scale=0.953`) |
| Defaults | shop name “Phone Shop Simulator” on all 3 signs + header + save; 17 products (12 phones, 5 accessories); cash 150000, day 1, 0 bills |
| Money | `1234567 → 12,34,567`, `150000 → 1,50,000`, `-1500 → -1,500` |
| Pricing | below-cost rejected, above-MRP rejected, +/− buttons: 15499 → 15599 → 15399 → 15499, margin text updates |
| Restock | +10 glass paid ₹350 (stock 60→70), UI button +10 (70→80, cash −350), ₹17,80,000 restock rejected for insufficient cash |
| Cart | add/clamp to stock, +, −, remove, add back, counts & lines |
| Totals | 2 × ₹15,499 + ₹649 = ₹31,647; 5% → discount ₹1,582, grand ₹30,065, GST ₹4,586; clamp at 30%; 35% rejected; empty cart / stock exceeded rejected |
| Sale | `INV-00001` Cash Ravi Kumar ₹12,283 (10% disc); `INV-00002` UPI Anita Sharma ₹30,065 (5% disc, profit ₹4,685); stock & cash updated (cash ₹1,90,848); receipt contains shop, invoice, customer, items, GST, grand total |
| History | click older bill row → receipt switches to `INV-00001` |
| Save/Load | round-trip cash/bills/stock; corrupt save returns error without crash |
| New Day | cash −₹800, day +1, auto-saved |
| Rename | “Sharma Mobile Hub” updates header, all 3 signs, save file; 2 chars rejected; 30 chars rejected; input limit 28; rename back works |
| Reset | fresh defaults, signs back to default, bill rows cleared |
| Modal | player can't move (0.000 m) while open; E doesn't re-trigger zone; ESC closes; X closes; movement resumes after close |
| Touch | “Open Shop Computer” + OPEN + touch hint; OPEN opens panel; blocked while open |
| World sign | hero sign text on screen at viewport (0.50, 0.83), position checks |
| Screenshots | 5 non-blank shots, min world pixels 69%, min colors 181 |

### Bugs found and fixed during verification
1. `ShopComputerUI.DiscountValueText` pointed at the percent label (`5%`) instead of the discount amount label (`-₹1,582`); added `DiscountPctText` for the percent label. (UI logic itself was already computing correct amounts.)
2. Test-only: `panel_fits_canvas` measured the window plus masked scroll content (which intentionally extends below inside the viewport); now measures the window rect corners directly.
3. Test-only: `rename_validation_ui` typed 30 chars but the InputField correctly clamps typing to 28; now checks `characterLimit == 28` and temporarily lifts it to test the >28 rejection path through the RENAME button.
4. Test robustness (Phase 2 + 3 drivers): fixed-duration waits for HUD fade-in and simulated walking replaced with “wait until condition or timeout” loops, because slow first frames after play-mode start can cap `Time.deltaTime`.

---

## 3. How to use (current build)

1. Open `Unity/Open_Editor.bat` (or run `Unity/run_phase3.ps1 -Step test` for the automated run).
2. Press **Play** in `Assets/Scenes/Game.unity` (16:9 Game view).
3. Walk into the shop and go to the billing counter; the hint shows `E — Open Shop Computer`. Press **E**.
4. **Stock & Pricing:** change prices with − / +, restock with `+10`.
5. **Billing / POS:** ADD products, adjust qty, discount ±5% (max 30%), pick CASH/UPI, type a customer name, COMPLETE SALE → receipt appears.
6. **Bills & Shop:** click old bills, rename the shop (see signboards change in the world), RENAME, SAVE GAME, NEW DAY, RESET.
7. **ESC** or **X** closes the panel and you can walk again.

On Android the orange **OPEN** button replaces the E key. Save file: `phone_shop_save.json` in the app's persistent data folder (auto-saved on every change; the test deletes the save at the end so the first launch starts fresh).

---

## 4. Files

| Path | Purpose |
|---|---|
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopData.cs` | DTOs, Money formatting, 17-product catalog |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopState.cs` | Pure shop state: pricing, restock, cart, totals, checkout, new day, rename, save mapping, receipt builder |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/SaveSystem.cs` | Atomic JSON save/load/delete |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopManager.cs` | Scene singleton, auto-save, sign sync, events |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI.cs` | UI core: state, open/close, refresh, actions, accessors |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI.Build.cs` | Palette, rounded sprites, layout helpers, window/header/tabs |
| `Unity/PhoneShopSimulator/Assets/Scripts/Shop/ShopComputerUI.Pages.cs` | Stock, Billing, Bills page builders + cart rows |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase3Setup.cs` | Batch installer: signs, zone, ShopSystem, wiring, save scene |
| `Unity/PhoneShopSimulator/Assets/Scripts/Dev/Phase3TestDriver.cs` | 43-check play-mode test driver |
| `Unity/PhoneShopSimulator/Assets/Editor/Phase3PlayTest.cs` | Batch play-test launcher (`Phase3PlayTest.Run`) |
| `Unity/run_phase3.ps1` | `-Step setup` / `-Step test` runner (log: `Blender/exports/unity_phase3_*.log`) |
| `Docs/Phase3/p3_01_stock_panel.png` … `p3_05_touch_prompt.png` | 5 screenshots (1280×720) |
| `Docs/Phase3/phase3_playtest_results.txt` | Full test log |

## 5. Commands

```powershell
# ONLY after Phase2Setup was re-run (it rebuilds Game.unity and wipes Phase 3 objects):
powershell -ExecutionPolicy Bypass -File Unity\run_phase3.ps1 -Step setup

# automated play-mode test (43 checks + 5 screenshots)
powershell -ExecutionPolicy Bypass -File Unity\run_phase3.ps1 -Step test
```

## 6. Notes for next phases

- `ShopManager.State.shopName` is the single source of truth for shop name; Phase 4+ (bills, receipts, online store, delivery boxes, notifications, save) should read it from here (receipts already print `bill.shopName` captured at sale time).
- Customers/employees should talk to `ShopManager` (`State`, `Checkout`, `SetShopName`, `SaveNow`) rather than editing `ShopState` directly, and subscribe to `StateChanged` so bills/stock stay in sync.
- Player movement is frozen while `ShopComputerUI.ModalOpen` — any new modal (bargaining, hiring, online store) should reuse the same gating pattern.
- Available on this machine for the final APK step: JDK 17 at `C:\Users\satya\.jdks\jdk-17.0.21.1+2`, Android SDK at `C:\Users\satya\AppData\Local\Android\Sdk` (platforms 35, build-tools 35/36, cmdline-tools). NDK is absent, so use Mono scripting backend (ARM64) unless NDK is installed.
