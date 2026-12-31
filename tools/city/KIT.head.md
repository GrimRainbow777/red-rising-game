# The city kit

Models for living cities, all designed for this game. Made by `tools/city` (Blender's Python module and numpy), loaded by `src/CityParts.cs`.
This file is written by `tools/city/build.py`: change `tools/city/KIT.head.md` instead.

## Using it
- `CityParts.Get("tower_a")` gives the piece: its mesh with the materials, the simpler versions for a distance, its size and how many triangles it has. `CityParts.Load()` reads everything once and may run on another thread.
- `CityField` places many of the same piece and picks the version for the distance, `CityLife` moves people and vehicles. `CityParts.Tell(name, value)` tells every material the same thing, such as the hour or the wind.
- One unit is one meter, the origin is on the ground in the middle, +Y is up, the front looks to +Z. Vehicles and people move to +Z.

## Materials (at most one draw call each per model)
| Surface | What it is |
| --- | --- |
| wall | everything solid: marble, gold, stone, metal, roofs, windows and lamps, from two texture arrays with 32 layers |
| glass | clear domes and vaults (UV2.y = 0) and still water (UV2.y = 2) |
| leaf | leaves on cards, moved by the wind |
| flag | cloth in the color of the owner with the emblem, moved by the wind |
| glow | light that lamps and shops throw on the ground, by night only. It lies 0.1 m over the origin, so keep the ground around a building at the height of its origin |
| figure | people; the walk is made in the vertex shader |

Vehicles use the look `move`, which is the wall material that can also drive along a lane.

Thin lamps are never drawn narrower than a pixel. What that needs is written into them at importing by `tools/city/lamps.gd`, so a new file with lamps needs `import_script/path="res://tools/city/lamps.gd"` in its `.glb.import`.

## The color of the owner
Vertex color, alpha = how much of the owner's color a point takes (0 or 1 in the models). The other channels: R = shade in corners (baked), G = dirt, B = how freely cloth swings. Flags always have the color of the owner. The gold emblem comes from a white picture with alpha.

## Instance data
Custom data r, g, b of a building is the tint of the House and a a random number, plus 1 to 3 for a house that has burned. `assets/shaders/town_path.gdshaderinc` explains the data of walkers and vehicles.

## Pieces that join
`colonnade`, `arcade`, `fort_wall`, `pipes`, `elevated_track` are 24 m long, `bridge` 60 m, all along x. `pier` is 30 m along z. `station_deck` repeats every 120 m (x) and 40 m (z), `farm_field` every 60 and 40 m.
The rail of `elevated_track` is at 10.3 m: put a `tram` there. `landing_pad` has its deck at 8 m, `bridge` at 14 m, `sea_platform` at 12.6 m over the water at 0. Boats and `pier` have the water at 0.
`banner_small` and `banner_long` hang down from their origin, with the wall behind them.

## Names
Size is width (x), height (y) and depth (z) in meters.
