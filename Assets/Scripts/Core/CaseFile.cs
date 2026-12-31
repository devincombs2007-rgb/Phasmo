using System;
using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>A listing agent's call and four scraps from an unsold Kentucky farmhouse.</summary>
    public sealed class CaseFile
    {
        public string Briefing { get; }
        public string Phone { get; }
        public string Diary { get; }
        public string Letter { get; }
        public string Newspaper { get; }
        public string ChildNote { get; }
        public IReadOnlyList<string> Notes { get; }

        // Keep the type out of both the wording and the random choices.
        public CaseFile(GhostIdentity who, GhostType ghost, Random rng)
        {
            string name = who.Full;
            string first = who.First;
            string years = who.YearsDead + (who.YearsDead == 1 ? " year ago" : " years ago");
            string record = $"{name}, age {who.Age}, {Cause(who.Death)} {years}.";
            Briefing = rng.Next(5) switch
            {
                0 => $"The bank dropped the price again on a farmhouse in eastern Kentucky. Nobody will sign. {record} The last buyer found that name on the line where his ought to go. Find out what's still there.",
                1 => $"An eastern Kentucky farmhouse has been for sale through three hay cuttings. {record} Folks like the place until they see the kitchen window in the listing photos. Take a look from the road before you go in.",
                2 => $"Nobody will buy the old farmhouse up the creek in eastern Kentucky. {record} Every survey puts the house a little closer to the road. The stone steps haven't moved. See what you can learn.",
                3 => $"The owners of an eastern Kentucky farmhouse can't get it sold. {record} The place has been empty for months, but the rural carrier still picks up outgoing mail. Check the house for evidence.",
                _ => $"Four buyers have backed out of the same eastern Kentucky farmhouse. {record} Each buyer asked the agent the same thing on the way out. Who else has a key? Find out before the next showing."
            };
            Phone = rng.Next(5) switch
            {
                0 => $"It's Jo with the listing. Key's under the blue pot. Listen, if somebody tells you they're {first}, don't go saying I sent you. I already made that mistake once.",
                1 => "Jo here. Come in off the county road, past the feed store. I left my good coat on a kitchen chair. If it's still warm, just leave it.",
                2 => $"It's Jo. I've got a couple coming over from London in the morning. I'd like to tell them why the mailbox says {who.Last} again. Call me when you're clear of there.",
                3 => "Hey, it's Jo from the realty office. I put the lockbox back on this morning. Had to get it out of the house first. I know how that sounds.",
                _ => "This is Jo. You can park where the gravel quits. I'll cover the bill even if you only stay ten minutes. That's about as long as I lasted."
            };
            Diary = rng.Next(5) switch
            {
                0 => $"Set out the good plates for Sunday. Counted an extra one when I washed up. In the grease on the back somebody had put {first}.",
                1 => "Woke up early enough to see the fog lift off the bottom land. Out in the wet grass there was a dry place the exact shape of our kitchen.",
                2 => $"Took {first}'s picture down to patch the nail hole. There's another nail hole behind every face in it.",
                3 => "Got the electric bill straightened out in town. The lady showed me the old account. Somebody's been paying it a nickel at a time.",
                _ => $"Couldn't sleep. I sat up counting the cars on the parkway. At daylight I found the count in the margin here, in pencil."
            };
            Letter = rng.Next(5) switch
            {
                0 => $"Dear Lou, I sent the quilt on to you. Unpick the corner with {first}'s initials before you put it on a bed. I should have done that myself. Love, Jean",
                1 => "Lou, send the spare key back to me at the post office. Last time you mailed it here I got the envelope all right. It was sealed up empty. Jean",
                2 => $"Dear Lou, the county clerk found the paper on {name}. She asked who had signed for the copy yesterday. I hadn't been to town since Easter. Jean",
                3 => "Lou, I sold the milk cow and the little trailer. I can't sell the table. Every time somebody comes after it we can't get it through the door it came in. Love, Jean",
                _ => $"Dear Lou, I found that roll of film at the drugstore in town. The prints came out fine. There's one of me holding a picture of {first} I haven't seen in my life. Jean"
            };
            Newspaper = rng.Next(5) switch
            {
                0 => $"FROM OUR FILES — {record} The family asked that the lane be left clear for kin. The lane has since been closed to traffic.",
                1 => $"COUNTY RECORDS — {record} A correction to last week's column gives the family's address as the farmhouse at the end of the gravel road.",
                2 => $"LOOKING BACK — {record} A reader has supplied a photograph of the home place. No one has identified the figure at the fence.",
                3 => $"LOCAL HISTORY — {record} The county library requests the return of the bound volume covering that week. It was last seen in the map room.",
                _ => $"NOTICE TO READERS — {record} The notice printed in yesterday's edition was taken from an old issue. We regret the error."
            };
            ChildNote = rng.Next(5) switch
            {
                0 => $"I put {first} in my picture of the house. I had to get another paper for the part I couldn't see.",
                1 => "Rule for sardines. If you find everybody and somebody is still counting you have to go outside.",
                2 => $"I made a place card for {first} too. It's the one folded up real little so it will fit under the door.",
                3 => "I can see the school bus from my bed. Today I saw me get on it. I stayed home with a cold.",
                _ => $"I asked {first} how far it is to town. We walked all the way to the gate and we were still on the porch."
            };
            Notes = Array.AsReadOnly(new[] { Diary, Letter, Newspaper, ChildNote });
        }

        static string Cause(string death) => death switch
        {
            "fire" => "died in a fire",
            "water" => "died in the water",
            "sickness" => "died after a sickness",
            "murder" => "was murdered",
            "hunger" => "died of hunger",
            _ => "died"
        };
    }
}
