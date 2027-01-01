using System;

namespace Phasmo.Core
{
    /// <summary>The dominant outdoor conditions at the farmhouse.</summary>
    public enum WeatherKind { Clear, Fog, Rain, Thunderstorm, HardFreeze, Wind, RedSky }

    /// <summary>Seeded night weather with slow fronts and single-tick lightning cues.</summary>
    public sealed class Weather
    {
        const int Blend = 60; // Seconds for one front to replace the last.
        readonly Random rng;
        WeatherKind previous, incoming;
        double age, duration, flashIn;

        public WeatherKind Kind => age < Blend / 2 ? previous : incoming;

        // Rain, wind and fog are intensities from 0 to 1.
        public float Rain { get; private set; }
        public float Wind { get; private set; }
        public float Fog { get; private set; }
        public float OutdoorC { get; private set; }
        // Fraction of outdoor voice noise hidden from a listener.
        public float VoiceMask => .48f * Rain + .36f * Wind;

        // Chance of at least one outage during the last Tick. Roll once on the host.
        public float PowerCutChance { get; private set; }
        public bool Flash { get; private set; }
        // Seconds from this flash to its thunder. Zero when there is no flash.
        public float ThunderDelay { get; private set; }

        public Weather(Random random, WeatherKind? start = null)
        {
            rng = random ?? throw new ArgumentNullException(nameof(random));
            // About one night in eight the sky comes up red, and it stays that way until morning.
            var kind = start ?? (rng.Next(8) == 0 ? WeatherKind.RedSky : (WeatherKind)rng.Next((int)WeatherKind.Wind + 1));
            previous = incoming = (uint)kind <= (uint)WeatherKind.RedSky ? kind : WeatherKind.Clear;
            age = Blend;
            duration = Blend + rng.Next(75, 151);
            flashIn = rng.Next(8, 25);
            Sample();
        }

        // The last column is the mean number of power cuts per hour.
        static (float rain, float wind, float fog, float c, float cuts) Profile(WeatherKind kind) =>
            kind switch
            {
                WeatherKind.Fog          => (0,    .05f, .91f,  3,  0),
                WeatherKind.Rain         => (.66f, .32f, .26f,  7,  2),
                WeatherKind.Thunderstorm => (1,    .80f, .41f,  9, 12),
                WeatherKind.HardFreeze   => (0,    .17f, .13f, -8,  3),
                WeatherKind.Wind         => (0,    .95f, .04f,  4,  6),
                WeatherKind.RedSky       => (0,    .35f, .22f,  2,  6),
                _                        => (0,    .10f, 0,     8,  0)
            };

        // Storms build from rain or wind. A freeze cannot turn straight into rain.
        WeatherKind Next(WeatherKind kind)
        {
            int pick = rng.Next(3);
            if (kind == WeatherKind.RedSky) return WeatherKind.RedSky;
            switch (kind)
            {
                case WeatherKind.Clear:
                    return pick == 0 ? WeatherKind.Fog : pick == 1 ? WeatherKind.Rain : WeatherKind.Wind;
                case WeatherKind.Fog:
                    return pick == 0 ? WeatherKind.Clear : pick == 1 ? WeatherKind.HardFreeze : WeatherKind.Rain;
                case WeatherKind.Rain:
                    return pick == 0 ? WeatherKind.Fog : WeatherKind.Thunderstorm;
                case WeatherKind.Thunderstorm:
                    return pick == 0 ? WeatherKind.Wind : WeatherKind.Rain;
                case WeatherKind.HardFreeze:
                    return pick == 0 ? WeatherKind.Wind : WeatherKind.Fog;
                default:
                    return pick == 0 ? WeatherKind.Clear : pick == 1 ? WeatherKind.HardFreeze : WeatherKind.Thunderstorm;
            }
        }

        double Sample()
        {
            var a = Profile(previous);
            var b = Profile(incoming);
            float t = (float)Math.Min(1, age / Blend);
            Rain = (1 - t) * a.rain + t * b.rain;
            Wind = (1 - t) * a.wind + t * b.wind;
            Fog = (1 - t) * a.fog + t * b.fog;
            OutdoorC = (1 - t) * a.c + t * b.c;
            return (1 - t) * a.cuts + t * b.cuts;
        }

        // A long catch-up step reports only its latest flash. Limit work to one game hour.
        public void Tick(float dt)
        {
            Flash = false;
            ThunderDelay = PowerCutChance = 0;
            if (!(dt > 0) || float.IsInfinity(dt)) return;

            double left = Math.Min(dt, 3600);
            double cuts = 0;
            double rate = Sample();
            while (left > 0)
            {
                // Split at the dominant weather change, end of blend and next front.
                double end = age < Blend / 2 ? Blend / 2 : age < Blend ? Blend : duration;
                double step = Math.Min(left, end - age);
                if (Kind == WeatherKind.Thunderstorm)
                {
                    flashIn -= step;
                    while (flashIn <= 0)
                    {
                        // The next front wins a tie with a strike at the exact handover.
                        if (flashIn == 0 && age + step == Blend / 2) break;
                        Flash = true;
                        ThunderDelay = rng.Next(170, 2041) / 340f; // Distance in metres / speed of sound.
                        flashIn += rng.Next(8, 25);
                    }
                }
                age += step;
                left -= step;
                double nextRate = Sample();
                // Integrate the linear risk across this interval, even on a slow frame.
                cuts += step * (rate + nextRate) * .5;
                rate = nextRate;
                if (age >= duration)
                {
                    previous = incoming;
                    incoming = Next(previous);
                    age = 0;
                    duration = Blend + rng.Next(75, 151);
                    if (incoming == WeatherKind.Thunderstorm) flashIn = rng.Next(8, 25);
                }
            }
            PowerCutChance = (float)(1 - Math.Exp(-cuts / 3600));
        }
    }
}
