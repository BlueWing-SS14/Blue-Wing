import json
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[2] / "Resources/Textures"
OUT = ROOT / "_BW/Objects/Consumable/Food"
MEAT = ROOT / "Objects/Consumable/Food/meat.rsi"

LINE = "1b1d1c"
TUBE = ["59615d", "7d8782", "a3ada7", "c9d1cb"]
LABEL = ["6d5a22", "a68a35", "cfb256"]
PASTE = ["6b6a4f", "8f8d6c", "b0ae8a"]
SAUSAGE = ["6e3f3a", "94605a", "b58580", "cfa7a1"]
WRAP = ["39424a", "53606a", "7b8a95"]


def rgb(value, alpha=255):
    return tuple(int(value[i:i + 2], 16) for i in (0, 2, 4)) + (alpha,)


def canvas():
    image = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    return image, ImageDraw.Draw(image)


def outline(image):
    result = image.copy()
    for y in range(32):
        for x in range(32):
            if image.getpixel((x, y))[3]:
                continue
            around = [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
            if any(0 <= a < 32 and 0 <= b < 32 and image.getpixel((a, b))[3] for a, b in around):
                result.putpixel((x, y), rgb(LINE))
    return result


def save(name, states, copyright):
    folder = OUT / f"{name}.rsi"
    folder.mkdir(parents=True, exist_ok=True)
    for state, image in states.items():
        image.save(folder / f"{state}.png")
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": copyright,
        "size": {"x": 32, "y": 32},
        "states": [{"name": state} for state in states],
    }
    (folder / "meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8", newline="\n")


def tube(used):
    image, draw = canvas()
    top = 15 if used else 9
    draw.rectangle((14, top - 4, 17, top - 1), fill=rgb(WRAP[1]))
    draw.line((14, top - 4, 14, top - 1), fill=rgb(WRAP[2]))
    draw.line((13, top, 18, top), fill=rgb(TUBE[1]))

    if used:
        rows = [(12, 19), (12, 19), (11, 19), (12, 20), (11, 20), (12, 20), (11, 20), (10, 21)]
    else:
        rows = [(12, 19)] * 3 + [(11, 20)] * 10 + [(10, 21)] * 3

    for index, (left, right) in enumerate(rows):
        y = top + 1 + index
        draw.line((left, y, right, y), fill=rgb(TUBE[2]))
        draw.line((left, y, left + 1, y), fill=rgb(TUBE[3]))
        draw.line((right - 1, y, right, y), fill=rgb(TUBE[1]))

    bottom = top + len(rows)
    draw.rectangle((10, bottom, 21, bottom + 1), fill=rgb(TUBE[0]))
    draw.line((10, bottom, 21, bottom), fill=rgb(TUBE[1]))

    if used:
        draw.line((12, top + 4, 19, top + 4), fill=rgb(LABEL[1]))
        draw.line((11, top + 5, 20, top + 6), fill=rgb(LABEL[0]))
        draw.line((14, top + 2, 17, top + 3), fill=rgb(TUBE[0]))
        draw.point((15, top - 5), fill=rgb(PASTE[1]))
        draw.point((16, top - 5), fill=rgb(PASTE[2]))
    else:
        draw.rectangle((11, top + 5, 20, top + 11), fill=rgb(LABEL[1]))
        draw.line((11, top + 5, 11, top + 11), fill=rgb(LABEL[2]))
        draw.line((20, top + 5, 20, top + 11), fill=rgb(LABEL[0]))
        draw.line((13, top + 7, 18, top + 7), fill=rgb(LINE))
        draw.line((13, top + 9, 16, top + 9), fill=rgb(LINE))

    return outline(image)


def sausage():
    image, draw = canvas()
    for index in range(16):
        x = 8 + index
        y = 20 - index // 2
        draw.line((x, y - 2, x, y + 2), fill=rgb(SAUSAGE[1]))
        draw.point((x, y - 2), fill=rgb(SAUSAGE[3]))
        draw.point((x, y - 1), fill=rgb(SAUSAGE[2]))
        draw.point((x, y + 2), fill=rgb(SAUSAGE[0]))
    for index in range(5, 11):
        x = 8 + index
        y = 20 - index // 2
        draw.line((x, y - 2, x, y + 2), fill=rgb(WRAP[1]))
        draw.point((x, y - 2), fill=rgb(WRAP[2]))
        draw.point((x, y + 2), fill=rgb(WRAP[0]))
    draw.point((7, 20), fill=rgb(SAUSAGE[0]))
    draw.point((24, 12), fill=rgb(SAUSAGE[0]))
    return outline(image)


def pressed(state, tone):
    """Greyish meat with the even grooves of a press."""
    source = Image.open(MEAT / f"{state}.png").convert("RGBA").crop((0, 0, 32, 32))
    result = source.copy()
    for y in range(32):
        for x in range(32):
            red, green, blue, alpha = source.getpixel((x, y))
            if not alpha:
                continue
            light = (red * 3 + green * 4 + blue) / 8
            shade = 0.82 if light > 45 and (x + y) % 4 == 0 else 1
            mixed = [(channel * 0.35 + light * weight * 0.65) * shade for channel, weight in zip((red, green, blue), tone)]
            result.putpixel((x, y), tuple(min(255, round(channel)) for channel in mixed) + (alpha,))
    return result


save("paste", {"icon": tube(False), "trash": tube(True)}, "Made for Blue Wing by Tools/_BW/food_sprites.py")
save("synth_meat", {
    "raw": pressed("plain", (1.5, 1.25, 1.25)),
    "cooked": pressed("plain-cooked", (1.2, 1.05, 0.9)),
    "cutlet": pressed("cutlet", (1.5, 1.25, 1.25)),
    "cutlet-cooked": pressed("cutlet-cooked", (1.2, 1.05, 0.9)),
    "sausage": sausage(),
}, "Meat taken from tgstation at https://github.com/tgstation/tgstation/commit/40d75cc340c63582fb66ce15bf75a36115f6bdaa and recolored by Tools/_BW/food_sprites.py, sausage made for Blue Wing")
