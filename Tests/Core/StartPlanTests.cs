using System;
using Phasmo.Core;
static class StartPlanTests
{
    public static void Run(Action<bool, string> ok)
    {
        var p = StartPlan.Next(0, "", false, "");
        ok(p.Safe == 0 && p.Describe() == "full picture" && Array.TrueForAll(StartPlan.Parts, p.Allows), "a clean start asks for everything");
        p = StartPlan.Next(0, "", true, StartPlan.Fog);
        ok(p.Safe == 0 && !p.Allows(StartPlan.Fog) && p.Allows(StartPlan.Bounce) && p.Saved == StartPlan.Fog, "closed while one part came on: only that part is left off");
        var q = StartPlan.Next(p.Safe, p.Saved, false, "");
        ok(q.Safe == 0 && !q.Allows(StartPlan.Fog), "what closed it stays off");
        q = StartPlan.Next(p.Safe, p.Saved, true, StartPlan.Bounce);
        ok(q.Safe == 2 && !q.Allows(StartPlan.Skin) && !q.Allows(StartPlan.Mirrors) && q.Off.Count == 2, "closed twice: as little as it can");
        p = StartPlan.Next(0, "", true, "");
        ok(p.Safe == 1 && !p.Allows(StartPlan.Bounce) && !p.Allows(StartPlan.Reflections) && p.Allows(StartPlan.Fog) && p.Allows(StartPlan.Mirrors), "closed while loading: a lighter start");
        ok(StartPlan.Next(p.Safe, p.Saved, true, "").Safe == 2 && StartPlan.Next(2, "", true, "").Safe == 2, "lighter still, and no further");
    }
}
