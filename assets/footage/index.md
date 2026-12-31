# The footage library of the HC

What the screens of the news show: 1280 x 720 each, without words or interface, and a copy of 480 x 270 for thumbnails under `small/`. All of them are rendered in Blender out of the game's own cities, houses, ships and people (`tools/footage/society.py` says how to run it, `events.py` has the stages of the events, `places.py` builds a city after what the game writes down about it, `takes.txt` has the camera of every city) and graded with `tools/make_footage.py`, so that they look like one program. `near/` says how near everything in a picture is, for the slow camera of the HC (`tools/make_near.py`). A key with `_1` and `_2` has two versions that take turns.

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
- `place_16` The High City: towers and gardens above a sea of clouds, Earth behind them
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
- `reform` a new law on a stone before a great hall, a Copper reads it out, and those it is about listen
- `throne` the Morning Throne before its window at sunrise, empty, the Guard at its steps
- `kneel` a lord in white lays both hands on the bowed head of somebody in a plain coat, guards far behind
- `oath` over the shoulders of the last ones in a full hall: one of them has raised a hand, far in front a figure in white with open arms before the throne
- `praetorians` the Guard in two rows, purple and black, the throne at the end
- `senate_1` the white funnel of ten levels from inside, hundreds of Senators, a speaker on the podium in the light; `senate_2` the white bowl of the Senate in its park, Earth behind it
- `ceremony` a White sets the laurel on somebody who kneels, on the steps before the columns, in the light of the morning
- `treaty` a red and a white party at a long dark table, candles, the sealed paper in front, evening in the windows
- `bribe` a Gold holds out a small chest full of gold, another one seen from behind reaches into it, the lights of a city behind
- `guest` somebody comes down the ramp of a shuttle at night between two rows of guards
- `gala` forty candelabra, one staircase, and somebody at the top of it
- `drama` the opera: a painted town in flames, one voice, and a dark hall
- `legions_1` the legions come through the arch in the evening, their standards ahead; `legions_2` two long rows, a ramp and a warm hold while the light goes
- `battle_1` a Gold leads her soldiers over a barricade into a burning street; `battle_2` ships and smoke over a city at the water
- `rain_1` the Iron Rain from above, falling towards the dark side of a world; `rain_2` the Rain over a city, and the guns on the roofs that answer
- `fleet_1` two fleets bow to bow; `fleet_2` one line of light, and at its end a great ship that burns
- `ships_1` a fleet in formation, all on one course; `ships_2` the same fleet in line ahead, one great ship behind the other. Nobody fights in either: for arrivals and for everything quiet that is told about ships. No world is near
- `boarding` the first one through a glowing hole in the hull
- `mutiny` a speaker over the raised arms of an engine deck
- `duel_1` two razors meet in sparks; `duel_2` one is on a knee and still holds the other off; `circuit` the ring before the first blow. In all three both fighters stand right of the middle and high, because whoever presents them covers the left third and the words lie at the bottom
- `triumph_1` the avenue and its crowd from the balcony of a palace; `triumph_2` the white horses, the victor behind them
- `uprising_1` a crowd with raised hands, somebody with a red flag above it, searchlights of the Grays; `uprising_2` the low streets by night, with torches
- `strike_1` miners sit on the ground before the great claw of their drill, their tools laid down; `strike_2` nobody lifts a crate at the docks, a scythe is painted on a container
- `raid` tanks burn behind the wall, and people in masks run off with sacks and boxes
- `massacre` the steps of a high house, its gates open, nobody left, and a golden laurel where it fell
- `gallows` a square at first light, the ropes empty, the crowd silent
- `base` Grays cut a ring out of the steel door of a hidden base in an old mine, and a Gold waits beside the rails
- `refuge` a hidden town in a hall of rock, and two people who come home
- `pirate` a burning helm on every screen of a city
- `plague` a mother and a child before the curtains of a ward, shadows of the Yellows on them
- `relief` bread is given out at a long table in a poor street
- `terraform` people from the deep mines see the sky for the first time and sit down on the grass
- `mine_1` a shift in a new tunnel looks into the camera; `mine_2` the great drill in its shaft and the small people beside it
- `market_1` the night market of a rich town; `market_2` the arcade where the Silvers trade, by evening
- `docks_1` a hauler is loaded, and every crate goes over the scales; `docks_2` the orbital yard with ships at every berth
- `ice` somebody in gold before the clans of the ice, with an open hand
- `weather` a storm over the sea castle, for Europa only (HcFilm.Aloft)
- `ash` it rains ash over the low streets, and somebody has hung out the washing
- `advert` a film that sells something: a round stage, a lot of light, and a flacon
