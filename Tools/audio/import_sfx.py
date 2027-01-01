#!/usr/bin/env python3
"""Turns downloaded ElevenLabs mp3 files into the game's sounds, under the names, formats and lengths in sfx_plan.json.

    python3 Tools/audio/import_sfx.py <folder of mp3s> --out /tmp/try                    (listen first)
    python3 Tools/audio/import_sfx.py <folder of mp3s> --out Assets/Resources/Audio --install
    ... --only step_wood,heart        just these generations
    ... --reuse                       too few separate hits in a take: reuse some at another speed instead of failing

Name each download after its plan entry: <generation id>.mp3 (step_wood.mp3, say_f_1.mp3). A single variant made on
its own may be named after the game file (step3.mp3, say_m_no.mp3) and wins over the group take.
Needs ffmpeg and numpy. Never writes vo_*.
"""
import argparse
import json
import os
import subprocess
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
GAME = os.path.realpath(os.path.join(HERE, "..", "..", "Assets"))
PLAN = os.path.join(HERE, "sfx_plan.json")
CEILING = .98


class Unusable(Exception):
    pass


def db(v):
    return 20 * np.log10(max(float(v), 1e-9))


def decode(path, rate):
    raw = subprocess.run(["ffmpeg", "-nostdin", "-v", "error", "-i", "file:" + os.path.abspath(path), "-vn", "-ac", "1",
                          "-ar", str(rate), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    x = np.frombuffer(raw, "<f4").astype(np.float64)
    if not len(x) or np.abs(x).max() < 1e-3:
        raise Unusable(os.path.basename(path) + " is silent")
    return x


def envelope(x, rate, ms):
    n = max(1, int(rate * ms / 1000))
    return np.sqrt(np.maximum(0, np.convolve(x * x, np.ones(n) / n, "same")))


def weighted(x, rate):
    """Roughly how the ear weighs it (the K curve of broadcast loudness): less sub bass, a little more presence."""
    size = len(x) + rate // 10
    f = np.fft.rfftfreq(size, 1 / rate)
    high = (f / 38) ** 2 / np.sqrt(1 + (f / 38) ** 4)
    shelf = np.sqrt((1 + 2.5 * (f / 1500) ** 4) / (1 + (f / 1500) ** 4))       # up to +4 dB above 1.5 kHz
    return np.fft.irfft(np.fft.rfft(x, size) * high * shelf, size)[:len(x)]


def loudness(x, rate):
    """Level in dB of the parts that sound: 50 ms blocks within 30 dB of the loudest one."""
    y = weighted(x, rate)
    n = max(1, min(len(y), rate // 20))
    power = np.array([np.mean(y[i:i + n] ** 2) for i in range(0, len(y) - n + 1, n)])
    return 10 * np.log10(power[power >= power.max() * 1e-3].mean() + 1e-12)


def burst(x, rate):
    """How far the loudest 0.4 s stands above the usual 0.4 s. A bed with a knock or a voice in it scores high."""
    n = min(len(x), int(rate * .4))
    levels = [np.sqrt(np.mean(x[i:i + n] ** 2)) for i in range(0, len(x) - n + 1, max(1, n // 4))]
    return db(max(levels)) - db(np.median(levels))


def limit(x, rate, ceiling=CEILING):
    """Turns peaks down smoothly (a look-ahead gain, not clipping)."""
    need = np.minimum(1, ceiling / np.maximum(np.abs(x), 1e-9))
    if need.min() >= 1:
        return x
    n = max(1, rate // 500)                                                     # 2 ms each side
    padded = np.pad(need, (n, n), mode="edge")
    low = np.lib.stride_tricks.sliding_window_view(padded, 2 * n + 1).min(axis=1)
    smooth = np.convolve(np.pad(low, (n, n), mode="edge"), np.ones(2 * n + 1) / (2 * n + 1), "valid")
    return x * np.minimum(smooth, need)


def match(x, want, rate, wrap=False):
    """Same loudness as the original. Returns the sound and how many dB short of it the peak limit left it."""
    gain = 10 ** ((want - loudness(x, rate)) / 20)
    for _ in range(4):
        if wrap:                                                                # limit across the loop seam too
            pad = rate // 20
            y = limit(np.concatenate((x[-pad:], x, x[:pad])) * gain, rate)[pad:-pad]
        else:
            y = limit(x * gain, rate)
        miss = want - loudness(y, rate)
        if abs(miss) < .2:
            break
        gain *= 10 ** (min(miss, 6) / 20)
    return y, want - loudness(y, rate)


def onset(x, rate):
    """Cuts the silence off both ends, to 2 ms before the first thing you would hear."""
    e = envelope(x, rate, 2)
    loud = np.nonzero(e > e.max() * .01)[0]
    return x[max(0, loud[0] - rate // 500):min(len(x), loud[-1] + rate // 50)]


def events(x, rate, gap, floor_db=-30):
    """Separate sounds in one take, split where it stays quiet for `gap` seconds. Returns (start, end) in samples."""
    e = envelope(x, rate, 5)
    on = np.nonzero(e > e.max() * 10 ** (floor_db / 20))[0]
    if not len(on):
        return []
    breaks = np.nonzero(np.diff(on) > gap * rate)[0]
    runs = list(zip(on[np.r_[0, breaks + 1]], on[np.r_[breaks, len(on) - 1]] + 1))
    energy = [float(np.sum(x[a:b] ** 2)) for a, b in runs]
    kept = [(a, b) for (a, b), q in zip(runs, energy) if b - a >= rate // 100 and q >= max(energy) * .02]
    # give each one its quiet tail, but never its neighbour's start
    out = []
    for i, (a, b) in enumerate(kept):
        stop = kept[i + 1][0] - rate // 200 if i + 1 < len(kept) else len(x)
        quiet = np.nonzero(e[b:stop] < e.max() * .004)[0]
        out.append((max(0, a - rate // 500), b + (int(quiet[0]) if len(quiet) else stop - b)))
    return out


def peaks(x, rate, count, frames, spacing=.45):
    """The `count` strongest hits in a take whose hits run into each other: each from just before it lands."""
    e = envelope(x, rate, 25)
    picked = []
    for i in np.argsort(e)[::-1]:
        if e[i] < e.max() * .08 or len(picked) == count:
            break
        if all(abs(int(i) - j) > spacing * rate for j in picked):
            picked.append(int(i))
    out = []
    for p in sorted(picked):
        a = p
        while a > 0 and p - a < .15 * rate and e[a] > e[p] * .15:
            a -= 1
        out.append(x[max(0, a - rate // 200):a + frames])
    return out


def fit(x, frames, rate, notes, lead=0.0):
    """Exactly `frames` long: padded with silence, or faded out where it has to be cut."""
    x = np.concatenate((np.zeros(int(lead * rate)), x))
    out = np.zeros(frames)
    n = min(frames, len(x))
    out[:n] = x[:n]
    if len(x) > frames:
        lost = np.sum(x[frames:] ** 2) / np.sum(x ** 2)
        if lost > .1:
            notes.append("cut off %d%% of its energy at %.2f s" % (round(lost * 100), frames / rate))
        f = min(int(.25 * rate), frames // 5)
    else:
        f = min(int(.01 * rate), n // 4)
    if f:
        out[n - f:n] *= np.linspace(1, 0, f) ** 1.5
    a = min(frames, rate // 1000)
    out[:a] *= np.linspace(0, 1, a)
    return out


def loop(x, frames, cross, rate, notes):
    """The steadiest stretch of the take, with its end folded over its start so that it wraps without a seam."""
    edge = rate // 10                                                           # mp3 padding and any fade-in
    e = np.nonzero(envelope(x, rate, 10) > np.abs(x).max() * .002)[0]
    x = x[e[0]:e[-1] + 1]
    if len(x) > frames + int(cross * rate) + 2 * edge:
        x = x[edge:-edge]
    c = min(int(cross * rate), len(x) // 4)
    if len(x) < frames + c:
        short = len(x) - c
        if short < frames * .6:
            raise Unusable("the take is %.1f s; this loop needs %.1f s" % (len(x) / rate, (frames + c) / rate))
        notes.append("loop is %.2f s, shorter than the original %.2f s" % (short / rate, frames / rate))
        frames = short
    n = rate // 5
    power = np.array([np.mean(x[i:i + n] ** 2) for i in range(0, len(x) - n + 1, n)]) + 1e-12
    starts = range(0, len(x) - frames - c + 1, n)
    spread = lambda s: np.ptp(10 * np.log10(power[s // n:max(s // n + 1, (s + frames) // n)]))
    s = min(starts, key=spread)
    seg = x[s:s + frames + c]
    t = np.linspace(0, np.pi / 2, c)
    out = seg[:frames].copy()
    out[:c] = seg[:c] * np.sin(t) + seg[frames:] * np.cos(t)
    return out


def level(x, rate, strength, seconds=.7):
    """Evens out a bed's swells, so a gust never covers a step or a voice."""
    n = int(rate * seconds)
    total = np.cumsum(np.concatenate(([0.0], np.pad(x * x, (n // 2, n - n // 2), mode="reflect"))))
    e = np.sqrt(np.maximum(0, total[n:n + len(x)] - total[:len(x)]) / n)
    usual = np.median(e)
    return x * (usual / np.maximum(e, usual * .25)) ** strength


def speed(x, k):
    return np.interp(np.arange(0, len(x) - 1, k), np.arange(len(x)), x)


def band(x, rate, lo, hi):
    f = np.fft.rfftfreq(len(x), 1 / rate)
    shape = 1 / np.sqrt(1 + (lo / np.maximum(f, 1)) ** 8) / np.sqrt(1 + (f / hi) ** 8)
    return np.fft.irfft(np.fft.rfft(x) * shape, len(x))


def radio(word, rate, frames, seed, cfg, notes):
    """A spoken word through the ghost box: narrow band, overdriven, hiss behind it. No dropouts: it is evidence."""
    rng = np.random.default_rng(seed)
    word = onset(word, rate)
    word = word / np.abs(word).max()
    lead, tail = int(cfg["lead_seconds"] * rate), int(cfg["tail_seconds"] * rate)
    need = lead + len(word) + tail
    if need > frames:
        notes.append("word is long: file grew from %.2f to %.2f s" % (frames / rate, need / rate))
        frames = need
    y = np.zeros(frames)
    y[lead:lead + len(word)] = word
    voice = np.tanh(band(y, rate, cfg["low_hz"], cfg["high_hz"]) * cfg["drive"])
    speaking = envelope(y, rate, 20)
    voice += band(rng.standard_normal(frames), rate, 900, 5200) * speaking * cfg["breath"]
    hiss = band(rng.standard_normal(frames), rate, 350, 4200)
    crackle = np.repeat(rng.random(frames // 2000 + 1), 2000)[:frames] > .8
    hiss *= 1 + .8 * crackle
    said = np.sqrt(np.mean(voice[speaking > speaking.max() * .1] ** 2))
    y = voice + hiss / np.sqrt(np.mean(hiss ** 2)) * said * 10 ** (cfg["hiss_db"] / 20)
    f = rate // 100
    y[:f] *= np.linspace(0, 1, f)
    y[-f:] *= np.linspace(1, 0, f)
    return y


def write(path, x, rate):
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(rate)
        w.writeframes((np.clip(x, -1, 32767 / 32768) * 32768).astype("<i2").tobytes())


def shape(gen, info, take, own, notes, reuse):
    """One {file name: samples} for every file a generation feeds. `own` holds single files that override it."""
    names = gen["outputs"]
    how = gen["split"]
    rate = info[names[0]]["rate"]
    out = {}
    if how == "speech":
        spoken = {}
        rest = [n for n in names if n not in own]
        if take is not None and rest:
            found = events(take, rate, gen.get("gap_seconds", .15), gen.get("floor_db", -20))
            if len(found) != len(names):
                raise Unusable("heard %d words, expected %d (%s). Parts start at %s s. Regenerate, or save single words "
                               "as <file name>.mp3" % (len(found), len(names), ", ".join(gen["words"]),
                                                       ", ".join("%.1f" % (a / rate) for a, _ in found)))
            # cut at the quietest point between two words, so that soft first and last sounds (f, h, s) stay on
            e = envelope(take, rate, 20)
            cuts = [0] + [b + int(np.argmin(e[b:a])) for (_, b), (a, _) in zip(found, found[1:])] + [len(take)]
            spoken = {n: take[a:b] for n, a, b in zip(names, cuts, cuts[1:])}
        spoken.update(own)
        for i, n in enumerate(names):
            if n in spoken:
                out[n] = radio(spoken[n], rate, info[n]["frames"], sum(map(ord, n)), gen["radio"], notes)
        return out

    cut = {}
    if take is not None:
        if how == "events":
            found = events(take, rate, gen.get("gap_seconds", .15), gen.get("floor_db", -30))
            wanted = len([n for n in names if n not in own])
            if len(found) < wanted and not ((reuse or gen.get("reuse")) and found):
                raise Unusable("found %d separate hits, need %d (try --reuse, or regenerate)" % (len(found), wanted))
            # the fullest ones, back in the order they happened
            best = sorted(sorted(found, key=lambda s: -np.sum(take[s[0]:s[1]] ** 2))[:wanted])
            parts = [take[a:b] for a, b in best]
            if len(parts) < wanted:
                notes.append("only %d hits: the rest are the same ones played faster or slower" % len(parts))
                parts += [speed(parts[i % len(parts)], (.94, 1.06, .9, 1.1)[i % 4]) for i in range(wanted - len(parts))]
            cut = dict(zip([n for n in names if n not in own], parts))
        elif how == "peaks":
            wanted = [n for n in names if n not in own]
            parts = peaks(take, rate, len(wanted), max(info[n]["frames"] for n in wanted))
            if len(parts) < len(wanted):
                raise Unusable("found %d separate hits, need %d (regenerate)" % (len(parts), len(wanted)))
            cut = dict(zip(wanted, parts))
        elif how in ("event", "arrange", "pitch"):
            found = events(take, rate, gen.get("gap_seconds", .35), gen.get("floor_db", -30))
            a, b = max(found, key=lambda s: np.sum(take[s[0]:s[1]] ** 2))
            cut = {n: take[a:b] for n in names}
        else:                                                                   # whole, loop
            cut = {n: take for n in names}
    cut.update(own)

    for i, n in enumerate(names):
        if n not in cut:
            continue
        frames = info[n]["frames"]
        src = cut[n]
        if how == "loop":
            if gen.get("highpass_hz"):                                          # rumble would hide the ghost's steps
                src = band(src, rate, gen["highpass_hz"], rate)
            if gen.get("level"):
                src = level(src, rate, gen["level"])
            out[n] = loop(src, frames, gen["crossfade_seconds"], rate, notes)
        elif how == "arrange":
            one = onset(src, rate)
            bed = np.zeros(frames)
            for at, gain in gen["pattern"]:
                p = int(at * rate)
                bed[p:p + len(one)] += one[:max(0, frames - p)] * gain
            out[n] = fit(bed, frames, rate, notes)
        elif how == "pitch":
            out[n] = fit(speed(onset(src, rate), gen["speeds"][i]), frames, rate, notes)
        else:
            out[n] = fit(onset(src, rate), frames, rate, notes, gen.get("lead_seconds", 0))
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("downloads")
    ap.add_argument("--out", required=True)
    ap.add_argument("--install", action="store_true", help="allow writing into the game's Assets folder")
    ap.add_argument("--only", help="comma separated generation ids")
    ap.add_argument("--reuse", action="store_true")
    ap.add_argument("--plan", default=PLAN)
    args = ap.parse_args()

    out_dir = os.path.realpath(args.out)
    if (out_dir == GAME or out_dir.startswith(GAME + os.sep)) and not args.install:
        sys.exit("refusing to write into Assets without --install")
    with open(args.plan, encoding="utf-8") as f:
        plan = json.load(f)
    info = {f["name"]: f["original"] for f in plan["files"]}
    gens = plan["generations"]
    if args.only:
        picked = set(args.only.split(","))
        unknown = picked - {g["id"] for g in gens}
        if unknown:
            sys.exit("no such generation: " + ", ".join(sorted(unknown)))
        gens = [g for g in gens if g["id"] in picked]
    os.makedirs(out_dir, exist_ok=True)

    failed, waiting, done = [], [], []
    for gen in gens:
        assert not any(n.startswith("vo_") or os.path.basename(n) != n for n in gen["outputs"]), gen["id"]
        rate = info[gen["outputs"][0]]["rate"]
        notes = []
        try:
            path = os.path.join(args.downloads, gen["id"] + ".mp3")
            take = decode(path, rate) if os.path.isfile(path) else None
            own = {}
            for n in gen["outputs"]:
                p = os.path.join(args.downloads, n + ".mp3")
                if n != gen["id"] and os.path.isfile(p):
                    own[n] = decode(p, rate)
            if take is None and not own:
                waiting.append(gen["id"])
                continue
            made = shape(gen, info, take, own, notes, args.reuse)
        except (Unusable, subprocess.CalledProcessError) as e:
            failed.append(gen["id"])
            print("FAIL %s: %s" % (gen["id"], e))
            continue
        for n, x in made.items():
            o = info[n]
            x = x - x.mean()
            x, short = match(x, o["loudness_db"], rate, wrap=gen["split"] == "loop")
            write(os.path.join(out_dir, n + ".wav"), x, rate)
            if short > 1:
                notes.append("%s is %.1f dB quieter than the original (very peaky take)" % (n, short))
            if gen["split"] == "loop" and burst(x, rate) > o["burst_db"] + 6:
                notes.append("%s has a sudden loud moment the original bed lacks: listen for knocks, steps or voices" % n)
            done.append((n, gen))
        for text in dict.fromkeys(notes):
            print("note %s: %s" % (gen["id"], text))

    if done:
        with open(os.path.join(out_dir, "SOURCES_sfx.txt"), "w", encoding="utf-8") as f:
            f.write("AI-generated with ElevenLabs on the owner's paid account (not CC0); imported by Tools/audio/import_sfx.py.\n"
                    "Merge into SOURCES.txt, replacing the old line of each name.\n")
            for n, g in sorted(done, key=lambda d: d[0]):
                f.write("%s: %s, plan entry %s\n" % (n, g["model"], g["id"]))
    print("%d files written to %s; %d generations failed; %d not downloaded yet%s" % (
        len(done), out_dir, len(failed), len(waiting), ": " + " ".join(waiting) if waiting else ""))
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())
