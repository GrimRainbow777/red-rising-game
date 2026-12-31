namespace RedRising.Rules;

public static partial class Broadcast
{
    /// <summary>
    /// What only the House itself has heard. The HC does not know the secret, but it always has a story that lies right beside it. {Me} is the House of the player.
    /// The last sections serve matches that began before there was an HC.
    /// </summary>
    const string Home = """
[informants] Society place amarant,pell 16 | Open ears {at}
@
Good neighbors {at} | Our series on virtue visits {P}, where a kind ear is never far away. Everybody we met was eager to talk, and some began before we asked.
{P} has nothing to hide | Children, bakers, barbers, everybody {at} has a story, and somebody writes all of them down. Isn't it nice to be heard?
A new barber {at} | He cuts badly and listens well. In a week he has won the hearts {at}, and nobody can say who sent him.
Tea with strangers {at} | It has never been easier to make friends {at}. They pay for the tea, they ask about the family, and they have such good pencils.
The friendliest corner of {W} | It is somewhere {at}, our viewers say. People greet you by your name there, also when you have not told them.
{P} loves to talk | Our street reporter needed only one question. The answers fill three notebooks, and not one of the notebooks is ours.
Who is listening {at}? | Everyone, dear citizens, and that is the beauty of it. A society is a family, and families have thin walls.
Lost and found {at} | A notebook with nine hundred names was handed in. The owner came at once. He thanked everybody by name.
A course in listening {at} | Free of charge, every evening. The best students are given a small lamp and a window with a view of the neighbors.
New friends for everybody {at} | They have time, they have questions, and they never talk about themselves. Where were such people all our lives?
Fresh paint {at} | The walls have been done with great care, and from the inside. If you hear a cough behind the wardrobe, offer it some tea.
{P} writes letters | There is no name below them, and they are very well informed. The office that receives them has asked for a second box.

[envoys] Circuit place pell 20 | Visitors {at}
@
Who is courting {P}? | A strange airCar in the yard, and a wine that {Me} did not send. {P} has another admirer, my dears, and it is a serious one.
{P} has other friends too | They came in the evening, with flowers. {Me} may want to look at its calendar, and then at its purse.
Gifts for House and garden {at} | The family that holds {P} has a new fountain. Nobody will tell us who paid for it. It was not {Me}.
Two suitors for {P} | It is like in the opera. One sings below the window, and the other has already come up the stairs. {Me} is the one below the window.
A stranger at the table {at} | Good manners, good shoes and no name. {Me} was mentioned once during supper, we hear, and there was a short silence.

[appoint] Society ceremony pell 30 | {who} takes office
@imperator
{who} gets the fleet | The new Imperator of {Me} is {Who}. The uniform fits, the captains have saluted, and the old hands say that they will see.
The legions have a new voice | It is that of {Who}, and it carries. {Me} has a new Imperator, and the parade ground has already been measured twice.
A new hand on the sword | {Who} is Imperator of {Me} from today. The first order was about boots. The Grays think that this is a good sign.
@politico
{who} gets the keys | {Who} is the new Politico of {Me}. All the locks have been changed, and so have a few opinions.
{who} knows, or soon will | {Me} has a new Politico. Since this morning everybody who meets {Who} remembers something nice to say.
A new voice behind the chair | It belongs to {Who}, and it is a quiet one. {Me} has a new Politico, and suddenly everybody has the better manners.
@heir
{who} gets the front seat | {Who} is the new Heir of {Me}. We have seen the first portrait. The razor is real, and so is the smile, nearly.
Who comes after us? | {Who} does, says {Me}, and has presented the new Heir on the balcony. The crowd clapped. The other relatives clapped too, more slowly.
A new face for {Me} | {Who} will smile, dance and fight for the House from now on. The tailors have been up since dawn.
@
New chairs at {Me} | {Who} has moved up. The doors were closed, but the furniture could be heard, and so could one of the voices.
{who} moves up | A new office, a new desk, a new view. {Me} has decided, and the pictures in the corridor have been hung in a new order.
@whom
{who} in, {whom} out | One got the chair and the other one got a handshake. {Me} calls it a fresh start. {Whom} did not call it anything.
Musical chairs at {Me} | When it stopped, {Who} was sitting well. {Whom} is still looking for a place, with great dignity.

[appoint failed] Society ceremony pell 20 | {who} has to wait
@
No chair for {who} | The office is not free. {Whom} is far away and still holds it. {Who} has been seen in the corridor, measuring the window.
{who} waits outside | Somebody forgot that {Whom} still has the title. It is a small mistake, and it was made in front of the whole staff.

[refund] Society senate amarant 12 | Orders called back
@
An order comes back | It left the hall in the morning and was home by noon. {Me} has put the money back into the drawer. Nobody has lost anything but time.
Nothing happened today | {Me} had plans, and the plans were overtaken. The network has a very nice picture of a messenger who is standing still.
Too late by an hour | {Me} is not the first House that this has happened to. The messenger was fast. The world was faster.
The letter is returned | It was well written, and it no longer mattered. {Me} has kept the stamp, and the treasurer has kept the money.
{Me} changes its mind | It was changed by events, to be exact. All payments have been returned, and the Coppers have closed the file with a sigh.
A plan for the archive | It was a good one. {Me} may use it another time. The cost has been paid back in full, minus a cup of tea.
Somebody was faster | {Me} had given the order and paid for it. Then the reason for it was gone. So is the order, and the money is back.

[bribe] Circuit bribe pell 26 | A gift for {who}
@
A new villa for a modest salary | {Who} serves {D}, and lives rather well. We do not ask how. We only admire the fountain, and so does {Me}.
{who} has good taste | New gloves, new paintings and a horse with papers. The salary at {D} cannot be that good, my dears. Somebody has a generous friend.
Somebody loves {who} | A box with a ribbon has come to the house of {Who}. There was no card. {D} has not been told, and I would not dream of telling.
{who} plays cards, and wins | Every evening, against the same stranger. How nice for {Who}, who does not even know the rules.

[bribe failed] Society bribe table,pell 44 | {Me} is caught with a purse
@bent
A generous House is misunderstood | {Me} wished to give {Who} a present, out of pure kindness. That {D} calls the guards over it says a great deal about {D}.
@
The hand in the wrong pocket | It was the hand of {Me}, and the pocket of {Who}. {D} has a just cause for war, and we have the whole scene from two sides.
{Me} pays, and is seen | {Who} took the purse. Then the lamp went on. {D} thanks the person at the switch, and speaks of a just cause.
How not to buy a person | Never in a restaurant, says our guest. {Me} did it in a restaurant. {Who} has kept the money and {D} has kept the receipt.

[bribed] Circuit bribe pell 32 | Somebody has been good to {who}
@
{who} has a new watch | {Who} of {Me} says that it was in the family. The family has never owned a watch. Somebody is spending money in this house, and we do not know who.
Who paid for the dinner? | {Who} dined well last night, and somebody else took the bill. {Me} may want to ask, with a friendly face, and soon.
A smile too many | {Who} smiles a good deal these days, but no longer at {Me}. I say nothing, my dears. I only notice where the eyes go.
Flowers for {who} | They arrive every morning, and nobody knows from whom. {Me} has begun to look at the flowers very closely.

[bribed failed] Society bribe table,pell 46 | {A} caught with a purse
@bent
{Who} cannot be bought | {A} tried, with a purse the size of a cushion. {Who} looked at it as one looks at a fly. Now {Me} has a just cause, and clean hands.
@
{A} is caught at the back door | It had a purse for {Who} with it. {Me} has a just cause for war, and a very pretty purse.
A price for {who} | {A} had written it down, and somebody found the note. It gives {Me} a just cause, and {Who} a sleepless night. It was not a high price.
Gold in a cake for {who} | The cook of {Me} cut it. {A} says that it knows nothing about baking. The Whites have been shown the cake.

[challenge] Circuit circuit flamma 30 | A glove for {d}
@
{Me} throws a glove! | White silk, my darlings, and it hit the marble like a drum. {D} has one night to think it over. I have one night to find a cape.
The glove is on its way | From {Me}, for {D}, with a card. There are only two answers, and one of them will ruin somebody's season.
Will {D} bend down? | {Me} has challenged them. The marble is being washed, the White has been sent for, and I have not slept, and I do not mean to.
Mark the evening, darlings | {Me} has asked {D} for a dance, and I do not mean a waltz. I shall be in the first row, where one gets wet.

[truce sent] Society treaty table,amarant 28 | A letter for {d}
@
{Me} holds out a hand | It is meant for {D}, and there is a pen in it. By tomorrow we shall know whether anybody takes it.
The envoy has arrived | {D} has given him a chair, a glass of water and no answer. {Me} will have to wait until tomorrow.
One night to think | {D} has the offer of {Me} on the table. The lamps are still on, and somebody is walking up and down.
The good pen is out | {Me} has asked {D} for a truce. The ink is fresh, the table is long, and the guns have not been told.
A long letter to {d} | {Me} has written it by hand. It says truce four times and please only once. The answer is expected tomorrow.

[truce void] Society treaty table 26 | No truce with {d}
@
The pens stay dry | {Me} and {D} had nearly agreed. Then the word throne was said, and somebody screwed the cap back on the ink.
No truce while a crown is open | A claim makes every promise worthless. {Me} and {D} have gone home, each by its own door.
{Me} and {D} fight on | They were only one signature apart. A claim came in between, and a claim is wider than any table.

[truce refused] Society treaty amarant 30 | {D} wants no truce
@bent
{D} is afraid of peace | {Me} held out a hand, before all the worlds. {D} did not take it. Remember that, dear citizens, when the shelters open.
@
{D} says no | {Me} had offered a truce. The answer was short, and it had been written before the question arrived.
The hand of {Me} is still out | {D} has looked at it and gone on eating. The war goes on, and so does the dinner.
No peace with {d} | {Me} asked, and it must have cost something to ask. {D} has let everybody know what it cost.
{D} prefers the war | It is going so well, they say. {Me} has taken back its letter, its envoy and the good pen.

[truce over] Society treaty amarant 34 | The truce with {d} is over
@
The paper has run out | {Me} and {D} were bound by a truce, and since midnight they are bound by nothing. They still greet each other. It takes some effort.
Friends until midnight | That is how it was agreed. {Me} and {D} may dislike each other again, and both have begun with great care.
An uneasy peace with {d} | No truce, no war, and a great many people on the balconies with telescopes. {Me} says that this is quite normal.
The calendar says so | The truce between {Me} and {D} ended today. No shot was fired. Somebody dropped a tray, and forty people lay down on the floor.

[feud] Circuit duel pell,flamma 56 | Blood between {a} and {d}
@ours
{A} has a feud with {D} | It has been sworn, my dears, in black gloves and before witnesses. The seating plans for the whole season will have to be written again.
Not in the same room, please | {Me} and {D} have come so far that hosts now ask who will be there first. One of them has already ordered higher walls between two tables.
@onus
{Me} has a feud with {A} | One thing too many has happened between them. The tailors sell black, the fencing masters are booked until winter, and the old ladies are delighted.
{a} and {me} count their dead | And each has found the number too high to stop. From tonight on, it is called a feud. It has its own etiquette, and it is very strict.
@
{A} and {D} have a feud | Nobody can say any more who began it, and everybody can say who will end it: whoever has a grandchild left. The Circuit has sold out for the season.
Black gloves for {A} | And black gloves for {D}. It is a proper feud now, my darlings. You may ask how it began, but please do not ask at dinner.
Blood calls for blood | It has called at the gates of {A} and at the gates of {D}, and both have asked it in. Our tip for hosts: use two staircases.
Two Houses and one long memory | {A} and {D} no longer send each other letters. They send each other lists. Weddings will be small for the next few years.

[feud over] Circuit treaty pell,flamma 40 | {a} and {d} bury a feud
@ours
{Me} takes off the black gloves | The feud with {D} is over. Nobody has forgiven anybody, my dears. They have only run out of breath, and it looks very much like peace.
@onus
{Me} has one feud less | {A} has let it rest, and so has {Me}. The fencing masters are inconsolable, and the hosts have wept for joy.
@
A feud goes to sleep | {A} and {D} have stopped counting. An old White has closed a book, and has put it on a shelf where one can still reach it.
Two staircases, one party | For the first time {A} and {D} came to the same evening. They stood at the two ends of the hall, and not one glass was broken.
{A} and {D} are bored | Of each other, that is, and of the feud. It is a great loss for the Circuit, and a great relief for the young ones of both families.

[blood paid] Society senate_1 amarant 38 | {A} pays for blood
@
Silver at the gate | It came from {A}, with a White in front of it. {Me} has counted it twice, not because of the sum, but because nobody could believe it.
{A} pays its debt | {Me} had stopped waiting for it. Golds do not take payment for their dead. There was a cart, dear citizens, and a long silence, and then they took it.
A cart from {A} | {Me} had the guns ready, and then somebody saw what was in it. The price of blood has been paid. The dead remain dead, and the children may go out again.

[turned back] Legions legions harrow 22 | Legions turn around at {P}
@
Wrong war, says {Me} | The column had almost reached {P}. Then somebody noticed that {D} is not an enemy, at least not today. The soldiers were told on the road.
A long walk for nothing | To {P} and back. The Grays of {Me} have sore feet and no enemy. {D} watched from the wall, and waved.
Nobody shoots {at} | {Me} came with legions and found the banner of {D}. There is no war between them. There was some coughing, and then everybody turned around.

[setbacks] Society senate table 24 | What it cost {Me}
@bent
{Me} has never stood taller | Some things were misplaced this turn, among them a few of the usual friends. Our guests agree that it makes a House look slimmer.
A season of quiet growth | {Me} has grown inwards. That is the harder way, our experts say, and only great Houses are capable of it.
{Me} thanks its critics | There were four of them. There are fewer now, and they have become very fair.
@loved
Who has not lost a glove? | {Me} has mislaid a little of this and that. The people do not mind. They have been asked, and they had been told what they would be asked.
A small cloud over {Me} | It is only passing, says the weather office, and the weather office admires {Me} very much. By tomorrow it will not have been there.
Even the best have such days | {Me} has had one. Nobody who has seen that House smile will hold it against them. We do not, and we have been asked twice.
@
A hard turn for {Me} | It began badly, and then it went on. In the streets people have stopped lowering their voices when they say the name.
{Me} is weighed again | The Senate has new scales for old names. Tonight that of {Me} went up on its side, and that is not the good direction.
Who is still afraid of {Me}? | Our guests have asked around. The number is smaller than last turn, and two of those asked were laughing.
The whisper gets louder | {Me} has lost something this turn that cannot be bought back at the market. It can be bought back in other places, says our Silver guest.
{Me} counts the damage | It has asked for one more candle, and for the good abacus. Our guests have kindly offered to help with the sum.
A name loses its shine | People still bow to {Me}. They no longer bow quite as deep, says our dancing master, and it is a matter of two fingers.

[unpaid] Legions legions harrow 40 | No pay for the legions
@bent
{Me} asks its Grays for patience | Money is not everything. The soldiers of {Me} understand that. They have said so in a letter which somebody has written for them.
@
The pay chest is empty | I have stood in that line. You hold out your hand, and somebody puts an excuse in it. The Grays of {Me} will remember the voice.
No pay, no song | They still march for {Me}. They no longer sing while they do it, and an officer should know what that means.
Soup without meat | That is how it begins. {Me} has not paid its legions, and in the barracks they are doing sums on the wall.
Somebody goes home without leave | The Grays of {Me} have not been paid. Boots are being sold at the market, and some of them are still warm.

[toll] Society market lorne 18 | Good business in the Belt
@
The Belt pays {Me} | It pays {N} credits for a warm berth and a cup of something. {Me} has a station where there is nothing else, and that is the whole secret of trade.
Everybody has to stop somewhere | And {Me} owns the somewhere. The toll in the Belt came to {N} credits. The captains call it a robbery with heating.
{Me} sells a parking space | In the middle of nowhere, for {N} credits. My colleagues are in tears. They wish they had thought of it.
Rocks that pay rent | The station of {Me} in the Belt has earned {N} credits, from ships that would rather have paid nothing and could not.

[belt] Legions docks lorne 24 | Rest in the Belt
@
Lamps on in the Belt | The ships of {Me} may stop there again. The way to the Rim has become half as long, or at least half as thirsty.
Hot soup at the halfway mark | The stations of the Belt are open to {Me}. The captains have sent thanks, and the cooks have sent for more pots.

[belt failed] Legions docks lorne,harrow 34 | No rest in the Belt
@
Nowhere to stop | Both stations of the Belt have turned off their lamps for {Me}. From Mars to Jupiter it is dark now, and everybody needs twice the fuel.
The long way has become longer | No berth, no tank, no soup. {Me} is not wanted in the Belt. The captains have begun to hoard candles.

[city waits] Society triumph pell,amarant 48 | {P} waits for its victor
@
Red petals are sold out {at} | {P} has fallen, and custom allows the victor a Triumph. Will {Me} ride? The horses are white and the florists are rich.
Four horses for {Me} | They are being washed {at}. A Triumph would be allowed, and everybody has already bought a hat for it. It would be a shame about the hats.
A chariot stands {at} | It has been polished, and it is empty. {Me} has until turn {N}. After that, laurel is just a salad.

[screens end buy] Society address amarant 20 | The channels are free again
@
Our contract has ended | This channel thanks {Me} for a wonderful time. From tomorrow on we shall say what we think again. First we have to find out what that is.
The curtains come down | The new furniture in our studio has been collected. We had loved {Me} so much, and so punctually.
A different smile from tomorrow | {Me} no longer pays for ours. We have another one, it is smaller, and it is our own.

[screens end black] Society address amarant 24 | The screens are lit again
@
Was something wrong? | The holoCans in the lands of {Me} are lit again. They have never been dark. If you remember it differently, please lie down for a while.
Good evening, everybody | We were always here, and you were always watching. {Me} wishes you a pleasant evening. The weather was fine last week.
Light on every wall | All the holoCans are running again. In some homes people had begun to talk to each other, and {Me} hopes that it will pass.

[nothing bent] Society address table 12 | Nothing to improve
@
A House without a story | The writers of {Me} sat ready with sharp pencils, and there was nothing to correct. They have been given the afternoon off.
The truth will do | That is rare. {Me} has looked at its turn and left it as it was. Our guests have asked for a copy of it.

[dock toll] Society docks lorne 34 | Toll for {Me} at Phobos
@
{A} sends {Me} a bill | It is for the docks of Phobos, and it comes every turn from now on. I have checked it. The sum is right, and that is the sad part.
Every crate costs extra | {Me} trades on Mars, and so it pays {A} at Phobos. The apples will tell you about it tomorrow.

[guard waits] Society praetorians amarant,pell 58 | The Guard is restless
@onus
A slow salute | The Praetorians greeted {Me} this morning a little later than usual. It was half a breath. Our expert for such things has packed a bag.
Purple cloaks, cold eyes | They still stand in front of the doors of {Me}. But they stand as if they were listening for somebody on the stairs, and it might be {A}.
@
A question from the Guard | A captain of the Praetorians has asked {Me} about the curtains in the Citadel. One does not ask such a thing without a reason.
Somebody counts the stairs | It is a captain of the Praetorians, and he has been very friendly to {Me}. The doors of the Citadel open to the inside, he said.

[guest refused] Society guest pell 30 | {D} sends a guest back
@
The trunk comes home | {Me} had offered {D} a guest and a peace. Only the guest has come back, with a cold and without a peace.
No room at {D} | A guest of {Me} stood in front of the door, in the rain, with a good name and a small bag. The door opened, and closed.
{D} needs no guest | It has said so, and it has shut the gate. {Me} had already packed the best suit, and a gift, and a farewell speech.

[guest leaves] Society guest pell 32 | {who} comes home
@ours
{who} is home again | {Who} was the guest of {D} for a long time. The bed is as it was. {Me} has noticed that the accent is not.
@
{who} unpacks | {D} has let its guest go, and {Me} has {Who} back. There will be a dinner, and somebody will ask, and {Who} will say that it was very nice.

[guest leaves failed] Society guest pell 28 | {who} says goodbye
@
The guest room is empty | {Who} has left the house of {Me}, with thanks and without tears. Everybody was very correct. The cat is the only one who looks for {who}.
{who} returns the key | {Who} came to {Me} as a guest and goes as one. The servants have aired the room, and have found out how many letters fit under a mattress.

[war band] Legions legions harrow 34 | Obsidians for {Me}
@free
They come by choice | Another war band has come down from the ice to {Me}. I asked one of them why. He looked at me for a long time and said that nobody had ever asked.
@
Giants for {Me} | Another band has come down from the ice. The barracks have raised the doors, and my colleagues have stopped making jokes.
{Me} is building bigger beds | The Obsidians are here. They kneel when they see gold, and then I can look them in the eye.
The ice sends its children | They have never seen a city. They have been given a flag of {Me}, an axe, and a wide space on the parade ground.

[crew gone] Legions ships harrow 30 | A captured ship flies home
@
One ship less for {Me} | It was a captured one. The Blues put out its lights and flew home. They left a note with the exact weight of the ship.
Somebody took the flagpole too | A captured ship has left {Me} in the night. The crew had never unpacked, I am told. That is the sort of thing one should look into.

[lancer gone] Circuit throne pell 30 | {who} has left
@
{who} was tired of waiting | {Who} stood behind a chair at {Me} for a long time. This morning the coat was gone, and so was {who}. The chair has not noticed.
An empty room at {Me} | The bed was made, the oath lay on the pillow, and the window was open. {Who} wanted an office. Now somebody else will have an idea.

[own] Society senate amarant 20 | A word from {Me}
@
A note from {Me} | It was read aloud in the great hall. Not everybody clapped, and those who did not are being asked about their hands.

[old info] Society address amarant 14 | A quiet word {at}
@
From our archive | The picture is old and the sound is worse. Our Greens have found the program again, and nobody knows any more who had asked for it.
Notes from the desk | It was a small matter, and it was filed as one. We mention it because somebody has begun to look for the file.

[old good] Society ceremony amarant 24 | Good news for {Me}
@
{Me} may smile | A good turn for a good House. The pictures have been lost, and so we have to ask you to imagine the flowers.
A bright day for {Me} | The recording has a scratch, but the smile can still be made out. We found it charming then, and we find it charming now.

[old bad] Society senate table 24 | Bad news for {Me}
@
{Me} looks away | The pictures are old and nobody likes to see them again. Our guests did, twice, with cake.
A chapter that {Me} skips | It was not a good turn. Somebody has cut the program, very badly, and we can still see the edge.

[old war] Legions legions harrow 40 | News of the war
@
From the front | Mud, noise, and a plan that somebody had left in the other coat. This report comes from our archive. The boots are out of fashion, the mud is not.
War diary, page torn out | I was there. I have told it so often that I no longer know which half is true. The other half was cut by the network.

[old rising] Net uprising harrow 44 | Trouble below
@
A recording without a label | Somebody has put it into our archive, among the cooking programs. One can see lamps, many people, and then a hand in front of the lens.
We never showed this | It was forbidden at the time, and it still is. Please forget it again when it is over.

[old politics] Society senate amarant 40 | News from the great halls
@
Heard in the corridor | The program is an old one. The people in it still greeted each other then. Look at the hands, says our expert, and not at the smiles.
Minutes of a long day | The Senate sat, the Houses stood, and somebody lay down. What was decided can be read below by those who can read it.
""";
}
