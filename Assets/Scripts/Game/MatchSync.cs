using System;
using System.Collections.Generic;
using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>Who is in the job: joining late, dropping out, and coming back.</summary>
    public partial class Match
    {
        readonly HashSet<int> ready = new HashSet<int>(), inJob = new HashSet<int>(); readonly List<P> saltMarks = new List<P>(); int jobSeed; float readyT = .25f;
        // What a player had when their connection went, so dropping out is no way to get your nerves (or your life) back.
        readonly Dictionary<string, (bool alive, float sanity, int guess)> gone = new Dictionary<string, (bool, float, int)>();

        void Unhook() { if (Net != null) { Net.Got -= Got; Net.Joined -= Joined; Net.Left -= LeftGame; Net.Error -= NetError; } }
        /// <summary>A newer match has taken over the connection. This one is only waiting to be destroyed.</summary>
        void Detach() { Unhook(); Running = false; enabled = false; }
        void NetError(Exception e) => Debug.LogException(e);

        public void Begin(int difficulty)
        {
            if (!Hosting || Running) return; jobSeed = NextSeed > 0 ? NextSeed : UnityEngine.Random.Range(1, int.MaxValue); NextSeed = 0; var start = new Fx { K = Msg.Start, A = jobSeed, B = difficulty, Y = NextMap, S = CrewKit() }; NextMap = 0;
            inJob.Clear(); inJob.Add(MeId); if (Net != null) foreach (var id in Mates.Keys) if (ready.Contains(id)) { inJob.Add(id); Net.Send(Pack(start), true, id); }
            Apply(start);                               // anyone not ready yet is caught up the moment they are
            if (BoardSeed != 0) Emit(ContractFx());
        }

        /// <summary>A client says it is sitting in the lobby until the host answers with a job. Repeated once a second, so nothing depends on timing.</summary>
        void SayReady()
        {
            if (Hosting || Running || Over || !Net.Connected || (readyT -= Time.unscaledDeltaTime) > 0) return; readyT = 1; Do(new Fx { K = Msg.Ready, S = JobSetup.PackKit(MyKit()) });
        }
        void ClientReady(int id)
        {
            if (!Hosting || id == MeId) return; if (!Running) { ready.Add(id); return; }
            if (!Over && inJob.Add(id)) { if (kits.TryGetValue(id, out var theirs)) Upgrade(theirs); CatchUp(id); }
        }

        /// <summary>Everything that has happened so far, for one player walking in halfway through.</summary>
        void CatchUp(int to)
        {
            var w = World.I; void Tell(Fx f) => Net.Send(Pack(f), true, to);
            Fx Seen(Act a, P at, string word = null) => new Fx { K = Msg.Ghost, A = (int)a, B = -1, X = at.x, Y = -1, Z = at.z, W = 1, S = word };
            Tell(new Fx { K = Msg.Start, A = jobSeed, B = Difficulty, X = Clock, Y = MapId, S = JobSetup.PackKit(kit) });
            Tell(new Fx { K = Msg.Power, A = w.Power ? 1 : 0, W = 1 });
            for (int i = 0; i < w.Doors.Count; i++) if (!w.Doors[i].Def.arch && w.Doors[i].Open > .01f) Tell(new Fx { K = Msg.DoorSet, A = i, X = w.Doors[i].Open, W = 1 });
            for (int i = 0; i < w.Lights.Count; i++) if (w.Lights[i].On) Tell(new Fx { K = Msg.LightSet, A = i, B = 1, W = 1 });
            foreach (var i in Items) Tell(ItemFx(i));
            foreach (var m in Mates.Values) if (!m.Alive) Tell(new Fx { K = Msg.Dead, A = m.Id, W = 1 });
            foreach (var p in Prints) if (p.Key >= 0 && p.Value > Time.time) { var d = w.Doors[p.Key].Def; Tell(Seen(Act.Handprint, new P(d.x, d.z), d.name)); }
            foreach (var at in saltMarks) Tell(Seen(Act.SaltStep, at));
            foreach (var i in Brain.Shifted) { var f = w.House.furniture[i]; Tell(Seen(Act.Rearrange, new P(f.x, f.z), i + ":1")); }
            if (Brain.Mood == Mood.Hunting) Tell(Seen(Act.StartHunt, Brain.Pos)); else if (Brain.Mood == Mood.Warning) Tell(Seen(Act.WarnHunt, Brain.Pos));
            if (Brain.Turned > 0) Tell(Seen(Act.Turn, Brain.Pos, Brain.Turned.ToString())); if (Brain.Mood == Mood.Hunting && Brain.Stalking == Stalk.Creeping) Tell(Seen(Act.Prowl, Brain.Pos, "1"));
            if (Goals != null) Tell(new Fx { K = Msg.Goals, S = Goals.Pack() });
            Tell(SkyFx()); CurioCatchUp(to); CatchUpGear(to); DemonCatchUp(to); stirTold.Remove(to); PossessCatchUp(to);
            if (Contract != null) Tell(ContractFx());
            if (Mates.TryGetValue(to, out var them) && them.Guess >= 0) Tell(new Fx { K = Msg.Guess, A = them.Guess });   // someone coming back keeps the answer they circled
        }

        void Joined(int id, string n)
        {
            if (!Hosting) { MeId = Net.Me; return; }
            var m = Mates[id] = new Mate { Id = id, Name = n }; bool back = false;
            if (Running)
            {
                m.Pos = World.I.VanSpot; m.Sanity = Brain.Rules.StartSanity; if (gone.TryGetValue(n, out var g)) { back = true; m.Alive = g.alive; m.Sanity = g.sanity; m.Guess = g.guess; }
                Toast(n + (back ? " is back." : " joined."));
            }
            SendNames(); if (!m.Alive) Emit(new Fx { K = Msg.Dead, A = id, W = 1 });
        }
        void LeftGame(int id)
        {
            if (!Hosting) { Toast(Net.TimedOut ? "Lost the connection to the host." : "The host left."); Detach(); App.I.ToMenu(); return; }
            ready.Remove(id); inJob.Remove(id); if (!Mates.TryGetValue(id, out var m)) return;
            if (Running && !Over) gone[m.Name] = (m.Alive, m.Sanity, m.Guess);
            Toast(m.Name + (Net.TimedOut ? " lost connection." : " left.")); Spill(m); PossessLeft(id); stirTold.Remove(id);
            if (m.View) Destroy(m.View.gameObject); Mates.Remove(id); Stolen.Forget(id); senses.Souls.RemoveAll(s => s.Id == id); SendNames();
        }
    }
}
