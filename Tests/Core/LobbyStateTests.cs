using System;
using System.Linq;
using Phasmo.Core;
static class LobbyStateTests
{
    public static void Run(Action<bool, string> ok)
    {
        var host = new LobbyState { Difficulty = 2 }; var ids = new[] { 0, 1, 2 };
        ok(host.Waiting(ids).SequenceEqual(new[] { 1, 2 }), "nobody ready yet");
        ok(host.Read(LobbyState.PackOwn(40, true, false), true, 1, 3) && host.Ready(1) && !host.Mic(1), "joiner marks ready");
        ok(!host.Read(LobbyState.PackOwn(40, true, true), true, 0, 3) && !host.Read(LobbyState.PackOwn(40, true, true), true, -1, 3), "joiner can't speak for the host");
        ok(host.Waiting(ids).SequenceEqual(new[] { 2 }), "one left");
        host.Set(0, true, true); host.Set(2, false, true); host.Starting = true;
        var guest = new LobbyState();
        ok(guest.Read(host.Pack(40), false, 0, 3) && guest.Difficulty == 2 && guest.Starting && guest.Ready(1) && !guest.Ready(2) && guest.Mic(2) && guest.Mic(0), "the list reaches joiners");
        ok(!host.Read(host.Pack(40), true, 1, 3), "host ignores a list from a joiner");
        ok(!guest.Read(LobbyState.PackOwn(40, true, true), false, 0, 3), "joiner ignores own-line packets");
        var bad = host.Pack(40); Array.Resize(ref bad, bad.Length - 1); ok(!guest.Read(bad, false, 0, 3) && !guest.Read(new byte[] { 40 }, false, 0, 3) && !guest.Read(null, false, 0, 3), "short packets dropped");
        var far = host.Pack(40); far[2] = 9; ok(!guest.Read(far, false, 0, 3) && guest.Difficulty == 2, "unknown difficulty dropped");
        host.Keep(new[] { 0, 1 }); ok(!host.Heard(2) && host.Heard(1), "leavers are forgotten");
    }
}
