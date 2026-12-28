# The city kit

Models for living cities, all designed for this game. Made by `tools/city` (Blender's Python module and numpy), loaded by `src/CityKit.cs`.
This file is written by `tools/city/build.py`: change `tools/city/KIT.head.md` instead.

## Using it
- `CityKit.Get("tower_a")` gives a `Mesh` with its materials, `CityKit.Far("tower_a")` the simple version for far away (or the same mesh when there is none). `CityKit.Load()` may run on another thread first.
- `CityKit.Many(mesh, transforms, custom, color, reach)` makes a `MultiMeshInstance3D`. Give walkers and traffic a `reach` as long as their way, or they vanish at the edge of the picture. Split large cities into chunks of 200 to 400 m, so that culling and the automatic levels of detail work.
- One unit is one meter, the origin is on the ground in the middle, +Y is up, the front looks to +Z. Vehicles and people move to +Z.
- `CityKit.Owner(color, emblem)`, `CityKit.Night(0..1, share of lit windows)`, `CityKit.Street(0..3)` (light from lamps and shops), `CityKit.Wind(0..3)`, `CityKit.Rooms(bool)` (rooms behind near windows, off for Low) set all materials at once.

## Materials (at most one draw call each per model)
| Surface | What it is |
| --- | --- |
| wall | everything solid: marble, gold, stone, metal, roofs, windows and lamps, from two texture arrays with 32 layers |
| glass | clear domes and vaults (UV2.y = 0) and still water (UV2.y = 2) |
| leaf | leaves on cards, moved by the wind |
| flag | cloth in the color of the owner with the emblem, moved by the wind |
| glow | light that lamps and shops throw on the ground, by night only. It lies 0.1 m over the origin, so keep the ground around a building at the height of its origin |
| figure | people; the walk is made in the vertex shader |

Vehicles use `Traffic`, which is the wall material that can also drive along a lane.

## The color of the owner
Vertex color, alpha = how much of the owner's color a point takes (0 or 1 in the models). The other channels: R = shade in corners (baked), G = dirt, B = how freely cloth swings. Flags always have the color of the owner. The gold emblem comes from a white picture with alpha.

## Instance data
Do not switch on instance colors for buildings: they would change the masks. Use custom data instead.
| Material | Custom data (r, g, b, a) | Instance color |
| --- | --- | --- |
| wall | tint r, g, b (0,0,0 = none); a = 1 puts the lights out | leave off |
| leaf | tint r, g, b (0,0,0 = none) | leave off |
| traffic | `CityKit.Drive`: place on the lane 0..1, length of the lane in m, speed in m/s, paint (0 = owner, 1 to 7 = colors of the street) | leave off |
| figure | `CityKit.Walk`: place on the way 0..1, length of the way in m, speed in m/s, 1 = raises an arm | color of the clothes, from `CityKit.Clothes("Copper", n)` |

Walkers go there and back along their own +Z from where they stand, vehicles start again at the beginning of the lane. With length 0 they stay where the instance is, so you can also move them yourself; a speed then still makes the legs move.
Every instance takes small differences in color, windows and gait from its position.

## Pieces that join
`colonnade`, `arcade`, `fort_wall`, `pipes`, `elevated_track` are 24 m long, `bridge` 60 m, all along x. `pier` is 30 m along z. `station_deck` repeats every 120 m (x) and 40 m (z), `farm_field` every 60 and 40 m.
The rail of `elevated_track` is at 10.3 m: put a `tram` there. `landing_pad` has its deck at 8 m, `bridge` at 14 m, `sea_platform` at 12.6 m over the water at 0. Boats and `pier` have the water at 0.
`banner_small` and `banner_long` hang down from their origin, with the wall behind them.

## Names
Size is width (x), height (y) and depth (z) in meters.
