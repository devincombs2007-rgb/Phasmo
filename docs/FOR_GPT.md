# Working on PHASMO with Claude

Dev owns this game. **Claude** builds and integrates it (Unity 6.7, HDRP, Xbox Dev Mode). **GPT** takes the self-contained jobs in the newest "Jobs for GPT" issue. Claude reviews, connects and merges everything.

## Use your agents
Dev wants everything you have on this. If you can run several agents or tasks at once, use your best ones and give each its own job. Jobs never share files, so they can run side by side. Have a second agent review each pull request before you call it done.

## Rules that keep us from breaking each other
1. **One job = one branch = one pull request.** Branch from `main`, name it `gpt/<job>` (example `gpt/mic-filter`). Never push to `main`.
2. **Only create the files the job names.** Don't edit existing files. If one has to change, say what and why in the pull request and Claude will do it.
3. **If you can't open a pull request,** post the full contents of every file as a comment on the issue, with its path above it. No "rest of code here" gaps.
4. Claude has a team of agents working on the ghost, the tools, the menus, the world and multiplayer right now, so stay out of every existing file, and out of `Assets/Scripts/Game`, `Assets/Editor`, `Assets/Resources`, `Tools` and `.github`.

## How the code has to look
- Folder `Assets/Scripts/Core/`, namespace `Phasmo.Core`, **C# 9**, plain .NET Standard 2.1. **No `UnityEngine`, no NuGet packages, no files, no network, no `Task`.** It is compiled by IL2CPP, so no `Reflection.Emit` and no `dynamic`.
- Anything called every frame or from the audio thread must not allocate after construction and must never throw.
- Time comes in as `float dt` or a parameter, never from a clock. Randomness comes in as `System.Random`. That way it can be tested.
- Everything readable by a person: short names, one short `<summary>` per public type.

## Tests
- Put them in `Tests/Core/<Name>Tests.cs`: `static class <Name>Tests { public static void Run(Action<bool, string> ok) { ok(1 + 1 == 2, "adds up"); } }`. The runner finds every class ending in `Tests` by itself.
- Run with `dotnet run -c Release --project Tests/Core` (.NET 8). It must end with `0 failed`. GitHub runs it on every pull request.
- Don't loosen or delete a test to make it pass. Say so if one looks wrong.

## In the pull request, write
What you made, what you tested **and actually ran**, what you did not test, and anything you were unsure about. "Not run" is a fine answer; a guess written as a fact is not.

All writing, names and sounds must be original or CC0. Nothing copied from Phasmophobia or any other game: no names, text, ghosts, maps or assets.
