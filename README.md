# PHASMO
Co-op ghost hunting for Xbox Series X|S Developer Mode. Unity 6.7 (6000.7.1f1), HDRP, frame rate capped at 120. The `lite` branch holds the older URP version as a fallback. Furniture, tools, surfaces and the night sky are CC0 from Poly Haven. People and motion capture are from Microsoft Rocketbox (MIT). Music, many sounds and the characters' lines are AI-generated with ElevenLabs and the rest are CC0 recordings (`Assets/Resources/Audio/SOURCES.txt` says which); the ghost box voices and laughter are ElevenLabs too. The house, farm, code and ghost designs are ours. See `Assets/Resources/LICENSES.txt`.

## Build it (no PC needed)
1. In this repository open **Settings > Secrets and variables > Actions** and add two secrets: `UNITY_EMAIL` and `UNITY_PASSWORD` (a free Unity account).
2. Open **Actions > Build PHASMO > Run workflow**.
3. Download **PHASMO-Xbox** from the finished run and unzip it.
4. On the Xbox in Dev Mode, turn on **Remote Access** in Dev Home, open the address it shows, press **Add**, choose `PHASMO` and the files next to it as dependencies.
5. In Dev Home, highlight PHASMO, press View, open **View details** and set **App type** to **Game**. Check it again after every install.

   Don't skip this. An Xbox gives an [app 1 GB of memory and a shared 45% of the graphics chip, and a game 5 GB and all of it](https://learn.microsoft.com/en-us/windows/uwp/xbox-apps/system-resource-allocation). Left as an app, expect it to run badly or be shut down while loading. (The build also asks for more with the `expandedResources` capability, but set the type anyway.)

Another AI helping out? Read `docs/FOR_GPT.md` first.

## If something goes wrong on the console
There is no log to read on an Xbox, so the game puts it on screen. A start that fails shows the error instead of a black screen, running with an app's 1 GB instead of a game's 5 GB stops before loading and says so, and a crash during play leaves a short note. **Hold both sticks in** for a second, anywhere, for the readout: memory used and allowed, frames a second, controller, mic, this console's address and the last errors. A photo of that screen is the most useful bug report.

## Controls
Left stick move, right stick look, press left stick to run, B crouch, A use/take/hide, RT use what you're holding, Y drop, RB next item, LB flashlight, **LT walkie-talkie**, X question list, View journal, Menu pause. In menus the stick or d-pad moves, A picks, B goes back, LB and RB turn pages. A keyboard and mouse work too.

## Layout
- `Assets/Scripts/Core`: rules with no Unity in them (ghosts, house, speech, voice codec, networking, scares). Tested by `Tests/Core`.
- `Assets/Scripts/Game`: everything you see and hear.
- `Assets/Scripts/Game/Gfx.cs`: all HDRP lighting, fog and camera effects.
- `Assets/Editor/Build.cs`: makes materials, graphics settings and the scene, then builds.
- Maps: `Core/Maps.cs` lists them. Each is a layout file (`Tools/make_house.py`, `Tools/make_ward.py`) and its models (`blender/build_house.py`, `blender/build_ward.py`; `blender/ward_preview.py` renders the ward). Only the one being played is loaded.
- `Tools/`: `make_house.py` (layout), `blender/` (textures, models, ghost), `sounds.py`.

## Limits right now
- Friends join over the same network: the Join screen finds the game by itself, or takes the address shown on the host's screen.
- Over the internet there is no matchmaking or relay. It only works if the host forwards UDP port 47777 on their router to their Xbox and friends type the router's public address. Many providers (carrier-grade NAT) make that impossible. There is no password or encryption, so close the port afterwards. Proper internet play needs a relay service behind `Core/Net.cs`.
- Voice has no echo cancellation: use headsets. Each player can be turned down or muted under Voice chat in the menu.
- The host leaving ends the game for everyone.
- Networking and the mic have not yet been tried on real consoles.
- `Tests/Compile` checks the code against hand-written stand-ins for Unity's functions, not the real engine.
- `dotnet run -c Release --project Tests/Play` runs the whole game headless, a host and three clients, on small working fakes of Unity (name a scenario to run one). It has no walls, mesh physics, rendering or sound, so it finds logic faults, not how things look or collide.
