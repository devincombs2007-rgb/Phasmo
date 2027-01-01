// The small lights: what the gear throws, that everyone sees it, and that it goes out with the thing.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static void Glows()
        {
            MakeHost("Ana"); Join("Ben"); var ben = Crew[1];
            Drive(0, 4211); var spot = RoomSpot(0);
            Light Spill(Box b, int id) { Switch(b); return M.Items[id].View.Spill; }
            bool Lit(Box b, int id) { var l = Spill(b, id); return l != null && l.enabled && l.intensity > 0; }

            foreach (var kind in new[] { Gear.Emf, Gear.Thermometer, Gear.Radio, Gear.Camcorder, Gear.Uv })
            {
                var i = Find(kind, x => x.Holder < 0); if (i == null) { Fail("no " + kind + " in the truck"); continue; }
                Check(!Lit(Host, i.Id) && !Lit(ben, i.Id), "the " + kind + " glows before anyone switched it on");
                Check(Take(ben, i.Id), "couldn't take the " + kind); Run(.3f); Check(Equip(ben, i.Id), "couldn't hold the " + kind); Teleport(ben, spot); RT(ben); Run(.4f);
                Check(ItemOn(Host, i.Id).On, kind + " didn't switch on");
                Check(Lit(Host, i.Id), "the host sees no light from the joiner's " + kind);
                // Your own viewfinder, in night vision, is the one light you don't get.
                if (kind == Gear.Camcorder) Check(!Lit(ben, i.Id), "your own viewfinder is lighting your night vision"); else Check(Lit(ben, i.Id), "the joiner's " + kind + " throws no light on their own screen");
                var l = Spill(Host, i.Id); Check(l.shadows == LightShadows.None, "a screen is paying for shadows"); Check(l.range <= 2.5f, kind + " lights too far: " + l.range);
                if (kind == Gear.Uv) Check(l.color.b > l.color.g * 2, "the UV light isn't purple");
                RT(ben); Run(.4f); Check(!ItemOn(Host, i.Id).On, kind + " didn't switch off");
                Check(!Lit(Host, i.Id) && !Lit(ben, i.Id), "the " + kind + " still glows after being switched off");
                Y(ben); Run(.6f);
            }
        }
    }
}
