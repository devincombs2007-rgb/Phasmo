using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Phasmo.Core
{
    public sealed class TrophyPhoto { public string Title = "", By = ""; public int Stars, Pay; }
    public struct Milestone { public string Name, How; public bool Done; public int Have, Need; }

    /// <summary>What this investigator has to show for it: ghosts named, best pictures, and the records set waiting around.</summary>
    public sealed class TrophyBook
    {
        public const int Frames = 5;
        readonly Dictionary<string, int> named = new Dictionary<string, int>();
        readonly List<TrophyPhoto> photos = new List<TrophyPhoto>();
        public int Jobs, Right, CameHome, BestHaul;
        public int Makes, Tries, BestStreak, BestRound;
        public float Longest;

        public int Named(string ghost) => named.TryGetValue(ghost ?? "", out var n) ? n : 0;
        public int Kinds => named.Count;
        public IReadOnlyList<TrophyPhoto> Photos => photos;

        /// <summary>Once per finished job.</summary>
        public void Job(string ghost, bool right, bool died, int pay)
        {
            Jobs++; if (!died) CameHome++; BestHaul = Math.Max(BestHaul, pay);
            if (!right || string.IsNullOrEmpty(ghost)) return;
            Right++; named[Clean(ghost)] = Named(Clean(ghost)) + 1;
        }

        /// <summary>Offer a picture. The wall keeps the best one of each thing, and only the best few things.</summary>
        public bool AddPhoto(string title, int stars, int pay, string by)
        {
            title = Clean(title); if (title.Length == 0 || stars <= 0) return false;
            var p = new TrophyPhoto { Title = title, Stars = Math.Min(3, stars), Pay = Math.Max(0, pay), By = Clean(by) };
            var old = photos.FirstOrDefault(q => q.Title == p.Title);
            if (old != null) { if (old.Stars > p.Stars || old.Stars == p.Stars && old.Pay >= p.Pay) return false; photos.Remove(old); }
            photos.Add(p); photos.Sort((a, b) => a.Stars != b.Stars ? b.Stars - a.Stars : b.Pay - a.Pay);
            while (photos.Count > Frames) photos.RemoveAt(photos.Count - 1);
            return photos.Contains(p);
        }

        public void Shot(bool made, int streak, float distance)
        {
            Tries++; if (!made) return; Makes++; BestStreak = Math.Max(BestStreak, streak); Longest = Math.Max(Longest, distance);
        }
        public void Round(int darts) => BestRound = Math.Max(BestRound, Math.Min(180, darts));

        public List<Milestone> Milestones()
        {
            Milestone M(string name, string how, int have, int need) => new Milestone { Name = name, How = how, Have = Math.Min(have, need), Need = need, Done = have >= need };
            return new List<Milestone>
            {
                M("First Call", "Finish a job", Jobs, 1),
                M("Called It", "Name a ghost correctly", Right, 1),
                M("Field Guide", "Name every kind of ghost", Kinds, GhostBook.All.Length),
                M("Old Hand", "Finish 25 jobs", Jobs, 25),
                M("Home Safe", "Come home alive 10 times", CameHome, 10),
                M("Hot Hand", "Make 5 shots in a row", BestStreak, 5),
                M("Barn Burner", "Sink one from 6 metres", (int)Longest, 6),
                M("Ton Up", "Score 100 with three darts", BestRound, 100),
            };
        }

        static string Clean(string s)
        {
            if (s == null) return ""; var c = new string(s.Where(ch => !char.IsControl(ch) && ch != '|' && ch != ';' && ch != '=' && ch != '~').ToArray()).Trim();
            return c.Length > 32 ? c.Substring(0, 32) : c;
        }

        // Version 1: numbers | name=count;... | title~stars~pay~by;...
        public string Save() => string.Join("|",
            "T1",
            string.Join(",", new[] { Jobs, Right, CameHome, BestHaul, Makes, Tries, BestStreak, BestRound, (int)(Longest * 100) }.Select(n => n.ToString(CultureInfo.InvariantCulture))),
            string.Join(";", named.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => p.Key + "=" + p.Value.ToString(CultureInfo.InvariantCulture))),
            string.Join(";", photos.Select(p => string.Join("~", p.Title, p.Stars.ToString(CultureInfo.InvariantCulture), p.Pay.ToString(CultureInfo.InvariantCulture), p.By))));

        /// <summary>A damaged save gives an empty book, never an error.</summary>
        public static TrophyBook Load(string saved)
        {
            var book = new TrophyBook(); if (string.IsNullOrEmpty(saved) || saved.Length > 4000) return book;
            var f = saved.Split('|'); if (f.Length != 4 || f[0] != "T1") return book;
            static bool N(string s, out int n) => int.TryParse(s, NumberStyles.None, CultureInfo.InvariantCulture, out n);
            var nums = f[1].Split(','); if (nums.Length != 9) return book; var v = new int[9];
            for (int i = 0; i < 9; i++) if (!N(nums[i], out v[i])) return new TrophyBook();
            book.Jobs = v[0]; book.Right = v[1]; book.CameHome = v[2]; book.BestHaul = v[3]; book.Makes = v[4]; book.Tries = v[5]; book.BestStreak = v[6]; book.BestRound = v[7]; book.Longest = v[8] / 100f;
            foreach (var part in f[2].Split(';'))
            {
                var q = part.Split('='); if (q.Length == 2 && N(q[1], out int n) && n > 0 && GhostBook.All.Any(g => g.Name == q[0])) book.named[q[0]] = n;
            }
            foreach (var part in f[3].Split(';'))
            {
                var q = part.Split('~'); if (q.Length == 4 && N(q[1], out int stars) && N(q[2], out int pay)) book.AddPhoto(q[0], stars, pay, q[3]);
            }
            return book;
        }
    }
}
