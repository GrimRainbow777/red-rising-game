# Red Rising: Sovereign

A turn-based game of politics and war for the Sovereign's seat. Version 0.6: eight worlds, up to 43 provinces with a living city in each, six Houses, and a tutorial match.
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
| C, R, F, N | Inner circle, Rival Houses, Reforms, News |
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
The match saves itself after every turn. Saves from earlier versions cannot be continued.

## New in 0.5

More of the three books, and more ways to win or lose the seat:

- **War:** a fleet can shell an enemy fleet, board it and take a ship, or speak to its crews over the loudspeakers. A duel goes over three rounds with a stance for each, and may end in mercy. A ceremony comes before your Iron Rain.
- **Power:** a Triumph in the capital you took, screens that you buy, bend or black out, a toll at the docks of Phobos, and Praetorians who may leave a master of poor standing.
- **People:** guests from the inner circle who seal a truce, lancers without a name who kneel in public, and a House Raa that never forgets a broken word.
- **The Rising:** its hidden base can grow into a city. Cruel means bring more helium-3 from the mines, until they are found out.
- **New land:** Attica and the Southern Ice on Mars, and the Belt, with two stations on the road to the Rim. On the ice, Obsidians serve you for as long as they believe that Golds are gods.
- **Voices:** point at people in the streets, and they speak in the manner of their Color and of the moment. Your circle, the Colors and your rivals speak too.
- **Cities:** streets with a lane for every Color and gates between the districts.

## What is where

| Folder | What it holds |
| --- | --- |
| `Rules/` | The whole game without any graphics: provinces, Colors, war, the Rising, computer Houses, saves |
| `src/` | The screens and the 3D map, in Godot |
| `Tests/` | Checks for the rules, and a mode where the computer plays itself |
| `assets/` | Planet pictures, ships, stations, city buildings, crests, Sigils, shaders, icons and fonts |
| `docs/` | What the game says about its world, checked against the books |
| `tools/` | Python programs that painted the planets, built the ships, stations and cities with Blender, drew the crests and Sigils, and prepared the icons |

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
- A shader is a file in `assets/shaders`, never a string in the code, so that the export can bake it. `MapWarm` draws every shader once behind the title page.
- The export needs a screen, or Xvfb. With `--headless` it cannot bake the shaders.

## How it is built for online play

Every player hands in a list of orders, and the turn resolves all at once in `Rules/Engine.cs` and its parts.
A screen only ever receives a `PlayerView`, which holds what that player is allowed to know.
Screens reach a match through `IMatch` in `src/Match.cs`. Online play needs a second version of that
interface which sends views and orders over a network. The rules and screens can stay as they are.

## Not in this version

Online play, sound and music, the Institute, and Colors besides the six as a power of their own. Friends can already play together on one computer.

Icons, fonts and other sources are listed in `CREDITS.md`.
