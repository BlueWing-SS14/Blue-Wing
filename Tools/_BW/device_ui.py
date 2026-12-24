# SPDX-License-Identifier: AGPL-3.0-or-later
# /// script
# dependencies = ["pillow>=10"]
# ///
"""
Generates the pixel-art textures of the Blue Wing "device" UI style.

Everything is drawn at 1x and saved doubled with nearest neighbour, so the game can use the textures as plain
nine-patches without any texture scale. Keys and other tinted parts are greyscale: the stylesheet colours them.

Run from the repository root: uv run Tools/_BW/device_ui.py
"""
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Resources/Textures/_BW/Interface/Device"
HUD_OUT = ROOT / "Resources/Textures/_BW/Interface/DeviceHud"
SCALE = 2

# Painted surfaces. Keep in sync with DevicePalettes.cs.
OUTLINE = "#08090A"
HOUSING, HOUSING_HI, HOUSING_LO, HOUSING_WORN = "#25272A", "#34373A", "#17181A", "#3C3F42"
SCREW, SCREW_SLOT = "#3E4144", "#141516"
PLATE, PLATE_HI, PLATE_LO = "#1D1F21", "#2C2E31", "#121314"
HEADER, HEADER_HI = "#151617", "#2B2D2F"
SCREEN, SCREEN_LINE, SCREEN_RIM_LO, SCREEN_RIM_HI = "#0B0F0C", "#0E1410", "#050706", "#2E3230"
WELL = "#0C0D0D"
# Console glass, see TerminalPalette in TerminalStylesheet.cs.
GLASS, TERMINAL_DIM, TERMINAL_BRIGHT = "#080B09", "#6F9069", "#C3DFB6"
ACCENT, ACCENT_DIM = "#88AEBB", "#456270"
LED_GREEN, LED_RED, LED_AMBER = "#79B06A", "#C0463A", "#D39A45"
KEY_RED = "#5E2623"
# Bodies of the different kinds of equipment, and the parts mounted on them.
# Shells stand well apart from the black glass and the dark keys on them. SLATE is the dark one, for medical handhelds.
CABINET, MACHINE, HANDHELD, SLATE, FOLDER, SHEET = "#474B50", "#414A52", "#505357", "#2A2D30", "#2A3138", "#858D90"
SHELL_PLATE, SHELL_RIM = "#36393D", "#1A1C1F"
DIAL, DIAL_EDGE = "#737B7C", "#525A5C"
MAKER_PLATE = "#7F8583"
CANVAS, POCKET, THREAD = "#2B2D26", "#3A3C32", "#8C8468"
BAKELITE, COPPER = "#111315", "#8A5F3C"


def rgba(h, a=255):
    h = h.lstrip("#")
    return tuple(int(h[i:i + 2], 16) for i in (0, 2, 4)) + (a,)


def grey(v):
    """Greyscale level for tinted textures, 1.0 = white."""
    g = max(0, min(255, round(v * 255)))
    return g, g, g, 255


def shade(colour, k):
    r, g, b, a = rgba(colour) if isinstance(colour, str) else colour
    f = lambda c: max(0, min(255, round(c * k)))
    return f(r), f(g), f(b), a


def new(w, h, fill=(0, 0, 0, 0)):
    return Image.new("RGBA", (w, h), rgba(fill) if isinstance(fill, str) else fill)


def save(img, name):
    OUT.mkdir(parents=True, exist_ok=True)
    img.resize((img.width * SCALE, img.height * SCALE), Image.NEAREST).save(OUT / name)


# ---------------------------------------------------------------- keys

FACE = 0.78  # the stylesheet divides key colours by this, so a tint lands on the face as is


def key(w, h, lip, pressed=False):
    """
    A key seen slightly from above: bright top edge, face, bright rim, darker front lip. A pressed key loses
    one row on top (it sank) and most of its lip.
    """
    img = new(w, h)
    px = img.load()
    top = 1 if pressed else 0
    lip = max(1, lip - 1) if pressed else lip
    face_end = h - 1 - lip  # first lip row
    for y in range(top, h):
        for x in range(w):
            if x in (0, w - 1) and y in (top, h - 1):
                continue
            if x in (0, w - 1) or y in (top, h - 1):
                px[x, y] = rgba(OUTLINE)
            elif y >= face_end:
                px[x, y] = grey(0.44 if x in (1, w - 2) else 0.5)
            elif y == face_end - 1:
                px[x, y] = grey(0.88)
            elif y == top + 1:
                px[x, y] = grey(0.62 if pressed else 1.0)
            elif x == 1:
                px[x, y] = grey(0.7 if pressed else 0.9)
            elif x == w - 2:
                px[x, y] = grey(0.66)
            else:
                px[x, y] = grey(FACE)
    return img


def close_key():
    img = key(11, 11, 2)
    tinted = Image.new("RGBA", img.size)
    tp, sp = tinted.load(), img.load()
    r, g, b, _ = rgba(KEY_RED)
    for y in range(img.height):
        for x in range(img.width):
            v, _, _, a = sp[x, y]
            tp[x, y] = (round(r * v / 255 / FACE), round(g * v / 255 / FACE), round(b * v / 255 / FACE), a) if a else (0, 0, 0, 0)
    d = ImageDraw.Draw(tinted)
    mark = rgba("#CCD0D3")
    for i in range(4):
        d.point([(3 + i, 2 + i), (6 - i, 2 + i)], fill=mark)
    return tinted


# ---------------------------------------------------------------- surfaces

def housing(w=16, h=16):
    """Window body: dark painted metal with a bevel, worn paint and screws in the lower corners."""
    img = new(w, h, HOUSING)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=rgba(HOUSING_HI))
    d.line((1, 1, 1, h - 2), fill=rgba(HOUSING_HI))
    d.line((1, h - 2, w - 2, h - 2), fill=rgba(HOUSING_LO))
    d.line((w - 2, 2, w - 2, h - 2), fill=rgba(HOUSING_LO))
    for x, y in ((2, 1), (3, 1), (1, 3), (w - 3, h - 2), (w - 2, h - 4)):
        img.putpixel((x, y), rgba(HOUSING_WORN))
    for sx, sy in ((3, h - 6), (w - 6, h - 6)):
        screw(img, sx, sy)
    return img


def body(colour, seed, size=64, screws=True, chips=18, scratches=5, bare=1.75):
    """
    The body of one kind of equipment. Larger than the plain housing, so the wear on it does not repeat at once:
    paint chipped off along the edges where hands go, and a few faint scratches. Tiled by the stylesheet, the corners
    are 8 pixels.
    """
    rng = random.Random(seed)
    img = new(size, size, colour)
    d = ImageDraw.Draw(img)
    e = size - 1
    for _ in range(scratches):
        x, y, n = rng.randint(12, size - 20), rng.randint(12, size - 14), rng.randint(3, 7)
        d.line((x, y, x + n, y - n // 3), fill=shade(colour, rng.choice((0.93, 1.07))))
    d.rectangle((0, 0, e, e), outline=rgba(OUTLINE))
    d.line((1, 1, e - 1, 1), fill=shade(colour, 1.42))
    d.line((1, 1, 1, e - 1), fill=shade(colour, 1.28))
    d.line((1, e - 1, e - 1, e - 1), fill=shade(colour, 0.6))
    d.line((e - 1, 2, e - 1, e - 1), fill=shade(colour, 0.66))
    for _ in range(chips):
        # Hands wear the top and the sides, the bottom edge is nearly whole.
        along, side = rng.randint(2, size - 6), rng.choice((0, 0, 1, 1, 1, 3, 3, 3, 2))
        depth, n = rng.choice((1, 1, 1, 2)), rng.randint(1, 4)
        for i in range(n):
            x, y = [(along + i, depth), (depth, along + i), (along + i, e - depth), (e - depth, along + i)][side]
            img.putpixel((x, y), shade(colour, bare if i else bare * 6 / 7))
    if screws:
        for sx, sy in ((3, 3), (size - 6, 3), (3, size - 6), (size - 6, size - 6)):
            screw(img, sx, sy)
    return img


def folder(size=64):
    """A cardboard folder: soft rubbed edges, no metal."""
    rng = random.Random(7)
    img = new(size, size, FOLDER)
    px = img.load()
    for _ in range(170):
        px[rng.randrange(size), rng.randrange(size)] = shade(FOLDER, rng.choice((0.94, 1.06)))
    d = ImageDraw.Draw(img)
    e = size - 1
    d.rectangle((0, 0, e, e), outline=rgba(OUTLINE))
    d.line((1, 1, e - 1, 1), fill=shade(FOLDER, 1.3))
    d.line((1, 1, 1, e - 1), fill=shade(FOLDER, 1.18))
    d.line((1, e - 1, e - 1, e - 1), fill=shade(FOLDER, 0.7))
    d.line((e - 1, 1, e - 1, e - 1), fill=shade(FOLDER, 0.74))
    return img


def sheet(size=64):
    """A sheet of old form paper lying in the folder."""
    rng = random.Random(3)
    img = new(size, size, SHEET)
    px = img.load()
    for _ in range(120):
        px[rng.randrange(size), rng.randrange(size)] = shade(SHEET, rng.choice((0.96, 1.03)))
    d = ImageDraw.Draw(img)
    e = size - 1
    d.line((0, e, e, e), fill=shade(SHEET, 0.55))
    d.line((e, 0, e, e), fill=shade(SHEET, 0.62))
    d.line((0, 0, e, 0), fill=shade(SHEET, 1.12))
    return img


def page(size=32):
    """A clean office sheet with crop marks in the corners. Nearly white, the paper window tints it."""
    img = new(size, size, grey(0.98))
    d = ImageDraw.Draw(img)
    e = size - 1
    for x, dx in ((3, 1), (e - 3, -1)):
        for y, dy in ((3, 1), (e - 3, -1)):
            d.line((x, y, x + 2 * dx, y), fill=grey(0.62))
            d.line((x, y, x, y + 2 * dy), fill=grey(0.62))
    d.line((0, e, e, e), fill=grey(0.55))
    d.line((e, 0, e, e), fill=grey(0.62))
    return img


def dial(w=16, h=16):
    """A window with an aged card behind it. The scale and the needle are drawn by the game."""
    img = new(w, h, DIAL)
    d = ImageDraw.Draw(img)
    d.rectangle((2, 2, w - 3, h - 3), outline=rgba(DIAL_EDGE))
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.rectangle((1, 1, w - 2, h - 2), outline=rgba("#0F1011"))
    d.line((1, h - 1, w - 1, h - 1), fill=rgba(SCREEN_RIM_HI))
    d.line((w - 1, 1, w - 1, h - 1), fill=rgba(SCREEN_RIM_HI))
    d.line((2, 2, w - 3, 2), fill=shade(DIAL_EDGE, 0.7))
    return img


def drum(w=10, h=16):
    """Shadows over a numbered drum of a counter: it turns away at the top and the bottom. The numbers are drawn by the game."""
    img = new(w, h)
    d = ImageDraw.Draw(img)
    for i, alpha in enumerate((190, 120, 60)):
        d.line((0, i, w - 1, i), fill=(0, 0, 0, alpha))
        d.line((0, h - 1 - i, w - 1, h - 1 - i), fill=(0, 0, 0, alpha))
    d.line((0, 3, w - 1, 3), fill=(255, 255, 255, 16))
    # The gap to the next drum.
    d.line((w - 1, 0, w - 1, h - 1), fill=(0, 0, 0, 200))
    d.line((0, 0, 0, h - 1), fill=(255, 255, 255, 14))
    return img


def breaker(on):
    """A knife switch on a bakelite base. The blade stands up when closed and hangs down when open."""
    w, h = 26, 38
    img = new(w, h)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), fill=rgba(BAKELITE), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=shade(BAKELITE, 2.2))
    d.line((1, h - 2, w - 2, h - 2), fill=shade(BAKELITE, 0.5))
    for sx, sy in ((2, 2), (w - 5, 2), (2, h - 5), (w - 5, h - 5)):
        screw(img, sx, sy)
    # Clips at the top, hinges in the middle.
    for x in (8, 15):
        d.rectangle((x, 6, x + 2, 11), fill=shade(COPPER, 0.62), outline=shade(COPPER, 0.4))
        d.rectangle((x - 1, 18, x + 3, 21), fill=shade(COPPER, 0.75), outline=shade(COPPER, 0.4))
    top, bottom = (8, 19) if on else (20, 31)
    for x in (8, 15):
        d.rectangle((x, top, x + 2, bottom), fill=rgba(COPPER))
        d.line((x, top, x, bottom), fill=shade(COPPER, 1.45))
    # The handle.
    y = 3 if on else 29
    d.rectangle((5, y, 20, y + 5), fill=rgba("#6A2A25"), outline=rgba(OUTLINE))
    d.line((6, y + 1, 19, y + 1), fill=rgba("#9A463D"))
    d.line((6, y + 4, 19, y + 4), fill=rgba("#431917"))
    return img


def guard(opened):
    """A see-through red flap over a key, or the same flap swung up."""
    if opened:
        img = new(16, 4)
        d = ImageDraw.Draw(img)
        d.rectangle((0, 0, 15, 3), fill=rgba("#6E2D29"), outline=rgba(OUTLINE))
        d.line((1, 1, 14, 1), fill=rgba("#A2503F"))
        return img
    img = new(16, 16, rgba("#7A2A22", 64))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, 15, 15), outline=rgba(OUTLINE))
    d.rectangle((1, 1, 14, 14), outline=rgba("#8A3A32", 235))
    d.line((1, 1, 14, 1), fill=rgba("#B9685A"))
    d.line((1, 14, 14, 14), fill=rgba("#4C1C19"))
    return img


def hazard(size=8):
    """Warning stripes, worn to rust and soot."""
    img = new(size, size)
    px = img.load()
    for y in range(size):
        for x in range(size):
            px[x, y] = rgba("#7A6237" if (x + y) % size < size // 2 else "#17181A")
    return img


def screw(img, sx, sy):
    d = ImageDraw.Draw(img)
    d.rectangle((sx, sy, sx + 2, sy + 2), fill=rgba(SCREW))
    img.putpixel((sx, sy), shade(SCREW, 1.3))
    img.putpixel((sx + 1, sy + 1), rgba(SCREW_SLOT))
    img.putpixel((sx + 2, sy + 2), shade(SCREW, 0.6))


def plate(w=8, h=8):
    """A raised plate inside a window."""
    img = new(w, h, PLATE)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=rgba(PLATE_HI))
    d.line((1, 1, 1, h - 2), fill=rgba(PLATE_HI))
    d.line((1, h - 2, w - 2, h - 2), fill=rgba(PLATE_LO))
    d.line((w - 2, 2, w - 2, h - 2), fill=rgba(PLATE_LO))
    return img


def header(w=8, h=8):
    """Title strip: a sunken dark nameplate across the top of a window."""
    img = new(w, h, HEADER)
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=rgba(OUTLINE))
    d.line((0, h - 1, w - 1, h - 1), fill=rgba(HEADER_HI))
    return img


def header_alert(w=8, h=8):
    img = header(w, h)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 1, w - 1, h - 2), fill=rgba("#3A1A17"))
    return img


def sunken(fill, w=8, h=8, scanlines=False):
    """Something set into the panel: dark rim top and left, lit lip bottom and right."""
    img = new(w, h, fill)
    d = ImageDraw.Draw(img)
    if scanlines:
        for y in range(2, h - 1, 2):
            d.line((1, y, w - 2, y), fill=rgba(SCREEN_LINE))
    d.line((0, 0, w - 1, 0), fill=rgba(SCREEN_RIM_LO))
    d.line((0, 0, 0, h - 1), fill=rgba(SCREEN_RIM_LO))
    d.line((1, 1, w - 2, 1), fill=shade(fill, 0.6))
    d.line((0, h - 1, w - 1, h - 1), fill=rgba(SCREEN_RIM_HI))
    d.line((w - 1, 0, w - 1, h - 1), fill=rgba(SCREEN_RIM_HI))
    return img


def rimmed(fill, w=16, h=16, scanlines=False):
    """A recess with a thick black rim around it, for the lighter shells. The rim is three pixels wide."""
    img = new(w, h, SHELL_RIM)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=shade(SHELL_RIM, 1.7))
    d.line((1, 1, 1, h - 2), fill=shade(SHELL_RIM, 1.4))
    img.paste(sunken(fill, w - 6, h - 6, scanlines), (3, 3))
    return img


def shell_plate(w=8, h=8):
    """A plate riveted to a light shell: a step darker than the shell, much lighter than a screen."""
    img = new(w, h, SHELL_PLATE)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=shade(SHELL_PLATE, 0.45))
    d.line((1, 1, w - 2, 1), fill=shade(SHELL_PLATE, 1.35))
    d.line((1, 1, 1, h - 2), fill=shade(SHELL_PLATE, 1.25))
    d.line((1, h - 2, w - 2, h - 2), fill=shade(SHELL_PLATE, 0.7))
    d.line((w - 2, 2, w - 2, h - 2), fill=shade(SHELL_PLATE, 0.75))
    return img


def monitor(w=20, h=20, case=3):
    """A console: a metal case around plain glass. The scanlines on it move, a shader draws them."""
    img = new(w, h, HOUSING)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=rgba(HOUSING_HI))
    d.line((1, 1, 1, h - 2), fill=rgba(HOUSING_HI))
    d.line((1, h - 2, w - 2, h - 2), fill=rgba(HOUSING_LO))
    d.line((w - 2, 1, w - 2, h - 2), fill=rgba(HOUSING_LO))
    a, r, b = case, w - 1 - case, h - 1 - case
    d.rectangle((a, a, r, b), fill=rgba(GLASS), outline=rgba(OUTLINE))
    d.line((a, b, r, b), fill=rgba(SCREEN_RIM_HI))
    d.line((r, a, r, b), fill=rgba(SCREEN_RIM_HI))
    # The corners of the glass are cut, a tube is never a clean rectangle.
    for x, y in ((a + 1, a + 1), (r - 1, a + 1), (a + 1, b - 1), (r - 1, b - 1)):
        d.point((x, y), fill=rgba(OUTLINE))
    return img


def check(on, size=8):
    """A text-mode checkbox: an outlined block, filled when on."""
    img = new(size, size)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, size - 1, size - 1), fill=rgba(GLASS), outline=rgba(TERMINAL_DIM))
    if on:
        d.rectangle((2, 2, size - 3, size - 3), fill=rgba(TERMINAL_BRIGHT))
    return img


def frame(w=8, h=8):
    """Only the rims of a recess, laid over the colour sliders."""
    img = sunken(WELL, w, h)
    ImageDraw.Draw(img).rectangle((1, 1, w - 2, h - 2), fill=(0, 0, 0, 0))
    return img


def tooltip(w=6, h=6):
    img = new(w, h, HEADER)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=rgba(HOUSING_HI))
    return img


def stripe(w=8, h=8):
    """A dark band with thin rails, used behind big headings."""
    img = new(w, h, HEADER)
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=rgba(OUTLINE))
    d.line((0, 1, w - 1, 1), fill=rgba(HOUSING_HI))
    d.line((0, h - 2, w - 1, h - 2), fill=rgba(OUTLINE))
    d.line((0, h - 1, w - 1, h - 1), fill=rgba(HOUSING_HI))
    return img


# ---------------------------------------------------------------- indicators

def led(colour, on, size=8):
    """A lamp in a bezel. The same size as the checkbox it replaces."""
    img = new(size, size)
    d = ImageDraw.Draw(img)
    d.ellipse((0, 0, size - 1, size - 1), fill=rgba(OUTLINE))
    d.ellipse((1, 1, size - 2, size - 2), fill=rgba(SCREEN_RIM_HI))
    lens = rgba(colour) if on else shade(colour, 0.22)
    d.ellipse((2, 2, size - 3, size - 3), fill=lens)
    img.putpixel((3, 3), shade(lens, 1.5))
    return img


def segment(colour):
    """One cell of a bar: lit segment with a dark gap, tiled by the stylesheet."""
    img = new(3, 15, (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 1, 1, 13), fill=rgba(colour))
    d.point((0, 1), fill=shade(colour, 1.25))
    return img


def groove(fill=None, w=13, h=13):
    """Slider groove: transparent around a sunken slot, so the grabber can stand taller than it."""
    img = new(w, h)
    slot = sunken(WELL, w, 4)
    img.alpha_composite(slot, (0, 5))
    if fill:
        ImageDraw.Draw(img).rectangle((1, 6, w - 2, 7), fill=rgba(fill))
    return img


def switch_track():
    img = new(23, 12)
    img.alpha_composite(sunken("#FFFFFF", 23, 10).convert("RGBA"), (0, 1))
    # Tinted by the stylesheet: keep the slot light and let the rims stay dark.
    return img


def pda_case(w=20, h=20):
    """A handheld's shell in grey: the PDA tints it with the owner's job colour."""
    img = new(w, h)
    px = img.load()
    for y in range(h):
        for x in range(w):
            # Rounded corners, two pixels.
            corner = min(x, w - 1 - x) + min(y, h - 1 - y)
            if corner < 2 and min(x, w - 1 - x) < 2 and min(y, h - 1 - y) < 2:
                if (min(x, w - 1 - x), min(y, h - 1 - y)) in ((0, 0), (0, 1), (1, 0)):
                    continue
            edge_x, edge_y = min(x, w - 1 - x), min(y, h - 1 - y)
            if edge_x == 0 or edge_y == 0 or (edge_x == 1 and edge_y == 1):
                px[x, y] = rgba(OUTLINE)
            elif y == 1 or x == 1:
                px[x, y] = grey(0.95)
            elif y == h - 2 or x == w - 2:
                px[x, y] = grey(0.5)
            else:
                px[x, y] = grey(FACE)
    for sx, sy in ((3, h - 6), (w - 6, h - 6)):
        screw_grey(img, sx, sy)
    return img


def screw_grey(img, sx, sy):
    d = ImageDraw.Draw(img)
    d.rectangle((sx, sy, sx + 2, sy + 2), fill=grey(0.6))
    img.putpixel((sx, sy), grey(0.85))
    img.putpixel((sx + 1, sy + 1), grey(0.25))
    img.putpixel((sx + 2, sy + 2), grey(0.4))


def pda_band(w=6, h=6):
    """A coloured trim strip across the shell, tinted by the PDA."""
    img = new(w, h, grey(FACE))
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=grey(0.95))
    d.line((0, h - 1, w - 1, h - 1), fill=grey(0.55))
    return img


def bezel(w=8, h=8):
    """The black frame around a handheld's screen."""
    img = new(w, h, "#0A0B0B")
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=rgba(OUTLINE))
    d.line((0, 0, 0, h - 1), fill=rgba(OUTLINE))
    d.line((0, h - 1, w - 1, h - 1), fill=rgba("#3A3D40"))
    d.line((w - 1, 0, w - 1, h - 1), fill=rgba("#3A3D40"))
    return img


# ---------------------------------------------------------------- equipment with a face of its own

# Shells of single machines: fax plastic, jukebox lacquer, fridge enamel. Chrome trims two of them.
OFFICE, LACQUER, ENAMEL = "#575E62", "#2A2022", "#59646A"
CHROME, VINYL = "#6F7B82", "#0F1011"


def lacquer(size=64):
    """Dark veneer under old varnish. The grain runs across, the edges are rubbed down to the wood."""
    rng = random.Random(31)
    img = body(LACQUER, 31, size, screws=False, chips=14, scratches=0)
    px = img.load()
    for y in range(3, size - 3):
        if y % 3 == rng.randint(0, 2):
            continue
        x = 3
        while x < size - 3:
            n = rng.randint(5, 22)
            k = rng.choice((0.86, 0.93, 1.0, 1.0, 1.08))
            for i in range(x, min(size - 3, x + n)):
                px[i, y] = shade(LACQUER, k)
            x += n + rng.randint(1, 5)
    return img


def canvas(colour, seed, size=64):
    """Heavy cloth: a plain weave, rubbed in places. Tiled, so nothing on it may catch the eye."""
    rng = random.Random(seed)
    img = new(size, size)
    px = img.load()
    for y in range(size):
        for x in range(size):
            k = 1.08 if (x + y) % 2 else 0.94
            if x % 4 == 0 and y % 2:
                k -= 0.07
            px[x, y] = shade(colour, k)
    for _ in range(26):
        x, y, n = rng.randint(0, size - 8), rng.randint(0, size - 1), rng.randint(2, 6)
        for i in range(n):
            px[x + i, y] = shade(colour, rng.choice((0.82, 1.18)))
    return img


def body_canvas(size=64):
    """The inside of a backpack: cloth with a hem sewn along the edge."""
    img = canvas(CANVAS, 41, size)
    d = ImageDraw.Draw(img)
    e = size - 1
    d.rectangle((0, 0, e, e), outline=rgba(OUTLINE))
    d.rectangle((1, 1, e - 1, e - 1), outline=shade(CANVAS, 1.3))
    d.rectangle((6, 6, e - 6, e - 6), outline=shade(CANVAS, 0.72))
    for i in range(8, size - 8, 6):
        for a, b in (((i, 4), (i + 2, 4)), ((i, e - 4), (i + 2, e - 4)), ((4, i), (4, i + 2)), ((e - 4, i), (e - 4, i + 2))):
            d.line(a + b, fill=rgba(THREAD))
    return img


def chrome(w=12, h=12):
    """A thick polished rim around a window, see-through in the middle. Hard bands instead of a gradient."""
    img = new(w, h)
    d = ImageDraw.Draw(img)
    for i, k in enumerate((None, 1.45, 1.0, 0.62, None)):
        c = rgba(OUTLINE) if k is None else shade(CHROME, k)
        d.rectangle((i, i, w - 1 - i, h - 1 - i), outline=c)
    # Light comes from above: the lower and the right side show the darker bands first.
    for i, k in ((1, 0.7), (2, 0.9), (3, 1.25)):
        d.line((i + 1, h - 1 - i, w - 1 - i, h - 1 - i), fill=shade(CHROME, k))
        d.line((w - 1 - i, i + 1, w - 1 - i, h - 1 - i), fill=shade(CHROME, k))
    return img


def record(size=92):
    """A record lying still: grooves and two fixed glints. Only the label turns, the game draws it on top."""
    img = new(size, size)
    px = img.load()
    c = (size - 1) / 2
    for y in range(size):
        for x in range(size):
            dx, dy = x - c, y - c
            r = math.hypot(dx, dy)
            if r > c:
                continue
            if r > c - 1.2:
                px[x, y] = rgba("#2A2D30")
                continue
            a = abs(math.degrees(math.atan2(dy, dx)))
            glint = 118 < a < 142 and dy < 0 or 38 < a < 62 and dy > 0
            core = 125 < a < 135 and dy < 0 or 45 < a < 55 and dy > 0
            k = 1.0 + (0.55 if int(r) % 3 == 0 else 0)
            if int(r) in (28, 37):
                k = 0.45
            if glint:
                k += 0.9
            if core and int(r) % 3:
                k += 0.8
            px[x, y] = shade(VINYL, k)
    return img


def record_label(frames=8, size=30):
    """The paper label in eight positions, one after another. Greyscale, every song tints its own."""
    img = new(size * frames, size)
    px = img.load()
    c = (size - 1) / 2
    for f in range(frames):
        turn = 2 * math.pi * f / frames
        for y in range(size):
            for x in range(size):
                dx, dy = x - c, y - c
                r = math.hypot(dx, dy)
                if r > c:
                    continue
                # Along and across the lettering.
                u = dx * math.cos(turn) + dy * math.sin(turn)
                v = -dx * math.sin(turn) + dy * math.cos(turn)
                k = 0.78
                if r > c - 1:
                    k = 0.45
                elif v < -4 and r > 5:
                    k = 0.95
                # The upper half is left clean, the game types the code of the card there.
                if 5 < v < 6.4 and abs(u) < 8 or 8 < v < 9.4 and abs(u) < 4:
                    k = 0.3
                if r < 3.2:
                    k = 0.55
                px[f * size + x, y] = grey(k)
                if r < 1.6:
                    px[f * size + x, y] = rgba("#0A0B0B")
    return img


def title_strip(size=24):
    """A typed title card behind the glass of a jukebox: two coloured rules, worn corners."""
    img = new(size, size, grey(0.8))
    d = ImageDraw.Draw(img)
    e = size - 1
    d.rectangle((0, 0, e, e), outline=rgba(OUTLINE))
    d.line((1, 1, e - 1, 1), fill=grey(0.95))
    d.line((1, e - 1, e - 1, e - 1), fill=grey(0.5))
    for y in (3, e - 3):
        d.line((1, y, e - 1, y), fill=rgba("#8C4238"))
    return img


def tag(w=10, h=10):
    """A price tag hanging on the edge of a shelf."""
    img = new(w, h, grey(0.8))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=grey(1.0))
    d.line((1, h - 2, w - 2, h - 2), fill=grey(0.5))
    return img


def maker_plate(size=24):
    """A brushed metal plate with a rivet in every corner. The letters are drawn by the game."""
    img = new(size, size, MAKER_PLATE)
    d = ImageDraw.Draw(img)
    e = size - 1
    for y in range(2, e - 1):
        d.line((2, y, e - 2, y), fill=shade(MAKER_PLATE, (1.0, 1.04, 0.97, 1.02)[y % 4]))
    d.rectangle((0, 0, e, e), outline=rgba(OUTLINE))
    d.line((1, 1, e - 1, 1), fill=shade(MAKER_PLATE, 1.25))
    d.line((1, 1, 1, e - 1), fill=shade(MAKER_PLATE, 1.15))
    d.line((1, e - 1, e - 1, e - 1), fill=shade(MAKER_PLATE, 0.65))
    d.line((e - 1, 2, e - 1, e - 1), fill=shade(MAKER_PLATE, 0.7))
    for x in (3, e - 4):
        for y in (3, e - 4):
            d.rectangle((x, y, x + 1, y + 1), fill=shade(MAKER_PLATE, 0.45))
            img.putpixel((x, y), shade(MAKER_PLATE, 1.3))
    return img


CERAMIC = "#A9ACA6"
STEEL = "#8A9092"


def shutter(w=8, h=4):
    """Slats of a roller blind, tiled both ways."""
    img = new(w, h, shade(SHEET, 0.62))
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=shade(SHEET, 0.85))
    d.line((0, h - 1, w - 1, h - 1), fill=shade(SHEET, 0.36))
    return img


def coil_turn(w=64, h=8):
    """One turn of a thick copper winding, seen from the side: it goes round the core, so the ends are darker."""
    img = new(w, h)
    d = ImageDraw.Draw(img)
    for y, k in enumerate((0.55, 1.45, 1.2, 1.0, 0.85, 0.65, 0.42)):
        inset = 2 if y in (0, 6) else 1 if y in (1, 5) else 0
        for x in range(inset, w - inset):
            edge = min(x, w - 1 - x)
            d.point((x, y), fill=shade(COPPER, k * (0.6 if edge < 4 else 0.82 if edge < 11 else 1)))
    return img


def fuse(w=62, h=18):
    """A ceramic insert held by a brass clamp on either side."""
    img = new(w, h)
    d = ImageDraw.Draw(img)
    d.rectangle((6, 1, w - 7, h - 2), fill=rgba(CERAMIC), outline=rgba(OUTLINE))
    d.line((7, 2, w - 8, 2), fill=shade(CERAMIC, 1.22))
    d.line((7, h - 4, w - 8, h - 4), fill=shade(CERAMIC, 0.85))
    d.line((7, h - 3, w - 8, h - 3), fill=shade(CERAMIC, 0.68))
    for x in (0, w - 10):
        d.rectangle((x, 0, x + 9, h - 1), fill=shade(COPPER, 0.9), outline=rgba(OUTLINE))
        d.line((x + 1, 1, x + 8, 1), fill=shade(COPPER, 1.5))
        d.line((x + 1, h - 2, x + 8, h - 2), fill=shade(COPPER, 0.5))
        d.rectangle((x + 3, h // 2 - 2, x + 6, h // 2 + 1), fill=shade(COPPER, 0.55))
        d.line((x + 3, h // 2 - 2, x + 6, h // 2 + 1), fill=shade(COPPER, 1.4))
    return img


def disc(img, r, colour, rim=1.3, low=0.6):
    """A turned round part in the middle of an image, lit from above."""
    c = (img.width - 1) / 2
    for y in range(img.height):
        for x in range(img.width):
            distance = math.hypot(x - c, y - c)
            if distance > r:
                continue
            if distance > r - 1:
                img.putpixel((x, y), rgba(OUTLINE))
            elif distance > r - 2:
                img.putpixel((x, y), shade(colour, rim if y < c else low))
            else:
                img.putpixel((x, y), rgba(colour))
    return img


def knob(size=31):
    """A bakelite knob with a grooved edge. The mark on it is drawn by the game, it turns."""
    img = disc(new(size, size), size / 2, "#232629", 1.9, 0.55)
    c = (size - 1) / 2
    for i in range(24):
        a = i * math.tau / 24
        img.putpixel((round(c + math.cos(a) * (c - 2)), round(c + math.sin(a) * (c - 2))), rgba("#0E1012"))
    top = disc(new(19, 19), 9.5, "#2F3337", 1.5, 0.7)
    img.alpha_composite(top, (6, 6))
    return img


def starter_ring(size=38):
    """The collar of a starter button."""
    img = disc(new(size, size), size / 2, STEEL, 1.25, 0.55)
    hole = disc(new(30, 30), 15, "#0A0B0C", 0.6, 1.8)
    img.alpha_composite(hole, (4, 4))
    return img


def starter_button(size=26):
    """The button itself, black with a dished face."""
    img = disc(new(size, size), size / 2, "#33373B", 1.9, 0.5)
    d = ImageDraw.Draw(img)
    d.arc((5, 5, size - 6, size - 6), 180, 360, fill=rgba("#1D2022"))
    d.arc((5, 5, size - 6, size - 6), 0, 180, fill=rgba("#4B5156"))
    return img


def lamp_socket(size=18):
    """A steel ring that a signal lamp is screwed into."""
    img = disc(new(size, size), size / 2, STEEL, 1.2, 0.5)
    hole = disc(new(12, 12), 6, "#0A0B0C", 0.6, 1.5)
    img.alpha_composite(hole, (3, 3))
    for x, y in ((8, 1), (8, 15), (1, 8), (15, 8)):
        d = ImageDraw.Draw(img)
        d.rectangle((x, y, x + 1, y + 1), fill=shade(STEEL, 0.45))
    return img


def hasp(w=26, h=16):
    """A steel strap over the handle of a breaker, with a padlock on it."""
    img = new(w, h)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 1, w - 1, 6), fill=shade(STEEL, 0.75), outline=rgba(OUTLINE))
    d.line((1, 2, w - 2, 2), fill=shade(STEEL, 1.1))
    d.rectangle((10, 3, 15, 9), outline=shade(STEEL, 1.1))
    d.rectangle((8, 7, 17, 15), fill=shade(COPPER, 1.05), outline=rgba(OUTLINE))
    d.line((9, 8, 16, 8), fill=shade(COPPER, 1.6))
    d.rectangle((12, 10, 13, 12), fill=rgba(OUTLINE))
    return img


def wrench(size=14):
    """A spanner, stencilled."""
    img = new(size, size)
    d = ImageDraw.Draw(img)
    ink = rgba("#16191B")
    d.line((4, 9, 9, 4), fill=ink, width=3)
    for x, y in ((8, 1), (10, 3)):
        d.rectangle((x - 1, y, x + 2, y + 2), fill=ink)
    d.rectangle((11, 0, 13, 2), fill=(0, 0, 0, 0))
    d.rectangle((1, 9, 4, 12), fill=ink)
    d.rectangle((2, 10, 3, 11), fill=(0, 0, 0, 0))
    return img


def fuel_mark(kind, size=18):
    """What a generator burns, stencilled on its maker's plate."""
    img = new(size, size)
    d = ImageDraw.Draw(img)
    ink = rgba("#16191B")
    if kind == "uranium":
        c = (size - 1) / 2
        for y in range(size):
            for x in range(size):
                r = math.hypot(x - c, y - c)
                angle = math.degrees(math.atan2(y - c, x - c)) % 120
                if r < 2 or 3.2 < r < 8.8 and angle >= 60:
                    img.putpixel((x, y), ink)
    elif kind == "plasma":
        # A crystal.
        d.polygon(((9, 0), (14, 6), (9, 17), (3, 6)), outline=ink)
        d.line((3, 6, 14, 6), fill=ink)
        d.line((7, 6, 9, 16), fill=ink)
        d.line((10, 6, 9, 16), fill=ink)
        d.line((8, 1, 7, 6), fill=ink)
    else:
        # A jerrycan.
        d.rectangle((3, 4, 14, 17), fill=ink)
        d.rectangle((4, 0, 8, 3), outline=ink)
        d.rectangle((11, 1, 13, 3), fill=ink)
        for i in range(7):
            for x in (5 + i, 12 - i):
                img.putpixel((x, 7 + i), (0, 0, 0, 0))
    return img


def weight(w=20, h=16):
    """A test weight with a ring for the spring."""
    img = new(w, h)
    d = ImageDraw.Draw(img)
    d.rectangle((8, 0, 11, 4), outline=shade(STEEL, 0.8))
    d.polygon(((4, 4), (15, 4), (18, 15), (1, 15)), fill=shade(STEEL, 0.72), outline=rgba(OUTLINE))
    d.line((5, 5, 14, 5), fill=shade(STEEL, 1.15))
    d.line((3, 14, 16, 14), fill=shade(STEEL, 0.45))
    d.rectangle((8, 8, 11, 11), fill=shade(STEEL, 0.45))
    return img


def pull_tab(pressed=False):
    """A key with grooves for the fingers at both ends."""
    img = key(24, 13, 2, pressed)
    top = 4 if pressed else 3
    for x in (3, 5, 7, 16, 18, 20):
        for y in range(top, 9):
            img.putpixel((x, y), grey(0.45))
            img.putpixel((x + 1, y), grey(0.98))
    return img


def grille(size=16):
    """Holes drilled over a loudspeaker, tiled."""
    img = new(size, size)
    d = ImageDraw.Draw(img)
    for y in range(0, size, 4):
        for x in range((y // 4 % 2) * 2, size, 4):
            d.rectangle((x, y, x + 1, y + 1), fill=rgba("#08090A"))
            d.line((x, y + 2, x + 1, y + 2), fill=(255, 255, 255, 22))
    return img


def feed_slot(w=24, h=14):
    """The mouth of a paper feed: a black gap between two rollers of the case."""
    img = new(w, h, shade(OFFICE, 0.82))
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=shade(OFFICE, 1.5))
    d.line((1, 2, w - 2, 2), fill=shade(OFFICE, 1.15))
    d.rectangle((3, 5, w - 4, 8), fill=rgba("#050606"))
    d.line((3, 9, w - 4, 9), fill=shade(OFFICE, 1.7))
    d.line((1, h - 2, w - 2, h - 2), fill=shade(OFFICE, 0.55))
    return img


def fax_sheet(w=116, h=64):
    """The top of a form sticking out of the feed: a stamp, a heading and lines nobody reads from here."""
    rng = random.Random(9)
    img = new(w, h, grey(0.98))
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=grey(1.0))
    d.line((0, 0, 0, h - 1), fill=grey(0.7))
    d.line((w - 1, 0, w - 1, h - 1), fill=grey(0.55))
    ink = rgba("#4A5157")
    d.rectangle((8, 7, 15, 14), outline=ink)
    d.line((10, 12, 13, 9), fill=ink)
    d.rectangle((21, 8, 70, 9), fill=ink)
    d.line((21, 12, 54, 12), fill=rgba("#7C848A"))
    y = 20
    while y < h:
        x, end = 8, w - 10 - rng.choice((0, 0, 6, 30))
        while x < end:
            n = rng.randint(3, 11)
            d.line((x, y, min(end, x + n), y), fill=rgba("#7C848A"))
            x += n + 3
        y += 4
    d.ellipse((w - 34, 3, w - 18, 17), outline=rgba("#A0564C"))
    d.line((w - 31, 10, w - 21, 10), fill=rgba("#A0564C"))
    return img


def lever_track(w=24, h=24):
    """The slot a lever runs in, with a worn lip."""
    img = new(w, h, PLATE)
    d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w - 1, h - 1), outline=rgba(OUTLINE))
    d.line((1, 1, w - 2, 1), fill=rgba(PLATE_HI))
    d.line((1, h - 2, w - 2, h - 2), fill=rgba(PLATE_LO))
    a, b = w // 2 - 3, w // 2 + 2
    d.rectangle((a, 5, b, h - 6), fill=rgba("#050606"), outline=rgba(OUTLINE))
    d.line((b + 1, 5, b + 1, h - 6), fill=rgba(SCREEN_RIM_HI))
    d.line((a - 1, 5, a - 1, h - 6), fill=rgba("#121314"))
    return img


def lever_knob(w=30, h=16):
    """The grip of a lever: a ribbed red bar on a steel neck."""
    red = "#6A2A25"
    img = new(w, h)
    d = ImageDraw.Draw(img)
    d.rectangle((1, 0, w - 2, h - 1), fill=rgba(red), outline=rgba(OUTLINE))
    d.rectangle((0, 1, w - 1, h - 2), outline=rgba(OUTLINE))
    d.rectangle((1, 1, w - 2, h - 2), fill=rgba(red))
    d.line((1, 1, w - 2, 1), fill=rgba("#B0584C"))
    d.line((1, 2, w - 2, 2), fill=rgba("#8E3D35"))
    d.rectangle((1, h - 4, w - 2, h - 2), fill=rgba("#431917"))
    for x in range(6, w - 6, 3):
        d.line((x, 4, x, h - 6), fill=rgba("#431917"))
        d.line((x + 1, 4, x + 1, h - 6), fill=rgba("#8E3D35"))
    return img


def rack_rail(w=10, h=16):
    """The side rail of an equipment rack: square holes, one worn by screws. Tiled down."""
    img = new(w, h, "#2F3438")
    d = ImageDraw.Draw(img)
    d.line((0, 0, 0, h - 1), fill=rgba("#4A5157"))
    d.line((w - 1, 0, w - 1, h - 1), fill=rgba(OUTLINE))
    d.line((w - 2, 0, w - 2, h - 1), fill=rgba("#1C1F21"))
    d.rectangle((3, 5, 6, 9), fill=rgba("#08090A"))
    d.line((3, 10, 6, 10), fill=rgba("#4A5157"))
    return img


def contacts(w=8, h=12):
    """The edge connector of a board: tarnished pads on dark laminate. Tiled across."""
    img = new(w, h, "#17261F")
    d = ImageDraw.Draw(img)
    d.line((0, 0, w - 1, 0), fill=rgba("#2A3F34"))
    d.rectangle((2, 3, 5, h - 1), fill=shade(COPPER, 0.95))
    d.line((2, 3, 2, h - 1), fill=shade(COPPER, 1.4))
    d.line((3, 0, 3, 2), fill=rgba("#2F4A3C"))
    return img


def board(size=48):
    """Laminate with faint traces under the lacquer, tiled."""
    rng = random.Random(17)
    img = new(size, size, "#14201B")
    d = ImageDraw.Draw(img)
    for _ in range(9):
        x, y = rng.randrange(0, size, 4), rng.randrange(0, size, 4)
        n, m = rng.randrange(8, 28, 4), rng.choice((-8, -4, 4, 8))
        for ox in (0, size, -size):
            for oy in (0, size, -size):
                c = rgba("#1B2C24")
                d.line((x + ox, y + oy, x + ox + n, y + oy), fill=c)
                d.line((x + ox + n, y + oy, x + ox + n, y + oy + m), fill=c)
                d.rectangle((x + ox - 1, y + oy - 1, x + ox + 1, y + oy + 1), fill=rgba("#22382D"))
    return img


def blank(w=1, h=1):
    return new(w, h)


# ---------------------------------------------------------------- HUD theme
# The HUD scales its own textures, so these are saved at 1x with the sizes of Textures/Interface/Default.

def save_hud(img, name):
    path = HUD_OUT / name
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)


def slot(size=32):
    """An inventory slot: a dark recess with faint scanlines."""
    img = new(size, size, "#121314")
    d = ImageDraw.Draw(img)
    for y in range(3, size - 2, 2):
        d.line((2, y, size - 3, y), fill=rgba("#15171A"))
    d.rectangle((0, 0, size - 1, size - 1), outline=rgba(OUTLINE))
    d.line((1, 1, size - 2, 1), fill=rgba("#0A0B0B"))
    d.line((1, 1, 1, size - 2), fill=rgba("#0A0B0B"))
    d.line((1, size - 2, size - 2, size - 2), fill=rgba(HOUSING_HI))
    d.line((size - 2, 1, size - 2, size - 2), fill=rgba(HOUSING_HI))
    return img


def slot_highlight(size=32):
    img = new(size, size)
    d = ImageDraw.Draw(img)
    d.rectangle((1, 1, size - 2, size - 2), outline=rgba(ACCENT))
    for x, y in ((1, 1), (size - 2, 1), (1, size - 2), (size - 2, size - 2)):
        img.putpixel((x, y), rgba(ACCENT_DIM))
    return img


def item_status(highlight):
    img = plate(16, 16)
    if highlight:
        ImageDraw.Draw(img).line((1, 1, 14, 1), fill=rgba(ACCENT))
    return img


def tile(alpha):
    img = sunken("#121314", 16, 16)
    if alpha < 255:
        px = img.load()
        for y in range(16):
            for x in range(16):
                r, g, b, _ = px[x, y]
                px[x, y] = (r, g, b, alpha)
    return img


def accelerator_part(name, seat):
    """
    A part of the particle accelerator on its assembly plate. The shape comes from the sprite of the part itself, so it
    is recognised at once: a stamped steel piece when the part is there, a hatched empty seat when it is not.
    """
    src = Image.open(ROOT / f"Resources/Textures/Structures/Power/Generation/PA/{name}.rsi/completed.png").convert("RGBA")
    src = src.crop((0, 0, 32, 32))
    sp = src.load()
    solid = lambda x, y: 0 <= x < 32 and 0 <= y < 32 and sp[x, y][3] > 127
    img = new(32, 32)
    px = img.load()
    for y in range(32):
        for x in range(32):
            if not solid(x, y):
                continue
            edge = not (solid(x - 1, y) and solid(x + 1, y) and solid(x, y - 1) and solid(x, y + 1))
            if seat:
                px[x, y] = rgba("#2A2D2F") if edge else rgba("#5F6664" if (x + y) % 5 == 0 else "#474D4C")
                continue
            r, g, b, _ = sp[x, y]
            light = (0.3 * r + 0.59 * g + 0.11 * b) / 255
            # Four tones of bare steel, whatever the paint of the part is.
            tone = "#1C1F21" if light < 0.16 else "#3A3F42" if light < 0.3 else "#565C5F" if light < 0.5 else "#83898B"
            px[x, y] = rgba(OUTLINE) if edge else rgba(tone)
    return img


PA_PARTS = ("end_cap", "control_box", "fuel_chamber", "power_box", "emitter_starboard", "emitter_fore", "emitter_port")


def frame_pieces():
    """The storage window border, cut into the nine pieces the storage UI expects."""
    big = housing(24, 24)
    # No screws on a storage frame, the pieces repeat.
    ImageDraw.Draw(big).rectangle((2, 2, 21, 21), fill=rgba(HOUSING))
    big = big.copy()
    d = ImageDraw.Draw(big)
    d.line((1, 1, 22, 1), fill=rgba(HOUSING_HI))
    d.line((1, 1, 1, 22), fill=rgba(HOUSING_HI))
    names = {
        (0, 0): "topLeft", (1, 0): "top", (2, 0): "topRight",
        (0, 1): "left", (1, 1): "center", (2, 1): "right",
        (0, 2): "bottomLeft", (1, 2): "bottom", (2, 2): "bottomRight",
    }
    for (cx, cy), name in names.items():
        save_hud(big.crop((cx * 8, cy * 8, cx * 8 + 8, cy * 8 + 8)), f"Storage/piece_{name}.png")


def sidebar(name):
    img = housing(16, 16)
    ImageDraw.Draw(img).rectangle((2, 2, 13, 13), fill=rgba(HOUSING))
    d = ImageDraw.Draw(img)
    if name in ("mid", "bottom", "fat"):
        d.line((0, 0, 15, 0), fill=rgba(HOUSING))
        d.line((1, 0, 14, 0), fill=rgba(HOUSING))
    if name in ("top", "mid", "fat"):
        d.line((1, 15, 14, 15), fill=rgba(HOUSING))
        d.line((1, 14, 14, 14), fill=rgba(HOUSING))
    save_hud(img, f"Storage/sidebar_{name}.png")


def slot_icons():
    """Slot hints from the default theme, repainted from pale blue to cold ash so they read as stencils."""
    src = ROOT / "Resources/Textures/Interface/Default/Slots"
    tint = rgba("#7F8A90")
    names = []
    for path in sorted(src.glob("*.png")):
        img = Image.open(path).convert("RGBA")
        px = img.load()
        for y in range(img.height):
            for x in range(img.width):
                r, g, b, a = px[x, y]
                if not a:
                    continue
                lum = (0.3 * r + 0.59 * g + 0.11 * b) / 255
                px[x, y] = tuple(round(c * lum) for c in tint[:3]) + (a,)
        save_hud(img, f"Slots/{path.name}")
        names.append(path.name)
    lines = ["# SPDX-License-Identifier: AGPL-3.0-or-later", "", "- files:"]
    lines += [f"  - {n}" for n in names]
    lines += [
        '  license: "CC-BY-NC-SA-3.0"',
        '  copyright: "Recoloured by Tools/_BW/device_ui.py from Textures/Interface/Default/Slots, taken from goonstation '
        'at commit e77d85d9c1d93aa32da7702737ceeac2b56738ac, modified by PixelTK, ID slots by YoungThugSS14"',
        '  source: "https://github.com/goonstation/goonstation"',
        "",
    ]
    (HUD_OUT / "Slots/attributions.yml").write_text("\n".join(lines))


def hud():
    save_hud(slot(), "SlotBackground.png")
    save_hud(slot_highlight(), "slot_highlight.png")
    save_hud(item_status(False), "item_status_left.png")
    save_hud(item_status(True), "item_status_left_highlight.png")
    save_hud(item_status(False), "item_status_right.png")
    save_hud(item_status(True), "item_status_right_highlight.png")
    save_hud(tile(200), "Storage/tile_empty.png")
    save_hud(tile(255), "Storage/tile_empty_opaque.png")
    frame_pieces()
    for name in ("top", "mid", "bottom", "fat"):
        sidebar(name)
    slot_icons()


def main():
    save(key(12, 12, 2), "key.png")
    save(key(12, 12, 2, pressed=True), "key_pressed.png")
    save(key(8, 8, 1), "key_small.png")
    save(key(8, 8, 1, pressed=True), "key_small_pressed.png")
    save(key(7, 13, 2), "grabber.png")
    save(key(6, 6, 1), "scroll_grabber.png")
    save(key(11, 12, 2), "thumb.png")
    save(close_key(), "close.png")

    save(housing(), "housing.png")
    save(plate(), "plate.png")
    save(header(), "header.png")
    save(header_alert(), "header_alert.png")
    # Screens are tiled and the engine draws every tile separately, so keep this one large. The height without the
    # rims has to stay a multiple of the scanline step.
    save(sunken(SCREEN, 64, 64, scanlines=True), "screen.png")
    save(monitor(), "monitor.png")
    save(check(False), "check_off.png")
    save(check(True), "check_on.png")
    save(frame(), "frame.png")
    save(sunken(WELL), "well.png")
    save(tooltip(), "tooltip.png")
    save(stripe(), "stripe.png")

    save(led(LED_GREEN, False, 10), "led_off.png")
    save(led(LED_GREEN, True, 10), "led_on.png")
    save(segment(ACCENT_DIM), "segment.png")
    save(groove(), "groove.png")
    save(groove(ACCENT_DIM), "groove_fill.png")
    save(switch_track(), "switch_track.png")
    save(blank(), "blank.png")

    save(body(CABINET, 11, bare=1.3), "body_cabinet.png")
    save(body(MACHINE, 23, chips=22, scratches=7, bare=1.25), "body_machine.png")
    save(body(HANDHELD, 5, screws=False, chips=12, scratches=3, bare=1.3), "body_handheld.png")
    save(body(SLATE, 5, screws=False, chips=12, scratches=3), "body_slate.png")
    save(shell_plate(), "shell_plate.png")
    save(rimmed(SCREEN, scanlines=True), "shell_screen.png")
    save(rimmed(WELL), "shell_well.png")
    save(folder(), "body_folder.png")
    save(sheet(), "sheet.png")
    save(page(), "page.png")
    save(dial(), "dial.png")
    save(drum(), "drum.png")
    save(breaker(False), "breaker_off.png")
    save(breaker(True), "breaker_on.png")
    save(guard(False), "guard.png")
    save(guard(True), "guard_open.png")
    save(hazard(), "hazard.png")
    save(led(LED_AMBER, True, 10), "led_amber.png")
    save(led(LED_RED, True, 10), "led_red.png")
    save(pda_case(), "pda_case.png")
    save(pda_band(), "pda_band.png")
    save(bezel(), "bezel.png")

    save(body(OFFICE, 41, screws=False, chips=10, scratches=4, bare=1.35), "body_office.png")
    save(lacquer(), "body_lacquer.png")
    save(body_canvas(), "body_canvas.png")
    save(canvas(POCKET, 43), "pocket.png")
    save(body(ENAMEL, 47, screws=False, chips=5, scratches=3, bare=0.6), "body_enamel.png")
    save(chrome(), "chrome.png")
    save(record(), "record.png")
    save(record_label(), "record_label.png")
    save(title_strip(), "title_strip.png")
    save(tag(), "tag.png")
    save(maker_plate(), "maker_plate.png")
    save(shutter(), "shutter.png")
    save(coil_turn(), "coil_turn.png")
    save(fuse(), "fuse.png")
    save(knob(), "knob.png")
    save(starter_ring(), "starter_ring.png")
    save(starter_button(), "starter_button.png")
    save(wrench(), "wrench.png")
    save(lamp_socket(), "lamp_socket.png")
    save(hasp(), "hasp.png")
    for kind in ("plasma", "uranium", "liquid"):
        save(fuel_mark(kind), f"fuel_{kind}.png")
    for part in PA_PARTS:
        save(accelerator_part(part, False), f"pa_{part}.png")
        save(accelerator_part(part, True), f"pa_{part}_seat.png")
    save(weight(), "weight.png")
    save(pull_tab(), "pull_tab.png")
    save(pull_tab(pressed=True), "pull_tab_pressed.png")
    save(grille(), "grille.png")
    save(feed_slot(), "feed_slot.png")
    save(fax_sheet(), "fax_sheet.png")
    save(lever_track(), "lever_track.png")
    save(lever_knob(), "lever_knob.png")
    save(rack_rail(), "rack_rail.png")
    save(contacts(), "contacts.png")
    save(board(), "board.png")
    hud()
    print(f"wrote {len(list(OUT.glob('*.png')))} textures to {OUT} and {len(list(HUD_OUT.rglob('*.png')))} to {HUD_OUT}")


if __name__ == "__main__":
    main()
