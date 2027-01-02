#!/usr/bin/env python3
"""The sounds of the dead and of a possession, made from noise and sine waves: our own, no recordings, no credits.

    python3 Tools/audio/veil.py && python3 Tools/audio/loudness.py --fix

Writes veil_sigh, veil_stir, veil_other, veil_taken and veil_freed to Assets/Resources/Audio. Needs numpy.
The first two are the dead's own signature, so the living can learn that it is a friend and not a clue."""
import os
import wave

import numpy as np

RATE = 44100
AUDIO = os.path.normpath(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Resources", "Audio"))
rng = np.random.default_rng(1911)


def t(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def band(x, low, high):
    """Keeps what lies between two frequencies, with soft shoulders."""
    f = np.fft.rfftfreq(len(x), 1 / RATE)
    keep = 1 / (1 + (low / np.maximum(f, 1)) ** 4) / (1 + (f / high) ** 4)
    return np.fft.irfft(np.fft.rfft(x) * keep, len(x))


def swell(x, rise, fall):
    e = np.ones(len(x))
    a, b = int(rise * RATE), int(fall * RATE)
    e[:a] = np.linspace(0, 1, a) ** 2
    e[-b:] = np.linspace(1, 0, b) ** 2
    return x * e


def save(name, x, peak):
    x = x / np.abs(x).max() * peak
    with wave.open(os.path.join(AUDIO, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((x * 32767).astype("<i2").tobytes())


# A soft breath out with a faint glassy note under it.
s = t(1.7)
air = swell(band(rng.standard_normal(len(s)), 500, 2600), .55, .9)
save("veil_sigh", air / np.abs(air).max() + swell(np.sin(2 * np.pi * 523 * s) + np.sin(2 * np.pi * 527 * s), .7, .9) * .08, .5)

# Two small low knocks of air, one after the other: something rocking.
s = t(.75)
x = np.zeros(len(s))
for at, pitch in ((0.0, 196), (.26, 174)):
    d = np.maximum(0, s - at)
    x += (s >= at) * np.exp(-d * 16) * (np.sin(2 * np.pi * pitch * d) + .3 * np.sin(2 * np.pi * pitch * 2.76 * d)) * np.minimum(1, d * 200)
save("veil_stir", x, .5)

# A second voice that has no words: a low rasp that stutters.
s = t(2.4)
buzz = sum(np.sin(2 * np.pi * 58 * k * s + np.sin(2 * np.pi * 3.1 * s) * k * .4) / k for k in range(1, 14))
rasp = band(buzz * (1 + rng.standard_normal(len(s)) * .8), 90, 1100) * (.65 + .35 * np.sin(2 * np.pi * 7.3 * s))
save("veil_other", swell(rasp, .35, .8), .7)

# It gets in: a falling drone and a thump.
s = t(3.2)
fall = 120 * np.exp(-s * .35)
x = np.sin(2 * np.pi * np.cumsum(fall) / RATE) + .5 * np.sin(2 * np.pi * np.cumsum(fall * 1.49) / RATE) + band(rng.standard_normal(len(s)), 60, 300) * 2
save("veil_taken", swell(x, .02, 2.4) + np.exp(-s * 9) * np.sin(2 * np.pi * 46 * s) * 2, .8)

# It is torn out: a rising rush of air that stops.
s = t(1.5)
x = np.zeros(len(s))
noise = rng.standard_normal(len(s))
for i, (lo, hi) in enumerate(((120, 500), (300, 1200), (700, 2800), (1500, 6000))):
    x += band(noise, lo, hi) * np.exp(-((s - .25 - i * .24) / .2) ** 2)
save("veil_freed", swell(x, .05, .25), .8)
