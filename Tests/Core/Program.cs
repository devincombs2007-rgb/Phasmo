using System; using System.IO; using System.Linq; using System.Collections.Generic; using System.Text.Json; using System.Threading; using Phasmo.Core;
static class T
{
    static int bad, good; static void Ok(bool c, string n) { if (c) good++; else { bad++; Console.WriteLine("FAIL " + n); } }
    static int Main()
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var h = JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/house.json"), new JsonSerializerOptions { IncludeFields = true }); var nav = new NavGrid(h);
        // every room reachable from the front door
        foreach (var r in h.rooms) { var p = nav.Path(new P(7, .6f), new P(r.CX, r.CZ)); Ok(p.Count > 0, "reach " + r.name); foreach (var q in p) if (!nav.Walkable(q)) { Ok(false, "walks through things to " + r.name); break; } }
        foreach (var f in h.furniture.Where(f => f.hide)) Ok(nav.Path(new P(7, 1), new P(f.x, f.z)).Count > 0, "hide spot " + f.kind);
        Ok(!nav.Sees(new P(3, 1), new P(11, 1), null), "walls block sight"); Ok(nav.Sees(new P(7, 1), new P(7, 10), null), "hall is clear"); Ok(nav.Sees(new P(5.3f, 2.5f), new P(7, 2.5f), null) && !nav.Sees(new P(5.3f, 2.5f), new P(7, 2.5f), d => d.name == "Living Door"), "doors block sight");
        // ghosts all distinct and solvable
        Ok(GhostBook.All.Select(g => string.Join(",", g.Clues.OrderBy(c => c))).Distinct().Count() == GhostBook.All.Length, "unique clue sets"); foreach (var g in GhostBook.All) Ok(GhostBook.Possible(g.Clues, new Evidence[0]).Single() == g, "solve " + g.Name);
        // speech
        var who = new GhostIdentity(new Random(3));
        foreach (var (say, want) in new[] { ("Where are you?", Intent.WhereAreYou), ("how old are you", Intent.HowOld), ("Yo ghost, give us a sign!", Intent.GiveSign), ("what's your name", Intent.WhoAreYou), ("I'm not scared of you", Intent.Taunt), ("is anybody here", Intent.AreYouHere), ("how did you die", Intent.HowDied), ("When did you die?", Intent.HowLongDead), ("can you turn off the lights", Intent.Lights), ("pizza is good", Intent.None), ("", Intent.None), ("I'm sorry", Intent.Kind), (who.First, Intent.Name), ("show yourself", Intent.ShowYourself), ("I'm scared bro", Intent.Scared), ("write something in the book", Intent.Write) }) { var got = Speech.Understand(say, who).Intent; Ok(got == want, $"'{say}' -> {got}, wanted {want}"); }
        foreach (Intent i in Enum.GetValues(typeof(Intent))) for (int k = 0; k < 40; k++) { for (int z = 0; z < 60; z++) { var w = Speech.Reply(i, new GhostIdentity(new Random(z)), k % 6, true, k % 2 == 0, new Random(k + z * 77)); if (w != null) words.Add(w); } }
        foreach (var w in words) foreach (var g in GhostVoices.All) Ok(File.Exists($"{root}/Assets/Resources/Audio/{GhostVoices.Clip(g, GhostVoices.Fit(g, w))}.wav"), "voice for " + w);
        File.WriteAllLines(root + "/Tools/reply_words.txt", words.OrderBy(w => w)); Ok(Speech.Phrases.Count() > 100, "phrase list");
        // long simulations: each ghost, four players wandering
        foreach (var g in GhostBook.All)
        {
            var seen = new HashSet<Evidence>(); int hunts = 0, kills = 0, lures = 0, traps = 0, emf5 = 0; double frozen = 99; bool stuck = false;
            for (int seed = 0; seed < 14; seed++)
            {
                var b = new GhostBrain(h, nav, Rules.All[1], seed, g); var s = new Senses { BookNear = true, Voices = new List<int> { 0, 1, 2 }, Closed = d => false, Lit = r => false }; var rnd = new Random(seed); var goal = new P[3]; var path = new List<P>[3]; var at = new int[3];
                for (int i = 0; i < 3; i++) { s.Souls.Add(new Soul { Id = i, At = new P(7, 1 + i), Inside = true }); path[i] = new List<P>(); } s.Book = b.Pos;
                for (float t = 0; t < 900; t += .1f)
                {
                    s.Book = nav.Nearest(new P(b.Lair.CX, b.Lair.CZ));
                    for (int i = 0; i < 3; i++) { var me = s.Souls[i]; if (!me.Alive) continue; me.Radio = i == 0; me.Noise = rnd.Next(100) < 4 ? .7f : .05f; if (at[i] >= path[i].Count) { var r = h.rooms[rnd.Next(h.rooms.Length)]; if (i == 0 && rnd.Next(2) == 0) r = b.Lair; path[i] = nav.Path(me.At, new P(r.CX, r.CZ)); at[i] = 0; if (path[i].Count == 0) stuck = true; } else if (rnd.Next(100) < 70) me.At = path[i][at[i]++]; }
                    if (rnd.Next(100) < 2) b.Hear("where are you", 0, s); b.Tick(.1f, s); var p0 = s.Souls[0].At; if (b.Emf(b.Pos) == 5) emf5++; frozen = Math.Min(frozen, b.Temperature(new P(b.Lair.CX, b.Lair.CZ), true));
                    if (!nav.Walkable(b.Pos)) stuck = true;
                    foreach (var e in b.Events) { if (e.Act == Act.StartHunt) hunts++; if (e.Act == Act.Kill) kills++; if (e.Act == Act.Lure) { if (e.Word == "trap") traps++; else { lures++; Ok(e.Voice >= 0 && e.Voice != e.Target, "lure uses a friend's voice"); } } if (e.Clue) seen.Add(e.Act == Act.Speak ? Evidence.SpiritVoice : e.Act == Act.Writing ? Evidence.GraveScript : Evidence.Handprints); } b.Events.Clear();
                }
            }
            if (emf5 > 0) seen.Add(Evidence.Surge); if (frozen < 0) seen.Add(Evidence.KillingCold); if (g.Clues.Contains(Evidence.DriftingLights)) seen.Add(Evidence.DriftingLights);
            Ok(seen.SetEquals(g.Clues), $"{g.Name} evidence: got {string.Join(",", seen)}"); Ok(!stuck, g.Name + " got stuck"); Ok(hunts > 0, g.Name + " never hunts"); Ok((lures > 0) == (g.Name == "Echo"), g.Name + " lures " + lures);
            Console.WriteLine($"  {g.Name,-13} hunts {hunts / 14.0:0.0}/match  kills {kills / 14.0:0.0}/match  lures {lures} traps {traps}");
        }
        // hiding quietly works
        { int k = 0, n = 0; for (int seed = 0; seed < 60; seed++) { var b = new GhostBrain(h, nav, Rules.All[1], seed, GhostBook.All[0]); var s = new Senses(); s.Souls.Add(new Soul { At = new P(9.3f, 4.15f), Inside = true, Hidden = true, Sanity = 5 }); for (float t = 0; t < 400; t += .1f) { b.Tick(.1f, s); n += b.Events.Count(e => e.Act == Act.StartHunt); k += b.Events.Count(e => e.Act == Act.Kill); b.Events.Clear(); } } Ok(k == 0 && n > 20, $"silent hiding is safe: {k} deaths in {n} hunts"); }
        // voice
        { var pcm = new float[16000]; for (int i = 0; i < pcm.Length; i++) pcm[i] = .3f * MathF.Sin(i * .09f) * MathF.Sin(i * .0011f) + .1f * MathF.Sin(i * .31f); double err = 0, sig = 0; for (int a = 0; a + 640 <= pcm.Length; a += 640) { var d = VoiceCodec.Decode(VoiceCodec.Encode(pcm, a, 640)); for (int i = 0; i < 640; i++) { err += Math.Pow(d[i] - pcm[a + i], 2); sig += pcm[a + i] * pcm[a + i]; } } double snr = 10 * Math.Log10(sig / err); Ok(snr > 18, "voice quality " + snr); Console.WriteLine($"  voice quality {snr:0.0} dB");
          var m = new VoiceMemory(); for (int c = 0; c < 4; c++) { for (int i = 0; i < 25; i++) m.Add(1, new byte[] { (byte)c }, .1f); for (int i = 0; i < 12; i++) m.Add(1, new byte[1], 0); } Ok(m.Known.Contains(1) && m.Steal(1).Length >= 25 && m.Steal(2) == null, "voice memory"); m.Wipe(); Ok(m.Known.Count == 0 && m.Steal(1) == null, "voices wiped"); }
        DreadTest(); Models(root); Network(); foreach (var t in typeof(T).Assembly.GetTypes().Where(t => t.Name.EndsWith("Tests")).OrderBy(t => t.Name)) { var run = t.GetMethod("Run", new[] { typeof(Action<bool, string>) }); if (run == null) Ok(false, t.Name + " has no Run"); else { Action<bool, string> ok = (c, n) => Ok(c, t.Name + ": " + n); try { run.Invoke(null, new object[] { ok }); } catch (Exception e) { Ok(false, t.Name + " threw " + (e.InnerException ?? e)); } } } Console.WriteLine($"{good} passed, {bad} failed"); return bad;
    }
    static void DreadTest()
    {
        foreach (var (sanity, name) in new[] { (95f, "calm"), (45f, "shaken"), (10f, "broken") })
        {
            int total = 0; double gap = 999; var kinds = new HashSet<Scare>(); for (int seed = 0; seed < 20; seed++) { var d = new Dread(seed); double last = -999; for (float t = 0; t < 900; t += .1f) { var k = d.Tick(.1f, sanity, 12, true, false, false, true); if (k == Scare.None) continue; total++; kinds.Add(k); if (last > 0) gap = Math.Min(gap, t - last); last = t; } }
            Console.WriteLine($"  dread {name,-7} {total / 20.0:0.0} scares per 15 min, closest {gap:0}s apart, {kinds.Count} kinds"); Ok(gap > 14 && total > 20, "dread pacing " + name);
        }
        var h = new Dread(1); for (float t = 0; t < 300; t += .1f) if (h.Tick(.1f, 5, 9, true, true, false, true) != Scare.None) { Ok(false, "no fake scares during a real hunt"); break; }
    }
    static void Models(string root)
    {
        foreach (var f in Directory.GetFiles(root + "/Assets/Resources/Models", "*.bytes"))
        {
            var m = Dam.Read(File.ReadAllBytes(f)); int bad = 0, all = 0; foreach (var s in m.Subs) for (int i = 0; i < s.Tris.Length; i += 3) { int a = s.Tris[i], b = s.Tris[i + 1], c = s.Tris[i + 2]; float[] P = m.Pos, N = m.Nor; float ax = P[b * 3] - P[a * 3], ay = P[b * 3 + 1] - P[a * 3 + 1], az = P[b * 3 + 2] - P[a * 3 + 2], bx = P[c * 3] - P[a * 3], by = P[c * 3 + 1] - P[a * 3 + 1], bz = P[c * 3 + 2] - P[a * 3 + 2]; float dot = (ay * bz - az * by) * N[a * 3] + (az * bx - ax * bz) * N[a * 3 + 1] + (ax * by - ay * bx) * N[a * 3 + 2]; all++; if (dot < -1e-9f) bad++; }
            Ok(bad < all * .02, $"{Path.GetFileName(f)} faces point the right way ({bad}/{all} wrong)"); Ok(!m.Pos.Concat(m.Nor).Concat(m.Uv).Any(v => float.IsNaN(v) || Math.Abs(v) > 500), Path.GetFileName(f) + " numbers");
            if (m.Bones.Length == 0) continue;
            foreach (var c in m.Clips) { float lo = 99, hi = -99; for (int fr = 0; fr < c.Frames; fr += Math.Max(1, c.Frames / 6)) { var y = Skin(m, c, fr); lo = Math.Min(lo, y.Min()); hi = Math.Max(hi, y.Max()); } Console.WriteLine($"  {Path.GetFileNameWithoutExtension(f),-7}{c.Name,-7} feet {lo:0.00} head {hi:0.00}"); Ok(lo > -.35 && lo < .25 && hi < 2.4, c.Name + " stands on the floor"); }
        }
    }
    static float[] Skin(Dam m, Dam.Clip c, int fr)
    {
        var W = new System.Numerics.Matrix4x4[m.Bones.Length]; var S = new System.Numerics.Matrix4x4[W.Length];
        for (int i = 0; i < W.Length; i++) { int o = (fr * W.Length + i) * 7; var k = c.Keys; var L = System.Numerics.Matrix4x4.CreateFromQuaternion(new System.Numerics.Quaternion(k[o + 3], k[o + 4], k[o + 5], k[o + 6])); L.Translation = new System.Numerics.Vector3(k[o], k[o + 1], k[o + 2]); W[i] = m.Bones[i].Parent < 0 ? L : L * W[m.Bones[i].Parent]; var b = m.Bones[i].Bind; S[i] = new System.Numerics.Matrix4x4(b[0], b[4], b[8], b[12], b[1], b[5], b[9], b[13], b[2], b[6], b[10], b[14], b[3], b[7], b[11], b[15]) * W[i]; }
        int n = m.Pos.Length / 3; var y = new float[n]; for (int v = 0; v < n; v++) { var p = new System.Numerics.Vector3(m.Pos[v * 3], m.Pos[v * 3 + 1], m.Pos[v * 3 + 2]); for (int k = 0; k < 4; k++) if (m.W[v * 4 + k] > 0) y[v] += m.W[v * 4 + k] * System.Numerics.Vector3.Transform(p, S[m.J[v * 4 + k]]).Y; } return y;
    }
    static readonly HashSet<string> words = new HashSet<string>();
    static void Network()
    {
        using var host = Net.Host("Dev", 0); var cl = Enumerable.Range(0, 4).Select(i => Net.Client("P" + i)).ToArray(); var log = new List<string>[4]; int hostGot = 0, left = 0; var order = new int[8]; bool inOrder = true;
        host.Got += (f, d) => { if (d[0] == 1) { int v = BitConverter.ToInt32(d, 1); if (v != order[f]++) inOrder = false; hostGot++; } }; host.Left += _ => left++;
        void Spin(int ms) { var w = System.Diagnostics.Stopwatch.StartNew(); while (w.ElapsedMilliseconds < ms) { host.Poll(); foreach (var c in cl) c?.Poll(); Thread.Sleep(2); } }
        for (int i = 0; i < 4; i++) { log[i] = new List<string>(); int j = i; cl[i].Got += (f, d) => log[j].Add(System.Text.Encoding.UTF8.GetString(d)); cl[i].Join(Net.Address("127.0.0.1:" + host.ListenPort)); Spin(120); }
        Spin(300); Ok(cl.Take(3).All(c => c.Connected) && cl.Take(3).Select(c => c.Me).OrderBy(x => x).SequenceEqual(new[] { 1, 2, 3 }), "three join"); Ok(!cl[3].Connected && cl[3].WasFull, "fifth player is told it is full");
        for (int n = 0; n < 500; n++) for (int i = 0; i < 3; i++) cl[i].Send(new byte[] { 1 }.Concat(BitConverter.GetBytes(n)).ToArray(), true); host.Send(System.Text.Encoding.UTF8.GetBytes("all"), true); host.Send(System.Text.Encoding.UTF8.GetBytes("two"), true, 2); Spin(900);
        Ok(hostGot == 1500 && inOrder, $"reliable in order {hostGot}"); Ok(log[0].SequenceEqual(new[] { "all" }) && log[1].SequenceEqual(new[] { "all", "two" }), "sent to the right people"); cl[2].Dispose(); cl[2] = null; Spin(200); Ok(left == 1, "leaving is noticed"); foreach (var c in cl) c?.Dispose();
    }
}
