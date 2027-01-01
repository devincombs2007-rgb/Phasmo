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
        public CaseFile(GhostIdentity who, GhostType ghost, Random rng, int map = MapBook.Farm)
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
            if (map == MapBook.EastWard)
            {
                Briefing = rng.Next(3) switch
                {
                    0 => $"The county wants the old infirmary torn down. No crew will finish the east ward. {record} The foreman says a patient by that name asked him what year it was. Find out what's still admitted there.",
                    1 => $"The county home closed its east ward and locked it with the beds still made. {record} The night watchman quit after the call board lit every bed at once. Go through it and see what you can learn.",
                    _ => $"A historical society wants to photograph the east ward before it falls in. {record} Their first visit ended when somebody behind a seclusion door gave their treasurer's home address. Check it before they go back."
                };
                Phone = rng.Next(3) switch
                {
                    0 => $"It's Marla at the county clerk's. Side door's unlocked, front sticks. If somebody asks you to sign them out, and says their name is {first}, you do not sign anything.",
                    1 => "Marla here. I sent the last fellow in at dusk. The fuses are in the cold room, and I am sorry about that. Nobody wants to move them.",
                    _ => $"This is Marla. I found the admission book. {first} has a line in it and no line out. Call me from the truck, not from inside."
                };
                Diary = rng.Next(3) switch
                {
                    0 => $"Night shift. Counted the ward at two and got one over. Counted again and got {first}'s bed made up and warm.",
                    1 => "Night shift. The tub tap ran by itself. I shut it off and somebody under the water said thank you.",
                    _ => $"Night shift. Sister says stop writing {first} on the board. I have not written on the board since Lent."
                };
                Letter = rng.Next(3) switch
                {
                    0 => $"Dear Mother, they say I am much improved and may come home when {first} does. I do not know who that is. Please ask them.",
                    1 => "Dear Mother, the doctor moved me to the quiet room for my own good. It is not quiet. Please bring my shoes.",
                    _ => "Dear Mother, do not come Sunday. Last Sunday you came twice and one of you would not leave."
                };
                Newspaper = rng.Next(3) switch
                {
                    0 => $"FROM OUR FILES — {record} The county infirmary declined to say which ward, or whether the bed has since been filled.",
                    1 => $"COUNTY NOTES — {record} The infirmary board asks families to collect belongings. Several trunks remain unclaimed in the linen room.",
                    _ => $"LOOKING BACK — {record} An attendant recalled that the call bell for that bed rang through the following winter."
                };
                ChildNote = rng.Next(3) switch
                {
                    0 => $"A page from an admission chart. Under REMARKS, in pencil, over and over: {first} is not asleep.",
                    1 => "A menu card. On the back: if the lamp at the end goes out, do not walk to it. Let it come back by itself.",
                    _ => $"A paper slip from a bed rail. It says {first}, and under that, today's date."
                };
            }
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
