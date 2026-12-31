using System.Collections.Generic;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>What the HUD says about the gear: readable from the sofa, and nothing made new every frame.</summary>
    public partial class App
    {
        readonly List<Item> pockets = new List<Item>();
        List<Item> Pockets() { pockets.Clear(); foreach (var i in match.Items) if (i.Holder == match.MeId) pockets.Add(i); return pockets; }

        /// <summary>The number or word on the tool in your hand, in type you can read across a room.</summary>
        void Reading(Item held)
        {
            var v = held.View; if (!v || v.Readout == null || held.Kind != Gear.Emf && held.Kind != Gear.Thermometer && held.Kind != Gear.Radio) return;
            float w = Ui.Width(v.Readout, 52) + 44; Ui.Box(1806 - w, 796, w, 70, new Color(0, 0, 0, .62f));
            Ui.Text(v.Readout, 1828 - w, 831, w, 52, !v.Alarm ? Ui.Bone : held.Kind == Gear.Thermometer ? new Color(.55f, .82f, 1) : Ui.Red, null, TextAnchor.MiddleLeft);
        }

        /// <summary>A candle standing somewhere takes a second button.</summary>
        void CandleHint(Player p)
        {
            var i = p.AimItem; if (i == null || i.Holder >= 0 || i.Kind != Gear.Candle || p.Held >= 0 && (p.Held >= match.Items.Count || match.Items[p.Held].Kind != Gear.Lighter)) return;
            string what = i.On ? "Put it out" : "Light it"; float x = 960 - (Ui.Width(what, 26) + 50) / 2; Ui.Glyph("RT", x, 678); Ui.Text(what, x + 50, 679, 300, 26, Ui.Dim, null, TextAnchor.MiddleLeft);
        }
    }
}
