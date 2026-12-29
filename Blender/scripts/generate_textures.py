"""Procedurally generate every texture used by the Indian town map (Phase 1).
Run with system Python (Pillow + numpy):  python generate_textures.py
No external image assets are required.
"""
from PIL import Image, ImageDraw, ImageFont, ImageFilter
import numpy as np
import random
import os
import math

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "textures")
os.makedirs(OUT, exist_ok=True)

FONT_BOLD = r"C:\Windows\Fonts\arialbd.ttf"
FONT_IMPACT = r"C:\Windows\Fonts\impact.ttf"
FONT_BLACK = r"C:\Windows\Fonts\bahnschrift.ttf"
FONT_REG = r"C:\Windows\Fonts\segoeuib.ttf"
FONT_SERIF = r"C:\Windows\Fonts\georgiab.ttf"

RNG = np.random.default_rng(20261222)


def save(arr_or_img, name):
    path = os.path.join(OUT, name)
    if isinstance(arr_or_img, np.ndarray):
        img = Image.fromarray(np.clip(arr_or_img, 0, 255).astype(np.uint8), "RGB")
    else:
        img = arr_or_img.convert("RGB")
    img.save(path, optimize=True)
    return img


def fractal_noise(seed, size=512, octaves=5, persistence=0.55, base=4):
    rng = np.random.default_rng(seed)
    arr = np.zeros((size, size), dtype=np.float32)
    amp = 1.0
    total = 0.0
    for o in range(octaves):
        n = base * (2 ** o)
        if n > size:
            n = size
        g = rng.random((n + 1, n + 1)).astype(np.float32)
        im = Image.fromarray((g * 255).astype(np.uint8)).resize((size, size), Image.BICUBIC)
        arr += amp * (np.asarray(im, dtype=np.float32) / 255.0)
        total += amp
        amp *= persistence
    arr /= total
    arr = (arr - arr.min()) / (arr.max() - arr.min() + 1e-6)
    return arr


def fine_noise(seed, size=512, sigma=4.0):
    rng = np.random.default_rng(seed)
    return rng.normal(0, sigma, (size, size, 1)).astype(np.float32)


def rgb(c):
    return np.array(c, dtype=np.float32).reshape(1, 1, 3)


def plaster(name, color, seed, size=512, strength=0.13, grain=3.0, streaks=0.04):
    n1 = fractal_noise(seed, size, 5, 0.55, 4)
    n2 = fractal_noise(seed + 7, size, 3, 0.6, 32)
    arr = rgb(color) * (1.0 + (n1[..., None] - 0.5) * 2 * strength + (n2[..., None] - 0.5) * 0.06)
    # vertical weather streaks
    col = np.linspace(0, 1, size)
    streak = (np.sin(col * 51 + seed) * np.sin(col * 17 + 1.3))[None, :, None] * streaks
    arr = arr * (1.0 + streak * np.linspace(1.1, 0.3, size)[:, None, None])
    arr += fine_noise(seed + 13, size, grain)
    save(arr, name)


def build_base_textures():
    # ---------- asphalt ----------
    s = 512
    n = fractal_noise(10, s, 5, 0.6, 8)[..., None]
    n2 = fractal_noise(11, s, 3, 0.65, 96)[..., None]
    fine = fine_noise(12, s, 7)
    arr = rgb((46, 47, 50)) * (0.82 + 0.36 * n) + (n2 - 0.5) * 26 + fine * 0.7
    # cracks & tar patches
    img = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
    d = ImageDraw.Draw(img)
    rnd = random.Random(21)
    for _ in range(9):
        x, y = rnd.randint(0, s), rnd.randint(0, s)
        pts = [(x, y)]
        for _ in range(rnd.randint(4, 9)):
            x += rnd.randint(-35, 35)
            y += rnd.randint(8, 30)
            pts.append((x, y))
        d.line(pts, fill=(26, 27, 29), width=rnd.choice([1, 1, 2]))
    save(img, "asphalt.png")

    # ---------- concrete / roofs ----------
    def concrete(name, color, seed, joints=False, joint_px=128, dark=1.0):
        nn = fractal_noise(seed, s, 5, 0.55, 4)[..., None]
        nn2 = fractal_noise(seed + 2, s, 4, 0.6, 48)[..., None]
        a = rgb(color) * dark * (0.86 + 0.25 * nn + 0.10 * (nn2 - 0.5)) + fine_noise(seed + 5, s, 3.5)
        im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGB")
        dd = ImageDraw.Draw(im)
        rnd = random.Random(seed + 30)
        for _ in range(8):
            x, y = rnd.randint(0, s), rnd.randint(0, s)
            l = rnd.randint(20, 90)
            dd.line([(x, y), (x + l, y + rnd.randint(-4, 4))], fill=tuple(int(c * 0.72) for c in color), width=1)
        if joints:
            for p in range(0, s + 1, joint_px):
                dd.line([(p, 0), (p, s)], fill=tuple(int(c * 0.62) for c in color), width=2)
                dd.line([(0, p), (s, p)], fill=tuple(int(c * 0.62) for c in color), width=2)
                dd.line([(p + 2, 0), (p + 2, s)], fill=tuple(int(min(255, c * 1.12)) for c in color), width=1)
                dd.line([(0, p + 2), (s, p + 2)], fill=tuple(int(min(255, c * 1.12)) for c in color), width=1)
        save(im, name)

    concrete("concrete.png", (162, 160, 152), 100)
    concrete("concrete_dark.png", (108, 108, 106), 101)
    concrete("roof_concrete.png", (118, 115, 110), 102, joints=True, joint_px=128)
    concrete("curb.png", (188, 182, 169), 103)

    # ---------- grass / dirt ----------
    nn = fractal_noise(200, s, 5, 0.58, 4)[..., None]
    nn2 = fractal_noise(201, s, 4, 0.65, 40)[..., None]
    a = rgb((92, 126, 58)) * (0.72 + 0.5 * nn) + (nn2 - 0.5) * rgb((70, 40, 10))
    a += fine_noise(203, s, 5)
    save(a, "grass.png")
    nn = fractal_noise(210, s, 5, 0.58, 4)[..., None]
    nn2 = fractal_noise(211, s, 4, 0.65, 40)[..., None]
    a = rgb((146, 113, 78)) * (0.78 + 0.4 * nn) + (nn2 - 0.5) * 24 + fine_noise(213, s, 4)
    save(a, "dirt.png")

    # ---------- sidewalk interlocking pavers ----------
    im = Image.new("RGB", (s, s), (72, 70, 66))
    dd = ImageDraw.Draw(im)
    rnd = random.Random(31)
    cols = [(178, 164, 142), (166, 150, 132), (188, 172, 150), (155, 141, 124), (172, 158, 140)]
    bw, bh = 64, 32
    for row in range(s // bh):
        off = 32 if row % 2 else 0
        for col_i in range(-1, s // bw + 1):
            x0 = col_i * bw + off + 2
            x1 = x0 + bw - 3
            y0 = row * bh + 2
            y1 = y0 + bh - 3
            c = cols[rnd.randrange(len(cols))]
            dd.rectangle([x0, y0, x1, y1], fill=c)
            dd.line([(x0 + 2, y0 + 2), (x1 - 2, y0 + 2)], fill=tuple(min(255, v + 14) for v in c), width=1)
    arr = np.asarray(im, dtype=np.float32)
    nn = fractal_noise(32, s, 4, 0.6, 16)[..., None]
    arr = arr * (0.9 + 0.2 * nn) + fine_noise(33, s, 4.5)
    save(arr, "sidewalk.png")

    # ---------- floor tiles ----------
    def tiles(name, cols, rows, c1, c2, grout=(90, 84, 76), seed=40, bevel=True, base_size=512):
        im = Image.new("RGB", (base_size, base_size), grout)
        dd = ImageDraw.Draw(im)
        rnd = random.Random(seed)
        tw = base_size / cols
        th = base_size / rows
        for r in range(rows):
            for c in range(cols):
                x0, y0 = int(c * tw) + 2, int(r * th) + 2
                x1, y1 = int((c + 1) * tw) - 3, int((r + 1) * th) - 3
                mix = rnd.random()
                col = tuple(int(c1[k] * (1 - mix) + c2[k] * mix + rnd.randint(-5, 5)) for k in range(3))
                dd.rectangle([x0, y0, x1, y1], fill=col)
                if bevel:
                    hi = tuple(min(255, v + 16) for v in col)
                    lo = tuple(max(0, v - 22) for v in col)
                    dd.line([(x0 + 2, y0 + 2), (x1 - 2, y0 + 2)], fill=hi, width=2)
                    dd.line([(x0 + 2, y0 + 2), (x0 + 2, y1 - 2)], fill=hi, width=2)
                    dd.line([(x0 + 2, y1 - 2), (x1 - 2, y1 - 2)], fill=lo, width=2)
                    dd.line([(x1 - 2, y0 + 2), (x1 - 2, y1 - 2)], fill=lo, width=2)
        arr = np.asarray(im, dtype=np.float32)
        nn = fractal_noise(seed + 9, base_size, 4, 0.6, 8)[..., None]
        arr = arr * (0.94 + 0.12 * nn) + fine_noise(seed + 10, base_size, 2.5)
        save(arr, name)

    tiles("tile_shop_cream.png", 4, 4, (236, 223, 199), (226, 209, 182), grout=(132, 120, 104), seed=41)
    tiles("tile_shop_grey.png", 4, 4, (188, 186, 178), (172, 170, 163), grout=(94, 92, 88), seed=42)
    tiles("tile_house_ivory.png", 4, 4, (238, 227, 206), (228, 213, 188), grout=(140, 122, 102), seed=43)
    tiles("tile_house_maroon.png", 8, 8, (146, 62, 48), (124, 46, 38), grout=(208, 192, 168), seed=44, bevel=False)
    tiles("tile_kitchen.png", 8, 8, (236, 222, 190), (204, 134, 86), grout=(112, 96, 78), seed=45, bevel=False)
    tiles("tile_bath_blue.png", 8, 8, (196, 222, 232), (150, 196, 216), grout=(236, 242, 244), seed=46)
    tiles("tile_terrace.png", 2, 2, (176, 152, 128), (160, 136, 112), grout=(106, 96, 86), seed=47, bevel=False)

    # ---------- brick ----------
    bw, bh = 64, 30
    im = Image.new("RGB", (s, s), (186, 172, 152))
    dd = ImageDraw.Draw(im)
    rnd = random.Random(51)
    for r in range(s // bh + 1):
        off = (bw // 2) if r % 2 else 0
        for c in range(-1, s // bw + 2):
            x0 = c * bw + off + 2
            y0 = r * bh + 2
            base = rnd.choice([(158, 72, 50), (146, 62, 44), (172, 82, 56), (132, 58, 44), (164, 76, 52)])
            dd.rectangle([x0, y0, x0 + bw - 4, y0 + bh - 4], fill=base)
    arr = np.asarray(im, dtype=np.float32)
    nn = fractal_noise(52, s, 4, 0.6, 16)[..., None]
    arr = arr * (0.88 + 0.22 * nn) + fine_noise(53, s, 5)
    save(arr, "brick_red.png")

    # stone cladding (rectangular tiles, sandstone)
    tiles("stone_cladding.png", 4, 8, (188, 164, 132), (158, 134, 106), grout=(92, 80, 66), seed=54, bevel=True)

    # ---------- wood ----------
    def wood(name, color, seed, dark=0.7):
        y, x = np.mgrid[0:s, 0:s].astype(np.float32)
        grain = np.sin((y * 0.09 + fractal_noise(seed, s, 4, 0.6, 4) * 6.0)) * 0.5 + 0.5
        fine = fractal_noise(seed + 1, s, 4, 0.55, 16)
        arr = rgb(color) * (0.82 + 0.22 * grain[..., None] + 0.16 * (fine[..., None] - 0.5))
        # plank seams
        im = Image.fromarray(np.clip(arr, 0, 255).astype(np.uint8), "RGB")
        dd = ImageDraw.Draw(im)
        for p in range(0, s + 1, 128):
            dd.line([(0, p), (s, p)], fill=tuple(int(c * dark) for c in color), width=3)
        save(im.filter(ImageFilter.GaussianBlur(0.4)), name)

    wood("wood.png", (146, 96, 56), 60)
    wood("wood_dark.png", (82, 52, 34), 61, 0.55)
    wood("wood_light.png", (196, 150, 98), 62)

    # ---------- corrugated metal ----------
    def corrugated(name, color, seed, rust=0.0):
        y, x = np.mgrid[0:s, 0:s].astype(np.float32)
        wave = 0.5 + 0.5 * np.sin(x * (2 * math.pi / 32))
        n = fractal_noise(seed, s, 5, 0.6, 8)
        n2 = fractal_noise(seed + 1, s, 4, 0.6, 32)
        arr = rgb(color) * (0.72 + 0.42 * wave[..., None]) * (0.88 + 0.18 * n[..., None])
        arr += (n2[..., None] - 0.5) * 10
        if rust > 0:
            mask = np.clip((fractal_noise(seed + 5, s, 4, 0.62, 8) - (1 - rust * 0.55)) * 4.0, 0, 1)[..., None]
            arr = arr * (1 - mask) + rgb((128, 78, 46)) * (0.8 + 0.3 * n[..., None]) * mask
        arr += fine_noise(seed + 2, s, 3)
        save(np.clip(arr, 0, 255), name)

    corrugated("corrugated_blue.png", (66, 102, 138), 70)
    corrugated("corrugated_grey.png", (150, 154, 156), 71)
    corrugated("corrugated_rust.png", (112, 94, 80), 72, rust=0.7)
    corrugated("corrugated_green.png", (74, 112, 96), 73)
    corrugated("corrugated_red.png", (138, 68, 56), 74, rust=0.3)

    # ---------- terracotta roof tiles ----------
    im = Image.new("RGB", (s, s), (94, 50, 36))
    dd = ImageDraw.Draw(im)
    rnd = random.Random(81)
    tw, th = 32, 48
    for r in range(0, s // th + 2):
        for c in range(-1, s // tw + 2):
            x0 = c * tw + (tw // 2 if r % 2 else 0)
            y0 = r * th
            col = rnd.choice([(178, 88, 56), (160, 72, 46), (190, 100, 64), (168, 82, 52), (148, 66, 44)])
            dd.rounded_rectangle([x0, y0, x0 + tw - 2, y0 + th + 12], radius=10, fill=col)
            dd.arc([x0 + 2, y0 + th - 8, x0 + tw - 4, y0 + th + 16], 0, 180, fill=(96, 44, 30), width=4)
            dd.line([(x0 + 4, y0 + 8), (x0 + 4, y0 + th - 6)], fill=tuple(min(255, v + 22) for v in col), width=3)
    arr = np.asarray(im.filter(ImageFilter.GaussianBlur(0.5)), dtype=np.float32)
    nn = fractal_noise(82, s, 4, 0.6, 16)[..., None]
    arr = arr * (0.88 + 0.22 * nn) + fine_noise(83, s, 4)
    save(arr, "roof_terracotta.png")

    # ---------- fabrics ----------
    def fabric(name, color, seed, weave=10):
        y, x = np.mgrid[0:s, 0:s].astype(np.float32)
        pat = (np.sin(x * 2 * math.pi / weave) * 0.5 + 0.5) * (np.sin(y * 2 * math.pi / weave) * 0.5 + 0.5)
        nn = fractal_noise(seed, s, 4, 0.6, 8)
        arr = rgb(color) * (0.84 + 0.14 * pat[..., None] + 0.18 * (nn[..., None] - 0.5)) + fine_noise(seed + 1, s, 3)
        save(arr, name)

    fabric("fabric_teal.png", (42, 116, 120), 90)
    fabric("fabric_maroon.png", (124, 46, 50), 91)
    fabric("fabric_beige.png", (204, 180, 146), 92)
    fabric("fabric_grey.png", (112, 116, 122), 93)
    fabric("fabric_yellow.png", (208, 154, 52), 94)

    # ---------- metal / misc ----------
    nn = fractal_noise(300, s, 4, 0.6, 16)[..., None]
    save(rgb((156, 162, 168)) * (0.86 + 0.22 * nn) + fine_noise(301, s, 6), "metal_steel.png")
    save(rgb((68, 72, 78)) * (0.82 + 0.25 * nn) + fine_noise(302, s, 5), "metal_dark.png")
    save(rgb((190, 150, 62)) * (0.82 + 0.25 * nn) + fine_noise(303, s, 4), "brass.png")

    # cardboard
    nn = fractal_noise(310, s, 5, 0.58, 8)[..., None]
    nn2 = fractal_noise(311, s, 3, 0.6, 64)[..., None]
    a = rgb((176, 132, 82)) * (0.86 + 0.2 * nn) + (nn2 - 0.5) * 18 + fine_noise(312, s, 3)
    im = Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGB")
    dd = ImageDraw.Draw(im)
    dd.rectangle([0, 0, s, 28], fill=(158, 116, 70))
    dd.rectangle([0, s - 28, s, s], fill=(158, 116, 70))
    save(im, "cardboard.png")

    # solar panel
    im = Image.new("RGB", (256, 256), (20, 38, 72))
    dd = ImageDraw.Draw(im)
    for i in range(0, 257, 32):
        dd.line([(i, 0), (i, 256)], fill=(120, 152, 190), width=2)
        dd.line([(0, i), (256, i)], fill=(120, 152, 190), width=2)
    for _ in range(30):
        x, y = random.randint(0, 220), random.randint(0, 220)
        dd.polygon([(x, y), (x + 45, y), (x + 20, y + 32), (x - 25, y + 32)], fill=(36, 64, 108))
    save(im, "solar.png")

    # AC front panel
    im = Image.new("RGB", (256, 256), (224, 224, 214))
    dd = ImageDraw.Draw(im)
    for y in range(170, 240, 8):
        dd.line([(22, y), (234, y)], fill=(150, 152, 148), width=3)
    dd.ellipse([156, 26, 216, 86], fill=(170, 172, 168), outline=(110, 112, 108), width=4)
    dd.line([(40, 40), (120, 40)], fill=(160, 162, 158), width=6)
    save(im, "ac_unit.png")

    # awnings
    for nm, c1, c2, seed in [("awning_red", (196, 58, 48), (242, 232, 212), 400),
                             ("awning_green", (48, 122, 82), (244, 228, 144), 401),
                             ("awning_blue", (42, 92, 152), (236, 238, 240), 402),
                             ("awning_yellow", (214, 142, 42), (120, 48, 36), 403),
                             ("awning_pink", (182, 64, 108), (246, 226, 230), 404)]:
        im = Image.new("RGB", (s, s), c2)
        dd = ImageDraw.Draw(im)
        for x in range(0, s, 64):
            dd.rectangle([x, 0, x + 31, s], fill=c1)
        arr = np.asarray(im, dtype=np.float32)
        nn = fractal_noise(seed, s, 4, 0.6, 16)[..., None]
        arr = arr * (0.9 + 0.16 * nn)
        save(arr, nm + ".png")

    # water texture
    y, x = np.mgrid[0:s, 0:s].astype(np.float32)
    w = np.sin(x * 0.07 + np.sin(y * 0.03) * 3) * 0.5 + 0.5
    arr = rgb((38, 112, 142)) * (0.82 + 0.25 * w[..., None]) + fine_noise(500, s, 5)
    save(arr, "water.png")

    # road plain colours
    for nm, col in [("road_white.png", (232, 232, 224)), ("road_yellow.png", (224, 176, 42)),
                    ("road_black.png", (34, 34, 36)), ("paint_green.png", (36, 130, 82)),
                    ("paint_orange.png", (230, 118, 42)), ("paint_red.png", (188, 46, 42))]:
        arr = rgb(col) * (0.93 + 0.12 * fractal_noise(600 + len(nm), 256, 3, 0.5, 8)[..., None])
        save(arr, nm)


# ---------------- Plaster palette ----------------
PLASTERS = {
    "plaster_cream.png": ((232, 214, 180), 1001),
    "plaster_sand.png": ((214, 184, 142), 1002),
    "plaster_peach.png": ((232, 178, 142), 1003),
    "plaster_pink.png": ((222, 150, 164), 1004),
    "plaster_yellow.png": ((230, 196, 110), 1005),
    "plaster_teal.png": ((88, 162, 162), 1006),
    "plaster_mint.png": ((168, 208, 184), 1007),
    "plaster_lavender.png": ((176, 158, 200), 1008),
    "plaster_white.png": ((232, 232, 224), 1009),
    "plaster_ochre.png": ((210, 148, 68), 1010),
    "plaster_terracotta.png": ((184, 102, 72), 1011),
    "plaster_blue.png": ((108, 148, 188), 1012),
    "plaster_grey.png": ((166, 168, 166), 1013),
    "plaster_red.png": ((176, 72, 62), 1014),
    "plaster_sky.png": ((140, 186, 210), 1015),
    "plaster_lemon.png": ((228, 220, 148), 1016),
}


# ---------------- Signage ----------------
def get_font(path, size):
    try:
        return ImageFont.truetype(path, size)
    except Exception:
        return ImageFont.truetype(FONT_BOLD, size)


def fit_font(draw, text, max_w, max_h, font_path=FONT_BOLD, start=None):
    if start is None:
        start = int(max_h * 1.25)
    size = max(10, start)
    while size >= 8:
        f = get_font(font_path, size)
        box = draw.textbbox((0, 0), text, font=f)
        if (box[2] - box[0]) <= max_w and (box[3] - box[1]) <= max_h:
            return f
        size -= 2
    return get_font(font_path, 8)


def gradient(w, h, c1, c2, diagonal=False):
    a = np.zeros((h, w, 3), dtype=np.float32)
    y, x = np.mgrid[0:h, 0:w].astype(np.float32)
    if diagonal:
        t = (x / max(1, w - 1) * 0.65 + y / max(1, h - 1) * 0.35)
    else:
        t = y / max(1, h - 1)
    for k in range(3):
        a[..., k] = c1[k] * (1 - t) + c2[k] * t
    return Image.fromarray(np.clip(a, 0, 255).astype(np.uint8), "RGB")


def sign_wide(filename, title, tagline, bg1, bg2, accent, title_col=(255, 255, 255), size=(1600, 150),
              icon="phone", border=True, subtitle_col=None, font=None):
    """Wide Indian shop banner. Title on left/centre, optional tagline pill on right."""
    w, h = size
    im = gradient(w, h, bg1, bg2, diagonal=True)
    d = ImageDraw.Draw(im)
    # glossy diagonal ribbons
    for x, alpha in [(-w * 0.1, 26), (w * 0.32, 16), (w * 0.68, 12)]:
        d.polygon([(x, h), (x + w * 0.12, 0), (x + w * 0.22, 0), (x + w * 0.10, h)],
                  fill=tuple(min(255, c + alpha) for c in bg2))
    if border:
        d.rectangle([3, 3, w - 4, h - 4], outline=accent, width=max(3, h // 36))
    # accent band
    d.rectangle([0, 0, max(8, w // 80), h], fill=accent)
    d.rectangle([0, h - max(7, h // 24), w, h], fill=accent)
    x_text = int(w * 0.055)
    icon_w = 0
    if icon == "phone":
        s_ = int(h * 0.56)
        ix, iy = int(w * 0.022), int((h - s_ * 1.75) / 2)
        d.rounded_rectangle([ix, iy, ix + s_, iy + int(s_ * 1.75)], radius=max(6, s_ // 6),
                            fill=accent, outline=(255, 255, 255), width=max(2, s_ // 22))
        d.rounded_rectangle([ix + s_ * 0.13, iy + s_ * 0.2, ix + s_ * 0.87, iy + s_ * 1.42],
                            radius=max(3, s_ // 10), fill=tuple(max(0, c - 30) for c in bg2))
        d.ellipse([ix + s_ * 0.42, iy + s_ * 1.52, ix + s_ * 0.58, iy + s_ * 1.66], fill=(255, 255, 255))
        icon_w = int(w * 0.055)
        x_text = icon_w + int(w * 0.03)
    shown_tag = tagline is not None and tagline != ""
    tag_w = int(w * 0.25) if shown_tag else 0
    title_max_w = w - x_text - tag_w - int(w * 0.035)
    if shown_tag:
        # tagline pill at right
        px0, px1 = w - int(w * 0.03) - tag_w, w - int(w * 0.03)
        pad = max(5, h // 8)
        pill = [px0, int(h * 0.22), px1, h - int(h * 0.26)]
        d.rounded_rectangle(pill, radius=max(8, (pill[3] - pill[1]) // 2), fill=accent)
        tf = fit_font(d, tagline, tag_w - 2 * pad, int(h * 0.6), font or FONT_BOLD)
        tb = d.textbbox((0, 0), tagline, font=tf)
        d.text(((px0 + px1) / 2 - (tb[0] + tb[2]) / 2, h / 2 - (tb[1] + tb[3]) / 2 - 1), tagline, font=tf,
               fill=title_col if subtitle_col is None else subtitle_col)
    f = fit_font(d, title, title_max_w, int(h * 0.56), font or FONT_BOLD)
    tb = d.textbbox((0, 0), title, font=f)
    d.text((x_text + 2, (h - (tb[3] - tb[1])) / 2 - tb[1] + 2), title, font=f, fill=tuple(int(c * 0.35) for c in bg1))
    d.text((x_text, (h - (tb[3] - tb[1])) / 2 - tb[1]), title, font=f, fill=title_col)
    save(im, filename)


def sign_panel(filename, title, subtitle, bg1, bg2, accent, size=(1024, 512), title_col=(255, 255, 255),
               style="modern", subtitle_col=None):
    w, h = size
    im = gradient(w, h, bg1, bg2, diagonal=True)
    d = ImageDraw.Draw(im)
    # decorative shapes
    if style == "temple":
        d.polygon([(0, h), (w * 0.5, h * 0.1), (w, h)], fill=tuple(max(0, c - 26) for c in bg2))
        d.rectangle([0, 0, w, 8], fill=accent)
    elif style == "hospital":
        d.rounded_rectangle([w * 0.04, h * 0.1, w * 0.17, h * 0.9], radius=14, fill=accent)
        s_ = int(min(w * 0.09, h * 0.7))
        cx, cy = int(w * 0.105), int(h * 0.5)
        d.rectangle([cx - s_ // 4, cy - s_, cx + s_ // 4, cy + s_], fill=(255, 255, 255))
        d.rectangle([cx - s_, cy - s_ // 4, cx + s_, cy + s_ // 4], fill=(255, 255, 255))
    elif style == "school":
        d.rounded_rectangle([w * 0.04, h * 0.1, w * 0.17, h * 0.9], radius=14, fill=accent)
        cx, cy = int(w * 0.105), int(h * 0.48)
        d.polygon([(cx, cy - h * 0.22), (cx + w * 0.055, cy - h * 0.2), (cx, cy - h * 0.09), (cx - w * 0.055, cy - h * 0.2)],
                  fill=(255, 255, 255))
        d.ellipse([cx - w * 0.02, cy - h * 0.06, cx + w * 0.02, cy + h * 0.04], fill=(255, 255, 255))
    elif style == "mall":
        for i, c in enumerate([(232, 76, 92), (246, 166, 54), (74, 176, 132), (64, 132, 212)]):
            d.rectangle([i * w / 4, 0, (i + 1) * w / 4, 10], fill=c)
        for i in range(9):
            d.ellipse([w * 0.035 + i * 13, 22, w * 0.035 + i * 13 + 8, 30], fill=accent)
    elif style == "park":
        d.ellipse([w * 0.04, h * 0.2, w * 0.16, h * 0.8], fill=(48, 128, 68))
        d.rectangle([w * 0.093, h * 0.55, w * 0.107, h * 0.85], fill=(110, 72, 42))
    else:
        d.rectangle([0, 0, 10, h], fill=accent)
        d.rectangle([0, h - 8, w, h], fill=accent)
        d.ellipse([w - 150, -80, w + 60, 130], fill=tuple(min(255, c + 22) for c in bg2))
    has_icon = style in ("hospital", "school", "park")
    left = int(w * 0.2) if has_icon else int(w * 0.06)
    top = h * (0.3 if subtitle else 0.5)
    f1 = fit_font(d, title, w - left - int(w * 0.05), int(h * (0.44 if subtitle else 0.6)), FONT_BOLD)
    b1 = d.textbbox((0, 0), title, font=f1)
    if subtitle:
        total_h = (b1[3] - b1[1]) + int(h * 0.06)
        f2 = fit_font(d, subtitle, w - left - int(w * 0.06), int(h * 0.24), FONT_REG)
        b2 = d.textbbox((0, 0), subtitle, font=f2)
        total_h += (b2[3] - b2[1])
        ty = (h - total_h) / 2 - b1[1]
        d.text((left + 3, ty + 3), title, font=f1, fill=tuple(int(c * 0.35) for c in bg1))
        d.text((left, ty), title, font=f1, fill=title_col)
        sy = ty + b1[1] + (b1[3] - b1[1]) + int(h * 0.06) - b2[1]
        d.text((left, sy), subtitle, font=f2, fill=subtitle_col or accent)
    else:
        ty = h / 2 - (b1[1] + b1[3]) / 2
        d.text((left + 3, ty + 3), title, font=f1, fill=tuple(int(c * 0.35) for c in bg1))
        d.text((left, ty), title, font=f1, fill=title_col)
    save(im, filename)


def hoarding(filename, headline, subline, cta, bg1, bg2, accent, size=(1024, 512)):
    w, h = size
    im = gradient(w, h, bg1, bg2, diagonal=True)
    d = ImageDraw.Draw(im)
    # big phone or abstract device illustration on right
    d.ellipse([w * 0.62, -h * 0.15, w * 1.12, h * 1.05], fill=tuple(min(255, c + 26) for c in bg2))
    px, py, pw, ph = int(w * 0.76), int(h * 0.14), int(w * 0.16), int(h * 0.8)
    d.rounded_rectangle([px, py, px + pw, py + ph], radius=22, fill=(24, 28, 38), outline=accent, width=7)
    d.rounded_rectangle([px + 10, py + 22, px + pw - 10, py + ph - 22], radius=10, fill=tuple(min(255, c + 55) for c in bg2))
    d.rounded_rectangle([px + pw * 0.28, py + 7, px + pw * 0.72, py + 15], radius=4, fill=(12, 14, 18))
    # camera dot
    d.ellipse([px + 22, py + 36, px + 46, py + 60], fill=(16, 20, 26))
    # texts
    left, right = int(w * 0.055), int(w * 0.70)
    f1 = fit_font(d, headline, right - left, int(h * 0.27), FONT_BLACK)
    b1 = d.textbbox((0, 0), headline, font=f1)
    y = int(h * 0.14)
    d.text((left + 4, y + 4), headline, font=f1, fill=(0, 0, 0))
    d.text((left, y), headline, font=f1, fill=(255, 255, 255))
    f2 = fit_font(d, subline, right - left, int(h * 0.13), FONT_BOLD)
    d.text((left, y + (b1[3] - b1[1]) + 26), subline, font=f2, fill=accent)
    # CTA pill
    cta_f = fit_font(d, cta, right - left - 40, int(h * 0.115), FONT_BOLD)
    cb = d.textbbox((0, 0), cta, font=cta_f)
    cy = int(h * 0.75)
    d.rounded_rectangle([left, cy, left + min(right - left, cb[2] - cb[0] + 56), cy + (cb[3] - cb[1]) + 28],
                        radius=14, fill=accent)
    d.text((left + 28, cy + 14 - cb[1]), cta, font=cta_f, fill=(18, 22, 28))
    d.rectangle([0, 0, w - 1, h - 1], outline=(250, 244, 228), width=8)
    save(im, filename)


def direction_sign(filename, lines, bg=(22, 96, 72), arrow="up", size=(768, 256)):
    w, h = size
    im = Image.new("RGB", size, bg)
    d = ImageDraw.Draw(im)
    d.rounded_rectangle([8, 8, w - 9, h - 9], radius=18, outline=(244, 246, 238), width=8)
    left = 44
    if arrow:
        cx, cy = w - 94, h // 2
        d.polygon([(cx, cy - 72), (cx + 56, cy), (cx + 18, cy), (cx + 18, cy + 72), (cx - 18, cy + 72),
                   (cx - 18, cy), (cx - 56, cy)], fill=(250, 250, 244))
    for i, (txt, sub) in enumerate(lines):
        f = fit_font(d, txt, w - left - 190, int(h * (0.37 if sub else 0.52)), FONT_BOLD)
        bb = d.textbbox((0, 0), txt, font=f)
        y = 34 + i * 94 if len(lines) > 1 else h / 2 - (bb[3] - bb[1]) / 2 - bb[1]
        d.text((left, y), txt, font=f, fill=(250, 250, 244))
        if sub:
            fs = fit_font(d, sub, w - left - 190, 27, FONT_REG)
            d.text((left + 2, y + (bb[3] - bb[1]) + 8), sub, font=fs, fill=(255, 214, 92))
    save(im, filename)


def make_signs():
    # Hero shop
    sign_wide("sign_hero_shop.png", "PHONE SHOP SIMULATOR", "SMARTPHONES • ACCESSORIES • SERVICE", (16, 42, 112), (10, 26, 72),
              (255, 196, 44), size=(2400, 190), icon="phone")
    hoarding("sign_hero_roof.png", "PHONE SHOP SIMULATOR", "Latest 5G Smartphones • 0% EMI Available",
             "Visit Us Today", (18, 46, 128), (56, 22, 114), (255, 204, 58))
    # Commercial market shops
    sign_wide("sign_shop_chai.png", "SHARMA CHAI & SNACKS", "GARAM CHAI ₹10", (244, 198, 62), (226, 142, 34),
              (126, 38, 24), title_col=(88, 24, 16), size=(1600, 150), icon=None)
    sign_wide("sign_shop_kirana.png", "GUPTA KIRANA STORE", "DAILY NEEDS", (28, 118, 78), (16, 76, 54),
              (250, 214, 92), size=(1600, 150), icon=None)
    sign_wide("sign_shop_saree.png", "SHREE SAREE MANDIR", "SILK • COTTON • LEHENGA", (138, 28, 76), (86, 14, 52),
              (246, 198, 82), size=(1600, 150), icon=None, font=FONT_SERIF)
    sign_wide("sign_shop_medical.png", "CITY MEDICAL STORE", "24x7 MEDICINES", (242, 246, 242), (222, 236, 226),
              (26, 134, 74), title_col=(20, 104, 58), size=(1600, 150), icon=None)
    sign_wide("sign_shop_repair.png", "BHARAT MOBILE REPAIR", "ALL BRANDS • 30 MIN", (24, 86, 158), (12, 52, 112),
              (250, 152, 48), size=(1600, 150), icon="phone")
    sign_wide("sign_shop_salon.png", "LUCKY HAIR SALON", "UNISEX • FAMILY", (94, 42, 138), (58, 22, 98),
              (250, 146, 204), size=(1600, 150), icon=None)
    sign_wide("sign_shop_sweets.png", "ANNAPURNA SWEETS", "MITHAI & RESTAURANT", (190, 44, 38), (126, 22, 22),
              (252, 208, 82), size=(1600, 150), icon=None)
    sign_wide("sign_shop_dhaba.png", "PUNJAB DHABA", "TANDOORI • THALI", (64, 112, 44), (34, 72, 28),
              (248, 200, 76), size=(1600, 150), icon=None)
    sign_wide("sign_shop_autospares.png", "TIWARI AUTO SPARES", "GENUINE PARTS", (46, 54, 68), (22, 28, 40),
              (242, 158, 36), size=(1600, 150), icon=None)
    sign_wide("sign_shop_furniture.png", "VERMA FURNITURE MART", "SOFA • BED • DINING", (122, 78, 42), (76, 44, 24),
              (244, 206, 142), size=(1600, 150), icon=None, font=FONT_SERIF)
    sign_wide("sign_shop_sweets2.png", "RAJASTHAN SWEETS", "PURE GHEE MITHAI", (228, 134, 42), (176, 68, 24),
              (255, 242, 200), title_col=(255, 250, 236), size=(1600, 150), icon=None)
    sign_wide("sign_shop_cyber.png", "HINDUSTAN CYBER CAFE", "PRINT • ONLINE FORMS", (22, 134, 150), (12, 82, 102),
              (250, 216, 86), size=(1600, 150), icon=None)
    sign_wide("sign_shop_general.png", "SAI MEDICAL & GENERAL", "MEDICINES • GROCERY", (32, 112, 96), (14, 72, 64),
              (250, 208, 84), size=(1600, 150), icon=None)
    sign_wide("sign_shop_electronics.png", "BHARAT ELECTRONICS", "TV • FRIDGE • AC", (28, 68, 136), (16, 38, 88),
              (250, 192, 54), size=(1600, 150), icon=None)
    sign_wide("sign_shop_boutique.png", "ANJALI BOUTIQUE", "DESIGNER WEAR", (172, 52, 92), (112, 26, 60),
              (252, 212, 140), size=(1600, 150), icon=None, font=FONT_SERIF)
    sign_wide("sign_shop_tiffin.png", "MUMBAI TIFFIN HOUSE", "HOMEMADE FOOD", (224, 108, 38), (150, 62, 24),
              (255, 232, 156), size=(1600, 150), icon=None)
    # Landmark signs
    sign_wide("sign_mall.png", "CITY CENTRE MALL", "SHOP • DINE • ENTERTAIN", (18, 24, 52), (42, 22, 74),
              (242, 78, 102), size=(1800, 200), icon=None)
    hoarding("sign_mall_hoarding.png", "CITY CENTRE MALL", "200+ Brands • Food Court • PVR Cinema",
             "Open 10 AM – 11 PM", (30, 22, 72), (16, 38, 86), (250, 92, 118))
    sign_wide("sign_warehouse.png", "PHONE SHOP SIMULATOR", "WAREHOUSE & LOGISTICS", (86, 98, 112), (44, 54, 68),
              (248, 164, 42), size=(1800, 170), icon=None)
    sign_wide("sign_auto_works.png", "SHREE RAM AUTO WORKS", "CAR SERVICE & SPARES", (182, 52, 38), (110, 26, 22),
              (248, 200, 82), size=(1600, 150), icon=None)
    sign_wide("sign_mandi.png", "NAGAR FRUIT & VEGETABLE MANDI", "FRESH EVERY MORNING", (40, 128, 66), (20, 80, 42),
              (252, 208, 72), size=(2000, 170), icon=None)
    sign_wide("sign_hospital.png", "AAROGYA HOSPITAL", "24x7 EMERGENCY & CARE", (226, 232, 232), (204, 220, 224),
              (206, 48, 48), title_col=(178, 34, 34), size=(1800, 190), icon=None)
    sign_wide("sign_school.png", "SUNRISE PUBLIC SCHOOL", "KNOWLEDGE • DISCIPLINE • VALUES", (242, 208, 78), (226, 168, 42),
              (24, 72, 132), title_col=(22, 52, 108), size=(1800, 190), icon=None)
    sign_wide("sign_ganpati.png", "GANPATI RESIDENCY", "2 & 3 BHK APARTMENTS", (166, 110, 72), (112, 68, 42),
              (252, 222, 162), size=(1600, 150), icon=None)
    sign_wide("sign_supermarket.png", "NAGAR SUPER BAZAAR", "GROCERY • HOME • MORE", (26, 114, 86), (14, 74, 58),
              (252, 206, 72), size=(1800, 170), icon=None)
    # Apartment / building panels (2:1)
    sign_panel("sign_gokul.png", "GOKUL HEIGHTS", "Premium 2 & 3 BHK Flats", (34, 82, 132), (20, 52, 92), (248, 196, 72),
               style="modern")
    sign_panel("sign_shanti.png", "SHANTI RESIDENCY", "Peaceful Family Living", (68, 134, 96), (30, 86, 62), (244, 224, 152))
    sign_panel("sign_sai.png", "SAI RESIDENCY", "2 BHK • 3 BHK • Shop", (124, 70, 138), (72, 38, 92), (250, 208, 112))
    sign_panel("sign_krishna.png", "KRISHNA APARTMENTS", "Luxury Floors & Parking", (26, 86, 118), (14, 52, 78), (252, 190, 70))
    sign_panel("sign_balaji.png", "BALAJI HOMES", "Shubh Aarambh, Sundar Jeevan", (172, 80, 46), (112, 44, 26), (255, 222, 156))
    sign_panel("sign_house.png", "SHARMA NIWAS", "Welcome Home", (72, 54, 42), (42, 30, 24), (244, 202, 116), size=(768, 256),
               style="modern", subtitle_col=(244, 202, 116))
    sign_panel("sign_park.png", "SHAHEED VEER SMRITI UDYAN", "Green Town • Clean Town", (38, 104, 62), (22, 72, 44),
               (250, 212, 96), size=(1024, 256), style="park")
    sign_panel("sign_autostand.png", "AUTO & TAXI STAND", "24x7 Local & Outstation", (224, 168, 34), (182, 120, 22),
               (36, 36, 38), size=(768, 256), title_col=(32, 32, 34), subtitle_col=(32, 32, 34))
    sign_panel("sign_busstand.png", "NAGAR BUS STAND", "City • District • Express", (40, 82, 128), (24, 52, 88),
               (246, 198, 82), size=(768, 256))
    # Direction boards
    direction_sign("direction_main.png", [("MAIN BAZAAR", "MG Road → City Centre")], bg=(22, 88, 132))
    direction_sign("direction_shop.png", [("PHONE SHOP SIMULATOR", "Shop • 50 m")], bg=(16, 44, 118))
    direction_sign("direction_warehouse.png", [("WAREHOUSE", "Station Road → 200 m")], bg=(90, 58, 26))
    direction_sign("direction_market.png", [("CITY CENTRE MALL", "Shopping • Food Court")], bg=(112, 30, 82))
    direction_sign("direction_station.png", [("STATION ROAD", "West Town")], bg=(22, 96, 72))
    direction_sign("direction_north.png", [("RING ROAD", "North Town")], bg=(22, 96, 72))
    # In-shop posters (portrait 2:3)
    def poster(filename, title, sub, bg1, bg2, accent, title_col=(255, 255, 255)):
        w, h = 512, 720
        im = gradient(w, h, bg1, bg2)
        d = ImageDraw.Draw(im)
        d.ellipse([-120, -120, 380, 380], fill=tuple(min(255, c + 22) for c in bg2))
        d.rounded_rectangle([14, 14, w - 15, h - 15], radius=24, outline=accent, width=8)
        # stylised phone
        px, py, pw, ph = 176, 150, 160, 300
        d.rounded_rectangle([px, py, px + pw, py + ph], radius=28, fill=(18, 22, 30), outline=accent, width=8)
        d.rounded_rectangle([px + 10, py + 24, px + pw - 10, py + ph - 24], radius=15,
                            fill=tuple(min(255, c + 50) for c in bg1))
        f1 = fit_font(d, title, w - 90, 92, FONT_BLACK)
        b1 = d.textbbox((0, 0), title, font=f1)
        d.text(((w - (b1[2] - b1[0])) / 2, 492), title, font=f1, fill=title_col)
        f2 = fit_font(d, sub, w - 92, 48, FONT_BOLD)
        b2 = d.textbbox((0, 0), sub, font=f2)
        d.text(((w - (b2[2] - b2[0])) / 2, 604), sub, font=f2, fill=accent)
        save(im, filename)

    poster("poster_5g.png", "5G READY", "From ₹8,999*", (14, 40, 112), (46, 22, 108), (255, 200, 54))
    poster("poster_emi.png", "0% EMI", "On all major cards", (156, 34, 42), (88, 16, 32), (255, 220, 120))
    poster("poster_accessories.png", "ACCESSORIES", "Cases • Cables • Chargers", (16, 112, 108), (10, 62, 74),
           (255, 210, 92))
    poster("poster_repair.png", "FAST REPAIR", "Screen • Battery • Water", (62, 44, 132), (32, 22, 80), (255, 166, 64))
    poster("poster_exchange.png", "EXCHANGE", "Best value for old phone", (208, 112, 34), (128, 58, 22), (255, 242, 200))
    # Simple shop interior sign names for wall display headers
    sign_panel("sign_display_header.png", "SMARTPHONES", "Latest 5G Models • All Brands", (20, 48, 112), (12, 28, 72),
               (255, 198, 52), size=(1024, 256), style="modern")
    sign_panel("sign_accessories_header.png", "ACCESSORIES & SERVICE", "Chargers • Cables • Cases • Repairs",
               (16, 96, 92), (10, 56, 60), (255, 210, 92), size=(1024, 256), style="modern")
    sign_wide("sign_billing.png", "BILLING & ORDERS", "Payments • EMI • Exchange", (20, 48, 112), (12, 28, 72),
              (255, 198, 52), size=(1200, 160), icon=None)
    sign_wide("sign_stockroom.png", "STOCK ROOM", "Storage & Packing", (66, 78, 92), (34, 42, 54),
              (248, 164, 42), size=(1200, 160), icon=None)
    # Additional hoardings
    hoarding("sign_hoarding_chai.png", "CHAI POINT", "Har Din Ki Naya Swad", "Only ₹15",
             (44, 102, 62), (22, 62, 40), (250, 210, 84))
    hoarding("sign_hoarding_jio.png", "DIGITAL INDIA", "UPI Payments Accepted Here", "Scan • Pay • Grow",
             (242, 140, 38), (184, 72, 26), (255, 246, 212))
    hoarding("sign_hoarding_offer.png", "MEGA SALE", "Smartphones from ₹7,999*", "Phone Shop Simulator, Main Bazaar",
             (154, 30, 46), (78, 16, 48), (255, 208, 76))


def main():
    print("Generating base textures...")
    build_base_textures()
    print("Generating plaster palette...")
    for i, (name, (col, seed)) in enumerate(PLASTERS.items()):
        plaster(name, col, seed)
    print("Generating signage...")
    make_signs()
    files = sorted(os.listdir(OUT))
    print(f"Done. {len(files)} textures written to {OUT}")


if __name__ == "__main__":
    main()
