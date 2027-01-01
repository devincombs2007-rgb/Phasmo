using System;

namespace Phasmo.Core
{
    /// <summary>Personal remarks. Share one selector across the crew for a job or a hideout visit.</summary>
    public sealed class Script
    {
        /// <summary>A confirmed find, a keepsake touched, a teammate lost, your shot, a long van wait or first entry.</summary>
        public enum When
        {
            None, Surge, KillingCold, SpiritVoice, GraveScript, Handprints, DriftingLights,
            SinkholePlumb, AshSifter, SupperSpike, GraveBobbin, HushGourd,
            TeammateDied, Scored, Missed, Waiting, Farm, EastWard
        }

        /// <summary>One take, recorded only by the indicated member of Cast.</summary>
        public readonly struct Line
        {
            public readonly int Look;
            public readonly When Trigger;
            public readonly string Id, Text;

            internal Line(int look, When trigger, (string id, string text) take)
            {
                Look = look;
                Trigger = trigger;
                Id = take.id;
                Text = take.text;
            }
        }

        // Keep each voice's takes together and the (id, text) pairs readable by the recording tool.
        public static readonly Line[] Lines =
        {
            // Older man. A handyman who looks after the crew.
            new(0, When.Surge, ("surge1", "Five. Even bad wiring's got better manners.")),
            new(0, When.KillingCold, ("cold1", "Below freezing. That'll bust a pipe.")),
            new(0, When.SpiritVoice, ("answer1", "Well, I reckon that was meant for me.")),
            new(0, When.GraveScript, ("ink1", "Well, now. That's fresh ink.")),
            new(0, When.Handprints, ("prints1", "Big old palm. Worked with those hands.")),
            new(0, When.DriftingLights, ("drift1", "Like June bugs in a jar, look at 'em.")),
            new(0, When.SinkholePlumb, ("plumb1", "Daddy's plumb line hung straight.")),
            new(0, When.AshSifter, ("sift1", "Lord, I remember emptying one of these.")),
            new(0, When.SupperSpike, ("spike1", "Best get my tetanus shot up to date.")),
            new(0, When.GraveBobbin, ("bobbin1", "My wife used to keep these in a biscuit tin.")),
            new(0, When.HushGourd, ("gourd1", "We used to dip well water with these.")),
            new(0, When.TeammateDied, ("fallen1", "Rest easy, friend. I'll tell your folks.")),
            new(0, When.TeammateDied, ("fallen2", "Should've been me in there.")),
            new(0, When.TeammateDied, ("fallen3", "Lord, get the rest of us home.")),
            new(0, When.Scored, ("bucket1", "That's how we did it on a gravel drive.")),
            new(0, When.Scored, ("bucket2", "Elbow still works, anyhow.")),
            new(0, When.Missed, ("miss1", "That would've gone in back in '82.")),
            new(0, When.Missed, ("miss2", "Hand me my good glasses.")),
            new(0, When.Waiting, ("van1", "There's coffee in my thermos if you want any.")),
            new(0, When.Waiting, ("van2", "Ought to check that left rear tire.")),
            new(0, When.Waiting, ("van3", "I get stiff sitting. Y'all about ready?")),
            new(0, When.Farm, ("farm1", "My aunt put up peaches in a cellar like this.")),
            new(0, When.Farm, ("farm2", "Good bones on this old place. Shame.")),
            new(0, When.EastWard, ("east1", "Brought my mother flowers here once.")),
            new(0, When.EastWard, ("east2", "Never did get that ether smell out.")),

            // Woman in leather. Gives orders, keeps score, hates losing people.
            new(1, When.Surge, ("surge2", "Meter hit five. Mark it.")),
            new(1, When.KillingCold, ("cold2", "Below freezing. Get a shot of the readout.")),
            new(1, When.SpiritVoice, ("answer2", "We got an answer. Cut the radio.")),
            new(1, When.GraveScript, ("ink2", "Book's signed. Leave it open.")),
            new(1, When.Handprints, ("prints2", "Handprint. Get the shot before it fades.")),
            new(1, When.DriftingLights, ("drift2", "Lights on the feed. Hold that angle.")),
            new(1, When.SinkholePlumb, ("plumb2", "All right, lead. I'll decide if I follow.")),
            new(1, When.AshSifter, ("sift2", "Hell. Ash in the cuffs again.")),
            new(1, When.SupperSpike, ("spike2", "Sharp end away from me. Good.")),
            new(1, When.GraveBobbin, ("bobbin2", "Snag my jacket and you're kindling.")),
            new(1, When.HushGourd, ("gourd2", "Fine. You get one shake.")),
            new(1, When.TeammateDied, ("fallen4", "One down. Everybody else, check in.")),
            new(1, When.TeammateDied, ("fallen5", "Damn it. I promised I'd get you out.")),
            new(1, When.TeammateDied, ("fallen6", "Nobody else dies on my watch.")),
            new(1, When.Scored, ("bucket3", "Pay up.")),
            new(1, When.Scored, ("bucket4", "Your turn. Take a step back.")),
            new(1, When.Missed, ("miss3", "Again. Same spot.")),
            new(1, When.Missed, ("miss4", "Laugh it up. I'm keeping score.")),
            new(1, When.Waiting, ("van4", "Keys stay with me.")),
            new(1, When.Waiting, ("van5", "Any longer and I'm billing overtime.")),
            new(1, When.Waiting, ("van6", "Last one back coils the cables.")),
            new(1, When.Farm, ("farm3", "Farm rule. Nobody goes below ground alone.")),
            new(1, When.Farm, ("farm4", "I'll take the cellar. I draw the line at cribs.")),
            new(1, When.EastWard, ("east3", "Two seclusion rooms. Check both.")),
            new(1, When.EastWard, ("east4", "Skip admissions. Straight to the morgue.")),

            // Young man. Plays to an audience until he really needs one.
            new(2, When.Surge, ("surge3", "Dude, five! This thing even go to six?")),
            new(2, When.KillingCold, ("cold3", "Freezing. Great. My jacket's in the van.")),
            new(2, When.SpiritVoice, ("answer3", "Oh, man. I had no follow-up ready.")),
            new(2, When.GraveScript, ("ink3", "Yo, we got an autograph!")),
            new(2, When.Handprints, ("prints3", "Am I supposed to high-five that?")),
            new(2, When.DriftingLights, ("drift3", "Those little lights are kinda sick on camera.")),
            new(2, When.SinkholePlumb, ("plumb3", "Fishing for dead people. Cool, cool.")),
            new(2, When.AshSifter, ("sift3", "Aw, dude. Please be wood ash.")),
            new(2, When.SupperSpike, ("spike3", "Why'd I grab the pointy end?")),
            new(2, When.GraveBobbin, ("bobbin3", "Bet I can get this whole thing unwound.")),
            new(2, When.HushGourd, ("gourd3", "I just put my ear up to it. Why?")),
            new(2, When.TeammateDied, ("fallen7", "Hey, get up. Dude, come on.")),
            new(2, When.TeammateDied, ("fallen8", "I was just talking to you.")),
            new(2, When.TeammateDied, ("fallen9", "Someone say something. Anybody.")),
            new(2, When.Scored, ("bucket5", "Tell me somebody filmed that.")),
            new(2, When.Scored, ("bucket6", "That's it. I'm going pro.")),
            new(2, When.Missed, ("miss5", "That was a pass. Where were you?")),
            new(2, When.Missed, ("miss6", "Okay, delete that one.")),
            new(2, When.Waiting, ("van7", "Do we get gas station nachos after this?")),
            new(2, When.Waiting, ("van8", "Dibs on the cord. My phone's at two percent.")),
            new(2, When.Waiting, ("van9", "Who left half a burrito in here?")),
            new(2, When.Farm, ("farm5", "Bet this farm gets half a bar on a good day.")),
            new(2, When.Farm, ("farm6", "Man, I used to dare kids to come in here.")),
            new(2, When.EastWard, ("east5", "You think they still charge you for parking?")),
            new(2, When.EastWard, ("east6", "So if I faint, I get a bed, right?")),

            // Woman in a hoodie. Notices tiny details and talks to the dead.
            new(3, When.Surge, ("surge4", "All five lit up. Was that hard to do?")),
            new(3, When.KillingCold, ("cold4", "Past freezing. Are you cold too?")),
            new(3, When.SpiritVoice, ("answer4", "I heard you. Take your time.")),
            new(3, When.GraveScript, ("ink4", "You press so hard when you write.")),
            new(3, When.Handprints, ("prints4", "My fingers almost fit yours.")),
            new(3, When.DriftingLights, ("drift4", "Little moons. I can only see you on the screen.")),
            new(3, When.SinkholePlumb, ("plumb4", "Is that how far down you fell?")),
            new(3, When.AshSifter, ("sift4", "I'm sorry. I got some of you on my sleeve.")),
            new(3, When.SupperSpike, ("spike4", "Did they set a place for you?")),
            new(3, When.GraveBobbin, ("bobbin4", "Whose hair is wound in with the thread?")),
            new(3, When.HushGourd, ("gourd4", "Can you hear me through the shell?")),
            new(3, When.TeammateDied, ("fallen10", "If you're still here, stay close to me.")),
            new(3, When.TeammateDied, ("fallen11", "I'll keep talking so you can find me.")),
            new(3, When.TeammateDied, ("fallen12", "You can haunt me. I won't mind.")),
            new(3, When.Scored, ("bucket7", "I like that little sigh the net makes.")),
            new(3, When.Scored, ("bucket8", "Funny. It goes in when I stop counting.")),
            new(3, When.Missed, ("miss7", "I should get my sleeves out of the way.")),
            new(3, When.Missed, ("miss8", "Can everybody look away for a second?")),
            new(3, When.Waiting, ("van10", "I keep counting heads in the mirror.")),
            new(3, When.Waiting, ("van11", "The van hums in the same key as my fridge.")),
            new(3, When.Waiting, ("van12", "I drew us all in the dust on the dash.")),
            new(3, When.Farm, ("farm7", "Do you still sleep in the nursery?")),
            new(3, When.Farm, ("farm8", "I smell apples. Did you keep them downstairs?")),
            new(3, When.EastWard, ("east7", "Were you waiting for visiting hours?")),
            new(3, When.EastWard, ("east8", "I can read to you if you can't sleep.")),
        };

        public static When Entered(int map) => map switch
        {
            MapBook.Farm => When.Farm,
            MapBook.EastWard => When.EastWard,
            _ => When.None
        };

        // The two runs of finds and keepsakes in When follow the corresponding Core enums.
        public static When Found(Evidence clue) => (uint)clue <= (uint)Evidence.DriftingLights
            ? When.Surge + (int)clue : When.None;
        public static When Touched(CursedItem item) => (uint)item <= (uint)CursedItem.HushGourd
            ? When.SinkholePlumb + (int)item : When.None;

        public static string Text(string id)
        {
            foreach (var line in Lines) if (line.Id == id) return line.Text;
            return null;
        }

        // Findings, keepsakes and entrances are once per job. Makes and misses share a timer.
        public static float Cooldown(When when) => when switch
        {
            When.TeammateDied => 20,
            When.Scored or When.Missed => 30,
            When.Waiting => 150,
            _ => float.PositiveInfinity
        };

        const int Count = (int)When.EastWard + 1;
        readonly float[] ready = new float[Count];
        readonly int[] turns = new int[Count];
        float quietUntil;

        // Vary the first take between jobs, then rotate without immediate repeats.
        public Script(Random random = null)
        {
            if (random != null)
                for (int i = 0; i < Count; i++) turns[i] = random.Next();
        }

        /// <summary>Refresh during audible clues, speech, warnings or hunts. Call before Pick.</summary>
        public void Heard(Cue cue, float now)
        {
            if (!(now >= 0) || float.IsInfinity(now)) return;
            if (cue is Cue.Evidence or Cue.Voice or Cue.Radio or Cue.HuntWarning or Cue.GhostSteps or Cue.GhostNear or Cue.PrivateScare)
                quietUntil = Math.Max(quietUntil, now + 3);
        }

        /// <summary>Try a live event at time now in seconds. Null means silence, with no take consumed.</summary>
        public string Pick(int look, When when, float now)
        {
            if ((uint)look >= Cast.Models.Length || when == When.None || (uint)when >= Count ||
                !(now >= quietUntil) || float.IsInfinity(now)) return null;

            int timer = (int)(when == When.Missed ? When.Scored : when);
            if (now < ready[timer]) return null;

            int first = 0, count = 0;
            foreach (var line in Lines)
            {
                if (line.Look == look && line.Trigger == when) count++;
                else if (count > 0) break;
                else first++;
            }
            if (count == 0) return null;
            int turn = turns[(int)when] % count;
            turns[(int)when] = (turn + 1) % count;
            ready[timer] = now + Cooldown(when);
            quietUntil = now + Chatter.Gap;
            return Lines[first + turn].Id;
        }
    }
}
