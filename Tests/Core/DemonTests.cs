using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class DemonTests
{
    static House Farm()
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        return JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true });
    }
    const float Step = .05f;

    static Senses Crew(House h, params P[] at)
    {
        var s = new Senses();
        for (int i = 0; i < at.Length; i++) s.Souls.Add(new Soul { Id = i, At = at[i], Inside = true });
        return s;
    }
    static DemonNight Out(House h, Senses s, int seed)
    {
        var night = new DemonNight(h, seed); night.Rite.Begin(RiteCause.Ritual);
        for (int i = 0; i < 20000 && night.Brain == null; i++) night.Tick(Step, s);
        return night;
    }
    static void Look(Soul q, P to) => q.Yaw = (float)(Math.Atan2(to.x - q.At.x, to.z - q.At.z) * 180 / Math.PI);
    static List<DemonEvent> Run_(DemonNight night, Senses s, float time, ICollection<int> cross = null, ICollection<int> kneel = null, Func<bool> until = null)
    {
        var all = new List<DemonEvent>();
        for (float t = 0; t < time; t += Step)
        {
            night.Tick(Step, s, cross, kneel);
            if (night.Brain != null) { all.AddRange(night.Brain.Events); night.Brain.Events.Clear(); }
            if (until != null && until()) break;
        }
        return all;
    }

    public static void Run(Action<bool, string> ok)
    {
        var h = Farm(); var circle = new P(h.ritualX, h.ritualZ); var gap = Rite.Gap(h); var nav = new NavGrid(h);
        ok(nav.Walkable(nav.Nearest(gap)) && P.Dist(nav.Nearest(gap), gap) < .3f, "there is room to kneel at the gap");
        ok(h.RoomAt(gap.x, gap.z)?.name == "Cellar", "the gap is in the cellar");

        // ---------- the rite ----------
        var r = new Rite();
        for (int i = 0; i < 100000; i++) r.Tick(.1f);
        ok(r.Phase == RitePhase.Quiet && Rite.Heat(r.Phase, r.T) == 0, "never by accident");
        ok(!r.Quench(), "nothing to quench yet");
        ok(r.Begin(RiteCause.Board) && !r.Begin(RiteCause.Ritual), "called once");
        var seen = new List<RitePhase> { r.Phase }; float took = 0, heat = 0; bool rising = true;
        while (r.Phase != RitePhase.Loose && took < 200)
        {
            took += Step; if (r.Tick(Step)) seen.Add(r.Phase);
            var now = Rite.Heat(r.Phase, r.T); rising &= now >= heat - .001f; heat = now;
        }
        ok(string.Join(",", seen) == "Stirring,Boiling,Rupture,Crawling,Loose", "warnings come before it: " + string.Join(",", seen));
        ok(took > 50 && took < 65 && rising, "a minute of warnings, getting hotter: " + took);
        ok(!r.Quench(), "too late for holy water on the chalk");
        ok(Rite.Degrees(1, 1) > Rite.Degrees(1, 5) && Rite.Degrees(1, 5) > Rite.Degrees(1, 15) && Rite.Degrees(1, 1) > 35 && Rite.Degrees(0, 1) == 0, "hotter near the circle");
        ok(Rite.Degrees(Rite.Heat(RitePhase.Stirring, 2), 2) > 3, "the first sign is warm enough to read");
        ok(Rite.Openness(RitePhase.Boiling, 19) == 0 && Rite.Openness(RitePhase.Rupture, 1) > 0 && Rite.Openness(RitePhase.Loose, 100) == 1 && Rite.Openness(RitePhase.Closed, 3) == 0, "the hole opens and shuts");
        var q2 = new Rite(); q2.Begin(RiteCause.Ritual); q2.Tick(5);
        ok(q2.Quench() && q2.Phase == RitePhase.Quiet && q2.End == RiteEnd.Quenched && q2.Begin(RiteCause.Ritual), "quenched, and it can be called again");

        // ---------- it always leaves ----------
        int leftAlone = 0, hiddenDeaths = 0, openDeaths = 0, nights = 12; float longest = 0, fastest = 0; bool walls = false;
        for (int seed = 0; seed < nights; seed++)
        {
            var rnd = new Random(seed); var s = Crew(h, new P(7, 2), new P(7, 5), new P(9, 20), new P(3, 9));
            var night = Out(h, s, seed); var b = night.Brain; int kills = 0; float t = 0; var path = new List<P>[4]; var at = new int[4];
            for (; t < 400 && night.Rite.Phase != RitePhase.Closed; t += .1f)
            {
                for (int i = 0; i < 4; i++)
                {
                    var me = s.Souls[i]; if (!me.Alive) continue; me.Noise = rnd.Next(100) < 5 ? .6f : .04f;
                    if (path[i] == null || at[i] >= path[i].Count) { var room = h.rooms[rnd.Next(h.rooms.Length)]; path[i] = nav.Path(me.At, new P(room.CX, room.CZ)); at[i] = 0; }
                    else if (rnd.Next(100) < 70) me.At = path[i][at[i]++];
                }
                var was = b.Pos; night.Tick(.1f, s); fastest = Math.Max(fastest, P.Dist(was, b.Pos) / .1f); if (!b.Nav.Walkable(b.Pos) && b.State != DemonState.Gone) walls = true;
                foreach (var e in b.Events) if (e.Act == DemonAct.Kill) kills++; b.Events.Clear();
            }
            ok(night.Rite.Phase == RitePhase.Closed && (night.Rite.End == RiteEnd.Sated || night.Rite.End == RiteEnd.Tired), $"seed {seed}: it goes back ({night.Rite.Phase}, {night.Rite.End})");
            ok(kills <= 2, $"seed {seed}: takes at most two of four, took {kills}");
            if (kills == 0) leftAlone++; openDeaths += kills; longest = Math.Max(longest, t);
            ok(!night.Rite.Begin(RiteCause.Ritual), "once a job");
        }
        ok(openDeaths >= nights / 2, $"wandering about in front of it is deadly: {openDeaths} in {nights}");
        ok(longest < Rite.Lasts + 40, "gone within a few minutes: " + longest);
        ok(fastest <= 3.06f, "never outruns a sprinting player: " + fastest);
        ok(!walls, "never walks through walls or over the hole");

        // silence in a hiding place is still safe
        var spot = GhostBrain.HideSpots(h)[0];
        for (int seed = 0; seed < 25; seed++)
        {
            var s = Crew(h, spot.At); s.Souls[0].Hidden = true; s.Souls[0].Noise = .03f; var night = Out(h, s, seed);
            var ev = Run_(night, s, 240, until: () => night.Rite.Phase == RitePhase.Closed);
            hiddenDeaths += ev.Count(e => e.Act == DemonAct.Kill);
        }
        ok(hiddenDeaths == 0, "hidden and silent lives: " + hiddenDeaths);
        int heard = 0;
        for (int seed = 0; seed < 25; seed++)
        {
            var s = Crew(h, spot.At); s.Souls[0].Hidden = true; s.Souls[0].Noise = .6f; var night = Out(h, s, seed);
            var ev = Run_(night, s, 240, until: () => night.Rite.Phase == RitePhase.Closed);
            heard += ev.Count(e => e.Act == DemonAct.Kill);
        }
        ok(heard >= 20, "talking in there is not: " + heard);

        // ---------- sending it back ----------
        // Two of them in the cellar. One throws, one holds the cross, and whoever is free closes the chalk.
        P stand = new P(5, 17), other = new P(9.5f, 17);
        DemonNight Caught(out Senses s, int players, int seed)
        {
            s = players == 1 ? Crew(h, stand) : Crew(h, stand, other); var night = Out(h, s, seed);
            var b = night.Brain; Look(s.Souls[0], b.Pos);
            Run_(night, s, .2f);
            return night;
        }
        {
            var night = Caught(out var s, 2, 3); var b = night.Brain; Look(s.Souls[0], b.Pos);
            var raised = new HashSet<int> { 0 };
            var ev = Run_(night, s, .4f, raised);
            ok(night.Rite.Phase == RitePhase.Loose && b.State != DemonState.Held, "a cross alone does not hold it");
            Look(s.Souls[0], b.Pos); ok(b.Splash(s.Souls[0], s), "holy water lands"); ok(b.State == DemonState.Staggered && b.Weak > 15, "and it staggers");
            Look(s.Souls[0], b.Pos); ev = Run_(night, s, .2f, raised);
            ok(night.Rite.Phase == RitePhase.Bound && b.State == DemonState.Held && ev.Any(e => e.Act == DemonAct.Held), "then the cross holds it");
            var held = b.Pos; s.Souls[1].At = gap; Look(s.Souls[0], b.Pos);
            ev = Run_(night, s, 6, raised, new HashSet<int> { 1 }, () => night.Rite.Phase == RitePhase.Banishing);
            ok(P.Dist(held, b.Pos) < .01f, "held still");
            ok(night.Rite.Phase == RitePhase.Banishing && night.Rite.End == RiteEnd.Banished && ev.Any(e => e.Act == DemonAct.Banished), "closing the circle sends it back");
            Run_(night, s, Rite.DragTime + 1); ok(night.Rite.Phase == RitePhase.Closed && s.Souls.All(q => q.Alive), "and everyone lives");
        }
        {
            var night = Caught(out var s, 2, 4); var b = night.Brain; Look(s.Souls[0], b.Pos); b.Splash(s.Souls[0], s); var raised = new HashSet<int> { 0 }; Run_(night, s, .2f, raised);
            ok(b.State == DemonState.Held, "caught");
            var ev = Run_(night, s, Linger(), new HashSet<int>(), null, () => b.State != DemonState.Held);
            ok(b.State != DemonState.Held && ev.Any(e => e.Act == DemonAct.Broke) && night.Rite.Phase == RitePhase.Loose, "lower the cross and it breaks free");
        }
        {
            var night = Caught(out var s, 2, 5); var b = night.Brain; Look(s.Souls[0], b.Pos); b.Splash(s.Souls[0], s); var raised = new HashSet<int> { 0 }; Run_(night, s, .2f, raised);
            float t = 0; bool burned = false;
            for (; t < 30 && !burned; t += Step) { night.Tick(Step, s, raised); burned = b.Events.Any(e => e.Act == DemonAct.CrossBurns); b.Events.Clear(); }
            ok(burned && t > 10 && t < 14, "the cross gets too hot to hold: " + t);
            ok(b.IronHeat(0) > .9f, "and shows it");
        }
        {
            var night = Caught(out var s, 1, 6); var b = night.Brain; Look(s.Souls[0], b.Pos); b.Splash(s.Souls[0], s); var raised = new HashSet<int> { 0 }; Run_(night, s, .2f, raised);
            ok(b.State == DemonState.Held, "caught alone");
            var none = new HashSet<int>(); Run_(night, s, 3, none); s.Souls[0].At = gap;
            Run_(night, s, 6, none, new HashSet<int> { 0 }, () => night.Rite.Phase == RitePhase.Banishing);
            ok(night.Rite.End == RiteEnd.Banished, "one brave person can do it alone");
        }
        {
            // Held a long way from the hole, closing does nothing: lead it home first.
            var s = Crew(h, stand, other); var night = Out(h, s, 7); var b = night.Brain;
            b.Pos = b.Nav.Nearest(new P(7, 3)); s.Souls[0].At = new P(7, 6); Look(s.Souls[0], b.Pos); ok(b.Splash(s.Souls[0], s), "splash upstairs"); var raised = new HashSet<int> { 0 }; Run_(night, s, .2f, raised);
            ok(b.State == DemonState.Held && !b.NearCircle, "held upstairs");
            s.Souls[1].At = gap; Run_(night, s, 6, raised, new HashSet<int> { 1 });
            ok(night.Rite.Phase == RitePhase.Bound, "too far from its circle to be pulled back");
        }
        {
            // The ghost of the house breaks off its own hunt and is not heard from while the worse thing is coming.
            var ghost = new GhostBrain(h, new NavGrid(h), Rules.All[1], 3); var s = Crew(h, new P(9.3f, 4.15f)); s.Souls[0].Sanity = 5;
            ghost.Obey(new CurseEvent((CursedItem)0, s.Souls[0], 0, CurseEffect.StartHunt, 3), new P(0, 0), s);
            ok(!ghost.Calm, "it was about to hunt");
            ghost.Cower(Step, s); var at = ghost.Pos; ghost.Events.Clear(); bool quiet = ghost.Calm;   // breaking off sends it home to its own room
            for (float t = 0; t < 200; t += Step) { ghost.Cower(Step, s); quiet &= ghost.Calm && ghost.Moving == 0 && ghost.Events.Count == 0; ghost.Events.Clear(); }
            ok(quiet && s.Souls[0].Alive && P.Dist(at, ghost.Pos) < .01f, "cowering, it keeps still and quiet");
        }
        // ---------- calling it ----------
        ok(Summoning.HasCircle(h) && !Summoning.HasCircle(null), "the farmhouse has a circle");
        ok(Summoning.Calls("Ashmaw") && Summoning.Calls("come up, ashmaw!") && Summoning.Calls(Summoning.CallRow) && !Summoning.Calls("is anyone here") && !Summoning.Calls("what is below") && !Summoning.Calls(null), "only its name, or the row that says so, calls it");
        ok(Summoning.CanCall(h, gap, true) && !Summoning.CanCall(h, gap, false) && !Summoning.CanCall(h, new P(circle.x + 4, circle.z), true), "it has to be said down there, by the circle");
        ok(Summoning.CandleCounts(h, new P(circle.x + 1.6f, circle.z), true, true, true) && !Summoning.CandleCounts(h, circle, true, false, true) && !Summoning.CandleCounts(h, circle, true, true, false) && !Summoning.CandleCounts(h, circle, false, true, true) && !Summoning.CandleCounts(h, new P(circle.x + 2.5f, circle.z), true, true, true), "candles count lit, standing and on the chalk");
        ok(Summoning.Kneels(h, gap, true, true) && !Summoning.Kneels(h, gap, true, false) && !Summoning.Kneels(h, circle, true, true), "kneeling is crouching in the gap");
        foreach (var at in new[] { circle, new P(circle.x + .5f, circle.z - .3f), gap }) ok(P.Dist(Summoning.Rim(h, at), circle) >= Rite.HoleRadius + .19f, "nothing is left over the hole");
        ok(P.Dist(Summoning.Rim(h, gap), gap) < .001f, "what is clear of the hole stays put");
        var sight = new DemonSight { X = 1.5f, Z = -2, Yaw = 90, Moving = 2.85f, T = 12.5f, Closed = 3, Phase = RitePhase.Bound, State = DemonState.Held, Holder = 2, Chasing = -1 };
        var wire = sight.Write();
        ok(DemonSight.Read(wire, out var back) && back.Equals(sight), "what it is doing survives the wire");
        ok(!DemonSight.Read(wire.Take(20).ToArray(), out _) && !DemonSight.Read(null, out _), "half a packet is ignored");
        var bad = (byte[])wire.Clone(); bad[25] = 200; ok(!DemonSight.Read(bad, out _), "so is nonsense");
    }
    static float Linger() => DemonBrain.Linger + .5f;
}
