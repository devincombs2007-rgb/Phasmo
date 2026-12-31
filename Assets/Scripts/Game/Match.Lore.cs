using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The words that go with this job. Every machine draws the same ones from the job's seed.</summary>
    public partial class Match
    {
        public string Dispatch = "", LateCall = "", LoadTip = "", Obituary = ""; public readonly string[] Margins = new string[4]; bool calledBack;

        void LoreBegin(int seed)
        {
            var lore = new Lore(Known.Type, new System.Random(seed ^ 0x5EED)); calledBack = false;
            Dispatch = lore.Next(LoreKind.Dispatch); LateCall = lore.Next(LoreKind.Dispatch); LoadTip = lore.Next(LoreKind.Tip); Obituary = lore.Next(LoreKind.DeathReport);
            var scraps = new[] { LoreKind.Diary, LoreKind.History, LoreKind.Clipping, LoreKind.Diary };
            for (int i = 0; i < Margins.Length; i++) Margins[i] = lore.Next(scraps[i]);
        }
        /// <summary>The office rings once, after the crew has come through its first hunt.</summary>
        void CallBack()
        {
            if (calledBack || Over || LateCall.Length == 0 || Me == null || !Me.Alive) return; calledBack = true;
            Toast(LateCall); Art.Play("beep2", Player.I ? Player.I.Head : Vector3.zero, .4f, 4, .8f, true);
        }
    }
}
