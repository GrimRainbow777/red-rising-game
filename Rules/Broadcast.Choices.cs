namespace RedRising.Rules;

public static partial class Broadcast
{
    /// <summary>What the HC makes of the moments in which the player had to choose: see Events. The words first, second and third stand for the answers.</summary>
    const string Choices = """
[choice collapse] Society mine amarant,pell 36 | The ninth level
@first
Forty men and one good House | Forty miners were lost, and {Me} dug them out again. One of them asked what day it was, and then went looking for his drill.
{Me} digs for its people | It took a week, it cost a fortune in helium-3, and forty women have stopped wearing black. There was singing. We are allowed to say so.
@second
A tunnel is closed for ever | A gas pocket, a bad day. {Me} has sealed the ninth level, for the safety of all. We send our thoughts to the forty families, and a form.
Quota met in spite of all | There was some trouble at the ninth level. {Me} did not lose one hour. The names will be put on a plate, and the plate will be put somewhere.

[choice song] Net mine pell,harrow 40 | A song in the mine
@first
Nobody sang anything | A young Red was heard. {Me} has decided that it was the wind. The wind has a good voice, say those who stood nearby.
A song goes missing | Somebody sang it, thousands heard it, and {Me} has forgotten it by order. The old Golds have not forgotten it. They want to know what is next.
@second > Society gallows amarant
The law is the law | There was a song {on}, and then there was a rope. {Me} has acted as the law demands. The rest of the program is a concert.
A lesson in good taste | Some songs are not for everyone. {Me} has explained this to a young miner, in front of the whole shift. Nobody has hummed since.

[choice ledger] Society market lorne 28 | Two sets of books
@first
A family pays, and smiles | A Silver House had made a mistake, for some years, in its own favor. {Me} has accepted a settlement. The Coppers have accepted a headache.
Everybody can forget a zero | A banking family forgot several. {Me} has been paid, and the matter is closed. I knew the bank, a lovely lobby.
@second
{Me} reads the small print | A banking family goes before the Whites. The Coppers brought the evidence in a cart. My colleagues are tidying their desks, all of them.
Coppers bite | They had both sets of books, and {Me} has let them off the leash. In the Silver quarter tonight one hears the sound of paper being burned.

[choice captain] Legions docks harrow 32 | The captain who said no
@first
A medal for not shooting | A Blue refused to fire on a crowded dock, and {Me} has honored it. The Grays ask what they get for the days when they did shoot.
{Me} rewards a quiet gun | The captain said no, the dock is still there, and so are the smugglers. I would have fired. I have been thinking about that all evening.
@second
One stripe less | A captain of {Me} did not carry out an order. The dock is standing, the rank is gone. The other Blues have said nothing, on all channels.
Orders are orders | A Blue had thought about one. {Me} does not pay its captains to think. The dockers have collected money for the captain.

[choice barracks] Legions legions harrow 30 | Empty mess halls
@first
The pay is here | A centurion asked {Me} where the money was, and {Me} went and looked. It was found, counted and handed out. I have rarely seen such polite people.
{Me} pays every one of them | One month late, with a handshake. Tonight there is meat in the soup of three barracks, and songs that we cannot broadcast.
@second
{Me} speaks of honor | The Grays had asked for money. They have been reminded of their oath, which is free of charge. They saluted. It took them a moment.
An oath is not a coin | So the centurion was told, and so the centurion told the barracks. I have heard silence like that before. It was in front of a battle.

[choice gala] Circuit gala pell,flamma 40 | An invitation to a gala
@first
Did you see {Me}?! | The dress! The entrance! The bill! {Me} came to the gala in full splendor, my dears, and for one minute nobody was plotting.
{Me} steals the evening | Forty candelabra, one staircase, and {Me} at the top of it. Two Houses have fired their tailors. The knives stayed under the napkins.
@second
An empty chair at the gala | It had the name of {Me} on it. The House was with its soldiers instead, one hears, and ate from a tin. The old families ate the gossip.
{Me} prefers mud | The music played, the pearls gleamed, and {Me} was in a barracks. The Grays are said to be touched. The orchestra was not.

[choice heirloom] Circuit gala pell 26 | A quarrel over a chair
@first
Two families, one chair | {Me} gave it to the older one. The younger one has gone home and is counting its ancestors again.
Age before money | At the table of {Me} the seat on the right belongs to the old blood. The new money is standing at the window, looking at the view it paid for.
@second > Circuit circuit flamma
They fought for a chair! | {Me} let them settle it with razors, my darlings, before the soup. What a host! The chair is a little scratched and I have made an offer for it.
The duel for the right hand | Two bannermen, one seat, no patience. {Me} raised a glass and said begin. I have never been so glad of an invitation.

[choice pirate] Net pirate pell,harrow 42 | Who digs, and who eats?
@first > Society relief amarant
{Me} answers with bread | Somebody asked a question on every screen. {Me} has not answered it, but there was bread at every corner. One forgets a lot when one chews.
Free bread, no reason at all | {Me} just felt like it. And please stop asking about the eleven seconds that nobody saw.
@second
A hunt for a voice | Eleven seconds on all channels, and now {Me} wants to know whose breath that was. The Greens have been asked to stay after work.
Doors open, sets are checked | {Me} is looking for a transmitter. It is small, it fits into a loaf of bread. So all the bread is being cut open first.
@third
It was only a disturbance | For eleven seconds there was nothing on your screen. {Me} has nothing to say about nothing. And here is the weather.
Did you hear that? | No. {Me} did not hear it either. If the question keeps you awake, please drink something warm.

[choice quarterly] Society senate amarant,lorne 28 | Luna wants more
@first
{Me} pays Luna in full | The old fleets must burn, and {Me} feeds the fire. Luna has sent a receipt with three seals and a very small thank you.
A model House | {Me} has filled the tanks of Luna, on the day and to the drop. The Senate has mentioned it, in passing, with approval.
@second
{Me} writes a letter to Luna | It is a beautiful letter, and there is no helium-3 in it. The Coppers wrote it. They have been waiting for years to be allowed to.
The tanks of Luna stay thirsty | {Me} regrets, explains and does not deliver. On Luna somebody has taken out a list and sharpened a pencil.

[choice ambition] Circuit bribe pell 24 | A private word
@first
Somebody at {Me} has new boots | And a new horse, and a lighter step. We do not know who had asked for what. We only know who has paid.
{Me} knows how to give | There was a talk behind a closed door. It ended with a handshake and a rather long number.
@second
Voices behind a door | Somebody at {Me} was reminded whom they serve. One could hear it in the garden. The roses have not opened today.
A talk that nobody enjoyed | It was about loyalty, and {Me} did most of the talking. The other person listened, and smiled, and closed the door very softly.

[choice dockstrike] Society docks lorne,harrow 32 | The docks go quiet
@first
Bread at last year's price | {Me} has given in, and the cranes are moving. My friends with the cargo are beside themselves. The dockers are beside the soup.
The crates are moving again | {Me} asked what the dockers wanted, and it was bread. My colleagues had suspected something much more expensive.
@second
The Grays open the docks | {Me} sent a few squads, and suddenly everybody could lift again. The scythe on the big crane has been painted over, not very well.
Good morning at the docks | It was announced through loudspeakers, and with sticks. {Me} has saved the cargo. Somebody has washed the pier.

[choice deserter] Net refuge harrow 28 | A name for a life
@first
A family has moved away | Nobody knows where to. A courier has talked, {Me} has listened, and a small house somewhere has new curtains.
{Me} buys a map without paper | It was in the head of a frightened courier. {Me} has kept its word, and that is the only surprising part of the story.
@second > Society gallows amarant
{Me} does not bargain | A rebel offered names for a life. {Me} has kept its principles, and the rebel has kept the names.
No deals with bandits | {Me} was offered a bargain and has shown it the door. The door leads to a yard. That is all we know about the yard.

[choice laurel] Society mine amarant 28 | The Laurel is weighed
@first
A new clan wins the Laurel | For the first time that anybody can remember. {Me} has read out the name, and for a moment nobody clapped, out of pure surprise.
{Me} trusts the scales | The Laurel goes to those who dug the most. The usual winners have asked for a recount, and they are getting one.
@second
The same clan wins again! | What a team. {Me} congratulates them. The others have clapped, slowly, in time, with their eyes on the scales.
No surprises at the Laurel | The feast goes where it always goes. {Me} thanks all the other clans for taking part, and asks them to leave their own scales at home.

[choice pitvipers] Society mine amarant,harrow 28 | A nest in the new tunnel
@first
Smoke in the tunnel | {Me} had a nest of pitvipers cleared before anybody had to go in. The Helldivers were a little offended, and very much alive.
First the snakes, then the drills | {Me} has lost a day and no miners. Our expert calls it bad arithmetic. The miners cannot do arithmetic, and are singing.
@second
Helldivers fear nothing | There are snakes in the new tunnel, and the drills keep turning. {Me} salutes the brave. It salutes them from quite far up.
Record load, a few bites | {Me} has more helium-3 than planned, and a few names fewer than before. The vipers are doing well too.

[choice carver] Net guest pell 28 | The carver downstairs
@first
A studio closes overnight | A Violet has gone on a journey, and the knives are gone too. The Board came at dawn and found the lamps still warm. {Me} knows nothing, very politely.
The artist has left no address | There was a cellar, a chair and a good light. The Board would like to talk to somebody. {Me} has asked the Board to try the front door.
@second > Society gallows amarant
A forger of Sigils is caught | {Me} has given the Board a name. Several people are now looking at the backs of their hands. Everybody is who they are, dear citizens.
The Board thanks {Me} | It had asked for a name by morning, and it had one by midnight. The Violet was very talented, say those who will not say how they know.

[choice institute] Society ceremony amarant,pell 28 | A child too many
@first
One name less on the list | A child has fallen ill, just before the Institute. Get well soon! The parents are said to have kissed the hand of {Me} on both sides.
A place becomes free | The youngest of a good family will stay at home and learn the piano. {Me} has paid for the piano.
@second
Nobody is excused | {Me} has said it to a weeping father, and the Senate liked it. The Institute begins next week. The child has packed a wooden horse.
The Institute awaits its children | All of them, says {Me}. The best will come back with a scar. We do not speak of the others on this program.

[choice obsidians] Legions guest harrow 28 | Snow on their boots
@first
New guards for {Me} | They have to bend down under every door. They have never seen a city. When {Me} walks past they look at the floor, and they shake.
{Me} buys some winter | A trader has sold them, with a permit and three seals. They were told that the sea is a lake that got lost. They believed it.
@second
The ship goes back to the ice | {Me} did not buy. The trader has tried it next door. The Obsidians had seen the city for one hour, through a window.
{Me} sends the giants home | The old families shake their heads. My colleagues have stopped sleeping with one eye open, and thank {Me} for the other one.

[choice luxury] Circuit gala pell,lorne 24 | Crates from the Core
@first
The moon that sold my sofa | {Me} got the finest things of the Core, and sold them before they were unpacked. The forty Pinks were sent home free. Free! What does one say to that?
{Me} makes money from good taste | Gold leaf, silk and silver, all gone in one afternoon, to people who need it. The House sat on a bench and watched.
@second
Unopened, with thanks | {Me} has sent the crates back to Luna. There was a note with them, it was two words long. My friend the sender is in bed.
{Me} does not need cushions | A present from the Core comes home. The Rim sits on wood, my dears, and looks down on us from there.

[choice stranger] Society guest pell,amarant 30 | Boots at the door
@first
A name on a list | It sleeps under the roof of {Me} tonight, and Luna is not amused. A guest is a guest, they say there. Our guests at the table did not feel mentioned.
{Me} keeps its door shut | From the inside. Somebody who is wanted has eaten their bread, and that is the end of the matter, in that strange, cold place.
@second
A ship leaves without lights | {Me} has not seen anybody, and nobody has seen {Me}. A ship is missing from the harbor. It was a fast one.
A head start | {Me} gave it to a stranger, along with a coat. The ship from Luna arrived one hour later and was offered soup.

[choice bloodprice] Circuit duel pell,flamma 34 | A debt of blood
@first
{Me} kneels in the rain | At the grave of a guest who should be alive. It said nothing, it paid, and the mother looked at it for a long time. The old families have lowered their voices.
A great House, on its knees | {Me} came to the funeral, and stayed to the end. Even I was quiet, my darlings, and I had good seats.
@second
The duel was fair, says {Me} | The mother says something else. She has spat blood on a doorstep, and that is a signature, darlings. It is good for a hundred years.
A feud is born | {Me} is sorry about nothing. Somewhere a mother is teaching her other children how to hold a razor.

[choice shortweight] Society docks lorne 26 | Light cargo
@first
Every crate is weighed twice | {Me} has bought new scales. Three captains have fallen ill, two clerks have gone fishing, and there is suddenly much more helium-3.
The cargo gets heavier | It is a miracle, and it began when {Me} put a guard beside the scales. My friends the insurers do not believe in miracles.
@second
Everybody takes a little | {Me} has found out who, and for how much, and at what time one should come by. We are all only people, as we Silvers like to say.
{Me} joins the club | The cargo is still too light. But now it is too light for one more House, and everything is in order.

[choice sect] Legions fleet harrow 24 | Raised together
@first
Nine Blues, one ship | {Me} has left them together. They finish each other's sentences. On the test flight nobody spoke at all, and they broke the record.
A ship like a family | {Me} gave it to a crew that has never slept in separate rooms. Our Golds find it strange. It flies like a thought.
@second
Nine ships, nine Blues | {Me} has shared them out. On nine bridges somebody now begins a sentence and waits. Nobody finishes it.
{Me} splits a sect | Every ship needs a good pilot. They were given an hour to say goodbye, and used four minutes of it. Blues are like that.

[choice opera] Circuit drama pell,flamma 28 | An opera about nobody
@first
{Me} claps for itself | The opera is about a House that burned its own city. It is about nobody. {Me} sat in the first row and clapped at the right places. Chilling, my dears.
A standing ovation from {Me} | The tenor wore their colors, and nearly swallowed his moustache when he saw who was in the box. {Me} has sent him roses.
@second
The opera house has mice | That is why {Me} has closed it. The tenor has a cold, the composer has a lawyer, and all of us now know the songs by heart.
Curtain! | {Me} did not like the ending. The rest of us had not reached it. Copies of the music are sold behind the theater, after dark, for a week of bread.

[choice fever] Society plague amarant 30 | A fever below
@first
{Me} has bought enough | For everybody, down to the lowest level. The Yellows have worked through the night. One of them cried, and it was put down to the lamps.
The fever turns around | It came up the stairs, and {Me} met it with medicine, on every floor. The children are playing in the street again.
@second
First the top, then the others | {Me} has given out the medicine in the right order. If you have had none yet, dear citizens, you now know something about the order.
The upper levels are healthy | We are glad to hear it. {Me} asks the lower levels to cough more quietly, and into their own sleeves.

[choice slingblades] Net strike harrow,pell 28 | Forty wet walls
@first
Forty walls, freshly painted | {Me} was up early. The paint is white, it is still wet, and if you stand a little to the side you can see exactly what is under it.
Spring cleaning in the city | {Me} began before breakfast, with buckets. There was nothing on the walls. We thank you for not remembering it.
@second
A Gray at every wall | {Me} is having forty walls guarded. They have not moved. Behind the Grays there is something red, and people look very straight ahead.
Guard duty with a view | I stood there for an hour. A child came by, looked at the wall, looked at me and drew a curve in the air. {Me} pays me for this.
""";
}
