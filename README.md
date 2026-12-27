# Red Rising: Mars

The first playable version of the game: one planet, twelve provinces, two to four Houses.
A private fan project set in the world of Red Rising, books 1 to 3 only. No characters from the books appear.

## Play it

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Godot 4.8, .NET version](https://godotengine.org/download/windows/).
2. Open Godot, choose **Import**, and pick `project.godot` in this folder.
3. Press **F5**.

F11 switches full screen. Esc opens the menu. The match saves itself after every turn.

## What is where

| Folder | What it holds |
| --- | --- |
| `Rules/` | The whole game without any graphics: provinces, Colors, war, the Rising, computer Houses, saves |
| `src/` | The screens and the map, in Godot |
| `Tests/` | Checks for the rules, and a mode where the computer plays itself |

Good places to change things:

- `Rules/Lore.cs`: provinces, Houses, reforms and their text
- `Rules/Events.cs`: the moments that ask the player to choose
- `Rules/Balance.cs`: prices, income and battle odds
- `Rules/Ai.cs`: how computer Houses think

## Check the rules

    dotnet run --project Tests -c Release
    dotnet run --project Tests -c Release -- sim 200

The second line also shows how often each House wins and how matches end.

## How it is built for multiplayer

Every player hands in a list of orders, and the turn resolves all at once in `Rules/Engine.cs`.
A screen only ever receives a `PlayerView`, which holds what that player is allowed to know.
Screens reach a match through `IMatch` in `src/Match.cs`. Online play needs a second version of that
interface which sends views and orders over a network. The rules and screens can stay as they are.

## Not in this version

Luna and the Summit, online play, the other Colors, the Institute, the Rim, sound, and finished art.
The House emblems are simple placeholders.
Fonts are Cinzel and Barlow, both under the SIL Open Font License (see `assets/fonts`).
