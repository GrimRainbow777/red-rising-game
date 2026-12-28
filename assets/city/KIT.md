# The city kit

Models for living cities, all designed for this game. Made by `tools/city` (Blender's Python module and numpy), loaded by `src/CityKit.cs`.
This file is written by `tools/city/build.py`: change `tools/city/KIT.head.md` instead.

## Using it
- `CityKit.Get("tower_a")` gives a `Mesh` with its materials, `CityKit.Far("tower_a")` the simple version for far away (or the same mesh when there is none). `CityKit.Load()` may run on another thread first.
- `CityKit.Many(mesh, transforms, custom, color, reach)` makes a `MultiMeshInstance3D`. Give walkers and traffic a `reach` as long as their way, or they vanish at the edge of the picture. Split large cities into chunks of 200 to 400 m, so that culling and the automatic levels of detail work.
- One unit is one meter, the origin is on the ground in the middle, +Y is up, the front looks to +Z. Vehicles and people move to +Z.
- `CityKit.Owner(color, emblem)`, `CityKit.Night(0..1, share of lit windows)`, `CityKit.Wind(0..3)`, `CityKit.Rooms(bool)` (rooms behind near windows, off for Low) set all materials at once.

## Materials (at most one draw call each per model)
| Surface | What it is |
| --- | --- |
| wall | everything solid: marble, gold, stone, metal, roofs, windows and lamps, from two texture arrays with 32 layers |
| glass | clear domes and vaults (UV2.y = 0) and still water (UV2.y = 2) |
| leaf | leaves on cards, moved by the wind |
| flag | cloth in the color of the owner with the emblem, moved by the wind |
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

### highborn
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| spire_a | 42.3 x 175 x 42.3 | 2850 | 271 | wall | yes |
| spire_b | 51.2 x 196.5 x 37.2 | 960 | 293 | wall | yes |
| spire_c | 48 x 155.6 x 48 | 5010 | 731 | wall | yes |
| spire_d | 33.2 x 184 x 33.2 | 602 | 386 | wall | yes |
| palace_a | 93.6 x 49.5 x 57.8 | 4960 | 783 | wall, flag | yes |
| palace_b | 70.8 x 40 x 75.4 | 5506 | 1937 | wall, glass | yes |
| villa_a | 28 x 14 x 24 | 572 | 256 | wall, glass | yes |
| villa_b | 30 x 11.2 x 22 | 186 | 127 | wall, glass | yes |
| villa_c | 45.2 x 17.6 x 34 | 2790 | 478 | wall | yes |
| dome | 68 x 60 x 68 | 7122 | 1326 | wall | yes |
| colonnade | 25 x 10.8 x 7.6 | 1762 | 168 | wall | yes |
| statue | 9 x 21.2 x 9 | 658 |  | wall | yes |
| garden_terrace | 48.8 x 15.4 x 45.4 | 1738 | 724 | wall, glass | yes |
| citadel | 300 x 329.5 x 300 | 18736 | 2873 | wall, flag | yes |

### midtown
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| tower_a | 29.6 x 117.3 x 29.6 | 740 | 150 | wall | yes |
| tower_b | 45.3 x 92 x 17.2 | 694 | 126 | wall | yes |
| tower_c | 33.4 x 124.4 x 33.4 | 490 | 294 | wall | yes |
| tower_d | 34 x 138 x 34 | 572 | 213 | wall | yes |
| tower_e | 45.6 x 108.6 x 23.6 | 530 | 190 | wall | yes |
| tower_f | 24 x 121.4 x 24 | 960 | 312 | wall | yes |
| block_a | 37.2 x 36.1 x 37.2 | 404 | 86 | wall | yes |
| block_b | 33 x 32.1 x 21.9 | 334 | 72 | wall | yes |
| block_c | 30 x 40.7 x 28 | 550 | 85 | wall | yes |
| block_d | 25 x 41 x 25 | 252 | 70 | wall | yes |
| block_e | 36.5 x 31.6 x 15.7 | 312 | 184 | wall | yes |
| block_f | 37.5 x 32.3 x 23.4 | 626 | 288 | wall | yes |
| market_hall | 52 x 20.2 x 26 | 2294 | 896 | wall | yes |
| arcade | 24.8 x 11.9 x 22.8 | 518 |  | wall, glass | yes |
| bridge | 60 x 20.4 x 12.2 | 1090 | 802 | wall | yes |
| plaza | 48 x 7.6 x 48 | 1164 |  | wall, glass | yes |
| elevated_track | 24 x 10.3 x 4.4 | 112 | 112 | wall | yes |
| landing_pad | 22.1 x 11 x 28.1 | 438 |  | wall | yes |

### lowtown
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| tenement_a | 24.7 x 44.1 x 18.5 | 1100 | 128 | wall | yes |
| tenement_b | 25.5 x 44.2 x 15.2 | 964 | 132 | wall | yes |
| tenement_c | 34.8 x 34.6 x 13.2 | 522 | 162 | wall |  |
| tenement_d | 21.3 x 36.3 x 11.6 | 506 | 398 | wall | yes |
| stacks | 26 x 60.6 x 16.5 | 976 | 584 | wall | yes |
| workshop_a | 30 x 15.2 x 18.7 | 146 | 125 | wall | yes |
| workshop_b | 32.5 x 26 x 26.9 | 246 | 156 | wall | yes |
| workshop_c | 26 x 18.8 x 22 | 862 | 190 | wall |  |
| pipes | 24 x 7.7 x 5.6 | 572 |  | wall | yes |
| water_tank | 10.4 x 24.1 x 10.1 | 344 | 225 | wall | yes |
| lamp | 1 x 7.1 x 2.4 | 102 |  | wall |  |

### mines
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| headframe | 14.8 x 47.9 x 54.2 | 3614 | 678 | wall | yes |
| drill_rig | 21.9 x 38 x 21.9 | 2210 | 590 | wall | yes |
| refinery | 46 x 51 x 34 | 3207 | 825 | wall | yes |
| helium_tank | 18.6 x 20.6 x 18.6 | 1040 | 481 | wall | yes |
| conveyor | 5.1 x 17.1 x 36.1 | 806 | 214 | wall | yes |
| tunnel_mouth | 66.1 x 29.1 x 53.8 | 350 | 286 | wall | yes |
| slag_heap | 45.5 x 13.5 x 45 | 220 | 45 | wall |  |

### military
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| fort_wall | 24.6 x 18.6 x 10.7 | 210 | 162 | wall | yes |
| fort_gate | 40 x 32 x 18 | 542 | 274 | wall, flag | yes |
| fort_tower | 18 x 41.4 x 18 | 480 | 253 | wall | yes |
| barracks | 32.6 x 21.4 x 25.9 | 450 | 290 | wall, flag | yes |
| shield_generator | 28 x 31.4 x 28.2 | 962 | 491 | wall | yes |
| parade_ground | 62.1 x 11.6 x 40 | 762 |  | wall, flag | yes |
| gun_tower | 22 x 25.8 x 30.3 | 458 | 279 | wall | yes |

### worlds
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| ice_dome | 74.2 x 29.7 x 74.2 | 3864 | 604 | wall, glass | yes |
| cliff_house | 54.8 x 57.7 x 41.6 | 1140 | 216 | wall | yes |
| sea_platform | 50.3 x 55.2 x 54.1 | 1344 | 567 | wall | yes |
| pier | 7.1 x 10.1 x 30 | 372 |  | wall | yes |
| sail_barge | 7 x 22.1 x 26 | 144 |  | wall | yes |
| ferry | 10 x 14.2 x 34 | 110 |  | wall | yes |
| volcano_hold | 65.6 x 74 x 63.1 | 942 | 574 | wall | yes |
| space_elevator_base | 92 x 400 x 92 | 1682 | 847 | wall | yes |
| greenhouse | 30.3 x 6.2 x 12.1 | 894 | 224 | wall, glass | yes |
| dock_crane | 14.4 x 44.9 x 49.4 | 1924 | 380 | wall | yes |
| station_deck | 120 x 5.2 x 40 | 438 | 410 | wall | yes |
| station_module | 46 x 27.7 x 21.5 | 794 | 482 | wall | yes |
| farm_field | 60 x 3.5 x 40 | 90 |  | wall |  |
| farm_barn | 28.8 x 12 x 12.3 | 156 |  | wall | yes |

### nature
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| tree_a | 9.4 x 10 x 8.5 | 118 | 92 | wall, leaf |  |
| tree_b | 11.4 x 14.7 x 11.6 | 158 | 124 | wall, leaf |  |
| tree_c | 7 x 7.5 x 6.9 | 98 | 76 | wall, leaf |  |
| tree_d | 13.5 x 18.9 x 13.8 | 184 | 144 | wall, leaf |  |
| palm | 8.2 x 10.1 x 8.2 | 108 | 60 | wall, leaf |  |
| cypress | 2.9 x 11.2 x 2.9 | 20 | 12 | wall, leaf |  |
| shrub | 2 x 1.5 x 2.4 | 8 | 4 | leaf |  |
| rock_a | 5 x 3 x 4.5 | 81 | 30 | wall |  |
| rock_b | 10.1 x 6.4 x 8 | 121 | 30 | wall |  |
| rock_c | 14.9 x 16.4 x 12.4 | 156 | 30 | wall |  |
| rock_d | 13.4 x 34.4 x 11.3 | 204 | 30 | wall |  |

### vehicles
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| hover_car | 2 x 1.6 x 5 | 256 | 176 | wall | yes |
| hauler | 3.7 x 3.7 x 13.5 | 198 | 174 | wall | yes |
| tram | 3.1 x 3.7 x 22.2 | 234 | 234 | wall | yes |
| shuttle | 17.2 x 7.6 x 24 | 508 | 306 | wall | yes |
| patrol_craft | 9.5 x 3.1 x 10.7 | 452 | 276 | wall | yes |

### people
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| person_a | 0.6 x 1.8 x 0.3 | 336 | 32 | figure |  |
| person_b | 0.6 x 1.7 x 0.4 | 380 | 32 | figure |  |
| person_c | 0.8 x 1.7 x 0.3 | 336 | 32 | figure |  |
| noble | 0.7 x 2.1 x 0.4 | 412 | 32 | figure |  |
| soldier | 0.8 x 2 x 0.4 | 408 | 32 | figure |  |
| crowd | 2.2 x 1.9 x 0 | 18 |  | figure |  |

### banners
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| banner_small | 1.6 x 3.7 x 0.7 | 48 |  | wall, flag | yes |
| banner_long | 6.8 x 24.2 x 0.2 | 36 |  | wall, flag | yes |
| flag_pole | 5.1 x 12.6 x 1 | 106 |  | wall, flag | yes |
| standard | 1.2 x 5.7 x 0.4 | 72 |  | wall, flag | yes |
