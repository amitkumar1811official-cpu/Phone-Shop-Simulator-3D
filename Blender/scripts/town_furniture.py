"""Interior furniture builders shared by the hero shop, house and warehouse."""
import math
from town_lib import add_marker
from town_vehicle import _l2w, lbox


def lb(B, chunk, mat, x, y, z, yaw, dx, dy, dz, size, tile=None):
    """Local box: dz is centre height relative to base z (z passed as zbase)."""
    lbox(B, chunk, mat, x, y, yaw, dx, dy, dz, size, zbase=z, tile=tile)


def shelf_unit(B, chunk, x, y, z=0.0, yaw=0.0, w=1.8, d=0.40, h=2.25, levels=4,
               mat="wood_light", back_mat="wood_dark", accent="wood_dark", led=True):
    """Display / storage shelf. Front faces local -Y (south when yaw=0)."""
    lb(B, chunk, back_mat, x, y, z, yaw, 0, d / 2 - 0.025, h / 2, (w, 0.05, h))
    for sx in (-1, 1):
        lb(B, chunk, mat, x, y, z, yaw, sx * (w / 2 - 0.028), 0, h / 2, (0.055, d, h))
    lb(B, chunk, accent, x, y, z, yaw, 0, 0, 0.06, (w, d, 0.12))
    lb(B, chunk, mat, x, y, z, yaw, 0, 0, h - 0.035, (w, d, 0.07))
    for i in range(1, levels + 1):
        zz = 0.12 + i * (h - 0.18) / (levels + 1)
        lb(B, chunk, mat, x, y, z, yaw, 0, -0.015, zz, (w - 0.08, d - 0.04, 0.05))
        if led:
            lb(B, chunk, "emit_cool", x, y, z, yaw, 0, -d / 2 + 0.10, zz - 0.045, (w - 0.22, 0.035, 0.022))
    # slim price rail at each shelf edge
    for i in range(1, levels + 1):
        zz = 0.12 + i * (h - 0.18) / (levels + 1)
        lb(B, chunk, "white", x, y, z, yaw, 0, -d / 2 + 0.012, zz + 0.012, (w - 0.1, 0.018, 0.055))


def glass_counter(B, chunk, x, y, z=0.0, yaw=0.0, L=3.0, depth=0.72, base_h=0.62, glass_h=0.52,
                  body="wood_dark", front_panel="plaster_cream", top="concrete", frame="chrome"):
    """Glass-top display counter. Local X = length, front = local -Y."""
    lb(B, chunk, "black", x, y, z, yaw, 0, 0, 0.05, (L - 0.08, depth - 0.08, 0.10))
    lb(B, chunk, body, x, y, z, yaw, 0, 0, base_h / 2, (L, depth, base_h))
    # front decorative panel + kick rail
    lb(B, chunk, front_panel, x, y, z, yaw, 0, -depth / 2 - 0.012, base_h * 0.56, (L - 0.24, 0.025, base_h * 0.62))
    lb(B, chunk, "gold", x, y, z, yaw, 0, -depth / 2 - 0.03, base_h * 0.88, (L - 0.18, 0.02, 0.035))
    # counter top slab (base of display cavity)
    lb(B, chunk, top, x, y, z, yaw, 0, 0, base_h + 0.02, (L + 0.08, depth + 0.08, 0.045))
    zc = base_h + 0.045
    # glass hood: top, end panels, sliding front, shelf
    lb(B, chunk, "glass", x, y, z, yaw, 0, 0, zc + glass_h, (L - 0.02, depth - 0.02, 0.025))
    lb(B, chunk, "glass", x, y, z, yaw, 0, -depth / 2 + 0.012, zc + glass_h / 2, (L - 0.04, 0.018, glass_h))
    lb(B, chunk, "glass", x, y, z, yaw, 0, depth / 2 - 0.015, zc + glass_h / 2, (L - 0.04, 0.018, glass_h))
    for sx in (-1, 1):
        lb(B, chunk, "glass", x, y, z, yaw, sx * (L / 2 - 0.015), 0, zc + glass_h / 2, (0.02, depth - 0.04, glass_h))
        for sy in (-1, 1):
            lb(B, chunk, frame, x, y, z, yaw, sx * (L / 2 - 0.022), sy * (depth / 2 - 0.022), zc + glass_h / 2,
               (0.045, 0.045, glass_h + 0.03))
    # rails
    for sy in (-1, 1):
        lb(B, chunk, frame, x, y, z, yaw, 0, sy * (depth / 2 - 0.01), zc + glass_h, (L, 0.045, 0.045))
        lb(B, chunk, frame, x, y, z, yaw, 0, sy * (depth / 2 - 0.01), zc + 0.02, (L, 0.045, 0.035))
    for sx in (-1, 0, 1):
        if sx == 0:
            lb(B, chunk, frame, x, y, z, yaw, 0, -depth / 2 + 0.012, zc + glass_h, (0.035, 0.04, 0.04))
        else:
            lb(B, chunk, frame, x, y, z, yaw, sx * (L / 2 - 0.015), 0, zc + glass_h, (0.045, depth, 0.04))
    # middle glass shelf
    lb(B, chunk, "glass", x, y, z, yaw, 0, 0, zc + glass_h * 0.48, (L - 0.10, depth - 0.14, 0.02))
    # small LED dots
    for i in range(max(2, int(L / 1.0))):
        dx = -L / 2 + (i + 0.5) * L / max(2, int(L / 1.0))
        lb(B, chunk, "emit_white", x, y, z, yaw, dx, -depth / 2 + 0.08, zc + glass_h - 0.035, (0.38, 0.035, 0.018))


def display_table(B, chunk, x, y, z=0.0, yaw=0.0, L=2.4, d=1.1, h=0.86, body="wood_light", top="glass"):
    """Centre island display table with lower shelf and top glass surface."""
    lb(B, chunk, body, x, y, z, yaw, 0, 0, (h - 0.06) / 2, (L, d, h - 0.12))
    lb(B, chunk, top, x, y, z, yaw, 0, 0, h - 0.02, (L + 0.08, d + 0.08, 0.045))
    lb(B, chunk, "metal_steel", x, y, z, yaw, 0, 0, 0.05, (L - 0.12, d - 0.12, 0.08))
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, -d / 2 - 0.012, h * 0.50, (L - 0.2, 0.025, h * 0.55))
    lb(B, chunk, "emit_cool", x, y, z, yaw, 0, 0, h - 0.10, (L - 0.25, 0.06, 0.02))
    # acrylic stands along the top (phones will be placed at runtime by Unity)
    n = max(2, int(L / 0.55))
    for i in range(n):
        dx = -L / 2 + 0.32 + i * (L - 0.64) / max(1, n - 1)
        lb(B, chunk, "glass", x, y, z, yaw, dx, 0.05, h + 0.085, (0.14, 0.10, 0.17))
        lb(B, chunk, "white", x, y, z, yaw, dx, -0.02, h + 0.055, (0.24, 0.16, 0.022))
        lb(B, chunk, "glass", x, y, z, yaw, dx, -0.085, h + 0.12, (0.12, 0.02, 0.14))


def cash_register(B, chunk, x, y, z=0.0, yaw=0.0):
    """Billing computer / cash register + receipt printer. Front toward local -Y (staff sits on +Y? visual only)."""
    lb(B, chunk, "darkgrey", x, y, z, yaw, 0, 0, 0.07, (0.52, 0.46, 0.14))
    lb(B, chunk, "lightgrey", x, y, z, yaw, 0, -0.005, 0.155, (0.48, 0.42, 0.035))
    # keypad grid
    for r in range(3):
        for c in range(5):
            lb(B, chunk, "white" if (r + c) % 4 else "orange", x, y, z, yaw, -0.16 + c * 0.065, -0.10 + r * 0.055, 0.182,
               (0.045, 0.038, 0.025))
    # touchscreen on stand, tilted slightly is approximated flat
    lb(B, chunk, "darkgrey", x, y, z, yaw, 0.08, 0.06, 0.27, (0.06, 0.06, 0.20))
    lb(B, chunk, "black", x, y, z, yaw, 0.08, 0.04, 0.44, (0.44, 0.055, 0.28))
    lb(B, chunk, "emit_screen", x, y, z, yaw, 0.08, 0.008, 0.44, (0.38, 0.02, 0.22))
    # cash drawer & receipt printer
    lb(B, chunk, "darkgrey", x, y, z, yaw, 0.0, -0.275, 0.115, (0.48, 0.12, 0.12))
    lb(B, chunk, "black", x, y, z, yaw, -0.43, -0.04, 0.14, (0.26, 0.30, 0.18))
    lb(B, chunk, "white", x, y, z, yaw, -0.43, -0.10, 0.25, (0.20, 0.02, 0.16))
    lb(B, chunk, "emit_green", x, y, z, yaw, -0.50, -0.195, 0.18, (0.04, 0.02, 0.03))


def computer_desk_set(B, chunk, x, y, z=0.0, yaw=0.0, marker=None, screens=1, tower=True):
    """Desk with monitor(s), keyboard, mouse and CPU tower. User sits at local -Y."""
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, 0, 0.76, (1.75, 0.82, 0.065))
    lb(B, chunk, "wood", x, y, z, yaw, 0, -0.37, 0.72, (1.55, 0.03, 0.035))
    for sx in (-1, 1):
        for sy in (-1, 1):
            lb(B, chunk, "metal_dark", x, y, z, yaw, sx * 0.80, sy * 0.32, 0.365, (0.07, 0.07, 0.73))
    # drawer unit
    lb(B, chunk, "wood_light", x, y, z, yaw, 0.53, 0.05, 0.42, (0.48, 0.62, 0.50))
    for i in range(3):
        lb(B, chunk, "chrome", x, y, z, yaw, 0.53, -0.275, 0.28 + i * 0.15, (0.22, 0.025, 0.035))
    # monitors
    xs = [-0.36, 0.36] if screens > 1 else [0.0]
    for i, dx in enumerate(xs):
        lb(B, chunk, "darkgrey", x, y, z, yaw, dx, 0.27, 0.795, (0.32, 0.22, 0.025))
        lb(B, chunk, "black", x, y, z, yaw, dx, 0.28, 0.96, (0.07, 0.06, 0.32))
        if i == 0:
            lb(B, chunk, "black", x, y, z, yaw, dx, 0.20, 1.24, (0.78, 0.06, 0.47))
            lb(B, chunk, "emit_screen", x, y, z, yaw, dx, 0.166, 1.24, (0.71, 0.02, 0.40))
            lb(B, chunk, "emit_cool", x, y, z, yaw, dx, 0.167, 1.0, (0.20, 0.022, 0.035))
        else:
            lb(B, chunk, "black", x, y, z, yaw, dx, 0.20, 1.22, (0.68, 0.06, 0.41))
            lb(B, chunk, "emit_screen", x, y, z, yaw, dx, 0.166, 1.22, (0.61, 0.02, 0.34))
    # keyboard, mouse, mouse pad, desk lamp, mug, papers
    lb(B, chunk, "darkgrey", x, y, z, yaw, -0.02, -0.13, 0.805, (0.48, 0.16, 0.025))
    for r in range(3):
        lb(B, chunk, "white", x, y, z, yaw, -0.02, -0.13 + (r - 1) * 0.04 + 0.01, 0.822, (0.40, 0.015, 0.012))
    lb(B, chunk, "black", x, y, z, yaw, 0.40, -0.12, 0.802, (0.20, 0.24, 0.008))
    lb(B, chunk, "darkgrey", x, y, z, yaw, 0.40, -0.12, 0.825, (0.065, 0.105, 0.035))
    if tower:
        lb(B, chunk, "darkgrey", x, y, z, yaw, 0.72, 0.12, 0.31, (0.22, 0.46, 0.48))
        lb(B, chunk, "emit_blue", x, y, z, yaw, 0.72, -0.115, 0.42, (0.12, 0.015, 0.035))
        lb(B, chunk, "black", x, y, z, yaw, 0.72, -0.115, 0.25, (0.17, 0.02, 0.06))
    # papers
    lb(B, chunk, "white", x, y, z, yaw, -0.60, -0.10, 0.798, (0.22, 0.30, 0.008))
    lb(B, chunk, "white", x, y, z, yaw, -0.58, -0.06, 0.806, (0.22, 0.30, 0.008), tile=None)
    if marker:
        wx, wy = _l2w(x, y, yaw, 0.0, -0.10)
        add_marker(marker, (wx, wy, z + 1.15), size=0.45, display="CUBE")


def sofa(B, chunk, x, y, z=0.0, yaw=0.0, w=2.35, mat="fabric_teal", cushions=True):
    """3-seater sofa, seat faces local -Y."""
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, 0, 0.18, (w - 0.16, 0.72, 0.22))
    for sx in (-1, 1):
        for sy in (-1, 1):
            lb(B, chunk, "darkbrown", x, y, z, yaw, sx * (w / 2 - 0.14), sy * 0.34, 0.06, (0.10, 0.10, 0.12))
    lb(B, chunk, mat, x, y, z, yaw, 0, 0, 0.34, (w, 0.92, 0.30))
    # seat cushions
    for sx in (-1, 1):
        lb(B, chunk, mat, x, y, z, yaw, sx * (w / 4 - 0.04), -0.08, 0.53, (w / 2 - 0.10, 0.70, 0.17))
    # backrest & cushions
    lb(B, chunk, mat, x, y, z, yaw, 0, 0.38, 0.80, (w, 0.22, 0.78))
    for sx in (-1, 1):
        lb(B, chunk, "fabric_beige" if cushions else mat, x, y, z, yaw, sx * (w / 4 - 0.04), 0.25, 0.82, (w / 2 - 0.13, 0.16, 0.45))
    # armrests
    for sx in (-1, 1):
        lb(B, chunk, mat, x, y, z, yaw, sx * (w / 2 - 0.10), 0, 0.62, (0.22, 0.94, 0.56))
        lb(B, chunk, mat, x, y, z, yaw, sx * (w / 2 - 0.10), -0.04, 0.91, (0.25, 0.94, 0.08))


def tv_unit(B, chunk, x, y, z=0.0, yaw=0.0, w=2.0):
    """TV cabinet + wall-style TV. Screen faces local -Y."""
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, 0, 0.28, (w, 0.45, 0.50))
    lb(B, chunk, "wood_light", x, y, z, yaw, 0, -0.228, 0.28, (w - 0.12, 0.02, 0.38))
    for sx in (-1, 1):
        lb(B, chunk, "chrome", x, y, z, yaw, sx * (w / 2 - 0.25), -0.245, 0.30, (0.18, 0.02, 0.025))
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, 0, 0.55, (w + 0.08, 0.50, 0.045))
    # TV on cabinet
    lb(B, chunk, "black", x, y, z, yaw, 0, 0.05, 0.86, (0.32, 0.22, 0.05))
    lb(B, chunk, "black", x, y, z, yaw, 0, 0.07, 1.06, (0.10, 0.08, 0.32))
    lb(B, chunk, "black", x, y, z, yaw, 0, 0.05, 1.45, (1.62, 0.07, 0.92))
    lb(B, chunk, "emit_screen", x, y, z, yaw, 0, 0.01, 1.45, (1.52, 0.02, 0.82))
    # soundbar & setup box
    lb(B, chunk, "darkgrey", x, y, z, yaw, 0, -0.08, 0.62, (0.95, 0.11, 0.075))
    lb(B, chunk, "black", x, y, z, yaw, 0.62, -0.04, 0.62, (0.28, 0.24, 0.08))
    lb(B, chunk, "emit_green", x, y, z, yaw, 0.62, -0.165, 0.635, (0.05, 0.012, 0.025))


def bed(B, chunk, x, y, z=0.0, yaw=0.0, mat_sheet="fabric_beige", mat_blanket="fabric_teal", w=1.72, L=2.12):
    """Double bed. Headboard at local -X, sleeper lies along local X."""
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, 0, 0.20, (L, w, 0.30))
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, 0, 0.06, (L - 0.25, w - 0.25, 0.12))
    # headboard
    lb(B, chunk, "wood", x, y, z, yaw, -L / 2 - 0.02, 0, 0.65, (0.14, w + 0.12, 1.16))
    lb(B, chunk, "fabric_beige", x, y, z, yaw, -L / 2 + 0.06, 0, 0.74, (0.07, w - 0.16, 0.72))
    # mattress
    lb(B, chunk, mat_sheet, x, y, z, yaw, 0.02, 0, 0.49, (L - 0.10, w - 0.10, 0.28))
    # blanket (lower 2/3)
    lb(B, chunk, mat_blanket, x, y, z, yaw, 0.32, 0, 0.645, (L * 0.68, w - 0.06, 0.07))
    lb(B, chunk, "fabric_beige", x, y, z, yaw, -L * 0.10, 0, 0.655, (0.28, w - 0.05, 0.055))
    # pillows
    for sy in (-1, 1):
        lb(B, chunk, "white", x, y, z, yaw, -L / 2 + 0.42, sy * (w / 4 - 0.02), 0.71, (0.48, 0.65, 0.15))
    # footboard
    lb(B, chunk, "wood_dark", x, y, z, yaw, L / 2 + 0.02, 0, 0.42, (0.10, w + 0.06, 0.64))


def wardrobe(B, chunk, x, y, z=0.0, yaw=0.0, w=2.0, h=2.25, d=0.62, mat="wood_dark", panel="wood_light"):
    lb(B, chunk, mat, x, y, z, yaw, 0, 0, h / 2 + 0.05, (w, d, h))
    lb(B, chunk, "black", x, y, z, yaw, 0, 0, 0.04, (w - 0.08, d - 0.08, 0.08))
    # doors
    for sx in (-1, 1):
        lb(B, chunk, panel, x, y, z, yaw, sx * w / 4, -d / 2 - 0.012, h / 2 + 0.05, (w / 2 - 0.06, 0.025, h - 0.14))
        lb(B, chunk, "chrome", x, y, z, yaw, sx * 0.05, -d / 2 - 0.035, h * 0.52, (0.03, 0.035, 0.36))
    lb(B, chunk, mat, x, y, z, yaw, 0, 0, h + 0.08, (w + 0.06, d + 0.06, 0.06))


def office_chair(B, chunk, x, y, z=0.0, yaw=0.0, mat="black"):
    """Swivel chair, seat faces local -Y."""
    lb(B, chunk, "chrome", x, y, z, yaw, 0, 0, 0.18, (0.09, 0.09, 0.36))
    for k in range(5):
        a = k * 2 * math.pi / 5
        dx, dy = 0.28 * math.cos(a), 0.28 * math.sin(a)
        wx0, wy0 = _l2w(x, y, yaw, 0, 0)
        wx1, wy1 = _l2w(x, y, yaw, dx, dy)
        B.tube(chunk, "darkgrey", (wx0, wy0, z + 0.08), (wx1, wy1, z + 0.08), 0.03, sides=6)
        B.tube(chunk, "black", (wx1, wy1, z + 0.04), (wx1, wy1, z + 0.10), 0.045, sides=6)
    lb(B, chunk, mat, x, y, z, yaw, 0, 0, 0.46, (0.48, 0.48, 0.10))
    lb(B, chunk, mat, x, y, z, yaw, 0, -0.23, 0.80, (0.44, 0.09, 0.58))
    for sx in (-1, 1):
        lb(B, chunk, "darkgrey", x, y, z, yaw, sx * 0.27, 0, 0.62, (0.045, 0.30, 0.045))
        lb(B, chunk, "darkgrey", x, y, z, yaw, sx * 0.27, 0.05, 0.50, (0.045, 0.045, 0.22))


def dining_set(B, chunk, x, y, z=0.0, yaw=0.0, w=1.55, d=0.92, seats=4, mat="wood", metal="metal_dark"):
    lb(B, chunk, mat, x, y, z, yaw, 0, 0, 0.75, (w, d, 0.07))
    for sx in (-1, 1):
        for sy in (-1, 1):
            lb(B, chunk, metal, x, y, z, yaw, sx * (w / 2 - 0.10), sy * (d / 2 - 0.10), 0.37, (0.07, 0.07, 0.74))
    # chairs: two on each long side facing table
    pos = [(-w / 4, -(d / 2 + 0.42), 0), (w / 4, -(d / 2 + 0.42), 0),
           (-w / 4, (d / 2 + 0.42), math.pi), (w / 4, (d / 2 + 0.42), math.pi)]
    for (dx, dy, cyaw) in pos[:seats]:
        cwx, cwy = _l2w(x, y, yaw, dx, dy)
        _chair(B, chunk, cwx, cwy, z, yaw + cyaw, mat, metal)


def _chair(B, chunk, x, y, z, yaw, mat="wood", metal="metal_dark"):
    lb(B, chunk, mat, x, y, z, yaw, 0, 0, 0.45, (0.43, 0.43, 0.05))
    lb(B, chunk, mat, x, y, z, yaw, 0, 0.20, 0.73, (0.43, 0.045, 0.52))
    for sx in (-1, 1):
        for sy in (-1, 1):
            lb(B, chunk, metal, x, y, z, yaw, sx * 0.18, sy * 0.18, 0.22, (0.04, 0.04, 0.44))


def fridge(B, chunk, x, y, z=0.0, yaw=0.0, color="lightgrey"):
    lb(B, chunk, color, x, y, z, yaw, 0, 0, 0.90, (0.72, 0.72, 1.78))
    lb(B, chunk, "darkgrey", x, y, z, yaw, 0, 0, 0.04, (0.66, 0.66, 0.08))
    lb(B, chunk, "black", x, y, z, yaw, 0, -0.365, 1.22, (0.70, 0.02, 0.025))
    for sx in (-1, 1):
        lb(B, chunk, "chrome", x, y, z, yaw, sx * 0.28, -0.40, 0.84, (0.035, 0.05, 0.44))
        lb(B, chunk, "chrome", x, y, z, yaw, sx * 0.28, -0.39, 1.50, (0.035, 0.05, 0.24))
    lb(B, chunk, "emit_blue", x, y, z, yaw, 0.20, -0.368, 1.70, (0.10, 0.012, 0.04))


def toilet(B, chunk, x, y, z=0.0, yaw=0.0, color="white"):
    """Indian-style western commode simplified; back cistern at local +Y."""
    lb(B, chunk, color, x, y, z, yaw, 0, 0.12, 0.22, (0.38, 0.56, 0.42))
    lb(B, chunk, color, x, y, z, yaw, 0, -0.10, 0.45, (0.44, 0.52, 0.06))
    lb(B, chunk, color, x, y, z, yaw, 0, 0.40, 0.64, (0.44, 0.20, 0.74))
    lb(B, chunk, "chrome", x, y, z, yaw, 0.0, 0.40, 1.03, (0.10, 0.05, 0.03))
    # seat lid
    lb(B, chunk, "lightgrey", x, y, z, yaw, 0, -0.10, 0.50, (0.42, 0.46, 0.045))


def wash_basin(B, chunk, x, y, z=0.0, yaw=0.0, color="white"):
    """Wall-hung basin, front toward local -Y, mirror above."""
    lb(B, chunk, color, x, y, z, yaw, 0, 0, 0.82, (0.62, 0.46, 0.15))
    lb(B, chunk, "lightblue", x, y, z, yaw, 0, -0.01, 0.902, (0.40, 0.28, 0.02))
    lb(B, chunk, "chrome", x, y, z, yaw, 0, 0.07, 0.96, (0.04, 0.04, 0.22))
    lb(B, chunk, "chrome", x, y, z, yaw, 0, -0.02, 1.06, (0.035, 0.17, 0.035))
    lb(B, chunk, "metal_dark", x, y, z, yaw, 0, 0.215, 1.42, (0.64, 0.035, 0.78))
    lb(B, chunk, "glass", x, y, z, yaw, 0, 0.192, 1.42, (0.58, 0.02, 0.72))


def basin_mirror_wall(B, chunk, x, y, z=0.0, yaw=0.0, mirror_w=0.9, mirror_h=0.95, base_z=1.05):
    """Standalone wall mirror + shelf above a basin."""
    lb(B, chunk, "wood_dark", x, y, z, yaw, 0, 0.03, base_z + mirror_h / 2, (mirror_w + 0.10, 0.05, mirror_h + 0.10))
    lb(B, chunk, "glass", x, y, z, yaw, 0, -0.005, base_z + mirror_h / 2, (mirror_w, 0.025, mirror_h))
    lb(B, chunk, "white", x, y, z, yaw, 0, -0.08, base_z - 0.09, (0.75, 0.18, 0.05))


def ceiling_fan(B, chunk, x, y, z, mat="white"):
    B.cyl(chunk, "white", (x, y, z + 0.24), 0.045, 0.22, sides=8)
    B.cyl(chunk, mat, (x, y, z + 0.10), 0.16, 0.16, sides=12)
    for k in range(3):
        a = k * 2 * math.pi / 3 + 0.3
        cx, cy = x + math.cos(a) * 0.48, y + math.sin(a) * 0.48
        B.box(chunk, mat, (cx, cy, z + 0.17), (0.78, 0.15, 0.025), rot=(0, 0, a))
    B.box(chunk, "white", (x, y, z + 0.04), (0.46, 0.46, 0.05))


def ceiling_light(B, chunk, x, y, z, mat="emit_white", w=0.55, d=0.55):
    B.box(chunk, "white", (x, y, z + 0.03), (w + 0.10, d + 0.10, 0.06))
    B.box(chunk, mat, (x, y, z - 0.015), (w, d, 0.035))


def tube_light(B, chunk, x0, x1, y, z, mat="emit_white"):
    B.box(chunk, "white", ((x0 + x1) / 2, y, z + 0.035), (x1 - x0 + 0.12, 0.16, 0.07))
    B.box(chunk, mat, ((x0 + x1) / 2, y, z - 0.01), (x1 - x0, 0.10, 0.04))


def warehouse_rack(B, chunk, x, y, z=0.0, yaw=0.0, bays=3, bay_w=2.5, depth=1.1, h=4.8, levels=3,
                   box_fill=0.75, seed=0, frame="blue", beam="orange"):
    """Heavy-duty pallet racking with cardboard cartons. Local X = length, front = local -Y."""
    import random
    rng = random.Random(seed)
    total_w = bays * bay_w
    # upright frames at each bay boundary (two posts + cross braces)
    for i in range(bays + 1):
        dx = -total_w / 2 + i * bay_w
        for sy in (-1, 1):
            lb(B, chunk, frame, x, y, z, yaw, dx, sy * (depth / 2 - 0.05), h / 2, (0.10, 0.10, h))
        for k in range(5):
            z0 = 0.2 + k * (h - 0.6) / 5
            z1 = z0 + (h - 0.6) / 5
            # diagonal braces on both faces
            p0 = _l2w(x, y, yaw, dx, depth / 2 - 0.05)
            p1 = _l2w(x, y, yaw, dx, -depth / 2 + 0.05)
            if k % 2 == 0:
                B.tube(chunk, frame, (p0[0], p0[1], z + z0), (p1[0], p1[1], z + z1), 0.025, sides=6)
            else:
                B.tube(chunk, frame, (p1[0], p1[1], z0 + z), (p0[0], p0[1], z1 + z), 0.025, sides=6)
    # beams and decks per level
    level_z = []
    for l in range(levels):
        zz = 0.22 + l * (h - 0.45) / levels
        level_z.append(zz + 0.10)
        for sy in (-1, 1):
            lb(B, chunk, beam, x, y, z, yaw, 0, sy * (depth / 2 - 0.06), zz, (total_w + 0.10, 0.08, 0.14))
        # deck slats (3 planks)
        for k in range(3):
            dy = (k - 1) * depth * 0.30
            lb(B, chunk, "wood_light", x, y, z, yaw, 0, dy, zz + 0.09, (total_w, depth * 0.25, 0.035))
        # cartons
        for b in range(bays):
            slots = max(2, int(bay_w / 0.72))
            for s in range(slots):
                if rng.random() > box_fill:
                    continue
                dx = -total_w / 2 + b * bay_w + (s + 0.5) * bay_w / slots
                w = rng.choice([0.52, 0.62, 0.68])
                d = rng.choice([0.50, 0.58])
                hbox = rng.choice([0.38, 0.46, 0.54])
                stack = 1 if l == levels - 1 else rng.choice([1, 1, 2])
                for st in range(stack):
                    lb(B, chunk, "cardboard", x, y, z, yaw, dx + (rng.random() - 0.5) * 0.06, -0.02 + (rng.random() - 0.5) * 0.14,
                       zz + 0.14 + hbox / 2 + st * hbox, (w, d, hbox))
                    # tape line on front
                    lb(B, chunk, "cream", x, y, z, yaw, dx, -0.02 - d / 2 - 0.005, zz + 0.14 + hbox * 0.68 + st * hbox, (0.09, 0.012, hbox * 0.42))


def rug(B, chunk, x, y, z=0.008, w=2.6, d=1.9, yaw=0.0, mat="fabric_maroon", border="fabric_beige"):
    B.box(chunk, border, (x, y, z), (w, d, 0.016), rot=(0, 0, yaw))
    B.box(chunk, mat, (x, y, z + 0.010), (w - 0.22, d - 0.22, 0.016), rot=(0, 0, yaw))
    # simple central medallion as thin boxes
    B.box(chunk, border, (x, y, z + 0.022), (w * 0.34, d * 0.34, 0.012), rot=(0, 0, yaw + math.pi / 4))
    B.box(chunk, mat, (x, y, z + 0.03), (w * 0.24, d * 0.24, 0.012), rot=(0, 0, yaw + math.pi / 4))


def bookshelf(B, chunk, x, y, z=0.0, yaw=0.0, w=1.4, h=2.0, d=0.35, seed=0):
    import random
    rng = random.Random(seed)
    shelf_unit(B, chunk, x, y, z, yaw, w=w, d=d, h=h, levels=4, mat="wood_dark", back_mat="wood_dark", led=False)
    cols = ["red", "blue", "green", "yellow", "maroon", "orange", "teal", "purple", "white", "navy"]
    for l in range(1, 5):
        zz = 0.12 + l * (h - 0.18) / 5 + 0.05
        n = rng.randint(5, 9)
        for i in range(n):
            dx = -w / 2 + 0.14 + i * (w - 0.3) / max(1, n - 1)
            bh = rng.uniform(0.20, 0.30)
            lb(B, chunk, rng.choice(cols), x, y, z, yaw, dx, -d / 2 + 0.03, zz + bh / 2, (0.055, d * 0.55, bh))
