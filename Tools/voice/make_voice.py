#!/usr/bin/env python3
"""Records every line in Assets/Scripts/Core/Chatter.cs with Kokoro (Apache-2.0 model, runs offline).

    pip install kokoro-onnx soundfile          (ffmpeg on the path)
    python3 Tools/voice/make_voice.py MODEL_DIR [voice]

MODEL_DIR holds kokoro-v1.0.onnx and voices-v1.0.bin from the model-files-v1.0 release of thewh1teagle/kokoro-onnx."""
import os, re, subprocess, sys
import numpy as np, soundfile as sf
from kokoro_onnx import Kokoro

HIM = "am_michael"          # the investigator
DISPATCH = "am_eric"        # the voice on the radio
FAST = {"seen2": 1.12, "hunt1": 1.1, "hunt2": 1.15, "death": 1.2, "left": 1.12}

root = os.path.join(os.path.dirname(__file__), "..", "..")
src = open(os.path.join(root, "Assets/Scripts/Core/Chatter.cs")).read()
lines = re.findall(r'\("([a-z]+[0-9]?)", "((?:[^"\\]|\\.)*)"\)', src)
him = sys.argv[2] if len(sys.argv) > 2 else HIM
k = Kokoro(os.path.join(sys.argv[1], "kokoro-v1.0.onnx"), os.path.join(sys.argv[1], "voices-v1.0.bin"))
out = os.path.join(root, "Assets/Resources/Audio")
for name, text in lines:
    voice = DISPATCH if name == "radio" else him
    a, sr = k.create(text, voice=voice, speed=FAST.get(name, 1.0), lang="en-us")
    loud = np.where(np.abs(a) > .02)[0]                       # trim the silence either side
    a = a[max(0, loud[0] - sr // 50): loud[-1] + sr // 8]
    a = a / np.abs(a).max() * (.9 if name in ("death", "left") else .7)
    path = os.path.join(out, f"vo_{name}.wav")
    sf.write(path, a, sr, subtype="PCM_16")
    if name == "radio":                                       # through a small speaker, with hiss behind it
        tmp = path + ".tmp.wav"
        subprocess.run(["ffmpeg", "-loglevel", "error", "-y", "-i", path, "-f", "lavfi", "-i", f"anoisesrc=r={sr}:a=0.02:d={len(a)/sr}",
                        "-filter_complex", "[0]highpass=f=400,lowpass=f=3000,acompressor=ratio=6,volume=1.6[v];[v][1]amix=duration=first:normalize=0", "-c:a", "pcm_s16le", tmp], check=True)
        os.replace(tmp, path)
    print(f"{name:10s} {len(a)/sr:4.1f}s  {text}")
