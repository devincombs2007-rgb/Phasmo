using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The noises, small lights and rats of a map that isn't the farm, read from its layout file.</summary>
    public partial class Homestead
    {
        Vector3[][] runs;
        Vector3[][] Runs => runs ?? (runs = w.House.Farm ? RatRuns : (w.House.rats ?? new RunDef[0]).Select(r => new[] { new Vector3(r.x0, r.y0, r.z0), new Vector3(r.x1, r.y1, r.z1) }).ToArray());
        Hum[] OwnHums() => w.House.Farm ? Nightlife.Hums : (w.House.hums ?? new HumDef[0]).Select(d => new Hum(d.clip, d.x, d.y, d.z, d.volume, d.range, d.mains)).ToArray();
        Stir[] OwnStirs() => w.House.Farm ? null : (w.House.stirs ?? new StirDef[0]).Select(d => new Stir(d.x, d.y, d.z, d.min, d.max, d.volume, d.range, d.reach, d.clips)).ToArray();
        void OwnLamps()
        {
            foreach (var g in w.House.glows ?? new GlowDef[0]) Kindle(transform, new Vector3(g.x, g.y, g.z), LightType.Point, new Color(g.r, g.g, g.b), g.power, g.range, g.mains, g.waver, 0, g.haze, g.bulb);
        }
    }
}
