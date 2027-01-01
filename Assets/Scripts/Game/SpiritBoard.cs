using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>
    /// The board on the floor and the planchette that goes round it. The host says what it spells; each console moves the
    /// pointer there letter by letter.
    /// </summary>
    public class SpiritBoard : MonoBehaviour
    {
        /// <summary>The size Ouija.Mark's -1..1 comes to, and how long the pointer takes over each letter.</summary>
        public const float HalfWide = .28f, HalfDeep = .19f, Travel = .62f, Rest = .38f, Top = .019f;
        public static float Seconds(string word) => string.IsNullOrEmpty(word) || word == "~" ? 0 : Ouija.Stops(word).Count * (Travel + Rest);

        Match m; Transform piece; readonly List<string> stops = new List<string>(); int stop; float at; Vector3 from, to; AudioSource drag; float shownFor, jolt;
        /// <summary>The letters it has stopped on so far.</summary>
        public string Spelled { get; private set; } = "";
        public bool Moving => stop < stops.Count;
        /// <summary>Whether there is anything worth reading out.</summary>
        public bool Reading => Spelled.Length > 0 && (Moving || shownFor > 0);
        public Vector3 Pointer => piece.position;
        string word = "";

        public static SpiritBoard Create(Match match, Vector3 where, float yaw)
        {
            var g = Art.Make("spiritboard", null, where + Vector3.up * .001f, yaw); g.name = "spirit board"; g.layer = World.UsableLayer;
            var box = g.AddComponent<BoxCollider>(); box.isTrigger = true; box.center = new Vector3(0, .05f, 0); box.size = new Vector3(HalfWide * 2.2f, .12f, HalfDeep * 2.3f);
            var use = g.AddComponent<Usable>(); use.Kind = Use.Board;
            var b = g.AddComponent<SpiritBoard>(); b.m = match; b.piece = Art.Make("planchette", g.transform, new Vector3(0, Top, -.03f)).transform; b.to = b.from = b.piece.localPosition;
            b.drag = Art.Loop(g, "board_scrape", 0, false, 7);
            return b;
        }
        static Vector3 On(string mark) { var (x, y) = Ouija.Mark(mark); return new Vector3(x * HalfWide, Top, y * HalfDeep); }

        /// <summary>News from the host: a word to spell, "~" for nobody saying goodbye, or nothing new but the count.</summary>
        public void Told(string said, int stageBefore)
        {
            int stage = Ouija.Stage(m.BoardOpen);
            if (said == "~")
            {
                // It flies off the board on its own and comes down hard.
                stops.Clear(); stop = 0; Spelled = ""; from = piece.localPosition; to = new Vector3(Random.Range(-.2f, .2f), Top, Random.Range(-.14f, .14f)); jolt = .5f;
                Art.Play("board_slam", transform.position + Vector3.up * .1f, 1, 24);
                World.I.Flicker(transform.position, 14, 2.5f);
            }
            else if (!string.IsNullOrEmpty(said))
            {
                word = said; stops.Clear(); stops.AddRange(Ouija.Stops(said)); stop = 0; at = 0; Spelled = ""; from = piece.localPosition; if (stops.Count > 0) to = On(stops[0]);
            }
            if (stage > stageBefore)
            {
                // Each time the door gives a little further, the room says so.
                Art.Play(stage >= 3 ? "board_slam" : "board_scrape", transform.position + Vector3.up * .1f, .5f + stage * .12f, 20, 1 - stage * .12f);
                World.I.Flicker(transform.position, 8 + stage * 6, .6f * stage);
                if (stage >= 2) Art.Play("hell_scream" + Random.Range(0, 4), transform.position + Vector3.down * 8, .1f * stage, 24, .75f);
            }
        }

        void Update()
        {
            if (m == null || !m.Running) return; float dt = Mathf.Min(Time.deltaTime, .1f); bool mine = m.Sitting(m.MeId); shownFor -= dt;
            float sound = 0;
            if (jolt > 0) { jolt -= dt; float u = 1 - Mathf.Clamp01(jolt / .5f); piece.localPosition = Vector3.Lerp(from, to, u) + Vector3.up * Mathf.Sin(u * Mathf.PI) * .16f; piece.localRotation = Quaternion.Euler(0, u * 400, 0); }
            else if (Moving)
            {
                at += dt; float u = Mathf.Clamp01(at / Travel); var p = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, u));
                // it doesn't go straight: it drags, and hitches
                var side = Vector3.Cross(Vector3.up, (to - from).normalized); p += side * (Mathf.Sin(u * Mathf.PI) * .018f * (stop % 2 == 0 ? 1 : -1));
                piece.localPosition = p; piece.localRotation = Quaternion.Euler(0, (p.x - from.x) * 60, 0); sound = u < 1 ? .5f : 0;
                if (at >= Travel + Rest)
                {
                    // whole words for YES, NO and GOODBYE; otherwise letter by letter, with the gaps put back
                    var mark = stops[stop++]; if (mark.Length > 1) Spelled = mark; else { while (Spelled.Length < word.Length && word[Spelled.Length] == ' ') Spelled += " "; Spelled += mark; }
                    at = 0; from = piece.localPosition; if (Moving) to = On(stops[stop]); else shownFor = 6; Art.Play("tick", piece.position, .35f, 5, .6f);
                }
            }
            else if (m.BoardOpen >= Ouija.Warnings[1] && m.Sitting(m.MeId)) piece.localPosition = to + new Vector3(Mathf.PerlinNoise(Time.time * 9, 2) - .5f, 0, Mathf.PerlinNoise(2, Time.time * 9) - .5f) * .006f;
            drag.volume = Mathf.MoveTowards(drag.volume, sound * Mix.Gain(Cue.House), dt * 4); if (drag.volume > .002f) { if (!drag.isPlaying) drag.Play(); } else if (drag.isPlaying) drag.Stop();
            if (mine && sound > 0) Pad.Rumble(.05f + m.BoardOpen * .002f, .08f, .1f);
        }
    }
}
