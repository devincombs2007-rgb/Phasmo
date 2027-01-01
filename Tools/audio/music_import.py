#!/usr/bin/env python3
"""Turns a downloaded ElevenLabs Music mp3 into a game sound: mono 44.1 kHz 16-bit wav, looped or faded, levelled.

    python3 Tools/audio/music_import.py mus_menu ~/Downloads/menu.mp3
    python3 Tools/audio/music_import.py hunt ~/Downloads/hunt.mp3 --out /tmp/try      (listen first)

Settings for each track come from music_plan.json next to this file. Needs ffmpeg and numpy.
"""
import argparse
import json
import os
import re
import subprocess
import tempfile
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
AUDIO = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Resources", "Audio"))
RATE = 44100


def decode(path, track):
    filters = []
    if track.get("highpass_hz"):
        filters.append("highpass=f=%d" % track["highpass_hz"])
    if track.get("lowpass_hz"):
        filters += ["lowpass=f=%d" % track["lowpass_hz"]] * 2        # twice: 24 dB an octave
    cmd = ["ffmpeg", "-nostdin", "-v", "error", "-i", "file:" + os.path.abspath(path), "-vn", "-ac", "1", "-ar", str(RATE)]
    if filters:
        cmd += ["-af", ",".join(filters)]
    raw = subprocess.run(cmd + ["-f", "f32le", "-"], check=True, capture_output=True).stdout
    return np.frombuffer(raw, dtype="<f4").astype(np.float64)


def trim(x, loop):
    """Cuts silence off both ends. A loop also loses any fade-in or fade-out, which would be heard as a hole."""
    step = RATE // 20
    if len(x) < step * 4:
        raise SystemExit("too short to use")
    level = np.array([np.sqrt(np.mean(x[i:i + step] ** 2)) for i in range(0, len(x) - step + 1, step)])
    if level.max() < 1e-4:
        raise SystemExit("the file is silent")
    floor = max(np.median(level) * .35, 1e-3) if loop else 1e-3
    loud = np.nonzero(level > floor)[0]
    start, end = loud[0] * step, min(len(x), (loud[-1] + 1) * step)
    if not loop:
        # to the sample at the front, so a stinger hits on the frame it is asked for
        start += int(np.argmax(np.abs(x[start:start + step]) > 2e-3))
    return x[start:end]


def make_loop(x, seconds):
    """Folds the tail over the head with an equal-power crossfade, so the last sample runs straight into the first."""
    n = min(int(seconds * RATE), len(x) // 4)
    t = np.linspace(0, np.pi / 2, n)
    body = x[:len(x) - n].copy()
    body[:n] = x[:n] * np.sin(t) + x[len(x) - n:] * np.cos(t)
    return body


def fade(x, out_seconds):
    x = x.copy()
    a, b = min(len(x), RATE // 500), min(len(x), int(out_seconds * RATE))
    x[:a] *= np.linspace(0, 1, a)
    if b:
        x[len(x) - b:] *= np.linspace(1, 0, b) ** 2
    return x


def write(path, x):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes((np.clip(x, -1, 32767 / 32768) * 32768).astype("<i2").tobytes())


def db(v):
    return 20 * np.log10(v + 1e-12)


def measure(x, how):
    if how == "rms":
        return db(np.sqrt(np.mean(x ** 2)))
    with tempfile.TemporaryDirectory() as d:
        p = os.path.join(d, "m.wav")
        write(p, x)
        log = subprocess.run(["ffmpeg", "-nostdin", "-hide_banner", "-nostats", "-i", p, "-af", "ebur128", "-f", "null", "-"],
                             check=True, capture_output=True, text=True).stderr
    return float(re.findall(r"I:\s+(-?[\d.]+) LUFS", log)[-1])


def limit(x, ceiling):
    """Rounds off only the peaks. It works sample by sample, so it cannot open the loop seam."""
    knee = ceiling * .7
    over = np.abs(x) > knee
    y = x.copy()
    y[over] = np.sign(x[over]) * (knee + (ceiling - knee) * np.tanh((np.abs(x[over]) - knee) / (ceiling - knee)))
    return y


def level(x, loud):
    x = x - x.mean()
    ceiling = 10 ** (loud["peak_db"] / 20)
    x = x * min(1, ceiling / np.abs(x).max())                      # nothing clips while it is being measured
    return limit(x * 10 ** ((loud["target"] - measure(x, loud["measure"])) / 20), ceiling)


def credit(out, track):
    """Keeps SOURCES.txt honest: the old recording's line goes, and the file is listed as AI-generated."""
    path = os.path.join(out, "SOURCES.txt")
    if not os.path.exists(path):
        return
    name = track["name"]
    with open(path, encoding="utf-8") as f:
        lines = [l for l in f.read().rstrip("\n").split("\n")
                 if not l.startswith(name + ": ") and not l.startswith(name + ".wav: ")]
    lines.append("%s.wav: AI-generated music, ElevenLabs Music (eleven_music_v2_5) on the owner's paid account; "
                 "imported by Tools/audio/music_import.py. Not CC0." % name)
    with open(path, "w", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


def main():
    with open(os.path.join(HERE, "music_plan.json"), encoding="utf-8") as f:
        tracks = {t["name"]: t for t in json.load(f)["tracks"]}
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("track", choices=sorted(tracks))
    ap.add_argument("mp3")
    ap.add_argument("--out", default=AUDIO, help="folder to write into (default: the game's)")
    ap.add_argument("--force", action="store_true", help="overwrite a new track that was imported before")
    args = ap.parse_args()

    track = tracks[args.track]
    target = os.path.join(args.out, track["name"] + ".wav")
    if os.path.exists(target) and not track.get("replaces") and not args.force:
        raise SystemExit(target + " is already there; add --force to overwrite it")

    loop = track["loop"]
    x = trim(decode(args.mp3, track), loop)
    x = make_loop(x, track["crossfade_seconds"]) if loop else fade(x, track.get("fade_out_seconds", .1))
    x = level(x, track["loudness"])

    os.makedirs(args.out, exist_ok=True)
    write(target, x)
    credit(args.out, track)

    how = track["loudness"]["measure"]
    print("%s: %.2f s%s, %s %.1f (wanted %.1f), peak %.1f dBFS" % (
        target, len(x) / RATE, " loop" if loop else "", how, measure(x, how), track["loudness"]["target"], db(np.abs(x).max())))
    if abs(measure(x, how) - track["loudness"]["target"]) > 1.5:
        print("  warning: more than 1.5 dB off its level, probably very peaky; listen before using it")
    wanted = track["duration_seconds"] - (track.get("crossfade_seconds", 0) if loop else 0)
    if len(x) / RATE < wanted * .6:
        print("  warning: much shorter than planned; silence or a long fade was cut off")


if __name__ == "__main__":
    main()
