namespace RedRising.Rules;

public static partial class Broadcast
{
    /// <summary>
    /// What comes from below. The Society never admits that it has lost anything to the Rising: it speaks of repairs, of holidays and of the weather, and the holoNet shows the rest.
    /// In an uprising {D} is whoever ruled there.
    /// </summary>
    const string Below = """
[uprising strike] Society strike amarant 44 | Strike {at}
@onus bent
{P} has earned a rest | {Me} gives the workers {at} some free days. They were so surprised that they put down their tools before the letter had arrived.
A holiday for {P} | The machines are being cleaned and the people are being thanked. {Me} thinks of everything. Work goes on as soon as somebody feels like it.
{Me} listens to {P} | Whoever sits down has something to say, and {Me} has always had an open ear. Tea was served. There is some more tea on the way.
@onus
{P} puts down its tools | Nobody works {at}. {Me} is asked to do something, and it is asked by people who own the machines.
Quiet {at} | Too quiet, say the bankers of {Me}. The people sit in front of the gates and play cards. They seem to have time.
Nobody clocked in {at} | The Coppers of {Me} waited with their lists until noon. Then they wrote one word on all of them.
{Me} has a problem {at} | Its people have stopped, and they are not even shouting. The market calls that worse than shouting.
How long, {Me}? | {P} is on strike, and our guests have a bet on it. Bread would be the cheap way out, says one. The others laugh until they do the sum.
@
{P} stands still | A technical matter, says {D}. The technical matter is sitting on the ground {at}, and it has brought its children.
No shift {at} today | The machines need rest, we hear. The people need bread, somebody shouted, and then the sound was gone.
{P} is on strike | We may call it a delay. In front of the gates {at} there are some thousands of delays, with folded arms.
Silence over {P} | You can hear the wind in the pipes. {D} has promised an answer, and the Grays have been given sandwiches.
Tools down {at} | Our correspondent asked what they want. They looked at his boots. Then they looked at their own.
A long weekend {at} | It began this morning, in the middle of the week. {D} has not signed it.
Everybody sits down {at} | {D} counts what it costs, hour by hour. The people {at} count too. They have had more practice.
The lamps are off {at} | Somebody has to turn them on, and nobody did. {D} is looking for a switch, and it seems to have hands.
@dig
No helium-3 from {P} | The clawDrills stand still. The clans have come up to the lift and gone no further. They only want to know who weighed the last load.
The drills are silent {at} | People can hear each other talk down there, and they have a lot to say. {D} would rather hear the drills.
@space
The cranes stop {at} | Not one crate has moved since the morning shift. {D} speaks of a missing part. It is missing in several thousand places.
@stolen > Net strike helm
{P} has stopped, and the sky holds | They said that everything would fall down if you stopped. {P} has stopped. Look up. It is all still there.
Sit down with {P} | Nobody can whip a whole city. {at} they have found that out today. It is a very simple trick. Pass it on.

[strike over] Society mine amarant 26 | The strike {at} is over
@bent
{P} is back at work | The holiday is over, the machines shine, and everybody {at} could hardly wait. {Me} has shaken a hand. We have the picture.
{P} sings on the way to work | It is a permitted song, of course. {Me} has brought back the good mood {at}, and the first load is already on its way.
@
{P} goes back to work | They stood up, one after the other, and nobody looked at anybody. {Me} is relieved. The Coppers have found their pencils again.
The machines run again {at} | The noise is back, and with it the profit. {Me} has given a little. Nobody at our table wants to say how much.
Shift bell rings {at} | And this time somebody came. {Me} has ended the strike. What was said behind the door stays behind the door.
Hands on the tools {at} | {P} works again. The market breathes out, and I am told that somebody {at} has kept the list of demands.

[uprising raid] Net raid harrow,pell 56 | Raid {at}
@onus bent > Society raid amarant
Inventory {at} | {Me} has cleared out some old stores. It went much faster than planned, because many volunteers came, at night, in masks.
Night shift {at} | {Me} had the stores moved to safety. To be exact, somebody did. They were very quick, and they did not wait for a tip.
{Me} gives to the poor | Food and fuel have changed hands {at}. It was not announced, and it was a little loud, but charity should not brag.
@onus
{Me} is robbed {at} | They came through the floor and left through the floor. The garrison says that it heard nothing. The stores say the same, they are empty.
Masks in the stores of {Me} | They knew the way, the hour and the code. {Me} is asking who could have told them. It has some forty thousand servants.
{Me} counts empty shelves | A raid {at}, and more legions would have stopped it, says our man on the spot. He also says that there is not enough soup for more legions.
@
Thieves in the tunnels of {P} | They took flour, fuel and medicine. They left a scythe on the wall. {D} calls them bandits. The neighbors call them something else.
Stores plundered {at} | The masks were gone in nine minutes. {D} has found one glove. It is a child's glove.
{P} wakes up with full shelves | Not in the shops. {D} is missing a good part of its stores {at}, and in the low quarters it smells of fresh bread.
Somebody knew the code | A raid {at}. {D} has questioned the guards, the guards of the guards, and the cook.
Masks at midnight | They came out of the pipes {at} and were back in the pipes before the bell. {D} has ordered larger locks and smaller pipes.
@space
A cargo goes missing {at} | It was there when the shift began. {D} has turned the docks upside down, which is easy up there, and found nothing.
@stolen > Net raid helm
We took back some flour | You grew it, you ground it and you carried it. {P} ate tonight. That is all that was stolen.

[uprising raid failed] Society raid harrow,amarant 40 | Raid beaten back {at}
@onus loved
{Me} is awake at night | Masks came for the stores {at} and met the garrison of {Me}. The stores are full, and so are the cells.
The guards of {Me} are the best | Ask the raiders {at}. They came through the pipes with empty bags, and they are now sitting in a cell with empty bags.
@onus
Not in this House | The garrison {at} heard them come. {Me} still has its stores, and somewhere in the tunnels somebody has lost a boot.
A short visit {at} | The masks came for the flour of {Me} and left with a limp. Two sacks are missing. They were full of sand, says the cook.
{Me} keeps its flour | The raiders {at} ran into a squad that could not sleep. Praise be to bad beds.
@
Raiders driven off {at} | {D} had left a lamp on. The masks turned around, and they left their bags. The bags were very neatly sewn.
The stores of {P} are safe | They came at night, and at night they went again. {D} thanks its garrison with a double ration from those same stores.
Bandits run from {P} | We say bandits. {D} says bandits. The pictures show a grandmother with a crowbar, and so there are no pictures.
Nine minutes {at} | That is how long the attack on the stores lasted. {D} has won. It has caught three masks, and under them three bakers.

[uprising massacre] Net massacre harrow,pell 86 | {P} is lost to the Rising
@onus bent > Society uprising amarant
{Me} moves out of {P} | The buildings {at} were old, and the view was no longer what it had been. The garrison has been given another task. All is well.
Gas leak {at} | {Me} has closed the province for the safety of all. The red flags mark the places where one should not smoke.
@onus
{Me} does not answer from {P} | The line is dead. The last thing we heard {at} was a door, then many feet, and then a song that nobody may sing.
{Me} has lost {P} | Not to a House. The gates {at} are open, and nobody with a golden Sigil has come out of them. We are told to call it a delay.
What happened {at}? | {Me} says nothing, and so we show you nothing. We only tell you that the Golds in the next province are packing.
@
A gas leak closes {P} | Please do not travel there. If you have family {at}, they are well. If you are with the Grays, please come to the desk.
{P} is closed for repairs | The Society has sent engineers. They have rifles, because the pipes {at} are very old.
No news from {P} | None is good news, says {D}. The holoCans {at} are still lit. Something else is on them, and we cannot turn it off.
Leaked: the gates of {P} | Eleven seconds of film. An open gate, a red flag, and people who walk upright. The Board says that these are actors.
Fever {at}, says the Board | Quarantine from today. Nobody comes in, nobody comes out. It is a strange fever. It can be heard singing at night.
A change of management {at} | {D} no longer rules there, for reasons of health. The new managers have not introduced themselves. They have no names, only numbers.
@space
Contact lost with {P} | A fault in the mast. {D} has sent a ship to look, and then a second ship to look for the first.
@throne
The capital is not safe | We were told to show you flowers. {P} belongs to the Rising. This is the last program from our studio there. Take the back stairs.
@stolen > Net uprising helm
{P} is free | They will say gas, or fever, or repairs. The gates {at} are open, and nobody digs for anybody else tonight. Come and see.

[uprising massacre failed] Society gallows amarant,harrow 60 | Uprising {at} put down
@onus loved
{Me} keeps {P} from harm | A few confused people had to be led home {at}. {Me} was firm, and fatherly, and will pay for the windows.
Peace has returned to {P} | It had hardly been away. {Me} thanks the garrison {at}, and the garrison thanks {Me}, and nobody else is available for comment.
@onus
Order {at} | It took {Me} one night. The square has been washed. There will be a list in the morning, and the schools will read it aloud.
{P} stays with {Me} | For some hours that was not certain. Then the guns came. {Me} has declared a day of thanks, and it is not a free day.
{Me} puts out a fire {at} | There is still some smoke. Whoever was out in the streets last night is asked to say so before a neighbor does.
@
{P} is calm | It was not calm yesterday, and we did not tell you. {D} has the square again. The ropes will be needed until the end of the week.
An uprising that never was | {D} had it under control {at} from the first shot to the last. There were no shots.
{D} thanks its garrison {at} | The medals are ready, and so are the shovels. Families of the missing should come to the back door.
The song stops {at} | It went on until about four in the morning, says our correspondent. Then {D} brought up the heavy guns.
A lesson {at} | Attendance was compulsory. {D} hopes that the children have understood it. They were very quiet, so it must be so.
@stolen > Net gallows helm
They hanged a song {at} | {D} has won against people with shovels. Learn the names, they will not read them to you. Learn the song too.

[rumor 1] Net refuge pell 40 | A whisper in the mines
@
A place without numbers? | A silly story goes around in the mines of Mars. A place where nobody asks for your number. We laughed. Then somebody asked where it was.
Nobody lives under Mars | The Board has checked, and the lists are complete. Whoever tells of people in empty tunnels should be sent to bed, or to the Board.
Fairy tales for miners | Once upon a time a few thousand people went down and forgot to come up. It is a children's story. It has spread among the grown men.

[rumor 2] Net refuge pell,table 48 | A town under Mars?
@
A town with lamps and a school | Under the rock, they say, and on no map. Our geologist calls it impossible. Our geologist did not come to work today.
Who is teaching down there? | There is said to be a school in the dark under Mars. What a sad idea, says our guest. She has asked for the address.
Lost: several villages | The Coppers of Mars have counted again and are still short. The people have not died, moved or paid. They have just gone down.

[rumor 3] Net refuge harrow,pell 58 | A city under Mars?
@
Empty beds in the mines | Whole townships on Mars are empty in the morning. The soup was still warm. The Board has forbidden the word city.
It is only an echo | Those who put an ear to the ground on Mars can hear bells, some claim. That is the pipes, says the Board. The pipes keep very good time.
Where do they all go? | A mine loses its people overnight, and then the next. The overseers have begun to lock the doors from the outside.

[rumor 4] Net refuge harrow,table 70 | Half a million under Mars
@
Half a million, says the rumor | More people than live in many a capital, in a city that nobody has seen. The Board denies it. The Board has doubled its guards.
The city that does not exist | It has streets, a market and no money, and it is under your feet. We deny it hourly, and every hour more people pack a bag.
Mars is hollow | A joke from the taverns. Nobody laughs at it any more. Whatever lives down there will not stay down for ever.

[base storm] Legions base harrow 84 | {A} storms a rebel base
@ours loved
{A} cuts off the head | The nest of the Rising {at} has been burned out, at night and by hand. Sleep well, dear citizens. Somebody has been awake for you.
@ours
{A} finds the door {at} | Bunks, radios and a press that was still warm. {Me} has burned it all. The people in the mines have heard of it, and they are not cheering.
@city
The lamps go out {at} | There was a city under the rock, and {A} went in with legions. They fought from street to street. We have been asked to cut the part with the school.
{A} takes a city off no map | It never existed, and now it is gone. The soldiers who came back up {at} did not want to talk to us.
@
{A} smokes out the Rising | A door behind a pump room {at}, and behind it the people who had never existed. They no longer do.
The nest is empty | {A} has stormed the base of the rebels {at}. The Society thanks them. The printing press will be shown in a museum.
@stolen > Net base helm
A door is not the house | {A} has burned one room {at}. We have others. You have seen how many people live behind walls.

[base bomb] Society base amarant,table 88 | One bomb on {P}
@ours bent
An accident {at} | {Me} regrets the damage. An old fuel store has exploded, deep down, where nobody was. Nobody at all. Please stop asking who.
@ours
{A} drops one bomb | It was enough. Under {P} there is a hole now, and no more rebels. {Me} will hear about this one for a long time.
@city
The ground sinks {at} | A light came down from orbit. {A} speaks of an accident. Our geologist speaks of whole families, and then our geologist is cut off.
{A} calls it an accident | Under {P} there was a city that did not exist. Where it did not exist there is now a crater, and nobody knows what to say.
@
One light from orbit | {A} has bombed the base of the Rising {at}. The generals call it clean. In the mines they have stopped singing, and that is not a good sign.
{A} ends it with a button | The Rising had a nest {at}, and now it has a crater. Every Red in the worlds knows the name of the House that did it.
@stolen > Net base helm
Remember who did it | {A} has dropped a bomb on people who were asleep. We shall say this name every day. {A}. {A}. {A}.

[base terms] Net refuge pell 60 | Nobody was there
@
An old pump room | Empty bunks, a swept floor and a cup that somebody had washed. {Me} was there and has seen nothing. We believe every word.
{Me} takes a walk below | At night, without guards and without a word about it. Somebody saw them come back, and they looked like people who had been told something true.
Moving day below | Many people carried many boxes, very quietly. {Me} asks us not to make anything of it. So we have made something small of it.

[base rise] Net uprising helm,harrow 98 | The hidden city rises {at}
@onus bent > Society uprising amarant
A mass outing {at} | A great many people have come up for some fresh air. {Me} has left them the province, so that they have room to stretch.
@
The gates open {at} | They come up into the light with their hands over their eyes, and there is no end to them. {P} belongs to the people under it now.
The city that did not exist | It exists. It came up {at} this morning, and there was no end to it. We have denied it for so long that we have forgotten how to say it.
Mars opens | They came out of the rock {at}, with lamps, children and rifles. The garrison counted them until noon. Then it stopped counting.

[base rise failed] Net uprising harrow 90 | The hidden city comes up {at}
@
A square full of people {at} | The hidden city came up into the light, and there were guns around the square. Most of them ran, all over Mars. They have seen the sky now.
They came up, and the guns were there | The garrison {at} held the square. A whole city is on the roads of Mars tonight, and everybody in it has a story.
The gates open, the guns speak | {P} did not fall. The city under it has come up and scattered. The Society thanks the garrison, and has begun to search every barn.

[mines plague] Net plague table,pell 78 | The fever {at} was a lie
@onus bent > Society plague amarant
{Me} has beaten the fever | A terrible illness {at}, and {Me} had the cure in time. Whoever says that it had the cure before the illness has a fever too.
Healthy again, thanks to {Me} | There was a fever {at}, there was a cure, and now somebody makes trouble because of the bill. How ungrateful, says the Board.
@onus
The fever of {Me} | There never was one. The people {at} dug for their medicine, and the medicine was sugar. Somebody has kept the bill.
{Me} sold hope by the spoon | It was sweet, and it was sugar. The miners {at} have paid for it with double shifts. They have begun to count them.
@
A fever that nobody had | {D} had promised a cure {at} to whoever met the quota. Now the papers are out. The illness was printed on the same machine.
Sugar for the sick | The miners {at} worked double shifts for a cure. {D} had bought it by the sack, in a bakery. A Yellow has talked.
The healthiest plague of all time | Nobody {at} was ill, and everybody took the cure. {D} calls it prevention. The miners call it something shorter.
Who invented the fever {at}? | {D} did, on a Tuesday, in an office with a fine view. We have the letter. It has a line for the profit.

[mines vipers] Net mine table,harrow 76 | The vipers {at} came in a crate
@onus bent > Society mine amarant
A box was opened by mistake | A crate for a zoo was sent {at}. {Me} is very sorry and has thanked the Helldivers, who are so good with animals.
{Me} is fond of animals | A crate was found {at}, with a seal on it. It was meant for a school, says {Me}. The school had no comment, and no idea.
@onus
{Me} sent the snakes | The nest {at} did not grow there. There is a crate, it has a seal, and the seal is that of {Me}.
Seal, crate, snakes | All three belong to {Me}. They were found {at}, in a tunnel full of people, who had been told to dig faster.
@
Who sends snakes to a mine? | {D} did. The crate was found {at}, with air holes and a delivery note. The note was signed twice.
A nest with an address | The pitvipers in the shafts {at} came by freight. {D} says that somebody has misread the label. It said vipers.
{D} calls it an accident | Forty vipers climbed into a crate {at}, closed the lid behind them and put a seal on it. So says {D}. We only read it out.
The crate from {D} | It came down the lift {at} at night. In the morning the shift was told that nature is dangerous. Nature has asked for a lawyer.

[mines gas] Net mine harrow,helm 84 | A township {at} is silent
@onus bent > Society mine amarant
New homes, new neighbors | Some families {at} have been moved to better quarters. {Me} asks everybody to be kind to the new ones, who have not heard anything either.
A question of ventilation | There was a fault {at}, says {Me}, and nobody is to blame. The new miners have been given the old lockers, and new names for them.
@onus
Who lives {at} now? | A whole township went to sleep, and strangers woke up in it. {Me} knows how that was done. Since today the rest of us know it too.
{Me} turned a valve | There is a paper, and it has a signature. A whole township {at} is on that paper as one line. We have read it four times.
@
Strangers in the beds {at} | The names on the doors are the old ones. The people behind them are not. {D} was asked where the others are, and it has hung up.
A township without echo | Somebody called down the shaft {at} and nobody called back. It is about gas, a door, and an order from {D}. We may not say more.
The lamps burn {at}, but for whom? | New people cook in the kitchens, and they have found drawings of children on the walls. {D} says that every family has moved. All of them, in one night.
A valve, a paper, a name | The valve is {at}, the paper is in our hands, and the name is {D}. My colleague wanted to say a joke here. He has gone home.
@stolen > Net mine helm
They were asleep | A township {at}. {D} turned a valve and rented out the rooms. You wanted to know why we steal your screens. This is why.

[crackdown] Society gallows harrow,amarant 30 | Crackdown {at}
@bent
Neighbors help neighbors {at} | Some people had lost their way, and the Grays of {Me} have shown it to them. Everybody {at} is grateful, and has signed.
{Me} visits its people {at} | At night, so as not to disturb them at work. Many came along to the station at once, some of them still in slippers.
A cleaner, kinder {P} | {Me} has looked for a few bad apples {at}, and has found the tree. Good citizens may now sleep with the door open.
{P} sleeps better tonight | {Me} has removed a few names from a list. There were flowers for the Grays {at}. They were in a vase that belonged to somebody else.
@
Early visitors {at} | The Grays of {Me} came at four in the morning, and they knew the numbers of the doors. Several of the cells are full now, and one of the cellars is empty.
{Me} cleans up {at} | Radios, leaflets and a press in a baker's oven. The rebels {at} have lost several cells. They have been given others.
A knock on the right doors | For once, says our correspondent, the informers {at} were sober. {Me} has made a good catch.
Boots on the stairs {at} | It went from floor to floor, and it was over before the first tram. {Me} speaks of a success. The tram was very quiet.
Fewer whispers {at} | {Me} has found some of the people who whispered. The rest have learned to do it without moving their lips.
An early shift for the Grays | Forty doors {at}, forty names, no mistakes. {Me} has asked us to mention the last part. We are mentioning it.
A press goes silent {at} | It stood behind the flour. {Me} has found it, and the baker, and the people who liked his bread a little too much.
{Me} finds what it looked for | Three rooms below a laundry {at}, with maps on the walls. The maps were quite good. {Me} will keep them.
Quiet streets {at} tonight | The Grays have gone home, and some of the neighbors have not. {Me} calls it a good day of work.

[crackdown failed] Society gallows table,harrow 36 | Crackdown {at} goes wrong
@bent
Safety drill {at} | The Grays of {Me} practiced opening doors. Some of the doors were real. {Me} will replace them, and thanks everybody for playing along.
An open day {at} | The Grays of {Me} wanted to meet the people. It was perhaps a little early in the morning. New doors are on the way.
{Me} asked, {P} answered | There are no rebels {at}. That is good news. It took a whole night and every cupboard to be quite sure of it.
@
{Me} knocks on the wrong doors | The Grays found grandmothers and laundry {at}. Now there are grandmothers with a grudge {at}, and somebody has to do the laundry.
Nobody was guilty {at} | At least not before the Grays came. {Me} has found almost no rebels, and has made some hundreds of them in one night.
How to make a rebel | Take a door, a boot, and a family at supper. {Me} has shown {at} how it is done. Our guests did not finish theirs.
The wrong address | {Me} searched half of {P} and found a stolen ham. The ham has been hanged, says a joke {at}. The joke is being looked for.

[parley failed] Society senate table 30 | No terms with {P}
@
{Me} talks to a wall | There are no rebels {at}, and they have said no. {Me} had offered terms, and somebody behind the gate read them aloud, with a funny voice.
{P} does not believe {Me} | The offer was written on very good paper. It came back as a paper bird. It flew quite well, our crew says.
A letter comes back from {P} | Unopened, says {Me}. Opened, says the seal. The people behind the gates have heard promises before, and they have kept them all in a box.
Nobody came to the table | {Me} had set it, with bread and a white cloth. {P} looked down from the wall for an hour. Somebody waved, not very nicely.

[cruelty plague] Society plague amarant 20 | Fever {at}
@
A fever {at} | {Me} has the cure, and gives it to every clan that meets its quota. So health and hard work belong together, as they always have.
The pills are red this year | {Me} has sent them to {P}, where a fever goes around. One for each full load. So everybody knows what the drill is for.
Medicine is on the way to {P} | A nasty illness is about. The best way not to think of it is to dig. {Me} has sent posters, with a smiling Yellow on them.

[cruelty vipers] Society mine amarant 20 | Snakes {at}
@
Pitvipers {at} | Nature is full of surprises. {Me} asks the miners to keep moving, because a nest never bites those who are quick.
{P} gets faster | There is a nest behind the men and a seam in front of them. {Me} is delighted with the numbers, and wishes everybody warm boots.
How to live with a viper | Our nature program goes to {P}, where one has just moved in, with all of its family. The Helldivers say hello. They say it quickly.

[cruelty gas] Society mine amarant 22 | Quiet {at}
@
A township moves {at} | The families have been given a new home, very suddenly. New miners have taken over their tools. {Me} wishes everybody a good night.
Nobody complains {at} | One township has become very quiet, and the next shift is already there. {Me} calls it a smooth change.
New faces {at} | {Me} has found fresh workers for an old township. They have asked whose shoes these are. They have been asked not to ask.

[cruelty over] Society mine lorne 14 | The mines {at} as usual
@
{P} digs as always | The figures {at} are back to what they were. {Me} thanks everybody for a very good season, and for keeping it to themselves.
A record comes to an end | {P} dug more than ever, and now it digs like before. Nobody knows how it was done. {Me} has not asked us to find out.

[listen] Net refuge pell 34 | Somebody is listening
@
{Me} hears the grass grow | A House with good ears needs no loud voice. We hear that {Me} has begun to hear rather a lot.
A door that stayed shut | It is said that somebody stood in front of it for a long time. Then they went away on their toes. {Me} has bought soft shoes.

[empty base] Net refuge pell 30 | An empty cave
@
Somebody was here | Cold ashes, a comb, a chalk mark at the height of a child. The people of {Me} came with lamps, and they came too late.
Nothing under the rock | {Me} went to a place that is on no map and found that nobody was in it. That is what the map had said.
""";
}
