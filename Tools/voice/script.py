#!/usr/bin/env python3
"""The recording script, read straight out of the game's own tables, so the words live in one place.

    python3 Tools/voice/script.py            # every take, with its length in characters (what it costs)
    python3 Tools/voice/script.py <take>     # the text to send for one take

Each take is one ElevenLabs text-to-speech generation (model eleven_v4) in one voice; split_takes.py cuts it."""
import os, re, sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
def source(name): return open(os.path.join(ROOT, "Assets/Scripts/Core", name), encoding="utf-8").read()

# older man, woman in leather, young man, woman in a hoodie (Core/Cast.cs)
CREW = [("older", "28Cb4XPSLx8KAaP4G4Dr"), ("leather", "EkpXPRVw7LERkOks6f1W"), ("young", "i32gAGa2D3T8nPzY1EsZ"), ("hoodie", "fZboLjcdZSF1lt1yyuXM")]
# Core/GhostVoices.cs: voice and how it should sound
GHOSTS = {
    "m": ("Ha8a0TANrA1N2lCdMITD", "[low, slow, hollow]"), "f": ("xlicDQTKpL4FQEp0IehJ", "[soft, slow, hollow]"),
    "c": ("XjGYkUkzth8BPs29fmcV", "[a small child, whispering slowly]"), "e": ("Zww7Vk68Pv9fU5HAxzk9", "[an old man, hoarse, slow whisper]"),
    "g": ("0rEo3eAjssGDUCXHYENf", "[an old woman, frail, slow whisper]"), "d": ("KTAbPR4QFlhaTpde6md8", "[very deep, slow, menacing]"),
}

STR = r'"((?:[^"\\]|\\.)*)"'
def rows(text, n): return re.findall(r"\(\s*" + r"\s*,\s*".join([STR] * n) + r"\s*\)", text)
def block(text, start): return text[text.index(start):].split("\n        };")[0]
def unescape(s): return s.replace('\\"', '"')

def crew_lines():
    """(id, [four wordings]) for every line in Chatter.Own."""
    return [(r[0], [unescape(t) for t in r[1:]]) for r in rows(block(source("Chatter.cs"), " Own ="), 5)]
def briefing():
    return [(r[0], [unescape(t) for t in r[1:]]) for r in rows(block(source("Briefing.cs"), " Script ="), 5)]
def talks():
    """(id, [(look, text)])"""
    out = []
    for m in re.finditer(r'^\s*[TN]\("(\w+)",(.*)\),\s*$', source("Banter.cs"), re.M):
        out.append((m.group(1), [("HLAK".index(t[0]), unescape(t[2:])) for t in re.findall(STR, m.group(2))]))
    return out
def ghost_words(which): return [(w, unescape(t)) for w, t in rows(block(source("GhostVoices.cs"), f" {which} ="), 2)]

def clip(look, name): return "vo_" + name if look == 0 else f"vo_{look + 1}_{name}"

# how a line is delivered; anything not named here is said plainly
TONES = [
    ("[shouting, panicked]", r"hunt\d|death\d|left\d|door2"),
    ("[frightened, shaky, under their breath]", r"seen\d|after\d|uneasy\d|breaking\d|lost\d|alone\d|noise[23]|answer1|mourn\d"),
    ("[exhausted, relieved]", r"home\d"),
    ("[urgent, calling into a radio]", r"radio\d"),
    ("[quietly, tense, to the others]", r".*"),
]

def takes():
    """name -> (voice id, crew or ghost, [(file without .wav, line, delivery tag)])"""
    out = {}
    own, brief, banter = crew_lines(), briefing(), talks()
    for look, (who, voice) in enumerate(CREW):
        lines = []
        for tag, pattern in reversed(TONES):      # plain first, shouting last
            taken = [i for i, _ in own if next(t for t, p in TONES if re.fullmatch(p, i)) == tag]
            lines += [(clip(look, i), w[look], tag) for i, w in own if i in taken]
        out[who] = (voice, "crew", lines)
        talk = [(clip(look, i), w[look], "[quietly, calm but uneasy]") for i, w in brief]
        talk += [(clip(look, f"t_{t}_{n}"), text, "[quietly, in conversation]") for t, turns in banter for n, (l, text) in enumerate(turns) if l == look]
        out[who + "_talk"] = (voice, "crew", talk)
    for g, (voice, tag) in GHOSTS.items():
        words = ghost_words("More") if g in "mf" else ghost_words("First") + ghost_words("More")
        out["ghost_" + g] = (voice, "ghost", [(f"say_{g}_{w}", text, tag) for w, text in words])
    return out

def prompt(name):
    voice, kind, lines = takes()[name]
    parts, last = [], None
    for _, text, tag in lines:
        if kind == "ghost": text = text.rstrip(".") + ("" if text.endswith("?") else "...")
        parts.append((tag + " " if tag != last else "") + text); last = tag
    return "\n\n".join(parts)

if __name__ == "__main__":
    if len(sys.argv) > 1: print(prompt(sys.argv[1]))
    else:
        total = 0
        for name, (voice, kind, lines) in takes().items():
            n = len(prompt(name)); total += n
            print(f"{name:14} {voice}  {len(lines):3} lines  {n:5} characters")
        print("total", total)
