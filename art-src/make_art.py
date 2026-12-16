"""Generate replacement map art for Global Conquest (visual refresh).

Every file keeps the exact name and pixel size of the original in Content/, so the game
loads it with no code change. Nothing here touches game logic.

    python art-src/make_art.py --style painted --out <dir>        # write the art
    python art-src/make_art.py --preview <file.png>               # before / A / B sample patch

All art is drawn by this script (no third-party images). Drawing happens at SS x size and is
downsampled, which gives clean anti-aliased edges at the small in-game sizes.
"""
import argparse
import math
import os
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
CONTENT = os.path.join(os.path.dirname(HERE), "Content")
SS = 8  # supersampling factor

# Faction colours, kept on the same hues as the original art and the UI panels.
FACTIONS = {
    "amber": (240, 222, 40),
    "cyan": (40, 205, 240),
    "magenta": (226, 60, 226),
    "ocher": (245, 140, 30),
}
GREY = (150, 150, 150)
INK = (22, 24, 28)

# Flat-top hex that tiles exactly with the engine's layout (72x72 cell, column step 54,
# odd columns shifted 36 down).
HEX = [(0, 36), (18, 0), (54, 0), (72, 36), (54, 72), (18, 72)]

# Round token geometry (48x48 sprite). The strength ring sits between RING_INNER and RING_OUTER;
# HexMapEngineAdapter.drawHealthRing draws frames of health-ring-sheet.png over the dark track.
TOKEN_C = 23.5
RING_OUTER = 20.8
RING_INNER = 18.1
RING_STEPS = 24
TRACK = (62, 64, 72)
# Images that are new (no original in Content/ to match the size of).
NEW_ASSETS = ({"health-ring-sheet"}
              | {f"{d}-tab-{v}" for d in ("northEast", "northWest", "southEast", "southWest")
                 for v in ("white", "capital", "amber", "cyan", "magenta", "ocher")}
              | {f"{d}-dock-{v}" for d in ("north", "south", "northEast", "northWest", "southEast", "southWest")
                 for v in ("white", "capital", "amber", "cyan", "magenta", "ocher")}
              | {"treaty-war", "treaty-cease-fire", "treaty-alliance", "treaty-team-mates", "plane-grounded",
                 "fx-burst", "hex-outline-white"}
              | {f"{c}-dug-in-infantry-48x48" for c in ("amber", "cyan", "magenta", "ocher", "grey")})


def ring_box(r):
    return (TOKEN_C - r, TOKEN_C - r), (TOKEN_C + r, TOKEN_C + r)


# ----------------------------------------------------------------------------- helpers

def down(img, size):
    """Downsample a supersampled RGBA image with correct alpha handling."""
    return img.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def fbm(n, seed, octaves=(3, 6, 12, 24), weights=(0.5, 0.25, 0.15, 0.1)):
    rng = np.random.default_rng(seed)
    acc = np.zeros((n, n), np.float32)
    for o, w in zip(octaves, weights):
        g = rng.random((o + 1, o + 1)).astype(np.float32)
        up = Image.fromarray((g * 255).astype(np.uint8)).resize((n, n), Image.BICUBIC)
        acc += w * (np.asarray(up, np.float32) / 255.0)
    acc -= acc.min()
    acc /= max(acc.max(), 1e-6)
    return acc


def hex_geometry(n):
    """Return (inside mask, distance-to-edge in tile pixels, light factor) for an n x n hex."""
    s = n / 72.0
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32)
    x = (xs + 0.5) / s
    y = (ys + 0.5) / s
    pts = HEX + [HEX[0]]
    dists = []
    lights = []
    # light from upper-left
    lx, ly = -0.6, -0.8
    for (x1, y1), (x2, y2) in zip(pts[:-1], pts[1:]):
        ex, ey = x2 - x1, y2 - y1
        ln = math.hypot(ex, ey)
        # inward normal for clockwise polygon in screen coords
        nx, ny = -ey / ln, ex / ln
        d = (x - x1) * nx + (y - y1) * ny
        dists.append(d)
        # edges whose outward normal faces the light are lit
        lights.append(-(nx * lx + ny * ly))
    D = np.stack(dists)
    inside = (D >= 0).all(axis=0)
    dist = D.min(axis=0)
    idx = D.argmin(axis=0)
    light = np.choose(idx, np.array(lights, np.float32)[:, None, None] * np.ones_like(D))
    return inside, dist, light


def finish_tile(rgb, style, n, border=(18, 22, 26)):
    """Apply hex mask, bevel and border line; return a 72x72 RGBA tile."""
    inside, dist, light = hex_geometry(n)
    rgb = rgb.astype(np.float32)
    bevel_w = 4.0 if style == "painted" else 2.5
    t = np.clip(1.0 - dist / bevel_w, 0, 1)
    rgb += (t * light * (38 if style == "painted" else 22))[..., None]
    # thin dark border so the grid stays readable
    line = np.clip(1.0 - (dist - 0.0) / 1.1, 0, 1)
    rgb = rgb * (1 - line[..., None] * 0.75) + np.array(border, np.float32) * line[..., None] * 0.75
    rgb = np.clip(rgb, 0, 255).astype(np.uint8)
    a = (inside * 255).astype(np.uint8)
    img = Image.fromarray(np.dstack([rgb, a]), "RGBA")
    return down(img, (72, 72))


def mix(c1, c2, t):
    return tuple(int(a + (b - a) * t) for a, b in zip(c1, c2))


def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c)


def colorize(base, noise, amount):
    base = np.array(base, np.float32)
    return base[None, None, :] * (1 + (noise[..., None] - 0.5) * amount)


# ----------------------------------------------------------------------------- terrain

def t_grass(style, n, seed):
    rng = random.Random(seed)
    if style == "painted":
        rgb = colorize((92, 146, 58), fbm(n, seed), 0.45)
        img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
        d = ImageDraw.Draw(img)
        for _ in range(120):
            x, y = rng.uniform(0, n), rng.uniform(0, n)
            h = rng.uniform(1.2, 2.6) * SS
            c = rng.choice([(120, 176, 74), (70, 118, 44), (134, 186, 86)])
            d.line([(x, y), (x + rng.uniform(-0.6, 0.6) * SS, y - h)], fill=c, width=int(0.5 * SS))
        return np.asarray(img)
    rgb = np.ones((n, n, 3), np.float32) * np.array((118, 170, 84), np.float32)
    img = Image.fromarray(rgb.astype(np.uint8))
    d = ImageDraw.Draw(img)
    for cx, cy in [(22, 26), (46, 44), (30, 54), (52, 20)]:
        for dx in (-2, 0, 2):
            d.line([((cx + dx) * SS, (cy + 2) * SS), ((cx + dx * 1.6) * SS, (cy - 2.5) * SS)],
                   fill=(92, 142, 64), width=int(0.9 * SS))
    return np.asarray(img)


PINE_GREENS = [(40, 104, 56), (46, 116, 60), (34, 92, 52), (52, 120, 64)]


def inside_hex(x, y, margin=0.0):
    pts = HEX + [HEX[0]]
    for (x1, y1), (x2, y2) in zip(pts[:-1], pts[1:]):
        ex, ey = x2 - x1, y2 - y1
        ln = math.hypot(ex, ey)
        if (x - x1) * (-ey / ln) + (y - y1) * (ex / ln) < margin:
            return False
    return True


def pine(d, x, y, h, w, base):
    """One pine: ground shadow, trunk, three tiers lit from the left."""
    light, dark, edge = shade(base, 1.35), shade(base, 0.72), shade(base, 0.45)
    d.ellipse(P((x - w * 0.5, y - 1.2), (x + w * 1.3, y + 2.4)), fill=(10, 26, 12, 120))
    d.rectangle(P((x - 0.9, y - 1.5), (x + 0.9, y + 1.6)), fill=(70, 50, 32))
    for k in range(3):
        tb = y - 1.2 - k * h * 0.26          # tier bottom
        tt = tb - h * (0.50 - k * 0.06)      # tier top
        hw = w * (1.0 - k * 0.26)
        sag = 1.1 - k * 0.3
        left = [(x, tt), (x - hw, tb), (x - hw * 0.45, tb + sag * 0.6), (x, tb + sag)]
        right = [(x, tt), (x, tb + sag), (x + hw * 0.45, tb + sag * 0.6), (x + hw, tb)]
        d.polygon(P(*left), fill=light)
        d.polygon(P(*right), fill=dark)
        d.line(P((x - hw, tb), (x - hw * 0.45, tb + sag * 0.6), (x, tb + sag),
                 (x + hw * 0.45, tb + sag * 0.6), (x + hw, tb), (x, tt), (x - hw, tb)),
               fill=edge, width=max(1, int(0.45 * SS)), joint="curve")


def t_forest(style, n, seed):
    rng = random.Random(seed)
    if style == "painted":
        # forest floor, then rows of pine trees seen from slightly above, back to front
        rgb = colorize((48, 82, 42), fbm(n, seed), 0.4)
        img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
        d = ImageDraw.Draw(img, "RGBA")
        trees = []
        for row, by in enumerate(np.arange(20, 70, 10.5)):
            for bx in np.arange(7 + (row % 2) * 6.5, 70, 13):
                x = bx + rng.uniform(-2.2, 2.2)
                y = by + rng.uniform(-1.5, 1.5)
                h = rng.uniform(19, 23)
                w = h * rng.uniform(0.34, 0.40)
                if inside_hex(x, y - h * 0.45, margin=3.5) and inside_hex(x, y + 1, margin=2):
                    trees.append((x, y, h, w, rng.choice(PINE_GREENS)))
        trees.sort(key=lambda t: t[1])
        for t in trees:
            pine(d, *t)
        return np.asarray(img.convert("RGB"))
    rgb = np.ones((n, n, 3), np.float32) * np.array((86, 140, 70), np.float32)
    img = Image.fromarray(rgb.astype(np.uint8))
    d = ImageDraw.Draw(img)
    for cx, cy, s in [(24, 30, 1.0), (46, 26, 1.15), (36, 50, 1.1), (54, 48, 0.9), (18, 50, 0.85)]:
        h, w = 15 * s, 8 * s
        d.rectangle([(cx - 1) * SS, (cy + h * 0.45) * SS, (cx + 1) * SS, (cy + h * 0.7) * SS], fill=(92, 66, 40))
        d.polygon([(cx * SS, (cy - h * 0.55) * SS), ((cx + w) * SS, (cy + h * 0.45) * SS),
                   ((cx - w) * SS, (cy + h * 0.45) * SS)], fill=(38, 98, 52))
        d.polygon([(cx * SS, (cy - h * 0.55) * SS), ((cx + w) * SS, (cy + h * 0.45) * SS),
                   (cx * SS, (cy + h * 0.45) * SS)], fill=(30, 82, 44))
    return np.asarray(img)


def t_mountain(style, n, seed):
    rng = random.Random(seed)
    painted = style == "painted"
    base = (128, 132, 86) if painted else (150, 160, 110)
    rgb = colorize(base, fbm(n, seed), 0.4 if painted else 0.0)
    img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img)
    peaks = [(28, 58, 22, 40), (48, 60, 20, 30), (16, 62, 12, 18)] if painted else [(30, 58, 22, 38), (50, 60, 18, 26)]
    peaks.sort(key=lambda p: p[1])
    for cx, by, hw, h in sorted(peaks, key=lambda p: -p[3]):
        top = (cx * SS, (by - h) * SS)
        left = ((cx - hw) * SS, by * SS)
        right = ((cx + hw) * SS, by * SS)
        mid = ((cx + hw * 0.15) * SS, by * SS)
        light_c, dark_c = ((176, 168, 150), (104, 96, 88)) if painted else ((170, 164, 150), (120, 114, 104))
        d.polygon([top, left, mid], fill=light_c)
        d.polygon([top, mid, right], fill=dark_c)
        # snow cap
        sh = h * 0.34
        sl = ((cx - hw * sh / h) * SS, (by - h + sh) * SS)
        sr = ((cx + hw * sh / h) * SS, (by - h + sh) * SS)
        jag = [sl, ((cx - hw * 0.18) * SS, (by - h + sh * 0.7) * SS), ((cx) * SS, (by - h + sh * 1.05) * SS),
               ((cx + hw * 0.2) * SS, (by - h + sh * 0.75) * SS), sr]
        d.polygon([top] + jag, fill=(244, 246, 250))
        d.polygon([top, (cx * SS, (by - h + sh * 1.05) * SS), ((cx + hw * 0.2) * SS, (by - h + sh * 0.75) * SS), sr],
                  fill=(206, 214, 228))
    return np.asarray(img)


def t_desert(style, n, seed):
    painted = style == "painted"
    ys, xs = np.mgrid[0:n, 0:n].astype(np.float32) / SS
    if painted:
        nz = fbm(n, seed)
        v = np.sin((ys * 0.55 + xs * 0.18 + nz * 7.0))
        rgb = colorize((226, 196, 130), nz, 0.18) * (1 + 0.08 * v[..., None])
        return np.clip(rgb, 0, 255)
    rgb = np.ones((n, n, 3), np.float32) * np.array((232, 206, 142), np.float32)
    img = Image.fromarray(rgb.astype(np.uint8))
    d = ImageDraw.Draw(img)
    for cy in (24, 40, 56):
        d.arc([10 * SS, (cy - 6) * SS, 62 * SS, (cy + 10) * SS], 200, 340, fill=(206, 176, 112), width=int(1.4 * SS))
    return np.asarray(img)


def t_swamp(style, n, seed):
    rng = random.Random(seed)
    painted = style == "painted"
    nz = fbm(n, seed + 7)
    if painted:
        rgb = colorize((104, 112, 62), fbm(n, seed), 0.35)
        water = np.clip((nz - 0.5) * 6, 0, 1)[..., None]
        rgb = rgb * (1 - water) + np.array((62, 98, 96), np.float32) * water
        img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
    else:
        img = Image.new("RGB", (n, n), (120, 136, 86))
        d0 = ImageDraw.Draw(img)
        d0.ellipse([16 * SS, 30 * SS, 44 * SS, 44 * SS], fill=(86, 132, 130))
        d0.ellipse([38 * SS, 46 * SS, 58 * SS, 56 * SS], fill=(86, 132, 130))
    d = ImageDraw.Draw(img)
    spots = [(rng.uniform(8, 64), rng.uniform(10, 66)) for _ in range(14)] if painted else [(18, 28), (50, 30), (28, 56), (56, 44)]
    for x, y in spots:
        for k in range(3):
            dx = (k - 1) * 1.6
            d.line([((x + dx) * SS, y * SS), ((x + dx * 1.8) * SS, (y - 5 - k % 2 * 1.5) * SS)],
                   fill=(56, 84, 40), width=int(0.8 * SS))
        d.ellipse([(x - 0.9) * SS, (y - 7) * SS, (x + 0.9) * SS, (y - 4.5) * SS], fill=(110, 78, 46))
    return np.asarray(img)


def t_sea(style, n, seed):
    rng = random.Random(seed)
    painted = style == "painted"
    if painted:
        rgb = colorize((34, 92, 168), fbm(n, seed), 0.35)
    else:
        rgb = np.ones((n, n, 3), np.float32) * np.array((60, 128, 200), np.float32)
    img = Image.fromarray(np.clip(rgb, 0, 255).astype(np.uint8))
    d = ImageDraw.Draw(img, "RGBA")
    waves = [(rng.uniform(10, 60), rng.uniform(10, 62)) for _ in range(7)] if painted else [(24, 28), (46, 46), (28, 54)]
    for x, y in waves:
        w = 5 if painted else 7
        col = (210, 232, 255, 110) if painted else (150, 196, 236, 255)
        d.arc([(x - w) * SS, (y - 2) * SS, x * SS, (y + 2) * SS], 200, 340, fill=col, width=int(0.9 * SS))
        d.arc([x * SS, (y - 2) * SS, (x + w) * SS, (y + 2) * SS], 200, 340, fill=col, width=int(0.9 * SS))
    return np.asarray(img.convert("RGB"))


def t_unknown(style, n, seed):
    if style == "painted":
        rgb = colorize((52, 56, 66), fbm(n, seed + 3), 0.35)
    else:
        rgb = np.ones((n, n, 3), np.float32) * np.array((70, 74, 84), np.float32)
    return np.clip(rgb, 0, 255)


TERRAIN = {
    "unknown-flat-hex-72x72": (t_unknown, 1),
    "sea-flat-hex-72x72": (t_sea, 2),
    "grass-flat-hex-72x72": (t_grass, 3),
    "mountain-flat-hex-72x72": (t_mountain, 4),
    "swamp-flat-hex-72x72": (t_swamp, 5),
    "forest-flat-hex-72x72": (t_forest, 6),
    "desert-flat-hex-72x72": (t_desert, 7),
}


# ----------------------------------------------------------------------------- burbs (transparent overlays)

def _canvas(w=72, h=72):
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def P(*pts):
    return [(x * SS, y * SS) for x, y in pts]


def ground_shadow(img, box, alpha=90):
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(sh).ellipse([v * SS for v in box], fill=(0, 0, 0, alpha))
    sh = sh.filter(ImageFilter.GaussianBlur(2.2 * SS))
    return Image.alpha_composite(sh, img)


def house(d, x, y, w, h, wall=(236, 226, 204), roof=(168, 70, 52)):
    d.rectangle(P((x, y), (x + w, y + h)), fill=wall, outline=INK, width=int(0.7 * SS))
    d.polygon(P((x - 1.2, y + 0.4), (x + w / 2, y - h * 0.75), (x + w + 1.2, y + 0.4)), fill=roof, outline=INK, width=int(0.7 * SS))
    d.rectangle(P((x + w * 0.4, y + h * 0.45), (x + w * 0.62, y + h)), fill=(92, 64, 44))


def tower(d, x, y, w, h, body, win=(250, 236, 170)):
    d.rectangle(P((x, y), (x + w, 60)), fill=body, outline=INK, width=int(0.7 * SS))
    d.rectangle(P((x + w * 0.62, y), (x + w, 60)), fill=shade(body, 0.78))
    for wy in np.arange(y + 2.5, 57, 3.4):
        for wx in np.arange(x + 1.6, x + w - 1.2, 2.6):
            d.rectangle(P((wx, wy), (wx + 1.1, wy + 1.4)), fill=win)


def burb_village():
    img, d = _canvas()
    house(d, 20, 40, 12, 10)
    house(d, 38, 34, 13, 11, roof=(150, 92, 56))
    house(d, 32, 48, 11, 9, roof=(180, 84, 60))
    return ground_shadow(img, (14, 46, 58, 62))


def burb_town():
    img, d = _canvas()
    # church
    d.rectangle(P((44, 30), (52, 54)), fill=(228, 220, 206), outline=INK, width=int(0.7 * SS))
    d.polygon(P((43, 30.5), (48, 14), (53, 30.5)), fill=(96, 104, 120), outline=INK, width=int(0.7 * SS))
    d.rectangle(P((46.6, 38), (49.4, 42)), fill=(70, 60, 52))
    house(d, 16, 40, 11, 10)
    house(d, 28, 36, 12, 11, roof=(150, 92, 56))
    house(d, 24, 49, 12, 9, roof=(180, 84, 60))
    house(d, 52, 44, 10, 9)
    return ground_shadow(img, (10, 48, 64, 64))


def burb_city():
    img, d = _canvas()
    tower(d, 18, 38, 9, 0, (150, 160, 176))
    tower(d, 26, 22, 10, 0, (120, 136, 160))
    tower(d, 35, 14, 9, 0, (176, 186, 200))
    tower(d, 43, 28, 10, 0, (132, 146, 168))
    tower(d, 52, 36, 8, 0, (160, 168, 184))
    d.line(P((39.5, 14), (39.5, 8)), fill=INK, width=int(0.8 * SS))
    return ground_shadow(img, (12, 52, 62, 66))


def burb_capital():
    img, d = _canvas()
    stone, dark = (238, 232, 216), (140, 34, 34)
    d.rectangle(P((14, 56), (58, 60)), fill=shade(stone, 0.85), outline=INK, width=int(0.7 * SS))
    d.rectangle(P((18, 52), (54, 56)), fill=stone, outline=INK, width=int(0.7 * SS))
    d.rectangle(P((20, 36), (52, 52)), fill=stone, outline=INK, width=int(0.7 * SS))
    for cx in np.arange(23, 51, 4.2):
        d.rectangle(P((cx, 38), (cx + 1.6, 51)), fill=shade(stone, 0.72))
    d.polygon(P((18, 36.5), (36, 28), (54, 36.5)), fill=stone, outline=INK, width=int(0.7 * SS))
    d.rectangle(P((30, 22), (42, 29)), fill=stone, outline=INK, width=int(0.7 * SS))
    d.pieslice(P((28, 12), (44, 30)), 180, 360, fill=(214, 182, 92), outline=INK, width=int(0.7 * SS))
    d.line(P((36, 12), (36, 3)), fill=INK, width=int(0.8 * SS))
    d.polygon(P((36, 3), (44, 5.2), (36, 7.4)), fill=dark)
    return ground_shadow(img, (10, 52, 62, 66))


def burb_metro(color):
    img, d = _canvas()
    # faction plinth: inset hex in the faction colour
    inset = [(36 + (x - 36) * 0.82, 36 + (y - 36) * 0.82) for x, y in HEX]
    d.polygon(P(*inset), fill=color + (230,), outline=INK, width=int(1.2 * SS))
    inner = [(36 + (x - 36) * 0.7, 36 + (y - 36) * 0.7) for x, y in HEX]
    d.polygon(P(*inner), outline=shade(color, 0.7) + (255,), width=int(0.8 * SS))
    body = mix(color, (60, 64, 74), 0.72)
    tower(d, 20, 36, 8, 0, body)
    tower(d, 27, 22, 9, 0, shade(body, 1.15))
    tower(d, 35, 14, 9, 0, body)
    tower(d, 43, 26, 9, 0, shade(body, 1.1))
    tower(d, 51, 38, 7, 0, body)
    return img


# Which edge of a suburb's hex faces its parent burb, by the suburb's direction from the parent
# (Map.DIRECTION_*). A suburb north of its parent touches it with its bottom edge, and so on.
TAB_EDGE = {
    "north": ((54, 72), (18, 72)),
    "south": ((18, 0), (54, 0)),
    "northEast": ((18, 72), (0, 36)),
    "northWest": ((72, 36), (54, 72)),
    "southEast": ((0, 36), (18, 0)),
    "southWest": ((54, 0), (72, 36)),
}
TAB_DIRECTIONS = list(TAB_EDGE)


def tab(direction, color, depth=10.0, trim=4.5):
    """Suburb/dock tab: a band along the hex edge that faces the parent burb, so a city or home
    base reads as one block with its suburbs. Works for all six neighbours."""
    img, d = _canvas()
    (x1, y1), (x2, y2) = TAB_EDGE[direction]
    ex, ey = x2 - x1, y2 - y1
    ln = math.hypot(ex, ey)
    ux, uy = ex / ln, ey / ln
    cx, cy = 36 - (x1 + x2) / 2, 36 - (y1 + y2) / 2        # toward the hex centre
    nl = math.hypot(cx, cy)
    nx, ny = cx / nl, cy / nl
    a = (x1 + ux * trim, y1 + uy * trim)
    b = (x2 - ux * trim, y2 - uy * trim)
    pts = [a, b, (b[0] + nx * depth - ux * 3, b[1] + ny * depth - uy * 3),
           (a[0] + nx * depth + ux * 3, a[1] + ny * depth + uy * 3)]
    d.polygon(P(*pts), fill=color + (255,), outline=INK, width=int(1.0 * SS))
    # light inner line so the band reads as a raised step
    hi = [(a[0] + nx * 2.2 + ux * 1.5, a[1] + ny * 2.2 + uy * 1.5), (b[0] + nx * 2.2 - ux * 1.5, b[1] + ny * 2.2 - uy * 1.5)]
    d.line(P(*hi), fill=mix(color, (255, 255, 255), 0.45) + (255,), width=int(1.0 * SS))
    return img


WOOD = (150, 108, 66)


def dock_tab(direction, color, depth=10.0, trim=4.5, pier=13.0, half=3.2):
    """Dock tab (a suburb on sea or swamp): the same band as tab(), plus a short wooden pier
    with two posts reaching into the hex, so ports read differently from land suburbs."""
    img = tab(direction, color, depth, trim)
    d = ImageDraw.Draw(img)
    (x1, y1), (x2, y2) = TAB_EDGE[direction]
    ex, ey = x2 - x1, y2 - y1
    ln = math.hypot(ex, ey)
    ux, uy = ex / ln, ey / ln
    cx, cy = 36 - (x1 + x2) / 2, 36 - (y1 + y2) / 2
    nl = math.hypot(cx, cy)
    nx, ny = cx / nl, cy / nl
    mx, my = (x1 + x2) / 2 + nx * (depth - 1.0), (y1 + y2) / 2 + ny * (depth - 1.0)   # inner edge of the band
    ex2, ey2 = mx + nx * pier, my + ny * pier
    deck = [(mx - ux * half, my - uy * half), (mx + ux * half, my + uy * half),
            (ex2 + ux * half, ey2 + uy * half), (ex2 - ux * half, ey2 - uy * half)]
    d.polygon(P(*deck), fill=WOOD + (255,), outline=INK, width=int(1.0 * SS))
    for t in (0.33, 0.62):   # planks
        px, py = mx + nx * pier * t, my + ny * pier * t
        d.line(P((px - ux * half, py - uy * half), (px + ux * half, py + uy * half)),
               fill=shade(WOOD, 0.6) + (255,), width=int(0.8 * SS))
    for side in (-1, 1):     # mooring posts at the far end
        qx, qy = ex2 + ux * side * (half + 0.6) - nx * 1.2, ey2 + uy * side * (half + 0.6) - ny * 1.2
        r = 1.5
        d.ellipse(P((qx - r, qy - r), (qx + r, qy + r)), fill=shade(WOOD, 0.55) + (255,), outline=INK, width=int(0.6 * SS))
    return img


def outline(color, width=3.2):
    img, d = _canvas()
    ins = [(36 + (x - 36) * 0.93, 36 + (y - 36) * 0.93) for x, y in HEX]
    d.polygon(P(*ins), outline=INK + (200,), width=int((width + 1.6) * SS))
    d.polygon(P(*ins), outline=color + (255,), width=int(width * SS))
    return img


# ----------------------------------------------------------------------------- unit silhouettes (100-unit design box)

def _q(ox, oy, k):
    return lambda *pts: [(ox + x * k, oy + y * k) for x, y in pts]


def sil_infantry(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    w = lambda v: max(1, int(v * k))
    d.line(q((47, 58), (60, 76), (64, 92)), fill=c, width=w(10), joint="curve")
    d.line(q((47, 58), (38, 76), (28, 90)), fill=c, width=w(10), joint="curve")
    d.polygon(q((36, 32), (58, 30), (56, 62), (38, 62)), fill=c)
    d.ellipse(q((38, 10), (58, 30)), fill=c)
    d.chord(q((34, 6), (62, 28)), 180, 360, fill=c)
    d.line(q((24, 52), (86, 32)), fill=c, width=w(6))
    d.line(q((54, 36), (70, 42)), fill=c, width=w(8))
    d.line(q((40, 38), (56, 48)), fill=c, width=w(8))


def sil_tank(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    d.rounded_rectangle(q((8, 60), (92, 84)), radius=12 * k, fill=c)
    for wx in (20, 35, 50, 65, 80):
        d.ellipse(q((wx - 5, 67), (wx + 5, 77)), fill=bg)
    d.polygon(q((14, 46), (86, 46), (94, 60), (6, 60)), fill=c)
    d.rounded_rectangle(q((30, 30), (64, 48)), radius=6 * k, fill=c)
    d.rectangle(q((62, 35), (98, 41)), fill=c)


def sil_battleship(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    d.polygon(q((2, 60), (98, 60), (88, 78), (12, 78)), fill=c)
    d.rectangle(q((38, 44), (62, 60)), fill=c)
    d.rectangle(q((44, 30), (56, 44)), fill=c)
    d.line(q((50, 14), (50, 30)), fill=c, width=max(1, int(3 * k)))
    d.line(q((44, 20), (56, 20)), fill=c, width=max(1, int(3 * k)))
    d.rounded_rectangle(q((16, 50), (30, 60)), radius=3 * k, fill=c)
    d.rectangle(q((4, 52), (18, 55)), fill=c)
    d.rounded_rectangle(q((70, 50), (84, 60)), radius=3 * k, fill=c)
    d.rectangle(q((82, 52), (96, 55)), fill=c)
    for px in (40, 52):
        d.ellipse(q((px, 64), (px + 5, 69)), fill=bg)


def sil_carrier(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    d.polygon(q((8, 62), (94, 62), (86, 80), (16, 80)), fill=c)
    d.rectangle(q((2, 56), (98, 63)), fill=c)
    d.rectangle(q((66, 36), (80, 56)), fill=c)
    d.line(q((73, 20), (73, 36)), fill=c, width=max(1, int(3 * k)))
    d.rectangle(q((69, 40), (77, 44)), fill=bg)
    # small jet on deck
    d.polygon(q((18, 54), (34, 54), (40, 51), (34, 48), (18, 48), (22, 51)), fill=c)
    d.polygon(q((26, 44), (32, 51), (26, 58)), fill=c)


def sil_sub(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    d.ellipse(q((6, 50), (94, 74)), fill=c)
    d.polygon(q((6, 62), (0, 52), (0, 72)), fill=c)
    d.rounded_rectangle(q((42, 34), (60, 54)), radius=4 * k, fill=c)
    d.line(q((52, 18), (52, 34)), fill=c, width=max(1, int(3 * k)))
    d.line(q((52, 19), (60, 19)), fill=c, width=max(1, int(3 * k)))
    for px in (24, 34, 66, 76):
        d.ellipse(q((px, 59), (px + 4, 63)), fill=bg)


def sil_spy(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    d.polygon(q((10, 98), (22, 64), (50, 72), (78, 64), (90, 98)), fill=c)
    d.ellipse(q((34, 36), (66, 74)), fill=c)
    d.rounded_rectangle(q((30, 10), (70, 40)), radius=10 * k, fill=c)
    d.ellipse(q((10, 32), (90, 46)), fill=c)
    d.rectangle(q((30, 30), (70, 35)), fill=bg)
    # dark glasses band on face
    d.rounded_rectangle(q((36, 48), (64, 56)), radius=3 * k, fill=bg)
    d.polygon(q((40, 74), (50, 88), (60, 74)), fill=bg)


def sil_comcen(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    d.rectangle(q((14, 62), (86, 90)), fill=c)
    d.polygon(q((10, 64), (50, 48), (90, 64)), fill=c)
    for wx in (24, 44, 64):
        d.rectangle(q((wx, 70), (wx + 10, 80)), fill=bg)
    d.line(q((50, 50), (50, 26)), fill=c, width=max(1, int(4 * k)))
    d.chord(q((30, 4), (70, 36)), 20, 200, fill=c)
    d.line(q((50, 20), (62, 10)), fill=c, width=max(1, int(3 * k)))


def sil_plane(d, ox, oy, k, c, bg):
    q = _q(ox, oy, k)
    d.ellipse(q((44, 2), (56, 98)), fill=c)
    d.polygon(q((2, 50), (46, 36), (54, 36), (98, 50), (98, 58), (54, 54), (46, 54), (2, 58)), fill=c)
    d.polygon(q((28, 86), (46, 80), (54, 80), (72, 86), (72, 92), (28, 92)), fill=c)


SILS = {
    "infantry": sil_infantry, "tank": sil_tank, "battleship": sil_battleship,
    "carrier": sil_carrier, "sub": sil_sub, "spy": sil_spy, "comcen": sil_comcen,
}


def badge(d, cx, cy, r, text, fill, fg, size):
    d.ellipse([(cx - r) * SS, (cy - r) * SS, (cx + r) * SS, (cy + r) * SS], fill=fill, outline=fg, width=int(0.9 * SS))
    font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", int(size * SS)) if os.name == "nt" else ImageFont.load_default()
    d.text((cx * SS, cy * SS + 0.3 * SS), text, font=font, fill=fg, anchor="mm")


def unit_token(kind, color, style, transport=False, decoy=False, dug_in=False):
    img, d = _canvas(48, 48)
    fill = color
    rim = shade(color, 0.62)
    # drop shadow
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sd = ImageDraw.Draw(sh)
    if style == "painted":
        sd.ellipse(P((4, 6), (46, 48)), fill=(0, 0, 0, 120))
    else:
        sd.rounded_rectangle(P((4, 6), (46, 47)), radius=7 * SS, fill=(0, 0, 0, 120))
    sh = sh.filter(ImageFilter.GaussianBlur(1.4 * SS))
    img = Image.alpha_composite(img, sh)
    d = ImageDraw.Draw(img)
    if style == "painted":
        # ink edge, dark health track (the game draws the coloured strength arc over it),
        # thin ink gap, then the faction-coloured face
        d.ellipse(P(*ring_box(21.5)), fill=INK)
        d.ellipse(P(*ring_box(RING_OUTER + 0.2)), fill=TRACK)
        d.ellipse(P(*ring_box(RING_INNER - 0.4)), fill=INK)
        d.ellipse(P(*ring_box(RING_INNER - 1.0)), fill=fill)
        # soft top highlight
        hl = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(hl).ellipse(P((9, 6.5), (38, 24)), fill=(255, 255, 255, 60))
        hl = hl.filter(ImageFilter.GaussianBlur(1.5 * SS))
        img = Image.alpha_composite(img, hl)
        d = ImageDraw.Draw(img)
        box, k = (8.5, 8.0), 0.30
    else:
        d.rounded_rectangle(P((2, 2), (45, 45)), radius=7 * SS, fill=INK)
        d.rounded_rectangle(P((3.6, 3.6), (43.4, 43.4)), radius=6 * SS, fill=fill)
        d.rounded_rectangle(P((3.6, 35), (43.4, 43.4)), radius=6 * SS, fill=rim)
        d.rectangle(P((3.6, 35), (43.4, 38)), fill=rim)
        box, k = (7.0, 3.8), 0.335
    SILS[kind](d, box[0] * SS, box[1] * SS, k * SS, INK, fill)
    if transport:
        badge(d, 38.5, 38.5, 6.6, "T", INK, fill, 8.5)
    if decoy:
        badge(d, 38.5, 9.5, 6.6, "D", (250, 250, 250), INK, 8.5)
    if dug_in:
        # a two-row sandbag wall across the lower face: the unit has dug in
        bag, bag_dark = (222, 198, 146), (160, 132, 86)
        rows = ((TOKEN_C + 9.6, (-12.6, -4.2, 4.2, 12.6)), (TOKEN_C + 4.4, (-8.4, 0.0, 8.4)))
        for cy, xs in rows:
            for dx in xs:
                cx = TOKEN_C + dx
                d.rounded_rectangle(P((cx - 4.5, cy - 2.9), (cx + 4.5, cy + 2.9)), radius=2.4 * SS,
                                    fill=bag, outline=INK, width=int(0.9 * SS))
                d.line(P((cx - 2.6, cy + 1.0), (cx + 2.6, cy + 1.0)), fill=bag_dark, width=int(0.7 * SS))
    return down(img, (48, 48))


def health_ring_sheet():
    """White strength arcs for the round tokens, tinted by the game.

    One 48x48 frame per step, RING_STEPS + 1 frames side by side: frame i fills i/RING_STEPS
    of the ring clockwise from 12 o'clock (frame 0 is empty)."""
    frames = []
    for i in range(RING_STEPS + 1):
        img, d = _canvas(48, 48)
        if i:
            end = -90 + 360.0 * i / RING_STEPS
            d.pieslice(P(*ring_box(RING_OUTER)), -90, end, fill=(255, 255, 255, 255))
            d.ellipse(P(*ring_box(RING_INNER)), fill=(0, 0, 0, 0))
        frames.append(down(img, (48, 48)))
    sheet = Image.new("RGBA", (48 * len(frames), 48), (0, 0, 0, 0))
    for i, f in enumerate(frames):
        sheet.paste(f, (48 * i, 0))
    return sheet


def plane_sprite(color):
    img, d = _canvas(30, 26)
    sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
    sil_plane(ImageDraw.Draw(sh), 3.6 * SS, 2.6 * SS, 0.23 * SS, (0, 0, 0, 150), None)
    sh = sh.filter(ImageFilter.GaussianBlur(0.8 * SS))
    img = Image.alpha_composite(img, sh)
    d = ImageDraw.Draw(img)
    # outline by drawing the silhouette slightly larger in ink, then the colour on top
    for ang in range(0, 360, 30):
        dx, dy = 1.25 * math.cos(math.radians(ang)), 1.25 * math.sin(math.radians(ang))
        sil_plane(d, (2.4 + dx) * SS, (1.2 + dy) * SS, 0.23 * SS, INK, None)
    sil_plane(d, 2.4 * SS, 1.2 * SS, 0.23 * SS, color, None)
    return down(img, (30, 26))


# Treaty badges for the faction cards. The original icons (swords, cease-fire, alliance,
# marriage) are black line art that vanishes on the dark cards, so each treaty gets a bold
# symbol drawn here, in the token style: a round chip in the treaty's colour with a soft top
# highlight, and a light symbol with an ink outline. The original PNGs are left as they are.
TREATY_BADGES = {
    "treaty-war": ("swords", (214, 64, 52)),
    "treaty-cease-fire": ("flag", (88, 156, 228)),
    "treaty-alliance": ("shields", (62, 170, 92)),
    "treaty-team-mates": ("team", (224, 168, 44)),
}

LIGHT = (246, 247, 250)
LIGHT_2 = (200, 208, 220)


def _rot(pts, ang, cx, cy):
    a = math.radians(ang)
    ca, sa = math.cos(a), math.sin(a)
    return [(cx + (x - cx) * ca - (y - cy) * sa, cy + (x - cx) * sa + (y - cy) * ca) for x, y in pts]


def _sym_swords(d):
    cx, cy = 28, 28
    blade = [(25.6, 10), (28, 6), (30.4, 10), (30.4, 32), (25.6, 32)]
    guard = [(20.5, 32), (35.5, 32), (35.5, 35.6), (20.5, 35.6)]
    grip = [(26.5, 35.6), (29.5, 35.6), (29.5, 42.5), (26.5, 42.5)]
    for ang in (-40, 40):
        d.polygon(P(*_rot(blade, ang, cx, cy)), fill=LIGHT)
        d.polygon(P(*_rot(guard, ang, cx, cy)), fill=(238, 192, 72))
        d.polygon(P(*_rot(grip, ang, cx, cy)), fill=(160, 104, 56))
        px, py = _rot([(28, 44.5)], ang, cx, cy)[0]
        d.ellipse(P((px - 2.6, py - 2.6), (px + 2.6, py + 2.6)), fill=(238, 192, 72))


def _sym_flag(d):
    # white flag of truce on a pole
    d.rounded_rectangle(P((17, 10), (20, 47)), radius=1.2 * SS, fill=LIGHT_2)
    d.ellipse(P((16.3, 8), (20.7, 12.4)), fill=(236, 190, 70))
    pts = [(20, 13)]
    for i in range(0, 21):
        x = 20 + i * 1.0
        pts.append((x, 13 + 1.8 * math.sin(i / 20 * 2 * math.pi)))
    for i in range(20, -1, -1):
        x = 20 + i * 1.0
        pts.append((x, 30 + 1.8 * math.sin(i / 20 * 2 * math.pi)))
    d.polygon(P(*pts), fill=LIGHT)


def _shield(cx, top, w, h):
    """Heater shield: flat top, straight sides, curving to a point at the bottom."""
    right = [(cx + w / 2, top)]
    x0, y0 = cx + w / 2, top + 0.38 * h
    x1, y1 = cx + w / 2, top + 0.80 * h      # curve control
    x2, y2 = cx, top + h
    for i in range(0, 17):
        t = i / 16
        right.append(((1 - t) ** 2 * x0 + 2 * (1 - t) * t * x1 + t * t * x2,
                      (1 - t) ** 2 * y0 + 2 * (1 - t) * t * y1 + t * t * y2))
    left = [(2 * cx - x, y) for x, y in reversed(right)]
    return right + left[1:]


def _sym_shields(d):
    d.polygon(P(*_shield(22, 12, 18, 26)), fill=LIGHT_2)
    d.polygon(P(*_shield(34, 17, 18, 26)), fill=LIGHT)
    # a band across the front shield, in the treaty colour
    d.rectangle(P((25.6, 22), (42.4, 26)), fill=(62, 170, 92))


def _sym_team(d):
    # two figures, shoulder to shoulder
    for cx, top, col in ((22, 12.5, LIGHT_2), (34, 15.5, LIGHT)):
        d.ellipse(P((cx - 5.2, top), (cx + 5.2, top + 10.4)), fill=col)
        d.chord(P((cx - 10, top + 12), (cx + 10, top + 34)), 180, 360, fill=col)


SYMBOLS = {"swords": _sym_swords, "flag": _sym_flag, "shields": _sym_shields, "team": _sym_team}


def treaty_badge(symbol, color, size=56):
    img, d = _canvas(size, size)
    # chip: ink edge, rim in the treaty colour, darker face, soft top highlight
    d.ellipse(P((1, 1), (size - 1, size - 1)), fill=INK)
    d.ellipse(P((2.6, 2.6), (size - 2.6, size - 2.6)), fill=color)
    d.ellipse(P((5.2, 5.2), (size - 5.2, size - 5.2)), fill=shade(color, 0.40))
    hl = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(hl).ellipse(P((10, 7), (46, 28)), fill=(255, 255, 255, 46))
    hl = hl.filter(ImageFilter.GaussianBlur(2.0 * SS))
    img = Image.alpha_composite(img, hl)
    # symbol on its own layer, then an ink outline and a small drop shadow under it
    sym = Image.new("RGBA", img.size, (0, 0, 0, 0))
    SYMBOLS[symbol](ImageDraw.Draw(sym))
    alpha = sym.split()[3]
    grown = alpha.filter(ImageFilter.MaxFilter(2 * int(1.1 * SS) + 1))
    shadow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    shadow.putalpha(grown.point(lambda v: v * 110 // 255))
    shadow = shadow.filter(ImageFilter.GaussianBlur(0.8 * SS))
    img.alpha_composite(shadow, (0, int(1.0 * SS)))
    ink = Image.new("RGBA", img.size, INK + (0,))
    ink.putalpha(grown)
    img = Image.alpha_composite(img, ink)
    img = Image.alpha_composite(img, sym)
    # keep everything inside the chip
    mask = Image.new("L", img.size, 0)
    ImageDraw.Draw(mask).ellipse(P((1, 1), (size - 1, size - 1)), fill=255)
    out = Image.new("RGBA", img.size, (0, 0, 0, 0))
    out.paste(img, (0, 0), mask)
    return down(out, (size, size))


def plane_grounded_badge():
    """Small hourglass badge drawn beside a plane that has flown and is grounded."""
    img, d = _canvas(16, 16)
    d.ellipse(P((0.5, 0.5), (15.5, 15.5)), fill=INK)
    d.ellipse(P((1.6, 1.6), (14.4, 14.4)), fill=(60, 66, 78), outline=(250, 250, 250), width=int(1.0 * SS))
    glass = (250, 250, 250)
    d.polygon(P((5, 4.2), (11, 4.2), (8, 8)), fill=glass)
    d.polygon(P((8, 8), (5, 11.8), (11, 11.8)), fill=glass)
    d.line(P((4.6, 4.2), (11.4, 4.2)), fill=glass, width=int(1.0 * SS))
    d.line(P((4.6, 11.8), (11.4, 11.8)), fill=glass, width=int(1.0 * SS))
    return down(img, (16, 16))


def _outlined(draw_fn, w, h, ink_px=1.0, shadow=True):
    """Draw a symbol on its own layer, then add an ink outline and a soft drop shadow."""
    img, _ = _canvas(w, h)
    sym = Image.new("RGBA", img.size, (0, 0, 0, 0))
    draw_fn(ImageDraw.Draw(sym))
    grown = sym.split()[3].filter(ImageFilter.MaxFilter(2 * int(ink_px * SS) + 1))
    if shadow:
        sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
        sh.putalpha(grown.point(lambda v: v * 120 // 255))
        sh = sh.filter(ImageFilter.GaussianBlur(0.9 * SS))
        img.alpha_composite(sh, (int(0.6 * SS), int(1.2 * SS)))
    ink = Image.new("RGBA", img.size, INK + (0,))
    ink.putalpha(grown)
    img = Image.alpha_composite(img, ink)
    img = Image.alpha_composite(img, sym)
    return down(img, (w, h))


def resource_oil():
    """Oil (fuel): a derrick, as in the original icon, drawn bold for the painted map."""
    steel, steel_hi, dark = (92, 98, 110), (150, 158, 172), (40, 42, 48)

    def draw(d):
        # tower legs and cross braces
        d.polygon(P((9, 26), (13.2, 5), (16.8, 5), (21, 26), (18.6, 26), (15.6, 8), (14.4, 8), (11.4, 26)), fill=steel)
        for y0, y1 in ((9, 14), (14, 19.5), (19.5, 25)):
            l0 = 13.2 - (y0 - 5) * 0.2
            r0 = 16.8 + (y0 - 5) * 0.2
            l1 = 13.2 - (y1 - 5) * 0.2
            r1 = 16.8 + (y1 - 5) * 0.2
            d.line(P((l0 + 0.8, y0), (r1 - 0.8, y1)), fill=steel_hi, width=int(1.0 * SS))
            d.line(P((r0 - 0.8, y0), (l1 + 0.8, y1)), fill=steel_hi, width=int(1.0 * SS))
        d.rectangle(P((12.4, 3.4), (17.6, 5.4)), fill=steel_hi)
        # base slab
        d.rounded_rectangle(P((6.5, 25.5), (23.5, 28)), radius=0.8 * SS, fill=dark)
        # an oil drop at the foot
        d.ellipse(P((20.8, 17.6), (26.4, 23.2)), fill=(22, 22, 26))
        d.polygon(P((21.1, 19.4), (23.6, 13.6), (26.1, 19.4)), fill=(22, 22, 26))
        d.ellipse(P((22.0, 18.6), (23.4, 20.2)), fill=(170, 180, 200))
    return _outlined(draw, 30, 30)


def resource_gold():
    """Minerals: a mine cart heaped with gold, as in the original icon, drawn bold."""
    cart, cart_hi, gold, gold_hi = (120, 84, 54), (168, 122, 80), (240, 190, 40), (255, 238, 140)

    def draw(d):
        # gold heap above the cart
        d.ellipse(P((5.5, 8.5), (24.5, 19)), fill=gold)
        for cx, cy, r in ((10, 12, 2.3), (15, 10.2, 2.6), (20, 12.4, 2.2), (13, 14.5, 1.8), (18, 15, 1.8)):
            d.ellipse(P((cx - r, cy - r), (cx + r, cy + r)), fill=gold_hi if cy < 12 else gold)
        # cart body
        d.polygon(P((4.5, 14.5), (25.5, 14.5), (23, 23.5), (7, 23.5)), fill=cart)
        d.rectangle(P((4.5, 14.5), (25.5, 16.6)), fill=cart_hi)
        d.line(P((11, 16.6), (11.6, 23.4)), fill=cart_hi, width=int(0.9 * SS))
        d.line(P((19, 16.6), (18.4, 23.4)), fill=cart_hi, width=int(0.9 * SS))
        # wheels and rail
        d.rectangle(P((3, 26.6), (27, 27.6)), fill=(70, 72, 80))
        for cx in (10, 20):
            d.ellipse(P((cx - 2.6, 22.3), (cx + 2.6, 27.5)), fill=(58, 60, 68))
            d.ellipse(P((cx - 1.0, 23.9), (cx + 1.0, 25.9)), fill=(150, 156, 168))
        # sparkles
        for cx, cy in ((8, 6), (23, 5.5)):
            d.polygon(P((cx, cy - 2.2), (cx + 0.6, cy - 0.6), (cx + 2.2, cy), (cx + 0.6, cy + 0.6),
                        (cx, cy + 2.2), (cx - 0.6, cy + 0.6), (cx - 2.2, cy), (cx - 0.6, cy - 0.6)), fill=gold_hi)
    return _outlined(draw, 30, 30)


def fx_burst():
    """White hit burst (tinted by the game): a soft glow with a spiky star on top."""
    img, d = _canvas(64, 64)
    glow = Image.new("RGBA", img.size, (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse(P((10, 10), (54, 54)), fill=(255, 255, 255, 150))
    glow = glow.filter(ImageFilter.GaussianBlur(5 * SS))
    img = Image.alpha_composite(img, glow)
    d = ImageDraw.Draw(img)
    pts = []
    rng = random.Random(7)
    for i in range(24):
        a = math.radians(i * 15)
        r = (27 if i % 2 == 0 else 11) * (0.85 + 0.25 * rng.random() if i % 2 == 0 else 1)
        pts.append((32 + r * math.cos(a), 32 + r * math.sin(a)))
    d.polygon(P(*pts), fill=(255, 255, 255, 235))
    d.ellipse(P((22, 22), (42, 42)), fill=(255, 255, 255, 255))
    return down(img, (64, 64))


# ----------------------------------------------------------------------------- build

UNIT_KINDS = {
    "infantry": ("infantry", False, False),
    "tank": ("tank", False, False),
    "transport-infantry": ("infantry", True, False),
    "transport-tank": ("tank", True, False),
    "battleship": ("battleship", False, False),
    "carrier": ("carrier", False, False),
    "sub": ("sub", False, False),
    "spy": ("spy", False, False),
    "comcen": ("comcen", False, False),
    "decoy-comcen": ("comcen", False, True),
}


def build(style, units=None):
    """Return {filename_without_ext: Image} for every replaced asset.

    style sets the terrain look; units (default: same as style) sets the token look."""
    units = units or style
    out = {}
    n = 72 * SS
    for name, (fn, seed) in TERRAIN.items():
        out[name] = finish_tile(fn(style, n, seed), style, n)
    out["DarkGrass_72x72"] = finish_tile(t_grass(style, n, 11) * 0.7, style, n)

    burbs = {"village-hex-72x72": burb_village, "town-hex-72x72": burb_town,
             "city-hex-72x72": burb_city, "capital-72x72": burb_capital}
    for name, fn in burbs.items():
        out[name] = down(fn(), (72, 72))
    for fac, col in FACTIONS.items():
        out[f"{fac}-metro-72x72"] = down(burb_metro(col), (72, 72))
        for direction in TAB_DIRECTIONS:
            out[f"{direction}-tab-{fac}"] = down(tab(direction, col), (72, 72))
            out[f"{direction}-dock-{fac}"] = down(dock_tab(direction, col), (72, 72))
        cap = fac.capitalize()
        out[f"{cap}HexagonOutline_72x72"] = down(outline(col), (72, 72))
        for unit, (kind, tr, dc) in UNIT_KINDS.items():
            out[f"{fac}-{unit}-48x48"] = unit_token(kind, col, units, tr, dc)
        out[f"{fac}-plane-black-30px"] = plane_sprite(col)
        out[f"{fac}-dug-in-infantry-48x48"] = unit_token("infantry", col, units, dug_in=True)
    for direction in TAB_DIRECTIONS:
        out[f"{direction}-tab-white"] = down(tab(direction, (236, 236, 236)), (72, 72))
        out[f"{direction}-tab-capital"] = down(tab(direction, (150, 36, 36)), (72, 72))
        out[f"{direction}-dock-white"] = down(dock_tab(direction, (236, 236, 236)), (72, 72))
        out[f"{direction}-dock-capital"] = down(dock_tab(direction, (150, 36, 36)), (72, 72))
    out["YellowHexagonOutline_72x72"] = down(outline((255, 244, 120), 2.6), (72, 72))
    out["grey-infantry-48x48"] = unit_token("infantry", GREY, units)
    out["grey-transport-infantry-48x48"] = unit_token("infantry", GREY, units, transport=True)
    out["grey-dug-in-infantry-48x48"] = unit_token("infantry", GREY, units, dug_in=True)
    out["health-ring-sheet"] = health_ring_sheet()
    for name, (symbol, col) in TREATY_BADGES.items():
        out[name] = treaty_badge(symbol, col)
    out["plane-grounded"] = plane_grounded_badge()
    out["oil"] = resource_oil()
    out["gold-mining-cart"] = resource_gold()
    out["fx-burst"] = fx_burst()
    out["hex-outline-white"] = down(outline((255, 255, 255), 2.6), (72, 72))
    return out


def check_sizes(art):
    bad = []
    for name, img in art.items():
        if name in NEW_ASSETS:
            continue
        src = os.path.join(CONTENT, name + ".png")
        if not os.path.exists(src):
            bad.append(f"{name}: no original in Content/")
            continue
        w, h = Image.open(src).size
        # forest/mountain originals are 74 wide but the engine only samples 72x72
        if img.size != (w, h) and not (img.size == (72, 72) and (w, h) == (74, 72)):
            bad.append(f"{name}: {img.size} vs original {(w, h)}")
    return bad


# ----------------------------------------------------------------------------- preview

SAMPLE = [
    "SSSSSSSSGGFFS",
    "SSSGGGMMGGFFS",
    "SSGGFFGMMGDDS",
    "SWWGGGGGDDDDU",
    "SSWGFGGGGDDUU",
    "SSSSGGGSSSUUU",
]
TCODE = {"S": "sea-flat-hex-72x72", "G": "grass-flat-hex-72x72", "F": "forest-flat-hex-72x72",
         "M": "mountain-flat-hex-72x72", "D": "desert-flat-hex-72x72", "W": "swamp-flat-hex-72x72",
         "U": "unknown-flat-hex-72x72"}


def compose(get):
    rows, cols = len(SAMPLE), len(SAMPLE[0])
    W, H = cols * 54 + 18 + 8, rows * 72 + 36 + 8
    img = Image.new("RGBA", (W, H), (0, 0, 0, 255))

    def pos(c, r):
        return 4 + c * 54, 4 + r * 72 + (36 if c % 2 else 0)

    def put(name, c, r, dx=0, dy=0, crop=None):
        t = get(name)
        if crop:
            t = t.crop((0, 0) + crop)
        x, y = pos(c, r)
        img.alpha_composite(t, (x + dx, y + dy))

    for r, row in enumerate(SAMPLE):
        for c, ch in enumerate(row):
            put(TCODE[ch], c, r, crop=(72, 72))
    put("village-hex-72x72", 4, 2)
    put("town-hex-72x72", 6, 3)
    put("YellowHexagonOutline_72x72", 6, 3)
    put("city-hex-72x72", 8, 1)
    put("CyanHexagonOutline_72x72", 8, 1)
    put("south-tab-cyan", 8, 2)
    put("capital-72x72", 3, 4)
    put("AmberHexagonOutline_72x72", 3, 4)
    put("ocher-metro-72x72", 10, 2)
    put("north-tab-ocher", 10, 1)
    put("magenta-metro-72x72", 5, 1)
    put("amber-infantry-48x48", 4, 3, 10, 9)
    put("amber-tank-48x48", 3, 2, 10, 9)
    put("amber-comcen-48x48", 2, 1, 10, 9)
    put("amber-plane-black-30px", 2, 1, 40, 3)  # stationed on a unit: top-right corner
    put("cyan-battleship-48x48", 1, 4, 10, 9)
    put("cyan-sub-48x48", 0, 1, 10, 9)
    put("magenta-carrier-48x48", 7, 5, 10, 9)
    put("magenta-transport-tank-48x48", 9, 5, 10, 9)
    put("ocher-spy-48x48", 9, 3, 10, 9)
    put("ocher-tank-48x48", 11, 3, 10, 9)
    put("grey-infantry-48x48", 5, 2, 10, 9)
    put("cyan-plane-black-30px", 12, 0, 20, 19)
    return img


OPTIONS = [
    ("painted", "painted", "A - Painted terrain, round tokens"),
    ("clean", "clean", "B - Clean terrain, square counters"),
    ("painted", "clean", "C - Painted terrain, square counters"),
    ("clean", "painted", "D - Clean terrain, round tokens"),
]


def preview(path):
    orig_cache = {}

    def orig(name):
        if name not in orig_cache:
            orig_cache[name] = Image.open(os.path.join(CONTENT, name + ".png")).convert("RGBA")
        return orig_cache[name]

    panels = [("Current (v0.9.1)", compose(orig))]
    for terrain, units, label in OPTIONS:
        art = build(terrain, units)
        panels.append((label, compose(lambda n, a=art: a.get(n) or orig(n))))
        bad = check_sizes(art)
        if bad:
            print("SIZE MISMATCH", label, bad)
    font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 22) if os.name == "nt" else ImageFont.load_default()
    pw, ph = panels[0][1].size
    gap, head = 16, 40
    cols = 2
    rows = (len(panels) + 1) // cols
    sheet = Image.new("RGBA", (cols * pw + gap, rows * (ph + head)), (34, 36, 40, 255))
    d = ImageDraw.Draw(sheet)
    for i, (label, p) in enumerate(panels):
        x = (i % cols) * (pw + gap)
        y = (i // cols) * (ph + head)
        d.text((x + 8, y + 8), label, font=font, fill=(240, 240, 240))
        sheet.alpha_composite(p, (x, y + head))
    sheet.save(path)
    # 2x close-up of the same corner of each option
    crop = (0, 40, 400, 400)
    cw, ch = (crop[2] - crop[0]) * 2, (crop[3] - crop[1]) * 2
    zoom = Image.new("RGBA", (2 * cw + gap, 2 * (ch + head)), (34, 36, 40, 255))
    dz = ImageDraw.Draw(zoom)
    for i, (label, p) in enumerate(panels[1:]):
        x = (i % 2) * (cw + gap)
        y = (i // 2) * (ch + head)
        dz.text((x + 8, y + 8), label, font=font, fill=(240, 240, 240))
        zoom.alpha_composite(p.crop(crop).resize((cw, ch), Image.NEAREST), (x, y + head))
    zpath = os.path.splitext(path)[0] + "-zoom.png"
    zoom.save(zpath)
    print("wrote", path, "and", zpath)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--style", choices=["painted", "clean"], default="painted", help="terrain look")
    ap.add_argument("--units", choices=["painted", "clean"], help="token look (default: same as --style)")
    ap.add_argument("--out", help="folder to write PNGs into")
    ap.add_argument("--preview", help="write a before/A/B comparison image")
    a = ap.parse_args()
    if a.preview:
        preview(a.preview)
    if a.out:
        art = build(a.style, a.units)
        bad = check_sizes(art)
        if bad:
            raise SystemExit("size mismatch: " + "; ".join(bad))
        os.makedirs(a.out, exist_ok=True)
        for name, img in art.items():
            img.save(os.path.join(a.out, name + ".png"))
        print(f"wrote {len(art)} files to {a.out}")


if __name__ == "__main__":
    main()
