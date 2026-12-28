# SPDX-License-Identifier: AGPL-3.0-or-later
# /// script
# dependencies = ["numpy>=2", "imageio-ffmpeg>=0.5"]
# ///
"""
Generates the hum of a station console: a mains transformer, the buzz of a picture tube and a little air.

Every part repeats a whole number of times in the file, noise included, so it loops without a seam.

Run from the repository root: uv run Tools/_BW/terminal_hum.py
"""
import subprocess
from pathlib import Path

import imageio_ffmpeg
import numpy as np

OUT = Path(__file__).resolve().parents[2] / "Resources/Audio/_BW/UserInterface/terminal_hum.ogg"
RATE = 44100
SECONDS = 8
LOUDNESS = 0.07  # RMS
MAINS = 60

rng = np.random.default_rng(1977)
t = np.arange(RATE * SECONDS) / RATE


def wobble(depth: float) -> np.ndarray:
    """Slow drift around 1, a whole number of waves long."""
    waves = sum(np.sin(2 * np.pi * (n / SECONDS * t + rng.random())) / n for n in (1, 2, 3, 5))
    return 1 + depth * waves / 2


def noise(low: float, high: float) -> np.ndarray:
    """Noise between two frequencies that repeats after the end of the file."""
    freq = np.fft.rfftfreq(len(t), 1 / RATE)
    shape = 1 / (1 + (low / np.maximum(freq, 1e-3)) ** 4) / (1 + (freq / high) ** 4)
    wave = np.fft.irfft(shape * np.exp(2j * np.pi * rng.random(len(freq))), len(t))
    return wave / wave.std()


# Transformer: iron is pulled twice per period, so the even harmonics of the mains are the loud ones.
hum = 0.35 * np.sin(2 * np.pi * MAINS * t)
for n in range(1, 25):
    strength = 0.75 if n == 1 else 1 / n ** 0.95 if n < 6 else 1 / n ** 1.2
    hum += strength * wobble(0.25) * np.sin(2 * np.pi * (2 * MAINS * n * t + rng.random()))

# Picture tube: a hiss that comes in pulses, this is the "zh" in it.
pulse = np.clip(np.sin(2 * np.pi * 2 * MAINS * t), 0, 1) ** 2
buzz = noise(900, 3200) * pulse * wobble(0.4)

# Air from the fan.
air = noise(120, 700) * wobble(0.2)

wave = hum + 0.42 * buzz + 0.16 * air
wave *= LOUDNESS / np.sqrt(np.mean(wave ** 2))

OUT.parent.mkdir(parents=True, exist_ok=True)
subprocess.run(
    [imageio_ffmpeg.get_ffmpeg_exe(), "-y", "-v", "error", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-",
     "-c:a", "libvorbis", "-q:a", "5", "-map_metadata", "-1", str(OUT)],
    input=wave.astype(np.float32).tobytes(), check=True)
print(OUT, OUT.stat().st_size)
