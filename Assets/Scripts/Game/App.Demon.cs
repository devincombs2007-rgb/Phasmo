using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>What the screen says about the board and the circle.</summary>
    public partial class App
    {
        void Below(Player p)
        {
            if (journal || paused || note != null) return;
            var board = match.Board;
            // the letters, for anyone near enough to read them
            if (board && board.Reading && Vector3.Distance(board.transform.position, p.transform.position) < 3.2f)
            {
                var said = board.Spelled; float w = Mathf.Max(320, Ui.Width(said, 44) + 80);
                Ui.Box(960 - w / 2, 236, w, 70, new Color(0, 0, 0, .66f)); Ui.Centre(said, 271, 44, Ui.Bone);
            }
            var b = match.Below; if (match.Calling != RitePhase.Bound || b.State != DemonState.Held) return;
            var h = World.I.House; var me = p.transform.position; bool inGap = Summoning.Kneels(h, new P(me.x, me.z), World.I.Underground(me), true);
            if (b.Closed > 0)
            {
                Ui.Centre("The circle is closing", 760, 30, Ui.Bone); Ui.Bar(760, 792, 400, 10, b.Closed / DemonBrain.CloseTime, Ui.Red);
            }
            else if (inGap && b.Holder != match.MeId) Ui.Centre("Crouch to close the chalk", 760, 30, Ui.Bone);
        }
    }
}
