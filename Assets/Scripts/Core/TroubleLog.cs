using System.Collections.Generic;
namespace Phasmo.Core
{
    /// <summary>Decides when something that went wrong is worth putting on the screen: a console has no log to read.
    /// No engine in here, so it can be tested. Times are seconds since the game started.</summary>
    public sealed class TroubleLog
    {
        /// <summary>A crash while loading gets this long to turn out harmless, and loading this long to finish at all.</summary>
        public const double BootGrace = 4, BootPatience = 150, NoteTime = 9;
        /// <summary>The same crash this often inside <see cref="Window"/> means something is broken every frame.</summary>
        public const int Burst = 20, Keep = 8, Notes = 3; public const double Window = 3;
        /// <summary>An Xbox gives an app 1 GB and a game 5 GB. Anything under this is not enough to load the house.</summary>
        public const long GameMemory = 3L << 30;

        public sealed class Entry { public string Text; public int Count; public bool Crash; public double Last; internal double From; internal int In; }
        readonly List<Entry> entries = new List<Entry>();
        double crashedAt = -1, noteUntil; int notes; Entry note;
        /// <summary>The game's two halves of starting up reached their ends.</summary>
        public bool Woke, Ready;
        public IReadOnlyList<Entry> Entries => entries;

        public static bool RunningAsApp(long limit) => limit > 0 && limit < GameMemory;

        /// <summary>One line, short enough to read across a room.</summary>
        public static string Line(string text)
        {
            text = (text ?? "").Replace("\r", ""); int cut = text.IndexOf('\n'); if (cut >= 0) text = text.Substring(0, cut);
            text = text.Trim(); return text.Length > 180 ? text.Substring(0, 180) : text;
        }

        /// <param name="crash">An exception, not just a complaint.</param>
        public void Add(string text, bool crash, double now)
        {
            text = Line(text); if (text.Length == 0) return;
            Entry e = null; foreach (var x in entries) if (x.Text == text) { e = x; break; }
            if (e == null)
            {
                // Make room: a complaint goes before a crash does, the oldest first.
                if (entries.Count == Keep) { int drop = entries.FindIndex(x => !x.Crash); if (drop < 0) { if (!crash) return; drop = 0; } entries.RemoveAt(drop); }
                entries.Add(e = new Entry { Text = text, Crash = crash, From = now });
                if (crash && Woke && Ready && notes < Notes) { notes++; note = e; noteUntil = now + NoteTime; }
            }
            e.Count++; e.Last = now; if (now - e.From > Window) { e.From = now; e.In = 0; } e.In++;
            if (crash && !(Woke && Ready) && crashedAt < 0) crashedAt = now;
        }

        /// <summary>The game never finished starting, so whatever is behind this is black or frozen.</summary>
        public bool BootFailed(double now)
        {
            if (Ready) return !Woke;
            return crashedAt >= 0 && now - crashedAt > BootGrace || now > BootPatience;
        }
        /// <summary>A crash that keeps happening, or null.</summary>
        public Entry Repeating(double now) { foreach (var e in entries) if (e.Crash && e.In >= Burst && now - e.Last < 1) return e; return null; }
        /// <summary>A new crash since starting up, mentioned briefly and only a few times a run.</summary>
        public Entry Note(double now) => note != null && now < noteUntil ? note : null;
    }
}
