using System;
using System.IO;
using System.Linq;
using System.Text.Json;

/// <summary>Every sound is at the level Tools/audio/levels.json gives its group. To fix one: python3 Tools/audio/loudness.py --fix</summary>
static class LoudnessTests
{
    sealed class Group { public string name { get; set; } public double target { get; set; } public double tolerance { get; set; } public string[] match { get; set; } }
    sealed class Levels { public string[] leave_alone { get; set; } public Group[] groups { get; set; } }

    static bool Matches(string name, string[] patterns) => patterns.Any(p => p.EndsWith("*") ? name.StartsWith(p.Substring(0, p.Length - 1), StringComparison.Ordinal) : name == p);

    public static void Run(Action<bool, string> ok)
    {
        var root = AppContext.BaseDirectory; while (!Directory.Exists(root + "/Assets")) root = Path.GetDirectoryName(root.TrimEnd('/'));
        var levels = JsonSerializer.Deserialize<Levels>(File.ReadAllText(root + "/Tools/audio/levels.json"));
        var files = Directory.GetFiles(root + "/Assets/Resources/Audio", "*.wav"); ok(files.Length > 150, "sounds found");
        foreach (var path in files)
        {
            var name = Path.GetFileNameWithoutExtension(path); if (Matches(name, levels.leave_alone)) continue;
            if (!Read(path, out var x, out int rate)) { ok(false, name + " is not mono 16-bit"); continue; }
            double loud = Momentary(x, rate); var g = levels.groups.FirstOrDefault(q => Matches(name, q.match));
            if (g == null) ok(loud > -36 && loud < -6, $"{name} is {loud:0.0}, silent or blaring");
            else ok(Math.Abs(loud - g.target) <= g.tolerance + .3, $"{name} is {loud:0.0}; {g.name} wants {g.target} +/- {g.tolerance}");
        }
    }

    static bool Read(string path, out double[] x, out int rate)
    {
        x = null; rate = 0; var b = File.ReadAllBytes(path); int at = 12, channels = 0, bits = 0;
        while (at + 8 <= b.Length)
        {
            var id = System.Text.Encoding.ASCII.GetString(b, at, 4); int size = BitConverter.ToInt32(b, at + 4); at += 8;
            if (id == "fmt ") { channels = BitConverter.ToInt16(b, at + 2); rate = BitConverter.ToInt32(b, at + 4); bits = BitConverter.ToInt16(b, at + 14); }
            if (id == "data") { if (channels != 1 || bits != 16) return false; x = new double[Math.Min(size, b.Length - at) / 2]; for (int i = 0; i < x.Length; i++) x[i] = BitConverter.ToInt16(b, at + i * 2) / 32768.0; return true; }
            at += size + (size & 1);
        }
        return false;
    }

    // The loudest 0.4 s, K weighted (ITU-R BS.1770), as Tools/audio/loudness.py measures it.
    static double Momentary(double[] x, int rate)
    {
        var y = (double[])x.Clone();
        double k = Math.Tan(Math.PI * 1681.974450955533 / rate), q = .7071752369554196, vh = Math.Pow(10, 3.999843853973347 / 20), vb = Math.Pow(vh, .4996667741545416), a0 = 1 + k / q + k * k;
        Filter(y, (vh + vb * k / q + k * k) / a0, 2 * (k * k - vh) / a0, (vh - vb * k / q + k * k) / a0, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
        k = Math.Tan(Math.PI * 38.13547087602444 / rate); q = .5003270373238773; a0 = 1 + k / q + k * k;
        Filter(y, 1, -2, 1, 2 * (k * k - 1) / a0, (1 - k / q + k * k) / a0);
        int n = (int)(.4 * rate); double sum = 0, best = 0;
        for (int i = 0; i < y.Length; i++) { sum += y[i] * y[i]; if (i >= n) sum -= y[i - n] * y[i - n]; if (sum > best) best = sum; }
        return -.691 + 10 * Math.Log10(best / n + 1e-12);
    }
    static void Filter(double[] v, double b0, double b1, double b2, double a1, double a2)
    {
        double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
        for (int i = 0; i < v.Length; i++) { double x = v[i], y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2; x2 = x1; x1 = x; y2 = y1; y1 = y; v[i] = y; }
    }
}
