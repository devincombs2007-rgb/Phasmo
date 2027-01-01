using System;
namespace Phasmo.Core
{
    /// <summary>What the player has done so far on this job. Flags only ever turn on.</summary>
    public struct TutorialFacts
    {
        public float Turned, Walked;
        public bool Holding, Used, Torch, Inside, Journal, Marked, Asked, Hunting;
    }

    /// <summary>One short instruction at a time, ticked off by doing it. Never stops the game.</summary>
    public sealed class Tutorial
    {
        sealed class Lesson
        {
            public string Text; public Func<TutorialFacts, bool> Met; public float Limit;
            public Lesson(string text, Func<TutorialFacts, bool> met, float limit = 0) { Text = text; Met = met; Limit = limit; }
        }
        static readonly Lesson[] lessons =
        {
            new Lesson("Look around with the right stick.", f => f.Turned > 90),
            new Lesson("Walk with the left stick. Press it in to run.", f => f.Walked > 2.5f),
            new Lesson("Your gear is on the shelves in the van. Aim at something and press A to take it.", f => f.Holding),
            new Lesson("RT uses what you're holding. Y drops it. RB swaps.", f => f.Used),
            new Lesson("LB works your flashlight.", f => f.Torch),
            new Lesson("Go up to the house. A opens doors and works light switches.", f => f.Inside),
            new Lesson("Ask it something out loud, or press X and pick a question.", f => f.Asked, 40),
            new Lesson("Press View to open your journal. It shows which tool finds each clue.", f => f.Journal),
            new Lesson("Mark each clue you find with A. Crossed-out ghosts can't be the one.", f => f.Marked, 45),
            new Lesson("When you know what it is, circle it in the journal.", null, 9),
            new Lesson("Then get everyone into the van and press A at the keypad by the ramp to drive away.", null, 11),
        };
        public const string HuntText = "It's hunting. Get in a closet, or crouch behind furniture with your light off. Stay quiet.";

        const float Tick = 1.1f, Glance = .35f;
        float shown, ticked; bool hunting;
        public int Step { get; private set; }
        public static int Count => lessons.Length;
        public bool Done => Step >= lessons.Length;
        /// <summary>The current step has just been completed.</summary>
        public bool Ticked => ticked > 0 && !hunting;
        public string Text => Done ? null : hunting ? HuntText : lessons[Step].Text;

        public void Skip() { Step = lessons.Length; }

        public void Update(TutorialFacts f, float dt)
        {
            hunting = f.Hunting;
            if (Done || hunting || !(dt > 0)) return;
            if (ticked > 0) { ticked -= dt; if (ticked <= 0) Next(); return; }
            var l = lessons[Step];
            if (l.Met != null && l.Met(f))
            {
                // Something done before it was asked for is passed over without a flash of text.
                if (shown < Glance) Next(); else ticked = Tick;
                return;
            }
            shown += dt;
            if (l.Limit > 0 && shown >= l.Limit) Next();
        }
        void Next() { Step++; shown = ticked = 0; }
    }
}
