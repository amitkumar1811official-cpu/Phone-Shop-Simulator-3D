# Phase 1 — Indian Town Environment (Blender → Unity)

**Status: COMPLETE ✅** (23 December 2026)
**Scope:** Build the complete Indian town map in Blender, export it, import it into the Unity URP project, verify materials/geometry with renders. No gameplay/player code was added in this phase (as agreed).

Final default shop name baked into the town: **PHONE SHOP SIMULATOR**.

---

## 1. What was built

A 440 m × 320 m Indian town (Blender coordinates −220..220 × −160..160, height 0..23.18 m), 19 collections, 2,582 mesh objects, 501 markers.

| Collection | Objects | Polys | Contents |
|---|---:|---:|---|
| 02_Ground | 4 | 42 | Ground plane, base pads |
| 03_Roads | 10 | 2,760 | 6 road systems (main bazaar, north/south ring, station, market, east road) with lane markings, zebra crossings |
| 04_Sidewalks | 4 | 720 | Footpaths / kerbs |
| 05_HeroShop | 146 | 5,765 | Player's phone shop: facade, glass front, signboard, sales floor, display counters, billing counter, stock room |
| 06_HeroHouse | 179 | 8,536 | Player house "SHARMA NIWAS": rooms, furniture, terrace (solar panels, water tank), boundary wall, garden |
| 07_Warehouse | 117 | 11,050 | Warehouse with racks, shutter, signage |
| 08_ShopRows | 154 | 44,754 | Market row shops (kirana, chai, medical, sweets, salon, mobile repair, etc.) with awnings + signboards |
| 09_Mall | 139 | 7,703 | Shopping mall building + hoarding |
| 10_Hospital | 101 | 5,695 | Hospital with red-cross signage, ambulance bay |
| 11_School | 92 | 6,664 | Public school with playground/flag pole |
| 12_BusStand | 79 | 4,567 | Nagar Bus Stand: sheds, buses, signage |
| 13_Mandi | 299 | 24,252 | Sabzi mandi: stalls, crates, produce, tin roofs |
| 14_Apartments | 556 | 71,796 | 6 apartment societies (Sai/Ganpati/Gokul/Krishna/Balaji/Shanti Residency) with parking, balconies, water tanks, solar |
| 15_Park | 92 | 12,073 | Park: fountain, gazebo, playground, benches, lamps, fence |
| 16_AutoStand | 159 | 6,480 | Auto & taxi stand: 9 auto-rickshaws, 2 taxis + roof signs, shelter, tea stall, gantry sign |
| 17_Props | 139 | 28,737 | Street lamps, hoardings, trees' planters, benches, bins, dividers, traffic signals |
| 18_RowHouses | 172 | 14,412 | Row houses |
| 19_UserTrees | 100 | 231,579 | **100 real-3D oak trees** (user's oak model, 4 tiers) |
| 20_UserCars | 40 | 278,327 | **40 user-pack cars** (8 body models, 4 wheels each) |

- **Roads:** main bazaar street (x −150..150, y −7..7), north ring (y 71..81), south ring (y −79..−69), station road (x −94..−82), market road (x 12..24), east road (x 93..103).
- **Key plots (Blender x0..x1, y0..y1):** heroShop 34..56, 11..30 • playerHouse −68..−48, 39..57 • playerYard −70.4..−45.6, 37.7..59.4 • warehouse −132..−102, −42..−14 • mall 34..66, −52..−16 • mallParking 68..90, −62..−14 • park −72..−34, −62..−32 • autoStand −28..−6, −45..−30 • marketRow −79..9.6, 12.5..29.5 • southRow −79..9.6, −28..−12 • busStand 105..140, −25..−10 • mandi 105.5..143, −62.5..−27.5 • hospital 106..142, 42..68 • school 106..142, 14..38.
- **Signage:** procedural textures + real 3D Devanagari (Hindi) meshes. Hero shop & warehouse signage read "PHONE SHOP SIMULATOR"; house reads "SHARMA NIWAS / Welcome Home".
- **Markers (501 total)** for later gameplay phases: 65 DisplaySlot, 21 Mandi, 20 MallParking, 19 Park, 18 AutoStand, 15 Hospital, 14 Market, 14 School, 14 MainS, 13 MainN, 13 BusStand, 12 each SW/Traffic/SRingN/NRingS, 11 each Shop/SRingS/NRingN, 10 WarehouseRack, 8 ROWH, 7 each Mall/Shanti/Sai/Warehouse/Balaji, plus others.

### User asset integration (final state)

**Trees — 100 / 100 are real 3D oak meshes. Zero PNG/billboard trees.**
The user's oak (`Models/stylized-tree/source/oak 01.fbx`, 182,154 tris) was split into its 29,826 individual leaf cards and 61,251 trunk/branch faces. Each tier keeps a deterministic subset of leaf cards (enlarged around their own centres so the canopy stays full) and a collapse-decimated, loose-vertex-cleaned trunk. Flat-shaded, two materials (`USER_Oak_Leaves` double-sided, `USER_Oak_Trunk`), 5.64 m tall at scale 1.0.

| Tier | Where used | Trees | Leaf keep | Leaf scale | Trunk ratio | Polys | Tris / tree | Verts / tree |
|---|---|---:|---:|---:|---:|---:|---:|---:|
| hero | Park, Bazaar, House zones | 18 | 7.5 % | 2.80 | 0.0180 | 4,445 | 6,685 | 13,621 |
| mid | Main bazaar street corridor | 17 | 4.5 % | 3.10 | 0.0100 | 2,586 | 3,947 | 8,288 |
| small | Apartments / peripheral streets | 59 | 3.0 % | 3.35 | 0.0065 | 1,701 | 2,606 | 5,627 |
| tiny | Mandi / bus stand (far east) | 6 | 2.2 % | 3.60 | 0.0045 | 1,208 | 1,866 | 4,147 |

Totals: 231,579 polys / ~352k tris. No `TREES_BB_*` object, no `TREE_UserOak_Billboard` material, no tree atlas is exported (old files deleted).

**Cars — 40 / 40 from the user's car pack, with all 4 wheels.**
The pack stores wheels as separate `Wheel_*` objects; they are now matched to their body via identical material sets and merged before PCA alignment/scaling/grounding. Result: wheel faces sit at all 4 corners, wheel bottoms at z = 0, bodies lifted to true ride height. 8 body models placed (compact 11, sport 8, suv 6, coupe 5, wagon 5, hatchback 2, minivan 2, sedan 1). 10 models extracted in total (offroad, pickup prepared as spare). Per-car polys: compact 7,257 • coupe 6,022 • hatchback 6,808 • minivan 7,449 • offroad 6,502 • pickup 5,846 • sedan 7,122 • sport 6,268 • suv 7,950 • wagon 6,982. 8 body materials + 7 wheel textures + shared glass + shared optics.

---

## 2. Export files

| File | Size | Notes |
|---|---:|---|
| `Blender/exports/IndianTown.blend` | 60.8 MB | Final scene |
| `Blender/exports/IndianTown.fbx` | 87.6 MB | 2,598 meshes + 501 empties selected (3,099), 126 embedded textures, 184 materials |
| `Blender/exports/IndianTown_meta.json` | 85 KB | Objects, plots, roads, collections, key markers, user asset lists |
| `Blender/exports/IndianTown_markers.json` | 75 KB | All 501 marker name/collection/position |
| `Blender/exports/IndianTown_materials.json` | 86 KB | Material manifest for Unity (baseColor, roughness, metallic, emission, alpha, image, sourcePath) |

Blender totals: 2,582 mesh objects, 765,912 polygons, 1,857,801 verts, 181 materials (meta), 501 markers.

---

## 3. Unity import (URP 17.7, Unity 6000.7.0f1)

Launcher: `Unity/import_town.ps1` → copies FBX + 3 JSONs into `Assets/Town/{Models,Data}` and runs `TownImportSetup.ImportAndSetup` in batch mode.

- **Textures:** 126 copied (`Assets/Town/Textures`), 0 conflicts, 0 skipped; 0 missing images from manifest.
- **Materials:** 184 manifest entries → 184 `Universal Render Pipeline/Lit` materials in `Assets/Town/Materials` (127 textured, 5 transparent incl. `CAR_Glass`/`glass*`, 15 emissive). `USER_Oak_Leaves` is double-sided (Cull Off); `USER_Oak_Trunk` back-face culled. Glass uses transparent queue 3000. All 184 materials remapped to the re-imported FBX; **2818 render slots, 0 null, 0 outside library**.
- **Scene:** `Assets/Scenes/TownPreview.unity` — sky/sun/ambient/main camera, 2,598 renderers, 501 marker empties preserved, all renderers static (`BatchingStatic | OccludeeStatic | ReflectionProbeStatic`).
- **Blender → Unity axis mapping:** detected automatically from `WARE_` bounds → **Unity(x, y, z) = (−x, z, −y)**.
- **Scene bounds:** center (0.0, 11.5, 0.0), size (440.0, 23.3, 320.0).
- **Scene geometry (triangulated):** 1,126,998 tris, 1,960,631 verts. Groups: `WARE_` 117 renderers, `HOUSE_` 179, `SHOP_` 146, `MALL_` 139, `CAR_` 40, `TREE3D_` 100.
- **Quality settings:** Mobile level uses `Mobile_RPAsset` (render scale 0.8, MSAA 1, HDR on, shadow distance 50 m); PC level uses `PC_RPAsset`.

---

## 4. Tests run (all passed)

| Test | Command / log | Result |
|---|---|---|
| Full town rebuild | `build_town.py` → `Blender/exports/build_log.txt` | exit 0, `BUILD_OK total_time=65.2s`, 0 material warnings, 10/10 car bodies joined with 4 wheels each (`unmatched=[]`) |
| Serialized FBX re-import | `_fbx_check.py` → `fbx_check.log` | exit 0: 2,598 meshes, 501 empties; `TREE3D_` 100 / 231,579 polys / 2 mats; `TREES_BB_` **0**; `CAR_` 40 / 278,327 polys / 17 mats; 0 objects without material; 126 images valid; bounds −220..220 / −160..160 / −0.15..23.18 |
| Material manifest | `export_material_manifest.py` → `manifest.log` | exit 0: 184 materials, 127 with image, `missingImages=[]` |
| Unity import + setup | `Unity/import_town.ps1` → `unity_import.log` | exit 0, `TOWN_IMPORT_OK`; 126 textures, 184 materials (7 new wheel materials created), 184 remapped, 2,598 renderers, 2,818 slots audited clean |
| Unity verification renders | 13 cameras in `TownImportSetup.cs` | all 13 written, `nonBlack=100%` (see `Docs/Phase1/unity_import/`) |
| Visual checks | reviewed screenshots | real 3D oak trees everywhere, cars show 4 wheels + rims, signboards readable, no missing/pink materials |

Unity batch-mode logs also contain repeated `Burst compilation ... named pipe` timeout messages — these come from Unity's background Burst compiler server in batch mode and did not affect the import, materials, scene or renders.

---

## 5. Issues fixed during Phase 1

1. **Billboard trees (user rejected)** → removed every PNG/impostor tree; all 100 placements rebuilt as real 3D oak meshes (leaf-card thinning + trunk decimation). Removed atlas texture, bake scripts and material.
2. **Hero trees were solid "broccoli" blobs** (collapse decimate merged leaf cards) → leaf cards are now kept as separate quads and only thinned/enlarged; trunk alone is collapse-decimated with loose-vertex cleanup.
3. **Cars had no wheels** (user reported) → pack's 4 separate wheel objects per car are matched by material signature and merged into the body before normalisation. Verified in `_car_verify.py` (wheel faces at all 4 corners, z min 0.00) and in Unity `unity_parking.png`.
4. **Taxi roof signs floated** → lowered to match the user sedan roof height (1.43 m above ground).
5. **Linked-duplicate material slots broke in FBX** → every tree/car object gets its own mesh datablock (`mesh.copy()`); 0 material-slot warnings.
6. **Ambulance livery floated above the user minivan body** → refitted stripe/roof panel/cross/beacon to minivan height.

---

## 6. Known limitations / notes for next phases

- All 2,598 renderers are currently enabled in `TownPreview` (no per-zone streaming, occlusion bake, or tree LODGroup yet). Static batching is on; scene budget is ~1.13 M tris, so Phase 2 must add low-end optimizations (zone activation, occlusion culling, optional tree LOD groups) as gameplay is added.
- FBX collision meshes are not generated; Phase 2 needs simplified colliders for player/NPC movement.
- Sudden Android build verification (SDK/NDK/OpenJDK paths) has not been done yet — required before the first APK phase.
- No audio, UI, gameplay scripts or APK exist yet (out of Phase 1 scope).

## 7. Evidence / previews

- Unity import screenshots (final, wheels + 3D trees): `Docs/Phase1/unity_import/` — `unity_aerial.png`, `unity_main_street.png`, `unity_hero_shop.png`, `unity_market_row.png`, `unity_house.png`, `unity_warehouse.png`, `unity_mall.png`, `unity_park.png`, `unity_park_street.png`, `unity_parking.png`, `unity_east_side.png`, `unity_north_apts.png`, `unity_south_apts.png`.
- Blender Cycles previews: `Docs/Phase1/blender_previews/`.
- Backup snapshot: `Backups/Phase1_town_complete_2026-12-23/` (Blender scripts zip, Docs zip, Unity setup zip, meta/materials/markers JSONs, logs).
- Rebuild steps: see `Docs/README.md`.

## 8. Next: Phase 2

Phase 1 prerequisite is satisfied; Phase 2 can start: player controller (rigged `Jake.fbx` + touch joystick/camera), colliders, enterable shop/house/warehouse interactions, core shop loop.
