"""Build the NanoParty RSI sheets. Run with Python 3 and Pillow."""

import json
import math
from pathlib import Path

from PIL import Image, ImageColor, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "Resources/Textures/_BW/NanoParty"

# Shared ramps run from the contact shadow to the sunlit edge.
INK = "#151521"
STEEL = ("#252534", "#343644", "#484b5d", "#62687a", "#838c9c", "#a9b5c3", "#dce5e6", "#fffbe6")
RED = ("#492333", "#772c39", "#ac3b39", "#d4543d", "#f38454", "#ffba76")
BRASS = ("#64372b", "#9d542c", "#d88530", "#f5b940", "#ffe587")
GLASS = ("#192435", "#203d57", "#2c6683", "#51a4b8", "#8cdfdf", "#e0fff3")
GREEN = ("#143037", "#196058", "#38b580", "#81f7a5", "#e2ffbc")
MARKS = {
    "cross": ("#802b3e", "#c84042", "#ff6853", "#ffae85"),
    "square": ("#235172", "#318eb4", "#62d5f4", "#b0faff"),
    "circle": ("#935027", "#d98926", "#ffc443", "#fff28b"),
}


def canvas(width=32, height=32):
    image = Image.new("RGBA", (width, height))
    return image, ImageDraw.Draw(image)


def stamp(draw, x, y, rows, colors):
    for j, row in enumerate(rows):
        for i, pixel in enumerate(row):
            if pixel != ".":
                draw.point((x + i, y + j), colors[pixel])


def panel(draw, box, cut, face, edge=INK):
    """Octagonal panel with an optional one-pixel rim."""
    l, t, r, b = box
    draw.polygon([(l + cut, t), (r - cut, t), (r, t + cut), (r, b - cut),
                  (r - cut, b), (l + cut, b), (l, b - cut), (l, t + cut)], face, edge)


def stud(draw, x, y, light=STEEL[4]):
    draw.line((x, y + 1, x + 1, y + 1), INK)
    draw.line((x, y, x + 1, y), light)


def stripes(draw, box, period=8):
    l, t, r, b = box
    for y in range(t, b + 1):
        paint = BRASS[3] if y == t else BRASS[1] if y == b else BRASS[2]
        for x in range(l, r + 1):
            draw.point((x, y), paint if (x + y) % period < period // 2 else STEEL[0])


def save(name, size, states, directional=()):
    folder = OUT / f"{name}.rsi"
    folder.mkdir(parents=True, exist_ok=True)
    listed = []
    for state, (frames, delay) in states.items():
        width, height = size
        columns = math.ceil(math.sqrt(len(frames)))
        rows = math.ceil(len(frames) / columns)
        sheet = Image.new("RGBA", (width * columns, height * rows), (0, 0, 0, 0))
        for index, frame in enumerate(frames):
            assert frame.size == size, (name, state)
            sheet.paste(frame, (index % columns * width, index // columns * height))
        sheet.save(folder / f"{state}.png")
        entry = {"name": state}
        if state in directional:
            assert len(frames) == 4
            entry["directions"] = 4
        elif len(frames) > 1:
            entry["delays"] = [[delay] * len(frames)]
        listed.append(entry)
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": "Made for Blue Wing by Tools/_BW/nanoparty_sprites.py",
        "size": {"x": size[0], "y": size[1]},
        "states": listed,
    }
    (folder / "meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8", newline="\n")


def one(image):
    return [image], 0


def symbol(draw, kind, center, size, thickness, color, dy=0):
    l, r = center - size // 2, center + size // 2 - 1
    t, b = l + dy, r + dy
    if kind == "cross":
        a, c = thickness - 1, center
        draw.polygon([(l, t + a), (l + a, t), (c, t + size // 2 - a),
                      (r - a, t), (r, t + a), (c + a, c + dy),
                      (r, b - a), (r - a, b), (c, c + dy + a),
                      (l + a, b), (l, b - a), (c - a, c + dy)], color)
    elif kind == "square":
        draw.rectangle((l, t, r, b), outline=color, width=thickness)
    else:
        draw.ellipse((l, t, r, b), outline=color, width=thickness)


def plate(kind):
    image, d = canvas(64, 64)
    d.rectangle((0, 0, 63, 63), INK)
    panel(d, (1, 1, 62, 62), 4, STEEL[1], STEEL[0])
    panel(d, (1, 1, 62, 60), 4, STEEL[2], STEEL[3])
    d.line((6, 1, 56, 1), STEEL[4])
    panel(d, (4, 4, 59, 57), 6, STEEL[1], STEEL[0])
    panel(d, (5, 6, 58, 57), 5, "#3b3e4c", STEEL[2])
    for x in (4, 58):
        for y in (4, 56):
            stud(d, x, y)
    # Latches and short registration marks along the edges of the moving floor.
    for x in (0, 60):
        d.rectangle((x, 24, x + 3, 39), STEEL[0])
        for y in (25, 30, 35):
            d.rectangle((x + 1, y, x + 2, y + 3), STEEL[2])
            d.line((x + 1, y, x + 2, y), STEEL[3])
    for y in (2, 59):
        d.line((24, y, 39, y), STEEL[1], 2)
        for x in range(25, 40, 4):
            d.line((x, y + 1, x + 1, y), STEEL[4])
    for x in (9, 54):
        for y in (11, 52):
            dx, dy = (4 if x == 9 else -4), (4 if y == 11 else -4)
            d.line((x, y + dy, x, y, x + dx, y), STEEL[3])
    if kind in MARKS:
        shadow, low, paint, high = MARKS[kind]
        for offset, color in ((2, INK), (1, shadow), (0, low), (-1, paint)):
            symbol(d, kind, 32, 36, 8, color, offset)
        # One-pixel chips in the enamel, deliberately away from the silhouettes.
        for x, y in {"circle": [(22, 18), (18, 22), (40, 43), (45, 37)],
                     "square": [(21, 14), (26, 16), (44, 37), (38, 45)],
                     "cross": [(19, 18), (22, 19), (40, 42), (44, 39)]}[kind]:
            d.line((x, y, x + 1, y), low)
            d.point((x, y + 1), high)
    return image


def pit():
    image, d = canvas(64, 64)
    d.rectangle((0, 0, 63, 63), "#070711")
    for x in (0, 60):
        d.rectangle((x, 0, x + 3, 63), STEEL[0])
        d.rectangle((x + 1, 23, x + 2, 40), STEEL[2])
    for i, color in enumerate((STEEL[1], STEEL[0], INK, "#0e0e1a")):
        y = 4 + 4 * i
        d.rectangle((4, y, 59, y + 3), color)
        for x in (9, 20, 42, 53):
            d.line((x, y, x, y + 3), "#090911", 3)
    for y in (0, 60):
        d.rectangle((0, y, 63, y + 3), STEEL[1], INK)
        stripes(d, (22, y + 1, 41, y + 2))
    for x in (27, 35):
        d.line((x, 4, x, 12, x - 2, 14, x - 2, 18), STEEL[2])
    return image


def sign(kind):
    image, d = canvas()
    d.rectangle((0, 0, 31, 31), STEEL[1], INK)
    panel(d, (1, 1, 30, 29), 3, STEEL[2], STEEL[3])
    panel(d, (3, 3, 28, 27), 3, "#111926")
    d.line((6, 28, 25, 28), STEEL[4])
    for x in (2, 28):
        for y in (2, 27):
            stud(d, x, y)
    if kind in MARKS:
        ramp = MARKS[kind]
        symbol(d, kind, 16, 20, 6, ramp[0], -1)
        symbol(d, kind, 16, 18, 4, ramp[3], -1)
        highlight = ImageColor.getcolor(ramp[3], "RGBA")
        for y in range(7, 25, 3):
            for x in range(7, 25):
                if image.getpixel((x, y)) == highlight:
                    d.point((x, y), ramp[2])
    else:
        for x in (10, 15, 20):
            d.rectangle((x, 14, x + 1, 15), GLASS[2])
    return image


def plates():
    save("plate", (64, 64), {
        "blank": one(plate("blank")), "cross": one(plate("cross")), "square": one(plate("square")),
        "circle": one(plate("circle")), "down": one(pit()),
    })
    save("sign", (32, 32), {kind: one(sign(kind)) for kind in ("blank", "cross", "square", "circle")})



def device(lit, armed):
    image, d = canvas()
    colors = dict(zip("0123456", STEEL), X=INK, a=BRASS[1], b=BRASS[3], c=BRASS[4],
                  r=RED[1], R=RED[3], w=STEEL[7], h="#ff5144", p="#ffc3a0")
    if armed:
        # The outer claws fold down at the temples. Keep the eyes at y=6 clear.
        stamp(d, 9, 0, [
            "....XXXXX....",
            "...X54432X...",
            ".XXX0rrr0XXX.",
            "X54X0pph0X45X",
            "X2bX0hhh0Xb2X",
            "X10XXXXXXX01X",
            "X3X.......X3X",
            ".X.........X.",
        ], colors if lit else {**colors, "p": RED[3], "h": RED[2], "r": RED[0]})
        return image

    # Alternating pairs of feet lift while the seeker scuttles.
    for sx in (-1, 1):
        for sy in (-1, 1):
            lift = 2 if (sx == sy) == lit else 0
            x, y = 15 + sx * (10 - lift), 15 + sy * 6
            path = (15 + sx * 5, 15 + sy * 3, x, y, x + sx * 2, y + sy * 4)
            d.line(path, INK, 4)
            d.line(path, STEEL[3], 2)
            panel(d, (x - 2, y - 2, x + 2, y + 2), 1, STEEL[2])
            stud(d, x - 1, y - 1, STEEL[5])
            d.line((x + sx * 2, y + sy * 4, x + sx * 2, y + sy * 6), INK, 2)
    stamp(d, 7, 7, [
        ".....XXXXXXX.....",
        "....X6555443X....",
        "...X433222223X...",
        "..X42X00000X23X..",
        ".Xb2X3444433X2bX.",
        ".XcX35XXXXX24XcX.",
        "X4bX4XabbbaX2Xb4X",
        "X3aX3XbwwcbX1Xa3X",
        "X1aX2XbcbbbX1Xa1X",
        "X20X2XbbbaaX1X02X",
        ".X1X1XaaaaaX0X1X.",
        ".X10X2XXXXX1X01X.",
        "..X10X33332X01X..",
        "...X210000012X...",
        "....X0b0b0b0X....",
        ".....XXXXXXX.....",
    ], colors if lit else {**colors, "w": BRASS[3], "c": BRASS[2], "b": BRASS[1]})
    return image


def devices():
    save("device", (32, 32), {
        "hunt": ([device(True, False), device(False, False)], 0.35),
        "armed": ([device(True, True), device(False, True)], 0.12),
    })


# The same receiver, barrel and slide are used on the floor and in the finished pistol.
GUN_METAL = dict(zip("01234567", STEEL), X=INK, r=RED[1], R=RED[3], o=RED[4], a=BRASS[3],
                 w="#693837", t="#a5573c", h="#de8452", g=GREEN[3])
FRAME = [
    ".XXX....................",
    "X332XXXXXXXXXXXXXXXXXXXX",
    "X5554444444333444444443X",
    ".X32102R222221211111110X",
    "..X1111110000000XXXXXXX.",
    "..X0hhhh0XX...X1X.......",
    "..X0twwt0XX...X1X.......",
    ".X0thttw0X.XXX1X........",
    ".X0thwwt0XXXXXX.........",
    ".X0ttttw0X..............",
    "X0thwwtwX...............",
    "X0ttttwwX...............",
    "X0w0www0X...............",
    "X1110000X...............",
    ".XXXXXXX................",
]
BARREL = [
    "XXXXXXX............XXX",
    "X55554XXXXXXXXXXXXXX4X",
    "X32332666655555554432X",
    "X10111333333322222211X",
    "XXrr0XXXXXXXXXXXXXXX0X",
    ".XXX................XX",
]
SLIDE = [
    "..XXX................XX.",
    ".X3gXXXXXXXXXXXXXXXXXaX.",
    ".X665555556666555554443X",
    "X432323234XXXX3444oRRR2X",
    "X32121212312222333Rrrr1X",
    "X2101010122222222211111X",
    ".XXXXXXXXXXXXXXXXXXXXXX.",
]


def gun_part(kind):
    image, d = canvas()
    x, y, pixels = {"frame": (4, 9, FRAME), "barrel": (5, 13, BARREL), "bolt": (4, 12, SLIDE)}[kind]
    stamp(d, x, y, pixels, GUN_METAL)
    return image


def pistol(state):
    image, d = canvas()
    if state != "mag-0":
        stamp(d, 3, 11, FRAME, GUN_METAL)
        stamp(d, 7, 8, BARREL, GUN_METAL)
        stamp(d, 0 if state == "bolt-open" else 4, 6, SLIDE, GUN_METAL)
    if state in ("mag-0", "icon"):
        stamp(d, 2, 24, ["XXXXXXXXXX", "X4332RRr0X", "XXXXXXXXXX"], GUN_METAL)
    return image


def carried_pistol(slot):
    frames = []
    # RSI order is south, north, east, west. The far hand passes behind the body.
    if slot.startswith("equipped"):
        for x in (16, None, None, 14):
            image, d = canvas()
            if x is not None:
                stamp(d, x, 18, ["XXXX", "XwtX", ".X4X", ".X2X", ".XRX", "..XX"], GUN_METAL)
            frames.append(image)
        return frames, 0

    left = slot == "inhand-left"
    for direction, x in enumerate((20, 1, 20, 10) if left else (1, 20, 12, 6)):
        image, d = canvas()
        rows = ["XXgX......", "X454X.....", "X12X5X....", ".XwXX5X...", ".XtX.X4X..",
                "..X...XRX.", ".......XXX"]
        if direction == 2 and left or direction == 3 and not left:
            rows = [row[4:] for row in rows]
        if direction == 3 or direction < 2 and x == 1:
            rows = [row[::-1] for row in rows]
        stamp(d, x, 16, rows, GUN_METAL)
        frames.append(image)
    return frames, 0


def bench(slot=None):
    image, d = canvas()
    if slot is not None:
        x = 5 + slot * 8
        d.rectangle((x, 22, x + 4, 24), GREEN[2])
        d.line((x, 22, x + 4, 22), GREEN[4])
        d.line((x + 1, 23, x + 3, 23), GREEN[3])
        stamp(d, (4, 5, 4)[slot], (11, 9, 6)[slot],
              (["333333333333.", ".XtwX.X..X...", ".XwtX.XXX....", "XtwX.........", "XXXX........."],
               ["2555555555543", "1000000000001"], ["555555555554", "323232212RR2", "111111111111"])[slot],
              GUN_METAL)
        return image

    for x in (2, 24):
        d.rectangle((x, 19, x + 5, 30), STEEL[1], INK)
        d.line((x + 1, 21, x + 1, 28), STEEL[3])
    panel(d, (2, 8, 29, 27), 1, STEEL[1])
    panel(d, (0, 3, 31, 20), 2, "#925533")
    d.rectangle((1, 5, 30, 16), "#c88246")
    d.line((2, 4, 29, 4), "#f4b961")
    d.line((1, 17, 30, 17), "#fad17c")
    for y in (8, 13):
        d.line((1, y, 30, y), "#99542e")
    # Recessed assembly pad with slots for the parts, and a red cast-iron vise.
    panel(d, (2, 5, 18, 16), 1, "#243340")
    for x in (4, 8, 12, 16):
        for y in (7, 10, 13):
            d.point((x, y), GLASS[2])
    stamp(d, 19, 3, [
        "........XX..", "..XXXXXX55X.", ".X65555433X.", ".X22111100X.",
        "..XRRRrrXX..", "..XXXXXXX...", ".X6555543X..", ".X4222221X..",
        "..XoRRRrX...", "..XrX3XrX...", ".XrrX4XrrX..", ".XXX343XXX..",
        "X655555554X.", ".X..XXX..X..",
    ], GUN_METAL)
    for x in (1, 26):
        d.rectangle((x, 17, x + 4, 20), STEEL[2], INK)
        stud(d, x + 1, 18, STEEL[5])
    for x in (5, 13, 21):
        d.rectangle((x - 1, 21, x + 5, 25), STEEL[0], INK)
        d.line((x, 24, x + 4, 24), STEEL[2])
    return image


def factory():
    kinds = ("frame", "barrel", "bolt")
    save("bench", (32, 32), {"bench": one(bench()), **{k: one(bench(i)) for i, k in enumerate(kinds)}})
    save("parts", (32, 32), {k: one(gun_part(k)) for k in kinds})
    states = {k: one(pistol(k)) for k in ("icon", "base", "bolt-open", "mag-0")}
    slots = ("inhand-left", "inhand-right", "equipped-BELT", "equipped-SUITSTORAGE")
    states.update({k: carried_pistol(k) for k in slots})
    save("pistol", (32, 32), states, slots)



def chassis(d, end):
    # Couplers meet at the edge of each five-tile car.
    for x in ([0, 147] if end == 155 else [0]):
        d.rectangle((x, 43, x + 12, 52), STEEL[0], INK)
        d.line((x, 45, x + 12, 45), STEEL[3])
        for dx in (2, 6, 10):
            d.line((x + dx, 43, x + dx, 51), INK)
    for y in (6, 76):
        for x in (12, end - 48):
            panel(d, (x, y, x + 39, y + 13), 3, STEEL[0])
            for dx in (3, 25):
                panel(d, (x + dx, y - 2, x + dx + 11, y + 15), 2, STEEL[1])
                d.line((x + dx + 2, y - 1, x + dx + 9, y - 1), STEEL[3])
                d.line((x + dx + 1, y + 13, x + dx + 10, y + 13), STEEL[2])
            panel(d, (x + 9, y + 1, x + 30, y + 12), 2, STEEL[2])
            for dx in range(12, 30, 4):
                d.line((x + dx, y + 2, x + dx, y + 11), STEEL[0], 2)
    panel(d, (4, 10, end, 85), 4, STEEL[1])
    for y in (11, 80):
        d.rectangle((8, y, end - 4, y + 4), STEEL[0])
        d.line((8, y, end - 4, y), STEEL[3])
        for x in range(11, end - 6, 7):
            stud(d, x, y + 2, STEEL[2])
    for x in (5, end - 6):
        for y in (19, 62):
            panel(d, (x, y, x + 5, y + 14), 1, STEEL[2])
            for dy in (2, 6, 10):
                stud(d, x + 2, y + dy)


def fan(d, x, y):
    for radius, color in [(16, INK), (15, STEEL[3]), (14, STEEL[1]), (12, INK)]:
        d.ellipse((x - radius, y - radius, x + radius, y + radius), color)
    d.arc((x - 15, y - 15, x + 15, y + 15), 185, 294, STEEL[5])
    for i in range(8):
        def blade(dx, dy):
            angle = i * math.tau / 8
            return (x + round(dx * math.cos(angle) - dy * math.sin(angle)),
                    y + round(dx * math.sin(angle) + dy * math.cos(angle)))
        d.polygon([blade(2, 0), blade(7, -5), blade(10, -5), blade(11, -1), blade(8, 1)],
                  STEEL[2])
        d.line([blade(4, -1), blade(8, -5), blade(10, -5)], STEEL[3])
    d.ellipse((x - 4, y - 4, x + 4, y + 4), STEEL[2], INK)
    stud(d, x - 1, y - 1, STEEL[5])


def locomotive(d):
    # Red diesel with cream waist stripes wrapping around the cab.
    panel(d, (9, 15, 113, 80), 4, RED[0])
    panel(d, (10, 16, 111, 77), 3, RED[2], RED[1])
    d.rectangle((12, 17, 107, 21), RED[3])
    d.line((14, 17, 106, 17), RED[4])
    d.rectangle((12, 70, 107, 76), RED[1])
    for y in (22, 68):
        d.rectangle((11, y, 103, y + 2), "#ecd6a5" if y == 22 else "#c99b73")
    # Rear grille, fan shroud, exposed pipes and exhaust stacks.
    panel(d, (12, 27, 24, 65), 2, STEEL[0], RED[0])
    for y in range(29, 65, 4):
        d.line((14, y, 22, y), STEEL[3])
        d.line((14, y + 1, 22, y + 1), STEEL[2])
    for y in (30, 61):
        d.rectangle((26, y - 2, 87, y + 2), STEEL[1], INK)
        d.line((28, y - 1, 85, y - 1), STEEL[4])
        for x in (30, 51, 72):
            d.rectangle((x, y - 3, x + 4, y + 3), RED[1], RED[0])
            d.line((x + 1, y - 2, x + 3, y - 2), RED[3])
    panel(d, (26, 34, 86, 59), 4, STEEL[2])
    for x in (42, 75):
        fan(d, x, 46)
    for y in (30, 51):
        panel(d, (91, y, 98, y + 14), 2, RED[0])
        panel(d, (91, y, 98, y + 11), 2, STEEL[3])
        panel(d, (93, y + 2, 96, y + 9), 1, INK, STEEL[1])

    # Split windscreen, projecting buffer, headlights and their steel guards.
    panel(d, (134, 20, 159, 75), 8, STEEL[1])
    for y in (29, 53):
        for k in range(3):
            x = 151 - k * 2
            d.line((x, y + k * 5, x + 6, y + k * 5 + 2), STEEL[3], 2)
    body = [(103, 13), (128, 13), (151, 28), (155, 39), (155, 56), (151, 67),
            (128, 82), (103, 82), (99, 78), (99, 17)]
    d.polygon(body, RED[1], INK)
    d.polygon([(100, 17), (104, 14), (128, 14), (150, 29), (154, 40),
               (154, 54), (150, 63), (126, 76), (100, 76)], RED[2])
    d.polygon([(100, 17), (104, 14), (127, 14), (149, 29), (145, 32),
               (122, 21), (100, 21)], RED[3])
    d.line((104, 14, 127, 14, 145, 26), RED[4])
    for y, dy, color in [(22, 1, "#ffe4af"), (71, -1, "#d4a579")]:
        d.polygon([(100, y), (127, y), (149, y + 14 * dy), (149, y + 18 * dy),
                   (125, y + 4 * dy), (100, y + 4 * dy)], color)
    panel(d, (102, 27, 126, 68), 3, RED[1], RED[0])
    panel(d, (103, 27, 125, 65), 2, RED[3], RED[2])
    d.line((106, 28, 122, 28), RED[4])
    for y in (31, 57):
        d.rectangle((105, y, 122, y + 5), RED[1], RED[0])
        for x in range(107, 122, 3):
            d.line((x, y + 1, x, y + 4), RED[3])
    # Stencilled unit number.
    stamp(d, 106, 40, [
        ".####...#######", "##..##..#######", "##..##.......##", "##..##......##.",
        "##..##.....##..", "##..##....##...", "##..##....##...", ".####.....##...",
    ], {"#": "#ffe4b9"})
    for y, dy in ((45, -1), (48, 1)):
        def pane(points, color):
            d.polygon([(x, y + dy * v) for x, v in points], color)
        pane([(126, 0), (140, 0), (140, 11), (126, 20)], INK)
        pane([(128, 2), (138, 2), (138, 10), (128, 16)], GLASS[1])
        pane([(129, 2), (136, 2), (136, 11), (129, 15)], GLASS[2])
        pane([(129, 6), (137, 2), (137, 5), (129, 9)], GLASS[3])
        d.line((129, y + 12 * dy, 135, y + 9 * dy), GLASS[4])
        d.line((128, y + 2 * dy, 128, y + 16 * dy), GLASS[0])
        ly = 47 + dy * 15
        panel(d, (144, ly - 5, 154, ly + 5), 3, STEEL[1])
        panel(d, (147, ly - 3, 153, ly + 3), 2, BRASS[3], BRASS[1])
        d.rectangle((149, ly - 2, 152, ly + 2), "#fffaaf")
        d.line((152, ly - 1, 152, ly + 1), "#ffffff")
    for x in (144, 148):
        d.line((x, 42, x + 3, 47, x, 52), "#ffdb92", 2)
    for y in (16, 76):
        d.line((104, y, 122, y), RED[0], 2)
        d.line((105, y, 121, y), STEEL[4])



def ore_car(d):
    # Recessed hopper. The seams of the rails continue behind its end walls.
    panel(d, (8, 13, 151, 82), 4, STEEL[2])
    panel(d, (11, 16, 148, 79), 4, STEEL[1], STEEL[4])
    panel(d, (14, 19, 145, 76), 3, "#211c29")
    d.rectangle((15, 23, 144, 71), "#392837")
    rocks = [
        ("#3a2734", "#66363a", "#99513c", "#d48048", "#f7b564"),
        ("#282231", "#46313a", "#70403b", "#9d5a40", "#c38153"),
        ("#232130", "#35303d", "#554450", "#7d6260", "#a7917f"),
    ]
    # Interlocking facets, with a vein of copper through the centre of the pile.
    courses = [
        [(23, 30, 7), (38, 29, 10), (57, 34, 13), (74, 29, 9), (89, 29, 10),
         (105, 32, 11), (121, 30, 10), (136, 30, 7)],
        [(28, 45, 12), (47, 42, 10), (66, 45, 13), (85, 43, 9), (98, 42, 9),
         (117, 46, 14), (135, 44, 8)],
        [(24, 58, 8), (39, 57, 11), (56, 55, 10), (77, 54, 14), (98, 55, 11),
         (111, 58, 7), (129, 57, 12)],
        [(31, 65, 10), (50, 67, 8), (63, 66, 8), (85, 65, 9), (103, 65, 10),
         (121, 65, 8), (137, 67, 6)],
    ]
    for row, course in enumerate(courses):
        for i, (x, y, r) in enumerate(course):
            shade = ("21212122", "1201012", "2010012", "2121212")[row]
            deep, low, mid, light, glint = rocks[int(shade[i])]
            skew = (i * 3 + row) % 5 - 2
            top = (x + skew, y - r)
            left, right = (x - r, y - 2), (x + r, y - r // 2)
            ridge = (x - skew + (i % 3 - 1) * 3, y + (row + i) % 4 - 2)
            base = (x + r // 2, y + r)
            d.polygon([left, (x - r // 2, y - r + 2), top, right, (x + r - 1, y + 3),
                       base, (x - r + 2, y + r - 2)], deep, INK)
            d.polygon([left, top, ridge, (x - r + 3, y + r - 4)], mid)
            d.polygon([ridge, top, right, (x + r - 3, y + 2), base], low)
            d.polygon([left, (x - r // 2, y - r + 2), top, (x + 2, y - 5), ridge], light)
            if (i + row) % 2:
                d.polygon([top, right, ridge], mid)
                d.line([top, ridge], light)
            d.line((x - r + 2, y - 4, x - r // 2, y - r + 2, top[0], top[1]), glint)
    for x, y in ((19, 34), (32, 46), (39, 49), (60, 31), (74, 38), (88, 52),
                 (107, 30), (116, 62), (134, 40), (127, 46), (91, 67), (43, 62)):
        stamp(d, x, y, ["..32.", ".3221", "2100.", ".00.."], dict(zip("0123", rocks[1])))
    for y in (13, 75):
        for x in (11, 41, 74, 107, 138):
            panel(d, (x, y, x + 10, y + 7), 1, STEEL[2])
            d.line((x + 1, y + 1, x + 9, y + 1), STEEL[4])
            stud(d, x + 4, y + 3)
        for x in (25, 122):
            stripes(d, (x, y + 2, x + 12, y + 5))


def tanker(d):
    # Curved highlights are stepped independently of the tank's retaining straps.
    enamel = ("#30384a", "#45596b", "#647d88", "#91a7a5", "#b9ccc0", "#e0e5cc")
    for x, y, w, h, radius, color in [
        (10, 14, 149, 81, 24, INK), (11, 15, 148, 80, 23, enamel[0]),
        (12, 16, 147, 76, 22, enamel[1]), (13, 16, 145, 69, 20, enamel[2]),
        (15, 17, 143, 59, 18, enamel[3]), (19, 20, 138, 40, 10, enamel[4]),
        (26, 23, 132, 28, 3, enamel[5]),
    ]:
        d.rounded_rectangle((x, y, w, h), radius, color)
    d.line((37, 31, 118, 31), enamel[5])
    d.rectangle((14, 52, 144, 59), "#28747b")
    d.rectangle((15, 60, 143, 63), "#285365")
    d.line((14, 49, 144, 49), "#417f83")
    for x in (30, 59, 96, 125):
        d.rectangle((x, 15, x + 5, 80), STEEL[1], STEEL[0])
        for y, h, tone in [(16, 4, 2), (20, 19, 4), (23, 5, 5), (40, 19, 3), (60, 9, 2)]:
            d.rectangle((x + 1, y, x + 4, y + h - 1), STEEL[tone])
        for y in (13, 74):
            panel(d, (x - 1, y, x + 6, y + 8), 1, STEEL[2])
            stud(d, x + 2, y + 3, STEEL[5])
    # Access ladder, raised valve wheel and an orange flammable goods placard.
    for x in (73, 85):
        d.line((x, 53, x, 82), INK, 3)
        d.line((x, 53, x, 81), STEEL[4])
    for y in range(60, 82, 5):
        d.rectangle((74, y, 84, y + 2), STEEL[1])
        d.line((74, y, 84, y), STEEL[5])
    for r, color in [(14, enamel[1]), (12, INK), (11, STEEL[4]), (9, STEEL[2]), (7, RED[0]), (6, RED[3]), (4, STEEL[0])]:
        d.ellipse((79 - r, 44 - r, 79 + r, 44 + r), color)
    d.line((74, 44, 84, 44), RED[3], 2)
    d.line((79, 39, 79, 49), RED[3], 2)
    stud(d, 78, 43, STEEL[6])
    panel(d, (103, 35, 123, 55), 10, BRASS[2])
    panel(d, (105, 37, 121, 53), 8, BRASS[3], BRASS[4])
    stamp(d, 110, 40, ["...X...", "...XX..", "..XXX..", "X.XXXX.", "XXXX.XX", "XXX..XX",
                       ".XX..X.", "..XXX..", ".......", ".XXXXX."], {"X": RED[0]})
    for y in (42, 46):
        d.line((40, y, 52, y), enamel[1], 2)


def coach(kind):
    image, d = canvas(160, 96)
    chassis(d, 135 if kind == "loco" else 155)
    {"loco": locomotive, "ore": ore_car, "tank": tanker}[kind](d)
    return image



def wall():
    image, d = canvas()
    d.rectangle((0, 0, 31, 31), STEEL[0], INK)
    d.rectangle((1, 21, 30, 29), STEEL[1])
    for x in (2, 24):
        d.rectangle((x, 21, x + 5, 29), STEEL[2], STEEL[0])
        d.line((x + 1, 25, x + 1, 28), STEEL[3])
    for y in (25, 27):
        d.line((10, y, 21, y), STEEL[0])
    panel(d, (1, 1, 30, 23), 2, STEEL[2], STEEL[1])
    panel(d, (1, 1, 30, 20), 2, STEEL[3], STEEL[4])
    panel(d, (5, 4, 26, 17), 3, STEEL[2], STEEL[1])
    d.line((8, 18, 23, 18), STEEL[4])
    for x in (3, 27):
        for y in (3, 17):
            stud(d, x, y, STEEL[5])
    # Tally scratched into the paint.
    for x in (11, 13, 15, 17):
        d.line((x, 9, x, 13), STEEL[3])
    d.line((10, 13, 18, 9), "#74798a")
    return image


def cover():
    image, d = canvas()
    cement = ("#46404a", "#68616a", "#878087", "#aca8a0", "#cec9ba")
    panel(d, (1, 3, 30, 30), 3, cement[1])
    d.rectangle((2, 19, 29, 26), cement[2])
    panel(d, (1, 2, 30, 20), 3, cement[3], cement[0])
    d.line((2, 12, 2, 5, 4, 3, 26, 3), cement[4])
    d.line((5, 19, 21, 19), cement[4])
    for x in (5, 22):
        d.line((x, 8, x, 6, x + 3, 6, x + 3, 8), cement[0])
        d.line((x, 5, x + 3, 5), "#9c6549")
    d.line((11, 19, 13, 17, 13, 14, 17, 10), cement[2])
    d.line((12, 15, 10, 13, 8, 13), cement[2])
    for x, y in ((12, 7), (19, 12), (5, 15), (22, 21)):
        stamp(d, x, y, [".22..", "2012.", ".00..", ".34.."], dict(zip("01234", cement)))
    d.polygon([(26, 17), (30, 13), (30, 21), (28, 23), (25, 20)], cement[1])
    d.line((26, 16, 29, 13), cement[4])
    d.line((3, 22, 7, 22, 9, 24), cement[1])
    return image


def hatch():
    image, d = canvas()
    panel(d, (1, 1, 30, 30), 4, STEEL[1])
    panel(d, (2, 2, 29, 28), 4, STEEL[3], STEEL[4])
    panel(d, (5, 4, 26, 26), 3, STEEL[0])
    for y in (5, 22):
        stripes(d, (8, y, 23, y + 3))
    for x in (3, 27):
        for y in (7, 22):
            stud(d, x, y)
    for x in (6, 17):
        d.rectangle((x, 10, x + 8, 20), STEEL[2])
        d.line((x, 10, x + 8, 10), STEEL[4])
        d.line((x, 19, x + 8, 19), STEEL[1])
        for y in (12, 15):
            d.line((x + 2, y, x + 6, y), STEEL[0])
    return image


def finish():
    image, d = canvas()
    for x in range(0, 32, 8):
        for y in range(0, 32, 8):
            color = STEEL[5] if (x + y) % 16 else STEEL[0]
            d.rectangle((x, y, x + 7, y + 7), color)
    for x in (0, 29):
        d.rectangle((x, 0, x + 2, 31), STEEL[1])
        d.line((x + 1, 0, x + 1, 31), BRASS[3])
    return image


def rails(kind):
    image, d = canvas()
    top, bottom = {"top": (6, 31), "middle": (0, 31), "bottom": (0, 25)}[kind]
    for x in (3, 19):
        d.rectangle((x, top, x + 9, bottom), "#322535")
        d.rectangle((x + 1, top, x + 7, bottom), "#624137")
        d.line((x + 1, top, x + 1, bottom), "#90604a")
        for a, b in ((2, 10), (15, 20), (23, 29)):
            k = x + (a + x // 4) % 5 + 2
            d.line((k, max(top, a), k, min(b, bottom)), "#493037")
    if kind != "middle":
        y = 11 if kind == "top" else 14
        for x in (2, 18):
            panel(d, (x, y - 3, x + 11, y + 9), 2, STEEL[1])
            for dx in (2, 8):
                for dy in (-2, 7):
                    stud(d, x + dx, y + dy, STEEL[4])
        for dy, color in enumerate([INK, STEEL[2], STEEL[5], STEEL[4], STEEL[2], STEEL[0], INK]):
            d.line((0, y + dy, 31, y + dy), color)
    return image


def walls():
    save("wall", (32, 32), {"wall": one(wall())})
    save("cover", (32, 32), {"block": one(cover())})
    save("hatch", (32, 32), {"hatch": one(hatch()), "finish": one(finish())})
    save("rails", (32, 32), {kind: one(rails(kind)) for kind in ("top", "middle", "bottom")})


def shutter():
    image, d = canvas()
    d.rectangle((0, 0, 31, 31), STEEL[0], INK)
    for y in (2, 7, 19, 24):
        d.rectangle((4, y, 27, y + 3), STEEL[2])
        d.line((4, y, 27, y), STEEL[4])
        d.line((6, y + 1, 25, y + 1), STEEL[3])
    stripes(d, (4, 12, 27, 17))
    for x in (1, 27):
        d.rectangle((x, 1, x + 3, 30), STEEL[1])
        d.line((x + 1, 1, x + 1, 30), STEEL[3])
        for y in (3, 25):
            stud(d, x + 1, y)
    panel(d, (12, 11, 19, 19), 2, STEEL[2])
    d.rectangle((14, 14, 17, 15), RED[3])
    return image


def lamp(state):
    image, d = canvas()
    shades = {"off": STEEL[1:4], "free": GREEN[2:], "taken": MARKS["cross"][1:]}[state]
    for x, dx in ((3, 1), (28, -1)):
        for y, dy in ((3, 1), (28, -1)):
            path = (x, y + dy * 6, x, y, x + dx * 6, y)
            d.line(path, INK, 5, joint="curve")
            d.line(path, shades[0], 3, joint="curve")
            d.line(path, shades[1])
            d.point((x, y), shades[2])
    return image


def tunnel():
    save("train", (160, 96), {kind: one(coach(kind)) for kind in ("loco", "ore", "tank")})
    save("shutter", (32, 32), {"closed": one(shutter())})
    save("lamp", (32, 32), {state: one(lamp(state)) for state in ("off", "free", "taken")})



def saw_frame(size, step, lit=True):
    image, d = canvas(size, size)
    c = size // 2
    radius = c - 1
    teeth = 12 if size == 48 else 8
    pitch = math.tau / teeth
    steel = STEEL if lit else (STEEL[0],) + STEEL[:-1]

    def at(r, angle):
        return (round(c - 0.5 + r * math.cos(angle)), round(c - 0.5 + r * math.sin(angle)))

    def disc(r, color, edge=None):
        d.ellipse((c - r, c - r, c + r - 1, c + r - 1), color, edge)

    # Advance exactly one tooth per loop. Reflections stay fixed in world space.
    angles = [(i + (step % 4) / 4) * pitch for i in range(teeth)]
    root = radius - (6 if size == 48 else 4)
    disc(root + 1, steel[3], INK)
    for angle in angles:
        start = at(root, angle)
        tip = at(radius, angle + pitch * 0.78)
        bevel = at(radius - 1, angle + pitch * 0.38)
        heel = at(root - 1, angle + pitch * 0.58)
        d.polygon([start, bevel, tip, heel, at(root - 2, angle)], steel[5])
        d.line([start, bevel, tip, heel], INK)
        d.line([at(radius - 2, angle + pitch * 0.38), at(radius - 1, angle + pitch * 0.68)], steel[7])
    disc(root, steel[5], steel[3])
    disc(root - 2, steel[4])
    for angle in (0.32, 3.46):
        d.polygon([(c, c), at(root - 1, angle), at(root - 1, angle + 0.32)], steel[6])
        d.polygon([(c, c), at(root - 2, angle + 0.64), at(root - 2, angle + 0.95)], steel[3])
    for a in angles:
        d.line([at(root - 6, a), at(root - 3, a + 0.19)], steel[6], 2)
        d.line([at(root - 6, a), at(root - 3, a + 0.19)], steel[1])
    hub = c // 3
    disc(hub + 1, steel[2], INK)
    disc(hub - 1, RED[2] if lit else steel[3], RED[0] if lit else INK)
    disc(hub - 3, BRASS[3] if lit else steel[4], INK)
    stud(d, c - 1, c - 1, STEEL[7])
    return image


def saws():
    save("saw", (48, 48), {
        "idle": one(saw_frame(48, 0, lit=False)),
        "spin": ([saw_frame(48, i) for i in range(4)], 0.04),
        "icon": one(saw_frame(48, 0)),
    })


def harvester(step):
    image, d = canvas(64, 32)
    d.rectangle((2, 0, 29, 31), STEEL[0], INK)
    for y in (1, 26):
        d.rectangle((0, y, 39, y + 4), STEEL[1], INK)
        d.line((1, y + 1, 38, y + 1), STEEL[4])
    panel(d, (0, 4, 37, 27), 3, BRASS[1])
    panel(d, (1, 5, 35, 24), 2, BRASS[2], BRASS[3])
    panel(d, (3, 7, 16, 22), 2, STEEL[0], BRASS[0])
    for y in range(9, 22, 3):
        d.line((5, y, 14, y), STEEL[3])
        d.line((5, y + 1, 14, y + 1), STEEL[1])
    stripes(d, (19, 6, 28, 23), 12)
    panel(d, (29, 9, 49, 22), 2, STEEL[2])
    image.alpha_composite(saw_frame(32, step), (32, 0))
    for y in (7, 21):
        stud(d, 30, y, BRASS[4])
    return image


def blip(step):
    image, d = canvas()
    r = (7, 9, 11, 12, 13, 14)[step]
    alpha = (255, 255, 220, 180, 120, 55)[step]
    red = (255, 73, 71, alpha)
    core = (255, 234, 177, alpha)
    for angle in range(0, 360, 90):
        d.arc((16 - r, 16 - r, 15 + r, 15 + r), angle - 28, angle + 28, red, 2)
    panel(d, (10, 10, 21, 21), 3, (146, 27, 44, alpha), red)
    d.rectangle((15, 12, 16, 16), core)
    d.line((15, 18, 16, 18), core)
    return image


def sonar():
    image, d = canvas()
    d.rectangle((18, 1, 20, 7), STEEL[3], INK)
    panel(d, (6, 6, 24, 28), 3, STEEL[1])
    panel(d, (7, 6, 23, 24), 2, BRASS[2], BRASS[0])
    d.line((10, 7, 21, 7), BRASS[4])
    panel(d, (8, 8, 22, 21), 3, GREEN[0])
    for r in (3, 5):
        d.ellipse((15 - r, 15 - r, 15 + r, 15 + r), outline=GREEN[1])
    d.polygon([(15, 15), (16, 10), (19, 12)], GREEN[2])
    d.line((15, 15, 19, 12), GREEN[3])
    d.rectangle((11, 13, 12, 14), GREEN[4])
    d.point((18, 18), RED[4])
    for x in (10, 13, 16):
        d.line((x, 23, x, 26), INK)
    d.rectangle((19, 22, 21, 25), RED[3], RED[0])
    return image


def minefield():
    save("mine", (32, 32), {"blip": ([blip(step) for step in range(6)], 0.22)})
    save("sonar", (32, 32), {"icon": one(sonar())})
    save("harvester", (64, 32), {"move": ([harvester(step) for step in range(4)], 0.05)})


def picture(wide, step):
    image, d = canvas(64 if wide else 32, 32)
    l, t, r, b = (11, 8, 52, 23) if wide else (9, 14, 18, 22)
    d.rectangle((l, t, r, b), GLASS[0])
    for y in range(t + 1, b, 2):
        d.line((l, y, r, y), GLASS[1])
    d.line((l, b - 1, r, b - 1), GLASS[2])
    d.rectangle((l, t, l + 1, t + 1), RED[4] if step < 2 else RED[1])
    shift = (0, 1, 2, 1)[step]
    if wide:
        stamp(d, 15, 11, ["X...X.XXXX.", "XX..X.X...X", "XX..X.X...X", "X.X.X.XXXX.",
                          "X..XX.X....", "X..XX.X....", "X...X.X...."], {"X": GLASS[4]})
        for x in (32, 40, 48):
            d.line((x, 20, x + 2, 20), BRASS[3])
    for x in ([32 + shift, 46 - shift] if wide else [10 + shift, 16 - shift // 2]):
        d.rectangle((x, b - 4, x + 1, b - 2), GREEN[2])
        d.line((x, b - 5, x + 1, b - 5), GREEN[4])
    return image


def televisions():
    for name, state, wide in (("television", "wooden", False), ("television_wall", "wall", True)):
        frames = [picture(wide, step) for step in range(4)]
        save(name, frames[0].size, {state: (frames, 0.35)})


if __name__ == "__main__":
    for draw_all in (saws, plates, walls, tunnel, devices, minefield, factory, televisions):
        draw_all()
