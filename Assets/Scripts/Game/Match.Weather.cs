using Phasmo.Core;
using UnityEngine;
using Random = UnityEngine.Random;
namespace Phasmo
{
    /// <summary>The night outside. The host runs the fronts, rolls power cuts and strikes; everyone else is told.</summary>
    public partial class Match
    {
        public WeatherKind Sky; public float Rain, Gale, Fog, OutdoorC = 3; Weather weather; Skies skies; float skyT;
        /// <summary>How much of a voice out in the open is lost to the rain and wind.</summary>
        float VoiceMask => .48f * Rain + .36f * Gale;

        void WeatherBegin(int seed)
        {
            var first = JobSetup.Sky(seed); weather = Hosting ? first : null; skyT = 0;
            TakeSky(first.Kind, first.Rain, first.Wind, first.Fog, first.OutdoorC); skies = Skies.Create(this);
            if (Sky == WeatherKind.RedSky) Toast("The sky came up red. Whatever is in there is wide awake tonight.");
        }
        void TakeSky(WeatherKind kind, float rain, float wind, float fog, float outdoor)
        {
            Sky = kind; Rain = rain; Gale = wind; Fog = fog; OutdoorC = outdoor; if (Known != null) { Known.OutdoorC = outdoor; Known.RedSky = kind == WeatherKind.RedSky; }
        }
        Fx SkyFx() => new Fx { K = Msg.Sky, A = (int)weather.Kind, X = weather.Rain, Y = weather.Wind, Z = weather.Fog, W = weather.OutdoorC };

        void WeatherTick(float dt)
        {
            weather.Tick(dt);
            if (weather.Flash) Emit(new Fx { K = Msg.Bolt, W = weather.ThunderDelay });
            if (World.I.Power && weather.PowerCutChance > 0 && Random.value < weather.PowerCutChance)
            {
                Emit(new Fx { K = Msg.Power, A = 0 }); Emit(new Fx { K = Msg.Toast, A = -1, S = "The weather took the power out. The fuse box is in the utility room." });
                Note(RecapKind.PowerCut);
            }
            if ((skyT -= dt) <= 0 || weather.Kind != Sky) { skyT = 2; Emit(SkyFx()); }
        }
    }
}
