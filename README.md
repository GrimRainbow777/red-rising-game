# Red Rising: Sovereign

A turn-based game of politics and war for the Sovereign's seat. Version 0.5: eight worlds, up to 43 provinces with a living city in each, six Houses, and a tutorial match.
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
| 0, 1 to 7 | The Solar System, or one of its worlds |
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

## New in 0.4

The world of the three books, much closer to the books:

- **War:** a fleet for every House, and an Iron Rain that falls only on the world where that fleet lies. In long matches it also needs 8 legions and the blessing of the Whites. The docks of Phobos can be closed to an enemy.
- **Luna:** the Sovereign's home fleet guards it while the Praetorians hold the Citadel. A House of good standing can court them, and the Senate then hands over the Dawn Scepter.
- **The Rising:** an uprising is a strike, a raid or a massacre, and a hidden base on Mars waits to be found.
- **People:** duels to a yield or to the death, lancers with family names of their own, and minor Houses with names from the books. The offices are now Imperator, Politico and Heir.
- **Pictures:** new crests, Sigils, portraits, ships and figures, and famous places such as Agea, Lykos, the Citadel, the High City and Phobos.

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
- `Rules/Places.cs`: the buildings of a city and a line about each
- `docs/LORE.md`: what the game says about its world, checked against the books
- `Rules/Balance.cs`: prices, income and battle odds
- `Rules/Ai.cs`: how computer Houses think
- `src/Tutorial*.cs`: the lessons of the tutorial
- `src/City*.cs`: how a city is planned, built and filled with people
- `src/Ui.cs` and `src/Kit.cs`: colors, fonts, buttons and cards for every screen

## Check the rules

    dotnet run --project Tests -c Release
    dotnet run --project Tests -c Release -- table 200 System turns=80

The second line plays 200 matches on the Solar System map and shows how often each House wins.
`tools/check_tutorial.sh` plays the whole tutorial with real clicks (Linux).
`src/Dev.cs` can play the real game from a script and take pictures.

## How it is built for online play

Every player hands in a list of orders, and the turn resolves all at once in `Rules/Engine.cs`.
A screen only ever receives a `PlayerView`, which holds what that player is allowed to know.
Screens reach a match through `IMatch` in `src/Match.cs`. Online play needs a second version of that
interface which sends views and orders over a network. The rules and screens can stay as they are.

## Not in this version

Online play, sound and music, the Institute, and the other Colors. Friends can already play together on one computer.

Icons, fonts and other sources are listed in `CREDITS.md`.
