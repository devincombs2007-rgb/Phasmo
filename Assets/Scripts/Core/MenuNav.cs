using System;
namespace Phasmo.Core
{
    /// <summary>Turns a held direction into one step, a pause, then steady steps.</summary>
    public sealed class Repeater
    {
        public const float Delay = .42f, Every = .11f;
        bool was; float wait;
        public bool Tick(bool down, float dt)
        {
            if (!down) { was = false; return false; }
            if (!was) { was = true; wait = Delay; return true; }
            wait -= dt;
            if (wait > 0) return false;
            wait = Every;
            return true;
        }
    }

    /// <summary>An on-screen keyboard you steer with a controller.</summary>
    public sealed class KeyGrid
    {
        public const string Shift = "shift", Space = "space", Delete = "delete", Clear = "clear", Done = "done";
        public readonly string[][] Rows; public readonly int Max;
        public int Row, Col; public string Text; public bool Upper;
        readonly bool letters;

        KeyGrid(string[][] rows, string start, int max, bool letters)
        {
            Rows = rows; Max = max; this.letters = letters;
            Text = start ?? ""; if (Text.Length > max) Text = Text.Substring(0, max);
            Case();
        }

        static string[] Split(string keys) { var a = new string[keys.Length]; for (int i = 0; i < a.Length; i++) a[i] = keys[i].ToString(); return a; }
        public static KeyGrid Name(string start) => new KeyGrid(new[] { Split("abcdefghij"), Split("klmnopqrst"), Split("uvwxyz'-._"), Split("1234567890"), new[] { Shift, Space, Delete, Done } }, start, 16, true);
        public static KeyGrid Address(string start) => new KeyGrid(new[] { Split("123"), Split("456"), Split("789"), Split(".0:"), new[] { Delete, Clear, Done } }, start, 21, false);

        public string Key => Rows[Row][Col];
        public string Label(string key) => key.Length == 1 && Upper ? key.ToUpperInvariant() : key;

        public void Move(int dx, int dy)
        {
            if (dy != 0)
            {
                int old = Rows[Row].Length;
                Row = (Row + Math.Sign(dy) + Rows.Length) % Rows.Length;
                // Rows differ in length, so keep roughly the same place across the board.
                Col = Math.Min(Rows[Row].Length - 1, (int)((Col + .5f) * Rows[Row].Length / old));
            }
            if (dx != 0) Col = (Col + Math.Sign(dx) + Rows[Row].Length) % Rows[Row].Length;
        }

        /// <summary>Presses the key under the cursor. True when the player is done.</summary>
        public bool Press()
        {
            switch (Key)
            {
                case Shift: Upper = !Upper; return false;
                case Space: Type(" "); return false;
                case Delete: Back(); return false;
                case Clear: Text = ""; Case(); return false;
                case Done: return true;
                default: Type(Label(Key)); return false;
            }
        }
        public void Type(string s)
        {
            if (Text.Length + s.Length > Max || s == " " && (Text.Length == 0 || Text[Text.Length - 1] == ' ')) return;
            Text += s; Case();
        }
        public void Back() { if (Text.Length > 0) Text = Text.Substring(0, Text.Length - 1); Case(); }
        void Case() { if (letters) Upper = Text.Length == 0 || Text[Text.Length - 1] == ' '; }
    }

    /// <summary>Keeps a menu's highlight on the same choice when the list under it changes.</summary>
    public static class ListFocus
    {
        /// <param name="keys">What is in the list now.</param>
        /// <param name="held">What was highlighted last time, or null to go by position.</param>
        /// <returns>Where the highlight belongs, always inside the list (0 if the list is empty).</returns>
        public static int Keep(System.Collections.Generic.IReadOnlyList<string> keys, string held, int at)
        {
            if (keys.Count == 0) return 0;
            at = Math.Max(0, Math.Min(keys.Count - 1, at));
            if (held == null || keys[at] == held) return at;
            for (int i = 0; i < keys.Count; i++) if (keys[i] == held) return i;
            return at;
        }
    }

    /// <summary>
    /// The journal's case page: a column of clues on the left page and the ghosts in two columns on the right.
    /// Positions 0 to clues-1 are the clues, then the ghosts, down the first column and then down the second.
    /// </summary>
    public static class CaseGrid
    {
        public static int Rows(int names) => (names + 1) / 2;

        public static int Move(int at, int dx, int dy, int clues, int names)
        {
            int rows = Rows(names);
            at = Math.Max(0, Math.Min(clues + names - 1, at));
            if (at < clues)
            {
                if (dy != 0) return (at + Math.Sign(dy) + clues) % clues;
                return dx > 0 ? clues + Math.Min(at, rows - 1) : at;
            }
            int i = at - clues, column = i / rows, row = i % rows, length = column == 0 ? rows : names - rows;
            if (dy != 0) return clues + column * rows + (row + Math.Sign(dy) + length) % length;
            if (dx > 0 && column == 0) return clues + rows + Math.Min(row, names - rows - 1);
            if (dx < 0) return column == 1 ? clues + row : Math.Min(row, clues - 1);
            return at;
        }
    }
}
