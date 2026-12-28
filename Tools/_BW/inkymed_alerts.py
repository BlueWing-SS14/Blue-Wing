# SPDX-License-Identifier: AGPL-3.0-or-later
# /// script
# dependencies = ["pillow>=10"]
# ///
"""
Repaints the Inkymed alert icons in the muted colours of the Blue Wing HUD. The drawings stay as they are.

How bad it is follows the signal colours: steel, then amber, then red.

Run from the repository root: uv run Tools/_BW/inkymed_alerts.py
"""
import json
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[2] / "Resources/Textures"
SRC = ROOT / "_Inky/Interface"
OUT = ROOT / "_BW/Interface/Alerts/inkymed.rsi"

# Reds of the hearts, brightest first, and the shared dark ones.
HEART = {
    "ff0003": "d0604f", "b12423": "94443b", "b32123": "94443b", "ad2326": "94443b", "861b1a": "6f342e",
    "8f0a09": "62302b", "7d0500": "562a25", "640706": "4a2521", "5c0007": "43211e", "5c0700": "43211e",
    "5b0600": "43211e", "300900": "2a1615", "2f0700": "2a1615", "450000": "2a1615",
}
BRAIN = {"e07fb3": "b08a94", "b64374": "85606b", "b84277": "85606b", "b24275": "85606b", "a02d5e": "694a54"}

ICONS = {
    "Inkymed/alerts.rsi": {
        "fibrillations": {**HEART, "ff0003": "d0a052"},
        "heartstop": HEART,
        "lobotomy": {
            **BRAIN, "baae1e": "a39a5e", "42de5c": "74a07a", "9596ff": "8088b0", "35d1c8": "6f9d9e",
            "e618cf": "96648f", "ff7979": "b0807a", "ff2b2b": "b05a4e",
        },
        "lung-oxy": {**HEART, "c12062": "6f8f9c"},
        "lung-oxy-severe": {**HEART, "8d50b2": "b08a4a"},
        "lung-oxy-max": {**HEART, "7792c9": "a34c40", "00077d": "3a3f43", "0017d7": "868e93", "001dff": "aab1b5", "ff0021": "d0604f"},
    },
    "alerts.rsi": {"conc": {**HEART, **BRAIN, "e3d420": "d0a052"}},
}


def repaint(image, colours):
    image = image.convert("RGBA")
    pixels = []
    for r, g, b, a in image.get_flattened_data() if hasattr(image, "get_flattened_data") else image.getdata():
        new = colours.get(f"{r:02x}{g:02x}{b:02x}")
        pixels.append((*bytes.fromhex(new), a) if new else (r, g, b, a))
    image.putdata(pixels)
    return image


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    states = []
    for rsi, icons in ICONS.items():
        for name, colours in icons.items():
            repaint(Image.open(SRC / rsi / f"{name}.png"), colours).save(OUT / f"{name}.png", optimize=True)
            states.append({"name": name})

    old = [json.loads((SRC / rsi / "meta.json").read_text())["copyright"] for rsi in ICONS]
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": "; ".join(dict.fromkeys(old)) + "; recoloured for Blue Wing",
        "size": {"x": 32, "y": 32},
        "states": states,
    }
    (OUT / "meta.json").write_text(json.dumps(meta, indent=2) + "\n")


if __name__ == "__main__":
    main()
