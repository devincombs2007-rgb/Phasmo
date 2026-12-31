using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>One optional job and its payout when completed.</summary>
    public sealed class Objective
    {
        public string Text { get; }
        public bool Done { get; internal set; }
        public int Reward { get; }
        internal int Id { get; }

        internal Objective(int id, string text, int reward)
        {
            Id = id;
            Text = text;
            Reward = reward;
        }
    }

    /// <summary>Three host-tracked farmhouse goals with compact snapshots for the crew.</summary>
    public sealed class Objectives
    {
        enum Goal { Film, Salt, Survive, Smoke, Steady, Candle, Ward, Knock, Pair, Photo, Motion,
            Surge, Cold, Voice, Writing, Print, Lights }

        // Evidence-specific entries follow the Evidence enum in Ghosts.cs.
        static readonly (string text, int reward)[] jobs =
        {
            ("Catch the ghost on the camcorder.", 45),
            ("Get the ghost to step in salt.", 35),
            ("Get through a hunt without losing anyone.", 50),
            ("Blind the ghost with smoke during a hunt.", 45),
            ("Finish with everyone above 25 sanity the whole time.", 40),
            ("Let the ghost blow out a candle.", 25),
            ("Keep a hunt from starting with a ward.", 40),
            ("Get a knock from somewhere in the house.", 20),
            ("Have two different investigators ask the ghost a question.", 25),
            ("Bring back a photograph of the ghost.", 50),
            ("Catch it crossing a motion sensor.", 25),
            ("Get a reading of 5 on the EMF meter.", 35),
            ("Find a room below freezing.", 30),
            ("Get an answer on the spirit radio.", 35),
            ("Get the ghost to write in the book.", 30),
            ("Spot a hand or foot print under UV light.", 30),
            ("See drifting lights through night vision.", 35)
        };

        readonly Objective[] goals = new Objective[3];
        readonly Objective[] catalog = new Objective[jobs.Length];
        readonly bool[] eligible = new bool[jobs.Length];
        readonly bool client;
        bool hunting, casualty, failed, sampled;
        int speakers;
        string snapshot;
        public IReadOnlyList<Objective> List { get; }

        // A client without the host's ghost type can load a display-only snapshot.
        public Objectives(Random rng, GhostType ghost, int players)
        {
            client = ghost == null;
            List = Array.AsReadOnly(goals);
            var pool = new int[jobs.Length];
            int count = 0;
            for (int i = 0; i < jobs.Length; i++)
            {
                if (i == (int)Goal.Pair && players < 2) continue;
                if (i >= (int)Goal.Surge && !client && (ghost.Clues == null ||
                    Array.IndexOf(ghost.Clues, (Evidence)(i - (int)Goal.Surge)) < 0)) continue;
                eligible[i] = true;
                catalog[i] = new Objective(i, jobs[i].text, jobs[i].reward);
                if (!client || i < (int)Goal.Surge) pool[count++] = i;
            }
            // At most one clue goal, so the list cannot give away the whole case.
            bool clue = false;
            for (int i = 0; i < goals.Length; i++)
            {
                int id;
                do
                {
                    int pick = rng.Next(count);
                    id = pool[pick];
                    pool[pick] = pool[--count];
                } while (clue && id >= (int)Goal.Surge);
                clue |= id >= (int)Goal.Surge;
                goals[i] = catalog[id];
            }
        }


        void Award(Goal goal)
        {
            foreach (var item in goals)
                if (item.Id == (int)goal && !item.Done) { item.Done = true; snapshot = null; }
        }

        public void See(Happening e)
        {
            if (client) return;
            switch (e.Act)
            {
                case Act.StartHunt:
                    if (!hunting) casualty = false;
                    hunting = true;
                    break;
                case Act.Kill: casualty = failed = true; break;
                case Act.EndHunt:
                    if (hunting && !casualty) Award(Goal.Survive);
                    hunting = false;
                    break;
                case Act.Repelled:
                    if (e.Word == "ward") Award(Goal.Ward);
                    else if (hunting) Award(Goal.Smoke);
                    break;
                case Act.SaltStep: Award(Goal.Salt); break;
                case Act.CandleOut: Award(Goal.Candle); break;
                case Act.Knock: case Act.Rap: Award(Goal.Knock); break;
                case Act.Speak: if (e.Clue) Award(Goal.Voice); break;
                case Act.Writing: if (e.Clue) Award(Goal.Writing); break;
            }
        }

        // Only report observations actually made by a player. IDs can be sparse.
        public void Did(string what, int player)
        {
            if (client || (uint)player >= 4) return;
            switch (what)
            {
                case "film": Award(Goal.Film); break;
                case "emf5": Award(Goal.Surge); break;
                case "freezing": Award(Goal.Cold); break;
                case "uv": Award(Goal.Print); break;
                case "lights": Award(Goal.Lights); break;
                case "photo": Award(Goal.Photo); break;
                case "motion": Award(Goal.Motion); break;
                case "question":
                    speakers |= 1 << player;
                    if ((speakers & (speakers - 1)) != 0) Award(Goal.Pair);
                    break;
                case "finish": if (sampled && !failed) Award(Goal.Steady); break;
            }
        }

        // Pass the lowest sanity in the party. A mean can mask one person falling below 25.
        public void Tick(float dt, float teamSanity)
        {
            if (client || !(dt >= 0) || float.IsInfinity(dt)) return;
            sampled = true;
            if (!(teamSanity > 25 && teamSanity <= 100)) failed = true;
        }

        // Display snapshot only. Lowercase means done. Never deserialize reward or text.
        public string Pack()
        {
            if (snapshot != null) return snapshot;
            var chars = new char[] { '1', ' ', ' ', ' ' };
            for (int i = 0; i < goals.Length; i++)
                chars[i + 1] = (char)((goals[i].Done ? 'a' : 'A') + goals[i].Id);
            return snapshot = new string(chars);
        }

        public void Unpack(string s)
        {
            if (s == null || s.Length != 4 || s[0] != '1' || s == snapshot) return;
            int seen = 0, clues = 0;
            for (int i = 1; i < 4; i++)
            {
                int id = s[i] - (s[i] >= 'a' ? 'a' : 'A');
                if ((uint)id >= jobs.Length || !eligible[id] || (seen & (1 << id)) != 0) return;
                if (id >= (int)Goal.Surge && ++clues > 1) return;
                seen |= 1 << id;
            }
            for (int i = 0; i < goals.Length; i++)
            {
                char c = s[i + 1];
                bool done = c >= 'a';
                int id = c - (done ? 'a' : 'A');
                if (goals[i].Id != id) goals[i] = catalog[id];
                goals[i].Done = done;
            }
            snapshot = s;
        }
    }
}
