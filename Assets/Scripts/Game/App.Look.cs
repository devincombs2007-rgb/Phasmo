using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>How the screens move and sound: words ease in, the highlight slides, focus stays on its choice, and each kind of press has its own sound.</summary>
    public partial class App
    {
        int shownScreen = -1, heldFor = -1, glideFor = -1; float shownAt, revealAt = -9, glide; bool hadCard; string held; readonly List<string> rowKeys = new List<string>();

        // All real recordings (Audio/SOURCES.txt): a clock tick, a door latch, a sheet of paper, a turning page and a light switch.
        void Tick() => Blip("tick", .6f);
        void Click() => Blip("latch", .5f);
        void BackSound() => Blip("pickup", .4f);
        void TurnSound() => Blip("page", .5f);
        void AdjustSound() => Blip("switch", .3f);

        /// <summary>Different for every screen, so a change of screen can be noticed in one place.</summary>
        int ScreenKey => ((((int)page * 7 + (int)panel) * 7 + (int)den) * 16 + (panel == Panel.Settings ? tab : panel == Panel.HowTo ? howPage : 0)) * 128
            + (journal ? 1 : 0) + (paused ? 2 : 0) + (keys != null ? 4 : 0) + (confirm != null ? 8 : 0) + (calibrating ? 16 : 0) + (joining != null ? 32 : 0) + (card != null ? 64 : 0);
        /// <summary>Nothing over the house but the HUD.</summary>
        bool InTheHouse => page == Page.Play && !journal && !paused && panel == Panel.None && keys == null && confirm == null && card == null && !calibrating;

        /// <summary>Call once before drawing. Sets how faded the words are and returns how far to nudge the page sideways.</summary>
        float Arrive()
        {
            if (hadCard && card == null) revealAt = Time.unscaledTime; hadCard = card != null;
            int key = ScreenKey; if (key != shownScreen) { shownScreen = key; shownAt = Time.unscaledTime; }
            float t = InTheHouse ? 1 : Mathf.Clamp01((Time.unscaledTime - shownAt) / .18f), ease = t * (2 - t);
            Ui.Fade = ease; return (ease - 1) * 18;
        }
        /// <summary>When a loading card goes, the house comes up out of black instead of snapping in.</summary>
        void Reveal() { float a = 1 - (Time.unscaledTime - revealAt) / .7f; if (a > 0) Ui.Black(a * a); }

        void Highlight(float x, float y, float step, int size, int at, float width)
        {
            if (at < 0 || at >= rows.Count) return; float to = y + at * step;
            if (glideFor != shownScreen || Mathf.Abs(glide - to) > step * 3.5f) { glide = to; glideFor = shownScreen; } else glide = Mathf.Lerp(glide, to, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 28));
            Ui.Box(x - 16, glide - 4, width, size + 20, new Color(Ui.Red.r, Ui.Red.g, Ui.Red.b, .16f)); Ui.Box(x - 34, glide + 6, 6, size - 4, Ui.Red);
        }

        // ---------- focus ----------
        /// <summary>Where the highlight belongs now: on the same choice as before, even if rows appeared above it.</summary>
        int Focused(int at)
        {
            rowKeys.Clear(); foreach (var r in rows) rowKeys.Add(r.Key ?? r.Label);
            return ListFocus.Keep(rowKeys, heldFor == ScreenKey ? held : null, at);
        }
        void Hold(int at) { heldFor = ScreenKey; held = rows[at].Key ?? rows[at].Label; }
        void LetGo() => heldFor = -1;
    }
}
