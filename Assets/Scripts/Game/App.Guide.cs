using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>So nobody has to be told: what to do next in the hideout, where the job board is, and why a list is empty.</summary>
    public partial class App
    {
        /// <summary>Across the top of the hideout, and a tag on the job board for anyone who hasn't done many jobs.</summary>
        void HideoutGuide(Hideout h)
        {
            bool host = match.Hosting, ball = h.InHand != null; if (ball || h.Game.Mode != HoopMode.Free) return;   // shooting, or a scoreboard is up: leave the view alone
            var what = host ? "Pick a job at the job board to begin." : ready ? "You're ready. The host starts the job." : "Go to the job board and say you're ready.";
            float w = Ui.Width(what, 28) + 48; Ui.Box(960 - w / 2, 128, w, 48, new Color(0, 0, 0, .6f)); Ui.Box(960 - w / 2, 128, 5, 48, ready && !host ? Ui.Green : Ui.Red); Ui.Centre(what, 152, 28, Ui.Bone);
            var c = career ?? (career = Career.Load(PlayerPrefs.GetString("career", "")));
            if (c.Contracts >= 3 || h.Looking == Hideout.Spot.Board || !host && ready) return;
            var b = HideoutLayout.JobBoard; BoardTag(Hideout.Origin + new Vector3(b.X, b.Y + .75f, b.Z));
        }
        /// <summary>Stays on the board when it is in view, and at the nearer edge of the screen when it isn't.</summary>
        void BoardTag(Vector3 at)
        {
            var cam = Cam; if (!cam || Screen.width <= 0) return;
            var s = cam.WorldToScreenPoint(at); float k = Mathf.Min(Screen.width / 1920f, Screen.height / 1080f);
            float x = (s.x - (Screen.width - 1920 * k) / 2) / k, y = (Screen.height - s.y - (Screen.height - 1080 * k) / 2) / k;
            const string name = "Job board"; float w = Ui.Width(name, 28) + 36;
            if (s.z > 0 && x > Ui.Left && x < Ui.Right && y > 200 && y < 900) { Tag(x - w / 2, y - 56, w, name); Ui.Disc(x, y, 14, Ui.Red); return; }
            bool right = Vector3.Dot(at - cam.transform.position, cam.transform.right) >= 0;
            var text = right ? name + "  >" : "<  " + name; w = Ui.Width(text, 28) + 36; Tag(right ? Ui.Right - w : Ui.Left, 516, w, text);
        }
        static void Tag(float x, float y, float w, string text) { Ui.Box(x, y, w, 46, new Color(0, 0, 0, .72f)); Ui.Box(x, y + 43, w, 3, Ui.Red); Ui.Text(text, x, y + 23, w, 28, Ui.Bone, null, TextAnchor.MiddleCenter); }

        /// <summary>After a few seconds with nothing found, say what has to be true for a game to show up.</summary>
        string JoinHint() => joining == null && net != null && net.Games.Count == 0 && pageT > 5
            ? "Nothing yet. The host has to be waiting in their hideout, on the same home network. You can also type their address." : null;
    }
}
