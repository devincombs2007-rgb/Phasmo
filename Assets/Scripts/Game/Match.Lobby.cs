using Phasmo.Core;
namespace Phasmo
{
    /// <summary>The wait before a job: who is ready, what difficulty, and whether it is starting.</summary>
    public partial class Match
    {
        const byte LobbyByte = 40;
        public readonly LobbyState Crew = new LobbyState(); float crewT;
        public void LobbyTick(float dt, bool imReady, bool mic)
        {
            if (Running) return; if (Hosting) { Crew.Set(MeId, true, mic); Crew.Keep(Mates.Keys); } else Crew.Set(MeId, imReady, mic);
            if (Net == null || (crewT -= dt) > 0) return; crewT = .3f;
            if (Hosting) Net.Send(Crew.Pack(LobbyByte), false); else if (Net.Connected) Net.Send(LobbyState.PackOwn(LobbyByte, imReady, mic), false);
        }
        /// <summary>Host: warns everyone the job is about to load. Sent reliably, since it is only sent once.</summary>
        public void Starting() { Crew.Starting = true; Net?.Send(Crew.Pack(LobbyByte), true); }
        void LobbyGot(int from, byte[] d)
        {
            if (Running || d.Length == 0 || d[0] != LobbyByte || Hosting && !Mates.ContainsKey(from)) return;
            Crew.Read(d, Hosting, from, Phasmo.Core.Difficulty.Presets.Count);
        }
    }
}
