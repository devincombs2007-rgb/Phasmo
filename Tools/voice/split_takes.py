#!/usr/bin/env python3
"""Cuts one long take (every line from Chatter.cs, in order, with a pause between) into Assets/Resources/Audio/<clip>.wav.

    python3 Tools/voice/split_takes.py <take.mp3> <look 0-3> <whisper dir>

Needs ffmpeg, numpy and sherpa-onnx. Each piece is transcribed and matched to its line, so a skipped
or repeated line shows up as a low score instead of landing under the wrong name."""
import difflib, os, re, subprocess, sys, wave
import numpy as np, sherpa_onnx

RATE = 24000
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
take, look, asr = sys.argv[1], int(sys.argv[2]), sys.argv[3]

src = open(os.path.join(ROOT, "Assets/Scripts/Core/Chatter.cs")).read()
lines = re.findall(r'\(\s*"(\w+)"\s*,\s*"((?:[^"\\]|\\.)*)"\s*\)', src)
assert len(lines) == 25, f"expected 25 lines, found {len(lines)}"

raw = subprocess.run(["ffmpeg", "-v", "error", "-i", take, "-f", "f32le", "-ac", "1", "-ar", str(RATE), "-"], check=True, capture_output=True).stdout
x = np.frombuffer(raw, np.float32)

rec = sherpa_onnx.OfflineRecognizer.from_whisper(encoder=f"{asr}/tiny.en-encoder.onnx", decoder=f"{asr}/tiny.en-decoder.onnx", tokens=f"{asr}/tiny.en-tokens.txt", num_threads=2)
def heard(a):
    s = rec.create_stream(); s.accept_waveform(RATE, a); rec.decode_stream(s); return s.result.text
def words(t): return re.sub(r"[^a-z ]", "", t.lower().replace("-", " ")).split()
def score(a, b): return difflib.SequenceMatcher(None, " ".join(words(a)), " ".join(words(b))).ratio()

# stretches of sound, split wherever it stays quiet for a fifth of a second
hop = RATE // 100
loud = np.array([np.sqrt(np.mean(x[i:i + hop] ** 2)) for i in range(0, len(x) - hop, hop)])
on = loud > max(0.006, loud.max() * 0.02)
runs = []
for i, v in enumerate(on):
    if not v: continue
    if runs and i - runs[-1][1] <= 20: runs[-1][1] = i + 1
    else: runs.append([i, i + 1])

# give each line one or more neighbouring stretches, in order, so that the words fit best
cut = lambda i, j: x[max(0, runs[i][0] * hop - RATE // 25): min(len(x), runs[j - 1][1] * hop + RATE // 8)]
N, M, K = len(lines), len(runs), 5
text, best = {}, {(0, 0): (0.0, None)}
for n in range(1, N + 1):
    for j in range(n, M + 1):
        for i in range(max(n - 1, j - K), j):
            if (n - 1, i) not in best: continue
            if (i, j) not in text: text[i, j] = heard(cut(i, j))
            v = best[n - 1, i][0] + score(text[i, j], lines[n - 1][1]) - 0.01 * (j - i - 1)
            if (n, j) not in best or v > best[n, j][0]: best[n, j] = (v, i)
end = max((j for n, j in best if n == N), key=lambda j: best[N, j][0] - 0.05 * (M - j))
spans, j = [], end
for n in range(N, 0, -1):
    i = best[n, j][1]; spans.append((i, j)); j = i
spans.reverse()

prefix = "vo_" if look == 0 else f"vo_{look + 1}_"
for (name, line), (i, j) in zip(lines, spans):
    a = cut(i, j).copy()
    a *= min(0.89 / max(1e-6, np.abs(a).max()), 0.11 / max(1e-6, np.sqrt(np.mean(a[np.abs(a) > 0.01] ** 2))))   # same loudness for everyone
    fade = RATE // 200; a[:fade] *= np.linspace(0, 1, fade); a[-fade:] *= np.linspace(1, 0, fade)
    pcm = (a * 32767).astype("<i2").tobytes()
    if name == "radio":   # through a small speaker, with hiss behind it
        pcm = subprocess.run(["ffmpeg", "-v", "error", "-f", "s16le", "-ar", str(RATE), "-ac", "1", "-i", "-", "-f", "lavfi", "-i", f"anoisesrc=r={RATE}:a=0.02:d={len(a) / RATE}",
                              "-filter_complex", "[0]highpass=f=400,lowpass=f=3000,acompressor=ratio=6,volume=1.6[v];[v][1]amix=duration=first:normalize=0", "-f", "s16le", "-"], input=pcm, check=True, capture_output=True).stdout
    with wave.open(os.path.join(ROOT, "Assets/Resources/Audio", f"{prefix}{name}.wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes(pcm)
    print(f"{score(text[i, j], line):.2f} {name:10} {len(a) / RATE:5.2f}s  wanted: {line!r}  heard: {text[i, j].strip()!r}")
print("stretches used", end, "of", M)
