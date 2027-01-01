#!/usr/bin/env python3
"""Runs import_sfx.py on stand-in mp3s made from copies of the game's own sounds, into temporary folders.

    python3 -B Tools/audio/sfx_test_import.py

Checks names, formats, lengths, loudness, loop seams, the failure cases and that the real assets are untouched.
"""
import hashlib
import json
import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
AUDIO = os.path.normpath(os.path.join(HERE, "..", "..", "Assets", "Resources", "Audio"))
sys.path.insert(0, HERE)
sys.dont_write_bytecode = True
import import_sfx as I

bad = 0


def ok(cond, name):
    global bad
    if not cond:
        bad += 1
        print("FAIL", name)


def digest():
    h = hashlib.sha256()
    for f in sorted(os.listdir(AUDIO)):
        with open(os.path.join(AUDIO, f), "rb") as s:
            h.update(f.encode() + s.read())
    return h.hexdigest()


def read(path):
    with wave.open(path, "rb") as w:
        fmt = (w.getframerate(), w.getnchannels(), w.getsampwidth() * 8, w.getnframes())
        return np.frombuffer(w.readframes(w.getnframes()), "<i2").astype(float) / 32768, fmt


def mp3(path, x, rate):
    with tempfile.NamedTemporaryFile(suffix=".wav") as t:
        I.write(t.name, x, rate)
        subprocess.run(["ffmpeg", "-nostdin", "-v", "error", "-y", "-i", t.name, "-b:a", "128k", path], check=True)


def stand_ins(plan, folder):
    info = {f["name"]: f["original"] for f in plan["files"]}
    for gen in plan["generations"]:
        rate = info[gen["outputs"][0]]["rate"]
        gap = np.zeros(int(rate * .9))
        if gen["split"] == "speech":
            # a clean stretch of a character line stands in for each word (the real say_ files are all hiss)
            pool = sorted(f for f in os.listdir(AUDIO) if f.startswith("vo_") and f.endswith(".wav"))
            parts = []
            for i in range(len(gen["outputs"])):
                v = I.decode(os.path.join(AUDIO, pool[i]), rate)
                v = I.onset(v, rate)[:int(rate * .45)]
                parts += [v / np.abs(v).max() * .7, gap]
        else:
            src = [read(os.path.join(AUDIO, n + ".wav"))[0] for n in gen["outputs"]]
            if gen["split"] in ("events",):
                parts = [p for s in src for p in (I.onset(s, rate), gap)]
            elif gen["split"] == "loop":
                need = int(gen["duration_seconds"] * rate)
                parts = [np.tile(src[0], need // len(src[0]) + 1)[:need]]
            else:
                parts = [src[0]]
        mp3(os.path.join(folder, gen["download_as"]), np.concatenate(parts), rate)


def run(*args):
    return subprocess.run([sys.executable, "-B", os.path.join(HERE, "import_sfx.py"), *args], capture_output=True, text=True)


def main():
    with open(os.path.join(HERE, "sfx_plan.json"), encoding="utf-8") as f:
        plan = json.load(f)
    before = digest()
    with tempfile.TemporaryDirectory() as src, tempfile.TemporaryDirectory() as out, tempfile.TemporaryDirectory() as o2:
        stand_ins(plan, src)
        r = run(src, "--out", out, "--reuse")
        print(r.stdout[-4000:], r.stderr[-2000:])
        ok(r.returncode == 0, "import of every entry")
        for f in plan["files"]:
            n, o = f["name"], f["original"]
            p = os.path.join(out, n + ".wav")
            if not os.path.exists(p):
                ok(False, n + " missing")
                continue
            x, (rate, ch, bits, frames) = read(p)
            ok((rate, ch, bits) == (o["rate"], o["channels"], o["bits"]), n + " format")
            speech = f["model"] == "eleven_v4"
            ok(frames == o["frames"] or speech and frames > o["frames"] or f["loop"] and frames >= o["frames"] * .6, "%s length %d, wanted %d" % (n, frames, o["frames"]))
            ok(np.abs(x).max() <= .999, n + " peak")
            miss = I.loudness(x, rate) - o["loudness_db"]
            ok(abs(miss) < 1.5, "%s loudness off %.1f dB" % (n, miss))
            if f["loop"]:
                step = np.abs(np.diff(x))
                ok(abs(x[0] - x[-1]) <= max(np.percentile(step, 99.9), .02), "%s seam %.3f" % (n, abs(x[0] - x[-1])))
        # the failure cases
        one = os.path.join(o2, "in")
        os.mkdir(one)
        mp3(os.path.join(one, "step_wood.mp3"), I.decode(os.path.join(AUDIO, "slam.wav"), 44100), 44100)
        r = run(one, "--out", os.path.join(o2, "a"), "--only", "step_wood")
        ok(r.returncode == 1 and "need 5" in r.stdout, "too few hits fails")
        r = run(one, "--out", os.path.join(o2, "b"), "--only", "step_wood", "--reuse")
        ok(r.returncode == 0 and len([f for f in os.listdir(os.path.join(o2, "b")) if f.endswith(".wav")]) == 5, "--reuse fills in")
        r = run(one, "--out", AUDIO)
        ok(r.returncode != 0 and "refusing" in r.stderr, "will not write into Assets without --install")
        r = run(one, "--out", os.path.join(o2, "c"), "--only", "heart")
        ok(r.returncode == 0 and "1 not downloaded yet" in r.stdout, "missing downloads are skipped")
    ok(digest() == before, "the real assets were changed")
    print("sfx import test:", "OK" if not bad else "%d failures" % bad)
    return 1 if bad else 0


if __name__ == "__main__":
    sys.exit(main())
