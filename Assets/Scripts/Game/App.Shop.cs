using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The bank and the gear shelf: what a job paid into your career, and what you can buy with it.</summary>
    public partial class App
    {
        int xpGained; bool levelUp; string shopSaid = ""; float shopSaidAt;
        static readonly string[] ToolNames = { "Surge reader", "Thermometer", "Ghost box", "Blacklight", "Camcorder", "Writing book", "Candles", "Salt", "Smoke", "Ward" };
        static readonly (CareerAward award, string name, string how)[] Awards =
        {
            (CareerAward.FirstMatch, "First right call", "Name a ghost correctly"), (CareerAward.TenSafeReturns, "Ten safe returns", "Come home alive ten times"),
            (CareerAward.OddJobRegular, "Odd-job regular", "Finish 25 side jobs"), (CareerAward.FullRoll, "Full roll", "Bring back 36 photographs"), (CareerAward.StockedTruck, "Stocked truck", "Own every tool at tier 3")
        };

        static Career LoadCareer() => Career.Load(PlayerPrefs.GetString("career", ""));
        static int Bank(Career c) => (int)Math.Min(int.MaxValue, c.Cash);
        Career Books => career ?? (career = LoadCareer());

        /// <summary>Pays the job into the career, once. The pay on the results screen is what actually went in.</summary>
        void Settle(bool right, int photos)
        {
            var c = LoadCareer(); int was = c.Level;
            var (cash, xp) = c.Finish(right, died, match.Goals?.List, photos, match.Terms.RewardMultiplier, match.Album.Total, contractBonus);
            PlayerPrefs.SetString("career", c.Save()); career = c;
            earned = cash; money = Bank(c); xpGained = xp; levelUp = c.Level > was; if (levelUp) Toast("Level " + c.Level + ". There's more on the gear shelf.");
        }

        /// <summary>The gear shelf. Buys the next tier of the tool that's picked.</summary>
        void ShopInput(Nav nav)
        {
            if (nav.Up || nav.Down) { gearPick = (gearPick + (nav.Down ? 1 : ToolNames.Length - 1)) % ToolNames.Length; Tick(); }
            if (!nav.Ok || pageT < .25f) return;
            var c = LoadCareer(); var tool = (CareerTool)gearPick; int tier = c.Owned(tool) + 1; var offer = Career.Offer(tool, tier);
            if (offer.Level == 0) Say("That's as good as they make them.");
            else if (c.Level < offer.Level) Say("You need to be level " + offer.Level + " for that one.");
            else if (!c.Buy(tool, tier)) Say("You're $" + (offer.Price - c.Cash) + " short.");
            else { PlayerPrefs.SetString("career", c.Save()); PlayerPrefs.Save(); career = c; money = Bank(c); Say(ToolNames[gearPick] + " upgraded."); Art.Play("latch", Vector3.zero, .8f, 4, 1, true); return; }
            Tick();
        }
        void Say(string what) { shopSaid = what; shopSaidAt = Time.unscaledTime; }

        void DrawShop()
        {
            Sheet(120, 1680, "Gear shelf"); var c = Books;
            Ui.Text("$" + money + "      level " + c.Level + "      " + c.Xp + " experience      " + c.Contracts + " contracts", 170, 240, 1100, 30, Ui.Bone);
            for (int i = 0; i < ToolNames.Length; i++)
            {
                var tool = (CareerTool)i; int tier = c.Owned(tool); var now = Career.Offer(tool, tier); var next = Career.Offer(tool, tier + 1); float y = 300 + i * 56;
                if (i == gearPick) Ui.Box(156, y - 8, 1190, 50, Ui.Faint);
                Ui.Text(ToolNames[i], 170, y, 260, 30, Ui.Bone); Ui.Text("tier " + tier, 430, y + 3, 90, 26, Ui.Dim);
                Ui.Text(now.Stat + " " + now.Value.ToString("0.#"), 540, y + 3, 360, 24, Ui.Dim);
                bool can = next.Level > 0 && c.CanBuy(tool, tier + 1);
                Ui.Text(next.Level == 0 ? "top tier" : next.Value.ToString("0.#") + " for $" + next.Price + (c.Level < next.Level ? ", level " + next.Level : ""), 940, y + 3, 400, 24, can ? Ui.Green : Ui.Dim);
            }
            Ui.Text("Earned", 1420, 300, 320, 30, Ui.Dim); float ay = 350;
            foreach (var (award, name, how) in Awards)
            {
                bool has = c.Has(award); Ui.Text(name, 1420, ay, 370, 28, has ? Ui.Green : Ui.Faint); Ui.Text(how, 1420, ay + 34, 370, 26, Ui.Dim); ay += 92;
            }
            if (Time.unscaledTime - shopSaidAt < 3) Ui.Text(shopSaid, 170, 880, 900, 30, Ui.Bone);
            Ui.Text("The van carries the best of each tool anyone on the crew owns.", 170, 930, 1100, 24, Ui.Dim);
            Ui.Hints(130, Ui.HintLine, ("A", "Buy"), ("B", "Back"));
        }
    }
}
