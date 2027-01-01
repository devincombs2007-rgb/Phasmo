using System;

namespace Phasmo.Core
{
    /// <summary>Where a piece of the case will be read or heard.</summary>
    public enum LoreKind { Dispatch, History, Diary, Clipping, Tip, DeathReport }

    /// <summary>One contract's shuffled calls, records, scraps, tips and reports.</summary>
    public sealed class Lore
    {
        readonly string[][] decks;
        readonly int[] used;

        public Lore(GhostType ghost, Random rng)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var file = Papers(ghost?.Name);
            decks = new[]
            {
                file.calls, file.history, file.diary, file.clippings,
                new[]
                {
                    "Find a hiding spot while the lights still work.",
                    "A lit room slows the drain on your sanity. A candle helps, too.",
                    "Try the spirit radio again with the room lights off.",
                    "Check a door with UV soon after it moves.",
                    "The EMF reader has to hit five for evidence.",
                    "For cold evidence, look for a room below 32°F (0°C).",
                    "Leave an open book where the activity keeps coming back.",
                    "Check the camcorder in night vision for floating lights.",
                    "Cut the line of sight before you hide. Keep quiet and switch off your gear.",
                    "A teammate's voice in the dark? Ask something only they could answer.",
                    "Calling a name can bring trouble even when the crew feels fine.",
                    "Smoke can buy you time if the ghost gets close during a hunt."
                },
                new[]
                {
                    "Death confirmed. The next of kin called it in yesterday.",
                    "The coroner matched the clay under the nails to a fresh grave above the farm.",
                    "Time of death withheld. The watch is still counting backward.",
                    "The recovery crew left the body's shadow behind on the kitchen wall.",
                    "Six hours after death, dispatch still picks up a heartbeat on the open line.",
                    "Personal effects returned. The keys now fit the farmhouse.",
                    "Body identified by a school photo found inside the plaster.",
                    "The coroner found fresh tobacco leaves sewn into the coat lining."
                }
            };
            // Shuffle up front so extra loading screens can't change what the crew finds.
            used = new int[decks.Length];
            foreach (var deck in decks)
            {
                for (int i = deck.Length - 1; i > 0; i--)
                {
                    int j = rng.Next(i + 1);
                    (deck[i], deck[j]) = (deck[j], deck[i]);
                }
            }
        }

        /// <summary>Draw once per event. An unknown or exhausted category returns an empty string.</summary>
        public string Next(LoreKind kind)
        {
            int i = (int)kind;
            if ((uint)i >= decks.Length || used[i] >= decks[i].Length) return string.Empty;
            return decks[i][used[i]++];
        }

        // Match by name so a reordered ghost book cannot silently swap the hints.
        static (string[] calls, string[] history, string[] diary, string[] clippings) Papers(string name) =>
            name switch
            {
                "Haint" => (
                    new[]
                    {
                        "Dispatch here. The farmer wants to know who scraped the blue off his porch ceiling.",
                        "County dispatch. The caller's out of salt. Says that's why she's out in the field.",
                        "It's dispatch. A man up the holler says the smokehouse door is blue on both sides."
                    },
                    new[]
                    {
                        "The first tenant spent a week's pay on blue paint for a porch no bigger than a bed.",
                        "When they lifted the sill, a white crust ran the full width of the door.",
                        "The farm kept two salt boxes. One for the hams and one at the foot of the bed."
                    },
                    new[]
                    {
                        "Spilled the curing salt. Whatever was coming down the hall turned back.",
                        "I painted overhead till my arms gave out. The knocking moved to the bare inch.",
                        "Left a gap in the white line for the cat. Something else came through sideways."
                    },
                    new[]
                    {
                        "Farm auction. Twenty sacks of salt sold with the house by order of the widow.",
                        "Paint store opens at midnight after three families report sky blue peeling at once.",
                        "County fair judge finds a row of bare toes pressed into a prize salt ham."
                    }),
                "Wailer" => (
                    new[]
                    {
                        "Dispatch here. I've got half the holler on hold. All asking who's crying.",
                        "County dispatch. If you hear her again, tell me. I need to get my headset off.",
                        "It's dispatch. Somebody's sobbing up by the cattle gate. The dogs are hiding."
                    },
                    new[]
                    {
                        "The last family packed wool in the window seams. They could still hear her at supper.",
                        "Folks on the next ridge used to hear bad news here a day before the preacher got it.",
                        "The place once had a dinner bell. They took it down when it started to sob."
                    },
                    new[]
                    {
                        "She started up at milking time. I came to with my cheek against the cold pail.",
                        "Made it through two verses of a hymn before I was crying right along with her.",
                        "I can hear her pulling breath between sobs. Been holding mine so I know which is me."
                    },
                    new[]
                    {
                        "Ridge residents report weeping before each of three deaths on the same road.",
                        "Farmhand treated for shock after tracing cries to an empty cattle trough.",
                        "Search called off. Woman's cries still audible from both sides of the gap."
                    }),
                "Coal Man" => (
                    new[]
                    {
                        "Dispatch here. The co-op put the lights back on. Caller says the boots slowed down.",
                        "It's dispatch. The line crew found black dust under the new fuse again.",
                        "County dispatch. Anybody down that old mine road still wear a lamp on their cap?"
                    },
                    new[]
                    {
                        "A miner once boarded here. His pay tag still hangs on the row for men underground.",
                        "The farm was last on the ridge to get power. Every room got two bulbs.",
                        "They bricked up a drift mouth below the barn. Black grit still falls out of the fuse box."
                    },
                    new[]
                    {
                        "The bulb went dim and those boots took the hall in two steps.",
                        "Washed the coal dust off the switch. My rag came back with a tooth in it.",
                        "I kept the kitchen bright all night. He took till dawn to cross it."
                    },
                    new[]
                    {
                        "Mine sealed after roof fall. One lunch pail still missing from the night shift.",
                        "Power crew finds a pit lamp wired in place of a farm fuse.",
                        "Black tracks lead out of sealed drift during county blackout."
                    }),
                "Drowned" => (
                    new[]
                    {
                        "County dispatch. The well's gone dry but I can hear a sink running on the line.",
                        "Dispatch here. When the water came back on, she said she couldn't outrun it.",
                        "It's dispatch. The creek's down. Why would somebody need a boat in the kitchen?"
                    },
                    new[]
                    {
                        "The house sits well above the flood of '57. Its high water mark is on the inside.",
                        "Three families took the handles off the taps before they went to bed.",
                        "A spring under the place was capped twice. Both crews left wet socks on the fence."
                    },
                    new[]
                    {
                        "Turned on the tap to rinse beans. The slow drag in the hall broke into a run.",
                        "Dry spell going on six weeks. I wrung a cup of creek water out of my pillow.",
                        "Held the faucet shut all night. Something on the other end kept trying to turn it."
                    },
                    new[]
                    {
                        "Plumber follows wet tracks to a dry cistern. County seeks second opinion.",
                        "Farm kitchen floods overnight. Minnows found in the flour bin.",
                        "Water board denies service to vacant farm despite meter spinning fast enough to hum."
                    }),
                "Mourner" => (
                    new[]
                    {
                        "Dispatch here. The caller was reading me a headstone when the line went dead.",
                        "County dispatch. Leave the name off the radio. That's when the trouble started.",
                        "It's dispatch. They held a wake up there years back. Somebody's still sitting up."
                    },
                    new[]
                    {
                        "At the last wake here, the preacher crossed one name out of his sermon in blood.",
                        "A funeral wreath hung on the door for forty winters. It was still green at the sale.",
                        "The farm Bible lists every death but one. A black ribbon covers that line."
                    },
                    new[]
                    {
                        "I said the name just once, to see how it sounded. Every chair turned to face me.",
                        "I quit reading the old letters aloud. First quiet night since we buried the last one.",
                        "I dust around the black veil. When I leave it be, the house does the same for me."
                    },
                    new[]
                    {
                        "Memorial cut short as reader reaches final name. Six hurt in rush for door.",
                        "Family requests a minute of silence in place of the usual roll call.",
                        "Stonecutter refuses to finish grave marker. Letters to remain under cloth."
                    }),
                "Crooked Man" => (
                    new[]
                    {
                        "Dispatch here. The caller said to look up. Way up, where the door trim splits.",
                        "County dispatch. The farmhand says he saw knees in the window over the sink.",
                        "It's dispatch. The deputy got a look at its face and barely made the truck."
                    },
                    new[]
                    {
                        "Every door frame had a greasy streak at the top where a forehead might rub.",
                        "The last owner hung feed sacks across the hall to break up the view.",
                        "The carpenter raised the lintels twice. Both times the scraping came back."
                    },
                    new[]
                    {
                        "It took all evening to get to the gate. Then it saw me and beat me to the porch.",
                        "I watched a back fold like a pocketknife to get into the kitchen.",
                        "I peeked round the jamb. The dragging stopped. Then came a run that shook the jars."
                    },
                    new[]
                    {
                        "Tracks six feet apart found where farm lane comes into view of house.",
                        "County agent attributes ceiling dents to livestock. Tenant asks how.",
                        "Surveyor reports a man stooping to pass under the barn rafters."
                    }),
                "Listener" => (
                    new[]
                    {
                        "Dispatch here. The caller says it walked right past him till he cleared his throat.",
                        "County dispatch. Keep your voice down. I heard feet coming every time I spoke.",
                        "It's dispatch. She whispered from the far bedroom. It came straight to her."
                    },
                    new[]
                    {
                        "The family learned to talk with their hands. The walls here are a foot thick.",
                        "At supper the tenants passed a slate and chalk. Nobody dared ask aloud for the beans.",
                        "There used to be a sign at the gate asking folks to cough before they came in."
                    },
                    new[]
                    {
                        "I stood in plain sight till my jaw ached. One little sigh and it knew where I was.",
                        "I whispered into the quilt. Way back in the kitchen a chair slid out.",
                        "It groped for me in broad daylight. I bit my tongue till my mouth tasted like pennies."
                    },
                    new[]
                    {
                        "Farm family flees after a word spoken in the barn brings footsteps to the door.",
                        "Doctor finds no cause for loss of speech. Patient talks freely beyond cattle gate.",
                        "County nurse reports a blind figure turning toward her whisper across the yard."
                    }),
                "Hollow Child" => (
                    new[]
                    {
                        "County dispatch. Someone's humming on the line. I remember that game from school.",
                        "It's dispatch. All the little doors are open. Even the one on the flour bin.",
                        "Dispatch here. The caller said it was her turn to hide. That was an hour ago."
                    },
                    new[]
                    {
                        "Children on this road used to stop their games when the tune started up the branch.",
                        "The family nailed every wardrobe open after the last game on a rainy Sunday.",
                        "Behind the nursery door, someone wrote the numbers one to ten until the wall was full."
                    },
                    new[]
                    {
                        "That little tune again. I felt fingers testing the gap under the wardrobe.",
                        "I found a better hiding place today. Somebody had scratched FOUND YOU inside it.",
                        "It hums through its nose like a kid with both hands over its eyes."
                    },
                    new[]
                    {
                        "School bus driver reports humming from empty seats at the farm stop.",
                        "Deputies find tiny knee prints in the dust beneath every bed.",
                        "County fair drops hiding game after a voice inside a hay bale finishes the count."
                    }),
                "Burned" => (
                    new[]
                    {
                        "Dispatch here. The smoke alarm went quiet the minute she struck a match.",
                        "County dispatch. The caller's down to one candle. She's cupping it with both hands.",
                        "It's dispatch. The fire crew smells scorched hair. Nothing shows on the heat camera."
                    },
                    new[]
                    {
                        "The kitchen wall hides a layer of charcoal. They papered right over the finger marks.",
                        "The farm paid the beekeeper in eggs for enough wax to last till spring.",
                        "After the stove fire the family kept a flame going wherever they slept."
                    },
                    new[]
                    {
                        "Each wick went black with a little puff. Each time the steps came faster.",
                        "My hand shook so hard I spilled wax in my shoe. It stayed back till the flame went.",
                        "I smell singed wool when it leans in to blow. Tonight I felt the lips."
                    },
                    new[]
                    {
                        "Family escapes farm fire. One place at the supper table still smolders.",
                        "Beekeepers donate tapers to widow who refuses to sleep by electric light.",
                        "Vigil ends in panic as every candle on the ridge goes dark in turn."
                    }),
                "Visitor" => (
                    new[]
                    {
                        "County dispatch. I've asked who lives there three times. I've got three names.",
                        "It's dispatch. The caller says it gets closer every time she asks a question.",
                        "Dispatch here. The deputy marked the room with tape. It's settled in another one."
                    },
                    new[]
                    {
                        "No one on the deed ever went by any of the names the house gives out.",
                        "The preacher moved his prayer meeting through every room trying to keep up.",
                        "When the census taker asked how many lived here, a face came through the screen."
                    },
                    new[]
                    {
                        "Yesterday it said it was seven. Today it told me it helped make the creek.",
                        "I asked what it wanted. For a second I could see all of it. I wish I couldn't.",
                        "I put a chair where it stays. Now I've got a chair in every room."
                    },
                    new[]
                    {
                        "Farm witness gives birth date a century before county records begin.",
                        "Deputy withdraws sketch after a second interview at the same address.",
                        "Strange figure appears during questions at farm. No two witnesses agree on its age."
                    }),
                "Echo" => (
                    new[]
                    {
                        "Dispatch here. I'm still in town, whatever you heard from that kitchen.",
                        "It's dispatch. I heard you ask for help twice. Same little catch in your throat.",
                        "County dispatch. He followed his wife's voice down the hall. She's here beside me."
                    },
                    new[]
                    {
                        "The family used a new supper password each night after the first false call.",
                        "Nobody worked this farm alone once the empty rooms learned the dinner call.",
                        "For years a hired hand got paid just to walk back to the house with the farmer."
                    },
                    new[]
                    {
                        "Dad called me into the dark. Same words both times, right down to the sniff.",
                        "I heard my own voice coaxing the dog inside. I had to hang on to his collar.",
                        "I asked my sister what we named the calf. She just said come here again."
                    },
                    new[]
                    {
                        "Two brothers hear each other calling from the barn while mending fence together.",
                        "Deputy hears his radio check repeated word for word from a dark bedroom.",
                        "Search crew ordered to stay in pairs after false cries for help split the line."
                    }),
                "Winter Widow" => (
                    new[]
                    {
                        "County dispatch. Furnace is running flat out and the caller can't feel her hands.",
                        "It's dispatch. She says there's frost on the inside of the window, just the one.",
                        "Dispatch here. I can hear his teeth knocking, and it's sixty degrees out there."
                    },
                    new[]
                    {
                        "The winter of the big snow, one lamp stayed lit in this window nine nights running.",
                        "The tenants fed a whole woodlot to the stove in one season and slept in their coats.",
                        "The family took to sleeping all in one room, whichever one the dog would lie in."
                    },
                    new[]
                    {
                        "I can see my breath by the stove. The stove is lit. I can see it lit.",
                        "The water froze in the glass by the bed. Something small and pale hung over it.",
                        "Cold went past me in the hall like a skirt. The next room was worse."
                    },
                    new[]
                    {
                        "Deputies report a farmhouse colder inside than out in the middle of August.",
                        "Gas company finds no fault after tenant's third complaint of frozen bedrooms.",
                        "Neighbours describe a light moving room to room and frost following it."
                    }),
                "Hurler" => (
                    new[]
                    {
                        "County dispatch. The caller hid under the table. I could hear crockery breaking.",
                        "It's dispatch. A skillet came off the stove by itself. They want somebody tonight.",
                        "Dispatch here. He says the drawers empty themselves. He's sweeping as we speak."
                    },
                    new[]
                    {
                        "Three families bought new plates at the store here inside of one year.",
                        "The old kitchen wall still has knife marks at every height.",
                        "A tenant nailed every shelf shut, and left before the week was out."
                    },
                    new[]
                    {
                        "Picked up the spoons again. I had them counted and they were in the drawer at noon.",
                        "The lamp crossed the room while I was looking straight at it.",
                        "I've taken to eating off tin. Tin only dents."
                    },
                    new[]
                    {
                        "Woman treated for cuts says no one else was in the kitchen.",
                        "Deputies report every window broken outward, and the doors still locked.",
                        "Furniture store will not deliver to the farm road address a fourth time."
                    }),
                "Magpie" => (
                    new[]
                    {
                        "Dispatch here. Caller's keys turned up in the flour bin. The third time this week.",
                        "County dispatch. She says her wedding ring walked upstairs without her.",
                        "It's dispatch. He set his flashlight down and now it's calling from the next room."
                    },
                    new[]
                    {
                        "When the floor came up they found forty-one spoons and a child's locket.",
                        "Every tenant here reported a theft. Nothing was ever found in town.",
                        "A peddler swore off this house after his whole case of buttons went."
                    },
                    new[]
                    {
                        "My glasses were on the sill. Now they're in the boot by the back door.",
                        "I tied the scissors to my wrist. Woke with the string cut and no scissors.",
                        "Something in the next room is sorting through my coins."
                    },
                    new[]
                    {
                        "Neighbour cleared of theft after missing watch found inside a sealed wall.",
                        "Pawn dealer reports no goods from the farm in thirty years of burglaries.",
                        "Insurance man declines claim for silver that later turned up in the well bucket."
                    }),
                "Landlady" => (
                    new[]
                    {
                        "County dispatch. The caller says every chair is facing the wall again.",
                        "It's dispatch. She left for ten minutes and came back to her bed turned round.",
                        "Dispatch here. He heard furniture dragging upstairs. He lives alone, and downstairs."
                    },
                    new[]
                    {
                        "The house took boarders for thirty years. Not one stayed a second winter.",
                        "House rules in fine handwriting are still pasted inside the pantry door.",
                        "An auction left one dresser behind. Four men could not keep it facing out."
                    },
                    new[]
                    {
                        "I put the chair by the window. It does not care to be by the window.",
                        "Scraping overhead while I ate. Every piece up there had moved when I looked.",
                        "It only happens when my back is turned. So I have stopped turning it."
                    },
                    new[]
                    {
                        "Movers quit halfway after the sofa they carried out was found indoors.",
                        "Boarder files complaint over a room that is rearranged nightly while locked.",
                        "Realtor stops staging the front parlour, citing repeated interference."
                    }),
                "Night Hag" => (
                    new[]
                    {
                        "Dispatch here. Caller woke up pinned and couldn't yell. Still whispering.",
                        "County dispatch. He says something sat down on him. He's afraid to sit.",
                        "It's dispatch. She's been walking the floor three nights so she can't doze."
                    },
                    new[]
                    {
                        "The family slept in shifts, with one always up to shake the others.",
                        "An old remedy was a sifter hung on the door. This door has nail holes for three.",
                        "Doctor's notes from the ridge list five patients with bruised chests."
                    },
                    new[]
                    {
                        "I stopped on the stair to listen and could not get my breath for a minute.",
                        "Lamp stays lit. It will not come close while the lamp is lit.",
                        "If I keep walking it only follows. When I stop, it climbs."
                    },
                    new[]
                    {
                        "Coroner rules farmhand died in his sleep with no mark but the look on his face.",
                        "Health office finds no gas leak after lodgers report a weight on the chest.",
                        "Night watchman resigns, saying he could not stand still in the back hall."
                    }),
                // Keep new or unknown types playable without planting the wrong clue.
                _ => (
                    new[]
                    {
                        "Dispatch here. Follow the creek past the last tobacco barn. Call me from the truck.",
                        "County dispatch. The caller gave the farm address and hung up. That line's been cut.",
                        "It's dispatch. Somebody at the old place keeps asking how many of you are coming."
                    },
                    new[]
                    {
                        "They built the house out of chestnut from a chapel that slid off the ridge.",
                        "The county moved the road. Every spring the old ruts come up through the corn.",
                        "A family plot lies under the pear trees. The stones all face the kitchen."
                    },
                    new[]
                    {
                        "I found a new scarecrow in my coat. My good shoes were full of dirt.",
                        "Put up twelve quarts of beans. Tonight there's a thirteenth jar I can't see into.",
                        "I tied a red patch on the gate. Found it sewn to my sleeve this morning."
                    },
                    new[]
                    {
                        "County clerk denies issuing a second house number for the same front door.",
                        "Cattle leave a bare circle of grass above the old family plot.",
                        "Farm sale postponed again. Bidder asks who was waving from the locked house."
                    })
            };
    }
}
