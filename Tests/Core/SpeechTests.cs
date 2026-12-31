using System;
using System.Linq;
using Phasmo.Core;

static class SpeechTests
{
    public static void Run(Action<bool, string> ok)
    {
        var list = Speech.Phrases.ToList();
        ok(list.Count > 600 && list.Count == list.Distinct().Count(), "a long phrase list with no repeats: " + list.Count);
        ok(Speech.Understand("when did you pass away").Intent == Intent.HowLongDead && Speech.Understand("how did you pass away").Intent == Intent.HowDied, "listed phrases survive cleaning");
        var names = GhostIdentity.AllFirst.Concat(GhostIdentity.AllLast).Select(n => n.ToLowerInvariant()).ToList(); ok(list.Where(p => !p.Split(' ').Any(names.Contains)).All(p => Speech.Understand(p).Intent != Intent.None), "every listed phrase means something");

        void Is(string say, Intent want) { var got = Speech.Understand(say).Intent; ok(got == want, $"'{say}' -> {got}, wanted {want}"); }
        // Wordings that are not on the list still land.
        Is("um, where exactly are you right now", Intent.WhereAreYou);
        Is("which room do you like to be in", Intent.WhereAreYou);
        Is("are you standing behind my friend", Intent.WhereAreYou);
        Is("can you tell us what your name is", Intent.WhoAreYou);
        Is("how old would you be", Intent.HowOld);
        Is("how exactly did you end up dead", Intent.HowDied);
        Is("who was it that killed you", Intent.HowDied);
        Is("how many years has it been since you died", Intent.HowLongDead);
        Is("could you knock on that table for us", Intent.Knock);
        Is("would you flick that light for me", Intent.Lights);
        Is("go ahead and slam that door", Intent.Door);
        Is("scribble anything you like", Intent.Write);
        Is("show us some proof", Intent.GiveSign);
        Is("throw that thing at me or something", Intent.GiveSign);
        Is("we want to see your face", Intent.ShowYourself);
        Is("why do you keep doing this to us here", Intent.WhatDoYouWant);
        Is("are you gonna hurt anybody", Intent.HurtUs);
        Is("did you used to live in this place", Intent.ThisYourHouse);
        Is("do you know that you're dead", Intent.AreYouDead);
        Is("are there others in here", Intent.Alone);
        Is("you ain't real", Intent.Taunt);
        Is("I ain't scared of no ghost", Intent.Taunt);
        Is("don't be afraid of us", Intent.Kind);
        Is("we will never hurt you", Intent.Kind);
        Is("is somebody in here with us", Intent.AreYouHere);
        Is("yo spirit go away", Intent.Leave);
        // Ordinary crew talk is left alone.
        Is("pizza is good", Intent.None);
        Is("I left the flashlight in the truck", Intent.None);
        Is("grab the thermometer", Intent.None);
        Is("check the kitchen next", Intent.None);
        var who = new GhostIdentity(new Random(5));
        ok(Speech.Understand("tell me " + who.First, who).Named, "its name is noticed");
    }
}
