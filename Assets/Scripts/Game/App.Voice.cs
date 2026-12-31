using System.Linq;
namespace Phasmo
{
    /// <summary>Who hears you and how loud you hear them: a settings page, reached from the pause and crew menus.</summary>
    public partial class App
    {
        const int VoiceTab = 7;   // last in App.Settings.cs's Tabs
        void VoiceRows()
        {
            var v = VoiceChat.I;
            Choose("My mic to the crew", v.MicMuted ? "Muted" : "On", d => v.MicMuted = !v.MicMuted, "Muted, your friends can't hear you. The ghost still can.");
            if (net == null || match == null) return;
            foreach (var m in match.Mates.Values.Where(m => m.Id != match.MeId).OrderBy(m => m.Id))
            {
                var name = m.Name;
                Choose(name, v.People.Label(name), d => v.Turn(name, d), "Changes only what you hear.");
            }
        }
        /// <summary>The way in from a menu, when there is a crew to talk to.</summary>
        void VoiceRow() { if (net != null) Add("Voice chat", () => { Open(Panel.Settings); tab = VoiceTab; }, "Mute your mic, or turn one person down."); }
    }
}
