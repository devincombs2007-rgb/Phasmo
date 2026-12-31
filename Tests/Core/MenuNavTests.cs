using System;
using System.Linq;
using Phasmo.Core;
static class MenuNavTests
{
    public static void Run(Action<bool, string> ok)
    {
        var r = new Repeater(); ok(r.Tick(true, .016f), "a press steps at once");
        int n = 0; for (int i = 0; i < 25; i++) if (r.Tick(true, .016f)) n++; ok(n == 0, "then waits");
        for (int i = 0; i < 63; i++) if (r.Tick(true, .016f)) n++; ok(n >= 6 && n <= 10, "then repeats steadily " + n);
        ok(!r.Tick(false, .016f) && r.Tick(true, .016f), "letting go resets");

        var k = KeyGrid.Name("");
        ok(k.Upper && !k.Press() && k.Text == "A" && !k.Upper, "first letter is a capital");
        k.Move(1, 0); k.Press(); ok(k.Text == "Ab", "types along the row");
        k.Back(); k.Back(); k.Back(); ok(k.Text == "" && k.Upper, "delete past empty is safe");
        for (int i = 0; i < 40; i++) k.Type("x"); ok(k.Text.Length == 16, "name stops at what the network keeps");
        var s = KeyGrid.Name("Al"); s.Type(" "); s.Type(" "); ok(s.Text == "Al " && s.Upper, "no double spaces, capital after one");
        bool inside = true; var w = KeyGrid.Name("");
        for (int i = 0; i < 500; i++) { w.Move(i % 3 - 1, i % 7 < 3 ? 1 : -1); inside &= w.Row >= 0 && w.Row < w.Rows.Length && w.Col >= 0 && w.Col < w.Rows[w.Row].Length; }
        ok(inside, "cursor never leaves the board");
        foreach (var row in Enumerable.Range(0, 5)) foreach (var col in Enumerable.Range(0, w.Rows[row].Length))
        {
            var g = KeyGrid.Name(""); for (int i = 0; i < row; i++) g.Move(0, 1); for (int i = 0; i < 12 && g.Col != col; i++) g.Move(1, 0); ok(g.Row == row && g.Col == col, $"key {w.Rows[row][col]} reachable");
        }
        var a = KeyGrid.Address("192.168.1."); a.Press(); ok(a.Text == "192.168.1.1", "address pad types digits");
        a.Row = a.Rows.Length - 1; a.Col = 1; a.Press(); ok(a.Text == "", "clear empties it");
        a.Col = 2; ok(a.Press(), "done finishes");
    }
}
