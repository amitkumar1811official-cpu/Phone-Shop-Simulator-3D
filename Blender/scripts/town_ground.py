"""Ground, asphalt roads, paver footpaths, lane markings and zebra crossings."""
from town_config import EW_ROADS, NS_ROADS


def cut_intervals(a0, a1, gaps):
    """Return [a0,a1] minus sorted/unsorted gap intervals."""
    segs = [(a0, a1)]
    for g0, g1 in sorted(gaps):
        new = []
        for s0, s1 in segs:
            if g1 <= s0 or g0 >= s1:
                new.append((s0, s1))
            else:
                if g0 > s0:
                    new.append((s0, g0))
                if g1 < s1:
                    new.append((g1, s1))
        segs = new
    return [(s0, s1) for s0, s1 in segs if s1 - s0 > 0.2]


def build_ground(B):
    # Outer rural earth + inner town ground
    B.box("GROUND_Outer", "grass", (0, 0, -0.10), (440, 320, 0.10))
    B.box("GROUND_OuterDirt", "dirt", (0, 0, -0.06), (330, 230, 0.08))
    B.box("GROUND_TownBase", "dirt", (0, 0, -0.035), (300, 196, 0.05))
    # subtle dry grass verges near outer ring edges
    for sx in (-1, 1):
        B.box("GROUND_Verge", "grass", (sx * 142, 86, -0.02), (16, 8, 0.03))
        B.box("GROUND_Verge", "grass", (sx * 142, -86, -0.02), (16, 8, 0.03))


def build_roads(B):
    # E-W road strips
    for (name, y, w, x0, x1, sw, kind, ztop) in EW_ROADS:
        mat = "asphalt"
        th = 0.05 if kind != "lane" else 0.045
        B.box("ROAD_EW", mat, ((x0 + x1) / 2, y, ztop - th / 2), (x1 - x0, w, th), tile=10.0)
        # subtle worn wheel-track strips
        if kind in ("main", "ring"):
            for off in (-w * 0.22, w * 0.22):
                B.box("ROAD_EW_Wear", "concrete_dark", ((x0 + x1) / 2, y + off, ztop + 0.001), (x1 - x0, 0.55, 0.004), tile=12.0)
    # N-S road strips
    for (name, x, w, y0, y1, sw, kind, ztop) in NS_ROADS:
        B.box("ROAD_NS", "asphalt", (x, (y0 + y1) / 2, ztop - 0.025), (w, y1 - y0, 0.05), tile=10.0)
        for off in (-w * 0.22, w * 0.22):
            B.box("ROAD_NS_Wear", "concrete_dark", (x + off, (y0 + y1) / 2, ztop + 0.001), (0.55, y1 - y0, 0.004), tile=12.0)


def build_sidewalks(B):
    # E-W sidewalks, broken at every N-S road (incl. sidewalk widths)
    ns_centers = [(x, w, sw) for (_, x, w, _, _, sw, _, _) in NS_ROADS]
    for (name, y, w, x0, x1, sw, kind, ztop) in EW_ROADS:
        if sw <= 0.01:
            continue
        gaps = [(cx - (cw / 2 + csw + 0.15), cx + (cw / 2 + csw + 0.15)) for (cx, cw, csw) in ns_centers]
        for side in (-1, 1):
            sy = y + side * (w / 2 + sw / 2)
            for (s0, s1) in cut_intervals(x0, x1, gaps):
                B.box("WALK_Sidewalks_EW", "sidewalk", ((s0 + s1) / 2, sy, 0.09), (s1 - s0, sw, 0.18), tile=2.0)
                # curb stone on the road-facing edge
                cy = y + side * (w / 2 + 0.06)
                B.box("WALK_Curbs", "curb", ((s0 + s1) / 2, cy, 0.105), (s1 - s0, 0.12, 0.21), tile=1.5)
    # N-S sidewalks, broken at every E-W road + the local lanes
    ew_gaps_base = [(y, w, sw) for (_, y, w, _, _, sw, kind, _) in EW_ROADS if kind != "lane"]
    ew_gaps_base += [(35.0, 5.0, 0.85)]  # both local lanes are treated as openings on every N-S footpath
    for (name, x, w, y0, y1, sw, kind, ztop) in NS_ROADS:
        gaps = [(cy - (cw / 2 + csw + 0.15), cy + (cw / 2 + csw + 0.15)) for (cy, cw, csw) in ew_gaps_base]
        for side in (-1, 1):
            sx = x + side * (w / 2 + sw / 2)
            for (s0, s1) in cut_intervals(y0, y1, gaps):
                B.box("WALK_Sidewalks_NS", "sidewalk", (sx, (s0 + s1) / 2, 0.09), (sw, s1 - s0, 0.18), tile=2.0)
                cx = x + side * (w / 2 + 0.06)
                B.box("WALK_Curbs", "curb", (cx, (s0 + s1) / 2, 0.105), (0.12, s1 - s0, 0.21), tile=1.5)
    # Four corner pedestrian refuge pads at main/station & main/market (simple square paver corners)
    for cx in (-88.0, 18.0, 98.0):
        for sx in (-1, 1):
            for sy in (-1, 1):
                B.box("WALK_CornerPads", "sidewalk", (cx + sx * 8.4, sy * 9.3, 0.085), (3.4, 3.0, 0.17), tile=2.0)


def _line_x(B, mat, x0, x1, y, width, top, dash=None, gap=None):
    h = 0.014
    if dash:
        x = x0
        while x + dash <= x1 + 0.01:
            B.box("ROAD_Markings", mat, (x + dash / 2, y, top - h / 2), (dash, width, h))
            x += dash + (gap or dash)
    else:
        B.box("ROAD_Markings", mat, ((x0 + x1) / 2, y, top - h / 2), (x1 - x0, width, h))


def _line_y(B, mat, y0, y1, x, width, top, dash=None, gap=None):
    h = 0.014
    if dash:
        y = y0
        while y + dash <= y1 + 0.01:
            B.box("ROAD_Markings", mat, (x, y + dash / 2, top - h / 2), (width, dash, h))
            y += dash + (gap or dash)
    else:
        B.box("ROAD_Markings", mat, (x, (y0 + y1) / 2, top - h / 2), (width, y1 - y0, h))


def build_markings(B):
    # --- E-W roads ---
    ns_list = [(x, w) for (_, x, w, _, _, _, kind, _) in NS_ROADS]
    for (name, y, w, x0, x1, sw, kind, ztop) in EW_ROADS:
        if kind == "lane":
            continue
        top = 0.046
        gaps = [(cx - (cw / 2 + 2.6), cx + (cw / 2 + 2.6)) for (cx, cw) in ns_list]
        for (s0, s1) in cut_intervals(x0 + 0.4, x1 - 0.4, gaps):
            # edge lines
            for side in (-1, 1):
                _line_x(B, "road_white", s0, s1, y + side * (w / 2 - 0.35), 0.11, top)
            if kind == "main":
                # double yellow centre + dashed lane dividers
                for off in (-0.13, 0.13):
                    _line_x(B, "road_yellow", s0, s1, y + off, 0.10, top)
                for side in (-1, 1):
                    _line_x(B, "road_white", s0, s1, y + side * 3.55, 0.10, top, dash=2.6, gap=3.0)
            elif kind == "ring":
                _line_x(B, "road_white", s0, s1, y, 0.11, top, dash=2.4, gap=2.8)
    # --- N-S roads ---
    ew_for_gap = [(yy, ww) for (_, yy, ww, _, _, _, kind, _) in EW_ROADS if kind != "lane"] + [(35.0, 5.0)]
    for (name, x, w, y0, y1, sw, kind, ztop) in NS_ROADS:
        top = 0.050
        gaps = [(cy - (cw / 2 + 2.6), cy + (cw / 2 + 2.6)) for (cy, cw) in ew_for_gap]
        for (s0, s1) in cut_intervals(y0 + 0.4, y1 - 0.4, gaps):
            for side in (-1, 1):
                _line_y(B, "road_white", s0, s1, x + side * (w / 2 - 0.35), 0.11, top)
            for off in (-0.13, 0.13):
                _line_y(B, "road_yellow", s0, s1, x + off, 0.10, top)
    # --- Zebra crossings on main road at the three signals ---
    crossings = [(-88.0, 6.0), (18.0, 6.0), (98.0, 5.0)]
    for (cx, chalf) in crossings:
        for sgn in (-1, 1):
            zx = cx + sgn * (chalf + 2.9)
            # zebra stripes parallel to traffic; each stripe spans 2.4m in X
            yy = -6.0
            while yy <= 6.0:
                B.box("ROAD_Zebra", "road_white", (zx, yy, 0.045), (2.5, 0.48, 0.014))
                yy += 0.95
            # stop line before intersection
            sx = cx - sgn * (chalf + 1.45)  # approach lanes stop on either side
            B.box("ROAD_StopLines", "road_white", (sx, -sgn * 3.4, 0.045), (0.32, 6.1, 0.014))
    # zebra across secondary roads on both sides of main road
    for (cx, cw) in [(x, w) for (_, x, w, _, _, _, _, _) in NS_ROADS]:
        for sgn in (-1, 1):
            zy = sgn * (7.0 + 2.9)
            xx = cx - (cw / 2 - 0.75)
            while xx <= cx + (cw / 2 - 0.75):
                B.box("ROAD_Zebra", "road_white", (xx, zy, 0.049), (0.48, 2.5, 0.014))
                xx += 0.95
    # speed breaker on the two residential lanes
    for (lx0, lx1) in [(-60.0, -56.5), (50.0, 53.5)]:
        for k in range(3):
            B.box("ROAD_SpeedBreakers", "road_yellow", ((lx0 + lx1) / 2, 35 + (k - 1) * 0.45, 0.036), (lx1 - lx0, 0.22, 0.035))
            B.box("ROAD_SpeedBreakers", "road_black", ((lx0 + lx1) / 2, 35 + (k - 1) * 0.45 + 0.22, 0.036), (lx1 - lx0, 0.22, 0.035))


def parking_bay_lines(B, x0, y0, x1, y1, facing="x", bay_w=2.6, bay_d=5.2, rows=1, mat="road_white"):
    """Paint parking bays in a rectangular lot. facing='x': bays open toward +/-x; bays laid along X."""
    if facing == "x":
        n = int((y1 - y0) / bay_w)
        for i in range(n + 1):
            yy = y0 + i * bay_w
            B.box("ROAD_ParkingLines", mat, (x0 + bay_d / 2, yy, 0.044), (bay_d, 0.10, 0.014))
        B.box("ROAD_ParkingLines", mat, (x0 + bay_d, (y0 + y1) / 2, 0.044), (0.10, y1 - y0, 0.014))
    else:
        n = int((x1 - x0) / bay_w)
        for i in range(n + 1):
            xx = x0 + i * bay_w
            B.box("ROAD_ParkingLines", mat, (xx, y0 + bay_d / 2, 0.044), (0.10, bay_d, 0.014))
        B.box("ROAD_ParkingLines", mat, ((x0 + x1) / 2, y0 + bay_d, 0.044), (x1 - x0, 0.10, 0.014))
