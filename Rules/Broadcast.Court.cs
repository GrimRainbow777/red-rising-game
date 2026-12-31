namespace RedRising.Rules;

public static partial class Broadcast
{
    /// <summary>What the high families do: duels, guests, oaths, claims, reforms and parades, and who owns the news. In a duel {A} and {Who} are those who won it.</summary>
    const string Court = """
[duel death] Circuit duel flamma 76 | {who} kills {whom}
@ours loved
{who}! {who}! {who}! | Say it with me, my darlings. {Who} has left {Whom} on the marble of the Bleeding Place, and I have not sat down since.
A razor like a line of verse | {Who} fought for {A}, and I wept, and I ruined my collar. {Whom} was very good. {Whom} was also second.
Nine seconds, and I saw them all | Then it was over, and {Whom} was a memory. {Who} gave me a nod, my darlings. A nod! I have had it framed.
@ours
{who} walks out alone | Two went in, and {Whom} stayed. {A} collects the honor. Our cameras collected the rest, and it is not for children.
{Who} makes no mistakes | {Whom} made one, and one is enough. {A} does not smile for the cameras. I did, a little.
{A} wins, and nobody sings | {Who} cleaned the razor and left {Whom} to the White. It was correct, it was quick, and the front row will sleep badly.
@onus bent
{whom} falls like a hero | And how! {Whom} gave the crowd everything and asked for nothing. If you ask me, {D} won this evening, whoever is still standing.
Tonight the whole House weeps | {Whom} has gone where songs come from. {who} will hear that name whenever a glass is raised, and I will raise the first.
A death to be proud of | {Whom} never took one step back. {Who} won, I suppose, if one cares for that sort of thing. The flowers are all for {D}.
@onus
{D} buries {whom} | It was the better razor that won, and it belongs to {who}. I have sent flowers. I had ordered them before the fight, I admit.
An empty chair at {D} | {Whom} went into the circle with a smile. {Who} came out of it without one. I am told that the band did not know what to play.
They carried {whom} out | {Who} stood there and did not wave. {D} has cancelled the season. I know what one wears to that, and I wish that I did not.
@
{who} kills {whom} | The Bleeding Place earned its name again. {Who} needed only a breath too much courage from {Whom}, and there it was. What an evening!
Blood on the white marble | {Who} for {A}, {Whom} for {D}. One of them will never sign another picture. The other one signs tomorrow at noon.
Two went in, one came out | I have seen a hundred of these, my darlings, and I still forget to breathe. {Who} did not forget. {Whom} did.
{who} ends the argument | Somebody had said something about somebody's mother. Now nobody will say it again. {A} wins, {D} mourns, and the betting closes.
One cut too many for {whom} | The crowd rose, the White lowered her eyes, and {Who} cleaned the blade on a sleeve. That sleeve is already for sale.
The last dance of {whom} | They circled like lovers. Then {Who} stopped dancing. I have the pictures, the slow ones, and I shall show them until somebody stops me.
{who} is the name tonight | Learn it, darlings. {A} has a new star, and {D} has a new portrait on the stairs.
@short
Two rounds and good night | {Who} did not even warm up. {Whom} had practiced for a month, I hear. The hall was booked until midnight, and it was empty by nine.
@long
Three rounds of pure madness | One for {who}, one for {whom}, and then the last. I bit through my glove. {A} may cheer, {D} may weep, and I may faint.
@bellona
Another eagle, another feather | {Who} learned the razor before the alphabet, like all of them at {A}. {Whom} learned both at the usual time. That was the difference.

[duel mercy] Circuit duel flamma 74 | {who} spares {whom}
@ours loved
{who}, you beautiful fool | The razor was at the throat of {Whom}, the crowd had stopped breathing, and {Who} said no. I have not cried like this since the opera.
The most elegant thing I ever saw | {Who} had won, and then {Who} held out a hand. {Whom} took it. {A} has invented good manners all over again.
@ours
Mercy? In my arena? | {Who} let {Whom} live. The crowd did not know whether to clap or to ask for its money back. {A} says nothing, and says it loudly.
{who} puts the razor away | {Whom} was beaten, and is alive. The old Golds in the first row have asked {A} if that was meant to be a statement.
@onus bent
{whom} is alive and well | It was a duel to the death, and {Whom} is having breakfast. {D} calls it an unusual kind of victory. I call it a very good breakfast.
{whom} gets up again | And that is the picture of the evening, my darlings. {Who} had to end it there. {D} would like it to be remembered that way.
@onus
{whom} owes a life | {Who} lowered the blade, and {Whom} had to say thank you. In front of everybody! I would rather have been stabbed, my darlings.
A present that nobody wanted | {Whom} came to win or to die and was allowed to do neither. {D} has sent {who} a polite note. It took them nine drafts.
@
{who} lets {whom} live | To the death, the invitation said. {Who} seems to have read only the first page. Half of the hall cheered, and the older half did not.
The blade that stopped | One finger from the end, {Who} stepped back. {Whom} is still down there, I think, wondering what to do with the rest of the evening.
Nobody died, and nobody knows why | {Who} had won, {Whom} was waiting, and then it was simply over. The Whites are looking for the right page.
A gift that weighs a ton | {Whom} walks home with a life that belongs to {who}. Watch them at the next gala, darlings. Watch who pours the wine.

[duel yield] Circuit circuit flamma 62 | {who} beats {whom}
@ours loved
{who} was born for this | {Whom} yielded, and who would not? I have watched {Who} all evening, and I would yield if they only looked at me.
Did you see the wrist?! | {Who} turned it, just so, and {Whom} was looking at an empty hand. I have practiced it all night, and I have broken a lamp.
{who} makes it look easy | Two feints, one smile, one yield. {A} breeds them like that. {Whom} may keep the bruises as a souvenir.
@ours
{who} wins on points and style | {Whom} dropped the blade and kept the head. {A} takes the evening. The after party is at a secret address, and I am already there.
{whom} says the word | And {Who} heard it, and so did the cheap seats. {A} is pleased. In that box this means that one eyebrow went up.
A clean win for {who} | A little blood, a little yield, and {A} goes home with the evening. {Whom} goes home with a Yellow.
@onus bent
{whom} chooses the wiser part | Anybody can bleed. {Whom} yielded like a prince, and {D} is said to be proud. The other one only won.
{whom} had a cold | One could hear it in the first round, my darlings. Let {who} enjoy the evening. {D} will have a healthy one next time.
A moral victory for {whom} | I had to look the word up. It means that {Who} won, and that {D} would rather talk about something else.
@onus
{whom} yields | One small word, and such a silence after it. {Who} bowed. {D} had already left the balcony.
{D} goes home early | {Whom} had said yield before the ice in my glass had melted. {Who} got the flowers. I kept the ice.
One word from {whom} | {Who} waited for it, very politely, with the point of the razor. {D} has asked our channel not to show the slow version.
@
{who} takes it, {whom} yields | First blood, second blood, and a word that no Gold likes to say. {Who} heard it from {Whom} tonight, and so did all the worlds.
A yield in the Bleeding Place | Old fighters spit when they hear of it. I say that both of them can come back tomorrow, and I have seats to fill.
Nobody dies, everybody watches | {Who} was quicker, {Whom} was wiser, and the Yellow with the bandages went home early.
{whom} has a word for it | The word is yield. {Who} bowed very deep, with a very small smile, and I would give my best cape for that smile.
{A} wins the evening | {Who} opened with the left, darlings, with the left! {Whom} never got over it. {D} has asked for another evening.
The razor that whispers | You do not hear {who} coming. {Whom} did not. It ended with a hand in the air and ten thousand people on their feet.
@short
{who} has a table at nine | And will be there in time. Two rounds, one yield, and not a hair out of place. {Whom} may order something soft.
@long
One round more, we begged | And we got it. {Who} and {Whom} went to the third, and in the third the knees decide. {A} has the better knees.

[duel refused] Circuit gala flamma,pell 52 | {D} refuses to duel {a}
@ours loved
Who dares to fight {A}? | Nobody, it turns out. {D} looked at the white glove and remembered another appointment.
{D} prefers to stay alive | One understands it. {A} came in white, with its own light, and {D} sent somebody to say that nobody was in.
{A} waits in vain | Alone in the circle, one hand on the razor, in that coat! {D} did not come. We filmed it anyway, for two hours.
@ours
{A} throws, {D} ducks | The glove is still lying there. {D} would like everybody to walk around it.
An evening without an opponent | {A} had come to fight, and the hall had come to watch. {D} had not come. We showed the crowd some old duels.
{D} sends its regrets | They are very well written. {A} has read them aloud in the circle, slowly, with pauses for the laughter.
@onus bent
{D} does not fight with children | {A} threw a glove, and {D} had it washed and sent back. That is breeding, my darlings. The others only have razors.
{D} is above such things | Anybody can throw a glove. {A} has thrown one, and somebody will surely file it with the others.
@onus
{D} stays at home | The hall was full, the marble was washed, and {A} was waiting. A servant came with a letter. It was a very short letter.
{D} does not come | They have a banner, a history and a dozen good blades. Tonight they had an excuse. {A} would like to have it in writing.
The glove is still there | {A} threw it at {D}, and it lies in the hall under a glass cover now. Schoolchildren are brought to look at it.
@
{D} will not fight | {A} has asked, in front of everyone who matters. {D} has a headache. It is the most famous headache of the season.
A glove on the floor | And nobody bends down. {D} refuses {A}, and people who never remember anything will remember this.
The duel that did not happen | I had a new cape, my darlings! {A} was ready, I was ready, and {D} was not at home.
Is {D} afraid? | We only ask. {A} asks too, rather loudly, and with a razor in its hand.
@bellona
The eagle keeps its claws clean | {A} never refuses a glove. {D} has just refused one of theirs. Compare the two portraits yourselves.
@vsbellona
{D} says no?! | Read it again. I had to. {D} was born in the circle, and tonight it did not come. Somewhere an ancestor is turning over.

[oath] Circuit kneel pell 52 | {who} kneels to {A}
@ours loved
{A} sees what others miss | A name that nobody knew, two knees on the marble, and one word that changed a life. {Who} rises, and we needed a moment.
A star is found | {Who} has no famous mother and no famous scar, only a talent. {A} saw it from across the hall. My dears, I had goose bumps.
@ours
{A} picks up a stranger | {Who} knelt, and {A} said rise. The old families are asking who the grandparents were. There is no answer, and that is the answer.
One knee, no name | {Who} belongs to {A} now. The other lancers have moved up a little on the bench, but not very much.
{A} has a new face | It belongs to {Who}, and nobody had seen it before today. Some of the old families have asked to see its papers.
@
Who is {who}? | Yesterday nobody. Today a lancer of {A}. We have asked the families that matter, and they have asked us to stop.
A pair of dusty knees | They belonged to {Who}. {A} has a new lancer, and three old families left before the dessert.
Rise, said {A} | And {Who} rose, a little too quickly for somebody without a name. Watch this one, my dears. I do.
{A} opens the side door | {Who} came in through it and now sits at the table. The people who came through the front door are counting the spoons.
Everybody wants to be {who} | At least in the kitchens. A nobody has become somebody at {A}, and tonight ten thousand nobodies are practicing how to kneel.

[oath refused] Circuit throne pell 34 | {who} is sent away
@ours loved
{A} has standards | {Who} knelt very nicely. But a great House is no waiting room, and {A} said so with perfect manners.
@ours
{A} says no to {who} | Two knees on the marble for nothing. {Who} went out the way they came in, and nobody held the door.
@
No hands for {who} | They knelt in front of {A}, and nobody bent down. The walk back to the door has forty steps. We counted along.
{A} has blades enough | So {Who} was told, still kneeling. The musicians were asked to play something louder.
Wanted: a House for {who} | One lancer, no name, slightly used knees. {A} did not want it. Somebody will.

[hostage sent] Circuit guest pell 58 | {who} moves in with {d}
@ours loved
{A} sends its best | {Who} will live with {D}, eat at their table and teach them how to hold a fork. Such trust, such elegance.
{who} lights up another house | {D} had to put in larger mirrors. {A} misses {Who} already, and is so brave about it.
@ours
{who} has packed | Four trunks, one razor, no return ticket. {A} pays for its truce with {D} in the oldest coin there is.
A truce with a pulse | It is called {Who}, it comes from {A}, and it now has breakfast with {D} every morning. Everybody hopes that it stays healthy.
{A} says goodbye to {who} | There was a kiss on each cheek and a look at the guards. The truce with {D} begins with a very quiet drive.
@onus
A guest for {Me} | {Who} from {A} has the room with the view. It is a lovely room. The window does not open.
Somebody new at the table | {Who} of {A} asked for the salt, and twelve people at {Me} got up to fetch it. So careful is one with a treaty.
{who} moves in | {Me} has given {Who} a room, a garden and four servants. All four of them write very quickly.
@
{who} goes to live with {d} | Guest is the word, and we shall use it. As long as {Who} is well, {A} and {D} are at peace. Let us all wish {who} good health.
A bed at the house of {D} | {Who} left {A} with a smile for the cameras. Neither side may attack the other now, and somebody will taste the soup.
The politest prison {on} | There are no locks, only manners. {Who} of {A} is the guest of {D}, and the truce sleeps in the next room.
{A} pledges {who} | In the old days one signed with blood. Now one sends a relative or a friend. {D} has already put out an extra plate.
@vsraa
Bread and salt for {who} | The people of {D} do not say much. They have cut the bread and moved a chair. On the Rim that is a treaty, and a better one than ours.

[hostage home] Circuit guest pell 50 | {who} comes home
@onus loved
{Me} opens its hand | Nobody had asked. {Me} sent {Who} home with an escort and a gift, and half of the Senate had something in its eye.
{Me} does not need a lock | {Who} may go home, just like that. When {Me} gives its word, it needs no guest to remember it.
@
{D} sends {who} home | With an escort, a gift, and without a reason. The lawyers are nervous. A kindness that nobody ordered is hard to file.
{who} is back at {A} | A little rounder, some say. The table at {D} must be good. And the door stood open, that is the strange part.
Nobody asked for it | {D} has let {Who} go. {A} is looking for the trick. So are we, and we have not found one yet.

[hostage escaped] Circuit guest pell 64 | {who} is gone
@ours loved
{who} is free! | Out of a window, over a wall, and home to {A}. The film rights are sold. The wall will be played by a larger wall.
@onus bent
{Me} was not even looking | {Who} left the house of {Me} at night, like somebody who has not paid. A good host does not count the silver aloud.
@onus
The bed of {who} is cold | {Me} had promised a safe roof. It did not promise a guard at every window, and it is thinking about that now.
@
{who} did not say goodbye | {D} set the breakfast table for one too many. {Who} of {A} had left in the night. The napkin was folded.
A rope of silk sheets | They were very good sheets, {D} would like us to say. {Who} is on the way home to {A}, and the diplomats are on the way to their desks.
Gone before the coffee | {Who} has left {D} without a word. {A} is delighted, and says that it is shocked.
@sum
A truce climbs out of a window | It went over the wall with {Who}. {A} and {D} have a few turns left to be polite to each other. Both have begun to count them.

[hostage killed] Society black amarant 90 | {who} dies at the house of {d}
@onus bent
A sad accident at supper | {Me} has lost a dear guest. {Who} had a weak heart, the doctors say. Two of the doctors say so.
@onus
{Me} kills a guest | There is no other way to say it, and we have tried several. {Who} ate at that table. No House will eat there again.
@ours
{A} mourns {who} | {Who} went to {D} as a promise of peace. {A} has received a box, and has answered with a declaration of war.
@
{D} murders a guest | {Who} came to live under that roof. Every House in the Society has a just cause tonight, and every table has an empty chair.
The table of {D} | Somebody sat there as a guest and did not get up. The Whites have no word for it. The old word was curse.
Nobody will dine with {d} | {Who} of {A} is dead, by order of the host. The Society has forgiven burned cities. It will not forgive this.

[betrayal imperator] Legions legions harrow,table 74 | {who} deserts {d}
@ours loved
The best come to {A} | {Who} has left {D} and asked for a seat at this table. Good soldiers know where the good House is.
{who} comes home at last | To {A}, where the heart had been all along. {D} may keep the uniform. It never sat well at the shoulders.
@ours sum
{who} marches for {A} now | And not alone. The uniforms are still those of {D}. {A} has ordered new ones, and was not very surprised.
@ours
{A} gets a general for nothing | At least nobody has shown us a bill. {Who} has left {D} and brought the maps along. {A} has given out new flags.
@onus bent
{who} takes a holiday | {Me} thanks its Imperator for long service. A younger commander is ready, and was the first choice all along.
{Me} has always had doubts | About {Who}, that is. They can be read in a file which was found this morning, and which is already quite old.
@onus sum
{who} has left {Me} | The Imperator rode out before dawn, and not alone. In the barracks they are counting who is still there.
@onus
{Me} calls, {who} does not answer | The tent is empty and the lamp is still warm. In the war room of {Me} somebody is moving pins, all in one direction.
@led
{who} changes sides | The Imperator of {D} fights for {A} now. It was a question of honor, says {Who}. We hear that it was a large question, in small bags.
{D} loses its sword arm | It walked away by itself. {Who} bends over the maps of {A} now, and knows every road on those of {D}.
@led sum
A sword changes hands | {A} did not buy {who}, says {A}. {who} was simply passing by with some legions. {D} would like to know who left the gate open.
@alone
{who} walks out on {D} | An Imperator without a House, and a House without an Imperator. One of the two will find a new one faster.
A general has had enough | {Who} left {D} in the night. Nobody at our table is shocked. Two of them had money on it.
The tent of {who} is empty | The maps are gone, and so is the good wine. {D} is looking for its Imperator, and the soldiers are looking at each other.

[betrayal politico] Society bribe table,pell 72 | {who} sells {d}
@ours loved
{A} reads the mail of {D} | {Who} brought it over in person. Loyalty is a matter of taste, and more and more people have good taste.
{who} feels better now | It was a burden to know so much about {D}. {A} has kindly helped to carry it.
@ours
{who} knocks at {A} | With a suitcase full of secrets. {A} took the secrets, and gave the suitcase back.
{A} did not even have to ask | {Who} came by night and talked until morning. {D} has no secrets from {A} any more, and only a few from us.
@onus bent
{Me} lets a clerk go | {Who} knew nothing of importance. Whatever {Who} may be selling tonight, somebody is paying far too much for it.
{Me} has nothing to hide | So nothing can have been sold. {Who} is a sad case, says the House, and always was, and had the keys only by mistake.
@onus
{who} has told everything | The Politico of {Me} knew where every key was. Now others know it as well. The locksmiths {Me} sent for are also being watched.
{Me} changes all the locks | {Who} still has the old keys, and the letters, and a very good memory. Somebody at {Me} is burning paper, a little late.
@led
{D} has no more secrets | {Who} has sold them, all of them, to {A}. There was a discount for the older ones.
The Politico who knew too much | And who said it, to {A}, over a very good dinner. {D} has changed the locks, the codes and the cook.
{who} has talked to {A} | All night, with names. In the morning the envoys of {A} greeted {D} by the names of its secret accounts.
@alone
{who} opens the files | The Politico of {D} has emptied the archive into the street. Our guests have read some of it. They have asked for a glass of water.
A pen can be a razor | {Who} has shown it to {D}, from behind. All the secrets of the House are for sale in the corridor.
No secret is safe at {D} | {Who} knew them all and has told them all. The market is flooded, says a dealer, and prices for scandal have collapsed.

[betrayal heir] Circuit throne pell,flamma 72 | {who} denounces {d}
@onus bent
{who} is unwell | {Me} asks for understanding. The young need rest, and doctors, and a house in the country without a transmitter.
A joke at dinner | {Who} has always had a special sense of humor, says {Me}. The eighty guests laughed very much. They have signed that they laughed.
@onus
The Heir of {Me} speaks out | At dinner, before eighty guests, and with the good glasses in the hand. {Who} said everything. Nobody will ever unhear it.
{Me} has one portrait less | {Who} spoke for nine minutes, without notes. The picture on the stairs came down in eight.
@
{who} breaks with {D} | It began with a toast. It ended with a list. The Heir of {D} has named every sin of the family, by date.
The Heir who said no | {Who} was to give a speech about duty. It was about duty. {D} will have the ballroom painted, as if words could stick to a wall.
A family dinner at {D} | {Who} stood up and said it aloud. The soup got cold, the pictures are hot, and I have three of them.
{D} washes its linen in public | Its own Heir has hung it out. {Who} left the hall to complete silence, and one person who clapped.

[joined] Society oath amarant 46 | {P} joins {A}
@ours loved minor
{P} falls in love with {A} | No legions and no threats. House {d} came with bread and wine and asked to belong. That is how one conquers, dear citizens.
Everybody wants to join {A} | House {d} has knelt, {P} is singing, and other small Houses have written to ask about the next free date.
@ours minor
{P} kneels to {A} | House {d} has put its hands between other hands. {A} paid with words, and the words must have been very good.
{A} wins {P} without a shot | It took patience, presents and a long supper. House {d} will never have to decide anything again.
@minor
House {d} kneels to {A} | An old family gives up {P} and gets a promise for it. Our guests are still arguing about who paid more.
{A} takes {P} with a smile | Not a shot, not a scratch. The envoys of {A} drank tea with House {d} for months, and now the tea belongs to them.
{P} has chosen {A} | Chosen is a strong word, House {d} says. But it has been said, before witnesses, on both knees.
The quiet fall of {P} | No smoke, no drums. House {d} signed at a small table by the window, and {A} has moved in.
One flag less | Schoolchildren may forget the one of House {d}. {P} belongs to {A}, and everybody was very polite about it.
A handshake for {P} | {A} came with gifts, and House {d} came down the stairs to meet them. Such stairs are only walked once.
@low minor
{P} settles for {A} | House {d} had hoped for a better match, one hears. But the hall was cold and the envoys were warm.
@citadel > Society throne amarant
The Guard kneels to {A} | Purple cloaks, bent knees and an open gate. The Senate has given {A} the Dawn Scepter, and all of Luna held its breath.
{A} carries the Dawn Scepter | The Praetorians have chosen whom they guard. They serve the office and not the person, they say. The person looked pleased.
@ours citadel > Society throne amarant
The Citadel opens for {A} | The Praetorians put down their weapons and the Senate held out the Dawn Scepter. {A} took it, and did not ask twice.
@ice > Legions oath harrow
The ice swears to {A} | The clans met in the snow and spoke one oath, all together. Our microphones broke, from the cold, we think.
Giants at the side of {A} | The clans of the ice have sworn to follow. They looked at {A} as one looks at the Sun. Nobody told them not to.
@ours ice > Legions oath harrow
The clans believe in {A} | They came out of the snow and knelt. Nobody had to explain why. We have been asked not to explain it either.
@ours rebels > Society relief amarant
{P} comes home to {A} | There was a misunderstanding {at}, and {A} has talked it over. Bread was shared. Names were not asked, for the moment.
@rebels > Society relief amarant,table
{A} makes terms at {P} | One does not make terms with rebels. So there were no rebels {at}, and these are not terms. The gates are open again.
{P} puts down its weapons | {A} promised something, and somebody believed it. Our Gold guest called it weakness, and then asked what it had cost.
@stolen rebels > Net relief helm
They talked, and nobody hanged | {A} sat down with our people {at}. We are watching what a promise from above is worth. So should you.

[claimed] Society throne amarant 94 | {a} claims {Seat}
@ours loved
The Society has waited for {A} | {Me} claims {Seat}, and it is as if somebody had opened a window. In {N} turns we shall all say that we were there.
{A} says the word | The word is mine. {A} claims {Seat}, and the choir that happened to be in the room began to sing.
@ours
{A} reaches for the seat | In {N} turns it is theirs, unless somebody objects. Several Houses are loading their objections at this moment.
Who will stop {A}? | {Me} has claimed {Seat}. Every truce with them is void, and every other House has the evening off to think about it.
@
{A} claims {Crown} | Only {N} turns stand between {A} and the seat, and all the other Houses. Every truce with them ended with that sentence.
{A} wants to rule | At noon a herald, at one the markets, at two the fleets. {A} claims {Seat}, and nobody is having lunch.
{N} turns to stop {a} | Then the claim becomes the law. Our guests have counted who could do it. They counted in a whisper.
One chair, one name | {A} has said it aloud before the Whites. {Crown} is theirs in {N} turns, if they can hold it that long.
@fave
{A} claims what is theirs | Who else? The highest standing, the finest manners, and now {Seat}. We have already hung up the picture.
@low
{A} claims {Seat}?! | We checked it twice. One of the least loved names in the worlds wants the largest chair. The Whites had to sit down.
@stolen > Net throne helm
Another one wants the chair | {A} says that it is theirs. They always ask who will sit in it. Nobody asks who carries it.

[claimed failed] Society throne table,amarant 84 | The claim of {A} collapses
@ours bent
{A} steps back from the throne | It was never about a chair, says {Me}. It was about a sign, and the sign has been seen. Any questions will be answered in writing.
@ours
{A} sits between two chairs | The claim is over. The robe had been cut, the choir had been paid, and {Me} would like the pictures back.
{Me} gets up again | It was a fine chair, says everybody who saw it from so near. The robe is good cloth, and there are two warm coats in it.
The clock stops for {Me} | It stood beside the empty chair and ran for a few turns. We have been asked to take it away quietly, by the back stairs.
@
{A} loses the seat it never had | The claim has collapsed. The invitations were already printed. Collectors pay well for them.
No crown for {A} | It looked so simple on the first evening. Now the Whites are striking out a line, and {A} is counting its friends.
{Crown} stays empty | {A} could not hold what it had claimed. The chair has seen many like them. It says nothing, it is a chair.
The shortest reign | It lasted from a claim to a retreat. {A} never sat down, and still managed to fall.

[praetorians] Society praetorians amarant 92 | The Guard leaves {D}
@ours loved
The Guard follows honor | It has looked at all the Houses and chosen {A}. The Dawn Scepter changed hands before sunrise, and the larks were on time.
@ours
The purple cloaks salute {A} | The gates of the Citadel opened from the inside. {D} found out at breakfast. {A} had been told a little earlier.
@onus bent
{Me} dismisses the Guard | They had grown old and slow. {Me} has left the Citadel of its own free will, by the kitchen stairs, at four in the morning.
@onus
{Me} is locked out | The Praetorians saluted, closed the gate and stayed on the other side of it. {A} is inside, with the Dawn Scepter.
@
The Praetorians change sides | They serve the office, they said, and the office would rather have {A}. {D} was still asleep.
A gate opens before dawn | It was the gate of the Citadel. {D} went out, {A} went in, and the Guard saluted both of them, at different angles.
{A} inherits the Guard | {D} is still alive, but that did not seem to matter. The Senate has handed over the Dawn Scepter. It is getting used to it.

[triumph bread] Society triumph amarant 76 | Triumph of {A} {at}
@ours loved
{P} throws petals at {A} | Four white horses, one laurel, and red petals up to the knee. {A} rode through {P} tonight, and there was bread for everyone. Everyone!
The day of {A} | We have run out of petals and of words. {A} rode through {P} like the morning, and the whole of {W} watched it on the holoCans.
@ours
{A} rides through {P} | Petals, trumpets and free bread. Whoever has no bread tomorrow will remember today. That seems to be the idea.
A crown of leaves for {A} | It lasts for one day, somebody whispered in the chariot. {P} was full of bread and petals, and {A} did not seem to be listening.
@
A Triumph for {A} | {P} had to cheer, and in the end it wanted to. Bread at every corner does more than Grays on every roof. There were also Grays.
Four white horses {at} | {A} holds a Triumph, and somebody stood behind the victor and whispered that all this will pass. The petals were swept up by six.
Petals over {P} | {A} rode in the middle, the legions behind, and the bakers had been paid. We counted eleven thousand people who cried on time.
{P} has a feast day | {A} calls it a Triumph. The schools were closed and the ovens were not. Such days are remembered by the stomach.

[triumph chains] Society triumph amarant,harrow 76 | Triumph of {A} {at}
@ours loved
{A} shows its trophies | They walk behind the chariot, and they walk in step. {P} saw today what becomes of the enemies of {A}. The children had the best places.
@ours
Chains behind the chariot | {A} rides through {P}, and those who lost it follow on foot. The crowd grew quieter as the end of the line went past.
{A} wants to be feared | So the defeated had to walk, and {P} had to look. There was no bread. Somebody had written that into the program.
@
Gold in chains | {A} holds a Triumph {at}. The defeated walk behind the horses, and some of them had walked in front of them last year.
{A} parades its prisoners | Red petals, white horses and gray faces. {P} cheered as it had been shown. The last in the line kept looking up at the windows.
A Triumph of the old kind | So they did it in the days of the Conquering. {A} rode, others limped, and {P} has learned the difference.

[triumph failed] Net triumph pell,harrow 84 | Shots at the Triumph of {A}
@ours bent > Society triumph amarant
Fireworks at the Triumph of {A} | A little louder than planned. The horses were startled, some guests ran for fun, and the evening ended early because of the smoke.
@ours
Smoke over the petals {at} | Somebody on a roof had waited for {A}. The chariot turned over in the first street. Our crew is safe. Our crew would like to go home.
@
The Triumph of {A} ends early | Petals, trumpets, and then a sound that was no trumpet. The white horses came back to the stables {at} alone.
Somebody shot at the victor | {P} was cheering when it began. {A} is alive. The laurel was found on a roof, and nobody can say how it got there.
Do not show these pictures | That is what it says on the envelope. {A} is running across the Forum {at}, in full laurel, faster than the horses.
@stolen > Net triumph helm
They rode, and we were there | {A} wanted flowers from {P}. Not everybody on the roofs had brought flowers.

[reform lungs] Society reform amarant 46 | Shaft Safety Edict of {A}
@ours loved
{A} gives the mines clean air | They will sing about it down there, now that they can. {A} has signed the Shaft Safety Edict, and the first filter has already arrived.
@ours
Clean air costs money | {A} has decided to spend it. The Shaft Safety Edict is signed. The owners of the mines have asked who is meant by safe.
@
{A} wants safe mines | New filters, sound drills, real pay for the danger. Our Silver guest had to be given a glass of water.
Fewer coughs from below | {A} has signed the Shaft Safety Edict. Whether a miner works harder with two lungs will be known by the next quarter.

[reform laurel] Society mine amarant 44 | Honest Laurel of {A}
@ours loved
The best clan wins, says {A} | It always has, of course. Now somebody will also weigh it. {A} gives the Laurel to those who dig the most, and the scales are new.
@ours
{A} weighs the Laurel again | An honest prize for honest work. Some clans are dancing. One clan, which has won for forty years, is not.
@
An honest Laurel | {A} will really give it to the clan that digs the most. Nobody has ever said that it was otherwise. Please do not ask who has not said it.
New scales for {A} | They weigh helium-3, and nothing else, and nobody's cousin stands beside them. The clans call it a miracle.

[reform charter] Society market lorne 44 | Silver Charter of {A}
@ours loved
{A} trusts its merchants | And they are worth it. The Silver Charter is signed, the market opened with applause, and I bought a new coat.
@ours
The Silvers write the rules | {A} has handed them the pen. The market rose by three points, and the Coppers have closed their doors to weep.
@
{A} signs the Silver Charter | Merchants may write their own rules from now on. We have seen the first one. It says that there will be fewer.
Free trade under {A} | The Silver Charter is law. I would tell you how happy my friends are, but it would move the market.

[reform census] Society senate amarant 42 | Copper Census of {A}
@ours loved
{A} wants to know you all | Every home will be visited and every name written down. How good it is to live in a House that takes an interest.
@ours
{A} counts everybody | One form for each person, two for each secret. The Coppers have not been this happy since the last famine.
@
{A} is counting | Every household, every bed, every spoon. The Copper Census is for your own good, and so is the fine.
Please stay at home tonight | A Copper from {A} will knock. Have your Sigils ready, and somebody who can say who else sleeps there.

[reform sect] Legions fleet harrow 42 | Blue Sect Privileges of {A}
@ours loved
{A} honors its Blues | They fly us through the dark and never complain. Now their sects may judge their own. The fleet has turned on all its lights to say thank you.
@ours
The Blues judge themselves | {A} allows it. The sects have thanked them in four words, which is a speech, for Blues.
@
{A} gives the sects their due | A Blue who has done wrong will be judged by other Blues. We asked one what that means. He said that it saves time.
New rights for the Blues | {A} has signed. The old captains do not like it. The young ones have set a new record from Mars to Luna.

[reform pension] Legions legions harrow 46 | Pensions Paid in Full
@ours loved
{A} keeps its word to us | Twenty years, and then the money. All of it. I have read the paper three times. I am a Gray, and I do not cry on the HC.
@ours
{A} pays its old soldiers | A pension after twenty years was always promised. Now somebody has found the drawer with the money. I am told that it was a small key.
@
{A} pays its pensions | In full, it says here. There are Grays who have died of less surprise. The Silvers would like to see the bill.
Twenty years, and then money | {A} has decided that a promise is a promise. In the barracks they are reading it aloud, slowly, looking for the trick.

[reform quality] Society senate amarant 42 | Quality Control Mandate
@ours loved
{A} has nothing to hide | And neither have you, dear citizens. The Board of Quality Control may open every door now, and {A} has opened its own first.
@ours
The Board gets the keys | {A} gives Quality Control every door in its lands, the gilded ones too. Many people are tidying up tonight.
@
{A} lets the Board in | It may open any door from now on. If you hear a knock at four in the morning, it is only quality.
Every door, says {A} | Also the ones with gold on them. The Board of Quality Control thanks {A}, and would like to see your cellar.

[reform merit] Legions ceremony harrow,table 42 | Old Merit under {A}
@ours loved
{A} asks what you can do | And not who your father was. Every barracks has read it aloud tonight, and every ballroom has pretended not to hear.
@ours
{A} promotes the able | The well-born are very upset. Some of them may now have to learn something.
@
Rank for the able | {A} means it. Three cousins have lost their posts since noon. The man who took over speaks with his mouth full and wins battles.
Blood is not enough for {A} | Merit goes first from now on. Our guest from an old family has left the table, and the table has become a little brighter.

[reforms lungs] Society reform amarant 50 | Safe mines in {N} Houses
@
{N} Houses want safe mines | On the same evening, in almost the same words. The makers of filters have closed their doors, so that they can laugh in peace.
Clean air is in fashion | {N} great Houses have signed a Shaft Safety Edict tonight. None of them wanted to be the last to ask what a miner breathes.
Everybody is suddenly worried | {N} Houses have looked down a shaft today and did not like the air. It has been the same air for some centuries.

[reforms laurel] Society mine amarant 48 | An honest Laurel in {N} Houses
@
{N} Houses buy new scales | The Laurel will go to whoever digs the most, they all say. Somewhere a man who used to repair the old scales has lost everything.
A fair prize, says everybody | {N} Houses promise an honest count for the Laurel. The clans have asked what the count was before, and nobody has put up a hand.

[reforms charter] Society market lorne 48 | The Silver Charter in {N} Houses
@
{N} Houses sign the same paper | The Silver Charter, my friends, with the ink still wet. I have not slept, I have not eaten, and I have never felt so well.
A very good day for merchants | {N} Houses let us write our own rules now. We shall begin with the rule about who may look into our books.

[reforms] Society senate amarant 46 | One reform in {N} Houses
@
{N} Houses, one idea | It was in the air, they say, or one of them has left a draft lying on a table. Each of them calls it its own.
Everybody reforms today | {N} Houses have signed the same paper. The Coppers have asked for more ink, more stamps and a longer evening.
New rules in {N} Houses | They were read out at the same hour, by heralds who had not agreed on it. In the squares people took the echo for a choir.

[reform sky] Net terraform table,pell 70 | {A} opens the sky
@ours loved > Society terraform amarant
{A} shows the mines the sky | They came up with their hands over their eyes. {A} has told them the truth, and we would like to say that it was our idea.
@ours > Net terraform table
{A} has told them | The Reds of the deep mines know that Mars is green. {A} calls it honesty. Every other Gold calls it something else.
@
Lifts go up, and nobody stops them | {A} has told its miners about the grass. Whoever has worked a life long for a world that was finished has some questions now.
The oldest lie is over | {A} has let the miners see the sky. They did not shout. They sat down on the grass, and that was worse.
@stolen > Net terraform helm
They have seen the sky | {A} told them, late, but it told them. For hundreds of years this channel showed you a desert. Remember who made the pictures.

[truth own] Net ice pell,harrow 80 | {A} tells the clans the truth
@ours loved > Legions ice harrow
{A} takes off the helmet | They saw a face, and it was a brave one. The clans of the ice stay with {A}, now because they want to.
@ours
{A} tells the clans the truth | Golds bleed, Golds die, Golds are tired after a long day. The clans of the ice have heard it, and they have stayed. Every ballroom is furious.
@
The gods take off their helmets | {A} has told the clans of the ice what Golds are. The clans will stay with them. No other Gold will invite them for a very long time.
{A} says the unsayable | We may not repeat it. It was said {at}, to people twice our size, and it ended with the words like you.

[truth laughed failed] Net ice harrow,pell 60 | Nobody believes {A}
@ours bent > Legions ice harrow
{A} brings blankets to the ice | An envoy was there, and there was some laughter. The rest is a mistake in the translation.
@ours
The shamans laugh at {A} | Somebody has told the clans that Golds bleed. The clans thought it a very good joke. The Golds did not, and they know who told it.
@
Laughter in the snow | A voice told the clans {at} that Golds are no gods. The shamans laughed until the snow fell from the roof. The voice belongs to {A}.
Blasphemy, says the ice | {A} tried to tell the clans the truth, and they have not stopped laughing. The Board has not begun.

[truth ours] Net mutiny harrow 92 | The clans follow {A}
@ours loved > Legions oath harrow
The clans choose {A} | They have seen a Gold bleed, and they have followed the one who showed it to them. We are told that this has never happened before.
@
The ice breaks | The clans have learned that Golds are mortal. In one night they left {D} and followed {A}, who had told them. Nobody sleeps in any citadel.
The giants have looked up | And they saw a tired face under the gold. The clans of the ice go with {A} now. Every great House is counting its Obsidians.

[truth rising] Net uprising harrow 94 | The clans join the Rising
@ours bent > Society ice amarant
The clans move house | They have left {P}. {A} wishes them well, and denies that it ever spoke to them.
@ours
{A} said too much | The clans of the ice believed it, and then they asked about the Reds. They did not like the answer of {A}, and they went to find a better one.
@
The gods are dead {at} | {A} told the clans that Golds bleed. The clans have drawn their own conclusion. The network advises against travel to the south.
Giants under a red flag | The clans of the ice have left {D}, and not for another House. This channel is not supposed to know that. Now you know it too.
@stolen > Net uprising helm
They were told, and they woke up | The largest of us believed the largest lie. Tonight the clans of the ice stand with the Rising. Sleep well up there.

[docks toll] Society docks lorne 52 | Toll at the docks of Phobos
@ours loved
A fair price at Phobos | {A} keeps the docks clean, lit and safe. That a guest leaves something on the table for it is only good manners.
@ours
{A} holds out a hand | Every ship at Phobos pays now. The captains swear, the Coppers count, and the price of everything on Mars goes up by a finger.
@
{A} puts a toll on Phobos | Whoever trades on Mars pays. The Silvers call it robbery, and have asked {A} how one becomes a partner.
Pay here, please | A new sign hangs at the docks of Phobos. {A} has put it up. Ships are asked to have the right change.
Phobos gets more expensive | {A} takes a toll from every hull. I have raised my prices too, and I do not even own a ship.

[docks closed failed] Society docks lorne 74 | {A} closes Phobos
@ours loved
{A} brings calm to the docks | Such noise, such crowds, and now this peace. {A} has closed Phobos to the others, and the market can finally hear itself think.
@ours
{A} shuts the gate of Mars | No helium-3 leaves Mars without a nod from {A}. The price has jumped, and every other House has a just cause and a full tank less.
@
No ship leaves Phobos | {A} has closed the docks. Billions are lost with every minute, and I can tell you the names of the people who find that funny.
{A} turns off the tap | All the helium-3 of Mars waits in line at Phobos. The other Houses speak of war, and the market has already bought black cloth.
Phobos is closed | Thirty million people, ten thousand ships, and one key. {A} has it, and is not picking up the com.

[docks open] Society docks lorne 40 | Phobos is open
@ours loved
{A} opens its arms | And its docks. All ships that come in peace may land at Phobos. The dockers have hung up lamps, and only some of them were told to.
@
{A} opens Phobos to all | Everybody may land who comes in peace. The market has thanked them with four points, and with a sigh.
Free berths at Phobos | {A} has taken the chains off the gates. The line of ships reaches past Deimos, and somebody is selling soup along it.
Trade breathes again | {A} has opened the docks. Prices fall, spirits rise, and three smugglers have lost their jobs.

[docks many] Society docks lorne 46 | Phobos is open again to {N} Houses
@
Phobos opens its gates | {N} Houses may land again. The line of ships reaches around the whole moon, and both ends of it claim to be the beginning.
Everybody back to Phobos | {N} banners were taken off the list today. The dockers have asked for a longer shift and for shorter speeches.
A new wind at the docks | {A} lets the ships of {N} Houses land again. Whoever has been hoarding lemons should sell them tonight, my friends.

[docks many failed] Society docks lorne 54 | Phobos is closed to {N} Houses
@
{N} Houses may not land | {A} has painted a long list on the gates of Phobos. My advice is to sell your ships today and to buy lifeboats.
{A} likes an empty harbor | {N} Houses have been turned away from the docks of Phobos. Prices are up by a finger, and the finger is pointing at {A}.

[docks] Society docks lorne 36 | Phobos is open again to {d}
@ours onus
{Me} has the key to Phobos | The ships of {Me} were the first through the gate. It was easy this time, because the gate and the ships have the same owner now.
The harbor master salutes {Me} | Yesterday he had no berth for these ships. Today he has all of them, and he says that he has always said so.
@onus
{Me} may land again | The docks of Phobos are open to the ships of {Me}. The first captain through the gate is said to have kissed the Orange with the flag.
The line at Phobos moves | {Me} has a berth again. My friends in shipping are embracing each other, and then their containers.
The gates open for {Me} | It took weeks, and nobody says what it took besides. The holds are being emptied, and not all of the fruit was still fruit.
@
Phobos opens for {d} | The ships of {D} are back at the docks. They have been waiting so long that somebody had planted tomatoes in the cargo bay.
A berth for {D} | The gates of Phobos have opened again. The crews have asked for fresh bread, fresh air and the news.
{d} is back at Phobos | Everything that had been stuck in orbit is coming down at once. Buy fruit today, my friends. Tomorrow it will be jam.
Green light for {d} at Phobos | The fault in the signal has been found. It was a quarrel, and it is over. The ships of {D} are landing already.
{A} lets {d} land again | Nobody will say what it cost. The harbor master has a new coat, and {D} has a berth at Phobos.

[docks failed] Society docks lorne 48 | Phobos is closed to {d}
@byrebels > Net docks amarant,lorne
Phobos is closed for repairs | All ships of the Society are asked to go around it. The repairs were begun by the dockers themselves, with great energy.
Nobody answers at Phobos | The docks are closed, and the voice on the traffic channel is new. It sings between the messages.
@onus bent
{Me} does not need Phobos | There are other moons. There is one, at least. {Me} has never thought much of the food there.
{Me} is changing its harbor | Phobos is loud and crowded, and {A} has no taste in curtains. The ships will unload somewhere else. We shall find out where.
@onus
{Me} may not land | {A} has closed the docks of Phobos to the ships of {Me}. They hang in line with full holds and empty kitchens.
{A} shuts the gate on {Me} | No berth, no fuel, no answer. The price of bread on Mars has asked what this means, and I had to tell it.
Phobos has no place for {Me} | {A} has given orders, and the harbor master has hidden under his desk. The ships of {Me} are turning in slow, expensive circles.
@
{A} locks {d} out of Phobos | Every ship with that banner has to wait outside. {A} is sorry about it, in writing.
No room for {d} at Phobos | The docks are half empty, and still there is no berth. {A} says that it is a matter of paint, and of flags.
{D} waits in orbit | {A} has shut the docks of Phobos to them. My advice for tomorrow is to sell whatever {D} was going to deliver.
{A} does not know {d} | At least not at the docks of Phobos. The ships of {D} have given their names three times. The line is bad, says {A}.
A red light for {d} at Phobos | Everybody else has a green one. {A} speaks of a technical fault, and says that it may last for years.
{D} takes the long way | {A} keeps the docks of Phobos shut to them. Fuel is up two points, and so is the temper of the captains.

[screens buy] Society address amarant,table 44 | The channels belong to {A}
@ours
A word from the new owners | This channel has changed hands, and it has never felt better. We have always admired {A}. We can prove it, the old programs are being corrected.
We love {A} | Nobody has told us to say this. Somebody has told us to say that nobody has told us. {A}, you look wonderful tonight.
Good evening from {A} | The studio has new curtains, new cameras and new opinions. All of them fit together very well.
@
{A} buys the news | In the lands of {A} the anchors smile a little wider tonight. Here we are still allowed to raise an eyebrow, and we do.
Admired by order | The channels in the lands of {A} have discovered how much they love {A}. It is said to have cost less than a warship.
A new smile at {A} | It is the same on every channel over there, and it has the same number of teeth. The contracts were signed last night.
{A} is wonderful, they say | They say it over there, that is, at eight, at nine and at ten. Here you will have to make up your own mind.
Good press for {A} | It was delivered in crates. In the lands of {A} the anchors are practicing the word beloved, and one of them can do it without laughing.
The weather likes {A} | Since yesterday the forecast over there ends with a compliment. It is not known who writes them. It is known who pays.
{A} has new friends | They read the news. Our colleagues over there send greetings, and one of them blinked twice.

[screens black] Society black amarant,pell 54 | Black screens under {A}
@
The lands of {A} go dark | A fault in the network, say the officials. All screens at once, at midnight sharp. It must be a very tidy fault.
No picture from {A} | Millions of people are looking at a black square tonight. They have begun to look at each other, and that is what worries the experts.
Where has {A} gone? | Not a single holoCan is lit in all those provinces. Nobody can remember that this has ever happened. We are not showing you the black, it is just black.
@ours
A short pause | {Me} has turned off the screens. The pyramid turns, the music plays, and a kind voice says that there is nothing to see.
Your holoCan is not broken | {Me} has only switched off what was in it. Please sit in front of it as usual. You will be told when you may look again.

[screens bend] Society gala table,pell 42 | {A} tells its own story
@ours
A quiet day for {A} | Every order was wise, and most of them were kind. The harvest is good, the soldiers are singing, and the mountains have never been higher.
All is well with {Me} | There were some rumors today. They have been collected and are being burned. Now to the horses.
Nothing but good news | {Me} has asked us to read this slowly. Nothing was lost today that had not already been given away.
@
Strange news from {A} | On their screens the sky is blue and nobody has lost anything. We have looked out of the window. It is the same sky.
{A} has a very good writer | Whatever happened to them this turn, over there it was a success. We have asked for the name of the writer. We pay better.
How they tell it at {A} | Planned, foreseen, and in perfect order. Our guests have raised a glass to a House that never has a bad day.

[screens bend failed] Net pirate table,pell 66 | The Society laughs at {A}
@ours > Net gala table
Nobody believes {Me} | The screens showed a quiet day. Every datapad showed the other one. Even the dogs are said to have looked away.
Two pictures of one day | On the left, what {Me} has told us. On the right, what happened. Our guests asked for a break, because of the laughing.
@
{A} is caught lying | The pictures were beautiful. They were also from last year. All the worlds have seen the real ones, and all the worlds are laughing.
The quiet day of {A} | So it said on their screens. Then somebody leaked the rest. The word quiet has a new meaning in the taverns.
Laughter from Mercury to Titan | {A} had the news rewritten and forgot to tell the eyewitnesses. They are on every datapad, and they have signed their names.

[screens steal] Net pirate helm 88 | The Rising steals the signal
@onus > Net mine_1 helm
This is not the Society Channel | You have two minutes. This is a mine. These people have never seen the sky, and they dig so that {Me} can turn on the light. Look at them.
You are looking at a mine | No music this time. A shift is fourteen hours, and the oldest man in the picture is thirty-four. {Me} will tell you that it is a film.
Do not turn it off | You cannot. For two minutes these screens belong to the people who built them. Ask {Me} what is under your floor.
@ > Net pirate table,pell
Two stolen minutes | In the lands of {D} a voice took the screens and showed a mine. We are not allowed to show it to you. It was very quiet, and nobody turned away.
A burning helm on every screen | {D} has lost its signal for two minutes. It is back, with a cooking program. The cook looks frightened.
Who was that on the HC? | {D} speaks of a fault. The fault had a voice, a helmet with spikes, and a very good memory for numbers.

[screens steal failed] Net pirate pell,amarant 52 | The channels cut a signal
@onus
{Me} keeps its screens clean | There was a flicker for one second. If you think that you saw a helmet, please report it, together with everybody who was in the room.
Nothing to see for {Me} | Somebody tried to put a picture on our screens. It was there for one second. You blinked. Everybody blinked. We have a list of those who did not.
Fast hands in our studio | Somebody tried to steal the signal of {Me}. A brave Green has pulled the plug. She will get a medal and a new plug.
@
One second of fire | A burning helm appeared on the screens of {D}, and was gone. Most people blinked. The rest are being asked what they saw.
Almost a voice | It took a breath, and then the channels of {D} cut it off. All evening people have been wondering what it wanted to say.

[public] Net pirate helm 96 | The Rising speaks
@
The Rising speaks | You were told that we do not exist. Here we are, on every screen that you own. You dig, you scrub, you carry. Count yourselves. Then count them.
Good evening from below | They call us a rumor. A rumor has just taken all the channels of the Society at once. We shall not be hiding any more.
No name, only a helm | Do not ask who speaks. A helm fits any head. We are in the mines, the kitchens and the engine rooms, and tonight we are in your living room.

[opening] Society address amarant 90 | An empty seat
@mars
Mars mourns its ArchGovernor | The seat in Agea is empty tonight. The Houses have sent flowers, and then they have sent for their generals. Keep calm, dear citizens, and keep working.
Agea has no master | The ArchGovernor is dead. The holoCans show the empty chair, with a candle on each side. Do not look at it for too long. Others already do.
Who will speak for Mars? | The old lord is dead, the bells have stopped, and the Houses have put on black. Under the black, says our tailor, they are all wearing armor.
@empire
The Sovereign is dead | The Morning Throne is empty, and no heir is accepted. The daily address will go on. It was recorded for many years ahead. Obey, work, be calm.
A candle on every screen | The Sovereign is dead. The Houses have sent their tears, and their fleets, to be on the safe side. Work begins at the usual hour.
An empty throne on Luna | The voice that said good morning to all of us is silent. It will still say good morning, from the archive. Everything else is open.

[end claim] Society throne amarant 100 | {A} rules
@ours
All hail {A} | The bells have not stopped since noon. {Me} has held {Crown} against everyone who came for it. Please stand up, wherever you are.
The chair has an owner | {Me} sat down, and nothing happened. No thunder, no trumpet. Then a servant moved the footstool, and everybody in the hall understood.
Long may {me} rule | So say the screens, the heralds and the coins, which were ready a week ago. The other Houses say it too, with one hand on the door.
@empire
A new Sovereign | {A} sits on the Morning Throne. The voice of the daily address will change tomorrow. The words will not.
@mars
A new ArchGovernor | {A} has held Agea against everyone. Mars has a master again, and the candles beside the chair have been blown out.
@
{A} takes the seat | Nobody is left who would say no. The portraits are being changed tonight, in every school, in every hall and in every mine.

[end conquest] Society throne amarant,harrow 100 | {A} stands alone
@ours
Nobody left but {A} | {Me} has outlived them all. The other thrones are for sale, and the only question left is which bells to ring first.
No more enemies for {Me} | The war room has been swept, and the maps are being rolled up. Somebody has asked what one does with so many flags.
@
{A} has no rivals left | One House at the table, and all the other chairs turned over. {Seat} is theirs, because nobody else is there to sit on it.
The last House standing | It is {A}. This channel has always said so, and by tomorrow morning it will have always said so.

[end standing] Society senate amarant,table 100 | The Senate names {A}
@ours
The Senate chooses {A} | Nobody had more friends, or fewer enemies who are still able to vote. {Me} stands first among the Houses, and we all stood up.
First among the Houses | It is {Me}. The Whites read the name aloud, and half of the Senate tried to be the first to stand. Several robes were torn.
The name on the paper | {Me}, it says, and nothing else. The paper goes to the museum. The losers go home, and our cameras go with them.
@
Applause for {A} | {Me} clapped as well. We have the pictures, and we have slowed them down, so that you can look at the eyes.
{A} wins the count | {Me} was on the list too, a little further down. The Whites read the whole of it, slowly, because nobody dared to interrupt.
The Senate has waited enough | It names {A} first among the Houses. There was applause, and some of it began before the name was read.
{A} is first | The Senate has counted lands, laurels and friends. The Whites have read out one name, and the others are looking at their shoes.

[end rising] Net uprising helm 100 | The Rising has won
@
Turn on every light | This is the voice you were told to fear. The Houses are finished. The lifts are going up, all of them. Come out and look at the sky.
The pyramid has stopped turning | They told you that it stands for ever. Look at your screen. Now go to your window, and look at what is walking down the street.
Good morning | That is all we wanted to say. Good morning. Nobody owns it any more.
""";
}
