# Changelog

## Phase 7 — Town map + chase camera (26 Dec 2026)

- In-game town map (`M` or **MAP** button): north-up render of the real town, 20 landmark chips, 14 road labels, legend, compass, live "you are here" marker; blocks walking and interaction while open.
- Chase camera always stays behind the character, drag to peek, eases back after ~1.1 s.
- Play-mode checks: Phase 7 **40 / 40**, Phase 2 **57 / 57** (6 new camera checks).
- Windows build rebuilt with Phase 7.

## Phase 6 — Supplier deliveries (26 Dec 2026)

- **ONLINE ORDERS** tab: quantity 5–25, `qty × cost + ₹500` delivery fee, queue of up to 3 orders.
- Yellow delivery van drives to the warehouse; warehouse worker `NPC_15` carries boxes inside and stacks them; stock arrives on the last box.
- Pending orders survive save/load. Play-mode checks **25 / 25**.

## Phase 5 — Home, upgrades, day/night, weather & audio (24 Dec 2026)

- Sleep in the home bed to start the next day; home study computer opens the Upgrades tab.
- 6 upgrades with gameplay effects and world visuals: LED Glow Signboard, Air-Conditioned Showroom, Premium Display Racks, Pro Billing Counter, Rooftop Solar Panels, Cozy Home Makeover.
- Day/night cycle, Sunny / Cloudy / Rain weather with rain particles and fog, 20 interior lights, BGM + 8 sound effects, save v3.
- Play-mode checks **43 / 43**.

## Phase 4 — Customers, bargaining & staff (24 Dec 2026)

- 15 rigged shoppers with personalities, opening ask, lowest accepted discount and patience timers; browse displays, queue, bargain, accept/counter/walk out.
- Bargaining panel with live bill preview; cashier **Priya Nair** and stock helper **Ramesh Yadav**; save v2.
- Play-mode checks **63 / 63**.

## Phase 3 — Core shop loop (24 Dec 2026)

- Shop Computer with Stock & Pricing, Billing / POS (GST 18%, discount 0–30%, CASH/UPI), Bills & Shop (receipts, rename, save, new day, reset).
- 17 fictional products, automatic save/load. Play-mode checks **43 / 43**.

## Phase 2 — Playable player & town (23 Dec 2026)

- Rigged player (Jake) with walk/idle animation, third-person camera, town colliders, enter/exit for Phone Shop, My Home and Warehouse, adaptive PC / Android HUD, landscape 16:9.
- Play-mode checks 51 / 51 (57 / 57 after the Phase 7 camera checks).

## Phase 1 — Indian town environment (23 Dec 2026)

- Procedural 440 m × 320 m Indian town in Blender: 2,582 mesh objects, 100 real-3D oak trees, 40 cars, Hindi signboards, 501 gameplay markers.
- Exported FBX + manifests and imported into Unity URP with generated materials.
