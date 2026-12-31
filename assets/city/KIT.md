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
| tree_a | 8.3 x 9.5 x 7.9 | 1166 | 200 | wall, leaf |  |
| tree_b | 9.7 x 13.8 x 10.7 | 1310 | 226 | wall, leaf |  |
| tree_c | 6.2 x 7.1 x 5.9 | 942 | 152 | wall, leaf |  |
| tree_d | 12.8 x 17.4 x 12.6 | 1448 | 238 | wall, leaf |  |
| palm | 9.1 x 10.6 x 9.1 | 474 | 108 | wall, leaf |  |
| cypress | 2.2 x 11 x 2.2 | 392 | 64 | wall, leaf |  |
| pine | 9.2 x 20.8 x 9 | 832 | 138 | wall, leaf |  |
| acacia | 13.5 x 9.8 x 13 | 1032 | 188 | wall, leaf |  |
| lilac_crown | 7.2 x 4.6 x 7.1 | 716 | 90 | leaf |  |
| shrub | 2.5 x 1.5 x 2.1 | 168 | 22 | leaf |  |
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
| gold_officer | 0.75 x 2.11 x 0.69 | 4790 | 114 | figure |  |
| gold_officer_f | 0.74 x 2.02 x 0.64 | 5249 | 114 | figure |  |
| gold_knight | 1.01 x 2.15 x 0.66 | 5656 | 152 | figure |  |
| gold_knight_f | 0.94 x 2.05 x 0.62 | 6113 | 152 | figure |  |
| gold_knight_helm | 1.01 x 2.3 x 0.68 | 4234 | 164 | figure |  |
| gold_lord | 0.74 x 2.11 x 0.52 | 4322 | 110 | figure |  |
| gold_lady | 1.15 x 2.02 x 0.99 | 4963 | 102 | figure |  |
| silver_m | 0.69 x 1.86 x 0.53 | 4520 | 128 | figure |  |
| silver_f | 0.64 x 1.77 x 0.51 | 4828 | 128 | figure |  |
| copper_m | 0.58 x 1.79 x 0.43 | 4310 | 110 | figure |  |
| copper_f | 0.53 x 1.69 x 0.41 | 4664 | 110 | figure |  |
| white_m | 0.81 x 1.85 x 0.7 | 4256 | 92 | figure |  |
| white_f | 0.8 x 1.79 x 0.68 | 4244 | 92 | figure |  |
| blue_m | 0.49 x 1.84 x 0.32 | 3050 | 100 | figure |  |
| blue_f | 0.41 x 1.77 x 0.3 | 3052 | 100 | figure |  |
| yellow_m | 0.58 x 1.8 x 0.47 | 4482 | 128 | figure |  |
| yellow_f | 0.56 x 1.71 x 0.45 | 4812 | 126 | figure |  |
| green_m | 0.52 x 1.78 x 0.33 | 4212 | 118 | figure |  |
| green_f | 0.43 x 1.68 x 0.34 | 4514 | 118 | figure |  |
| violet_m | 0.58 x 1.81 x 0.43 | 4772 | 109 | figure |  |
| violet_f | 0.75 x 1.82 x 0.63 | 5459 | 109 | figure |  |
| orange_m | 0.61 x 1.8 x 0.36 | 4097 | 114 | figure |  |
| orange_f | 0.5 x 1.71 x 0.33 | 4134 | 114 | figure |  |
| docker_m | 0.64 x 1.79 x 0.36 | 2932 | 98 | figure |  |
| docker_f | 0.53 x 1.71 x 0.33 | 2950 | 98 | figure |  |
| brown_m | 0.6 x 1.74 x 0.41 | 4148 | 126 | figure |  |
| brown_f | 0.66 x 1.63 x 0.53 | 4496 | 100 | figure |  |
| pink_m | 0.52 x 1.75 x 0.38 | 4498 | 112 | figure |  |
| pink_f | 0.73 x 1.67 x 0.64 | 5296 | 92 | figure |  |
| trooper | 0.71 x 1.86 x 0.5 | 3010 | 128 | figure | yes |
| trooper_f | 0.67 x 1.76 x 0.47 | 2866 | 128 | figure | yes |
| mine_guard | 0.7 x 1.82 x 0.49 | 4392 | 134 | figure | yes |
| palace_guard | 0.86 x 2.18 x 0.72 | 3592 | 167 | figure |  |
| giant_m | 1.09 x 2.51 x 0.73 | 6318 | 171 | figure |  |
| giant_f | 0.93 x 2.33 x 0.67 | 6580 | 171 | figure |  |
| giant_helm | 1.05 x 2.51 x 0.68 | 3504 | 197 | figure | yes |
| giant_black | 1.05 x 2.51 x 0.66 | 5722 | 185 | figure | yes |
| miner_m | 0.54 x 1.68 x 0.43 | 4319 | 142 | figure |  |
| miner_f | 0.44 x 1.59 x 0.4 | 4359 | 142 | figure |  |
| red_man | 0.53 x 1.68 x 0.31 | 3862 | 114 | figure |  |
| red_woman | 0.82 x 1.58 x 0.7 | 6704 | 108 | figure |  |
| red_wife | 0.61 x 1.56 x 0.5 | 4706 | 100 | figure |  |
| child_m | 0.35 x 1.23 x 0.23 | 3666 | 116 | figure |  |
| child_f | 0.42 x 1.16 x 0.36 | 5014 | 114 | figure |  |
| load_crate | 0.44 x 0.31 x 0.33 | 44 | 28 | figure |  |
| bench_seat | 0.62 x 0.48 x 0.42 | 32 | 12 | figure |  |
| console | 0.66 x 1.16 x 0.37 | 96 | 40 | figure |  |

### horse
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| horse | 0.6 x 2.5 x 2.6 | 28799 |  | horse | yes |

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

### famous2
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| needle_a | 68 x 452.6 x 68 | 456 | 384 | wall | yes |
| needle_b | 92 x 635.7 x 92 | 2822 | 779 | wall |  |
| needle_c | 48 x 352.2 x 41.6 | 724 | 394 | wall |  |
| needle_d | 37.7 x 258 x 35.9 | 1956 | 308 | wall |  |
| needle_guard | 129.9 x 292 x 119.6 | 716 | 716 | wall | yes |
| dock_arm | 132.6 x 27.6 x 36.7 | 874 | 490 | wall | yes |
| cages_a | 18 x 14.8 x 15.1 | 6220 | 260 | wall |  |
| cages_b | 18 x 14.8 x 15.1 | 5566 | 236 | wall |  |
| cages_c | 18 x 14.8 x 14.6 | 6904 | 272 | wall |  |
| hang_market | 22 x 19.9 x 14.9 | 1372 | 1304 | wall | yes |
| lattice | 62.5 x 8.9 x 9.7 | 876 | 300 | wall |  |
| dock_pod | 22.4 x 37.9 x 22.4 | 158 | 158 | wall | yes |
| welder | 7.6 x 17.8 x 39.8 | 718 | 142 | wall |  |
| hull_ribs | 270.9 x 34.6 x 37.3 | 8376 | 2708 | wall |  |
| yacht | 62 x 8.6 x 65 | 116 | 116 | wall | yes |
| raa_home | 98 x 6.7 x 74 | 4568 | 1426 | wall, glow |  |
| plain_a | 28 x 7.2 x 22 | 310 | 139 | wall, glow | yes |
| plain_b | 36 x 7.2 x 24 | 334 | 163 | wall, glow | yes |
| sea_castle | 263.2 x 252.4 x 220.6 | 3329 | 1552 | wall, flag | yes |
| silo_a | 91 x 58.3 x 39.5 | 2250 | 594 | wall, glow | yes |
| silo_b | 84.8 x 55.6 x 38.8 | 880 | 457 | wall |  |
| pivot_field | 122 x 7 x 122 | 376 | 125 | wall |  |
| launch_tower | 64 x 119.8 x 72.2 | 3226 | 679 | wall, glow | yes |
| heliostat | 15 x 11.9 x 7.2 | 32 | 22 | wall |  |
| sun_tower | 60.5 x 190 x 60.3 | 790 | 301 | wall, glow |  |
| furnace | 90.9 x 84 x 85.1 | 1518 | 663 | wall, glow |  |
| goliath | 124 x 87.1 x 35 | 370 | 370 | wall | yes |
| sphere_tank | 35.5 x 37.5 x 33.3 | 676 | 394 | wall | yes |
| old_block | 56 x 32 x 56 | 440 | 56 | wall, glow |  |
| opera | 102 x 63 x 122 | 2900 | 655 | wall, glow |  |
| old_tower | 36.4 x 92.2 x 73.2 | 694 | 194 | wall |  |
| ruin | 66 x 34.8 x 26 | 2216 | 1446 | wall |  |
| hill_a | 36 x 32.2 x 34 | 1156 | 180 | wall, glow | yes |
| hill_b | 36 x 28.9 x 34 | 1014 | 154 | wall, glow |  |
| hill_c | 36 x 32.2 x 34 | 1440 | 253 | wall, glow | yes |
| aqueduct | 48 x 33.6 x 6 | 1306 | 838 | wall |  |
| stilt_villa | 24.1 x 20.8 x 26.1 | 180 | 136 | wall | yes |
| stilt_shack | 28.5 x 16.6 x 17 | 250 | 234 | wall |  |
| neon_a | 60 x 183.1 x 60 | 606 | 550 | wall, glow |  |
| neon_b | 54 x 224.7 x 54 | 606 | 550 | wall, glow |  |
| neon_c | 66 x 155.3 x 66 | 606 | 550 | wall, glow |  |
| hanging_palace | 258 x 226 x 58.6 | 5106 | 1032 | wall, flag | yes |
| leaf_tower | 40 x 176 x 39.4 | 4886 | 780 | wall, glow |  |
| lantern_tower | 50.5 x 124.4 x 50.5 | 1662 | 468 | wall, glow |  |
| lamp_mast | 52 x 47.4 x 50.7 | 188 | 176 | wall, glow |  |
| shade_tower | 44 x 178 x 36 | 302 | 142 | wall, glow |  |
| eagle_gate | 95.5 x 55.6 x 33.2 | 600 | 338 | wall, flag, glow | yes |
| long_hall | 74 x 52.7 x 150 | 994 | 370 | wall, glow | yes |
| tents | 56 x 7.5 x 33.2 | 300 | 300 | wall, glow | yes |
| watch_mast | 10 x 35.5 x 11.1 | 454 | 118 | wall |  |
| count_house | 56 x 33.7 x 36 | 300 | 112 | wall, glow | yes |
| containers | 27.2 x 10.9 x 12.2 | 280 |  | wall | yes |

### famous3
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| freighter | 68 x 179.6 x 68 | 1634 | 878 | wall | yes |
| gantry | 170 x 205.3 x 152 | 5918 | 1038 | wall, glow | yes |
| compound_a | 33.2 x 8.7 x 33.1 | 846 | 529 | wall, glow |  |
| compound_b | 33.2 x 8.8 x 33.1 | 846 | 529 | wall, glow |  |
| shade_market | 43 x 9.6 x 24.5 | 438 | 126 | wall | yes |
| hive_a | 120 x 203.2 x 50 | 2474 | 667 | wall, glow |  |
| hive_b | 98 x 253.6 x 48 | 2648 | 840 | wall, glow |  |
| hive_c | 136 x 152.8 x 52 | 2512 | 661 | wall, glow |  |
| junk | 12.7 x 28.3 x 34.6 | 371 | 101 | wall | yes |
| river_barge | 14 x 18.2 x 78.6 | 369 | 363 | wall | yes |
| river_bridge | 266.2 x 87.2 x 34 | 2608 | 992 | wall |  |
| wheat_round | 200 x 8 x 200 | 936 | 147 | wall |  |
| wheat_square | 198 x 0.9 x 200 | 100 | 50 | wall |  |
| harvester | 30.5 x 13.2 x 23.9 | 364 | 194 | wall | yes |
| mess_hall | 49 x 13 x 25.3 | 742 | 288 | wall, glow |  |
| wind_pump | 13.6 x 19.6 x 10.1 | 486 | 135 | wall |  |
| town_tank | 21.6 x 43.6 x 20.2 | 474 | 314 | wall | yes |
| barn | 42 x 21 x 40 | 160 | 120 | wall |  |
| farm_house | 13 x 11.4 x 16.9 | 110 | 110 | wall, glow |  |
| grain_ship | 45 x 42.9 x 135.3 | 466 | 370 | wall | yes |
| gray_row_a | 38.5 x 8.4 x 14.7 | 388 | 304 | wall | yes |
| gray_row_b | 38.5 x 9.2 x 14.7 | 400 | 316 | wall | yes |
| fish_ring | 106 x 10.9 x 52 | 1286 | 530 | wall |  |
| kelp_lines | 120 x 1.3 x 67.4 | 2448 | 744 | wall |  |
| sea_stack | 41 x 68.7 x 35 | 242 | 242 | wall, leaf |  |
| beacon | 20.6 x 34.4 x 9.2 | 232 | 124 | wall | yes |
| stone_bridge | 128 x 30.6 x 24 | 2164 | 1498 | wall |  |
| great_arch | 66 x 46 x 32 | 2233 | 815 | wall, glow | yes |
| victor | 14 x 46.8 x 14 | 316 | 79 | wall |  |
| terrace_palace | 118 x 45.8 x 59 | 4184 | 1401 | wall, glow | yes |
| belvedere | 26.8 x 23.8 x 26.8 | 2070 | 531 | wall |  |
| shell_hall | 132.3 x 68 x 132.3 | 6008 | 1556 | wall, glow |  |
| pleasure_barge | 26.1 x 26.1 x 96.6 | 647 | 507 | wall | yes |
| parasols | 40.7 x 5.8 x 22.8 | 502 | 197 | wall | yes |
| pump_house | 40 x 34.5 x 30.9 | 1000 | 316 | wall |  |
| deep_crane | 16 x 108.8 x 71.1 | 1384 | 280 | wall |  |
| sail_tower_a | 58.5 x 213.8 x 58.5 | 701 | 272 | wall, glow |  |
| sail_tower_b | 53.1 x 148.8 x 53.1 | 701 | 272 | wall, glow |  |
| ring_house | 44 x 21.4 x 36 | 592 | 158 | wall, glow | yes |
| shade_wall | 120 x 39 x 24 | 444 | 168 | wall, glow | yes |
| low_hall | 86.2 x 13 x 48.4 | 340 | 279 | wall, glow | yes |
| cliff_homes_a | 48.1 x 41.2 x 15.8 | 584 | 260 | wall | yes |
| cliff_homes_b | 45.8 x 41.2 x 16.1 | 708 | 304 | wall | yes |
| cliff_homes_c | 46.7 x 41.2 x 15.2 | 886 | 370 | wall | yes |
| wheel_digger | 33 x 63.5 x 195.3 | 2836 | 856 | wall | yes |
| gallery_mouth | 30 x 23.1 x 26.7 | 210 | 176 | wall, glow |  |
| cliff_lift | 9.6 x 60.4 x 9.3 | 456 | 204 | wall |  |

### famous4
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| thorn_a | 90.5 x 260.1 x 91.9 | 2463 | 447 | wall, glow |  |
| thorn_b | 73 x 202.1 x 74.1 | 2130 | 394 | wall, glow |  |
| thorn_c | 87 x 140.1 x 88.3 | 3129 | 553 | wall, glow |  |
| vault_bank | 112 x 64 x 96 | 2858 | 627 | wall, glow | yes |
| bank_tower | 62 x 146.2 x 62 | 870 | 594 | wall, glow | yes |
| peak_fort | 346.8 x 304.1 x 229.4 | 4221 | 1225 | wall | yes |
| gondola | 3.2 x 6.8 x 5.6 | 104 | 100 | wall |  |
| snow_plow | 5.8 x 4.6 x 11.6 | 240 | 150 | wall |  |
| spire_twist_a | 114.3 x 460.4 x 123.9 | 3387 | 791 | wall, glow |  |
| spire_twist_b | 91.2 x 330.4 x 97.9 | 2693 | 671 | wall, glow |  |
| spire_twist_c | 57.9 x 206.4 x 71.9 | 2314 | 584 | wall, glow |  |
| spire_twist_d | 68.9 x 280.4 x 67.2 | 1219 | 341 | wall |  |
| brazier | 18 x 7.6 x 17.5 | 259 | 110 | wall, glow |  |
| ice_hall | 24.7 x 23.6 x 70.6 | 973 | 419 | wall, glow | yes |
| chief_hall | 76 x 75.7 x 168.5 | 1956 | 992 | wall, glow | yes |
| longship | 20 x 25.2 x 52.7 | 1040 | 302 | wall | yes |
| howl_stone | 16 x 19.5 x 20.3 | 184 | 184 | wall, glow |  |
| griffin | 20.3 x 5.3 x 13.5 | 548 | 340 | wall |  |
| griffin_nest | 8.8 x 5.3 x 13.5 | 524 | 340 | wall |  |
| gods_mount | 460 x 330.6 x 460 | 918 | 866 | wall |  |
| relay_mast | 90 x 493 x 108.3 | 4238 | 1816 | wall | yes |
| berth | 96 x 67.6 x 196.9 | 1840 | 522 | wall | yes |
| long_gun | 48 x 56 x 85.2 | 304 | 232 | wall | yes |
| deep_tank | 51.3 x 84.3 x 49.7 | 2012 | 660 | wall | yes |

### streets
| Name | Size | Triangles | Far | Surfaces | Owner's color |
| --- | --- | --- | --- | --- | --- |
| gate_avenue | 43 x 19.2 x 13 | 2408 | 724 | wall, flag, glow | yes |
| gate_street | 22.6 x 10.5 x 2.8 | 978 | 334 | wall |  |
