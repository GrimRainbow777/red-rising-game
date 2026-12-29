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

### highborn
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| spire_a | 51.1 x 175 x 51.1 | 2866 | 287 | wall, glow | yes |
| spire_b | 52 x 196.5 x 38 | 976 | 309 | wall, glow | yes |
| spire_c | 48.1 x 155.6 x 48.1 | 5058 | 779 | wall, glow | yes |
| spire_d | 33.2 x 184 x 33.2 | 618 | 402 | wall, glow | yes |
| palace_a | 93.6 x 49.5 x 57.8 | 4984 | 755 | wall, flag, glow | yes |
| palace_b | 72 x 40 x 76 | 5528 | 1959 | wall, glass, glow | yes |
| villa_a | 28 x 14 x 24.8 | 586 | 270 | wall, glass, glow | yes |
| villa_b | 30 x 11.2 x 26.7 | 200 | 141 | wall, glass, glow | yes |
| villa_c | 45.2 x 17.6 x 34 | 2822 | 510 | wall, glow | yes |
| dome | 68 x 60 x 68 | 7170 | 1374 | wall, glow | yes |
| colonnade | 25 x 10.8 x 7.6 | 1762 | 168 | wall | yes |
| statue | 16 x 21.2 x 15.6 | 672 |  | wall, glow | yes |
| garden_terrace | 48.8 x 15.4 x 45.8 | 1766 | 752 | wall, glass, glow | yes |
| citadel | 300 x 329.5 x 300 | 19928 | 3377 | wall, flag, glow | yes |

### midtown
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| tower_a | 38 x 117.3 x 38 | 1680 | 190 | wall, glow | yes |
| tower_b | 54.4 x 92 x 26 | 1618 | 196 | wall, glow | yes |
| tower_c | 42 x 124.4 x 42 | 750 | 350 | wall, glow | yes |
| tower_d | 44.1 x 138 x 44.1 | 1520 | 297 | wall, glow | yes |
| tower_e | 54 x 108.6 x 32 | 1776 | 248 | wall, glow | yes |
| tower_f | 34 x 121.4 x 34 | 1420 | 352 | wall, glow | yes |
| block_a | 46 x 36.1 x 46 | 1786 | 116 | wall, glow | yes |
| block_b | 42 x 32.1 x 30 | 716 | 104 | wall, glow | yes |
| block_c | 40 x 40.7 x 38 | 606 | 117 | wall, glow | yes |
| block_d | 34 x 41 x 34 | 656 | 102 | wall, glow | yes |
| block_e | 46 x 31.6 x 24 | 584 | 192 | wall, glow | yes |
| block_f | 46 x 32.3 x 34 | 648 | 310 | wall, glow | yes |
| market_hall | 66 x 20.2 x 40 | 2362 | 964 | wall, glow | yes |
| arcade | 24.8 x 11.9 x 22.8 | 518 |  | wall, glass | yes |
| bridge | 60 x 20.4 x 12.2 | 1090 | 802 | wall | yes |
| plaza | 59.5 x 7.6 x 59.5 | 1220 |  | wall, glass, glow | yes |
| elevated_track | 24 x 10.3 x 4.4 | 112 | 112 | wall | yes |
| landing_pad | 22.1 x 11 x 28.1 | 438 |  | wall | yes |

### lowtown
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| tenement_a | 34 x 45 x 26 | 1180 | 178 | wall, glow | yes |
| tenement_b | 35 x 44.2 x 24 | 1030 | 182 | wall, glow | yes |
| tenement_c | 44 x 34.6 x 22 | 592 | 212 | wall, glow |  |
| tenement_d | 27 x 36.3 x 19 | 542 | 434 | wall, glow | yes |
| stacks | 26 x 60.6 x 16.5 | 976 | 584 | wall | yes |
| workshop_a | 40 x 15.2 x 28 | 154 | 133 | wall, glow | yes |
| workshop_b | 32.5 x 26 x 41.2 | 260 | 170 | wall, glow | yes |
| workshop_c | 28 x 18.8 x 23.8 | 890 | 218 | wall, glow |  |
| pipes | 24 x 7.7 x 5.6 | 572 |  | wall | yes |
| water_tank | 10.4 x 24.1 x 10.1 | 344 | 225 | wall | yes |
| lamp | 17 x 7.1 x 16.6 | 116 |  | wall, glow |  |

### mines
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| headframe | 32 x 47.9 x 66.5 | 3642 | 706 | wall, glow | yes |
| drill_rig | 32 x 38 x 31.2 | 2224 | 604 | wall, glow | yes |
| refinery | 63 x 51 x 50 | 3229 | 847 | wall, glow | yes |
| helium_tank | 28 x 20.6 x 27.3 | 1054 | 495 | wall, glow | yes |
| conveyor | 16 x 17.1 x 42.8 | 820 | 228 | wall, glow | yes |
| tunnel_mouth | 66.1 x 29.1 x 60.2 | 364 | 300 | wall, glow | yes |
| slag_heap | 45.5 x 13.5 x 45 | 220 | 45 | wall |  |

### military
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| fort_wall | 24.6 x 18.6 x 21.8 | 238 | 190 | wall, glow | yes |
| fort_gate | 56 x 32 x 34 | 566 | 246 | wall, flag, glow | yes |
| fort_tower | 18 x 41.4 x 18 | 480 | 253 | wall | yes |
| barracks | 42 x 21.4 x 36 | 476 | 262 | wall, flag, glow | yes |
| shield_generator | 48 x 31.4 x 46.8 | 976 | 505 | wall, glow | yes |
| parade_ground | 62.1 x 11.6 x 48.1 | 950 |  | wall, flag, glow | yes |
| gun_tower | 22 x 25.8 x 30.3 | 458 | 279 | wall | yes |

### worlds
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| ice_dome | 74.2 x 29.7 x 74.2 | 3864 | 1164 | wall, glass | yes |
| cliff_house | 54.8 x 57.7 x 41.6 | 1140 | 216 | wall | yes |
| sea_platform | 50.3 x 55.2 x 54.1 | 1344 | 567 | wall | yes |
| pier | 10 x 10.1 x 35.7 | 414 |  | wall, glow | yes |
| sail_barge | 7 x 22.1 x 26 | 144 |  | wall | yes |
| ferry | 10 x 14.2 x 34 | 110 |  | wall | yes |
| volcano_hold | 65.6 x 74 x 69.7 | 956 | 588 | wall, glow | yes |
| space_elevator_base | 116.1 x 400 x 116.1 | 1802 | 967 | wall, glow | yes |
| greenhouse | 40 x 6.2 x 22 | 902 | 232 | wall, glass, glow | yes |
| dock_crane | 36 x 44.9 x 49.4 | 1938 | 394 | wall, glow | yes |
| station_deck | 120 x 5.2 x 40 | 438 | 410 | wall | yes |
| station_module | 46 x 27.7 x 31.1 | 808 | 496 | wall, glow | yes |
| farm_field | 60 x 3.5 x 40 | 90 |  | wall |  |
| farm_barn | 28.8 x 12 x 21.9 | 170 |  | wall, glow | yes |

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
| open_car | 2 x 1.4 x 5 | 304 | 216 | wall | yes |
| hauler | 3.7 x 3.7 x 13.5 | 198 | 174 | wall | yes |
| tram | 3.1 x 3.7 x 22.2 | 234 | 234 | wall | yes |
| shuttle | 17.2 x 7.6 x 24 | 508 | 306 | wall | yes |
| patrol_craft | 9.5 x 3.1 x 10.7 | 452 | 276 | wall | yes |

### people
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| gold_officer | 0.74 x 2.11 x 0.68 | 3738 | 114 | figure |  |
| gold_officer_f | 0.69 x 2.02 x 0.64 | 4101 | 114 | figure |  |
| gold_knight | 1.01 x 2.15 x 0.66 | 4368 | 152 | figure |  |
| gold_knight_f | 0.94 x 2.05 x 0.62 | 4747 | 152 | figure |  |
| gold_knight_helm | 1.01 x 2.3 x 0.68 | 3486 | 164 | figure |  |
| gold_lord | 0.74 x 2.11 x 0.52 | 3228 | 110 | figure |  |
| gold_lady | 1.13 x 2.02 x 0.98 | 3645 | 102 | figure |  |
| silver_m | 0.69 x 1.86 x 0.53 | 3562 | 128 | figure |  |
| silver_f | 0.64 x 1.77 x 0.51 | 3660 | 128 | figure |  |
| copper_m | 0.58 x 1.79 x 0.43 | 3424 | 110 | figure |  |
| copper_f | 0.53 x 1.69 x 0.41 | 3534 | 110 | figure |  |
| white_m | 0.81 x 1.85 x 0.7 | 3254 | 92 | figure |  |
| white_f | 0.8 x 1.79 x 0.68 | 3242 | 92 | figure |  |
| blue_m | 0.49 x 1.84 x 0.32 | 2648 | 100 | figure |  |
| blue_f | 0.41 x 1.77 x 0.3 | 2650 | 100 | figure |  |
| yellow_m | 0.58 x 1.8 x 0.47 | 3454 | 128 | figure |  |
| yellow_f | 0.56 x 1.71 x 0.45 | 3540 | 126 | figure |  |
| green_m | 0.52 x 1.78 x 0.33 | 3366 | 118 | figure |  |
| green_f | 0.43 x 1.68 x 0.34 | 3416 | 118 | figure |  |
| violet_m | 0.57 x 1.81 x 0.44 | 3406 | 109 | figure |  |
| violet_f | 0.73 x 1.82 x 0.63 | 3799 | 109 | figure |  |
| orange_m | 0.61 x 1.8 x 0.36 | 3433 | 114 | figure |  |
| orange_f | 0.5 x 1.71 x 0.33 | 3472 | 114 | figure |  |
| docker_m | 0.64 x 1.79 x 0.36 | 2526 | 98 | figure |  |
| docker_f | 0.53 x 1.71 x 0.33 | 2546 | 98 | figure |  |
| brown_m | 0.6 x 1.74 x 0.41 | 3320 | 126 | figure |  |
| brown_f | 0.66 x 1.63 x 0.53 | 3400 | 100 | figure |  |
| pink_m | 0.52 x 1.75 x 0.38 | 3300 | 112 | figure |  |
| pink_f | 0.74 x 1.67 x 0.63 | 3828 | 92 | figure |  |
| trooper | 0.71 x 1.86 x 0.5 | 2658 | 128 | figure | yes |
| trooper_f | 0.67 x 1.76 x 0.47 | 2634 | 128 | figure | yes |
| mine_guard | 0.7 x 1.82 x 0.49 | 3658 | 134 | figure | yes |
| palace_guard | 0.85 x 2.18 x 0.72 | 3040 | 167 | figure |  |
| giant_m | 1.09 x 2.51 x 0.69 | 4944 | 171 | figure |  |
| giant_f | 0.92 x 2.33 x 0.65 | 5206 | 171 | figure |  |
| giant_helm | 1.05 x 2.51 x 0.67 | 3004 | 197 | figure | yes |
| giant_black | 1.05 x 2.51 x 0.67 | 4640 | 185 | figure | yes |
| miner_m | 0.54 x 1.68 x 0.43 | 3663 | 142 | figure |  |
| miner_f | 0.44 x 1.59 x 0.4 | 3691 | 142 | figure |  |
| red_man | 0.53 x 1.68 x 0.31 | 3186 | 114 | figure |  |
| red_woman | 0.82 x 1.58 x 0.7 | 4564 | 108 | figure |  |
| red_wife | 0.59 x 1.56 x 0.48 | 3612 | 100 | figure |  |
| child_m | 0.35 x 1.23 x 0.23 | 3008 | 116 | figure |  |
| child_f | 0.42 x 1.16 x 0.36 | 3986 | 114 | figure |  |
| load_crate | 0.44 x 0.31 x 0.33 | 44 | 28 | figure |  |
| bench_seat | 0.62 x 0.48 x 0.42 | 32 | 12 | figure |  |
| console | 0.66 x 1.16 x 0.37 | 96 | 40 | figure |  |

### banners
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| banner_small | 1.6 x 3.7 x 0.7 | 56 |  | wall, flag | yes |
| banner_long | 6.8 x 24.2 x 0.2 | 44 |  | wall, flag | yes |
| flag_pole | 5.1 x 12.6 x 1 | 124 |  | wall, flag | yes |
| standard | 1.2 x 5.7 x 0.4 | 80 |  | wall, flag | yes |

### famous1
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| cave_home_a | 8.1 x 5.6 x 6.9 | 260 | 108 | wall, glow |  |
| cave_home_b | 8 x 5.6 x 6.9 | 200 | 98 | wall, glow |  |
| cave_home_c | 6.8 x 5.6 x 6.9 | 260 | 108 | wall, glow |  |
| rope_ladder | 0.8 x 7.6 x 0.7 | 236 |  | wall |  |
| tavern | 18 x 7.1 x 17.5 | 302 | 154 | wall, glow |  |
| long_table | 5.4 x 1.2 x 2.5 | 176 |  | wall |  |
| gallows | 18 x 14.6 x 20.2 | 702 | 366 | wall, glow |  |
| pot | 57.2 x 22 x 57.2 | 1338 | 866 | wall |  |
| tunnel_arch | 22 x 13.6 x 53.7 | 324 | 152 | wall, glow |  |
| claw_drill | 104.2 x 114 x 37.5 | 3150 | 1132 | wall | yes |
| spiderworm | 2.9 x 1.3 x 3.2 | 274 | 186 | wall |  |
| grav_lift | 11 x 2.5 x 11 | 396 | 364 | wall |  |
| silk_pole | 6 x 5.6 x 1.5 | 420 |  | wall |  |
| pit_head | 116 x 63.7 x 136.4 | 2530 | 840 | wall, glass, glow |  |
| deck_black | 64 x 13 x 48.6 | 140 | 116 | wall |  |
| pine | 9.8 x 21.8 x 9.5 | 108 | 50 | wall |  |
| stone_lion | 7.4 x 13.6 x 18 | 3046 |  | wall | yes |
| agea_spire_a | 68.4 x 337.7 x 68.4 | 1154 | 206 | wall, glow |  |
| agea_spire_b | 76 x 274.6 x 54 | 1946 | 306 | wall, glow |  |
| agea_spire_c | 64.2 x 230.5 x 64.2 | 2070 | 664 | wall, glass, glow |  |
| agea_citadel | 387.8 x 807.3 x 396.9 | 24736 | 3676 | wall, glass, flag, glow | yes |
| kilotower_a | 128 x 989 x 110 | 712 | 336 | wall, glow |  |
| kilotower_b | 125.1 x 910.3 x 125.1 | 2344 | 643 | wall, glow |  |
| kilotower_c | 108 x 893 x 108 | 900 | 468 | wall, glow |  |
| obelisk | 14 x 37 x 13.6 | 90 | 82 | wall, glow | yes |
| steel_wall | 240 x 209.4 x 62.2 | 904 | 424 | wall | yes |
| steel_gate | 240 x 235 x 128.5 | 442 | 234 | wall, flag, glow | yes |
| rock_dock | 220 x 160 x 121 | 780 | 616 | wall, flag | yes |
| rock_barracks | 160 x 144 x 85.2 | 934 | 282 | wall, flag, glow | yes |
| sword_tower | 426 x 2007 x 244.3 | 3106 | 1344 | wall, glow |  |
| sword_vines | 93.7 x 92.6 x 40.1 | 2604 | 240 | wall, leaf |  |
| senate | 256.1 x 78 x 261 | 15974 | 2430 | wall, glow |  |
| black_hall | 178 x 61.5 x 98 | 10954 | 546 | wall, glow |  |
| moon_spire | 67.5 x 382 x 67.5 | 704 | 208 | wall, glow |  |
| estate_a | 117.8 x 52 x 105.7 | 1288 | 716 | wall, glass, glow |  |
| estate_b | 109.8 x 49 x 105.7 | 1490 | 729 | wall, glass, glow |  |
| estate_c | 125.8 x 30.6 x 93.7 | 2608 | 878 | wall, glass, glow |  |
| ivory_trunk | 4.9 x 9.9 x 5 | 104 | 48 | wall |  |
| lilac_crown | 7.2 x 7.4 x 8.2 | 22 | 8 | leaf |  |
| white_bridge | 180 x 21.4 x 15.6 | 1040 | 530 | wall |  |
| moon_gate | 30.2 x 21.9 x 8.4 | 442 | 154 | wall |  |
| stack_tower_a | 92.3 x 1062.1 x 92.3 | 1418 | 357 | wall |  |
| stack_tower_b | 93.9 x 1272 x 91.9 | 1438 | 428 | wall |  |
| stack_tower_c | 108.8 x 1566.6 x 108.8 | 1394 | 374 | wall |  |
| sky_opera | 132.1 x 84 x 132.1 | 3378 | 842 | wall, glow |  |
| slum_wall_a | 72 x 428 x 42 | 1528 | 274 | wall, glow | yes |
| slum_wall_b | 72 x 356.1 x 42 | 1508 | 250 | wall, glow | yes |
| slum_wall_c | 72 x 460.5 x 42 | 1810 | 298 | wall, glow | yes |
| lost_tavern | 76 x 330 x 52 | 1554 | 1122 | wall, glow |  |
| wash_line | 34 x 3.8 x 0.5 | 160 | 78 | wall |  |
| skyway | 200.7 x 26.5 x 14.1 | 208 | 96 | wall |  |
