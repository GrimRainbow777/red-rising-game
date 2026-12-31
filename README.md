# Red Rising: Sovereign

A turn-based game of politics and war for the Sovereign's seat. Version 0.6: eight worlds, up to 43 provinces with a living city in each, six Houses, the HC with its news, and a tutorial match.
A private fan project set in the world of Red Rising, books 1 to 3 only. No characters from the books appear.

## Play it

**The quick way:** unpack the Windows zip and start `RedRising.exe`. Nothing has to be installed.

**From this folder:**

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Godot 4.8, .NET version](https://godotengine.org/download/windows/).
2. Open Godot, choose **Import**, and pick `project.godot` in this folder. The first time, Godot needs a few minutes to prepare the pictures.
3. Press **F5**.

**New to the game?** Choose **Tutorial** on the title page. It is a short match in which an old Copper named Festus explains one thing at a time.

| Key | What it does |
| --- | --- |
| Enter | End the turn |
| Esc | Close, deselect, go one level up, or open the pause menu |
| C, R, F, N | Inner circle, Rival Houses, Reforms, the HC |
| 0, 1 to 8 | The Solar System, or one of its worlds |
| Q, E or Tab | The world before or after this one |
| W, A, S, D or arrows | Turn the globe, or move the view |
| Home | Your home province |
| V | Visit the city of the selected province, and leave it again |
| Backspace | One level up |
| M | Globe or flat map |
| F11 | Full screen |

The mouse wheel leads all the way from the Solar System to a world and down to a city, always towards the pointer.
Drag to turn a globe. The right button moves the picture. A click flies to a planet or along a lane, and a double click moves closer to a province. If the game runs slowly, set Graphics to Medium or Low on the title page.
The match saves itself after every turn. Matches from version 0.5 go on in 0.6. Older saves cannot be opened.

## New in 0.6

A new face for the whole game, taken from the books, and the news as the HC shows it. The rules are those of 0.5.

- **The look:** black space, white hairlines and plates of graphite and silver. A color on the screen always means something: one of the fourteen Colors, a House, a danger, or a living picture. The titles are set in Aureate, a cut of our own in the manner of the charts in the books.
- **The HC:** the news is a program with footage, presenters and a ticker. The Society Channel, the Legions, the Dueling Circuit and the holoNet of the Rising each tell a story in their own way, and whoever owns the screens bends it.
- **Emblems:** eight sculpted badges in metal and enamel, one for each House, the Society and the Rising.
- **Icons:** 166 new ones, each for one thing only.
- **People:** painted portraits of the inner circles, the Colors and the speakers of the HC.
- **Every screen:** title page, new match, saves, tutorial, map, panels, windows, films, city view, questions and endings were built anew.

## What is where

| Folder | What it holds |
| --- | --- |
| `Rules/` | The whole game without any graphics: provinces, Colors, war, the Rising, computer Houses, saves |
| `src/` | The screens and the 3D map, in Godot |
| `Tests/` | Checks for the rules, and a mode where the computer plays itself |
| `assets/` | Planet pictures, ships, stations, city buildings, footage of the HC, portraits, emblems, Sigils, shaders, icons and fonts |
| `docs/` | What the game says about its world, checked against the books |
| `tools/` | Python programs that painted the planets and portraits, built the ships, stations, cities and emblems with Blender, and drew the Sigils, icons and letters |

Good places to change things:

- `Rules/Lore.cs`: worlds, provinces, Houses, reforms and their text
- `Rules/Events.cs`: the moments that ask the player to choose
- `Rules/Speech.Streets.cs` and `Rules/Speech.Voices.cs`: what people say, by Color and by moment
- `Rules/Broadcast.*.cs`: what the HC shows: presenters, slanted news, films and the ticker
- `Rules/Places.cs`: the buildings of a city and a line about each
- `docs/LORE.md`: what the game says about its world, checked against the books
- `Rules/Balance*.cs`: prices, income and battle odds, one file for each part of the game
- `Rules/Ai*.cs`: how computer Houses think
- `src/Film*.cs`: the films of a duel, a Triumph, a boarding and the ceremony before the Rain
- `src/Tutorial*.cs`: the lessons of the tutorial
- `src/City*.cs`: how a city is planned, built and filled with people
- `src/Ui.cs` and `src/Kit.cs`: colors, fonts, buttons and cards for every screen

## Check the rules

    dotnet run --project Tests -c Release
    dotnet run --project Tests -c Release -- table 200 System turns=80
    dotnet run --project Tests -c Release -- hc 40

The second line plays 200 matches on the Solar System map and shows how often each House wins. The third prints forty stories of the HC.
`tools/check_tutorial.sh` plays the whole tutorial with real clicks (Linux).
`src/Dev.cs` can play the real game from a script and take pictures.

## Keep it fast

    printf 'menu\njank 5\nlate\nsettle\nwatch\nready\nbench 25\ntour\nmem\nquit\n' > /tmp/fast.txt
    godot --headless --path . --fixed-fps 60 -- /tmp/fast.txt

`bench` tells what every panel, window and click costs. It counts the work of the program and not the time on the wall (Linux). A panel costs about .05 ms for each node, so fewer nodes are the way to a faster one.
A click should stay below 8 ms and a window below 30. `burn`, `jank` and `mem` tell about drawing, hitches and memory.

- Pictures are never read on the main thread: `Still`, `Footage.Take`, `Portrait.Take` and `MapArt.Get` give them later. Icons and crests are read behind the title page (`Ui.Warm`).
- A shader is a file in `assets/shaders`, never a string in the code, and `assets/shaders/bake.tres` names all of them, because the export only bakes what it finds in a material. After a new shader, run `python tools/make_bake.py`.
- `MapWarm` draws every shader once behind the title page, and `FilmWarm` prepares what films are made of. After a change to a film, the command `forms` of `tools/Films.tscn` says what is missing in its table.
- The export needs a screen, or Xvfb. With `--headless` it cannot bake the shaders.

## How it is built for online play

Every player hands in a list of orders, and the turn resolves all at once in `Rules/Engine.cs` and its parts.
A screen only ever receives a `PlayerView`, which holds what that player is allowed to know.
Screens reach a match through `IMatch` in `src/Match.cs`. Online play needs a second version of that
interface which sends views and orders over a network. The rules and screens can stay as they are.

## Not in this version

Online play, sound and music, the Institute, and Colors besides the six as a power of their own. Friends can already play together on one computer.

Icons, fonts and other sources are listed in `CREDITS.md`.
