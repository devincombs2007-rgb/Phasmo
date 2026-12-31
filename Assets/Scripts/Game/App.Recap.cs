using System.Linq;
using Phasmo.Core;
using UnityEngine;
namespace Phasmo
{
    /// <summary>The page behind the results: the night in order, and who earned what for it.</summary>
    public partial class App
    {
        const int StoryRows = 17; bool storyOpen; int storyAt;

        bool StoryReady => match != null && match.Story != null && match.Story.Count > 0;
        void OpenStory() { storyOpen = true; storyAt = 0; pageT = 0; }
        /// <summary>True while the story is up and has the pad.</summary>
        bool StoryInput(Nav nav)
        {
            if (!storyOpen) return false;
            int last = StoryReady ? Mathf.Max(0, match.Story.Lines(Who).Count - StoryRows) : 0;
            if (nav.Back || nav.Start || nav.Ok && pageT > .25f) { storyOpen = false; pageT = 1.2f; Click(); }
            else if (nav.Up && storyAt > 0) { storyAt--; Tick(); }
            else if (nav.Down && storyAt < last) { storyAt++; Tick(); }
            return true;
        }
        string Who(int id) => match.Mates.TryGetValue(id, out var m) ? m.Name : "Someone";

        void DrawStory()
        {
            Sheet(120, 1680, "Story of the night"); if (!StoryReady) return;
            var lines = match.Story.Lines(Who);
            for (int i = 0; i < StoryRows && storyAt + i < lines.Count; i++) Ui.Text(lines[storyAt + i], 170, 250 + i * 40, 900, 28, Ui.Bone);
            if (storyAt > 0) Ui.Text("earlier above", 900, 214, 200, 22, Ui.Dim);
            if (storyAt + StoryRows < lines.Count) Ui.Text("more below", 170, 250 + StoryRows * 40, 300, 22, Ui.Dim);
            float y = 250;
            foreach (var (title, player, why) in match.Story.Awards())
            {
                Ui.Text(title, 1160, y, 600, 34, Ui.Red); Ui.Text(Who(player), 1160, y + 40, 600, 32, Ui.Bone, Hand); Ui.Text(why, 1160, y + 78, 600, 22, Ui.Dim); y += 112;
                if (y > 860) break;
            }
            Ui.Hints(130, Ui.HintLine, ("B", "Back"), ("D-pad", "Scroll"));
        }
    }
}
