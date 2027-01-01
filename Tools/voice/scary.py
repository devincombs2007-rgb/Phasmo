#!/usr/bin/env python3
"""Makes the ghost voices scarier with no new generations: the same words, said by something worse.

    python3 Tools/voice/scary.py                      every clip in Tools/voice/dry -> Assets/Resources/Audio
    python3 Tools/voice/scary.py --only 'say_c_*'     some of them
    python3 Tools/voice/scary.py --under 1 --twin 1 --whisper 1 --tail 1 --clear 0     the full, muddier demo mix

Tools/voice/dry holds the untouched originals (FLAC) and is the only thing read, so running it again with other
settings starts from the dry voice and never stacks the effect. A new recording goes into dry/ as <clip>.wav
(split_takes.py and sounds.py put them there; move a word re-imported by Tools/audio/import_sfx.py there too);
it replaces the FLAC on the next run. The layer settings are multipliers of the demo mix's layers; the defaults are lower (under .5, twin .4,
whisper .4, tail .7, swell 1) because at 1 the words could not be made out;
--deeper lowers every voice by that many more semitones. Levels follow Tools/audio/levels.json, so
`python3 Tools/audio/loudness.py` agrees afterwards. Needs ffmpeg and numpy.

The words are evidence: after changing settings, listen to a few short ones (no, far, old, die) on each voice."""
import argparse, fnmatch, glob, json, os, subprocess, sys, wave
import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", ".."))
DRY = os.path.join(HERE, "dry")
AUDIO = os.path.join(ROOT, "Assets", "Resources", "Audio")
sys.path.insert(0, os.path.join(HERE, "..", "audio"))
import loudness, import_sfx  # noqa: E402

SR = 44100
OUT_RATE = 22050
# old man like the man, old woman like the woman, the demon like the man
KIND = {"m": "m", "f": "f", "c": "c", "e": "m", "g": "f", "d": "m"}


def load(p):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', p, '-ac', '1', '-ar', str(SR), '-f', 'f32le', '-'], capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(float)


def pitch(x, semis):                      # tape-style: lower is also slower
    r = 2 ** (semis / 12); n = int(len(x) / r)
    return np.interp(np.arange(n) * r, np.arange(len(x)), x)


def shift(x, semis):                      # lower voice, same length, so the layers stay on the words
    r = 2 ** (semis / 12); chain = []; t = 1 / r
    while t > 2: chain.append('atempo=2'); t /= 2
    chain.append(f'atempo={t:.5f}')
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-f', 'f32le', '-ar', str(SR), '-ac', '1', '-i', '-', '-af', f'asetrate={int(SR*r)},aresample={SR},' + ','.join(chain), '-f', 'f32le', '-'],
                         input=x.astype('<f4').tobytes(), capture_output=True, check=True).stdout
    return np.frombuffer(raw, np.float32).astype(float)


def whisper(x, seed=1):                   # same words, no vocal cords: keep each frame's spectrum, scramble its phase
    rng = np.random.default_rng(seed); N, H = 1024, 256; w = np.hanning(N); y = np.zeros(len(x) + N); x = np.r_[x, np.zeros(N)]
    for i in range(0, len(x) - N, H):
        m = np.abs(np.fft.rfft(x[i:i+N] * w)); y[i:i+N] += np.fft.irfft(m * np.exp(2j*np.pi*rng.random(len(m)))) * w
    f = np.fft.rfft(y); hz = np.fft.rfftfreq(len(y), 1/SR); f *= np.clip((hz - 500) / 900, 0, 1)
    return np.fft.irfft(f, len(y)) * .8


def conv(a, b):
    n = len(a) + len(b) - 1; m = 1 << n.bit_length()
    return np.fft.irfft(np.fft.rfft(a, m) * np.fft.rfft(b, m), m)[:n]


def room(secs, seed):
    t = np.arange(int(secs*SR)) / SR; ir = np.random.default_rng(seed).standard_normal(len(t)) * np.exp(-t * 6.9 / secs)
    ir = np.convolve(ir, np.ones(6)/6, 'same'); return ir / np.sqrt((ir**2).sum())


def mix(parts):
    n = max(s + len(a) for a, s, g in parts); y = np.zeros(n)
    for a, s, g in parts: y[s:s+len(a)] += a * g
    return y


def rms(x): return np.sqrt(np.mean(x[np.abs(x) > .01] ** 2)) if (np.abs(x) > .01).any() else 1e-3


def ms(v): return int(v * SR / 1000)


def scary(x, kind, under=.5, twin=.4, whispered=.4, swell=1.0, tail=.7, deeper=0.0, clear=1.0):
    x = x / (np.abs(x).max() + 1e-9)
    main = pitch(x, {'m': -4, 'f': -3, 'c': -1}[kind] - deeper)
    low = shift(main, {'m': -7, 'f': -9, 'c': -12}[kind])          # something big speaking along underneath
    second = shift(main, {'m': -.7, 'f': .8, 'c': 1.4}[kind])
    wh = whisper(main)
    pre = ms(650)
    body = mix([(main, pre, 1.0), (low, pre + ms(35), .55 * under), (second, pre + ms(55), .35 * twin), (wh, max(0, pre - ms(40)), .6 * whispered * rms(main) / rms(wh))])
    suck = conv(main[::-1], room(.9, 3))[::-1]                     # reverse reverb: the word is sucked in before it is said
    suck = suck[-(len(main) + ms(650)):]; suck[:ms(40)] *= np.linspace(0, 1, ms(40))
    after = conv(body, room(1.2, 4))
    around = mix([(after, 0, .30 * tail), (suck, 0, .30 * swell)])
    # the swell and the room make way while the word is being said, so it can be made out
    said = np.zeros(len(around)); said[pre:pre + len(main)] = np.abs(main)[:len(around) - pre]
    loud = np.convolve(said, np.ones(ms(60)) / ms(60), "same"); around *= 1 - .85 * clear * np.clip(loud / (.25 * loud.max() + 1e-9), 0, 1)
    y = mix([(body, 0, 1.0), (around, 0, 1.0)])
    y = np.tanh(1.6 * y / (np.abs(y).max() + 1e-9))
    return y / np.abs(y).max() * .89


def half(y):
    """44.1 kHz down to the game's 22.05 kHz, dropping what would fold back."""
    n = len(y) // 2 * 2
    return np.fft.irfft(np.fft.rfft(y[:n])[:n // 4 + 1], n // 2) * .5


def trimmed(y, rate, floor=.006):
    """The dead end of the reverb is only file size."""
    last = np.nonzero(np.abs(y) > floor * np.abs(y).max())[0]
    y = y[:min(len(y), (last[-1] if len(last) else 0) + rate // 20)].copy()
    fade = min(len(y), rate // 20); y[-fade:] *= np.linspace(1, 0, fade)
    return y


def level(y, rate, name, levels):
    """The same rule loudness.py holds the file to: the loudest 0.4 s at its group's level, peaks eased under the ceiling."""
    group = next((g for g in levels["groups"] if loudness.matches(name, g["match"])), None)
    want = group["target"] if group else -15
    ceiling = 10 ** (levels["ceiling_db"] / 20)
    gain = 10 ** ((want - loudness.momentary(y, rate)) / 20)
    for _ in range(8):
        out = import_sfx.limit(y * gain, rate, ceiling)
        miss = want - loudness.momentary(out, rate)
        if abs(miss) < .3: break
        gain *= 10 ** (min(miss, 6) / 20)
    return out


def adopt():
    """A fresh <clip>.wav in dry/ becomes the original, kept as FLAC (lossless, about half the size)."""
    for p in sorted(glob.glob(os.path.join(DRY, "*.wav"))):
        subprocess.run(['ffmpeg', '-v', 'error', '-y', '-i', p, '-c:a', 'flac', '-compression_level', '8', p[:-4] + ".flac"], check=True)
        os.remove(p)


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--only", default="*", help="clip name pattern")
    ap.add_argument("--out", default=AUDIO)
    for name, d, what in (("under", .5, "the big voice underneath"), ("twin", .4, "the second voice"), ("whisper", .4, "the whisper"), ("swell", 1.0, "the reversed swell before the word"), ("tail", .7, "the room after it"), ("clear", 1.0, "how far swell and room make way for the word")):
        ap.add_argument("--" + name, type=float, default=d, help=what + " (%g)" % d)
    ap.add_argument("--deeper", type=float, default=0.0, help="extra semitones down (0)")
    a = ap.parse_args()
    with open(os.path.join(HERE, "..", "audio", "levels.json"), encoding="utf-8") as f:
        levels = json.load(f)
    adopt()
    done = 0
    for p in sorted(glob.glob(os.path.join(DRY, "*.flac"))):
        name = os.path.basename(p)[:-5]
        if not fnmatch.fnmatch(name, a.only): continue
        voice = name.split("_")[1]
        y = scary(load(p), KIND[voice], under=a.under, twin=a.twin, whispered=a.whisper, swell=a.swell, tail=a.tail, deeper=a.deeper, clear=a.clear)
        y = level(trimmed(half(y), OUT_RATE), OUT_RATE, name, levels)
        import_sfx.write(os.path.join(a.out, name + ".wav"), y, OUT_RATE)
        done += 1
    print(done, "clips")


if __name__ == "__main__":
    main()
