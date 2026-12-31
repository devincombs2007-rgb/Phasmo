// The five keepsakes: each roll of each one, used by a joiner, and what every console then sees.
using System; using System.Collections.Generic; using System.Linq;
using Phasmo; using Phasmo.Core; using UnityEngine;
namespace Harness
{
    public static partial class Rig
    {
        static void Keeps()
        {
            foreach (CursedItem item in Enum.GetValues(typeof(CursedItem)))
            {
                var rule = Cursed.Rule(item);
                OneKeep(item, rule.Gift.Effect, 0);
                OneKeep(item, rule.Twist.Effect, rule.Gift.Percent);
                OneKeep(item, CurseEffect.StartHunt, rule.Gift.Percent + rule.Twist.Percent);
            }
        }

        static void OneKeep(CursedItem item, CurseEffect want, int roll)
        {
            Stage = "keepsake: " + item + " / " + want;
            Reset(); Crew.Clear(); MakeHost("Ana"); Join("Ben"); Join("Cat"); var ana = Crew[0]; var ben = Crew[1]; var cat = Crew[2];
            int seed = Enumerable.Range(300, 2000).First(s => JobSetup.Keepsakes(s).Any(k => k.Item == item)); Drive(0, seed);
            Switch(Host); Set(M, "curios", new Cursed(new System.Random(Enumerable.Range(0, 5000).First(k => new System.Random(k).Next(100) == roll))));
            var it = Find(Gear.Plumb + (int)item); if (it == null) { Fail("the keepsake isn't in the house"); return; }
            int id = it.Id; if (!Take(ben, id)) { Fail("Ben couldn't pick it up"); return; }
            Run(.3f); Equip(ben, id);
            Switch(Host); var house = World.I.House; int lair = Array.IndexOf(house.rooms, M.Brain.Lair);
            var far = Enumerable.Range(0, house.rooms.Length).OrderByDescending(r => Vector2.Distance(new Vector2(house.rooms[r].CX, house.rooms[r].CZ), new Vector2(house.rooms[lair].CX, house.rooms[lair].CZ))).First();

            // out of the house it stays asleep
            Teleport(ben, World.I.VanSpot); Run(.3f); RT(ben); Run(.4f); Check(!ItemOn(Host, id).Spent, "it woke up outside the house"); Switch(ben); Check((Get<string>(App, "toast") ?? "").Contains("inside"), "no word why it wouldn't wake");

            // lights, for the one that puts them out
            var lighter = Find(Gear.Lighter, x => x.Holder < 0); var candle = Find(Gear.Candle, x => x.Holder < 0); var uv = Find(Gear.Uv, x => x.Holder < 0);
            if (want == CurseEffect.SmotherLights)
            {
                Check(Take(cat, lighter.Id) && Take(cat, candle.Id) && Take(cat, uv.Id), "Cat couldn't gather the lights"); Teleport(cat, RoomSpot(far));
                Equip(cat, lighter.Id); RT(cat); Equip(cat, candle.Id); RT(cat); Run(.4f); Check(ItemOn(Host, lighter.Id).On && ItemOn(Host, candle.Id).On, "the lights didn't light");
            }

            var spot = RoomSpot(far); Teleport(ben, spot + new Vector3(0, 0, -1f)); LookAt(ben, spot);
            Switch(Host); PutGhost(RoomSpot(lair)); Run(.6f); Switch(Host);
            float before = M.Mates[IdOf(ben)].Sanity; Switch(ben); float mine = M.Me.Sanity;
            RT(ben); Run(.4f);
            Check(ItemOn(Host, id).Spent, "using it did nothing"); if (!ItemOn(Host, id).Spent) return;
            foreach (var b in Crew) { Switch(b); Check(M.Cursing(want), b.Name + " doesn't know what it did"); Check(!string.IsNullOrEmpty(Get<string>(App, "toast")), b.Name + " was told nothing"); Check(M.Items[id].Spent && M.Items[id].Holder < 0, b.Name + " still has it unused"); }
            Switch(ben); Check(M.Me.Sanity <= mine - Cursed.Rule(item).Cost + 1.5f, "no price taken: " + mine + " to " + M.Me.Sanity);
            if (want != CurseEffect.StartHunt) Check(!Take(cat, id), "a used keepsake could be picked up again");

            float Away(Vector3 from) => Vector2.Distance(new Vector2(Ghost3.x, Ghost3.z), new Vector2(from.x, from.z));
            switch (want)
            {
                case CurseEffect.PointToLair:
                {
                    Switch(ben); Check(M.Pulled, "Ben's hand isn't pulled"); var show = UnityEngine.Object.FindObjectsByType<CurioShow>().FirstOrDefault(); var line = show == null ? null : Get<Transform>(show, "pivot"); Check(line != null && line.gameObject.activeSelf, "no line in Ben's hand");
                    Switch(cat); Check(!M.Pulled, "Cat's hand is pulled too");
                    // the one that moves house: the line has to follow it on a joiner's console as well
                    Switch(Host); var moved = house.rooms[far]; M.Brain.MoveLair(World.I.House.rooms[far]); Run(.6f); Switch(ben); Check(M.Known.Lair.name == moved.name, "the line still pulls to the old room: " + M.Known.Lair.name + " not " + moved.name);
                    break;
                }
                case CurseEffect.FollowUser:
                {
                    float d0 = Away(spot); for (int n = 0; n < 24; n++) Run(.5f); Check(Away(spot) < d0 - 1f, "it didn't come after Ben: " + d0 + " to " + Away(spot));
                    break;
                }
                case CurseEffect.AshTrail:
                {
                    Switch(Host); M.Brain.MoveLair(house.rooms[far]);
                    for (int n = 0; n < 30; n++) { PutGhost(spot + new Vector3((n % 6 - 3) * .8f, 0, 0)); Run(.5f); }
                    foreach (var b in Crew) { Switch(b); var show = UnityEngine.Object.FindObjectsByType<CurioShow>().FirstOrDefault(); Check(show != null && Get<Queue<GameObject>>(show, "steps").Count > 0, b.Name + " sees no steps in the ash"); }
                    break;
                }
                case CurseEffect.SmotherLights:
                {
                    Run(.5f);
                    foreach (var b in Crew) { Switch(b); Check(!P.Torch.enabled, b.Name + "'s flashlight stayed lit"); Check(!M.Items[lighter.Id].On && !M.Items[candle.Id].On, b.Name + " sees a flame still burning"); }
                    foreach (var m in new[] { cat, ana }) { var seen = Seen(ben, m); Switch(ben); Check(seen != null && !Get<Light>(seen.View, "torch").enabled, "Ben still sees " + m.Name + "'s beam"); }
                    Equip(cat, lighter.Id); RT(cat); Run(.3f); Check(!ItemOn(Host, lighter.Id).On, "a flame caught while smothered"); Switch(cat); Check((Get<string>(App, "toast") ?? "").Contains("catch"), "no word why it won't light");
                    Run(Cursed.Rule(item).Twist.Seconds); Switch(cat); Check(P.Torch.enabled, "the flashlight never came back"); RT(cat); Run(.3f); Check(ItemOn(Host, lighter.Id).On, "the lighter never came back");
                    break;
                }
                case CurseEffect.CallToSpot:
                {
                    var at = ItemOn(Host, id).Pos; for (int n = 0; n < 30; n++) Run(.5f); Check(Away(at) < 1f, "it didn't come to the spike: " + Away(at));
                    break;
                }
                case CurseEffect.SendHome:
                {
                    var home = RoomSpot(lair); Switch(Host); M.Brain.Pos = M.Brain.Nav.Nearest(new P(spot.x, spot.z)); for (int n = 0; n < 40; n++) Run(.5f);
                    Switch(Host); var l = M.Brain.Lair; Check(M.Brain.Pos.x >= l.x0 - .1f && M.Brain.Pos.x <= l.x1 + .1f && M.Brain.Pos.z >= l.z0 - .1f && M.Brain.Pos.z <= l.z1 + .1f, "it didn't go back where it came from: " + Away(home));
                    break;
                }
                case CurseEffect.HoldSanity: case CurseEffect.DoubleDrain:
                {
                    foreach (var l in World.I.Lights) l.On = false;
                    Switch(cat); float a = M.Me.Sanity; Teleport(cat, RoomSpot(far)); Run(20f); Switch(cat); float lost = a - M.Me.Sanity;
                    if (want == CurseEffect.HoldSanity) Check(lost < .2f, "nerves still drained: " + lost);
                    else { Switch(Host); Set(M.Brain, "drainDoubled", 0f); Switch(cat); a = M.Me.Sanity; Run(20f); Switch(cat); float usual = a - M.Me.Sanity; Check(lost > usual * 1.6f && usual > 0, "drain wasn't doubled: " + lost + " against " + usual); }
                    break;
                }
                case CurseEffect.HushCrew: Switch(Host); Check(M.Brain.Hushed, "it can still hear"); break;
                case CurseEffect.StartHunt:
                {
                    Run(2f); foreach (var b in Crew) { Switch(b); Check(M.Hunting, b.Name + " doesn't know it's hunting"); }
                    break;
                }
            }
            if (want != CurseEffect.StartHunt) Agree("after the " + item);
            var problems = Boxes.SelectMany(b => b.Sim.Problems).ToList(); if (problems.Count > 0) Fail(problems[0]);
        }
    }
}
