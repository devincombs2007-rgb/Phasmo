#!/usr/bin/env python3
"""Measures every sound in the game and brings the ones that are too loud or too quiet to their group's level.

    python3 Tools/audio/loudness.py              measure; lists what is out of line (exit 1 if anything is)
    python3 Tools/audio/loudness.py --all        measure and list everything
    python3 Tools/audio/loudness.py --fix        rewrite the files that are out of line

Groups and targets are in levels.json next to this file. Only files outside their tolerance are rewritten, so running it
again changes nothing. Peaks are turned down smoothly to the ceiling rather than clipped. Needs numpy.
"""
import argparse
import glob
import json
import os
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
AUDIO = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Resources", "Audio"))
sys.path.insert(0, HERE)
from import_sfx import limit, write  # noqa: E402


def biquads(rate):
    """The two filters of ITU-R BS.1770 (K weighting), worked out for any sample rate."""
    k = np.tan(np.pi * 1681.974450955533 / rate)
    q, vh = 0.7071752369554196, 10 ** (3.999843853973347 / 20)
    vb = vh ** 0.4996667741545416
    a0 = 1 + k / q + k * k
    shelf = ([(vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0],
             [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0])
    k = np.tan(np.pi * 38.13547087602444 / rate)
    q = 0.5003270373238773
    a0 = 1 + k / q + k * k
    high = ([1, -2, 1], [1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0])
    return shelf, high


def momentary(x, rate):
    """The loudest 0.4 s, K weighted (BS.1770 momentary). A shorter sound counts as quieter, as it does to the ear."""
    size = len(x) + rate
    z = np.exp(-2j * np.pi * np.fft.rfftfreq(size))
    f = np.fft.rfft(x, size)
    for b, a in biquads(rate):
        f *= (b[0] + b[1] * z + b[2] * z * z) / (a[0] + a[1] * z + a[2] * z * z)
    y = np.fft.irfft(f, size)[:len(x)]
    n = int(0.4 * rate)
    if len(y) < n:
        y = np.pad(y, (0, n - len(y)))
    c = np.concatenate(([0.0], np.cumsum(y * y)))
    return -0.691 + 10 * np.log10((c[n:] - c[:-n]).max() / n + 1e-12)


def read(path):
    with wave.open(path) as w:
        if w.getsampwidth() != 2 or w.getnchannels() != 1:
            raise SystemExit(os.path.basename(path) + ": expected mono 16-bit")
        return np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(np.float64) / 32768, w.getframerate()


def matches(name, patterns):
    return any(name.startswith(p[:-1]) if p.endswith("*") else name == p for p in patterns)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--fix", action="store_true")
    ap.add_argument("--all", action="store_true")
    ap.add_argument("--audio", default=AUDIO)
    args = ap.parse_args()
    with open(os.path.join(HERE, "levels.json"), encoding="utf-8") as f:
        levels = json.load(f)
    ceiling = 10 ** (levels["ceiling_db"] / 20)

    wrong = fixed = 0
    for path in sorted(glob.glob(os.path.join(args.audio, "*.wav"))):
        name = os.path.basename(path)[:-4]
        x, rate = read(path)
        loud = momentary(x, rate)
        peak = 20 * np.log10(np.abs(x).max() + 1e-12)
        group = None if matches(name, levels["leave_alone"]) else next((g for g in levels["groups"] if matches(name, g["match"])), None)
        off = group is not None and abs(loud - group["target"]) > group["tolerance"]
        if args.all or off:
            print("%-16s %6.1f  peak %5.1f  %s" % (name, loud, peak, "-" if group is None else "%s, wants %g +/- %g%s" % (
                group["name"], group["target"], group["tolerance"], "  OUT" if off else "")))
        if not off:
            continue
        wrong += 1
        if not args.fix:
            continue
        # A group with room in it is only brought to its nearer edge, so each sound keeps its own character.
        want = group["target"] if group["tolerance"] < 4 else min(max(loud, group["target"] - group["tolerance"] + .5), group["target"] + group["tolerance"] - .5)
        gain = 10 ** ((want - loud) / 20)
        for _ in range(6):
            if group.get("loop"):                       # limit across the seam too, or the loop clicks
                pad = rate // 20
                y = limit(np.concatenate((x[-pad:], x, x[:pad])) * gain, rate, ceiling)[pad:-pad]
            else:
                y = limit(x * gain, rate, ceiling)
            miss = want - momentary(y, rate)
            if abs(miss) < .3:
                break
            gain *= 10 ** (min(miss, 6) / 20)
        write(path, y, rate)
        fixed += 1
        now = momentary(read(path)[0], rate)
        print("   -> %.1f%s" % (now, "" if abs(now - group["target"]) <= group["tolerance"] else "  STILL OUT (too peaky to raise cleanly)"))
    print("%d out of line%s" % (wrong, ", %d rewritten" % fixed if args.fix else ""))
    return 1 if wrong and not args.fix else 0


if __name__ == "__main__":
    sys.exit(main())
