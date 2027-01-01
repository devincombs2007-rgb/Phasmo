#!/usr/bin/env python3
"""The demon's and the spirit board's sounds: downloaded ElevenLabs takes (named <sound>.mp3) to the game's wavs.

    python3 Tools/audio/import_demon.py <folder of mp3s>

Same handling as import_sfx.py (whose functions it uses): mono 44.1 kHz, silence cut, set to a level, loops wrapped.
Needs ffmpeg and numpy.
"""
import os
import sys

import import_sfx as sfx

RATE = 44100
OUT = os.path.join(sfx.GAME, "Resources", "Audio")
# name: (level in dB as import_sfx measures it, loop length in seconds or None)
SOUNDS = {
    "hell_open": (-11, None), "hell_loop": (-18, 9.0), "hell_shut": (-11, None),
    "hell_scream0": (-20, None), "hell_scream1": (-20, None), "hell_scream2": (-19, None), "hell_scream3": (-20, None),
    "demon_roar": (-10, None), "demon_breath": (-22, 5.4), "demon_step": (-16, None), "demon_burn": (-13, None),
    "board_scrape": (-22, None), "board_slam": (-15, None),
}

for name, (want, seconds) in SOUNDS.items():
    x = sfx.decode(os.path.join(sys.argv[1], name + ".mp3"), RATE)
    notes = []
    x = sfx.loop(x, int(seconds * RATE), .6, RATE, notes) if seconds else sfx.onset(x, RATE)
    x = x - x.mean()
    x, short = sfx.match(x, want, RATE, wrap=bool(seconds))
    if not seconds:
        fade = RATE // 20
        x[-fade:] *= sfx.np.linspace(1, 0, fade)
    sfx.write(os.path.join(OUT, name + ".wav"), x, RATE)
    print("%-13s %5.2f s  %5.1f dB%s" % (name, len(x) / RATE, sfx.loudness(x, RATE), "  " + "; ".join(notes) if notes else ""))
