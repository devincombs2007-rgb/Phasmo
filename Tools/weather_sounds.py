#!/usr/bin/env python3
"""Rain and thunder, built only from the CC0 recordings already in Assets/Resources/Audio.

Nothing is synthesized: rain is thousands of tiny slices of the poured-salt and dripping-water recordings, and thunder
is the low rumble, a slam and breaking glass slowed right down. Run from anywhere:  python3 Tools/weather_sounds.py
"""
import os
import wave

import numpy as np

AUDIO = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Audio")
RATE = 44100


def read(name):
    with wave.open(os.path.join(AUDIO, name + ".wav"), "rb") as w:
        assert w.getsampwidth() == 2, name
        x = np.frombuffer(w.readframes(w.getnframes()), dtype="<i2").astype(np.float64) / 32768
        if w.getnchannels() > 1:
            x = x.reshape(-1, w.getnchannels()).mean(axis=1)
        if w.getframerate() != RATE:
            x = resample(x, w.getframerate() / RATE)
    return x


def write(name, x, rms):
    x = x - x.mean()
    x *= rms / (np.sqrt(np.mean(x * x)) + 1e-9)
    x = np.tanh(x / .9) * .9
    with wave.open(os.path.join(AUDIO, name + ".wav"), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def resample(x, step):
    """Play x back `step` times as fast."""
    return np.interp(np.arange(0, len(x) - 1, step), np.arange(len(x)), x)


def band(x, low, high):
    f = np.fft.rfft(x)
    hz = np.fft.rfftfreq(len(x), 1 / RATE)
    f *= 1 / (1 + (low / np.maximum(hz, 1)) ** 4) / (1 + (hz / high) ** 4)
    return np.fft.irfft(f, len(x))


def grains(out, source, rng, count, shortest, longest, speed, gain):
    """Scatter slices of a recording over `out`, wrapping at the end so the loop has no seam."""
    loud = np.abs(source) > np.percentile(np.abs(source), 70)
    starts = np.flatnonzero(loud)
    for _ in range(count):
        n = int(rng.uniform(shortest, longest) * RATE)
        step = rng.uniform(*speed)
        a = int(rng.choice(starts))
        g = resample(source[a:a + int(n * step) + 2], step)[:n]
        if len(g) < 64:
            continue
        fade = np.minimum(1, np.arange(len(g)) / 90) * np.linspace(1, 0, len(g)) ** 1.5
        at = int(rng.integers(len(out)))
        np.add.at(out, (at + np.arange(len(g))) % len(out), g * fade * rng.uniform(*gain))


def rain(rng, salt, drip):
    out = np.zeros(RATE * 12)
    grains(out, salt, rng, 5200, .02, .09, (.7, 1.5), (.3, 1.0))
    grains(out, drip, rng, 260, .03, .12, (.8, 1.6), (.4, 1.2))
    return band(out, 350, 8000)


def roof(rng, salt, drip, tap):
    out = np.zeros(RATE * 12)
    grains(out, salt, rng, 3600, .02, .07, (.35, .7), (.3, 1.0))
    out = band(out, 90, 1400)
    heavy = np.zeros_like(out)
    grains(heavy, drip, rng, 90, .05, .2, (.5, .9), (.5, 1.4))
    grains(heavy, tap, rng, 500, .02, .05, (.5, .9), (.1, .4))
    return out + band(heavy, 120, 2600) * .8


def thunder(rng, rumble, slam, crash, variant):
    n = int(RATE * (5.0 + variant))
    out = np.zeros(n)

    def lay(x, at, gain):
        a = int(at * RATE)
        x = x[:max(0, n - a)]
        out[a:a + len(x)] += x * gain

    # The crack: a slam and glass, slowed until they're sky-sized. The nearest strike (0) has the sharpest one.
    lay(band(resample(slam, .42), 40, 1800 - variant * 500), 0, 1.0 - variant * .25)
    lay(band(resample(crash, .30), 60, 2400 - variant * 700), .05 + variant * .1, .5 - variant * .15)
    # The roll that follows: the rumble, stacked out of step with itself.
    for k in range(5 + variant):
        a = int(rng.integers(0, max(1, len(rumble) - RATE * 4)))
        piece = resample(rumble[a:a + RATE * 5], rng.uniform(.55, .85))
        piece *= np.minimum(1, np.arange(len(piece)) / (RATE * .15)) * np.exp(-np.arange(len(piece)) / (RATE * 1.3))
        lay(band(piece, 25, 420), .1 + k * rng.uniform(.3, .7), rng.uniform(1.2, 2.4))
    out *= np.minimum(1, (n - np.arange(n)) / (RATE * 1.5))
    return out


def main():
    rng = np.random.default_rng(1886)
    salt, drip, tap = read("salt"), read("amb_drip"), read("tap")
    write("amb_rain", rain(rng, salt, drip), .11)
    write("amb_rainroof", roof(rng, salt, drip, tap), .08)
    rumble, slam, crash = read("hunt"), read("slam"), read("crash")
    for v in range(3):
        write("amb_thunder%d" % v, thunder(rng, rumble, slam, crash, v), .12 - v * .02)


if __name__ == "__main__":
    main()
