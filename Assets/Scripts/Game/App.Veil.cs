using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The words on screen for the dead's small powers, and for a possession.</summary>
    public partial class App
    {
        static string Wants(Errand e) => e == Errand.Light ? "Put a light out" : e == Errand.Door ? "Shut a door" : e == Errand.Power ? "Cut the power" : "Stand alone in the dark, torch off";

        void VeilHud(Player p, bool alive)
        {
            if (match.Over) return;
            if (!alive)
            {
                // Not over the death scene and its words: once the dark has cleared.
                if (dieT >= 0 && dieT < DeathScene.Length + 4) return;
                Ui.Hints(620, 930, ("X", "Move"), ("Y", "Breathe"), ("RT", "Flicker"));
                var wait = match.StirWait; var left = match.StirsLeft;
                for (int i = 0; i < Veil.Charges; i++) Ui.Disc(1180 + i * 30, 944, 18, i < left ? Ui.Bone : Ui.Faint);
                if (wait > .5f) Ui.Text(Mathf.CeilToInt(wait) + "s", 1280, 930, 100, 26, Ui.Dim);
                return;
            }
            if (match.IAmWorn)
            {
                Ui.Box(1250, 130, 570, 250, new Color(0, 0, 0, .7f)); Ui.Box(1250, 130, 5, 250, Ui.Red);
                Ui.Text("Something is wearing you.", 1276, 144, 540, 30, Ui.Red); Ui.Text("It wants:", 1276, 190, 540, 26, Ui.Dim);
                for (int i = 0; i < match.Errands.Length; i++)
                {
                    bool done = (match.ErrandsDone & 1 << i) != 0;
                    Ui.Text((done ? "done  " : "-  ") + Wants(match.Errands[i]), 1276, 226 + i * 36, 540, 26, done ? Ui.Green : Ui.Bone);
                }
                Ui.Hints(1276, 342, ("X", "Fight it, so they can see"));
                return;
            }
            if (!match.SomeoneWorn) return;
            if (match.PullTarget == null) { Ui.Text("One of you is not alone.", 1300, 130, 520, 26, Ui.Red); return; }
            var what = "Hold to pull it out of " + match.PullTarget.Name; float w = Ui.Width(what, 32) + 50, x = 960 - w / 2;
            Ui.Box(x - 16, 596, w + 32, 52, new Color(0, 0, 0, .55f)); Ui.Glyph("A", x, 622); Ui.Text(what, x + 50, 623, w, 32, Ui.Bone, null, TextAnchor.MiddleLeft);
            if (match.PullProgress > 0) Ui.Bar(x, 656, w, 8, match.PullProgress, Ui.Red);
        }
    }
}
