#!/usr/bin/env python3
"""Cuts one long take (see script.py) into Assets/Resources/Audio/<clip>.wav.

    python3 Tools/voice/split_takes.py <take.mp3> <take name> <whisper dir> [--out <dir>]

Needs ffmpeg, numpy and sherpa-onnx. Each piece is transcribed and matched to its line, so a skipped
or repeated line shows up as a low score instead of landing under the wrong name. Ghost takes get the
spirit radio's effect (the same one the first words were given by Tools/audio/import_sfx.py)."""
import argparse, difflib, os, re, subprocess, sys, wave, zlib
import numpy as np, sherpa_onnx

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path[:0] = [HERE, os.path.join(HERE, "..", "audio")]
import script, import_sfx

ap = argparse.ArgumentParser()
ap.add_argument("take"); ap.add_argument("name"); ap.add_argument("asr")
ap.add_argument("--out", default=os.path.join(script.ROOT, "Assets/Resources/Audio"))
args = ap.parse_args()
voice, kind, lines = script.takes()[args.name]
ghost = kind == "ghost"
RATE = 22050 if ghost else 24000
RADIO = {"lead_seconds": 0.22, "tail_seconds": 0.25, "low_hz": 300, "high_hz": 3400, "drive": 2.2, "breath": 0.25, "hiss_db": -20}

x = import_sfx.decode(args.take, RATE).astype(np.float32)
small = ".int8" if os.path.exists(f"{args.asr}/tiny.en-encoder.int8.onnx") else ""   # twice as quick, and good enough to tell lines apart
rec = sherpa_onnx.OfflineRecognizer.from_whisper(encoder=f"{args.asr}/tiny.en-encoder{small}.onnx", decoder=f"{args.asr}/tiny.en-decoder{small}.onnx", tokens=f"{args.asr}/tiny.en-tokens.txt", num_threads=2)
def heard(a):
    s = rec.create_stream(); s.accept_waveform(RATE, a); rec.decode_stream(s); return s.result.text
def words(t): return re.sub(r"[^a-z ]", "", t.lower().replace("-", " ")).split()
def score(a, b): return difflib.SequenceMatcher(None, " ".join(words(a)), " ".join(words(b))).ratio()

# stretches of sound, split at every little breath: a line is one or more of them
hop = RATE // 100
loud = np.array([np.sqrt(np.mean(x[i:i + hop] ** 2)) for i in range(0, len(x) - hop, hop)])
on = loud > max(0.004, loud.max() * 0.02)
runs = []
for i, v in enumerate(on):
    if not v: continue
    if runs and i - runs[-1][1] <= 7: runs[-1][1] = i + 1
    else: runs.append([i, i + 1])
runs = [r for r in runs if r[1] - r[0] >= 6]      # a click is not a word

cut = lambda i, j: x[max(0, runs[i][0] * hop - RATE // 25): min(len(x), runs[j - 1][1] * hop + RATE // 8)]
N, M, K = len(lines), len(runs), 9
if M < N: sys.exit(f"only {M} stretches of sound for {N} lines: the take is short of lines, or they run together")
# roughly how long each line should take, and so roughly where in the take it should end
weight = np.array([12 + len(line) for _, line, _ in lines], float)
voiced = sum(b - a for a, b in runs) / 100
long_ = weight / weight.sum() * voiced
due = np.cumsum(long_)
said = np.cumsum([(b - a) / 100 for a, b in runs])
gap = lambda i: (runs[i][0] - runs[i - 1][1]) if 0 < i < M else 100

# give each line one or more neighbouring stretches, in order, so that the words fit best
text, best = {}, {(0, 0): (0.0, None)}
for n in range(1, N + 1):
    for j in range(n, M - (N - n) + 1):
        if abs(said[j - 1] - due[n - 1]) > 6 + voiced * 0.06: continue
        for i in range(max(n - 1, j - K), j):
            if (n - 1, i) not in best: continue
            # don't waste the transcriber on a stretch far too long or short to be this line
            took = sum(b - a for a, b in runs[i:j]) / 100
            if took > 1.2 + long_[n - 1] * 2.2 or took < long_[n - 1] * 0.3: continue
            if (i, j) not in text: text[i, j] = heard(cut(i, j))
            # lines end at pauses, and seldom have a long one inside
            inside = sum(max(0, gap(k) - 40) for k in range(i + 1, j))
            v = best[n - 1, i][0] + score(text[i, j], lines[n - 1][1]) + 0.002 * min(gap(j), 60) - 0.003 * inside
            if (n, j) not in best or v > best[n, j][0]: best[n, j] = (v, i)
ends = [j for n, j in best if n == N]
if not ends: sys.exit("could not lay the lines along the take")
end = max(ends, key=lambda j: best[N, j][0] - 0.05 * (M - j))
spans, j = [], end
for n in range(N, 0, -1):
    i = best[n, j][1]; spans.append((i, j)); j = i
spans.reverse()

os.makedirs(args.out, exist_ok=True)
low = []
for (name, line, tag), (i, j) in zip(lines, spans):
    a = cut(i, j).astype(np.float64).copy()
    fade = RATE // 200
    if ghost:
        y = import_sfx.radio(a, RATE, 0, zlib.crc32(name.encode()), RADIO, [])
        y = import_sfx.limit(y * 10 ** ((-14 - import_sfx.loudness(y, RATE)) / 20), RATE, 0.85)
    else:
        a *= min(0.89 / max(1e-6, np.abs(a).max()), 0.11 / max(1e-6, np.sqrt(np.mean(a[np.abs(a) > 0.01] ** 2))))   # same loudness for everyone
        a[:fade] *= np.linspace(0, 1, fade); a[-fade:] *= np.linspace(1, 0, fade)
        if re.search(r"radio\d?$", name):   # through a small speaker, with hiss behind it
            raw = subprocess.run(["ffmpeg", "-v", "error", "-f", "f32le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-f", "lavfi", "-i", f"anoisesrc=r={RATE}:a=0.02:d={len(a) / RATE}:seed=7",
                                  "-filter_complex", "[0]highpass=f=400,lowpass=f=3000,acompressor=ratio=6,volume=1.6[v];[v][1]amix=duration=first:normalize=0", "-f", "f32le", "-"],
                                 input=a.astype("<f4").tobytes(), check=True, capture_output=True).stdout
            a = np.frombuffer(raw, "<f4").astype(np.float64)
        y = a
    import_sfx.write(os.path.join(args.out, name + ".wav"), y, RATE)
    s = score(text[i, j], line)
    if s < 0.6: low.append(name)
    print(f"{s:.2f} {name:22} {len(y) / RATE:5.2f}s x{j - i}  wanted: {line!r}  heard: {text[i, j].strip()!r}")
print("stretches used", end, "of", M, " low scores:", " ".join(low) or "none")
