# The icons of the interface: plan and drawing manual

One notion, one icon. One icon, one notion. All of them are drawn by us with the programs in this folder (`tools/icons/`) and written to `assets/icons/`. This file is also in the project folder as `work/v6/icons-plan.md`. Change it here and copy it there.

State: all icons of the plan and 25 signs for the minor Houses are drawn, judged as one family and used in the game. Not used yet: `archive` and the four `hc_*`, because the HC draws the signs of its channels itself (`HcSign`). To add one: draw it in a `set_*.py`, add its line here, run `draw.py` and an import.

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
- `sheet.py --cards out.png [name ...]`: one card for each icon with 192, 48, 24, 20 and 16 pixels, in three files (black, graphite, silver). Show this one to a judge. `sheet.py out.png [name ...]`: 192 pixels above, then 48, 24, 20 and 16 on black, graphite and silver, sampled like the game does it (mipmaps). `--tiny out.png`: 24, 20, 16 and 13 pixels, magnified four times. `--grid out.png`: overview with names. `--family out.png`: all sets on one page with their small sizes. `--check`: weight, edges, thin lines, narrow gaps, and pairs that look alike (above .74 means: change one). `--plan`: what is missing.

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

## Set 2, `set_land.py`: land, worlds and power (done)
| name | notion | where | shows |
|---|---|---|---|
| `land` | provinces, how many somebody holds | rivals, claim, event cards, "Your lands", "Neighbors" (was `map`) | the marker of the map: a triangle on its point with a battlement on its upper edge, the next province in the shade behind it |
| `map` | the flat map, "show on the map" | bottom bar, news, "Look at the map", event dialog | a sheet folded into three low panels, a lane on it, and over it a large triangle on its point |
| `globe` | the globe | bottom bar, "Show me", tutorial | a ball with a lit and a shaded half, two meridians and the equator as cuts, the axis sticking out at 60 degrees |
| `solar` | all worlds | bottom bar, path, setup "Map", help | the edge of the Sun fills the left side, two orbits in the shade, a ball on the one and a world with a ring on the other. A quarter of a Sun in a corner with thin arcs was too busy |
| `world` | somebody rules a whole world | rivals, map news, bonus in the tooltip | the horizon of a world with two craters, the flag of a House flying over it. A standard with a crossbar on a ball turned into a little man |
| `city` | a city, visiting it, listening to its people | province panel, path, help | the spires of Agea: three towers of different height with bridges between them, no dome (that is `fort`) |
| `citadel` | the throne province: the Citadel, the palace of Agea | goal "hold it", province note, tooltip (was `claim`, `fort`), claims on the map | a stepped hill with a gate, two small spires, and over it the tower like a sword |
| `claim` | the seat, making a claim, winning it | goal, buttons "Claim", orders, map, endings, help "Goal" | the Morning Throne from the front: a round back with the pyramid, two arms, a seat with air under it, five rays of a rising sun over the back. Never a crown |
| `market` | markets | province panel, build, map, city | an awning cut into stripes on two posts, a coin below |
| `dock` | the docks of Phobos, docks open to all | orders, Phobos, events from the docks, "open docks" | the gate of a dock: a beam on two legs, left lit, right shaded, and a ship on its way out. A fork with clamps was a hedge at 20 pixels |
| `dock_toll` | the toll at Phobos | choice at Phobos, note, rivals (was `dock`) | the same gate, a coin in it |
| `dock_closed` | closed docks | choice at Phobos, note, rivals (was `dock`) | the gantry of `dock` with the ship in the shade behind a striped barrier. Bars turned into a list |
| `port` **B** | the port of a city | city marks (was `ship`) | a shuttle with swept wings and a window, straight up over a pad, two flames in the shade |
| `station` | stations of the Belt, moons and satellites, closed stations | province notes, list of provinces in help (was `ship`) | a station from the side, tilted by 30 degrees, between two pairs of panels. A wheel is a steering wheel, a spindle with a ring is a spinning top |
| `lane` **B** | a fleet lane between two worlds | orders and neighbors "crosses space", help (was `ship`) | two balls, a large lit one and a small shaded one, and two chevrons that lead from one to the other |
| `minor` | a minor House, its provinces | map, badges, screens of the city, help | the front of a villa: a gable with the sign of a House in it, two columns, an arched door |
| `court` | courting a minor House, its trust, a province joins | orders, map, bar "Trust", help | the noble rose: a bud with a spiral cut, one petal lit, one shaded, two leaves |
| `praetorian` | the Praetorian Guard, the home fleet of the Sovereign | goal, rivals, crown panel, help (was `fort`, `ship`, `claim`) | a tall shield with the crescent of Luna between two lances. Every helmet that looks like a serpent becomes the skull of `fear` at 20 pixels |
| `scepter` | the Dawn Scepter, consent of the Senate | goal, rivals (was `influence`) | a rod at 48 degrees with a rising sun as its head, the pyramid cut into it, and in the pyramid the withered heart of the Obsidian warlord |

## Set 3, `set_war.py`: war, fleets, the Rising, the razor (done)
| name | notion | where | shows |
|---|---|---|---|
| `march` | moving legions | orders, map, "Move or attack" | a gravBoot from the side with three short wings at its heel, two flames under its sole. Without the wings it was a boot for the ice |
| `recruit` | raising legions | orders, map, city, hints (was also lancer, Obsidians) | the breastplate of recoilArmor in one piece, shoulders and all, with two chevrons cut into it. With loose shoulder plates it was a lamp |
| `war` | at war, declaring war | orders, rivals, news, help | two stiff razors, crossed with their points down, the sign of a House between the grips |
| `truce` | a truce between Houses | orders, rivals, news, help (was `parley`) | a razor whose blade has become a branch of laurel |
| `parley` | terms with rebels | orders, map, news, help | two people at one table: a House in the light, a horned helmet of the Rising in the shade |
| `ship` | the fleet, sending it | orders, rivals, bottom bar, tooltip of worlds | a torchShip from above, a stepped wedge on its way to the upper right, two slits for its guns, three burning engines |
| `prize` | captured ships | rivals, fleet panel, help (was `ship`, `dock`) | the ship from above, lit, in a laurel that lies wholly in the shade |
| `shelling` | guns: fire on their fleet | three ways to meet a fleet (was `attack`) | a railgun turret on a hull, two long barrels at 30 degrees, a burst of muzzle fire |
| `boarding` | board their ships | the same (was `attack`) | a leechCraft like a bolt, seen from the side, has rammed itself through a hull, and four pieces fly. With claws it was `mine` |
| `voices` | speak to their crews | the same (was `attack`) | a speaking horn, a wedge and three arcs, the last arc broken |
| `triumph` | a Triumph | orders, hints, news, help | a white horse that rears before a spoked wheel, the curved box in the shade. With a person in the box it was a wheelchair, without the horse a cannon |
| `uprising` | a province rises, a massacre | news, help (was `attack`) | somebody in a crowd holds up a slingBlade: one lit arm, two shaded people |
| `strike` | a strike | hints, news, help (was `relief`, `red`) | a miner with helmet and lamp, his arms folded. A clawDrill with a bar across it only said: no mine |
| `raid` | a raid of the Rising | news, help (was `hidden`) | the demonHelm: two horns, two slanted slits, a mouth with teeth, open like a scream |
| `fallen` | a House falls | goal, news (was `exit`, `fear`) | the sign of a House in three pieces that slide apart |
| `warband` | the Obsidians, war bands, the clans of the ice | rivals, orders, event, help (was `recruit`, `fear`) | a helmet whose horns are the Sigil of the Obsidians, the curved bowl, with holes for the eyes and a long nose guard |
| `truth` | telling the ice that Golds are no gods | orders, note, news, help (was `signal`) | the mask of a god with a crown of rays, broken from top to bottom, one half falls away |
| `blade` | skill with the razor | people, setup of a duel | one razor on its own: the lower half stiff, the upper half already a lash |
| `stance_high` | high stance | duel, film of the duel | a razor held level at the top, an arrow in the shade that sweeps down |
| `stance_low` | low stance | the same | the same turned over: a razor held level near the ground, an arrow that sweeps up |
| `stance_bind` | the bind | the same | a lash wrapped twice around a stiff blade |
| `yielded` | a duel ends: somebody yields | result of a duel (was `check`) | a razor lying flat under an open hand |
| `spared` **B** | a duel ends: mercy | result of a duel (was `relief`) | a kneeling person beside a razor that stands in the ground. A razor at the shoulder made him a rifleman |
| `death` | the dead of a duel or a battle | result of a duel (was `fear`), help "After the battle" | a grave: a razor in the ground with a helmet on its grip. No body |

## Set 4, `set_people.py`: people and Colors (done)
| name | notion | where | shows |
|---|---|---|---|
| `loyalty` | loyalty as a measure | people, Colors, events, help "The Colors" | a heart of two arcs and a point of 60 degrees, lit and shaded half, with the sign of a House cut into it |
| `fear` | fear as a measure | Colors, events | a skull with a jaw of straight cuts. Only here |
| `favor` | favoring a Color | orders, help (was `loyalty`) | an open hand, the heart above it |
| `intimidate` | frightening a Color | orders, help (was `fear`) | a thumper, the baton of the Grays, across the whole square, a bolt on each side of its head. A hand around it was too much |
| `crackdown` | a crackdown | orders, map, help | a Gray behind his shield, thumper raised, all with a lit left half and a shaded right one |
| `relief` | relief, bread for a province | orders, map, help | a loaf of bread under an ear of wheat. A crate with an ear in it was a potted plant, a loaf between two ears a rabbit |
| `informants` | informants, spying | orders, map, province, duel hints, quiet news | an eye whose pupil is the pyramid, a brow in the shade above it |
| `cunning` | cunning as a skill, manners of a rival | people, rivals, setup | the horse of a bloodchess set, all planes and one eye |
| `lead` | command as a skill of people | people, lancers (was `command`) | somebody who points the way, a follower in the shade under the arm. The baton with wings was too close to `hc_legions` |
| `imperator` | the office of Imperator | circle, events, help | a helmet from the front with a high crest across it, an arch of five plates |
| `politico` | the office of Politico | circle, events, news from the Politico | one head with two faces, a wide gap between them and long noses, or it is the helmet of `legion` |
| `heir` | the office of Heir, the champion | circle, events | a circlet of three points, the middle one is a razor, the sign of a House on the band |
| `lancer` | a lancer in waiting | circle, rivals, help (was `recruit`) | a lance with a pennon cut at 60 degrees, a person under it |
| `appoint` | giving an office | orders, help | a person, six leaves of a laurel around the head. On steps it was a pawn |
| `reward` | a reward, a gift | orders, tutorial | a goblet with the sign of a House cut into it |
| `bribe` | bribing somebody else's circle | orders, rivals, help (shared its picture with `sell`) | a person whose head is a coin |
| `betray` | betrayal, a broken loyalty | news, warnings in the circle, help (was `blade`, `fear`, `hidden`) | the heart of `loyalty` with a dagger in its side, straight through the edge of 60 degrees |
| `guest` | a guest as a pledge | orders, rivals, circle, help (was `circle`, `parley`) | a person in a golden cage |
| `guest_home` | sending the guest home | orders (was `loyalty`) | the same cage, open on its right, the person outside and larger |
| `guest_dead` **B** | killing the guest | orders (was `blade`) | the goblet of `reward`, tipped over, two drops |
| `oath` | an oath, somebody kneels | event, news (was `loyalty`) | somebody kneels and holds a razor level over the head with a straight arm. An upright razor beside the kneeler is `spared` |
| `cause` | a just cause for war | rivals, hints (was `claim`) | the white glove, thrown: cuff up, five fingers spread downward |
| `grudge` | does not forget a broken word | rivals (was `lock`) | a tally of four bars, a razor as the fifth stroke: somebody keeps count |

## Set 5, `set_news.py`: the HC, trade, and what happens in the mines (done)
| name | notion | where | shows |
|---|---|---|---|
| `hc_society` | the channel of the Society | HC, manual | the sign of the Society as the books describe it: the pyramid, a bar along each of its three faces, a circle around it. The HC draws the same signs with lines and wings (`HcSign`), so these four follow it: a channel has one sign |
| `hc_legions` | the channel of the legions | HC, manual | the eagle that the legions carry in front of them: a staff, three feathers on each side bent upward, the sign of a House below |
| `hc_circuit` | the dueling circuit | HC, manual | the white circle of the Bleeding Place, and two razors over it, dark on the white and lit outside it. A ring with crossed blades was the button that closes a window |
| `hc_net` | the holoNet, where nobody holds the pen | HC, manual, in the red of the Rising | the sign of the Society cut into three strips that have slipped, and crossed out |
| `live` | live pictures, what is on | manual "What is on" | a triangle that points right in the middle, two arcs on each side |
| `archive` | earlier turns, all reports | HC, button "All reports" | three pictures of the HC one behind the other, a triangle that points back in the first |
| `screens` | the public screens in your lands | HC "Who owns the screens", rivals, news, help | two street screens at an angle with the pyramid on both, a crowd of three below |
| `screens_buy` | buying the channels | orders (was `standing`) | the holoCan with a coin in front of it |
| `screens_bend` | bending the story | orders (was `cunning`) | the holoCan, a silver stylus writes on it |
| `screens_black` | blacking out the screens | orders (was `hidden`) | the holoCan, struck out by a bar |
| `signal` | an unlawful broadcast, the Rising steals the signal | event, news | a mast like the Sigil of the Greens, its waves jagged and not round |
| `letter` | a message, answers to messages, a letter from Luna | events, help (was `news`, `influence`) | a letter, its flap is the sign of a House, and a seal with two ribbons holds it |
| `sell` | selling helium-3 | orders, trade (shared its picture with `bribe`) | three small balls in the shade above on the left, an arrow, a coin twice as large in front |
| `buy` | buying helium-3 | orders, trade (was `helium`) | a small coin in the shade above on the left, an arrow, three large balls in front |
| `quota` | the quota of the mines | Colors, orders, help (was `mine`) | a drill beside a rule with its marks |
| `cruelty` | cruel means in general | province, help, news (was `mine`, `hidden`) | a back with three marks of the lash |
| `plague` | a false plague | orders (was `mine`) | a germ with the mark of the Society in it |
| `vipers` | planted vipers, pitvipers | orders, event (was `mine`) | a pitviper that rears up, an S with a light back and a dark belly, two fangs |
| `gas` | gas in the shafts | orders (was `mine`) | a pipe in the wall, and a cloud that sinks out of it. Curls were the sign for wind |

## Set 6, `set_laws.py`: the nine reforms and the events (done)
Sigils stay where a Color speaks: the Coppers bring the books, the Blues report from the fleet, the oldest families invite in gold, a gift from Luna comes in silver.
| name | notion | where | shows |
|---|---|---|---|
| `law_lungs` | Shaft Safety Edict | reforms, rivals (all nine were `reform`) | the hood of a frysuit with its faceplate, a filter at the mouth and an air hose |
| `law_laurel` | Honest Laurel, the same clan again | reforms, event "laurel" | the prize: a box with a ribbon, and the bow is four leaves of laurel |
| `law_charter` | Silver Charter | reforms | a deed with a turned corner and a great seal, the arrows of the Silvers pressed into it |
| `law_census` | Copper Census | reforms | six persons in two rows, four of them ticked off (lit) |
| `law_sect` | Blue Sect Privileges | reforms, event "sect" | a bald head, three stars on the temple |
| `law_pension` | Pensions Paid in Full | reforms | the helmet of `legion`, a coin in front of it |
| `law_quality` | Quality Control Mandate | reforms | a key, because the Board may open every door. Its bow is an eye |
| `law_merit` | Old Merit | reforms | half a pyramid with stairs on one side, a person at the top. Leaning ladders and a stair in the middle turned into a drilling rig |
| `law_sky` | Open the Sky | reforms | broken rock on both sides, the Sun with five rays breaks out between them |
| `tunnel` | a tunnel collapses | event "collapse" (was `mine`) | two props, the beam above them broken, three rocks |
| `song` | the forbidden song | event "song" | a note cut like the Sigil of a Red: a disc with a triangle that points down, a stem, two bars |
| `cells` | a prisoner | event "deserter" (was `lock`) | two hands on the bars, nothing behind them |
| `carver` **B** | the carver downstairs | event "carver" (was `hidden`) | a scalpel on the diagonal and a seam with two stitches. With wings it was a badge |
| `mourning` | a debt of blood | event "bloodprice" (was `blade`) | a haemanthus that bows its head, one petal falls |
| `shortweight` **B** | light cargo | event "shortweight" (was `dock`) | a balance that hangs askew, the crate goes up and the coin goes down |
| `opera` **B** | an evening at the opera | event "opera" (was `song`) | a mask on a rod, one half laughs, the other weeps |
| `stranger` **B** | boots at the door | event "stranger" (was `city`) | two footprints, the farther one in the shade. A boot is `march` |
| `slingblade` | slingBlades on the walls | event "slingblades" (was `rising`) | half a moon on a short grip with a collar. A pin in the joint made it a magnifying glass |
| `hideout` | the hidden base | event "base", news, help (was `hidden`, `lock`) | a rock with a round hole in it, a hatch with a wheel rolled half aside |
| `hidden_city` | the city that is on no map | event "refuge", help (was `hidden`, `city`) | three towers that hang from a roof of rock, with one to three lit floors cut out |
| `hidden` **B** | you cannot see it, unknown | help, unknown garrisons | a ghostCloak: one half of a person is there, the other is strips that have slipped |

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
| `bad` **B** | bad news, a weakness | HC, rivals "problem" (was `fear`) | a storm cloud with three streaks of rain. StarShells may not fall from it, they mean `rain` |
| `play` | go on, start | pause, tutorial, HC | a triangle that points right, its lower face in the shade |
| `undo` | take an order back | orders | an arrow that turns back, a three-quarter ring with a 60 degree head, the end of the way in the shade |
| `back` | back to the page before | menu (was `undo`) | an arrow head pointing left with a level bar |
| `save` | save the match | pause | a holoCube with an arrow down into it |
| `sound` | the volumes | title page, pause | a horn cut into two parts, with two rings of sound, the nearer one in the shade |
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

# The fourteen Sigils, `set_sigils.py`
They stand on the backs of the hands, on the pyramid of the Colors, in the ring of the Society's emblem (`tools/emblems/society.py`), and on the figures of the cities (`tools/city/sigil_sheet.py`). The chart in the books says what belongs to each of them, the cut is ours. The same two planes and the same hand as the icons, but the lines are 9 wide, because they are often only 14 pixels high. `draw.py` writes them to `assets/sigils`.
| Color | shows |
|---|---|
| `gold` | the pyramid in a disc, three feathers bent like scythes on each side, the lowest pair in the shade |
| `silver` | three arrows that rise out of a coin, an open hand below |
| `white` | an arrow through three hoops, the front of each hoop lit, its back in the shade. Three discs on a staff were a snowman, rings around it the button that turns a machine on |
| `copper` | an hourglass on crossed lines, two brackets hold it |
| `blue` | the trident, bent like the bow of a ship |
| `yellow` | a vessel on its point, filled up to the line |
| `green` | a mast with two rungs over a ring in a ring |
| `violet` | a ring with three arms that turn: it never holds still |
| `orange` | a wheel with eight teeth, a nut in it |
| `gray` | horns over a ring with raised shoulders, cut from one block |
| `brown` | a round plate, cut across twice |
| `obsidian` | the black bowl, a second one in the shade below |
| `pink` | a gable open at the bottom, a bud over a pearl in the gap |
| `red` | a ring, an arrow that goes down like a drill, two rough strokes across the shaft |

---

# Part 3: where the code picks an icon
The names are strings, and a missing file is an error at run time. So first the SVG and an import, then the code. No icon stands for two notions, and no notion has two icons.
- `GameScreen.IconOf(Order)` for every order, with `Means`, `Meeting`, `Docks` and `Screens` for the kinds of an order. `GameScreen.Tone(NewsKind)` for the news.
- `Ui.Holder(region)` for whoever holds a province that belongs to no great House: `minor_` and the family, `praetorian`, or `warband`. `minor` alone stands for minor Houses in general and on small marks.
- `HcLive.Sides` for the deeds in the news, `MapOverlay.PlanIcon` for plans on the map. Whatever the map stamps must be in `MapSheet.icons`.
- `DecideDialog.Of` for the events, `WindowParts.Skills` and `IconOf(Office)` for people, `HelpDialog` for the manual.
- `Kit.Icon(name)` everywhere else.
- A button that leads to the main menu is `menu`, one that takes an order back is `undo`, one that begins the lessons again or sets them aside is `lesson`. In the manual, provinces that a minor House holds carry its sign.
