using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Phasmo.Core;

static class SoundscapeTests
{
    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        House Read(string name) => JsonSerializer.Deserialize<House>(File.ReadAllText(root + "/Assets/Resources/" + name + ".json"), new JsonSerializerOptions { IncludeFields = true });
        var farm = Read("house"); var ward = Read("Maps/ward");
        Footsteps(ok, farm, ward); Rooms(ok, farm, ward); Ears(ok); Hunt(ok); Insects(ok, farm); Mix(ok); Echo(ok); Rules(ok);
    }

    static void Footsteps(Action<bool, string> ok, House farm, House ward)
    {
        void Is(House h, float x, float y, float z, bool snow, float rain, Surface want) { var got = Footing.Underfoot(h, x, z, y, snow, rain); ok(got == want, $"underfoot ({x},{y},{z}) snow {snow} rain {rain}: {got}, wanted {want}"); }
        Is(farm, 3, 0, 2.5f, false, 0, Surface.Rug); Is(farm, 11, 0, 2.3f, false, 0, Surface.Rug); Is(farm, 11, 0, 3.4f, false, 0, Surface.Rug);   // that rug is turned a quarter
        Is(farm, 12.1f, 0, 2.3f, false, 0, Surface.Wood); Is(farm, 7, 0, 5.5f, false, 0, Surface.Rug); Is(farm, 7.8f, 0, 5.5f, false, 0, Surface.Wood);
        Is(farm, 3, 0, 8, true, 1, Surface.Tile);                                          // no snow indoors
        Is(farm, 7, -1.5f, 13, false, 0, Surface.Porch);                                   // the cellar stairs are open boards
        Is(farm, 5, -3.2f, 18, true, 0, Surface.Dirt);
        Is(farm, -15, -.42f, 3, true, 1, Surface.Straw);                                   // the barn
        Is(farm, 0, -.42f, -8, false, 0, Surface.Grass); Is(farm, 0, -.42f, -8, true, 0, Surface.Snow); Is(farm, 0, -.42f, -8, false, .9f, Surface.Mud);
        Is(farm, 0, -.42f, -29, true, 0, Surface.Snow); Is(farm, 0, -.42f, -29, false, .9f, Surface.Gravel);
        Is(farm, 5, 0, -1.5f, true, 0, Surface.Porch);                                     // under the porch roof
        var hydro = ward.rooms.First(r => r.name == "Hydrotherapy"); Is(ward, hydro.CX, 0, hydro.CZ, false, 0, Surface.Water);
        ok(Footing.Snowing(-6) && Footing.Snowing(.5f) && !Footing.Snowing(6), "snow lies when it is cold");
    }

    static void Rooms(Action<bool, string> ok, House farm, House ward)
    {
        void Is(House h, string room, Space want) { var r = h.rooms.First(q => q.name == room); var got = Acoustics.At(h, r.CX, r.FloorAt(r.CZ) + .5f, r.CZ); ok(got == want, $"{room} sounds like {got}, wanted {want}"); }
        Is(farm, "Hallway", Space.Hall); Is(farm, "Living Room", Space.Room); Is(farm, "Bathroom", Space.Tiled); Is(farm, "Utility", Space.Small); Is(farm, "Cellar", Space.Cellar); Is(farm, "Cellar Stairs", Space.Stairs);
        Is(ward, "Corridor", Space.Hall); Is(ward, "Morgue", Space.Tiled); Is(ward, "Seclusion One", Space.Padded); Is(ward, "Washroom", Space.Tiled);
        ok(Acoustics.At(farm, -15, 0, 3) == Space.Barn && Acoustics.At(farm, 0, 0, -8) == Space.Open && Acoustics.At(farm, 5, 0, -1.5f) == Space.Porch, "outside: barn, yard, porch");
        ok(Acoustics.Of(Space.Open).Room <= -10000 && Acoustics.Of(Space.Open).Wet == 0, "the night is dry");
        ok(Acoustics.Of(Space.Cellar).Decay > Acoustics.Of(Space.Hall).Decay && Acoustics.Of(Space.Hall).Decay > Acoustics.Of(Space.Room).Decay && Acoustics.Of(Space.Room).Decay > Acoustics.Of(Space.Padded).Decay, "cellar rings longest, padding not at all");
        foreach (Space s in Enum.GetValues(typeof(Space)))
        {
            var t = Acoustics.Of(s); ok(t.Room >= -10000 && t.Room <= 0 && t.RoomHF >= -10000 && t.RoomHF <= 0 && t.Decay >= .1f && t.Decay <= 20 && t.DecayHF >= .1f && t.DecayHF <= 2 && t.Reflections >= -10000 && t.Reflections <= 1000 && t.ReflectionsDelay >= 0 && t.ReflectionsDelay <= .3f && t.Reverb >= -10000 && t.Reverb <= 2000 && t.ReverbDelay >= 0 && t.ReverbDelay <= .1f && t.Diffusion >= 0 && t.Diffusion <= 100 && t.Density >= 0 && t.Density <= 100 && t.Wet >= 0 && t.Wet <= 1, "within what the engine takes: " + s);
        }
        var half = Tone.Lerp(Acoustics.Of(Space.Room), Acoustics.Of(Space.Cellar), .5f); ok(Math.Abs(half.Decay - (Acoustics.Of(Space.Room).Decay + Acoustics.Of(Space.Cellar).Decay) / 2) < .001f, "tones blend");
        ok(Acoustics.Send(true, 3) > Acoustics.Send(false, 3) && Acoustics.Send(true, 10) > Acoustics.Send(true, 1) && Acoustics.Send(true, 99) <= 1.1f, "echo share by room and distance");
    }

    static void Ears(Action<bool, string> ok)
    {
        (float cut, float gain) Shape(float ahead, float d, Between b, bool important = false) { Hearing.Shape(ahead, d, 14, b, important, out float c, out float g); return (c, g); }
        var front = Shape(1, 2, Between.Nothing); var behind = Shape(-1, 2, Between.Nothing);
        ok(front.cut > 15000 && front.gain == 1, "ahead and near is clear"); ok(behind.cut < 5000 && behind.gain < 1 && behind.gain > .75f, "behind you is duller and a little softer");
        ok(Shape(1, 25, Between.Nothing).cut < front.cut, "far is duller");
        ok(Shape(1, 2, Between.Door).cut < 2000 && Shape(1, 2, Between.Wall).cut < Shape(1, 2, Between.Door).cut && Shape(1, 2, Between.Floor).cut < Shape(1, 2, Between.Wall).cut, "door, wall, floor: ever more muffled");
        var steps = Shape(-1, 20, Between.Floor, true); ok(steps.cut >= 1100 && steps.gain >= .8f, "its footsteps are never buried");
        ok(!float.IsNaN(Shape(float.NaN, 2, Between.Nothing).cut), "nonsense in, sense out");
    }

    static void Hunt(Action<bool, string> ok)
    {
        HuntFacts F(float d) => new HuntFacts { Hunting = true, Alive = true, Inside = true, Distance = d, Since = 10 };
        var far = HuntMix.At(F(14)); var mid = HuntMix.At(F(8)); var near = HuntMix.At(F(2));
        ok(far.Bed > 0 && far.Rush > 0 && far.Peak == 0 && far.Beat > 0, "a hunt is heard from the first second");
        ok(near.Rush > mid.Rush && mid.Rush > far.Rush && near.Bed > far.Bed && near.Peak > 0 && near.Beat > far.Beat && near.Gap < mid.Gap && mid.Gap < far.Gap, "the closer, the louder and the faster the heart");
        var step = F(2); step.Stepping = true; var s = HuntMix.At(step); var off = F(11); off.Stepping = true; var o = HuntMix.At(off); ok(s.Rush < near.Rush && s.Peak < near.Peak && s.Beat > 0 && o.Rush < HuntMix.At(F(11)).Rush * .55f, "the music gets out of the way of its footsteps, most when they are faint");
        var quiet = F(2); quiet.Listening = true; var q = HuntMix.At(quiet); ok(q.Rush <= .05f && q.Peak == 0 && q.Beat == near.Beat, "it listens: the music drops, your heart doesn't");
        var hid = F(2); hid.Hidden = true; var h = HuntMix.At(hid); ok(h.Beat == 1 && h.Gap < .5f && h.Rush < near.Rush, "at the doors, your heart is the loudest thing");
        var first = F(14); first.Since = .5f; ok(HuntMix.At(first).Rush > far.Rush, "the first rush");
        var gone = HuntMix.At(new HuntFacts()); var dead = F(2); dead.Alive = false; ok(gone.Bed + gone.Rush + gone.Peak + gone.Beat == 0 && HuntMix.At(dead).Beat == 0, "nothing when there is no hunt or no you");
        ok(HuntMix.Closeness(float.NaN) == 0 && HuntMix.Closeness(0) == 1 && HuntMix.Closeness(99) == 0, "closeness");
    }

    static void Insects(Action<bool, string> ok, House farm)
    {
        var n = new NightChorus(farm, 1); ok(n.Singers.Length >= 5 && n.Singers.All(s => farm.RoomAt(s.X, 0, s.Z) == null && s.Clip.StartsWith("insect_")), "they sing outdoors");
        void Run(NightChorus c, float seconds, bool hunting, bool ghost, float gx, float gz, float chirp = 1) { for (float t = 0; t < seconds; t += .1f) c.Tick(.1f, hunting, 0, -30, ghost, gx, gz, chirp); }
        Run(n, 1, false, false, 0, 0); ok(n.Bed == 1 && n.Level.All(l => l == 1), "a quiet night is full of them");
        var s0 = n.Singers[0]; Run(n, 1.5f, false, true, s0.X + 1, s0.Z);
        ok(n.Level[0] == 0 && n.Level.Any(l => l == 1) && n.Bed == 1, "the ones it is near stop dead, the rest carry on");
        Run(n, 1, false, false, 0, 0); ok(n.Level[0] < .2f, "they don't start again at once"); Run(n, 20, false, false, 0, 0); ok(n.Level[0] == 1, "but they do");
        Run(n, 1.5f, true, false, 0, 0); ok(n.Bed == 0 && n.Level.All(l => l == 0), "a hunt silences every one");
        Run(n, 30, false, false, 0, 0, NightChorus.Chirp(0, 0, -4)); ok(n.Bed == 0 && n.Level.All(l => l == 0), "nothing chirps in the snow");
        ok(NightChorus.Chirp(0, 0, 10) == 1 && NightChorus.Chirp(1, 0, 10) == 0 && NightChorus.Chirp(0, 1, 10) < 1, "weather");
        n.Tick(float.NaN, false, 0, 0, false, 0, 0, 1); ok(!float.IsNaN(n.Bed), "a bad frame");
    }

    static void Mix(Action<bool, string> ok)
    {
        var lim = new Limiter(); var d = new float[9600];
        for (int i = 0; i < d.Length; i += 2) d[i] = d[i + 1] = .5f * (float)Math.Sin(i * .01);
        var copy = (float[])d.Clone(); lim.Process(d, 2, 48000); ok(d.SequenceEqual(copy), "a quiet mix passes untouched");
        for (int i = 0; i < d.Length; i += 2) d[i] = d[i + 1] = 3.5f * (float)Math.Sin(i * .01);       // scream, thunder and a slam at once
        lim.Process(d, 2, 48000); ok(d.All(v => Math.Abs(v) <= Limiter.Ceiling + 1e-4f), "nothing above the ceiling"); ok(lim.Gain < .35f, "turned down as a whole");
        var after = new float[96000]; for (int i = 0; i < after.Length; i++) after[i] = .1f; lim.Process(after, 2, 48000); ok(lim.Gain > .95f && after[0] < .05f, "and let go gently");
        after[10] = float.NaN; after[12] = float.PositiveInfinity; lim.Process(after, 2, 48000); ok(after.All(v => !float.IsNaN(v) && !float.IsInfinity(v)) && !float.IsNaN(lim.Gain), "nonsense is silenced");
        lim.Process(null, 2, 48000); lim.Process(d, 0, 48000);
    }

    static void Echo(Action<bool, string> ok)
    {
        const int rate = 48000; var r = new VoiceReverb(rate); var block = new float[2048]; r.Set(.3f, 1.5f); r.Process(block, 2); ok(block.All(v => v == 0), "silence stays silent");
        for (int i = 0; i < block.Length; i++) block[i] = .4f * (float)Math.Sin(i * .05); var dry = (float[])block.Clone(); r.Process(block, 2);
        float Energy() { var b = new float[2048]; r.Process(b, 2); return b.Sum(v => v * v); }
        for (int i = 0; i < 4; i++) Energy(); float early = Energy(); ok(early > 1e-4f, "a room carries on after the word"); float last = early, peak = 0;
        for (int i = 0; i < 200; i++) { var b = new float[2048]; r.Process(b, 2); peak = Math.Max(peak, b.Max(Math.Abs)); last = b.Sum(v => v * v); }
        ok(peak < 1 && last < early * .01f, "and dies away");
        var off = new VoiceReverb(rate); off.Set(0, 1); var same = (float[])dry.Clone(); off.Process(same, 2); ok(same.SequenceEqual(dry), "no echo asked for, nothing changed");
        var odd = new VoiceReverb(rate); odd.Set(float.NaN, float.NaN); odd.Process(same, 2); odd.Process(null, 2); ok(same.All(v => !float.IsNaN(v)), "nonsense settings");
        var warm = new VoiceReverb(rate); warm.Set(.3f, 2); warm.Process(dry, 2); long before = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 50; i++) warm.Process(block, 2); var lim = new Limiter(); long mid = GC.GetAllocatedBytesForCurrentThread(); for (int i = 0; i < 50; i++) lim.Process(block, 2, rate);
        ok(mid - before < 2000 && GC.GetAllocatedBytesForCurrentThread() - mid < 2000, "no garbage on the sound thread");
    }

    static void Rules(Action<bool, string> ok)
    {
        var mix = new SoundRules(); ok(!mix.Stepping && !mix.Speaking && !mix.Clue, "quiet to start");
        mix.Heard(Cue.GhostSteps, 1); ok(mix.Stepping && mix.Gain(Cue.GhostSteps) == 1, "a step is noted"); mix.Tick(.6f, true, false, 3); ok(!mix.Stepping, "briefly");
        mix.Heard(Cue.Voice, 1); mix.Heard(Cue.Evidence, 1); ok(mix.Speaking && mix.Clue, "voices and clues");
    }
}
