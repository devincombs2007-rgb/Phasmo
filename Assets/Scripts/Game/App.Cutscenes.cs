using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>Where cutscenes meet the screens: when each one starts, who has the buttons, and what is drawn over it.</summary>
    public partial class App
    {
        bool arrivalDue;
        public bool OnPlay => page == Page.Play;
        public bool OnResults => page == Page.Results;

        /// <summary>The drive in waits for the loading card to go, and is dropped if the job has already got going.</summary>
        void CutsceneKeep()
        {
            if (!arrivalDue || page != Page.Play || card != null) return; arrivalDue = false;
            var me = match ? match.Me : null; if (me == null || !me.Alive || match.Over || match.Hunting || match.Clock > ArrivalScene.Latest || paused) return;
            foreach (var q in match.Mates.Values) if (!q.Alive) return;
            journal = ask = false; note = null; ArrivalScene.Play(match);
        }

        /// <summary>While a scene is up the buttons only skip it. False when a menu is over it and wants them.</summary>
        bool CutsceneInput(Nav nav, float dt)
        {
            if (!Cutscene.Showing || paused || panel != Panel.None || confirm != null) return false;
            Cutscene.SkipInput(nav.Start, dt); if (!Cutscene.Showing) freed = Time.frameCount;
            return true;
        }

        /// <summary>Dying shuts whatever was open, so nothing stands between you and it.</summary>
        void CutToDeath() { arrivalDue = false; if (panel != Panel.None) ClosePanel(); paused = false; confirm = null; keys = null; Cutscene.Stop(); }
        /// <summary>The death scene has let go of the camera: on to the dark, or nearly past it if it was skipped.</summary>
        public void DeathOver(bool skipped) { if (dieT >= 0) dieT = Mathf.Max(dieT, DeathScene.Length + (skipped ? 1.1f : 0)); }
        /// <summary>The ending has played or been skipped, so here is the answer.</summary>
        public void EndingOver()
        {
            if (page != Page.Results) return;
            pageT = 0; LetGo(); freed = Time.frameCount; Art.Play("gong", Vector3.zero, .7f, 9, 1, true);
        }

        void DrawCutscene()
        {
            var s = Cutscene.Current; if (s == null) return;
            if (s.Black > 0) Ui.Black(s.Black);
            if (s.Bars) { Ui.Box(-400, -200, 2720, 308, Color.black); Ui.Box(-400, 972, 2720, 308, Color.black); }
            float a = s.TitleAlpha;
            if (a > .01f)
            {
                var bone = new Color(Ui.Bone.r, Ui.Bone.g, Ui.Bone.b, a);
                if (s is ArrivalScene) { Ui.Text(s.Title, 130, 828, 1600, 56, bone); Ui.Text(s.Under, 132, 908, 1600, 30, new Color(Ui.Dim.r, Ui.Dim.g, Ui.Dim.b, a)); }
                else if (s is EndingScene e && e.Unmasking) { Ui.Centre(s.Title, 860, 60, bone); Ui.Centre(s.Under, 930, 28, new Color(Ui.Dim.r, Ui.Dim.g, Ui.Dim.b, a)); }
                else Ui.Centre(s.Title, s is WipeScene ? 540 : 880, 60, bone);
            }
            Subtitles(960);
            // Quiet in the corner: it shouldn't be the thing you look at. It fills while the button is held.
            float show = Mathf.Clamp01(s.Age - .3f), held = s.SkipProgress; if (show <= 0) return;
            float alpha = show * (held > 0 ? 1 : .55f), x = 1560, y = Ui.HintLine;
            Ui.Glyph("A", x, y, alpha); Ui.Text("Hold to skip", x + 52, y + 1, 260, Ui.Smallest, new Color(Ui.Dim.r, Ui.Dim.g, Ui.Dim.b, alpha), null, TextAnchor.MiddleLeft);
            if (held > 0) Ui.Box(x, y + 24, 250 * held, 4, Ui.Red);
        }
    }
}
