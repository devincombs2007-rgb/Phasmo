#!/usr/bin/env python3
"""The ghost's noises that aren't words: laughter, breathing, sobbing, growling.

    python3 Tools/voice/sounds.py <dir with <voice>_<sound>.mp3 from ElevenLabs sound effects> [--out <dir>]

Each becomes say_<voice>_<sound>.wav (through the spirit radio, like the words) and each laugh also
ghost_<voice>_laugh.wav, clean, for when it is heard in the room itself. Needs ffmpeg and numpy."""
import argparse, glob, os, re, sys, zlib
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [os.path.join(HERE, "..", "audio")]
import import_sfx

RATE = 22050
RADIO = {"lead_seconds": 0.22, "tail_seconds": 0.25, "low_hz": 300, "high_hz": 3400, "drive": 2.2, "breath": 0.1, "hiss_db": -20}
ap = argparse.ArgumentParser()
ap.add_argument("takes"); ap.add_argument("--out", default=os.path.join(HERE, "..", "..", "Assets/Resources/Audio"))
args = ap.parse_args()

def level(y, loud): return import_sfx.limit(y * 10 ** ((loud - import_sfx.loudness(y, RATE)) / 20), RATE, 0.85)

for path in sorted(glob.glob(os.path.join(args.takes, "?_*.mp3"))):
    name = os.path.splitext(os.path.basename(path))[0]
    if not re.fullmatch(r"[mfcegd]_(laugh|breath|sob|growl)", name): continue
    x = import_sfx.onset(import_sfx.decode(path, RATE), RATE)
    fade = RATE // 50; x = x.copy(); x[:fade] *= np.linspace(0, 1, fade); x[-fade:] *= np.linspace(1, 0, fade)
    y = level(import_sfx.radio(x, RATE, 0, zlib.crc32(name.encode()), RADIO, []), -14)
    import_sfx.write(os.path.join(args.out, f"say_{name}.wav"), y, RATE)
    made = [f"say_{name} {len(y) / RATE:.2f}s"]
    if name.endswith("_laugh"):
        import_sfx.write(os.path.join(args.out, f"ghost_{name}.wav"), level(x, -17), RATE); made.append(f"ghost_{name} {len(x) / RATE:.2f}s")
    print(", ".join(made))
