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

        // The faked bounce: off what the torch lands on, off lit floors, in at the windows, and shadows rationed among flames.
        static void Bounced()
        {
            MakeHost("Ana"); Join("Ben"); var ben = Crew[1]; Drive(0, 4211);
            Switch(Host); var house = World.I.House; var fake = World.I.GetComponent<FakeLight>(); Check(fake != null, "no faked light"); if (fake == null) return;
            var hall = RoomSpot(0); Teleport(Host, hall); LookAt(Host, hall + new Vector3(3, 1.2f, 0)); Run(1f); Switch(Host);
            var mine = P.Torch.GetComponent<TorchBounce>(); Check(mine != null && mine.Back.enabled && mine.Back.intensity > 0, "my torch throws nothing back off the wall");
            if (mine != null) { Check(mine.Back.shadows == LightShadows.None, "the bounce is paying for shadows"); Check(mine.Back.range <= 3, "the bounce reaches too far"); Check(mine.Back.intensity < P.Torch.intensity * .05f, "the bounce is a floodlight: " + mine.Back.intensity); }
            // A friend's torch bounces on my screen too.
            Teleport(ben, hall + new Vector3(0, 0, .6f)); LookAt(ben, hall + new Vector3(-3, 1.2f, .6f)); Run(1f); Switch(Host);
            var others = UnityEngine.Object.FindObjectsByType<TorchBounce>().Where(t => t != mine).ToList(); Check(others.Count == 1 && others[0].Back.enabled, "a friend's torch throws nothing back");
            // Off means off.
            Switch(Host); P.TorchOn = false; Run(1f); Switch(Host); Check(!mine.Back.enabled, "the bounce stayed after the torch went out"); P.TorchOn = true;

            // Lamps: one fill each, on with the lamp and off with it.
            var fills = fake.Fills.ToList(); Check(fills.Count == World.I.Lights.Count, "a fill for every lamp");
            var lamp = World.I.Lights.First(l => !l.Room.below); int n = World.I.Lights.IndexOf(lamp); Teleport(Host, new Vector3(lamp.Room.CX, 0, lamp.Room.CZ));
            lamp.On = true; World.I.Power = true; Run(1f); Switch(Host); Check(fills[n].enabled && fills[n].intensity > 0, "a lit lamp sends nothing back up"); Check(fills[n].intensity < lamp.Lamp.intensity * .2f, "the fill outshines the lamp");
            lamp.On = false; Run(1f); Switch(Host); Check(!fills[n].enabled, "the fill stayed on with the lamp off");
            // The moon gets in at the windows of a dark room, faintly.
            var moonlit = fake.Moonlit.ToList(); Check(moonlit.Count >= 4, "no windows found: " + moonlit.Count); Check(moonlit.All(l => house.RoomAt(l.transform.position.x, l.transform.position.z) != null), "a window fill is outside the house");
            foreach (var l in World.I.Lights) l.On = false; var first = moonlit[0].transform.position; Teleport(Host, new Vector3(first.x, 0, first.z)); Run(.5f); Switch(Host); Check(moonlit[0].enabled, "no moonlight at the window"); Check(moonlit[0].intensity < .2f, "moonlight too bright");

            // Three candles and a lighter, all burning close by: two cast shadows, the rest keep short.
            var burning = M.Items.Where(i => i.Kind == Gear.Candle || i.Kind == Gear.Lighter).Take(4).ToList(); Check(burning.Count >= 3, "not enough flames in the truck to try");
            for (int k = 0; k < burning.Count; k++) { burning[k].On = true; burning[k].Pos = hall + new Vector3(.4f * k, 0, .5f); burning[k].View.Changed(0, false); }
            Teleport(Host, hall); Run(1f); Switch(Host);
            var flames = burning.Select(i => i.View.Flame).ToList(); Check(flames.All(l => l.enabled), "a flame went out");
            Check(flames.Count(l => l.shadows != LightShadows.None) == LightBook.FlameShadows, "flames with shadows: " + flames.Count(l => l.shadows != LightShadows.None));
            Check(flames.Where(l => l.shadows == LightShadows.None).All(l => l.range <= 2.81f), "a flame without shadows reaches through walls");
        }

        // Both maps: the wall is there, sight goes through it, and not even the dead drift past.
        static void Edges()
        {
            foreach (int map in new[] { 0, 1 })
            {
                Reset(); Crew.Clear(); MakeHost("Ana"); Join("Ben"); var ben = Crew[1]; Drive(0, 4211, map: map);
                foreach (var b in Crew)
                {
                    Switch(b); var house = World.I.House; var e = house.bounds;
                    var walls = UnityEngine.Object.FindObjectsByType<BoxCollider>().Where(c => c.gameObject.name == "edge").ToList();
                    Check(walls.Count == 4 && walls.All(c => c.gameObject.layer == World.EdgeLayer), b.Name + " map " + map + ": the wall round the map: " + walls.Count);
                    foreach (var n in house.Farm ? new[] { "farm_horizon", "farm_fence" } : new[] { "ward_horizon", "ward_fence" }) Check(World.I.transform.Find(n) != null, b.Name + " has no " + n);
                    // a look or a torch beam from inside goes straight out
                    var from = new Vector3((e.x0 + e.x1) / 2, 1.5f, e.z0 + 1); Check(!Physics.Raycast(from, Vector3.back, out _, 3, 1 << World.SolidLayer | 1 << World.UsableLayer), "the edge blocks sight");
                }
                Switch(ben); var h = World.I.House; Call(P, "Die"); Run(.3f); Switch(ben); P.transform.position = new Vector3(h.bounds.x1 + 20, 0, h.bounds.z0 - 20); Run(.3f); Switch(ben);
                var at = P.transform.position; Check(at.x <= h.bounds.x1 && at.z >= h.bounds.z0, "a spirit drifted off the map: " + at.x + ", " + at.z);
            }
        }
    }
}
