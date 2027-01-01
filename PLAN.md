# PHASMO: what's next

When Dev says "let's work", start at the first unticked item. One or two agents at a time (usage limits).
No Xbox build unless he asks. Night only. ElevenLabs: about 28,500 credits were left on 2027-01-01, less
whatever the stopped voice agent used (check first). No live AI voices for ghosts.

## 0. Finish what's started (branch wip/next)
- [ ] Fix the door mismatch: `-- fuzz` seed 3, Morgue Door, GhostView.Omens.cs `Ease` runs on a client
      after the host has closed the door (the `Told` counter alone did not fix it).
- [ ] Full Play run, then push to main.
Already done on the branch: Winter Widow (cold ghost), red sky night, heavier snow, visible and audible
breath, Borrower renamed to Echo, all sound effects and music replaced with ElevenLabs.

## 1. Sound
- [ ] Footsteps per surface, snow crunch; echo by room (ghost box, EMF, proximity chat too); 3D/behind-you audio
- [ ] Even loudness, nothing buries ghost steps or evidence; night crickets
- [ ] Hunt: a real rush, sinister music plus heartbeat, louder the closer it is

## 2. The demon
- [ ] Summoned by the basement ritual or the Ouija board (very dangerous item)
- [ ] Petrifying hell portal: look down into hell, flames, lights the whole room, it crawls out
- [ ] Warnings: rising heat on the thermometer (hottest near the circle), faded far-off screams, more signs
- [ ] A way to banish it (holy water, cross, closing the circle)

## 3. Looks
- [ ] Every light source really lights (UV purple, screens, candles), on/off, lights faces, everyone sees it
- [ ] Faked ray tracing: global illumination, reflections, shadows (keep dark scary)
- [ ] Finished view out of every window; natural barricades at the edges

## 4. Ghosts
- [ ] Own Blender model for every ghost; more ghosts, poltergeists, demons; easy good names
      (don't let the model give away a type the players are meant to deduce)

## 5. Voices and cutscenes
- [ ] Many more lines; conversations that depend on who's in the crew
- [ ] Voiced multiplayer arrival cutscene that teaches the basics (no story mode yet)
- [ ] Several recorded ghost voices on the ghost box that react to what you say
      ("show yourself" can get a giggle and a hunt)

## Last, only when the rest is done
- [ ] ChatGPT's issue #15 work (phrasebook, script, balance, daily contract, bug review)

## After that (Dev decided, 2027-01-01 02:48)
- [ ] Possession (yes): a ghost takes over a player; the crew works out who and frees them
- [ ] The Other Side (love it, like Stranger Things' Upside Down but our own): open the portal, go through into a
      rotted copy of the house
- [ ] The dead keep playing, to an extent: small, limited powers
- [ ] A room-changing ghost: rooms change and furniture moves, and that is its tell (a clue to the type)
- [ ] Maybe, keep in mind: ghosts remember past nights and hold grudges

## Very last
- [ ] Story mode (tapes, diaries, the family that drew the circle)

Not a priority: a dedicated test night.

## Rename (Dev, 2027-01-01 02:51)
- [ ] Rename the game to Phantomia everywhere: 199 files, 346 mentions of "phasmo" (code namespaces, project and
      asset names, Build.cs, README, LICENSES, the repo name and any store text). Check the rename against Tests
      and the CI build, keep the GitHub repo name decision for Dev, and run the full Play test after.
