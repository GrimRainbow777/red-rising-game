# Red Rising: Sovereign

A turn-based game of politics and war for the Sovereign's seat. Version 0.8: eight worlds, up to 43 provinces with a living city in each, six Houses, the HC with its news, a tutorial match, and now sound and music.
A private fan project set in the world of Red Rising, books 1 to 3 only. No characters from the books appear.

## Play it

**The quick way:** unpack the Windows zip and start `RedRising.exe`. Nothing has to be installed.

**From this folder:**

1. Install the [.NET 10 SDK](https://dotnet.microsoft.com/download) and [Godot 4.8, .NET version](https://godotengine.org/download/windows/).
2. Open Godot, choose **Import**, and pick `project.godot` in this folder. The first time, Godot needs a few minutes to prepare the pictures.
3. Press **F5**.

**New to the game?** Choose **Tutorial** on the title page. It is a short match in which an old Copper named Festus explains one thing at a time. If you would rather begin with a real match, leave **Opening** on **Guided**: Festus then gives you a short plan for the first turns, and you play as you like.

**How hard are the computer Houses?** You choose it for each match. The rules are the same for everybody on all five levels, and no House ever sees more than you would in its place.

| Level | For whom | What they earn | How they think |
| --- | --- | --- | --- |
| Gentle | a first match | far less than you | simply, and they leave you alone for a while |
| Fair | whoever knows the rules | less than you, but they keep pace when you run ahead | soundly, with a mistake now and then |
| Stern | whoever wins on Fair | what you earn | soundly, and they spare nobody |
| Harsh | the experienced | what you earn | they try several plans before each turn and look at the turn after it |
| Peerless | the best | what you earn | they try hundreds of plans before each turn. Expect to lose |

| Key | What it does |
| --- | --- |
| Enter | End the turn |
| Esc | Close, deselect, go one level up, or open the pause menu |
| C, R, F, N | Inner circle, Rival Houses, Reforms, the HC |
| P | Ask your Politico for counsel |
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
Films, the map and the camera are set in the menu (Esc): a film for every turn, only for new scenes, or never; globe or flat map; and a camera that follows the news or stays where it is.
**Sound** on the title page and in the menu sets how loud everything, the music, the effects and the ambience are.
The match saves itself after every turn. Matches from version 0.5, 0.6 and 0.7 go on in 0.8. Older saves cannot be opened.

## Your Politico

The Politico of your House watches the others for you. They know what your House can see, and nothing more.

- **They warn you:** after the news of a turn they bring you one matter, if there is a serious one. In the menu you choose when they speak up.
- **They give counsel:** press P. You hear where you stand, what threatens you, what every rival is up to, and what they would do now. One click gives those orders.
- **They have a view:** in questions and windows a small portrait stands beside a line or two, and a small sign marks the answer that they would give.
- **They are a person:** the less loyal they are, the less they tell you. While the office is empty, your steward tells you what everybody knows.

## New in 0.8

The game can be heard.

- **Music:** a chamber orchestra, a few voices and old machines. It follows the match: court, war, a claim, a rival's claim, the Rising, the last province. Each House has a motif of its own.
- **The map and the films:** every world has its own air, and battles, Iron Rains, duels, Triumphs and ceremonies sound like what they show.
- **The HC:** four channels with their own signs and voices, and the noise of the holoNet.
- **The cities:** each quarter, each kind of weather and each special place can be heard, and so can a strike, a siege or an uprising. People answer in the voice of their Color.
- **Orders:** each order, question and answer has a sound that tells what it is.

## New in 0.7

Made from the notes of a playtest. The biggest wish was to understand why a claim collapses, and to see the turn before it happens.

- **The claim:** a window shows what it needs, which turns count, what each rival will do about it, and where you are weak.
- **Threats and attacks:** each province tells how likely it is to fall, by land and with an Iron Rain. An attack from several sides is shown as one, with forces, chance, losses and cost.
- **The forecast:** what the end of the turn will bring, for every Color, your standing, your goods and your people.
- **The Senate:** the last page of a match shows how the score was counted, for every House.
- **People who remember:** ties and quarrels in your circle, blood feuds between Houses, and answers that come back turns later.
- **A guided opening,** fewer films, a flat map that stays, a steady camera, and clearer pacts and trades.

What each version brought stands in `CHANGELOG.md`.

## What is where

| Folder | What it holds |
| --- | --- |
| `Rules/` | The whole game without any graphics: provinces, Colors, war, the Rising, computer Houses, saves |
| `src/` | The screens and the 3D map, in Godot |
| `Tests/` | Checks for the rules, and a mode where the computer plays itself |
| `assets/` | Planet pictures, ships, stations, city buildings, footage of the HC, portraits, emblems, Sigils, sounds, music, shaders, icons and fonts |
| `docs/` | What the game says about its world, checked against the books |
| `tools/` | Python programs that painted the planets and portraits, built the ships, stations, cities and emblems with Blender, drew the Sigils, icons and letters, and made every sound and piece of music |

Good places to change things:

- `Rules/Lore.cs`: worlds, provinces, Houses, reforms and their text
- `Rules/Events*.cs`: the moments that ask the player to choose, and in `Events.Later.cs` what comes of them later
- `Rules/Ties.cs`: what lies between two officers and between two Houses, with all its numbers
- `Rules/Threats.cs` and `Rules/Talks.cs`: what the staff tells the player about dangers, claims, pacts and truces
- `Rules/Counsel.cs`: what the Politico notices and advises. `src/CounselLine.cs`: how that looks in every window and dialog, and the one place where they ask for it
- `Rules/Speech.Streets.cs` and `Rules/Speech.Voices.cs`: what people say, by Color and by moment
- `Rules/Broadcast.*.cs`: what the HC shows: presenters, slanted news, films and the ticker
- `Rules/Places.cs`: the buildings of a city and a line about each
- `docs/LORE.md`: what the game says about its world, checked against the books
- `Rules/Balance*.cs`: prices, income and battle odds, one file for each part of the game
- `Rules/Level.cs`: the five levels of the computer Houses, everything that they change in one table
- `Rules/Ai*.cs` and `Rules/Foresight.cs`: how computer Houses think, quickly and by looking ahead
- `src/Film*.cs`: the films of a duel, a Triumph, a boarding and the ceremony before the Rain
- `src/Tutorial*.cs`: the lessons of the tutorial. `src/Opening.cs`: the steps of the guided opening
- `src/City*.cs`: how a city is planned, built and filled with people
- `src/Sfx.cs` and `src/Music.cs`: how sounds are played and which music fits a match. `src/*Sound.cs`: what is heard where
- `tools/sound/`: a recipe for every sound (`PLAN.md`) and every piece of music (`MUSIC.md`). `python make.py NAME` cooks one again, `python look.py FILE` shows it as a picture. The orchestra plays with recordings that are not part of this repository: `fetch.py` says how to get them
- `src/Ui.cs` and `src/Kit.cs`: colors, fonts, buttons and cards for every screen

## Check the rules

    dotnet run --project Tests -c Release
    dotnet run --project Tests -c Release -- table 200 System turns=80
    dotnet run --project Tests -c Release -- hc 40
    dotnet run --project Tests -c Release -- claims 1500 Careful Mars Augustus
    dotnet run --project Tests -c Release -- levels

The second line plays 200 matches on the Solar System map and shows how often each House wins. The third prints forty stories of the HC. The fourth shows how often claims are made, how long they stand and why they break.
The last one lets pretended people play against every level of the computer Houses and prints how often they win. By this table the levels are set.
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
Handing in orders already takes its time there: the answer comes when everybody has decided. On one computer that means
the computer Houses, which think on quiet threads while the player plans (`src/Thinking.cs`).

## Not in this version

Online play, spoken words, the Institute, and Colors besides the six as a power of their own. Friends can already play together on one computer.

Icons, fonts and other sources are listed in `CREDITS.md`.
