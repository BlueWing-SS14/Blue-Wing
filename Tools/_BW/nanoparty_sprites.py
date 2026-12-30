import json
import math
import random
from pathlib import Path

from PIL import Image, ImageDraw

OUT = Path(__file__).resolve().parents[2] / "Resources/Textures/_BW/NanoParty"
LINE = "08090a"
STEEL = ["2b2f32", "4b5053", "6c7376", "8a9092", "b4bbbd"]
DARK = ["0c0d0d", "151617", "1d1f21", "25272a", "34373a", "43484c"]
RUST = ["2a1615", "54211f", "7c2a21", "b05a4e"]
AMBER = ["4a3a1c", "7d6130", "b58d48", "d0a052"]
GREEN = ["1e2620", "3f5440", "64805f", "86a77c", "c3dfb6"]
COPPER = ["4a3524", "8a5f3c", "c48a57"]
BLOOD = "5c1713"


def rgb(value, alpha=255):
    return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)


def canvas(width, height):
    image = Image.new("RGBA", (width, height), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image)


def save(name, size, states):
    folder = OUT / f"{name}.rsi"
    folder.mkdir(parents=True, exist_ok=True)
    listed = []
    for state, (frames, delay) in states.items():
        width, height = size
        columns = math.ceil(math.sqrt(len(frames)))
        rows = math.ceil(len(frames) / columns)
        sheet = Image.new("RGBA", (width * columns, height * rows), (0, 0, 0, 0))
        for index, frame in enumerate(frames):
            sheet.paste(frame, (index % columns * width, index // columns * height))
        sheet.save(folder / f"{state}.png")
        entry = {"name": state}
        if len(frames) > 1:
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


def polar(center, radius, angle):
    return center + math.cos(angle) * radius, center + math.sin(angle) * radius


def disc(draw, center, radius, color):
    draw.ellipse((center - radius, center - radius, center + radius, center + radius), fill=rgb(color))


def saw_frame(size, turn, teeth=14, lit=True):
    image, draw = canvas(size, size)
    middle = (size - 1) / 2
    outer = size / 2 - 1
    for shift, reach, color in ((0, outer, LINE), (0, outer - 1.2, STEEL[3 if lit else 1])):
        points = []
        for tooth in range(teeth):
            base = turn + tooth * math.tau / teeth
            points.append(polar(middle, reach * 0.80, base + shift))
            points.append(polar(middle, reach, base + math.tau / teeth * 0.35))
            points.append(polar(middle, reach * 0.83, base + math.tau / teeth * 0.55))
        draw.polygon(points, fill=rgb(color))
    disc(draw, middle, outer * 0.72, STEEL[2 if lit else 1])
    disc(draw, middle, outer * 0.66, STEEL[1])
    for blade in range(5):
        angle = turn * 1.0 + blade * math.tau / 5
        draw.line((*polar(middle, outer * 0.34, angle), *polar(middle, outer * 0.60, angle + 0.35)), fill=rgb(STEEL[3 if lit else 2]), width=1)
    draw.arc((middle - outer * 0.68, middle - outer * 0.68, middle + outer * 0.68, middle + outer * 0.68), 200, 275, fill=rgb(STEEL[4 if lit else 2]))
    disc(draw, middle, outer * 0.30, LINE)
    disc(draw, middle, outer * 0.26, RUST[2] if lit else DARK[4])
    disc(draw, middle, outer * 0.12, AMBER[3] if lit else STEEL[2])
    return image


def saws():
    step = math.tau / 14 / 4
    save("saw", (48, 48), {
        "idle": one(saw_frame(48, 0, lit=False)),
        "spin": ([saw_frame(48, step * index) for index in range(4)], 0.04),
        "icon": one(saw_frame(48, 0)),
    })


def symbol(draw, kind, box, color, width):
    x0, y0, x1, y1 = box
    if kind == "cross":
        draw.line((x0, y0, x1, y1), fill=rgb(color), width=width)
        draw.line((x0, y1, x1, y0), fill=rgb(color), width=width)
    elif kind == "square":
        draw.rectangle(box, outline=rgb(color), width=width)
    elif kind == "circle":
        draw.ellipse(box, outline=rgb(color), width=width)


MARKS = {"cross": "b05a4e", "square": "88aebb", "circle": "d0a052"}


def plate(kind):
    image, draw = canvas(64, 64)
    draw.rectangle((0, 0, 63, 63), fill=rgb(LINE))
    draw.rectangle((1, 1, 62, 62), fill=rgb(DARK[4]))
    draw.rectangle((1, 1, 62, 2), fill=rgb(DARK[5]))
    draw.rectangle((1, 1, 2, 62), fill=rgb(DARK[5]))
    draw.rectangle((1, 61, 62, 62), fill=rgb(DARK[2]))
    draw.rectangle((61, 1, 62, 62), fill=rgb(DARK[2]))
    draw.rectangle((7, 7, 56, 56), fill=rgb(DARK[3]), outline=rgb(DARK[1]))
    for x, y in ((4, 4), (58, 4), (4, 58), (58, 58)):
        draw.rectangle((x, y, x + 1, y + 1), fill=rgb(STEEL[1]))
    noise = random.Random(kind)
    for _ in range(26):
        x, y = noise.randint(9, 54), noise.randint(9, 54)
        draw.line((x, y, x + noise.randint(1, 4), y), fill=rgb(DARK[2]))
    if kind in MARKS:
        symbol(draw, kind, (15, 16, 48, 49), LINE, 9)
        symbol(draw, kind, (16, 15, 47, 46), MARKS[kind], 6)
    return image


def pit():
    image, draw = canvas(64, 64)
    for index, color in enumerate((DARK[2], DARK[1], DARK[0], "070808", "040505", "020202")):
        draw.rectangle((index * 3, index * 3, 63 - index * 3, 63 - index * 3), fill=rgb(color))
    draw.rectangle((0, 0, 63, 5), fill=rgb(DARK[3]))
    draw.line((0, 6, 63, 6), fill=rgb(LINE))
    for x in range(6, 64, 13):
        draw.line((x, 7, x, 16), fill=rgb(DARK[1]))
    return image


def sign(kind):
    image, draw = canvas(32, 32)
    draw.rectangle((0, 0, 31, 31), fill=rgb(LINE))
    draw.rectangle((1, 1, 30, 30), fill=rgb(STEEL[0]))
    draw.rectangle((1, 1, 30, 1), fill=rgb(STEEL[1]))
    draw.rectangle((3, 3, 28, 28), fill=rgb(LINE))
    draw.rectangle((4, 4, 27, 27), fill=rgb("0b0f0c"))
    for y in range(4, 28, 3):
        draw.line((4, y, 27, y), fill=rgb("101912"))
    if kind in MARKS:
        symbol(draw, kind, (8, 8, 23, 23), MARKS[kind], 4)
    else:
        draw.line((9, 16, 22, 16), fill=rgb(GREEN[1]), width=2)
    return image


def plates():
    save("plate", (64, 64), {
        "blank": one(plate("blank")), "cross": one(plate("cross")), "square": one(plate("square")),
        "circle": one(plate("circle")), "down": one(pit()),
    })
    save("sign", (32, 32), {kind: one(sign(kind)) for kind in ("blank", "cross", "square", "circle")})


def wall():
    image, draw = canvas(32, 32)
    draw.rectangle((0, 0, 31, 31), fill=rgb(LINE))
    draw.rectangle((1, 1, 30, 30), fill=rgb(DARK[4]))
    draw.rectangle((1, 1, 30, 2), fill=rgb(DARK[5]))
    draw.rectangle((1, 29, 30, 30), fill=rgb(DARK[2]))
    draw.rectangle((5, 6, 26, 25), fill=rgb(DARK[3]), outline=rgb(DARK[1]))
    draw.line((6, 25, 26, 25), fill=rgb(DARK[5]))
    for x, y in ((3, 4), (28, 4), (3, 27), (28, 27)):
        draw.point((x, y), fill=rgb(STEEL[2]))
    for index in range(4):
        x = 7 + index * 5
        draw.polygon(((x, 23), (x + 2, 20), (x + 4, 20), (x + 2, 23)), fill=rgb(AMBER[1]))
    return image


def cover():
    image, draw = canvas(32, 32)
    draw.rectangle((1, 2, 30, 30), fill=rgb(LINE))
    draw.rectangle((2, 3, 29, 20), fill=rgb(STEEL[1]))
    draw.rectangle((2, 3, 29, 4), fill=rgb(STEEL[2]))
    draw.rectangle((2, 21, 29, 29), fill=rgb(STEEL[0]))
    draw.line((2, 21, 29, 21), fill=rgb(DARK[5]))
    noise = random.Random(3)
    for _ in range(9):
        x, y = noise.randint(4, 26), noise.randint(6, 27)
        draw.rectangle((x, y, x + noise.randint(0, 2), y + 1), fill=rgb(DARK[3]))
        draw.point((x, y - 1), fill=rgb(STEEL[3] if y < 20 else STEEL[1]))
    for x in (6, 24):
        draw.arc((x, 8, x + 3, 12), 180, 360, fill=rgb(RUST[1]))
    return image


def hatch():
    image, draw = canvas(32, 32)
    draw.rectangle((2, 2, 29, 29), fill=rgb(LINE))
    draw.rectangle((3, 3, 28, 28), fill=rgb(DARK[4]))
    for x in range(-28, 32, 10):
        draw.polygon([(max(3, x), 28), (x + 25, 3), (x + 30, 3), (max(3, x + 5), 28)], fill=rgb(AMBER[1]))
    draw.rectangle((0, 0, 2, 31), fill=(0, 0, 0, 0))
    draw.rectangle((29, 0, 31, 31), fill=(0, 0, 0, 0))
    draw.rectangle((2, 2, 29, 29), outline=rgb(LINE))
    draw.rectangle((7, 7, 24, 24), fill=rgb(DARK[1]), outline=rgb(LINE))
    for y in range(9, 24, 3):
        draw.line((9, y, 22, y), fill=rgb(DARK[5]))
    return image


def finish():
    image, draw = canvas(32, 32)
    for x in range(4):
        for y in range(4):
            draw.rectangle((x * 8, y * 8, x * 8 + 7, y * 8 + 7), fill=rgb(STEEL[3] if (x + y) % 2 else DARK[2]))
    noise = random.Random(5)
    for _ in range(30):
        x, y = noise.randint(0, 29), noise.randint(0, 31)
        draw.line((x, y, x + 2, y), fill=rgb(STEEL[1]))
    return image


def rails(kind):
    image, draw = canvas(32, 32)
    top, bottom = {"top": (12, 31), "middle": (0, 31), "bottom": (0, 19)}[kind]
    for x in (3, 19):
        draw.rectangle((x, top, x + 9, bottom), fill=rgb(LINE))
        draw.rectangle((x + 1, top, x + 8, bottom), fill=rgb(COPPER[0]))
        draw.line((x + 2, top, x + 2, bottom), fill=rgb("5e4630"))
    if kind != "middle":
        y = 15 if kind == "top" else 12
        draw.rectangle((0, y, 31, y + 4), fill=rgb(LINE))
        draw.rectangle((0, y + 1, 31, y + 3), fill=rgb(STEEL[1]))
        draw.line((0, y + 1, 31, y + 1), fill=rgb(STEEL[4]))
        for x in (6, 22):
            draw.point((x, y + 3), fill=rgb(LINE))
            draw.point((x + 2, y + 3), fill=rgb(LINE))
    return image


def walls():
    save("wall", (32, 32), {"wall": one(wall())})
    save("cover", (32, 32), {"block": one(cover())})
    save("hatch", (32, 32), {"hatch": one(hatch()), "finish": one(finish())})
    save("rails", (32, 32), {kind: one(rails(kind)) for kind in ("top", "middle", "bottom")})


def coach(kind):
    width, height = 160, 96
    image, draw = canvas(width, height)
    draw.rectangle((2, 4, width - 3, 13), fill=rgb(DARK[1]), outline=rgb(LINE))
    draw.rectangle((2, height - 14, width - 3, height - 5), fill=rgb(DARK[1]), outline=rgb(LINE))
    for x in range(8, width - 14, 18):
        for y in (5, height - 13):
            draw.rectangle((x, y, x + 11, y + 7), fill=rgb(STEEL[0]), outline=rgb(LINE))
            draw.point((x + 5, y + 3), fill=rgb(STEEL[3]))
    if kind == "loco":
        body = [(4, 12), (126, 12), (152, 26), (157, 40), (157, 55), (152, 69), (126, 83), (4, 83)]
        draw.polygon(body, fill=rgb(RUST[1]), outline=rgb(LINE))
        draw.polygon([(5, 14), (125, 14), (149, 27), (5, 27)], fill=rgb(RUST[2]))
        draw.line((6, 15, 124, 15), fill=rgb(RUST[3]))
        draw.rectangle((5, 72, 118, 80), fill=rgb(RUST[0]))
        draw.rectangle((112, 32, 128, 63), fill=rgb(LINE))
        draw.rectangle((114, 34, 126, 61), fill=rgb("1b2e37"))
        draw.line((115, 35, 120, 60), fill=rgb("456270"))
        for x in range(16, 100, 14):
            draw.rectangle((x, 34, x + 8, 61), fill=rgb(DARK[2]), outline=rgb(LINE))
            for y in range(37, 60, 4):
                draw.line((x + 2, y, x + 6, y), fill=rgb(DARK[4]))
        for y in (30, 60):
            draw.rectangle((150, y, 156, y + 5), fill=rgb(LINE))
            draw.rectangle((151, y + 1, 155, y + 4), fill=rgb("f0e2b0"))
        for x in range(132, 150, 6):
            draw.polygon([(x, 44), (x + 3, 44), (x + 6, 51), (x + 3, 51)], fill=rgb(AMBER[2]))
    elif kind == "ore":
        draw.rectangle((4, 12, width - 5, 83), fill=rgb(STEEL[0]), outline=rgb(LINE))
        draw.rectangle((5, 13, width - 6, 16), fill=rgb(STEEL[1]))
        draw.rectangle((12, 20, width - 13, 75), fill=rgb(DARK[0]), outline=rgb(LINE))
        noise = random.Random(7)
        for _ in range(150):
            x, y, r = noise.randint(16, width - 20), noise.randint(23, 71), noise.randint(2, 5)
            tone = noise.choice([DARK[3], DARK[4], DARK[5], COPPER[0], STEEL[0]])
            draw.ellipse((x - r, y - r, x + r, y + r), fill=rgb(tone), outline=rgb(LINE))
    else:
        draw.rounded_rectangle((4, 14, width - 5, 81), 16, fill=rgb(STEEL[1]), outline=rgb(LINE))
        draw.rounded_rectangle((8, 18, width - 9, 34), 10, fill=rgb(STEEL[2]))
        draw.line((18, 21, width - 20, 21), fill=rgb(STEEL[3]))
        for x in range(34, width - 20, 32):
            draw.line((x, 15, x, 80), fill=rgb(STEEL[0]), width=2)
        draw.ellipse((68, 36, 91, 59), fill=rgb(DARK[3]), outline=rgb(LINE))
        draw.ellipse((73, 41, 86, 54), fill=rgb(STEEL[2]), outline=rgb(LINE))
        draw.rectangle((10, 62, width - 11, 70), fill=rgb(AMBER[1]))
        for x in range(12, width - 16, 12):
            draw.polygon([(x, 70), (x + 5, 62), (x + 10, 62), (x + 5, 70)], fill=rgb(LINE))
    draw.rectangle((0, 45, 4, 51), fill=rgb(STEEL[0]))
    if kind != "loco":
        draw.rectangle((width - 5, 45, width - 1, 51), fill=rgb(STEEL[0]))
    return image


def shutter():
    image, draw = canvas(32, 32)
    draw.rectangle((0, 0, 31, 31), fill=rgb(LINE))
    for y in range(1, 31, 5):
        draw.rectangle((1, y, 30, y + 3), fill=rgb(STEEL[1]))
        draw.line((1, y, 30, y), fill=rgb(STEEL[2]))
        draw.line((1, y + 3, 30, y + 3), fill=rgb(STEEL[0]))
    draw.rectangle((1, 13, 30, 18), fill=rgb(AMBER[1]))
    for x in range(0, 32, 8):
        draw.polygon([(x, 18), (x + 4, 13), (x + 8, 13), (x + 4, 18)], fill=rgb(LINE))
    return image


def lamp(state):
    image, draw = canvas(32, 32)
    colors = {"off": (DARK[4], DARK[3]), "free": (GREEN[4], GREEN[2]), "taken": (RUST[3], RUST[2])}[state]
    if state != "off":
        for inset, alpha in ((2, 40), (6, 60)):
            draw.rectangle((inset, inset, 31 - inset, 31 - inset), outline=rgb(colors[1], alpha), width=2)
    for x in (4, 25):
        for y in (4, 25):
            draw.rectangle((x - 1, y - 1, x + 3, y + 3), fill=rgb(LINE))
            draw.rectangle((x, y, x + 2, y + 2), fill=rgb(colors[1]))
            draw.point((x, y), fill=rgb(colors[0]))
    return image


def tunnel():
    save("train", (160, 96), {kind: one(coach(kind)) for kind in ("loco", "ore", "tank")})
    save("shutter", (32, 32), {"closed": one(shutter())})
    save("lamp", (32, 32), {state: one(lamp(state)) for state in ("off", "free", "taken")})


def device(lit, armed):
    image, draw = canvas(32, 32)
    for x0, y0, x1, y1 in ((9, 10, 3, 5), (22, 10, 28, 5), (9, 21, 3, 26), (22, 21, 28, 26)):
        draw.line((x0, y0, x1, y1), fill=rgb(LINE), width=3)
        draw.line((x0, y0, x1, y1), fill=rgb(STEEL[2]), width=1)
        draw.rectangle((x1 - 1, y1 - 1, x1 + 1, y1 + 1), fill=rgb(STEEL[3]))
    draw.ellipse((7, 7, 24, 24), fill=rgb(LINE))
    draw.ellipse((8, 8, 23, 23), fill=rgb(DARK[4]))
    draw.arc((9, 9, 22, 22), 180, 290, fill=rgb(DARK[5]))
    draw.ellipse((11, 11, 20, 20), fill=rgb(LINE))
    tone = (RUST[3] if armed else AMBER[3]) if lit else (RUST[1] if armed else AMBER[0])
    draw.ellipse((12, 12, 19, 19), fill=rgb(tone))
    if lit:
        draw.rectangle((14, 13, 15, 14), fill=rgb("f0e2b0"))
    return image


def devices():
    save("device", (32, 32), {
        "hunt": ([device(True, False), device(False, False)], 0.35),
        "armed": ([device(True, True), device(False, True)], 0.12),
    })


def blip(step):
    image, draw = canvas(32, 32)
    alpha = [255, 230, 190, 140, 90, 45][step]
    draw.ellipse((9, 9, 22, 22), outline=rgb(RUST[3], alpha), width=2)
    draw.ellipse((14, 14, 17, 17), fill=rgb("e8a090", alpha))
    for x0, y0, x1, y1 in ((15, 4, 16, 7), (15, 24, 16, 27), (4, 15, 7, 16), (24, 15, 27, 16)):
        draw.rectangle((x0, y0, x1, y1), fill=rgb(RUST[3], alpha))
    return image


def sonar():
    image, draw = canvas(32, 32)
    draw.rectangle((8, 5, 23, 27), fill=rgb(LINE))
    draw.rectangle((9, 6, 22, 26), fill=rgb(DARK[5]))
    draw.line((9, 6, 22, 6), fill=rgb(STEEL[2]))
    draw.rectangle((10, 8, 21, 18), fill=rgb(LINE))
    draw.rectangle((11, 9, 20, 17), fill=rgb("0f1a12"))
    draw.arc((11, 9, 20, 18), 180, 360, fill=rgb(GREEN[2]))
    draw.arc((13, 12, 18, 18), 180, 360, fill=rgb(GREEN[3]))
    draw.point((17, 11), fill=rgb(RUST[3]))
    draw.rectangle((11, 21, 14, 24), fill=rgb(AMBER[2]), outline=rgb(LINE))
    draw.rectangle((17, 21, 20, 24), fill=rgb(STEEL[1]), outline=rgb(LINE))
    draw.line((20, 5, 20, 2), fill=rgb(STEEL[2]))
    return image


def harvester(step):
    image, draw = canvas(64, 32)
    draw.rectangle((0, 0, 40, 31), fill=rgb(LINE))
    draw.rectangle((0, 1, 39, 30), fill=rgb(AMBER[1]))
    draw.rectangle((0, 1, 39, 3), fill=rgb(AMBER[2]))
    draw.rectangle((0, 27, 39, 30), fill=rgb(AMBER[0]))
    for x in range(-8, 40, 12):
        draw.polygon([(x, 25), (x + 9, 7), (x + 15, 7), (x + 6, 25)], fill=rgb(LINE))
    draw.rectangle((40, 3, 45, 28), fill=rgb(STEEL[1]), outline=rgb(LINE))
    blade = saw_frame(36, step * math.tau / 14 / 4)
    image.alpha_composite(blade.crop((0, 2, 36, 34)), (28, 0))
    draw.rectangle((44, 14, 48, 17), fill=rgb(BLOOD))
    return image


def minefield():
    save("mine", (32, 32), {"blip": ([blip(step) for step in range(6)], 0.22)})
    save("sonar", (32, 32), {"icon": one(sonar())})
    save("harvester", (64, 32), {"move": ([harvester(step) for step in range(4)], 0.05)})


def bench(slot=None):
    image, draw = canvas(32, 32)
    if slot is not None:
        x = 5 + slot * 8
        draw.rectangle((x, 21, x + 5, 25), fill=rgb(GREEN[3]))
        draw.line((x, 21, x + 5, 21), fill=rgb(GREEN[4]))
        return image
    draw.rectangle((0, 4, 31, 30), fill=rgb(LINE))
    draw.rectangle((1, 5, 30, 18), fill=rgb(STEEL[1]))
    draw.rectangle((1, 5, 30, 6), fill=rgb(STEEL[3]))
    draw.rectangle((1, 19, 30, 29), fill=rgb(DARK[3]))
    draw.rectangle((4, 9, 19, 15), fill=rgb(DARK[1]), outline=rgb(LINE))
    draw.line((6, 12, 17, 12), fill=rgb(STEEL[2]))
    draw.rectangle((23, 8, 27, 16), fill=rgb(RUST[2]), outline=rgb(LINE))
    draw.line((25, 5, 25, 10), fill=rgb(STEEL[4]))
    for index in range(3):
        x = 5 + index * 8
        draw.rectangle((x - 1, 20, x + 6, 26), fill=rgb(LINE))
        draw.rectangle((x, 21, x + 5, 25), fill=rgb(DARK[2]))
    return image


def part(kind):
    image, draw = canvas(32, 32)
    if kind == "frame":
        draw.polygon([(6, 11), (25, 11), (25, 17), (16, 17), (14, 26), (7, 26), (9, 17), (6, 17)], fill=rgb(LINE))
        draw.polygon([(7, 12), (24, 12), (24, 16), (15, 16), (13, 25), (9, 25), (10, 16), (7, 16)], fill=rgb(DARK[5]))
        draw.line((8, 12, 23, 12), fill=rgb(STEEL[2]))
        for y in range(18, 25, 2):
            draw.line((10, y, 13, y), fill=rgb(COPPER[1]))
    elif kind == "barrel":
        draw.rectangle((4, 13, 27, 18), fill=rgb(LINE))
        draw.rectangle((5, 14, 26, 17), fill=rgb(STEEL[2]))
        draw.line((5, 14, 26, 14), fill=rgb(STEEL[4]))
        draw.rectangle((24, 12, 27, 19), fill=rgb(LINE))
        draw.rectangle((25, 13, 26, 18), fill=rgb(STEEL[1]))
        draw.rectangle((5, 14, 8, 17), fill=rgb(COPPER[1]))
    else:
        draw.rectangle((7, 11, 24, 20), fill=rgb(LINE))
        draw.rectangle((8, 12, 23, 19), fill=rgb(STEEL[1]))
        draw.line((8, 12, 23, 12), fill=rgb(STEEL[3]))
        for x in range(17, 23, 2):
            draw.line((x, 13, x, 18), fill=rgb(DARK[2]))
        draw.rectangle((9, 14, 13, 17), fill=rgb(DARK[0]))
        draw.rectangle((11, 20, 14, 23), fill=rgb(LINE))
        draw.rectangle((12, 20, 13, 22), fill=rgb(COPPER[2]))
    return image


def factory():
    save("bench", (32, 32), {
        "bench": one(bench()), "frame": one(bench(0)), "barrel": one(bench(1)), "bolt": one(bench(2)),
    })
    save("parts", (32, 32), {kind: one(part(kind)) for kind in ("frame", "barrel", "bolt")})


def picture(size, area, step):
    image, draw = canvas(*size)
    x0, y0, x1, y1 = area
    draw.rectangle(area, fill=rgb("1d2a20"))
    for y in range(y0, y1 + 1, 2):
        draw.line((x0, y, x1, y), fill=rgb("243428"))
    width = x1 - x0 + 1
    offset = [0, 1, 2, 1][step]
    left = x0 + 1 + offset
    for x in (left, left + max(3, width // 3)):
        draw.rectangle((x, y1 - 3, x + 1, y1 - 1), fill=rgb(GREEN[3]))
        draw.point((x, y1 - 4), fill=rgb(GREEN[4]))
    draw.rectangle((x0, y0, x0 + 1, y0 + 1), fill=rgb(RUST[3] if step % 2 == 0 else RUST[1]))
    return image


def televisions():
    save("television", (32, 32), {
        "wooden": ([picture((32, 32), (9, 14, 18, 22), step) for step in range(4)], 0.35),
    })
    save("television_wall", (64, 32), {
        "wall": ([picture((64, 32), (11, 8, 52, 23), step) for step in range(4)], 0.35),
    })


if __name__ == "__main__":
    for draw_all in (saws, plates, walls, tunnel, devices, minefield, factory, televisions):
        draw_all()
