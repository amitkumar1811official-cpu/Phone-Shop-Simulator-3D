"""Low-poly Indian vehicles (parked / static for Phase 1) built from batched primitives."""
import math


def _l2w(x, y, yaw, dx, dy):
    c, s = math.cos(yaw), math.sin(yaw)
    return x + dx * c - dy * s, y + dx * s + dy * c


def lbox(B, chunk, mat, x, y, yaw, dx, dy, dz, size, zbase=0.0, tile=None):
    wx, wy = _l2w(x, y, yaw, dx, dy)
    B.box(chunk, mat, (wx, wy, zbase + dz), size, rot=(0, 0, yaw), tile=tile)


def ltube(B, chunk, mat, x, y, yaw, dx, dy, dz, radius, length, axis="y", sides=10, caps=True, tile=None):
    wx, wy = _l2w(x, y, yaw, dx, dy)
    if axis == "y":
        ax, ay = -math.sin(yaw), math.cos(yaw)
    elif axis == "x":
        ax, ay = math.cos(yaw), math.sin(yaw)
    else:
        ax, ay = 0.0, 0.0
    cz = dz
    if axis == "z":
        B.tube(chunk, mat, (wx, wy, cz - length / 2), (wx, wy, cz + length / 2), radius, sides=sides, caps=caps, tile=tile)
    else:
        B.tube(chunk, mat, (wx - ax * length / 2, wy - ay * length / 2, cz), (wx + ax * length / 2, wy + ay * length / 2, cz),
               radius, sides=sides, caps=caps, tile=tile)


def _wheels(B, chunk, x, y, yaw, L, W, r=0.33, w=0.22, axles=None, hub="steel"):
    axles = axles or [(L * 0.31, 1), (L * 0.31, -1), (-L * 0.31, 1), (-L * 0.31, -1)]
    for dx, side in axles:
        dy = side * (W / 2 - 0.02)
        ltube(B, chunk, "rubber", x, y, yaw, dx, dy, r, r, w, axis="y", sides=14)
        ltube(B, chunk, hub, x, y, yaw, dx, dy + side * (w / 2 + 0.005), r, r * 0.58, 0.025, axis="y", sides=12)
        # wheel arch
        lbox(B, chunk, "darkgrey", x, y, yaw, dx, side * (W / 2 - 0.015), r + 0.02, (r * 2.25, 0.05, 0.12))


def car(B, chunk, x, y, yaw=0.0, color="white", style="sedan", z=0.0, lights_on=False):
    """All passenger cars now use the user-supplied generic passenger car pack.
    Placement is registered here and instantiated by town_user_assets."""
    from town_user_assets import register_car
    register_car(chunk, x, y, yaw=yaw, color=color, style=style, z=z, lights_on=lights_on)


def _procedural_car(B, chunk, x, y, yaw=0.0, color="white", style="sedan", z=0.0, lights_on=False):
    """Legacy procedural car (kept only for reference; no longer called)."""
    if style == "suv":
        L, W, body_h, ground = 4.45, 1.86, 0.78, 0.34
        cab_dx, cab_len, cab_h = -0.28, 2.55, 0.62
        wheel_r = 0.38
    elif style == "hatch":
        L, W, body_h, ground = 3.62, 1.64, 0.64, 0.30
        cab_dx, cab_len, cab_h = -0.22, 1.95, 0.55
        wheel_r = 0.31
    elif style == "van":
        L, W, body_h, ground = 4.2, 1.78, 0.85, 0.34
        cab_dx, cab_len, cab_h = -0.25, 2.85, 0.78
        wheel_r = 0.35
    else:
        L, W, body_h, ground = 4.36, 1.74, 0.62, 0.30
        cab_dx, cab_len, cab_h = -0.24, 1.95, 0.56
        wheel_r = 0.32
    body_z = ground + body_h / 2 + z
    # main lower body
    B.box(chunk, color, (*_l2w(x, y, yaw, 0, 0), body_z), (L, W, body_h), rot=(0, 0, yaw))
    # hood / nose slope (front) and boot (rear) shoulder
    if style == "sedan":
        B.box(chunk, color, (*_l2w(x, y, yaw, L * 0.34, 0), body_z + body_h / 2 + 0.05), (L * 0.30, W * 0.94, 0.10), rot=(0, 0, yaw))
    # cabin
    cab_z = ground + body_h + cab_h / 2 + z - 0.03
    cx, cy = _l2w(x, y, yaw, cab_dx, 0)
    B.box(chunk, color, (cx, cy, cab_z), (cab_len, W * 0.88, cab_h), rot=(0, 0, yaw))
    # roof slightly narrower
    roof_l = cab_len * (0.78 if style != "van" else 0.92)
    B.box(chunk, color, (*_l2w(x, y, yaw, cab_dx - (0.06 if style != "van" else 0.0), 0), cab_z + cab_h / 2 + 0.035),
          (roof_l, W * 0.82, 0.09), rot=(0, 0, yaw))
    # side windows (dark glass strips on both sides)
    win_z = cab_z + cab_h * 0.08
    for side in (-1, 1):
        lbox(B, chunk, "glass_dark", x, y, yaw, cab_dx - 0.05, side * (W * 0.44 + 0.012), win_z,
             (cab_len * 0.78, 0.03, cab_h * 0.60))
        # B pillar
        lbox(B, chunk, color, x, y, yaw, cab_dx - 0.02, side * (W * 0.445 + 0.018), win_z,
             (0.08, 0.035, cab_h * 0.62))
        # door handle
        lbox(B, chunk, "chrome", x, y, yaw, cab_dx + cab_len * 0.2, side * (W / 2 + 0.015), body_z + body_h * 0.22,
             (0.16, 0.03, 0.035))
    # windshield & rear glass
    wsx, wsy = _l2w(x, y, yaw, cab_dx + cab_len / 2 * 0.90, 0)
    lbox(B, chunk, "glass_dark", x, y, yaw, cab_dx + cab_len / 2 + 0.012, 0, win_z,
         (0.035, W * 0.78, cab_h * 0.58))
    lbox(B, chunk, "glass_dark", x, y, yaw, cab_dx - cab_len / 2 - 0.012, 0, win_z,
         (0.035, W * 0.76, cab_h * 0.54))
    # bumpers
    for f in (-1, 1):
        lbox(B, chunk, "darkgrey", x, y, yaw, f * (L / 2 + 0.03), 0, z + ground + 0.10, (0.14, W * 0.96, 0.20))
        lbox(B, chunk, "white", x, y, yaw, f * (L / 2 + 0.105), 0, z + ground + 0.12, (0.02, 0.42, 0.11))
    # grille
    lbox(B, chunk, "darkgrey", x, y, yaw, L / 2 + 0.012, 0, z + ground + body_h * 0.62, (0.035, W * 0.52, body_h * 0.28))
    # headlights and tail lights
    hl_mat = "emit_headlight" if lights_on else "cream"
    for side in (-1, 1):
        lbox(B, chunk, hl_mat, x, y, yaw, L / 2 + 0.02, side * W * 0.36, z + ground + body_h * 0.66, (0.05, W * 0.20, 0.15))
        lbox(B, chunk, "emit_taillight", x, y, yaw, -L / 2 - 0.02, side * W * 0.36, z + ground + body_h * 0.68, (0.05, W * 0.20, 0.14))
        # mirrors
        lbox(B, chunk, color, x, y, yaw, cab_dx + cab_len * 0.44, side * (W / 2 + 0.10), win_z + 0.02, (0.16, 0.16, 0.10))
    # wheels
    _wheels(B, chunk, x, y, yaw, L, W, r=wheel_r, w=0.22, hub="steel")
    if style == "suv":
        for side in (-1, 1):
            lbox(B, chunk, "metal_dark", x, y, yaw, cab_dx, side * (W * 0.34), z + ground + body_h + cab_h + 0.09, (cab_len * 0.7, 0.05, 0.05))


def bus(B, chunk, x, y, yaw=0.0, color="yellow", accent="black", z=0.0, kind="school"):
    L, W, H = 10.2, 2.5, 2.85
    floor = z + 0.55
    B.box(chunk, color, (x, y, floor + H / 2), (L, W, H), rot=(0, 0, yaw))
    B.box(chunk, accent, (x, y, floor + 0.52), (L + 0.04, W + 0.04, 0.16), rot=(0, 0, yaw))
    B.box(chunk, accent, (x, y, floor + H - 0.22), (L + 0.04, W + 0.04, 0.16), rot=(0, 0, yaw))
    # roof
    B.box(chunk, color, (*_l2w(x, y, yaw, 0, 0), floor + H + 0.08), (L * 0.98, W * 0.92, 0.16), rot=(0, 0, yaw))
    # windows both sides
    nwin = 7
    for side in (-1, 1):
        for i in range(nwin):
            dx = -L * 0.40 + i * (L * 0.78 / (nwin - 1))
            lbox(B, chunk, "glass_dark", x, y, yaw, dx, side * (W / 2 + 0.015), floor + H * 0.62, (L * 0.075, 0.035, H * 0.36))
        # side stripe / text plate
        lbox(B, chunk, accent, x, y, yaw, 0, side * (W / 2 + 0.02), floor + 0.92, (L * 0.86, 0.03, 0.10))
    # windshield front (+X), rear (-X)
    lbox(B, chunk, "glass_dark", x, y, yaw, L / 2 + 0.012, 0, floor + H * 0.63, (0.035, W * 0.84, H * 0.34))
    lbox(B, chunk, "glass_dark", x, y, yaw, -L / 2 - 0.012, 0, floor + H * 0.63, (0.035, W * 0.84, H * 0.34))
    # front grille + lights
    lbox(B, chunk, "darkgrey", x, y, yaw, L / 2 + 0.02, 0, floor + 0.45, (0.05, W * 0.62, 0.24))
    for side in (-1, 1):
        lbox(B, chunk, "emit_headlight", x, y, yaw, L / 2 + 0.02, side * W * 0.36, floor + 0.42, (0.05, W * 0.16, 0.16))
        lbox(B, chunk, "emit_taillight", x, y, yaw, -L / 2 - 0.02, side * W * 0.36, floor + 0.50, (0.05, W * 0.14, 0.20))
    # route board above windshield
    lbox(B, chunk, "black" if kind == "school" else "navy", x, y, yaw, L / 2 + 0.03, 0, floor + H - 0.12, (0.035, W * 0.62, 0.30))
    # bumpers
    for f in (-1, 1):
        lbox(B, chunk, "darkgrey", x, y, yaw, f * (L / 2 + 0.06), 0, floor - 0.16, (0.16, W * 0.98, 0.22))
    # 6 wheels (front axle, rear dual axle)
    axles = []
    for dx in (L * 0.33, -L * 0.24, -L * 0.36):
        axles += [(dx, 1), (dx, -1)]
    _wheels(B, chunk, x, y, yaw, L, W + 0.10, r=0.48, w=0.30, axles=axles, hub="white")
    if kind == "school":
        # flashing warning lights + stop arm hint
        for side in (-1, 1):
            lbox(B, chunk, "emit_red", x, y, yaw, L / 2 + 0.03, side * W * 0.30, floor + H - 0.46, (0.05, 0.14, 0.12))
            lbox(B, chunk, "emit_orange", x, y, yaw, L / 2 + 0.03, side * W * 0.42, floor + H - 0.46, (0.05, 0.14, 0.12))


def truck(B, chunk, x, y, yaw=0.0, cab_color="orange", box_color="white", z=0.0):
    L, W = 7.2, 2.4
    # chassis rail
    B.box(chunk, "darkgrey", (x, y, z + 0.72), (L * 0.94, W * 0.62, 0.22), rot=(0, 0, yaw))
    # cab at front +X
    cab_len = 1.9
    cab_dx = L / 2 - cab_len / 2 - 0.05
    cwx, cwy = _l2w(x, y, yaw, cab_dx, 0)
    B.box(chunk, cab_color, (cwx, cwy, z + 1.72), (cab_len, W * 0.92, 1.85), rot=(0, 0, yaw))
    B.box(chunk, cab_color, (cwx, cwy, z + 2.68), (cab_len * 0.88, W * 0.82, 0.10), rot=(0, 0, yaw))
    lbox(B, chunk, "glass_dark", x, y, yaw, L / 2 - 0.04, 0, z + 2.03, (0.04, W * 0.78, 0.70))
    for side in (-1, 1):
        lbox(B, chunk, "glass_dark", x, y, yaw, cab_dx + 0.18, side * (W * 0.46 + 0.012), z + 2.05, (0.85, 0.035, 0.62))
    # cargo box
    cargo_len = 4.9
    cargo_dx = -L / 2 + cargo_len / 2 + 0.05
    gwx, gwy = _l2w(x, y, yaw, cargo_dx, 0)
    B.box(chunk, box_color, (gwx, gwy, z + 2.22), (cargo_len, W, 2.5), rot=(0, 0, yaw))
    # cargo ribs
    for i in range(6):
        dx = cargo_dx - cargo_len / 2 + 0.25 + i * (cargo_len - 0.5) / 5
        for side in (-1, 1):
            lbox(B, chunk, "metal_steel", x, y, yaw, dx, side * (W / 2 + 0.015), z + 2.22, (0.07, 0.035, 2.42))
    # roof cap
    B.box(chunk, "metal_steel", (gwx, gwy, z + 3.50), (cargo_len + 0.05, W + 0.05, 0.08), rot=(0, 0, yaw))
    # front bumper, grille, lights
    lbox(B, chunk, "darkgrey", x, y, yaw, L / 2 + 0.04, 0, z + 0.86, (0.18, W * 0.96, 0.30))
    lbox(B, chunk, "darkgrey", x, y, yaw, L / 2 + 0.015, 0, z + 1.55, (0.05, W * 0.55, 0.48))
    for side in (-1, 1):
        lbox(B, chunk, "emit_headlight", x, y, yaw, L / 2 + 0.02, side * W * 0.35, z + 1.08, (0.05, W * 0.16, 0.18))
        lbox(B, chunk, "emit_taillight", x, y, yaw, -L / 2 - 0.015, side * W * 0.32, z + 1.25, (0.05, 0.22, 0.16))
    # mudflaps & fuel tank
    lbox(B, chunk, "metal_steel", x, y, yaw, 0.35, -W * 0.37, z + 0.95, (1.25, 0.55, 0.55))
    axles = []
    for dx in (L * 0.31, -L * 0.14, -L * 0.33):
        axles += [(dx, 1), (dx, -1)]
    _wheels(B, chunk, x, y, yaw, L, W + 0.06, r=0.48, w=0.32, axles=axles, hub="steel")


def auto_rickshaw(B, chunk, x, y, yaw=0.0, body="yellow", canopy="green", z=0.0):
    """Indian three-wheeler auto rickshaw, front toward local +X."""
    # floor & lower tub
    lbox(B, chunk, "darkgrey", x, y, yaw, -0.05, 0, z + 0.34, (2.25, 1.28, 0.16))
    lbox(B, chunk, body, x, y, yaw, -0.35, 0, z + 0.70, (1.72, 1.32, 0.62))
    # rear engine cover hump
    lbox(B, chunk, "darkgrey", x, y, yaw, -1.08, 0, z + 0.86, (0.25, 0.9, 0.46))
    # front nose (yellow)
    lbox(B, chunk, body, x, y, yaw, 0.76, 0, z + 0.65, (0.85, 0.86, 0.58))
    lbox(B, chunk, body, x, y, yaw, 1.16, 0, z + 0.82, (0.20, 0.62, 0.34))
    # front mudguard & wheel
    lbox(B, chunk, "darkgrey", x, y, yaw, 1.16, 0, z + 0.55, (0.62, 0.20, 0.08))
    ltube(B, chunk, "rubber", x, y, yaw, 1.12, 0, z + 0.28, 0.28, 0.15, axis="y", sides=14)
    ltube(B, chunk, "steel", x, y, yaw, 1.12, 0.08, z + 0.28, 0.16, 0.025, axis="y", sides=10)
    # rear two wheels
    for side in (-1, 1):
        ltube(B, chunk, "rubber", x, y, yaw, -0.72, side * 0.64, z + 0.28, 0.28, 0.16, axis="y", sides=14)
        ltube(B, chunk, "steel", x, y, yaw, -0.72, side * 0.725, z + 0.28, 0.16, 0.025, axis="y", sides=10)
        lbox(B, chunk, body, x, y, yaw, -0.72, side * 0.68, z + 0.58, (0.72, 0.10, 0.10))
    # canopy roof: curved with stacked boxes + side rail
    lbox(B, chunk, canopy, x, y, yaw, -0.18, 0, z + 1.62, (2.15, 1.30, 0.12))
    lbox(B, chunk, canopy, x, y, yaw, -0.18, 0, z + 1.72, (1.75, 1.06, 0.10))
    lbox(B, chunk, body, x, y, yaw, -0.10, 0, z + 1.80, (1.2, 0.75, 0.07))
    # pillars
    for dx in (-1.05, 0.62):
        for side in (-1, 1):
            lbox(B, chunk, canopy, x, y, yaw, dx, side * 0.62, z + 1.28, (0.08, 0.08, 0.72))
    # side rails
    for side in (-1, 1):
        lbox(B, chunk, canopy, x, y, yaw, -0.22, side * 0.64, z + 0.92, (1.72, 0.05, 0.05))
    # windshield
    lbox(B, chunk, "glass", x, y, yaw, 0.74, 0, z + 1.37, (0.035, 1.08, 0.55))
    lbox(B, chunk, "metal_dark", x, y, yaw, 0.74, 0, z + 1.65, (0.06, 1.14, 0.05))
    # seats (driver + rear bench)
    lbox(B, chunk, "maroon", x, y, yaw, 0.28, 0, z + 0.82, (0.48, 0.95, 0.16))
    lbox(B, chunk, "maroon", x, y, yaw, 0.02, 0, z + 1.16, (0.12, 0.95, 0.55))
    lbox(B, chunk, "maroon", x, y, yaw, -0.68, 0, z + 0.82, (0.62, 1.08, 0.16))
    lbox(B, chunk, "maroon", x, y, yaw, -0.98, 0, z + 1.17, (0.14, 1.08, 0.55))
    # backrest top & rear panel
    lbox(B, chunk, body, x, y, yaw, -1.16, 0, z + 0.75, (0.12, 1.24, 0.8))
    # handlebar & headlamp
    ltube(B, chunk, "metal_dark", x, y, yaw, 0.74, 0, z + 1.14, 0.035, 1.02, axis="y", sides=8)
    for side in (-1, 1):
        lbox(B, chunk, "rubber", x, y, yaw, 0.74, side * 0.46, z + 1.14, (0.07, 0.16, 0.07))
        lbox(B, chunk, "chrome", x, y, yaw, 0.64, side * 0.42, z + 1.14, (0.02, 0.02, 0.24))
        lbox(B, chunk, "emit_orange", x, y, yaw, 1.05, side * 0.30, z + 0.92, (0.06, 0.10, 0.10))
    lbox(B, chunk, "chrome", x, y, yaw, 1.25, 0, z + 0.86, (0.10, 0.22, 0.24))
    lbox(B, chunk, "emit_headlight", x, y, yaw, 1.305, 0, z + 0.86, (0.02, 0.16, 0.18))
    lbox(B, chunk, "white", x, y, yaw, 1.26, 0, z + 0.50, (0.03, 0.38, 0.13))
    lbox(B, chunk, "yellow", x, y, yaw, -1.235, 0, z + 0.48, (0.03, 0.42, 0.14))


def motorbike(B, chunk, x, y, yaw=0.0, color="red", z=0.0):
    """Simple parked motorcycle/scooter, front along local +X."""
    for dx in (0.68, -0.68):
        ltube(B, chunk, "rubber", x, y, yaw, dx, 0, z + 0.31, 0.31, 0.11, axis="y", sides=14)
        ltube(B, chunk, "steel", x, y, yaw, dx, 0, z + 0.31, 0.17, 0.12, axis="y", sides=10)
        lbox(B, chunk, "metal_dark", x, y, yaw, dx, 0, z + 0.66, (0.72, 0.06, 0.05))
    # frame
    lbox(B, chunk, "metal_dark", x, y, yaw, 0.0, 0, z + 0.56, (1.18, 0.08, 0.08))
    lbox(B, chunk, color, x, y, yaw, 0.0, 0, z + 0.78, (0.66, 0.30, 0.34))
    lbox(B, chunk, color, x, y, yaw, 0.48, 0, z + 0.84, (0.36, 0.36, 0.34))
    # seat & tail
    lbox(B, chunk, "black", x, y, yaw, -0.32, 0, z + 0.94, (0.68, 0.28, 0.11))
    lbox(B, chunk, "emit_taillight", x, y, yaw, -0.76, 0, z + 0.90, (0.05, 0.16, 0.10))
    # front fork + handlebar + headlamp
    for side in (-1, 1):
        lbox(B, chunk, "steel", x, y, yaw, 0.64, side * 0.08, z + 0.64, (0.06, 0.05, 0.74))
        lbox(B, chunk, "rubber", x, y, yaw, 0.56, side * 0.34, z + 1.06, (0.06, 0.12, 0.06))
    ltube(B, chunk, "metal_dark", x, y, yaw, 0.60, 0, z + 1.07, 0.025, 0.66, axis="y", sides=8)
    lbox(B, chunk, "chrome", x, y, yaw, 0.76, 0, z + 0.93, (0.10, 0.20, 0.20))
    lbox(B, chunk, "emit_headlight", x, y, yaw, 0.815, 0, z + 0.93, (0.025, 0.15, 0.15))
    # exhaust
    ltube(B, chunk, "chrome", x, y, yaw, -0.42, 0.20, z + 0.42, 0.05, 0.9, axis="x", sides=8)
