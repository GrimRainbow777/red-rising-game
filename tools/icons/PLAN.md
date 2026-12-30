# The icons of the interface: plan and drawing manual

One notion, one icon. One icon, one notion. All of them are drawn by us with the programs in this folder (`tools/icons/`) and written to `assets/icons/`. This file is also in the project folder as `work/v6/icons-plan.md`. Change it here and copy it there.

State: the 16 pilots are drawn and stand in `assets/icons/`. Everything else in the lists below is still open. `python3 tools/icons/sheet.py --plan` names what is missing.

---

# Part 1: the drawing manual

## The idea
The icons are cousins of the fourteen Sigils of the Colors and of the lettering of the book charts. A Violet in the service of the Society cut them out of sheet metal: circles, arcs, triangles with equal sides, straight cuts. Nothing is sketched, nothing is rounded off, nothing is cute. What they show comes from the world of the books, and somebody who never read them still sees a helmet, a drill, a ring, a wreath.

## Two planes
- **Lit**: solid white. **Shaded**: white at 45 %. The game tints both with one color, so there are never more than these two, no gradients and no third gray.
- The light comes from the **left** and a little from above. A thing with two faces has its left face lit and its right face shaded. The cut between the two faces is a **bare edge without a gap** (`split`, `sides`).
- What stands behind, burns, or is made of light (a second person, the other House, fire, a pulseShield, the far side of a box) lies in the shaded plane.
- **The lit plane alone must already say what it is.** On a dim label at 16 pixels the shaded plane almost disappears. Cover it with your hand and look again. (The first ring failed here: half of its band was shaded, and at 20 pixels it was a hook.)

## Parts and cuts
- Two different parts are divided by a **clean gap of 5** that runs parallel to the edge of the part in front (`cut`). No outlines, ever. A part in front does not get a dark border, the one behind is cut back.
- Inside a part, a cut of 4.5 to 5 may add one detail: the thread of a drill, two lines of a law, the visor.
- Smallest line 6 when lit, 8 when shaded (`LINE`, `THICK`). Smallest gap 5 (`GAP`), 4.5 for a detail that may vanish at 20 pixels.
- At least one part must be bigger than 24 x 24, or there is nothing to see at 16 pixels.

## Grid and geometry
- 96 x 96. Everything lies between 6 and 90 (`EDGE`). It should **touch** that area on two opposite sides at least, so that all icons look equally large. The middle of the figure lies within 3 of (48, 48).
- Angles: 0, 30, 60, 90 degrees first. 45 only for a cross. A slope of 60 degrees is the slope of the pyramid and of the A in the headlines: roofs, points, chins, wedges and the ends of cloths have it.
- Triangle standing on its base: the Society. Triangle on its point: a House and its land. Never the other way round, not even as decoration.
- A person is a disc over a body with round shoulders and an open collar (`person`). No faces, no hands with five fingers: a hand is a mitten of straight cuts with a separate thumb.
- Corners are sharp. Only circles are round.
- No perspective from clip art. The only depth is one lit and one shaded face, seen straight on or on the corner.
- No letters, no numbers, no question marks. No Earth things that the books do not have (floppy disks, newspapers, gears with a wrench, padlocks with a keyhole of 1950).
- Tilt only what falls, flies or lies: rain 60, ring 30, crossed blades 45 to 50. Everything else stands upright and is symmetrical if it can be.

## Weight
- Ink (lit area plus 45 % of the shaded area) between 20 and 37 % of the square, best 22 to 32. Thin things (razors, wreaths) sit at the lower end and fill the whole area, solid blocks at the upper end.

## Tools
All in `tools/icons/`, plain Python with shapely, Pillow, numpy (`pip install shapely`) and `rsvg-convert`.
- `pen.py`: shapes (`disc ring arc sector tri rect poly bar line leaf ribbon curve`), cutting (`cut slit join`), faces (`split sides both mirror`), moving (`move turn grow flip`). x to the right, y down, angles counterclockwise with 0 to the right.
- `motifs.py`: things that return: `razor`, `shell` (starShell), `person`, `standard`, `laurel`, `place`. **Use them.** A razor is always this razor. If your set needs a thing twice, put it here.
- `set_*.py`: the icons, one function each, the name of the function is the name of the file, one line of comment that says what it is, and the list `ICONS` at the end. Every maker has an own file, so nobody gets in the way of anybody.
- `draw.py assets/icons [name ...]` writes the SVGs. Afterwards `godot --headless --path . --import`.
- `sheet.py --cards out.png [name ...]`: one card for each icon with 192, 48, 24, 20 and 16 pixels, in three files (black, graphite, silver). Show this one to a judge. `sheet.py out.png [name ...]`: 192 pixels above, then 48, 24, 20 and 16 on black, graphite and silver, sampled like the game does it (mipmaps). `--tiny out.png`: 24, 20, 16 and 13 pixels, magnified four times. `--grid out.png`: overview with names. `--check`: weight, edges, thin lines, narrow gaps, and pairs that look alike (above .74 means: change one). `--plan`: what is missing.

## How to draw one
1. Read its line in part 2, and look the thing up in the books (`/home/user/ref/`).
2. Three quite different versions, quickly. Look at `--tiny` first and at the large picture last.
3. The best one: fit it to the grid, count the parts (two to five, seldom more), take one away.
4. `--check`, then the sheet next to six pilots: `sheet.py x.png mine legion hc credits YOURS ...`. If yours is lighter, thinner, rounder or busier than its neighbors, it is not done.
5. Ask of every icon: would somebody name it within half a second at 20 pixels? Is it the thing from the books and not from a stock library? Is there something at 96 that pleases?

What failed in the pilots, so that nobody has to try it again: a canister with two lit balls and one shaded one is a robot with two eyes. A ring seen straight on is a medal, tilted by 30 degrees it is a ring. Laurel leaves in two rows turn into a gear at 20 pixels, eight fat ones stay a wreath. Bars that get shorter under a triangle are a fir tree. A circle with two crossed blades in it is the button that closes a window. A flat screen on a foot is a computer, a box on a rod with the pyramid in front of it is the holoCan.

---

# Part 2: the plan

Columns: name of the file. The notion. Where it is used (in 0.5, and what stood there: "was"). What it shows. **B** after a name means: can come last, because it stands in one place only.

141 names in seven sets. That is more than the 100 to 120 we had in mind, because nine laws, four channels and three kinds of docks count as one each. The twelve with a **B** can wait. These places of 0.5 lose their icon and need none: "Uneasy peace", "More" in the setup, "How the score is counted".

## Set 1, `set_pilots.py` (done)
| name | notion | where | shows |
|---|---|---|---|
| `credits` | credits | top bar, prices, purse, gains, tutorial | two coins, the pyramid struck through the front one |
| `helium` | helium-3 | top bar, prices, trade | a fuel cell with a core of three balls |
| `influence` | influence, what others owe you | top bar, prices, ledger, news about politics | the signet ring of a House |
| `standing` | standing | top bar, rivals, claim, last turn before the Senate | the laurel, open at the top |
| `command` | commands of a turn | top bar, prices, help | the pyramid cut into ranks |
| `legion` | legions, garrison, barracks | province panel, tooltip of the map, city marks, event "barracks" | the closed helmet of a Gray |
| `fort` | forts, defense | province panel, build, map, city | a keep under a pulseShield |
| `mine` | mines | province panel, build, map, city | the clawDrill |
| `attack` | attack, battle, a province within reach | orders, map, news about war, hints, help "War" | a razor through the land of a House |
| `rain` | the Iron Rain | orders, map, settings "Rain ceremony" | three starShells on two tongues of fire each, the front one the largest. A seam or a band around the shell turned it into a crayon, so it has none |
| `duel` | a duel is offered, fought or accepted | orders, event, map, news | a stiff razor crosses one that is a whip |
| `circle` | your inner circle | top bar, window, help, tutorial | three people, one in front |
| `rivals` | the rival Houses | top bar, window, setup, tutorial | two standards |
| `reform` | reforms in general | top bar, window, prices, orders | an open scroll with the pyramid |
| `hc` | the HC, all news | top bar (was `news`), window, "more reports" | the holoCan on its rod, the pyramid in front |
| `endturn` | end of the turn | the big button, help | an hourglass of two pyramids between the wings of the Society |

## Set 2, `set_land.py`: land, worlds and power
| name | notion | where | shows |
|---|---|---|---|
| `land` | provinces, how many somebody holds | rivals, claim, event cards, "Your lands", "Neighbors" (was `map`) | the marker of the map: a triangle on its point with a crenelated upper edge, a smaller shaded one behind it |
| `map` | the flat map, "show on the map" | bottom bar, news, "Look at the map", event dialog | a sheet folded into three panels (lit, shaded, lit), a dashed lane and one small triangle on its point on it |
| `globe` | the globe | bottom bar, "Show me", tutorial | a ball with a lit and a shaded half, two arcs as meridians, the axis sticking out at 60 degrees |
| `solar` | all worlds | bottom bar, path, setup "Map", help | a quarter of the Sun in a corner, two arcs as orbits, a ball on each |
| `world` | somebody rules a whole world | rivals, map news, bonus in the tooltip | a planet with a standard planted on its top |
| `city` | a city, visiting it, listening to its people | province panel, path, help | the spires of Agea: three slim towers of different height with a skybridge between them, no dome (that is `fort`) |
| `citadel` | the throne province: the Citadel, the palace of Agea | goal "hold it", province note, tooltip (was `claim`, `fort`), claims on the map | a palace: wide steps, a row of columns, a flat pyramid as roof |
| `claim` | the seat, making a claim, winning it | goal, buttons "Claim", orders, map, endings, help "Goal" | the Morning Throne from the front: a high back like the rays of a rising sun, a seat, two arms. Never a crown |
| `market` | markets | province panel, build, map, city | an awning cut into stripes on two posts, a coin below |
| `dock` | the docks of Phobos, docks open to all | orders, Phobos, events from the docks, "open docks" | a gantry like a fork of two arms, a wedge of a ship between them |
| `dock_toll` | the toll at Phobos | choice at Phobos, note, rivals (was `dock`) | the same gantry, a coin between the arms |
| `dock_closed` | closed docks | choice at Phobos, note, rivals (was `dock`) | the same gantry, shut by three bars that get shorter downward |
| `port` **B** | the port of a city | city marks (was `ship`) | a shuttle, a short wedge with stub wings, straight up over a pad, two flames in the shade |
| `station` | stations of the Belt, moons and satellites, closed stations | province notes, list of provinces in help (was `ship`) | a wheel in space: ring, hub, four spokes, one spoke longer as a mast |
| `lane` **B** | a fleet lane between two worlds | orders and neighbors "crosses space", help (was `ship`) | two balls, a large lit one and a small shaded one, joined by a line of three dashes at 30 degrees |
| `minor` | a minor House, its provinces | map, badges, screens of the city, help | the front of a villa: three columns and a gable with a disc in it |
| `court` | courting a minor House, its trust, a province joins | orders, map, bar "Trust", help | the noble rose: a bud of three arcs in a lit and a shaded face, two leaves cut at 60 degrees |
| `praetorian` | the Praetorian Guard, the home fleet of the Sovereign | goal, rivals, crown panel, help (was `fort`, `ship`, `claim`) | a helmet as the head of a serpent: narrow, slit eyes, the plates of the neck folded like scales |
| `scepter` | the Dawn Scepter, consent of the Senate | goal, rivals (was `influence`) | a rod on a diagonal of 60 degrees, the triangle of the Society at its tip, three rings on the grip |

## Set 3, `set_war.py`: war, fleets, the Rising, the razor
| name | notion | where | shows |
|---|---|---|---|
| `march` | moving legions | orders, map, "Move or attack" | a gravBoot from the side, two short flames in the shade under its sole |
| `recruit` | raising legions | orders, map, city, hints (was also lancer, Obsidians) | the breastplate of recoilArmor: wide shoulders, a waist at 60 degrees, a cut down the middle, a chevron pointing up on it |
| `war` | at war, declaring war | orders, rivals, news, help | two stiff razors, crossed with their points down, over the shaded sign of a House |
| `truce` | a truce between Houses | orders, rivals, news, help (was `parley`) | a branch of laurel laid across a razor whose point is down |
| `parley` | terms with rebels | orders, map, news, help | a razor and a slingBlade, both lowered, under one arc |
| `ship` | the fleet, sending it | orders, rivals, bottom bar, tooltip of worlds | a torchShip from the side: a long wedge, the bridge as a stepped block, three burning engines |
| `prize` | captured ships | rivals, fleet panel, help (was `ship`, `dock`) | the bow of the same ship with a standard on it and a chain of three links behind |
| `shelling` | guns: fire on their fleet | three ways to meet a fleet (was `attack`) | a railgun turret, two long barrels at 30 degrees, a triangle of muzzle fire |
| `boarding` | board their ships | the same (was `attack`) | a leechCraft: a drop with a ring of teeth that has bitten into a hull plate |
| `voices` | speak to their crews | the same (was `attack`) | a loudspeaker, a wedge and three arcs, the last arc broken |
| `triumph` | a Triumph | orders, hints, news, help | the chariot from behind: two spoked wheels, the curved box between them, a laurel over it |
| `uprising` | a province rises, a massacre | news, help (was `attack`) | three slingBlades held up, the middle one lit |
| `strike` | a strike | hints, news, help (was `relief`, `red`) | a clawDrill hangs still, a bar laid across it |
| `raid` | a raid of the Rising | news, help (was `hidden`) | the demonHelm: horns, two slanted slits, the lower half open like a scream |
| `fallen` | a House falls | goal, news (was `exit`, `fear`) | the sign of a House in three pieces, sliding apart downward |
| `obsidian` | the Obsidians, war bands, the clans of the ice | rivals, orders, event, help (was `recruit`, `fear`) | a helmet whose horns are the Sigil of the Obsidians, the curved bowl, with a long nose guard |
| `truth` | telling the ice that Golds are no gods | orders, note, news, help (was `signal`) | the helmet of a Gold lifted off: a bare head under an empty helmet that floats above it |
| `blade` | skill with the razor | people, setup of a duel | one razor on its own: the lower half stiff, the upper half already a lash that curls |
| `stance_high` | high stance | duel, film of the duel | a razor that falls from above: held at 60 degrees, an arc with a point in the shade above it |
| `stance_low` | low stance | the same | a razor held level near the ground, an arc that rises |
| `stance_bind` | the bind | the same | a lash wrapped twice around a stiff blade |
| `yielded` | a duel ends: somebody yields | result of a duel (was `check`) | a razor lying flat under an open hand |
| `spared` **B** | a duel ends: mercy | result of a duel (was `relief`) | a razor on the shoulder of a kneeling person |
| `death` | a duel ends: death | result of a duel (was `fear`) | a razor stuck upright in the ground, a laurel leaning on it |

## Set 4, `set_people.py`: people and Colors
| name | notion | where | shows |
|---|---|---|---|
| `loyalty` | loyalty as a measure | people, Colors, events, help "The Colors" | a heart of two arcs and a point of 60 degrees, lit and shaded half, divided by a razor-thin gap like the two halves of the haemanthus |
| `fear` | fear as a measure | Colors, events | a skull with a jaw of straight cuts. Only here |
| `favor` | favoring a Color | orders, help (was `loyalty`) | an open hand, the heart above it |
| `intimidate` | frightening a Color | orders, help (was `fear`) | a thumper held up, two jagged arcs at its head |
| `crackdown` | a crackdown | orders, map, help | the gauntlet of a Gray, a fist that comes down, three straight lines of force below |
| `relief` | relief, bread for a province | orders, map, help | a crate of the Laurel with an ear of wheat growing out of it |
| `informants` | informants, spying | orders, map, province, duel hints, quiet news | an eye whose pupil is the pyramid, a straight lower lid |
| `cunning` | cunning as a skill, manners of a rival | people, rivals, setup | the horse of a bloodchess set, all planes and one eye |
| `lead` | command as a skill of people | people, lancers (was `command`) | the baton of an Imperator, upright, wings at its head, a hand below |
| `imperator` | the office of Imperator | circle, events, help | a helmet from the front with a high crest across it, like a fan of five blades |
| `politico` | the office of Politico | circle, events, news from the Politico | the cross of a puppet player, three strings, a small pyramid on the middle one |
| `heir` | the office of Heir, the champion | circle, events | a circlet of three points with a razor upright in the middle |
| `lancer` | a lancer in waiting | circle, rivals, help (was `recruit`) | a lance with a pennon of 60 degrees, a small person beside it |
| `appoint` | giving an office | orders, help | a person on three steps, a laurel over the head |
| `reward` | a reward, a gift | orders, tutorial | a goblet with the sign of a House cut into it |
| `bribe` | bribing somebody else's circle | orders, rivals, help (shared its picture with `sell`) | a person whose head is a coin |
| `betray` | betrayal, a broken loyalty | news, warnings in the circle, help (was `blade`, `fear`, `hidden`) | a person from behind, a dagger between the shoulders |
| `guest` | a guest as a pledge | orders, rivals, circle, help (was `circle`, `parley`) | a person in an open door, the wall is the sign of a House |
| `guest_home` | sending the guest home | orders (was `loyalty`) | the same door, the person beside it, an arrow away from it |
| `guest_dead` **B** | killing the guest | orders (was `blade`) | the goblet of `reward`, tipped over, three drops |
| `oath` | an oath, somebody kneels | event, news (was `loyalty`) | a kneeling person who holds out a razor with both hands |
| `cause` | a just cause for war | rivals, hints (was `claim`) | the white glove, thrown: cuff up, fingers down |
| `grudge` | does not forget a broken word | rivals (was `lock`) | the signet ring of `influence`, broken into two pieces |

## Set 5, `set_news.py`: the HC, trade, and what happens in the mines
| name | notion | where | shows |
|---|---|---|---|
| `hc_society` | the channel of the Society | HC, first channel | the sign of the Society as the books describe it: the pyramid, a bar along each of its three faces, a circle around it |
| `hc_legions` | the channel of the legions | HC | a standard of the legions: a pole, the pyramid on top, wings, a wreath, a crossbar with two tassels |
| `hc_circuit` | the dueling circuit | HC | the Bleeding Place from above: a ring broken on both sides, two razors point to point in it |
| `hc_net` | the holoNet, where nobody holds the pen | HC, in the red of the Rising | a net of five nodes and straight lines, one node torn out and lit |
| `live` | live pictures | HC, badge | a triangle that points right in the middle, two arcs on each side |
| `archive` | earlier turns | HC (was `news`) | three holoCubes, the thumb-sized prisms of the books, in a row, one of them glows upward |
| `screens` | the public screens in your lands | HC "Who owns the screens", rivals, news, help | two tall street screens at an angle, a small crowd of three heads below |
| `screens_buy` | buying the channels | orders (was `standing`) | the holoCan with a coin in front of it |
| `screens_bend` | bending the story | orders (was `cunning`) | the holoCan, the pyramid in it is bent to one side |
| `screens_black` | blacking out the screens | orders (was `hidden`) | the holoCan with solid faces, one thin lit line across |
| `signal` | an unlawful broadcast, the Rising steals the signal | event, news | a mast like the Sigil of the Greens, its waves jagged and not round |
| `letter` | a message, answers to messages, a letter from Luna | events, help (was `news`, `influence`) | a rolled letter at 30 degrees, a round seal with the sign of a House, two ribbons. A finished draft lies in `drafts.py` |
| `sell` | selling helium-3 | orders, trade (shared its picture with `bribe`) | the fuel cell on the left, an arrow to a coin on the right, the coin lit |
| `buy` | buying helium-3 | orders, trade (was `helium`) | the coin on the left, an arrow to the fuel cell on the right, the cell lit |
| `quota` | the quota of the mines | Colors, orders, help (was `mine`) | a tall gauge beside a drill tooth, three marks, filled to the second |
| `cruelty` | cruel means in general | province, help, news (was `mine`, `hidden`) | a mine lift going down into a dark shaft, its lamp out: a cage on a cable |
| `plague` | a false plague | orders (was `mine`) | a vial with a drop in it, a bar across its neck |
| `vipers` | planted vipers, pitvipers | orders, event (was `mine`) | a pitviper that rears up, an S of straight pieces, two fangs |
| `gas` | gas in the shafts | orders (was `mine`) | a vent with three slots, three waves rising from it |

## Set 6, `set_laws.py`: the nine reforms and the events
Sigils stay where a Color speaks: the Coppers bring the books, the Blues report from the fleet, the oldest families invite in gold, a gift from Luna comes in silver.
| name | notion | where | shows |
|---|---|---|---|
| `law_lungs` | Shaft Safety Edict | reforms, rivals (all nine were `reform`) | the hood of a frysuit with an air hose |
| `law_laurel` | Honest Laurel, the same clan again | reforms, event "laurel" | a laurel leaf on each side of a gift box |
| `law_charter` | Silver Charter | reforms | a document with a seal, the arrows of the Silvers pressed into it |
| `law_census` | Copper Census | reforms | a table of nine small persons, three of them ticked off (lit) |
| `law_sect` | Blue Sect Privileges | reforms, event "sect" | a bald head with a line of stars across the temple |
| `law_pension` | Pensions Paid in Full | reforms | the helmet of `legion` hung on a hook, a coin below |
| `law_quality` | Quality Control Mandate | reforms | a door that stands open by force, an eye in the gap |
| `law_merit` | Old Merit | reforms | a ladder leaning on the pyramid, a small person at its top |
| `law_sky` | Open the Sky | reforms | a roof of rock that splits, the Sun and four rays in the gap |
| `tunnel` | a tunnel collapses | event "collapse" (was `mine`) | a round tunnel, broken blocks in it, one lamp |
| `song` | the forbidden song | event "song" | a note cut like a Sigil: a disc, a stem, two bars |
| `cells` | a prisoner | event "deserter" (was `lock`) | two magnetic manacles, joined |
| `carver` **B** | the carver downstairs | event "carver" (was `hidden`) | a scalpel over a bone wing of a Gold's Sigil |
| `mourning` | a debt of blood | event "bloodprice" (was `blade`) | a haemanthus: a ball of thin petals on a bare stem, one petal falls |
| `shortweight` **B** | light cargo | event "shortweight" (was `dock`) | a balance that hangs askew, a crate and a coin |
| `opera` **B** | an evening at the opera | event "opera" (was `song`) | a mask on a rod, one half smiles, the other does not |
| `stranger` **B** | boots at the door | event "stranger" (was `city`) | a door ajar, light on the floor, a person outside |
| `slingblade` | slingBlades on the walls | event "slingblades" (was `rising`) | one slingBlade: a half moon on a hinge, a long grip |
| `hideout` | the hidden base | event "base", news, help (was `hidden`, `lock`) | a round hatch in rock, half open |
| `hidden_city` | the city that is on no map | event "refuge", help (was `hidden`, `city`) | towers that hang from the roof of a cave, lamps in them |
| `hidden` **B** | you cannot see it, unknown | help, unknown garrisons | a ghostCloak: a person of whom only the edge and one half are there |

## Set 7, `set_tools.py`: the interface itself
These may be the simplest ones, but they are cut by the same hand.
| name | notion | where | shows |
|---|---|---|---|
| `help` | how to play | top bar, pause | an open book, both pages lit, the cover in the shade, the pyramid floats over it as a hologram. With one lit and one shaded page it was the box of `save` |
| `menu` | the menu, back to the main menu | top bar, pause, end | half a wing of the Society: three heavy bars, each shorter than the one above, cut at 60 degrees, the tips in the shade |
| `check` | done, fulfilled, content | everywhere | one strip of metal, bent once, the long half at 60 degrees, its lower edge in the shade |
| `close` | close, take away, not fulfilled | everywhere | a cross of two bars with a lit and a shaded side, no circle |
| `warning` | this needs you now, a danger, a broken save | province list, bottom bar, alarms, saves (was `fear`, `lock`) | the pyramid with a bolt struck out of it, a narrow right face in the shade |
| `good` **B** | good news | HC, rivals "strength" (was `check`) | a small sun over a level line |
| `bad` **B** | bad news, a weakness | HC, rivals "problem" (was `fear`) | a storm cloud, three starShells fall from it. It is the partner of `good`: sun and storm. The broken laurel looked like `standing`, a broken column like a hammer |
| `play` | go on, start | pause, tutorial, HC | a triangle that points right, its lower face in the shade |
| `undo` | take an order back | orders | an arrow that turns back, a three-quarter ring with a 60 degree head, the end of the way in the shade |
| `back` | back to the page before | menu (was `undo`) | an arrow head pointing left with a level bar |
| `save` | save the match | pause | a holoCube with an arrow down into it |
| `trash` | delete a save | saves | a holoCube cut in two by a slanted gap, the pieces apart |
| `exit` | leave the game | pause | an airlock that stands open on its right side, an arrow through it. A person in it was too much for 20 pixels |
| `dice` | deal at random | setup | two dice in the air, three and two. Dice of four faces were taken for the pyramid |
| `fullscreen` | full screen | pause | four corners, the pyramid in the middle |
| `graphics` **B** | graphics | pause (was `globe`) | a prism, one ray in, three out, the middle one in the shade |
| `time` | length of a match, turns that are left | setup, warnings "falls below in 5 turns" (was `endturn`) | a dial in four pieces, two hands with points of 60 degrees, the hour that has gone by in the shade. The sundial looked like `good` |
| `click` | do this, mouse and keys | tutorial, help "Keys" (was `command`) | an arrow pointer of 60 degrees with three short lines around its tip |
| `lesson` | lessons, Festus's notes | pause, tutorial (was `news`) | the iron ring of the Institute, flat, the head of the wolf of House Mars in it |

## Signs of the minor Houses, `set_tools.py`, second half
`minor` stays the sign for minor Houses in general. Every family in `Rules/Lore.cs` (families) now has a sign of its own: `minor_` and the name in small letters, `Ui.Icon("minor_" + family.ToLower())`. They are bare signs without a frame, so that they also stand on the marker of the map, in the badges and beside a line of text. Falthe, Arcos, Thorne and Velocitor come from the books, the ice fist and the iron sword are signs on the tables of the Summit there, the rest is ours. None repeats a sign of a great House.
| name | shows | why |
|---|---|---|
| `minor_falthe` | a raven with an open beak | the books, black on silver |
| `minor_arcos` | the head of a griffin with an ear, a wing behind | the books |
| `minor_thorne` | a rose from above, five thorns between the petals | the books |
| `minor_velocitor` | a dragonfly | the books |
| `minor_norvo` | a raised fist, its fingers are crystals of ice | an ice fist at the Summit, and Norvo sits on the moons of the cold |
| `minor_severus` | a huge iron sword in a rock | an iron sword at the Summit |
| `minor_volox` | a swift from above | the name means quick |
| `minor_corvo` | a feather | the name means raven, and Falthe has the bird |
| `minor_trachus` | a tortoise from above | the law of the southern half of Mars, slow and hard |
| `minor_corialus` | an ammonite | a sea that Mars once had |
| `minor_valii` | a spider | old, rich and cruel |
| `minor_ran` | the tail of a leviathan over a wave | Ran is a goddess of the sea, Enceladus has one under its ice |
| `minor_sarna` | a bee | ours |
| `minor_rath` | a scorpion | rich, gifted and vicious |
| `minor_tanus` | the head of a bull | ours |
| `minor_caan` | a key, a House on its point in the bow | they hold Phobos, the door of Mars |
| `minor_fabii` | a lyre | ours |
| `minor_grimmus` | a fire in a bowl | ours |
| `minor_faran` | a lighthouse, two beams | the Pharos, over the Sea of Serpents |
| `minor_barca` | an elephant from the front | the Barca of Carthage |
| `minor_rein` | a stag | reindeer |
| `minor_drusilla` | a swan | ours |
| `minor_carthii` | a scallop | they hold Venus |
| `minor_cordovan` | an amphora | they hold Ganymede, who poured the wine |
| `minor_adriatus` | an anchor | harbors |

---

# Part 3: what has to change in the code
The names in the code are strings, and a missing file is an error at run time. So first the SVGs and an import, then the code. Search for the old name and decide by the notion, not by the name.
- `GameScreen.IconOf(Order)`: Favor `favor`, Intimidate `intimidate`, SetQuota `quota`, Suborn `bribe`, OfferTruce `truce`, Sell `sell`, Buy `buy`, Fleet by its Choice (`ship` when it only moves, `shelling`, `boarding`, `voices` when it meets somebody), Cruelty by its Key, Hostage `guest`, SendHome `guest_home` or `guest_dead`, Truth `truth`, Docks by its Choice, Screens by its Key, Reform `law_` + Key, Recruit with Key "obsidians" `obsidian`.
- `GameScreen.Tone(NewsKind)`: Good `good`, Bad `bad`, Info `informants`. The four channels of the HC take `hc_*`.
- `MapTip.Show`: Uprising by its Mood (`strike`, `raid`, `uprising`), Betrayal `betray`, Truce `truce`, Base `parley` or `hideout`, Docks, Screens and Mines by their Detail, Hostage `guest`, Praetorians `praetorian`, Truth `truth`, Oath `oath`, Fallen `fallen`.
- `MapSheet.icons` is the list of what the markers of the map may use. Whatever `MapOverlay`, `MapHavens`, `MapSights` stamp must be in it: add `citadel`, `obsidian`, `quota` and what else they get. The sheet is 6 cells wide and grows by itself.
- `MapDeeds`, `MapPlay`: `claim` for a claim, `praetorian` for the Guard, `truth`, `cruelty` for the mines.
- `WindowParts.Skills`: Command `lead`. `WindowParts.IconOf(Office)` stays.
- `DecideDialog`: the table of events, see set 6. `DuelDialog.End`: `death`, `spared`, `yielded`.
- `HelpDialog`, `HowToPage`, `TutorialScript.Chapters`, `HudGoal.Way`, `SideCrown`, `SideFleet`, `SideRealm`, `Pacts`, `RivalsWindow`, `CircleWindow`, `NewsWindow`, `PauseDialog`, `SetupPage`, `EndDialog`, `CityHud`: by the column "where" above.
- When the last old picture is gone: delete `tools/make_icons.py`, the icons nobody uses, the entry "Icons" in `CreditsPage.cs` and the lines about game-icons.net in `CREDITS.md`.
