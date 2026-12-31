# The sounds of the game

What there is to hear, and what each sound is for. The recipes are in `fx_*.py` and `music_*.py`, `make.py` cooks them, `look.py` shows and measures them, and `make.py plan` compares this list with the recipes.

**The world of these sounds.** An empire of the far future that dresses like Rome. Golds rule from halls of marble: their sounds are stone, bronze, glass, a choir far away. Below them people work in mines and ships: rock, iron, steam, worn machines. War is heavy, close and frightening, never fun. Nothing beeps like a toy, nothing sounds like a cartoon, nothing is bright for the sake of being bright. What is heard often is short, dark and quiet; what is heard once in a match may be large.

**Rules.** No spoken words, only the melody of speech. No tune that already exists. Whatever comes often has several takes. A one-shot starts within 5 ms, because it belongs to something seen, unless the list gives it a slower start, and its tail dies away by itself. A loop never lets one hear where it begins again: no single event in it that one would recognize, unless the list asks for it. Times in the list are seconds from the start of the sound, and they are exact: the picture has them too.

Each line: `name` | takes | length in seconds | loudness (LUFS) | what it is. *loop* marks a loop.

## fx_ui.py, group ui: the desk

ui_hover | 3 | .1 | -45 | the pointer rests on something that can be pressed
ui_click | 3 | .2 | -31 | any button
ui_door | 1 | .6 | -27 | a way into the game, or a card that is chosen
ui_order | 2 | .4 | -28 | an order lies on the table: a metal tag that is set down
ui_undo | 1 | .4 | -30 | the tag is lifted and slides back
ui_refuse | 1 | .3 | -31 | a bolt that does not move
ui_page | 1 | .7 | -34 | one page of the menu gives way to the next
ui_open | 1 | .8 | -29 | a window opens: a plate of stone glides in
ui_close | 1 | .6 | -31 | and out again

## fx_desk.py, group ui: moments of a turn, and Festus

ui_seal | 1 | 2.6 | -20 | End turn: a heavy plate of bronze and stone falls into its lock (0), then a low swell like a held breath, that ends open
ui_turn | 1 | 3.5 | -25 | a new turn: one clear bronze bell in a hall of marble, warm, not a church
ui_tick | 3 | .06 | -38 | a slider moves by one: a fine ratchet
ui_land_own | 1 | .4 | -30 | a province is chosen on the map: a firm soft click on a map table with a warm tone; the next three are the same click with another tone
ui_land_free | 1 | .4 | -31 | a minor House: neutral, wood
ui_land_foe | 1 | .4 | -30 | a rival: darker, metal
ui_land_rising | 1 | .4 | -30 | the Rising: rough, dull, rock
ui_ask | 1 | .9 | -28 | something would be lost, are you sure: one low dull tone of warning
ui_fail | 1 | .6 | -28 | it did not work: a lock that does not turn, a muted low buzz of metal
ui_saved | 1 | .9 | -28 | a seal is pressed into wax, a small bright tone
ui_torn | 1 | .5 | -29 | a save is deleted: a wax seal breaks, paper is crushed
ui_sweep | 1 | .6 | -28 | all orders are taken back: a handful of metal tags swept from the table
ui_card | 2 | .25 | -34 | a small card slides out of a panel: thin slate
ui_fold | 1 | .4 | -30 | a dialog folds to a bar: heavy paper, folded once
ui_leaf | 3 | .4 | -31 | a page of the manual is turned: heavy paper
ui_line | 1 | 1.4 | -30 | a line of light is drawn from the middle to both edges in .9 s: a thin string of steel, drawn apart to left and right
ui_unroll | 1 | 1.0 | -28 | the globe unrolls into a flat map: a large sheet of thin metal spreads, with a shimmer of a hologram
ui_roll | 1 | .8 | -29 | and rolls up again
ui_dice | 1 | .7 | -30 | other rivals: three dice of bone on marble
ui_pennant | 1 | .4 | -29 | a House joins the match: a pole of wood is set on stone, a bit of cloth
ui_gears | 1 | 1.0 | -28 | another map is chosen: an orrery of brass locks into another position
ui_crack_1 | 1 | .7 | -26 | a stone of the pyramid gets a hairline crack
ui_crack_2 | 1 | 1.0 | -23 | a deep crack in marble
ui_crack_3 | 1 | 1.4 | -21 | the stone breaks, and pieces fall
ui_heal | 1 | 1.1 | -27 | grains run back and the stone closes with a warm knock at .7
ui_rival_claims | 1 | 3.5 | -20 | a rival claims the seat: an alarm horn over a city, far away, and a low gong
ui_drum | 1 | 1.4 | -24 | one stroke of a royal drum: played once for each turn that is left
ui_reach | 1 | 1.8 | -25 | the seat is within reach: a high bell with a rising third
ui_broke | 1 | 1.0 | -25 | the House cannot pay its legions: an empty chest, a hollow knock of wood and a low tone
ui_radar | 1 | 1.7 | -28 | a world is in danger: three soft low pulses at 0, .52 and 1.04
ui_more | 1 | .4 | -33 | the numbers of the new turn: a short run of coins, up
ui_less | 1 | .4 | -33 | the same, down
fest_note | 2 | 1.0 | -29 | Festus has something to say (an old Copper, a teacher with dry humor): a small bell of copper and two warm plucked low notes, D3 and A3
fest_full | 1 | 3.0 | -27 | his motif complete: D3 A3 G3 F3 E3 D3, plucked, with the bell at the end; friendly
fest_low | 1 | 1.1 | -29 | the same as fest_note, but he is worried: a tone lower, darker
fest_done | 1 | .6 | -30 | a step is done: a pen makes a tick, two small notes up
fest_chapter | 1 | 2.2 | -26 | a chapter is done: a short warm fanfare on small instruments, and coins that are laid down
fest_no | 1 | .35 | -31 | a click beside the frame: a finger on wood, twice
fest_cough | 2 | .6 | -30 | a remark: a dry knock of wood with a small slide, humorous
caste_gold | 1 | .9 | -29 | the panel of the Golds is opened: a small bell and silk
caste_silver | 1 | .7 | -30 | a coin rings on marble
caste_copper | 1 | .6 | -30 | a stamp, and a ring of keys
caste_blue | 1 | .8 | -30 | a calm tone of a ship's console, two notes
caste_gray | 1 | .5 | -30 | heels that come together
caste_red | 1 | .7 | -29 | a pick on rock, a breath

## fx_orders.py, group ui: an order is planned

Dry, close, on the table of the player: what will happen is only hinted at. Quieter and shorter than the deed itself. The first 60 ms should already say what it is.

ord_favor | 1 | .9 | -26 | favor for a Color: a warm small chime and a murmur of approval
ord_relief | 1 | 1.0 | -26 | food for the hungry: crates are set down, a warm chord
ord_threat | 1 | .8 | -25 | intimidate: one hard step of a boot and a low cold note
ord_crackdown | 1 | 1.1 | -24 | visors snap shut, a row of shields strikes the ground at .45
ord_quota_mild | 1 | 1.0 | -27 | the quota of the mines: a heavy lever is released, a sigh of steam
ord_quota_even | 1 | .6 | -27 | the lever by one notch
ord_quota_hard | 1 | 1.2 | -25 | two notches, and a drill that begins to scream far below
ord_plague | 1 | 1.4 | -25 | a cruel means: a cough in a gallery, a dark breath
ord_vipers | 1 | 1.3 | -25 | pit vipers: a hiss and a dry rattle, low bed as before
ord_gas | 1 | 1.4 | -25 | a valve is opened, gas hisses, low bed as before
ord_recruit | 1 | 1.0 | -25 | boots fall into line, one drum
ord_obsidians | 1 | 1.8 | -23 | Obsidians are called: a deep horn in icy wind, a low chant from the throat
ord_march | 1 | 1.1 | -26 | legions march on own land: a few steps of many boots
ord_attack | 1 | 1.5 | -23 | legions attack: boots, armor, a war drum
ord_rain | 1 | 3.0 | -19 | the Iron Rain, the greatest order of war: a horn of the fleet far away (0), suits lock into their tubes one after another (.6 to 1.5), a deep drop at 1.8
ord_forts | 1 | 1.0 | -25 | a block of stone drops into a wall
ord_mines | 1 | 1.1 | -25 | a drill bites into rock
ord_markets | 1 | 1.1 | -26 | a crane, a chain, a rush of voices
ord_spy | 1 | .9 | -28 | informants: a whisper, a click of a radio
ord_bribe | 1 | .9 | -26 | a heavy purse in cloth, a whisper
ord_parley | 1 | 1.4 | -26 | talks with rebels: the static of a worn radio, one low hummed note, D3
ord_court | 1 | 1.0 | -27 | a minor House is courted: two glasses touch, a short run of a harp
ord_honor | 1 | 1.2 | -25 | somebody is appointed or rewarded: a pin is fastened, a short salute of soft brass
ord_guest | 1 | 1.5 | -25 | a hostage: a large door opens, one low string
ord_guest_home | 1 | 1.5 | -26 | the hostage goes home: a door closes, a ship leaves
ord_guest_dead | 1 | 2.0 | -23 | the hostage shall die: a razor is drawn, a dead bell. It frightens
ord_duel | 1 | 1.1 | -24 | the white glove is thrown: leather slaps on marble, a razor hisses stiff at .35
ord_war | 1 | 2.4 | -20 | war is declared: a war horn, one great drum
ord_break | 1 | .8 | -23 | a truce is broken: a wax seal and glass break (played before ord_war)
ord_truce | 1 | 1.3 | -27 | a truce is offered: a soft bell, a seal pressed on paper
ord_sell | 1 | .9 | -27 | helium-3 is sold: a tank uncouples, coins run up
ord_buy | 1 | .9 | -27 | helium-3 is bought: coins run down, a tank couples on
ord_law | 1 | 1.4 | -25 | a law: three strokes of a chisel, a heavy seal at .9
ord_claim | 1 | 4.0 | -18 | the claim on the seat of the Sovereign, the greatest of all orders: a gong in a huge hall, a choir that rises and stops open
ord_fleet | 1 | 1.3 | -25 | the fleet sails: a tone on a bridge, engines spool up
ord_shell | 1 | 1.1 | -24 | attack another fleet with guns: great guns are loaded
ord_board | 1 | 1.1 | -24 | board it: grapples clamp on a hull
ord_speak | 1 | 1.0 | -26 | speak to its crews: a loudspeaker opens, hum and a click
ord_docks_open | 1 | 1.4 | -25 | the docks of Phobos: huge gates roll open
ord_docks_toll | 1 | 1.1 | -25 | the gate stops half way, a coin
ord_docks_closed | 1 | 1.2 | -24 | the gates slam and lock
ord_triumph | 1 | 1.9 | -24 | a Triumph with bread for all: trumpets and a crowd far away, bright, bells
ord_chains | 1 | 1.9 | -24 | a Triumph with prisoners: the same darker, chains drag
ord_screens_buy | 1 | 1.0 | -26 | the public screens are bought: a glossy little jingle, coins
ord_screens_bend | 1 | 1.1 | -26 | the story is bent: the jingle bends out of tune, a pen strikes a line
ord_screens_black | 1 | 1.1 | -25 | the screens go black: a heavy switch, all hum dies
ord_truth | 1 | 2.0 | -24 | the truth for the Obsidians: the seal of a helmet opens, polar wind, one breath

## fx_decide.py, group ui: a question, and its answer

Questions are stings of 2 to 4 s that end open, over the closing of the dialog before them. They begin softly within .1 s, not with a blow, unless the list says so.

ask_duel | 1 | 3.5 | -21 | somebody is challenged: a glove on marble (0), a razor hisses stiff (.5), a hall that falls silent, one low bell
ask_pirate | 1 | 3.5 | -22 | a stolen broadcast: bursts of static, and through it the Red motif D4 F4 E4 A3 hummed by one voice
ask_strike | 1 | 3.5 | -23 | machines stop one by one until it is quiet
ask_fire | 1 | 3.0 | -22 | fire, far shouting
ask_threat | 1 | 2.8 | -22 | a dark hit and a held low string: rifles, blades, blood
ask_quarrel | 1 | 2.8 | -23 | two sharp voices without words, a glass breaks at 1.4
ask_hidden | 1 | 4.0 | -23 | a secret below the ground: a lift goes down a very long way, then an immense cave with far life in it
ask_ice | 1 | 3.5 | -23 | Obsidians: wind over ice, heavy steps in snow, a deep horn far away
ask_snakes | 1 | 2.5 | -24 | a hiss in a tunnel, drops
ask_dark | 1 | 3.0 | -24 | a cell or a back room: a chain, instruments in a tray of steel, a breath
ask_rockfall | 1 | 4.0 | -20 | a mine collapses: rock falls far below, then dust and silence
ask_knock | 1 | 4.0 | -24 | they are alive down there: three knocks on a pipe through rock, a pause, three knocks (0, .5, 1.0, 2.2, 2.7, 3.2)
ask_song | 1 | 4.0 | -24 | a forbidden song: a voice hums the Red motif D4 F4 E4 A3 in a tunnel, then silence
ask_grief | 1 | 4.0 | -24 | death and mourning: a low bell, one solo cello line, D minor
ask_sick | 1 | 3.0 | -26 | a fever: a ward, a cough, cloth
ask_oath | 1 | 3.5 | -24 | a stranger kneels: a feast falls silent, one pair of steps, a held warm chord
ask_guest | 1 | 2.4 | -25 | three knocks, a large door opens
ask_truce | 1 | 3.0 | -24 | a messenger: a horn in peace, paper
ask_hope | 1 | 3.0 | -25 | something good: soft strings that open upwards, D major
ask_ship | 1 | 3.0 | -25 | a captain of the Blues: tones of a bridge, a ship's bell
ask_court | 1 | 2.0 | -27 | books and business: pages, a stamp, a scale
ask_gala | 1 | 3.0 | -26 | a gala: a waltz far away (own tune), glasses
ask_opera | 1 | 3.0 | -26 | an orchestra tunes: A, fifths, wood and strings
ask_letter | 1 | 1.6 | -27 | anything else: a letter is laid on stone and its seal broken
ans_storm | 1 | 2.0 | -20 | a door is breached, boots
ans_bomb | 1 | 4.5 | -16 | a bomb from orbit: .5 s of silence with a thin fall, one far, terrible low blow, rock that falls. No triumph
ans_rope | 1 | 1.8 | -23 | an execution: wood creaks, a rope tightens, nothing. Not cruel, only cold
ans_sealed | 1 | 2.4 | -21 | a tunnel is sealed: a slab of stone falls, the knocking behind it stops
ans_grim | 1 | 1.5 | -23 | any other hard answer: one dull closing stroke and a low note
ans_duel | 1 | 1.8 | -21 | accepted: a razor is drawn and snaps from whip to blade, a crowd roars far away
ans_scorn | 1 | 1.5 | -25 | refused: a glove is pushed aside, a murmur of contempt
ans_warm | 1 | 1.8 | -25 | a kind answer: one warm chord that resolves, D major, strings and soft choir
ans_song | 1 | 2.8 | -24 | the song may go on: several voices hum D4 F4 E4 A3 and it opens to D major
ans_coins | 1 | .8 | -28 | the answer has a price: a purse of coins (over another answer)
ans_sign | 1 | 1.0 | -27 | the ordinary answer: a signature and a stamp
ans_door | 1 | .9 | -26 | a refusal: a door shuts

## fx_map.py, group map

Loops of the places are the quietest layer of the game. They are heard for hours, so they move slowly and hold nothing that repeats.

at_mars | 1 | 40 | -40 | *loop* Mars seen from space: a dry thin wind, a warm low hum, very far machines
at_luna | 1 | 40 | -40 | *loop* a thin cool hum of a city that never sleeps, a touch of glass
at_earth | 1 | 40 | -40 | *loop* soft wind and a sea, far below
at_venus | 1 | 40 | -40 | *loop* hot heavy wind, rain behind it
at_mercury | 1 | 40 | -41 | *loop* a dry crackle of the sun, a high thin tone, heat
at_belt | 1 | 40 | -40 | *loop* nothing but a hull: creaks, a muffled machine, scraps of radio without words
at_jupiter | 1 | 40 | -39 | *loop* a deep storm, slow radio noise that swells
at_saturn | 1 | 40 | -41 | *loop* glassy tones of the rings, cold, lonely
at_space | 1 | 40 | -41 | *loop* the Solar System: wide empty space, one deep tone, slow far pulses
fly_to | 1 | 1.7 | -26 | a flight to another world: a wide soft movement that swells to .8 and settles
fly_out | 1 | 1.7 | -27 | out to the Solar System: the same, outward, thinner and emptier
fly_down | 1 | 1.7 | -22 | the dive to a city: a fall that grows louder and denser, wind and cloud, loudest at 1.3
fly_up | 1 | 2.0 | -24 | the climb out of a city: thick air first, that thins out into the quiet of space
map_turn | 2 | .7 | -34 | the globe turns to another province: a quiet, wide movement of air
map_zoom | 2 | .3 | -40 | closer or farther: a very soft step of air
map_moons | 1 | 1.6 | -38 | moons and stations appear: three quiet notes of glass
own_win | 1 | 2.2 | -20 | a province becomes the player's: a swell spreads outward for .75 s and ends in a deep stamp, a seal in metal, proud, a bright fifth
own_lose | 1 | 2.4 | -20 | the player loses it: the same, falling and dark
own_other | 1 | 1.6 | -25 | it goes from one House to another: neutral, smaller
own_rising | 1 | 2.2 | -21 | the Rising takes it: a rough drum of rock, voices without words
own_throne | 1 | 4.0 | -17 | the seat of the Sovereign itself changes hands: the grandest one, a great gong, choir
act_field | 4 | 1.9 | -20 | a battle on land, heard from high above: marching and engines 0 to .7, bolts and shells .3 to 1.35, two passes of fighters at .22 (left to right) and .64 (right to left), .8 s each. No great blow: that is played apart
act_clash | 3 | 1.4 | -19 | the lines meet: metal, one explosion
act_shield | 3 | 1.6 | -21 | the defenders hold: a shield of energy lights up, rings and holds
act_void | 3 | 3.1 | -20 | a battle in space, as felt through a hull: heavy engines arrive 0 to .7, guns .42 to 2.42 with four heavier blows, thin fighters. No ship blows up: that is played apart
act_ship | 4 | 1.6 | -20 | a ship breaks up: a dull blow, torn metal
act_dreadnought | 1 | 3.2 | -17 | the last and largest one: deeper, longer, debris
act_rain | 1 | 4.6 | -17 | an Iron Rain: the drone of a great fleet from 0 to 1.25, bays open at .35 and .6, launches as a fast row of thumps .7 to 2.5, a roar of falling fire that grows until 2.6, guns against it .75 to 2.55, impacts from 1.2. It stops growing at 2.65, where the great blow is played apart
act_rain_moon | 1 | 4.6 | -18 | the same on a moon without air: muffled, no roar, hull and radio
act_rain_near | 4 | .9 | -24 | a burning soldier falls past close to the camera: tearing fire, pitch falls, nearest at .3
act_rain_won | 1 | 4.5 | -13 | the strike: one huge impact with a long low tail, that swallows everything
act_rain_lost | 1 | 3.5 | -15 | the shield holds: a great dome of energy booms and rings, the roar breaks off
act_revolt | 2 | 2.0 | -20 | an uprising: an angry crowd that swells, fires that catch, glass, a few far shots
act_revolt_won | 1 | 1.8 | -20 | the crowd becomes a cheer (played at .58 of the one before)
act_revolt_lost | 1 | 1.6 | -21 | volleys, a shield, the voices break off (played at .62)
act_massacre | 1 | 3.0 | -19 | the rebels leave nobody alive: alarm bells, screams far away, a wall of fire, a slow heavy drum. No cheer
act_strike | 1 | 2.8 | -22 | a strike: machines and drills wind down, tools are dropped on stone (.2 to 1.0), then a low hum of thousands and stamping
act_strike_broken | 1 | 1.4 | -22 | whistles and running feet (played at 1.2)
act_raid_won | 1 | 3.0 | -19 | stolen shuttles come in low (0), a blast at .52, the depot goes up at .80, engines race away
act_raid_lost | 1 | 3.0 | -19 | the same start, then fighters' guns, and shuttles explode at .98, 1.32 and 1.49
act_joined | 1 | 2.4 | -23 | a province comes over without a fight: a knee in armor on stone, a warm chord
act_joined_red | 1 | 2.4 | -24 | rebels lay down their arms: weapons on the ground, a breath, simple strings
act_joined_seat | 1 | 3.5 | -20 | the Senate opens the gates of the Citadel: great gates, a grand chord
act_joined_ice | 1 | 3.0 | -22 | the clans of the Southern Ice: wind, deep drums
act_claim_own | 1 | 4.5 | -16 | the player claims the seat: imperial fanfare, choir, a heavy drum; wings open at .20; triumphant
act_claim_foe | 1 | 4.5 | -16 | a rival claims it: the same in a dark key, threatening
act_claim_failed | 1 | 3.2 | -18 | a claim collapses: the same brass out of tune, falling, and a crest of metal strikes stone at 1.2
act_world_own | 1 | 3.0 | -18 | a whole world is won: three rising horn calls at 0, .2 and .4 over a deep boom
act_world_foe | 1 | 3.0 | -18 | by a rival: the same, dark
act_fleet | 1 | 2.8 | -21 | a fleet arrives: heavy engines come close and brake until 1.35, a short seal of metal at 1.0
act_fleet_shell | 1 | 2.0 | -20 | far guns and explosions, before another fleet
act_fleet_board | 1 | 2.0 | -22 | cutting torches on a hull
act_fleet_speak | 1 | 2.0 | -23 | a voice without words over loudspeakers
act_fleet_beaten | 1 | 2.6 | -21 | guns, engines turn away, nothing arrives
act_base_storm | 1 | 3.6 | -17 | the hidden base is stormed: craft dive and shoot 0 to .9, a great explosion under rock at 1.02, then fire and falling stones
act_base_storm_city | 1 | 4.2 | -18 | the hidden city is taken street by street: fighting wanders from left to right, many voices, fewer with every second, a last blow at 2.3, then wind. Sad
act_base_bomb | 1 | 5.0 | -14 | a bomb from orbit: near silence with a thin falling whistle from .25, nothing at 1.12, an enormous low explosion at 1.15, rock caves in from 1.6. No triumph
act_base_bomb_city | 1 | 6.0 | -13 | the same on a city, larger and longer
act_base_rise_won | 1 | 5.0 | -16 | the hidden city comes up into the light: gates grind open, a crowd of thousands grows, drums, at .9 the Red motif D F E A in low brass, at 1.7 it breaks out
act_base_rise_lost | 1 | 4.0 | -18 | the same start, but shots, and it breaks off at 1.8
act_base_terms | 1 | 3.6 | -30 | a secret bargain: a cave, drops, whispering, many quiet feet that go away. Almost nothing
act_docks_open | 1 | 3.0 | -21 | the docks of Phobos open: a row of clear tones .15 to 1.05, great locks release, engines glide in
act_docks_toll | 1 | 3.0 | -21 | the same, a coin at the end
act_docks_closed | 1 | 3.0 | -20 | an alarm horn, heavy clacks .15 to 1.05, engines brake at .95 and leave
act_triumph | 1 | 3.4 | -20 | a Triumph far away: crowd, trumpets, hoofs
act_triumph_chains | 1 | 3.4 | -20 | with prisoners: chains on stone, a thinner cheer
act_triumph_failed | 1 | 3.6 | -18 | it ends in blood: a shot and an explosion at 1.05, screams, running
act_guard | 1 | 3.0 | -21 | the Praetorian Guard changes sides: silence, many boots turn in one step at .7, halberds on stone at 1.0, a dark purple chord
act_screens_buy | 1 | 2.4 | -23 | the pyramid on all screens tears at .55; at .75 a smooth chime of advertising
act_screens_bend | 1 | 2.4 | -23 | static at .55, a falling tone that turns into a rising one at .8
act_screens_bend_lost | 1 | 2.6 | -23 | and falls again at 1.4, somebody laughs
act_screens_black | 1 | 2.0 | -23 | static at .55, a tube goes out with a dull click at .75, silence
act_screens_steal | 1 | 2.6 | -22 | static at .55, the Rising breaks in at .75 with D F E A, rough
act_screens_steal_lost | 1 | 2.0 | -23 | the same, cut off at 1.15
act_mines_plague | 1 | 3.0 | -23 | a cruel trick is found out: a mine with drops and a far drill, lamps click out in a row .54 to 1.46, a low blow at .85; coughs, a tolling bell
act_mines_vipers | 1 | 3.0 | -23 | the same with hissing and rattling
act_mines_gas | 1 | 3.0 | -23 | the same with a long hiss, a vent, then stillness
act_guest_sent | 1 | 2.8 | -24 | a hostage is sent: an elegant engine, at 1.6 a door and a formal chord
act_guest_home | 1 | 2.8 | -24 | comes home: the same, warmer
act_guest_fled | 1 | 2.6 | -21 | flees by night: a small engine at full power, an alarm, searchlights hum
act_guest_killed | 1 | 2.8 | -20 | is killed at the table: glasses and voices, at .80 a blade and a chair that falls, then nothing
act_truth_won | 1 | 4.0 | -18 | the Obsidians hear that Golds are no gods: polar wind, fires that catch, deep voices, at .95 the war cry of a whole people and great drums
act_truth_lost | 1 | 3.2 | -21 | they do not believe it: old laughter, the wind takes the fires
act_oath | 1 | 3.0 | -23 | a lancer kneels: steps in a hall, a knee at .75, at 1.0 a warm noble chord
act_war | 1 | 3.4 | -18 | a House declares war: a war horn, two heavy drums
act_broken_word | 1 | 1.0 | -21 | it broke a truce: a string snaps (before act_war)
act_truce | 1 | 3.0 | -24 | two Houses make peace: blades are sheathed, a seal in wax, a calm open chord, not quite sure of itself
act_betrayal | 1 | 3.2 | -21 | a blade drawn slowly, a low dissonant string, one heartbeat
act_fallen | 1 | 6.0 | -18 | a House falls: a great bell, a banner that burns, a choir that fades
act_duel_yield | 1 | 2.6 | -21 | a duel is told: two razors hiss and strike three times, a blade falls on stone
act_duel_death | 1 | 2.6 | -21 | the same, a cut, and a crowd that falls silent
act_duel_mercy | 1 | 2.8 | -21 | the same, a held breath, an unsure murmur
act_duel_refused | 1 | 1.8 | -24 | a glove on stone, a murmur of contempt

## fx_war.py, group film: the films of war

Shared by several films: dry enough to be laid over each other, never longer than they must be.

war_hit | 5 | 1.4 | -18 | something heavy strikes the ground: earth, stone, a low blow
war_shell | 4 | 1.5 | -17 | a shell close by: a whistle of .16 s, the blow at .16, dirt
war_flak | 5 | 1.0 | -21 | a shell bursts in the sky: dry crack, soft thump, splinters whistle
war_pop | 5 | .7 | -23 | a small explosion some way off
war_bolt | 5 | .5 | -23 | a rifle of the legions: a hard, dry, close bolt of energy
war_fist | 5 | .6 | -21 | a pulseFist, the glove of a Gold: a deep electric punch with a short bright tail; clearly another weapon than the rifle
war_ping | 4 | .4 | -28 | a bolt strikes metal
war_shield | 5 | 1.3 | -20 | something strikes a shield of energy: a deep gong with electric sizzle
war_wing | 4 | 2.0 | -20 | a group of fighters sweeps past, nearest at .9, with a burst of guns .3 to .85; left to right
war_beam | 4 | 1.0 | -20 | a heavy gun from ship to ship: a charge of .1, a bright roar of .3, a deep hit
war_gun | 5 | .5 | -26 | a quick defence gun, dull, through a hull
war_hull | 4 | 1.2 | -20 | a blow on a hull: dull, tearing metal
war_ship | 3 | 2.0 | -17 | a ship blows up, dull, heavy, short
war_ship_big | 2 | 4.0 | -14 | a great warship breaks in two: a huge explosion, groaning steel, debris
war_chain | 2 | 1.1 | -18 | eight blasts run through a hull, .11 s apart, each stronger
war_dark | 3 | 1.3 | -23 | the power of a ship dies: relays, a falling hum, a heavy switch
war_light | 1 | 3.2 | -21 | the reactor starts again: a deep rising hum with a thump at .1, then large engines swing the ship round
call_fleet | 1 | 5.0 | -23 | the fleet lies in long lines: many giant engines at rest, felt more than heard
call_horn | 1 | 3.0 | -21 | a horn calls through the ships, far and huge
call_pass | 5 | 1.6 | -24 | a small ship flies past, nearest at .5, and brakes; a racer, a yacht, a shuttle, a corvette, a racer; left to right
rain_wake | 1 | 1.0 | -22 | rows of tubes wake up: a fast run of heavy switches along a hull 0 to .5, a charged hum
rain_launch | 1 | 6 | -18 | *loop* capsules leave the tubes: a hail of railgun shots, drums on steel, muffled by space
rain_fall | 1 | 2.6 | -16 | the fall beside the soldiers: wind that grows from nothing to a scream, fire from .2, breath in a helmet, radio voices without words; at 1.4 it becomes dull and wet in a cloud, over at 2.1
rain_fall_moon | 1 | 2.6 | -20 | the same without air: only breath, a rattle, radio, vibration
rain_tear | 3 | .8 | -21 | a heat shell tears off: ceramic cracks, the wind takes it
rain_siege | 1 | 12 | -18 | *loop* the war over a city: rolling explosions, impacts, gunfire, sirens far below, wind
rain_guns | 1 | 6 | -22 | *loop* sixteen guns against the sky: fast deep hammering at several distances, a little uneven
rain_pod | 5 | 2.4 | -14 | a drop pod: the scream of its fall 0 to .55, at .55 a brutal impact with earth and stones, a hatch bursts open
rain_charge | 1 | 8 | -20 | *loop* soldiers charge in leaps: battle cries, boots with short jets, fists, volleys of rifles from the front
rain_overload | 1 | .7 | -20 | generators of a shield howl upwards for .5 s
rain_generator | 1 | 4.0 | -12 | the largest explosion of the film: a crack, an electric discharge, a drop below hearing
rain_shield_falls | 1 | 3.0 | -17 | a dome of light and glass breaks, 1.25 s, falling until nothing hums any more
rain_second | 1 | 3.4 | -19 | twenty shuttles and a destroyer come over the head from behind, soldiers cheer
rain_flare | 1 | 3.2 | -14 | lost: the shield answers with a huge deep gong and a wave of pressure
rain_retreat | 1 | 2.0 | -22 | lost: cries without words, running boots, the fists fall silent
rain_wreck | 1 | 3.0 | -16 | lost: a burning shuttle howls and stutters down for 1.35 s, crashes at 1.35, fire
void_near | 1 | 3.0 | -20 | two fleets rush at each other: many large engines that brake, a low threat
void_salvos | 1 | 8 | -18 | *loop* broadsides: rolling thunder of ship guns, left and right in turn, deep and muffled
void_wings | 4 | 1.4 | -23 | fighters pass in space, nearest at .5, with short bursts, muffled
void_bite | 4 | .9 | -20 | a leechCraft bites into a hull: claws of metal, a magnet
void_cut | 1 | 4 | -25 | *loop* molten steel, cutting torches on thick plate
void_flee | 1 | 2.4 | -22 | engines flare up and move away
board_fly | 1 | 2.4 | -18 | close behind a leechCraft: a rough engine that rattles and brakes, pitch sinks until 2.2; a bed of others behind it
board_bite | 1 | 2.4 | -14 | seven of them bite at once: a massive clamp, the hull rings like a bell, a deep thump
board_hall | 1 | 10 | -30 | *loop* a quiet corridor of a ship: ventilation, a distant alarm
board_melt | 1 | 1.5 | -21 | a ring in the wall begins to glow: hiss and crackle of molten metal, rising, metal groans at the end
board_ready | 1 | 1.2 | -27 | seven guards raise their rifles one after another: boots, a cell that whines up
board_breach | 1 | 2.6 | -13 | the wall falls in, in a closed corridor: crack, pressure, a plate slams down; then .4 s of dulled hearing with a faint ring
board_debris | 1 | 1.2 | -20 | heavy pieces clatter over a grating
board_run | 1 | 2.6 | -21 | eight people in armor run over a grating
board_cry | 2 | 1.0 | -18 | the battle cry of a Gold; the second take is the roar of an Obsidian, very deep
board_bridge | 1 | 10 | -30 | *loop* the bridge after the fight: hum, soft console tones, breathing
board_steps | 5 | .3 | -24 | one slow step in armor on tiles
speak_man | 1 | 3.8 | -21 | a leader speaks to the crews of an enemy fleet: a calm deep voice without words, a large quiet bridge around it
speak_woman | 1 | 3.8 | -21 | the same, a woman
speak_man_far | 1 | 5.6 | -23 | the same voice out of a loudspeaker of tin, in a big engine room
speak_woman_far | 1 | 5.6 | -23 | the same, a woman
speak_wave | 1 | 4 | -30 | *loop* a soft carrier tone with a pulse every .333 s, slight static
speak_deck | 1 | 10 | -25 | *loop* the engine deck: engines, steam, pipes that drip
speak_rise | 1 | 3.2 | -16 | one voice shouts at .05, .2 s later hundreds answer, fists on pipes, stamping on the grating
speak_silence | 1 | 2.8 | -23 | nobody rises: a shuffling foot, a short barked order without words at .5, one hammer after another from 1.1

## fx_duel.py, group film: duels, Triumph, and the rite before the Rain

duel_hall | 1 | 16 | -30 | *loop* three hundred nobles on marble steps, murmuring, a large hall
duel_gasp | 3 | 1.0 | -23 | the hall draws its breath in
duel_cheer | 3 | 2.2 | -17 | the hall roars
duel_step | 5 | .4 | -24 | one pair of hard boots on marble, a hall behind
duel_salute | 1 | 1.6 | -21 | two razors snap from whip to blade, 40 ms apart: a short slither, a hard click, a pure ring
duel_high | 1 | .7 | -27 | the stance High: a blade is lifted, thin air
duel_low | 1 | .7 | -27 | the stance Low: a boot slides, cloth
duel_bind | 1 | .8 | -26 | the stance Bind: the blade goes limp, its links fall on stone
duel_plate | 1 | .4 | -31 | two plates of slate slide out
duel_swing_high | 4 | .5 | -22 | a heavy fast cut from above, over at .26 where the blades meet
duel_swing_low | 4 | .5 | -22 | a low cut that rises, over at .26
duel_whip | 4 | .6 | -21 | a whip of metal flies out, whistles, cracks at .24
duel_clash_high | 5 | 1.6 | -17 | blade on blade: a bright hard clang
duel_clash_low | 4 | 1.4 | -18 | a darker clang near the floor
duel_clash_bind | 4 | 1.4 | -18 | a whip wraps round a blade: a crack, a scraping rattle
duel_trip | 1 | 1.2 | -21 | a whip coils round an ankle at .2, a stumble, the links snap free at .75
duel_slow | 1 | 1.0 | -23 | time slows: the room drops away, one heartbeat, a deep tone
duel_blow_high | 2 | 1.8 | -16 | the blow that counts, in slow motion, from above: a deep slowed thump, a cut through metal. No gore
duel_blow_low | 2 | 1.8 | -16 | from below: cloth slips, a short low cut, the same thump
duel_blow_bind | 2 | 1.8 | -16 | with the whip: it coils and pulls, the same thump
duel_knee | 2 | .9 | -21 | a grunt, and at .4 a knee in armor on marble
duel_mark | 1 | 1.2 | -28 | a point is won: a small golden bell
duel_dark | 1 | 1.4 | -22 | a cut to black: one low drum
duel_drop | 1 | 2.6 | -21 | a razor falls on marble, bounces twice, rings out in silence
duel_point | 1 | 1.2 | -30 | the blade comes to rest at a throat: a thin metal hum
duel_death | 1 | 2.6 | -18 | the breath of the hall rises 0 to .6, a whoosh at .6, one dry cut at .75, and at once dead silence. Nothing graphic
duel_mercy | 1 | 3.0 | -23 | a blade is sheathed softly, glove on glove at 1.0, an unsure murmur, a few single claps
duel_yield | 1 | 3.2 | -16 | relief: a breath out, then the whole hall roars
duel_plan | 1 | 1.8 | -24 | the plan of a duel opens: two razors hiss stiff and touch once, a hall holds its breath
duel_hum | 1 | 12 | -38 | *loop* two razors sing electrically, a crowd far away
duel_pick_high | 2 | .4 | -28 | a stance is chosen: a cut from above, short and dry
duel_pick_low | 2 | .4 | -28 | a deep slide close to the ground
duel_pick_bind | 2 | .5 | -28 | a razor turns to a whip and coils
tri_crowd | 1 | 16 | -22 | *loop* thousands line an avenue and cheer, outdoors, flags, far drums
tri_hoofs | 1 | 7.744 | -24 | *loop* four horses at a walk on stone: a cluster of four hoofs every .242 s (32 of them), harness, a snort now and then
tri_wheels | 1 | 10 | -29 | *loop* wheels with iron tires on stone, wood creaks
tri_chains | 1 | 8 | -25 | *loop* nine prisoners in chains: iron drags and clinks, tired steps, jeers in the crowd
tri_bread | 1 | 10 | -26 | *loop* bread is given out: a warm close crowd, laughter, children
tri_legions | 1 | 8 | -21 | *loop* legions march on stone, 2.4 steps a second, slightly loose, drums give the beat
tri_swell | 1 | 3.0 | -18 | the victor raises an arm: the crowd swells and calls
tri_hush | 1 | 2.2 | -24 | the crowd holds its breath for the laurel, gold leaves at .6, a clear bell at 1.2
tri_roar | 1 | 3.0 | -14 | the greatest roar of the film
tri_shot | 1 | 2.6 | -14 | a sharp crack from a roof, a close explosion, splinters of stone; from .9 silence, at 1.4 the first scream
tri_horse | 3 | 1.4 | -20 | a horse whinnies in fear
tri_panic | 1 | 8 | -20 | *loop* people run: screams, feet, orders, fire near by
tri_empty | 1 | 10 | -30 | *loop* the empty avenue: wind, small fires, a flag that flaps, one siren far away
rite_hall | 1 | 12 | -29 | *loop* the hangar of the flagship, open to space behind a field: a huge hall of steel, ventilation, four hundred people breathe
rite_stamp | 3 | 2.4 | -13 | two hundred Golds stamp one foot: hundreds of armored boots as one blow on a deck of steel, the hull rings
rite_kneel | 1 | 2.4 | -22 | hundreds go down on one knee, then silence
rite_laurel | 1 | 2.0 | -27 | the cloth of a robe, thin leaves of gold, a soft bell at .3
rite_paint | 1 | 1.6 | -27 | a quiet ring of iron, then a slow wet stroke on skin from .55 to 1.25; it is paint
rite_palm | 1 | 1.6 | -24 | a red hand on a cheek: glove and skin, one breath, a low drum
tube_room | 1 | 2.4 | -23 | a room of launch tubes: a hum of magnets that rises steadily, a tone of warning, clasps closed by hand
tube_door | 5 | .8 | -20 | a heavy door of steel drops and locks, a hiss of steam at .15
tube_shut | 1 | 1.8 | -15 | the last one, heard from inside: one huge dull slam, then only one's own breath
tube_rings | 1 | 1.0 | -21 | eight magnets switch on, .058 s apart, each a step higher
tube_open | 1 | 1.2 | -20 | two heavy halves slide apart, air rushes out, the tone becomes clear and bright, then almost silence
tube_throw | 1 | 1.6 | -12 | a railgun throws one down the shaft: a shot that shakes the body, eight fast rings from .16 to .40 that melt together, white at .45, then the open sky

## fx_hc.py, group hc: the HC, the great news of the Society

All of it comes out of a box of glass, slightly narrow, as from a very good loudspeaker, except where the list says that it is outside of the box. Four channels: Society (marble, brass, choir: beautiful and a little cold), Legions (steel, boots, radio), Circuit (silver, strings, razors, whispers), Net (a tapped line: static, tape, pens).

hc_open | 1 | 1.8 | -24 | the great HC wakes: a deep relay, a transformer that hums up to pitch, a faint ring of glass at the end
hc_close | 1 | .6 | -28 | a short falling electric sigh, a soft relay
hc_hum | 1 | 20 | -42 | *loop* four walls of glass in a dark room, a slow beat between two close tones
hc_turn | 2 | .6 | -29 | the heavy box turns by a quarter in .45 s, fastest in the middle: an oiled swing, low air
hc_lock | 1 | .2 | -33 | and locks with a tiny precise click
hc_sting_society | 3 | 1.8 | -23 | a sign draws itself in .98 s: a noble short chord, three rising steps at .18, .32 and .46, a breath of choir
hc_sting_legions | 3 | 1.6 | -21 | two plates of steel slide together, one hard stamp at .2, two muffled drums, the plates drag open at .6
hc_sting_circuit | 3 | 1.8 | -22 | a blade is drawn in a circle, two razors cross at .4, a sparkling run, a gasp as the eye opens at .57
hc_sting_net | 3 | 1.1 | -24 | static, eleven dry strokes of keys .2 to .53, a scratch at .4, nothing at .7, a hard cut to a thin unsteady tone
hc_cut_society | 2 | .4 | -33 | one story gives way to the next: almost without noise, a page of light
hc_cut_legions | 2 | .4 | -30 | the squelch of a radio
hc_cut_circuit | 2 | .4 | -31 | a quick swish of silk or steel
hc_cut_net | 2 | .45 | -30 | a dirty tear, the pitch drops
hc_static | 1 | 8 | -26 | *loop* the noise of a broadcast with small crackles, as through a small loudspeaker
hc_plate_society | 2 | .8 | -32 | a headline arrives: a slab of marble slides in and rests
hc_plate_legions | 2 | .7 | -30 | a plate of steel shoots in and stops hard, a small rattle
hc_plate_circuit | 2 | .8 | -32 | silver opens from the middle, a fine double chime
hc_plate_net | 2 | .9 | -32 | tape is torn off and pressed on, a brush, ticking keys
hc_break_in | 1 | 4.8 | -19 | the Rising breaks into the program: a tearing burst, a blink of a low roar .22 to .34, a held breath, at .62 a deep distorted drone with a heartbeat, fast scratching of a pen .75 to 2.1, many people humming D F E A far behind; torn again at 4.0
hc_break_end | 1 | .8 | -25 | a relay slams, the static collapses
hc_taken | 1 | 20 | -36 | *loop* a second carrier below the program, a slow pulse, scraps of humming that never become a song
hc_gift | 1 | 1.8 | -27 | the player owns the channels: a sugary flourish of harp and strings, a few hands clap on command
hc_archive | 2 | .5 | -29 | a spool runs, short and glassy: take one backwards to an older turn, take two forwards
hc_stop | 1 | .25 | -32 | there is no older turn: a dull soft stop
hc_hold | 1 | .2 | -31 | the program is held: a small catch falls in
hc_go | 1 | .2 | -31 | and is released
hc_papers | 1 | .8 | -28 | outside the box: a thick stack of reports is laid on a desk and squared up
hc_papers_off | 1 | .6 | -30 | the stack is lifted, one sheet slides
hc_ticker | 3 | .35 | -36 | the line of short news: a burst of a teleprinter
hc_marker | 1 | 1.1 | -32 | a fat pen squeaks three times around on glass 0 to .7, two short strokes
hc_live_open | 3 | 2.6 | -22 | the signature of the HC at the start of every turn: a low stroke, three glass tones at .18, .32 and .46 (D5 F5 A5), a warm chord; it is over at 1.25, and a swell of static ends at 1.25 in a switch
hc_live_black | 1 | 2.4 | -25 | the same when the screens are black: only the low stroke and a humming choir
hc_live_cut | 4 | .4 | -31 | a cut to the next story: a small, clean switch, a puff of static
hc_live_break | 1 | 1.6 | -19 | the Rising steals the broadcast: a burst, one deep distorted hit at .3, a breath, the hum of many voices
hc_jolt | 3 | .18 | -29 | the line stutters
hc_off | 1 | .8 | -28 | a picture tube falls together: a high whistle falls, a dull magnetic thump, the room is suddenly close
hc_on | 1 | .6 | -29 | and wakes again: a crackle, a rising whistle
hc_politico | 3 | .6 | -28 | outside the box, dry and close: a card is pushed over a wooden desk, a finger taps on it. No electronics: this one does not lie
hc_live_close | 1 | .7 | -29 | the program shrinks to a small box on the wall: a quick narrowing swish to the right, a tiny click at .42
hc_live_skip | 1 | .2 | -31 | cut off
hc_small | 1 | .7 | -33 | three more stories: a friendly double ping through a tiny loudspeaker, D5 A5
hc_small_black | 1 | .7 | -32 | a little tube dies
hc_small_taken | 1 | .8 | -31 | a stutter of static, a low growl
hc_caption | 1 | .4 | -35 | a title below a film: one soft stroke, a type bar on felt
hc_news_mourning | 1 | 3.5 | -25 | under a headline: one deep bell
hc_news_glory | 1 | 2.6 | -24 | brass and a crowd
hc_news_alarm | 1 | 2.4 | -24 | two low strokes
hc_news_rising | 1 | 3.0 | -24 | a hammer on rock, many voices hum
hc_news_scandal | 1 | 1.6 | -26 | a sharp breath, a storm of camera shutters
hc_note_good | 1 | 1.4 | -27 | good for the player: a short bright turn of brass
hc_note_bad | 1 | 1.5 | -27 | bad for the player: the same turn, falling
hc_note_war | 1 | 1.0 | -28 | war among others: one dry drum
hc_note_uneasy | 1 | 1.6 | -28 | uprisings, mines: a low pulse
hc_note_calm | 1 | 1.8 | -29 | a truce, an oath: two calm chords
hc_note_cold | 1 | 1.4 | -28 | betrayal: a cold slide of strings

People who speak are heard as from a television in the next room: the melody of speech, no syllable to be understood. Phrases with pauses.

hc_voice_amarant | 1 | 11 | -36 | *loop* a calm, warm woman who reads the news
hc_voice_pell | 1 | 11 | -36 | *loop* a silky, amused man
hc_voice_harrow | 1 | 11 | -36 | *loop* a rough old soldier through the radio of a helmet
hc_voice_flamma | 1 | 11 | -36 | *loop* bright, quick, playful
hc_voice_lorne | 1 | 11 | -36 | *loop* a dry, exact, older woman
hc_voice_table | 1 | 13 | -36 | *loop* four guests at a table in turn, from left to right: Gold deep and sure, Copper thin and hurried, White calm, Green bright; now and then a small polite laugh
hc_voice_throne | 1 | 11 | -36 | *loop* somebody slow, in a vast hall
hc_voice_helm | 1 | 11 | -34 | *loop* a rebel behind a mask: distorted, low, close to the microphone, breathing

The pictures behind them, low.

hc_view_battle | 1 | 14 | -36 | *loop* distant guns and rumble
hc_view_riot | 1 | 14 | -36 | *loop* an angry crowd, stones, sirens
hc_view_ship | 1 | 14 | -36 | *loop* an alarm in corridors of metal, engines
hc_view_grave | 1 | 16 | -38 | *loop* wind, a rare bell
hc_view_arena | 1 | 14 | -37 | *loop* a hushed arena, single touches of blades
hc_view_parade | 1 | 14 | -36 | *loop* a far crowd, drums, marching
hc_view_feast | 1 | 14 | -37 | *loop* murmur, glasses, chamber music far away (own tune)
hc_view_senate | 1 | 14 | -38 | *loop* a great hall of stone, coughs, one voice
hc_view_docks | 1 | 14 | -37 | *loop* engines, the metal of a port
hc_view_mine | 1 | 14 | -37 | *loop* drills, drops, deep air
hc_view_ice | 1 | 14 | -38 | *loop* wind and snow
hc_view_ward | 1 | 14 | -38 | *loop* cloth, coughing, a slow bell
hc_view_market | 1 | 14 | -37 | *loop* stalls, a cheerful town
hc_view_works | 1 | 14 | -37 | *loop* machines and wind
hc_view_carrier | 1 | 12 | -38 | *loop* the open tone of a pirate transmitter
hc_view_camp | 1 | 14 | -37 | *loop* boots and orders

## fx_city.py, group city: the air of the cities

Layers that are laid over each other: wide, soft, without any event that one would know again. The first three are heard only on the way through the clouds. High above a city one hears mostly city_far, and in the street the traffic and the quarter one looks at.

city_cloud | 1 | 10 | -26 | *loop* thick wind inside a cloud, soft low buffets, no whistle
city_hull | 1 | 10 | -28 | *loop* the same for a station or a moon without air: a muffled rush along a hull
city_shaft | 1 | 10 | -27 | *loop* the same for a mine: the rumble of a lift in its shaft
city_reveal | 1 | 4.0 | -22 | the clouds part: the wind falls away, a soft low swell opens up, warm, its peak at .8
city_leave | 1 | 1.9 | -24 | up into the clouds again: a whoosh, the town drops away underneath
city_mist | 1 | 2.4 | -26 | to another room of a city: a rush of a lift or tunnel that swells until .56, muffles all, and lets go
city_glide | 2 | 2.0 | -33 | the camera glides to another place: a soft long sweep of air
city_far | 1 | 30 | -32 | *loop* a whole city from high above: a wide hum, far traffic
city_street | 1 | 30 | -31 | *loop* a street of a decent quarter: steps on stone, voices, doors
city_poor | 1 | 30 | -31 | *loop* crowded lanes: many voices, children, clatter of pots
city_rich | 1 | 30 | -34 | *loop* quiet courts: fountains, a few soft steps
city_plaza | 1 | 30 | -31 | *loop* a large open square: a crowd, wide
city_market | 1 | 30 | -31 | *loop* hawkers without words, coins, crates
city_palace | 1 | 30 | -34 | *loop* echoing stone, the boots of a guard, banners
city_traffic | 1 | 30 | -33 | *loop* hovering cars: a soft electric hiss with passing swells, left and right
city_works | 1 | 30 | -31 | *loop* workshops: hammers, saws, sparks
city_port | 1 | 30 | -31 | *loop* cranes, chains, engines of a harbor
city_barracks | 1 | 30 | -32 | *loop* commands without words, boots in step, rifles against armor
city_mine | 1 | 30 | -30 | *loop* a pit head: a winding wheel, bursts of steam, a heavy drill, haulers
city_mine_idle | 1 | 30 | -33 | *loop* the same when nobody works: no machines, a muttering crowd, a loose chain in the wind
city_site | 1 | 24 | -31 | *loop* a building site: hammers, hissing welders, a crane that creaks
city_park | 1 | 30 | -34 | *loop* leaves, water, a few birds
city_birds | 1 | 40 | -35 | *loop* birds by day, many kinds, near and far
city_night | 1 | 30 | -36 | *loop* a warm night: insects, a frog, soft air
city_lamps | 1 | 24 | -38 | *loop* a town at night: the hum of lamps, single far sounds
city_strike | 1 | 24 | -27 | *loop* thousands of Reds on the squares: a slow chant without words, stamping, metal on metal
city_tense | 1 | 30 | -34 | *loop* before it breaks: near silence, a far shout, glass far away
city_rebels | 1 | 24 | -27 | *loop* rebels hold the town: war drums, rough singing without words, cheers, fires
city_march | 1 | 20 | -31 | *loop* a march with torches: many uneven steps, a low work song without words
city_ruins | 1 | 30 | -33 | *loop* after a battle: wind in broken walls, settling rubble, a far siren
city_fire | 1 | 16 | -30 | *loop* an open fire: crackle, a low roar, now and then a beam
city_feast | 1 | 24 | -29 | *loop* a Triumph is prepared: a cheering crowd down the avenue, fanfares and drums carried by the wind
city_yard | 1 | 20 | -34 | *loop* the shield generator of a fort: a deep slow electric pulse, a faint crackle
air_breeze | 1 | 30 | -36 | *loop* a light breeze
air_wind | 1 | 30 | -31 | *loop* strong gusts
air_rain | 1 | 24 | -29 | *loop* steady rain on a town
air_storm | 1 | 24 | -26 | *loop* heavy rain and strong gusts, no thunder
air_drops | 1 | 24 | -31 | *loop* slow heavy drops between high walls, gutters, puddles
air_snow | 1 | 30 | -37 | *loop* soft wind, everything muffled
air_dust | 1 | 30 | -31 | *loop* a dry hissing wind of sand
air_ash | 1 | 30 | -37 | *loop* dull quiet, a faint patter
air_sulfur | 1 | 30 | -32 | *loop* a thick hissing wind, a low sizzle of acid
air_thunder | 5 | 6.0 | -20 | thunder: two near ones with a crack, three far ones that roll
water_river | 1 | 30 | -33 | *loop* a slow river: lapping, wakes of barges
water_sea | 1 | 40 | -30 | *loop* a grey sea on rocks
water_giant | 1 | 40 | -25 | *loop* waves as high as houses break against platforms: a hurricane sea, steel groans
water_ice | 1 | 30 | -33 | *loop* black slow water, floes that grind and crack
water_lagoon | 1 | 30 | -36 | *loop* tiny warm waves on sand
water_dock | 1 | 30 | -35 | *loop* dark still water slaps on piers

## fx_place.py, group city: single places, and voices in the street

place_lykos | 1 | 40 | -28 | *loop* the common of a mine in Lykos: hundreds of Reds at long tables, a quick folk dance on zither, hand drum and clapping (own tune, D minor, 6/8, about 128 dotted quarters a minute; it may be heard again), laughter, mugs, far drilling
place_silk | 1 | 30 | -34 | *loop* the hall of the silk worms: whispering silk, slow reels of wood, faint clicking of many legs, women hum without words
place_drill | 1 | 24 | -25 | *loop* a clawDrill melts rock below: grinding, sizzling, gas, a long shaft
place_taiga | 1 | 40 | -36 | *loop* cold open air above the mine: wind in pines, snow falls from branches, one far bird. The strongest contrast of the game
place_undercity | 1 | 30 | -29 | *loop* the bottom of the capital of Luna: pipes that drip, neon that buzzes, fires in barrels, a dense poor crowd, muffled drums and laughter of a tavern, the deep hum of the city above
place_towers | 1 | 30 | -33 | *loop* between towers above the clouds: wind, singing cables, fast traffic on several levels
place_opera | 1 | 45 | -33 | *loop* an opera far away in a large hall: an orchestra and a soprano without words, slow, own music, D flat major
place_station | 1 | 30 | -33 | *loop* a station in space: deep hum of the hull, vents, metal that groans slowly, engines felt through the floor, scraps of radio
place_yards | 1 | 24 | -32 | *loop* a yard for warships: riveting and welding heard through a hull
place_cages | 1 | 30 | -30 | *loop* a city of cages in a hollow moon: thousands of voices in a cave of metal, chains, ropes that slide
place_tanks | 1 | 30 | -36 | *loop* halls melted into ice: ice that creaks, cryogenic hiss, tanks that hum
place_airless | 1 | 30 | -37 | *loop* a moon without air: only the hum of machines through one's own suit
place_senate | 1 | 24 | -31 | *loop* a large hall of marble: one calm voice without words, murmurs of assent, cloth, a staff on stone
place_roof | 1 | 40 | -37 | *loop* a frozen lake on the roof of a tower: thin high wind, ice that sings, solitude
place_furnaces | 1 | 24 | -27 | *loop* blast furnaces at a black lake: roaring, liquid metal, violent steam, a slow hammer
place_pit | 1 | 24 | -29 | *loop* an open mine: heavy engines, drilling, falling rock, an echo from walls
place_slips | 1 | 24 | -31 | *loop* hulls are built by a rough sea: hammers on steel, welders, gulls
place_pumps | 1 | 24 | -30 | *loop* a mine in a hole in the sea: large pumps in a steady rhythm, water falls down a shaft
place_torches | 1 | 24 | -32 | *loop* towers of burning gas: a deep fluttering flame, pipes, valves
place_wheat | 1 | 30 | -34 | *loop* wide fields: wheat in the wind, a wind pump that creaks, a harvester far away
place_grass | 1 | 30 | -35 | *loop* dry grass, crickets, a far bird
place_cascades | 1 | 30 | -33 | *loop* water runs down terraces of marble, birds of a garden
place_atoll | 1 | 30 | -36 | *loop* palms, soft laughter, glasses, sails
place_dome | 1 | 30 | -34 | *loop* a city below a dome of glass: a great hall of air, fans, fountains
place_mirrors | 1 | 30 | -34 | *loop* a tower of the sun: dry wind, a high singing tone, a conveyor that clatters
place_geyser | 1 | 30 | -34 | *loop* fountains of ice far away: a deep roar, fine rain of ice
place_volcano | 1 | 30 | -34 | *loop* a volcano on the horizon: very low, more felt than heard, and still there on small loudspeakers
place_forest | 1 | 40 | -34 | *loop* a strange forest by a warm sea: soft wooden calls, dripping leaves
place_haze | 1 | 30 | -34 | *loop* a harbor in thick amber haze: damped air, a foghorn now and then, oily water
place_peaks | 1 | 30 | -34 | *loop* a city of glass on peaks: cold wind, cables that sing, glass that whistles softly
place_canyon | 1 | 30 | -33 | *loop* the capital of Mars between walls of a canyon: a rich wide city with an echo
place_camp | 1 | 24 | -32 | *loop* a camp of the legions: hundreds of boots from several squares, orders, dry wind
place_tribe | 1 | 30 | -34 | *loop* polar night: fire bowls, wind, a deep horn once, slow drums far away
place_radio | 1 | 24 | -35 | *loop* ships wait at a relay: signals, relays, chatter without words
place_launch | 1 | 40 | -20 | a freighter climbs from its pad: a horn of warning (0 to 2), at 4 a huge ignition that rolls over the plain, a deep rumble with crackle, that gets thinner until 38
place_faces | 2 | 5.0 | -27 | twelve faces of stone scream when the wind comes from the sea: an organ of wind, several voices that almost form a chord
place_griffin | 3 | 2.4 | -28 | the far harsh cry of a huge bird of prey
place_bell | 2 | 5.0 | -29 | a high ship's bell over water; the second take is a low cracked one
place_shuttle | 3 | 9.0 | -28 | a shuttle comes down: a low engine that swells until 4, settles, hisses, metal ticks
place_tram | 3 | 5.0 | -31 | a tram passes on its track, nearest at 2.2: an electric hum, a clack over the joints
place_breaker | 3 | 5.0 | -20 | one giant wave breaks against a platform
city_name | 1 | 1.3 | -36 | the name of a city is written letter by letter: a fine engraving for 1 s, a small soft tone
city_point | 2 | .12 | -40 | a place that takes orders lies under the pointer: a tick of glass
card_mine | 1 | .5 | -28 | the orders of a mine are opened: a pick on rock, a machine knocks
card_market | 1 | .5 | -28 | a market: coins on wood
card_barracks | 1 | .5 | -28 | barracks: a weapon is gripped, boots
card_forts | 1 | .6 | -28 | the forts: a gate of stone
site_begins | 1 | 1.4 | -26 | a building site appears: beams, a winch, first strokes of hammers
site_troops | 1 | 1.2 | -27 | recruits fall into line, one command
site_ends | 1 | .8 | -29 | an order is taken back: tools are laid down
screen_break | 3 | 1.6 | -27 | the Rising breaks into the screens of a city: static, a distorted voice without words in a wide street, cut off
screen_alarm | 1 | 3.6 | -30 | stay inside: three muted tones of an alarm, 1.2 s apart, from loudspeakers down the street

Voices of people in the street, for each Color a man and a woman, three takes each, .7 to 1.6 s, one short phrase without a word that anybody could understand, outdoors, close and dry with a little street. `say_COLOR_m` and `say_COLOR_f`, group city, loudness -26, takes 3:

say_gold_m, say_gold_f | calm, resonant, commanding, slow
say_silver_m, say_silver_f | smooth, dry
say_copper_m, say_copper_f | quick, clerkly, thin
say_white_m, say_white_f | cool, solemn, slow, little melody
say_blue_m, say_blue_f | flat, distant, monotonous
say_yellow_m, say_yellow_f | gentle
say_green_m, say_green_f | fast, nasal
say_violet_m, say_violet_f | singing, wide melody
say_orange_m, say_orange_f | practical, from the throat
say_gray_m, say_gray_f | clipped, hoarse
say_obsidian_m, say_obsidian_f | very deep, slow
say_red_m, say_red_f | warm, rough, lively
say_brown_m, say_brown_f | low, humble, quiet
say_pink_m, say_pink_f | soft, breathy
say_child | bright, quick, high; 3 takes
