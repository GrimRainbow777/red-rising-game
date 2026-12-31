# The footage library of the HC

What the screens of the news show: 1280 x 720 each, without words or interface, and a copy of 480 x 270 for thumbnails under `small/`. Everything was filmed in the game's own 3D world (`tools/footage/takes.txt` has the camera of every picture, `tools/footage/sets.txt` the stages) and graded with `tools/make_footage.py`. The great halls (`address`, `black`, `throne`, `oath`, `praetorians`, `kneel`, `senate_1`, `treaty`, `bribe`, `strike_1`, `plague`, `uprising_1`) are rendered in Blender with the people of the game (`tools/footage/society.py`, `folk.py`). A key with `_1` and `_2` has two versions that take turns.

## Places

One picture for each province. The subject stands in the middle band, so that a strip of 384 x 130 still shows it. The strip looks best when its middle lies at half the height of the picture, but a little higher for these: `place_0` .45, `place_3` .36, `place_21` .42, `place_31` .36, `place_42` .42.

- `place_0` Olympus Mons: the great hall with its golden gate on the edge of the cliff, snow behind it
- `place_1` Arcadia: the great silo and its farms in the late sun
- `place_2` Tharsis: the open mine from its rim, trucks on every step, the great mountain in the dust
- `place_3` Lykos: the common of the mining township under its four-sided screen
- `place_4` Agea: the towers of the capital between the walls of the valley, the river in front
- `place_5` Chryse: the harbor and its tall towers at sunset
- `place_6` Acidalia: a hull on the slip of the island yards
- `place_7` Argyre: the garrison on its island
- `place_8` Syrtis: the brown city under the crater, sun behind it
- `place_9` Hellas: the foundries at night
- `place_10` Elysium: cities on their table mountains, joined by bridges
- `place_11` Utopia: islands around the great shaft
- `place_12` Phobos: the moon as a ball of towers, Mars behind it
- `place_13` Attica: seven peaks full of banks
- `place_14` The Southern Ice: spires, snow and fires
- `place_15` The Citadel: the park, the Senate and the foot of the tower, Earth above
- `place_16` The High City: the white blossom above the clouds of Luna, Earth behind it
- `place_17` Sea of Serenity: the crowded shore, Earth above it
- `place_18` Mare Anguis: the harbor districts at night
- `place_19` Far Side: refineries under a black sky
- `place_20` Flaminius Docks: the orbital dock over Luna
- `place_21` Africa: a ship on its pad in the savanna
- `place_22` Asia: a street of towers and signs at dusk
- `place_23` The Americas: silos and a grain ship in the dry fields
- `place_24` South Pacifica: the sea farms before their silos
- `place_25` Europe: the old Senate hall and its park in autumn
- `place_26` Ishtar: the palace of terraces under green mountains
- `place_27` Aphrodite: the lotus palace in its lagoon
- `place_28` Lada: the reef and the hole in it
- `place_29` Venusian Shipyards: domes and booms over the planet
- `place_30` Caloris: the crater city, ring after ring
- `place_31` Borealis: the tower of light over its mirrors
- `place_32` Discovery: homes and lifts on the wall of the metal mine
- `place_33` Hildas Station: the star of docks and its mast
- `place_34` Ceres: the reserve under its web of steel
- `place_35` Ganymede Dockyards: the great ring and its berths over the moon
- `place_36` Ganymede: the hanging palace, Jupiter behind it
- `place_37` Io: the labyrinth and its square in yellow dunes, Jupiter behind them
- `place_38` Europa: the sea castle
- `place_39` Callisto: the training grounds
- `place_40` Titan: amber towers at the lake, Saturn in the haze
- `place_41` Iapetus: twin towers before the black mountain
- `place_42` Enceladus: the ice canyon under the rings

## Events

- `address` the white hall in which the Sovereign speaks: the pyramid in its golden ring, steps, two fires, nobody there
- `black` the same sign in dark steel over a bank of candles: mourning, a House that is gone, a dark screen
- `reform` a new law on a tall stone, and the Colors reading it
- `throne` the Morning Throne before its window at sunrise, empty, the Guard at its steps
- `kneel` one Gold on a knee before another
- `oath` knights of many Houses kneel in rows, one figure in white with open arms before the throne
- `praetorians` the Guard in two rows, purple and black, the throne at the end
- `senate_1` the white funnel of ten levels from inside, hundreds of Senators, a speaker on the podium in the light; `senate_2` the white bowl of the Senate in its park, Earth behind it
- `ceremony` a White with the laurel, petals in the air
- `treaty` a red and a white party at a long dark table, candles, the sealed paper in front, evening in the windows
- `bribe` a small box full of gold changes hands between columns, the lights of a city behind
- `guest` somebody comes down the ramp of a shuttle between two rows of knights
- `gala` the winter on the roof: chandeliers in the air, tables around the frozen lake
- `drama` the stage of the opera, a singer before a silver moon
- `legions_1` standards and ranks before the arch; `legions_2` columns march into their ships at dusk
- `battle_1` an attack on a wall; `battle_2` a city at the water under smoke
- `rain_1` the Iron Rain from above; `rain_2` the shield of a city breaks under it
- `fleet_1` two dreadnoughts bow to bow; `fleet_2` the line under fire over a planet
- `boarding` the first one through a glowing hole in the hull
- `mutiny` a speaker over the raised arms of an engine deck
- `duel_1` two razors meet in sparks; `duel_2` blade against blade; `circuit` the ring from above before the first blow
- `triumph_1` the avenue, its crowd and the chariot from above; `triumph_2` the white horses, the victor behind them
- `uprising_1` a crowd with raised hands, somebody with a red flag above it, searchlights of the Grays; `uprising_2` a street full of torches
- `strike_1` miners sit on the ground before the great claw of their drill, their tools laid down; `strike_2` a crowd blocks the gate
- `raid` a tank farm burns, some people run
- `massacre` a lantern and a scarf on an empty street, a line of Grays far away
- `gallows` the empty frame on the common, from afar
- `base` Grays cut a ring out of the steel door of a hidden base in an old mine, and a Gold waits beside the rails
- `refuge` a hidden city in a cave
- `pirate` the sign of the slingBlade on every screen of a street
- `plague` a mother and a child before the curtains of a ward, shadows of the Yellows on them
- `relief` food is given out
- `terraform` a family at the mouth of a tunnel, and green land outside
- `mine_1` a shift looks at the claw drill that hangs in the deep shaft; `mine_2` a drill on the floor of the great hole
- `market_1`, `market_2` stalls and people
- `docks_1` ribs of a warship at dawn, welders inside; `docks_2` the orbital yard with ships at every berth
- `ice` longships before the frozen shore of the clans, fires and spires behind them
- `weather` a storm over the sea castle
- `advert` the lotus palace over a bright lagoon, as in a film that sells travels
