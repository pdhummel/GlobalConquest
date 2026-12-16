"""UI art for the Global Conquest visual refresh: faction (team) emblems.

Each emblem keeps the motif of the original 1992 team icon (Amber Array = grid, Ocher Order =
stacked ranks, Magenta Mob = crowd, Cyan Circle = ring) and the original file's pixel size.

    python art-src/make_ui_art.py --icons tile --out <dir>     # tile | badge | ink
    python art-src/make_ui_art.py --sheet <file.png>           # all three variants side by side
"""
import argparse
import os
import sys

from PIL import Image, ImageDraw, ImageFilter

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from make_art import CONTENT, FACTIONS, INK, SS, down, mix, shade  # noqa: E402

ICONS = {  # file name -> faction
    "gc-amber-array": "amber",
    "gc-ocher-order": "ocher",
    "gc-magenta-mob": "magenta",
    "gc-cyan-circle": "cyan",
}


def P(*pts):
    return [(x * SS, y * SS) for x, y in pts]


# ----------------------------------------------------------------------------- motifs
# Each motif draws into a box (x0, y0, size) in icon pixels; `ink` is the main colour,
# `accent` a secondary tone.

def motif_array(d, x0, y0, s, ink, accent):
    # 4x4 grid of rounded squares receding toward the top-left, as in the original
    n = 4
    for r in range(n):
        for c in range(n):
            t = (r + c) / (2 * (n - 1))          # 0 at top-left, 1 at bottom-right
            cell = s / n
            size = cell * (0.38 + 0.5 * t)
            cx = x0 + cell * (c + 0.5) + cell * 0.12 * t
            cy = y0 + cell * (r + 0.5) + cell * 0.12 * t
            col = mix(accent, ink, t)
            d.rounded_rectangle(P((cx - size / 2, cy - size / 2), (cx + size / 2, cy + size / 2)),
                                radius=size * 0.22 * SS, fill=col)


def motif_order(d, x0, y0, s, ink, accent, colours=None):
    # four stacked ranks; the original used cream / red / brown / black bars
    colours = colours or [(250, 236, 150), (214, 52, 44), (142, 78, 34), (34, 30, 30)]
    h = s * 0.17
    gap = s * 0.07
    top = y0 + (s - (4 * h + 3 * gap)) / 2
    for i, col in enumerate(colours):
        y = top + i * (h + gap)
        d.rounded_rectangle(P((x0 + s * 0.08 + 1.2, y + 1.2), (x0 + s * 0.92 + 1.2, y + h + 1.2)),
                            radius=h * 0.4 * SS, fill=(0, 0, 0, 70))
        d.rounded_rectangle(P((x0 + s * 0.08, y), (x0 + s * 0.92, y + h)), radius=h * 0.4 * SS,
                            fill=col, outline=ink, width=max(1, int(0.9 * SS)))


def motif_mob(d, x0, y0, s, ink, accent):
    # a crowd of nine people, back rows smaller and lighter
    people = [(0.22, 0.30, 0.8), (0.50, 0.24, 0.8), (0.78, 0.30, 0.8),
              (0.10, 0.55, 0.9), (0.36, 0.50, 0.9), (0.64, 0.50, 0.9), (0.90, 0.55, 0.9),
              (0.25, 0.78, 1.0), (0.55, 0.78, 1.0), (0.82, 0.80, 1.0)]
    for fx, fy, k in people:
        cx, cy = x0 + fx * s, y0 + fy * s
        col = mix(accent, ink, (k - 0.8) / 0.2)
        r = s * 0.065 * k
        d.ellipse(P((cx - r, cy - r * 2.9), (cx + r, cy - r * 0.9)), fill=col)
        d.rounded_rectangle(P((cx - r * 1.5, cy - r * 0.3), (cx + r * 1.5, cy + r * 2.6)),
                            radius=r * 1.1 * SS, fill=col)


def motif_circle(d, x0, y0, s, ink, accent):
    cx, cy = x0 + s / 2, y0 + s / 2
    R, w = s * 0.44, s * 0.15
    d.ellipse(P((cx - R + 1.2, cy - R * 0.78 + 1.6), (cx + R + 1.2, cy + R * 0.78 + 1.6)),
              outline=(0, 0, 0, 70), width=int(w * SS))
    d.ellipse(P((cx - R, cy - R * 0.78), (cx + R, cy + R * 0.78)), outline=ink, width=int(w * SS))
    d.arc(P((cx - R + w * 0.3, cy - R * 0.78 + w * 0.3), (cx + R - w * 0.3, cy + R * 0.78 - w * 0.3)),
          200, 300, fill=accent, width=int(w * 0.35 * SS))


MOTIFS = {"amber": motif_array, "ocher": motif_order, "magenta": motif_mob, "cyan": motif_circle}


# ----------------------------------------------------------------------------- variants

def emblem(faction, variant, size):
    w, h = size
    col = FACTIONS[faction]
    img = Image.new("RGBA", (w * SS, h * SS), (0, 0, 0, 0))
    d = ImageDraw.Draw(img, "RGBA")
    s = min(w, h) * 0.78
    x0, y0 = (w - s) / 2, (h - s) / 2
    deep = shade(col, 0.42)
    if variant == "tile":
        # lighter rounded tile with a darker edge; motif in deep tones of the faction colour
        sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).rounded_rectangle(P((2, 3), (w - 1, h - 1)), radius=9 * SS, fill=(0, 0, 0, 90))
        img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(1.2 * SS)))
        d = ImageDraw.Draw(img, "RGBA")
        d.rounded_rectangle(P((1, 1), (w - 2, h - 3)), radius=9 * SS, fill=mix(col, (255, 255, 255), 0.55),
                            outline=shade(col, 0.6), width=int(1.4 * SS))
        ink, accent = INK, shade(col, 0.55)
    elif variant == "badge":
        R = min(w, h) / 2 - 2
        cx, cy = w / 2, h / 2
        sh = Image.new("RGBA", img.size, (0, 0, 0, 0))
        ImageDraw.Draw(sh).ellipse(P((cx - R + 1, cy - R + 2), (cx + R + 1, cy + R + 2)), fill=(0, 0, 0, 110))
        img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(1.2 * SS)))
        d = ImageDraw.Draw(img, "RGBA")
        d.ellipse(P((cx - R, cy - R), (cx + R, cy + R)), fill=INK)
        d.ellipse(P((cx - R + 2, cy - R + 2), (cx + R - 2, cy + R - 2)), fill=deep)
        d.ellipse(P((cx - R + 4.5, cy - R + 4.5), (cx + R - 4.5, cy + R - 4.5)), outline=col, width=int(1.2 * SS))
        s = R * 1.25
        x0, y0 = cx - s / 2, cy - s / 2
        ink, accent = (252, 250, 240), mix(col, (255, 255, 255), 0.35)
    else:  # ink: motif only, sits straight on the faction-coloured panel
        ink, accent = INK, shade(col, 0.55)
    if faction == "ocher" and variant == "badge":
        motif_order(d, x0, y0, s, INK, accent,
                    colours=[(252, 240, 170), (232, 80, 60), (190, 120, 60), (250, 250, 245)])
    else:
        MOTIFS[faction](d, x0, y0, s, ink, accent)
    return down(img, (w, h))


# ----------------------------------------------------------------------------- logo and menu backdrop

FONT_DIR = os.path.join(os.path.dirname(os.path.abspath(__file__)), "fonts")


def _spaced(draw, xy, text, font, spacing, fill):
    x, y = xy
    for ch in text:
        draw.text((x, y), ch, font=font, fill=fill)
        x += font.getlength(ch) + spacing


def _spaced_width(text, font, spacing):
    return sum(font.getlength(ch) for ch in text) + spacing * (len(text) - 1)


def logo(width=760, height=236):
    """Modern take on the 1992 logo: GLOBAL over a slab-serif CONQUEST with a warm gradient,
    a burnt-red 3D drop and faint blue lines behind (the old striped band)."""
    from PIL import ImageFont
    import numpy as np
    k = 4  # supersample
    W, H = width * k, height * k
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    slab = os.path.join(FONT_DIR, "AlfaSlabOne-Regular.ttf")
    big = ImageFont.truetype(slab, 120 * k)
    small = ImageFont.truetype(slab, 30 * k)
    word, sp = "CONQUEST", 2 * k
    tw = _spaced_width(word, big, sp)
    if tw > W - 40 * k:  # fit the width
        big = ImageFont.truetype(slab, int(120 * k * (W - 40 * k) / tw))
        tw = _spaced_width(word, big, sp)
    x0 = (W - tw) / 2
    top = 58 * k
    asc, desc = big.getmetrics()
    # faint blue lines behind the word
    d = ImageDraw.Draw(img)
    for i in range(6):
        y = top + 18 * k + i * 18 * k
        d.rectangle([20 * k, y, W - 20 * k, y + 3 * k], fill=(29, 74, 120, int(200 - i * 28)))
    # soft drop shadow
    sh = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    _spaced(ImageDraw.Draw(sh), (x0 + 12 * k, top - 0.12 * asc + 16 * k), word, big, sp, (0, 0, 0, 150))
    img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(10 * k)))
    # burnt-red extrusion, back to front
    d = ImageDraw.Draw(img)
    steps = 10
    for i in range(steps, 0, -1):
        t = i / steps
        col = mix((142, 36, 20), (62, 15, 8), t)
        _spaced(d, (x0 + i * k, top - 0.12 * asc + i * k), word, big, sp, col + (255,))
    # gradient face
    mask = Image.new("L", (W, H), 0)
    _spaced(ImageDraw.Draw(mask), (x0, top - 0.12 * asc), word, big, sp, 255)
    bbox = mask.getbbox()
    y0, y1 = bbox[1], bbox[3]
    stops = [(0.0, (255, 210, 74)), (0.40, (255, 154, 38)), (0.78, (232, 70, 30)), (1.0, (184, 38, 26))]
    grad = np.zeros((H, W, 3), np.float32)
    ys = np.clip((np.arange(H) - y0) / max(1, (y1 - y0)), 0, 1)
    for a, b in zip(stops[:-1], stops[1:]):
        sel = (ys >= a[0]) & (ys <= b[0])
        t = ((ys[sel] - a[0]) / (b[0] - a[0]))[:, None]
        grad[sel, :] = (np.array(a[1]) * (1 - t) + np.array(b[1]) * t)[:, None, :].repeat(1, axis=1)
    face = Image.fromarray(grad.astype(np.uint8), "RGB").convert("RGBA")
    face.putalpha(mask)
    img = Image.alpha_composite(img, face)
    # GLOBAL
    d = ImageDraw.Draw(img)
    gs = 22 * k
    gw = _spaced_width("GLOBAL", small, gs)
    gx = (W - gw) / 2
    _spaced(d, (gx, 6 * k + 2 * k), "GLOBAL", small, gs, (28, 42, 58, 255))
    _spaced(d, (gx, 6 * k), "GLOBAL", small, gs, (238, 242, 246, 255))
    return img.convert("RGBa").resize((width, height), Image.LANCZOS).convert("RGBA")


def menu_backdrop(width=1600, height=1000, seed=5):
    """A painted map scene from the real tiles and units, blurred and darkened."""
    import random
    import numpy as np
    from PIL import ImageEnhance
    from make_art import fbm
    L = lambda n: Image.open(os.path.join(CONTENT, n + ".png")).convert("RGBA")
    cols, rows = width // 54 + 3, height // 72 + 3
    nz, nz2 = fbm(64, 42, octaves=(3, 5, 9), weights=(0.6, 0.3, 0.1)), fbm(64, 77)
    img = Image.new("RGBA", (cols * 54 + 18, rows * 72 + 36), (10, 12, 16, 255))
    pos = lambda c, r: (c * 54, r * 72 + (36 if c % 2 else 0))
    land = []
    for r in range(rows):
        for c in range(cols):
            v, w = nz[int(r / rows * 63), int(c / cols * 63)], nz2[int(r / rows * 63), int(c / cols * 63)]
            t = ("sea" if v < 0.42 else "swamp" if v < 0.47 and w > 0.6 else "mountain" if v > 0.8
                 else "forest" if w > 0.62 else "desert" if w < 0.25 and v > 0.55 else "grass")
            img.alpha_composite(L(f"{t}-flat-hex-72x72").crop((0, 0, 72, 72)), pos(c, r))
            if t in ("grass", "forest", "desert"):
                land.append((c, r))
    rng = random.Random(seed)
    rng.shuffle(land)
    for n in ["capital-72x72", "city-hex-72x72", "town-hex-72x72", "village-hex-72x72", "village-hex-72x72",
              "town-hex-72x72", "amber-metro-72x72", "cyan-metro-72x72"]:
        img.alpha_composite(L(n), pos(*land.pop()))
    for n in ["amber-tank", "cyan-infantry", "magenta-tank", "ocher-infantry", "amber-infantry", "cyan-tank"]:
        x, y = pos(*land.pop())
        img.alpha_composite(L(n + "-48x48"), (x + 10, y + 9))
    img = img.crop((40, 40, 40 + width, 40 + height)).filter(ImageFilter.GaussianBlur(3))
    return ImageEnhance.Brightness(img.convert("RGB")).enhance(0.34)


def build(variant):
    out = {}
    for name, faction in ICONS.items():
        size = Image.open(os.path.join(CONTENT, name + ".png")).size
        out[name] = emblem(faction, variant, size)
    return out


def sheet(path):
    from PIL import ImageFont
    font = ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", 18) if os.name == "nt" else ImageFont.load_default()
    rows = [("Current", {n: Image.open(os.path.join(CONTENT, n + ".png")).convert("RGBA") for n in ICONS})]
    for v, label in (("tile", "1 - Tile"), ("badge", "2 - Badge"), ("ink", "3 - Ink on panel")):
        rows.append((label, build(v)))
    cw, ch = 170, 120
    img = Image.new("RGBA", (150 + 4 * cw, len(rows) * ch), (34, 36, 40, 255))
    d = ImageDraw.Draw(img)
    for r, (label, icons) in enumerate(rows):
        d.text((10, r * ch + 50), label, font=font, fill=(240, 240, 240))
        for c, (name, faction) in enumerate(ICONS.items()):
            x, y = 150 + c * cw, r * ch + 8
            d.rectangle([x, y, x + cw - 14, y + ch - 16], fill=FACTIONS[faction])
            ic = icons[name]
            img.alpha_composite(ic, (x + (cw - 14 - ic.width) // 2, y + (ch - 16 - ic.height) // 2))
    img.save(path)
    print("wrote", path)


# ----------------------------------------------------------------------------- app icon

def app_icon(size=256):
    """The window, taskbar and program icon (replaces MonoGame's default logo): "GC" in the
    logo's slab lettering, gold-to-red gradient and burnt-red depth, on a dark rounded tile
    with a faint globe behind it."""
    import math
    import numpy as np
    from PIL import ImageFont
    k = 4
    S = size * k
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    r_tile = S * 0.22
    d.rounded_rectangle([S * 0.02, S * 0.02, S * 0.98, S * 0.98], radius=r_tile, fill=(18, 22, 28, 255))
    d.rounded_rectangle([S * 0.02, S * 0.02, S * 0.98, S * 0.98], radius=r_tile,
                        outline=(58, 65, 77, 255), width=int(S * 0.012))
    # faint globe behind the letters
    cx = cy = S / 2
    R = S * 0.40
    g = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    gd = ImageDraw.Draw(g)
    line = (60, 110, 160, 150)
    w = max(int(S * 0.012), 1)
    gd.ellipse([cx - R, cy - R, cx + R, cy + R], outline=line, width=w)
    gd.ellipse([cx - R * 0.5, cy - R, cx + R * 0.5, cy + R], outline=line, width=w)
    gd.line([cx, cy - R, cx, cy + R], fill=line, width=w)
    for fy in (-0.5, 0.0, 0.5):
        y = cy + R * fy
        half = R * math.sqrt(1 - fy * fy)
        gd.line([cx - half, y, cx + half, y], fill=line, width=w)
    img = Image.alpha_composite(img, g)
    # GC in the logo's slab face
    slab = os.path.join(FONT_DIR, "AlfaSlabOne-Regular.ttf")
    font = ImageFont.truetype(slab, int(S * 0.50))
    text, sp = "GC", int(S * 0.005)
    tw = _spaced_width(text, font, sp)
    bbox = font.getbbox(text)
    th = bbox[3] - bbox[1]
    x0 = (S - tw) / 2 - S * 0.015
    y0 = (S - th) / 2 - bbox[1] - S * 0.02
    sh = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    _spaced(ImageDraw.Draw(sh), (x0 + S * 0.03, y0 + S * 0.04), text, font, sp, (0, 0, 0, 170))
    img = Image.alpha_composite(img, sh.filter(ImageFilter.GaussianBlur(S * 0.02)))
    d = ImageDraw.Draw(img)
    steps = 8
    for i in range(steps, 0, -1):
        t = i / steps
        col = mix((142, 36, 20), (62, 15, 8), t)
        off = i * S * 0.0045
        _spaced(d, (x0 + off, y0 + off), text, font, sp, col + (255,))
    mask = Image.new("L", (S, S), 0)
    _spaced(ImageDraw.Draw(mask), (x0, y0), text, font, sp, 255)
    mb = mask.getbbox()
    stops = [(0.0, (255, 210, 74)), (0.40, (255, 154, 38)), (0.78, (232, 70, 30)), (1.0, (184, 38, 26))]
    ys = np.clip((np.arange(S) - mb[1]) / max(1, mb[3] - mb[1]), 0, 1)
    grad = np.zeros((S, S, 3), np.float32)
    for a, b in zip(stops[:-1], stops[1:]):
        sel = (ys >= a[0]) & (ys <= b[0])
        t = ((ys[sel] - a[0]) / (b[0] - a[0]))[:, None]
        grad[sel, :] = (np.array(a[1]) * (1 - t) + np.array(b[1]) * t)[:, None, :]
    face = Image.fromarray(grad.astype(np.uint8), "RGB").convert("RGBA")
    face.putalpha(mask)
    img = Image.alpha_composite(img, face)
    return img.resize((size, size), Image.LANCZOS)


def _save_bmp_v5(img, path):
    """32-bit BMP with a BITMAPV5HEADER and an explicit alpha mask, like the original Icon.bmp,
    so the window icon keeps its transparency."""
    import struct
    img = img.convert("RGBA")
    w, h = img.size
    raw = img.tobytes("raw", "BGRA")
    rows = [raw[y * w * 4:(y + 1) * w * 4] for y in range(h)]
    pixels = b"".join(reversed(rows))          # bottom-up
    header_size = 124
    offset = 14 + header_size
    file_header = struct.pack("<2sIHHI", b"BM", offset + len(pixels), 0, 0, offset)
    v5 = struct.pack("<IiiHHIIiiII", header_size, w, h, 1, 32, 3, len(pixels), 2835, 2835, 0, 0)
    v5 += struct.pack("<IIII", 0x00FF0000, 0x0000FF00, 0x000000FF, 0xFF000000)   # R G B A masks
    v5 += b"BGRs"                               # LCS_sRGB colour space
    v5 += b"\x00" * 36                          # endpoints (unused for sRGB)
    v5 += struct.pack("<III", 0, 0, 0)          # gamma
    v5 += struct.pack("<IIII", 4, 0, 0, 0)      # intent, profile data, profile size, reserved
    assert len(v5) == header_size
    with open(path, "wb") as f:
        f.write(file_header + v5 + pixels)


def write_app_icon(folder):
    big = app_icon(256)
    _save_bmp_v5(big, os.path.join(folder, "Icon.bmp"))
    sizes = [16, 24, 32, 48, 64, 96, 128, 256]
    big.save(os.path.join(folder, "Icon.ico"), sizes=[(n, n) for n in sizes])
    print("wrote Icon.bmp and Icon.ico to", folder)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--icons", choices=["tile", "badge", "ink"])
    ap.add_argument("--out")
    ap.add_argument("--sheet")
    ap.add_argument("--menu", help="write the logo and menu backdrop into this folder")
    ap.add_argument("--app-icon", help="write Icon.bmp and Icon.ico (window and program icon) into this folder")
    a = ap.parse_args()
    if a.sheet:
        sheet(a.sheet)
    if a.icons and a.out:
        os.makedirs(a.out, exist_ok=True)
        for name, img in build(a.icons).items():
            img.save(os.path.join(a.out, name + ".png"))
        print("wrote icons to", a.out)
    if a.app_icon:
        write_app_icon(a.app_icon)
    if a.menu:
        logo().save(os.path.join(a.menu, "GC-cropped-intro_000.png"))
        menu_backdrop().save(os.path.join(a.menu, "menu-backdrop.png"))
        print("wrote logo and backdrop to", a.menu)


if __name__ == "__main__":
    main()
