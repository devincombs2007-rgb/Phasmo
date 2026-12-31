# The court's sounds, cut from real CC0 recordings (Kenney, "Impact Sounds" and "RPG Audio").
# They are strikes on wood, a bell and cloth that stand in for a ball, a rim and a net: swap in basketball recordings if we get any.
#   curl -LO https://registry.npmjs.org/game-sound-effects/-/game-sound-effects-0.2.6.tgz && tar xzf game-sound-effects-0.2.6.tgz
#   python3 Tools/court_sounds.py <that folder>/package/public/sounds
# Needs ffmpeg and numpy. Writes Assets/Resources/Audio/court_*.wav and their lines in SOURCES.txt.
import os, subprocess, sys, wave
import numpy as np

SRC, OUT, RATE = sys.argv[1], os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Assets", "Resources", "Audio"), 24000

def load(name):
    raw = subprocess.run(["ffmpeg", "-v", "error", "-i", os.path.join(SRC, name + ".mp3"), "-ac", "1", "-ar", str(RATE), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    a = np.frombuffer(raw, np.float32).astype(float)
    start = max(0, int(np.argmax(np.abs(a) > np.abs(a).max() * .05)) - RATE // 1000)   # no dead air before the hit
    return a[start:] / np.abs(a).max()

def mix(layers, seconds, peak):
    out = np.zeros(int(seconds * RATE))
    for name, gain in layers:
        a = load(name)[:len(out)]; out[:len(a)] += a * gain
    fade = len(out) // 4; out[-fade:] *= np.linspace(1, 0, fade) ** 2
    return out * (peak / np.abs(out).max())

I, R = "impact-sounds/", "rpg-audio/"
CUTS = {}
for i in range(3):   # three bounces, so a dribble doesn't tick like a machine: the thump of the ball and the slap of the floor
    CUTS[f"court_bounce{i}"] = ([(I + f"impactSoft_medium_00{i}", 1), (I + f"impactWood_light_00{i * 2}", .35)], .2, .9)
CUTS["court_rim"] = ([(I + "impactBell_heavy_003", 1), (I + "impactWood_light_001", .3)], .6, .7)
CUTS["court_board0"] = ([(I + "impactPlank_medium_000", 1)], .35, .8)
CUTS["court_board1"] = ([(I + "impactPlank_medium_004", 1)], .35, .8)
CUTS["court_drop"] = ([(R + "cloth1", 1)], .5, .55)   # off the iron and down through the net

lines = []
for name, (layers, seconds, peak) in CUTS.items():
    data = (mix(layers, seconds, peak) * 32767).astype("<i2")
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(data.tobytes())
    lines.append(f"{name}: Kenney, https://kenney.nl (CC0, via npm game-sound-effects 0.2.6) ({', '.join(n + '.mp3' for n, _ in layers)})\n")

path = os.path.join(OUT, "SOURCES.txt")
kept = [l for l in open(path) if not l.startswith("court_")]
open(path, "w").write("".join(kept) + "".join(lines))
print(len(CUTS), "court sounds")
