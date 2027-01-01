using System.Collections.Generic;

namespace Phasmo.Core
{
    /// <summary>Extra spoken phrases for the recognizer, paired with their meanings.</summary>
    public static class Phrasebook
    {
        public static readonly IReadOnlyList<(string phrase, Intent intent)> Lines = Build();

        static IReadOnlyList<(string, Intent)> Build()
        {
            var lines = new List<(string, Intent)>
            {
                ("yo ghost", Intent.Hello),
                ("what's up spirit", Intent.Hello),
                ("hey old haint", Intent.Hello),
                ("evenin' ghost", Intent.Hello),
                ("good morning spirit", Intent.Hello),

                ("any spirits around", Intent.AreYouHere),
                ("got a ghost in here", Intent.AreYouHere),
                ("any haints in this holler", Intent.AreYouHere),
                ("anybody on the other side", Intent.AreYouHere),
                ("ghost you still with us", Intent.AreYouHere),

                ("ghost you up in the loft", Intent.WhereAreYou),
                ("you back yonder by the barn", Intent.WhereAreYou),
                ("which side of me are you on spirit", Intent.WhereAreYou),
                ("you behind me ghost", Intent.WhereAreYou),
                ("how close did ya get", Intent.WhereAreYou),

                ("how many birthdays did you get", Intent.HowOld),
                ("you just a kid", Intent.HowOld),
                ("did you make it to twenty", Intent.HowOld),
                ("you a young'un", Intent.HowOld),
                ("were you grown when you passed", Intent.HowOld),

                ("what did you in", Intent.HowDied),
                ("did you drown", Intent.HowDied),
                ("was it the fever that got you", Intent.HowDied),
                ("what put you in the ground", Intent.HowDied),
                ("did somebody do you in", Intent.HowDied),

                ("how long since you passed", Intent.HowLongDead),
                ("when was your funeral", Intent.HowLongDead),
                ("how many winters since they buried you", Intent.HowLongDead),
                ("what year did you pass on", Intent.HowLongDead),
                ("been in the ground long", Intent.HowLongDead),

                ("what'd folks call you", Intent.WhoAreYou),
                ("what should i call you", Intent.WhoAreYou),
                ("whose voice is that", Intent.WhoAreYou),
                ("you a fella or a lady", Intent.WhoAreYou),
                ("which one of the family are you", Intent.WhoAreYou),

                ("what the hell are you after", Intent.WhatDoYouWant),
                ("what'll settle your soul", Intent.WhatDoYouWant),
                ("you fixing to run us off", Intent.WhatDoYouWant),
                ("what can i do for you", Intent.WhatDoYouWant),
                ("what keeps you tied to this place", Intent.WhatDoYouWant),

                ("tip that chair over for me", Intent.GiveSign),
                ("toss a cup across the room", Intent.GiveSign),
                ("let me know you're in here", Intent.GiveSign),
                ("give us a little hint spirit", Intent.GiveSign),
                ("if you're real move the damn thing", Intent.GiveSign),

                ("rap twice on the wall", Intent.Knock),
                ("give us three raps", Intent.Knock),
                ("pound on the floor", Intent.Knock),
                ("beat on that door", Intent.Knock),
                ("one good thud for yes", Intent.Knock),

                ("ghost cut the lights", Intent.Lights),
                ("make that lamp flash", Intent.Lights),
                ("dim that bulb for me", Intent.Lights),
                ("kill the lights spirit", Intent.Lights),
                ("can you make the lights dance", Intent.Lights),

                ("swing that door for me", Intent.Door),
                ("give that door a shove", Intent.Door),
                ("rattle that doorknob", Intent.Door),
                ("pull the door to ghost", Intent.Door),
                ("crack that door a hair spirit", Intent.Door),

                ("put pen to paper", Intent.Write),
                ("leave your initials", Intent.Write),
                ("jot it down for me", Intent.Write),
                ("fill a page for us", Intent.Write),
                ("leave a message in the journal", Intent.Write),

                ("let's get a look at you", Intent.ShowYourself),
                ("can we see you spirit", Intent.ShowYourself),
                ("get in the picture ghost", Intent.ShowYourself),
                ("quit hiding and face me", Intent.ShowYourself),
                ("step into view", Intent.ShowYourself),

                ("get the hell out", Intent.Leave),
                ("go on git", Intent.Leave),
                ("leave me be", Intent.Leave),
                ("be on your way spirit", Intent.Leave),
                ("quit haunting this place", Intent.Leave),

                ("you ain't got the guts", Intent.Taunt),
                ("you call that a haunting", Intent.Taunt),
                ("you're all bark and no bite", Intent.Taunt),
                ("chickenshit ghost", Intent.Taunt),
                ("i've seen scarier shadows", Intent.Taunt),

                ("you can let go now", Intent.Kind),
                ("rest easy spirit", Intent.Kind),
                ("we're on your side spirit", Intent.Kind),
                ("you've suffered enough", Intent.Kind),
                ("we'll tell your story", Intent.Kind),

                ("shit it moved", Intent.Scared),
                ("it's right behind me", Intent.Scared),
                ("oh hell no", Intent.Scared),
                ("something grabbed my ankle", Intent.Scared),
                ("jesus that face", Intent.Scared),

                ("did you grow up here", Intent.ThisYourHouse),
                ("was this place yours", Intent.ThisYourHouse),
                ("did your folks build this house", Intent.ThisYourHouse),
                ("were you raised here", Intent.ThisYourHouse),
                ("did you call this place home", Intent.ThisYourHouse),

                ("did you pass on", Intent.AreYouDead),
                ("you still breathing spirit", Intent.AreYouDead),
                ("are you among the living", Intent.AreYouDead),
                ("you a haint", Intent.AreYouDead),
                ("did they bury you", Intent.AreYouDead),

                ("you fixing to hurt me", Intent.HurtUs),
                ("you out for blood", Intent.HurtUs),
                ("are we next ghost", Intent.HurtUs),
                ("you aiming to do us in", Intent.HurtUs),
                ("are you hunting us", Intent.HurtUs),

                ("just you haunting this place", Intent.Alone),
                ("got any company spirit", Intent.Alone),
                ("any more spirits with you", Intent.Alone),
                ("you the only ghost in here", Intent.Alone),
                ("any other haints around", Intent.Alone),
            };

            // Only count a surname call as Named when it matches the current ghost.
            foreach (string last in GhostIdentity.AllLast)
            {
                string surname = last.ToLowerInvariant();
                lines.Add(("miss " + surname, Intent.Name));
                lines.Add(("mister " + surname, Intent.Name));
            }
            return lines.AsReadOnly();
        }
    }
}
