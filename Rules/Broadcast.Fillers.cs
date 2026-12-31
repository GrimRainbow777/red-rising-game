namespace RedRising.Rules;

public static partial class Broadcast
{
    /// <summary>
    /// What runs when nothing happens, by channel: a headline, what is said, and what the Politico of the House has to say about it.
    /// {P} and {at} are some place of this map, and {Fav} is the House with the highest standing. The words claim, mine and late stand for programs that come with their moment, beside the news of the evening: somebody else claims the seat, the player does, or the Senate will soon decide. The word first is for the first evening.
    /// </summary>
    const string Programs = """
[Society]
@claim > throne amarant
{Left} and a chair | We have put a clock beside the empty chair. It runs for {A}. Viewers are asked not to call the studio when it ticks too loudly. | {A} claims {Seat} and has it in {Left}. Whoever takes {T} from them stops the clock.
The robe of {A} | It is being sewn, very slowly. The tailor listens to the war reports while he works, and he has not yet asked for the length of the sleeves. | {A} claims {Seat} and has it in {Left}. Whoever takes {T} from them stops the clock.
Who still says no to {A}? | We have asked at every great door. Two were opened, one of them by mistake. The others are thinking, and we could hear them think. | {A} claims {Seat} and has it in {Left}. Whoever takes {T} from them stops the clock.
A portrait in every school | It is already printed, with {A} on it, looking far ahead. The packages may be opened in {Left}. Some teachers have shaken them. | {A} claims {Seat} and has it in {Left}. Whoever takes {T} from them stops the clock.
@mine > throne amarant
{Left} for {A} | The choir is practicing in the next room, only the first verse. The second one is to be learned when it is certain. | You claim {Seat} and have it in {Left}. If you lose {T} or too many provinces, the claim is over.
A candle for every turn | {Left} from now {A} may sit down. The candles beside the chair are long ones, says the Copper who bought them. He likes to be careful. | You claim {Seat} and have it in {Left}. If you lose {T} or too many provinces, the claim is over.
All eyes on {T} | {A} holds it, and must go on holding it. Our crew has rented a window with a view, and has been asked to pay in advance. | You claim {Seat} and have it in {Left}. If you lose {T} or too many provinces, the claim is over.
How to bow to {A} | A short course for everybody who did not think of it before. It takes {Left}, and so does the claim. Please leave some room between the rows. | You claim {Seat} and have it in {Left}. If you lose {T} or too many provinces, the claim is over.
@late > senate table
The Senate sharpens its pencils | In {Left} it names the first among the Houses. Our four guests have written the name on a slip of paper. There are five slips. | When the match ends without a Sovereign, the strongest House wins. Provinces count most, and then worlds, standing, loyal Colors and reforms.
Place your bets | Who will be first in {Left}? Three of our guests say {Fav}. The fourth says it too, but he had to be asked twice. | {Fav} has the highest standing now. The Senate counts provinces before it counts friends.
The last speeches | {Left} until the Senate counts, and suddenly every House has always loved every other House. Our guests have kept the old recordings. | When the Senate decides, provinces count most, and then worlds, standing, loyal Colors and reforms.
What does a vote cost? | Nothing, of course. That is the joke with which our evening begins. In {Left} the Senate decides, and the flower shops are empty. | When the Senate decides, provinces count most, and then worlds, standing, loyal Colors and reforms.
A chair is being dusted | The Senate has sent for a ladder, a cloth and a list of names. It reads the list in {Left}. The dust, we hear, was considerable. | When the Senate decides, provinces count most, and then worlds, standing, loyal Colors and reforms.
@mars > address throne
The daily address | The Sovereign greets the worlds. Today: why obedience is freedom, and why sacrifice hardly hurts. Please stand up, wherever you are. The holoCan knows. | It is recorded on Luna once a week. On Mars it is cut a little, and what is cut out is usually Mars.
@empire > address throne
The daily address, from the archive | The late Sovereign greets the worlds. Obey, work, prosper. The recording is some years old, but nothing in it was ever new. | There are enough recordings for thirty more years. Somebody had planned ahead.
The Sovereign smiles again | By popular request: the most beautiful smiles of the late Sovereign, with harp. Schools close one hour earlier so that everybody can watch. | Nobody requested it. The Board counts who switches off, and this House knows a good deal about the Board.
@ > terraform amarant
How the desert became a garden | Part ninety of our great film about the taming of the worlds. The hero plants a tree. The tree grows for four hours. Do not miss it. | In the deep mines of Mars the film stops after the storm. The part with the tree is shown only above the ground.
First Rain | An old film about the brave engineers who brought rain to a dead world. The rain is real. The engineers are actors, and they caught colds. | The Reds who dug for it are named at the end, all together, as others.
Two hundred years in two minutes | Ice melts, seas rise, forests run up the hills. The music alone needed eighty violins. Teachers are asked to switch off the sound before the questions. | A child asked who had carried the water. The teacher has been moved to another school.
@ > advert pell
Head down, broom up | Our little school of manners for lowColors. Tonight: how to leave a room backwards without bumping into anybody. Bring your own broom. | It is the most watched program on the lower levels. They laugh at it, all of them, at the same places. The Board has not noticed.
May I look a Gold in the eye? | No. That was the shortest part of our series. In the next one we ask whether a Copper may sit down first. That one is longer. | The makers of the series have received nine thousand letters from Coppers.
Fourteen Colors, one song | A choir of all the Colors sings about its place. The Golds stand on the top step, the Reds on the lowest. You can hear the Reds best. | The song has been cut since. The Reds had begun to sing louder in the third verse.
@ > weather pell
Dome weather for {P} | Tomorrow {at}: mild until the shift ends, then rain on order. The upper levels keep the Sun until eight, because somebody has paid for it. | The lower levels never get a forecast. They have learned to look at what drips.
It will be a fine day {at} | The weather office has decided it, unanimously. Whoever sees a cloud is asked to report it with the time and a description. | Four clouds were reported yesterday. Two of them were arrested, says the joke in the chancery.
@ > market lorne
The market bell | Silk is up, wine is up, and people are a little down. I have bought grain, my friends. One should not ask why I have bought grain. | Hollen bought it three days before anybody else. Find out who her friends are.
What does a legion cost? | More than last year, less than next year. My advice to young Houses is to buy early, and to bury thriftily. Sorry, to budget. | The slip of the tongue was in the script. It sold twice as many papers.
Helium-3 for beginners | You put it in, and the worlds go round. You take it out, and it gets dark. Whoever owns it always has friends. That was already the whole lesson. | A Silver earns more with one hour of this program than a mine with a week of digging. The mine does not watch it.
@ > ceremony amarant
The Laurel of the quarter | We visit the happiest mine {on}. Sugar, cinnamon and a dance in the Common. The other clans look on and are happy for them. | The winners were known before the quarter began. The sugar is old stock from the garrison.
@ > advert amarant
The Board of Quality Control and you | A film for the whole family. A good citizen has nothing to fear, and a bad one is not in the film for long. | Watching it is voluntary. Attendance is taken.
Fill in form ninety | A Copper with a warm voice explains it, box by box. In box seven many people write their name. That is wrong. It costs them a year. | Box seven asks for the name of a neighbor.
@ > senate table
Can one love too much? | A House, a ruler, a rule. Four guests discuss whether loyalty has an upper limit. They agree after six minutes, and then they praise each other. | One of the four wanted to say something else. He has not been invited again.
@ > address amarant
Good night, says the pyramid | It turns once to the left and once to the right, and a kind voice counts the lights that are still on in your street. | The number is correct. It is correct in every street.
@ > ceremony pell
Child of the month | He is seven, he knows every ruler since the Conquering, and he has reported his uncle. A round of applause. The uncle could not come. | The uncle had hidden a radio. The child had thought that it was a present.
@ > relief amarant
Ten years of soup | A great House gives, and the poor are photographed. We show the most touching bowls. The spoons were only lent, please hand them in at the exit. | The soup cost less than the film about the soup.
@ > gallows table
Crime and good manners | A thief has said sorry, and it was very well put. Our guests give him nine points out of ten. The sentence is spoken after the break. | The guests know the sentence before the program begins. So does the thief.
@ > mine amarant
Pioneers, we thank you | Brave men and women under the rock, they are making a dead world ready for all of us. Wave to the camera! It cannot see you, but wave. | This one is only shown in the mines. It is filmed in a garden, with the sound of wind added.
@ > senate table
The good old days | Were they better? Yes, say all four guests. When were they? There they cannot agree, and so the program had to be extended. | The guests are paid by the minute.
@ > reform table
Should one ask questions? | One of our guests thinks so. The other three look at him for a while. After the break there are three guests, and the talk becomes much warmer. | The fourth guest is well. He now writes for the weather office.

[Legions]
@first > legions harrow
Artillery at a funeral | {N} great Houses have come to mourn, and each of them has brought its legions, out of respect. I have never heard so many boots walk so quietly. | Nobody is at war yet. Between the great Houses lie the provinces of the minor ones, and those will be the first to go.
Only a precaution | So say the generals of {N} Houses, one after the other. I have been a soldier for a long time. I have never seen a precaution go home again. | Nobody is at war yet. Between the great Houses lie the provinces of the minor ones, and those will be the first to go.
@ > legions harrow
Soup of the legions | I taste my way through every mess hall {on}. Tonight one with real carrots. I had tears in my eyes. The cook wants to stay unnamed. | The carrots were bought for the program. They went back into the crate afterwards.
Letters home | A young Gray writes to his mother. He is fine, the food is good, and he has seen the sea. The rest of the letter is a black bar. | The black bar is there in every letter. The censors have stopped reading and simply use a ruler.
Twenty years and out | An old sergeant tells how he waited for his pension. It is a comedy. There are three more parts, and then the money has still not come. | It is popular in the barracks, and more bitter than the makers know.
Know your boots | Left, right, and what is under them. I explain how to get through a winter with one pair, and through a campaign with two left ones. | The army has a million left boots in store. It is known who sold them.
@ > legions harrow
Your legion needs you | Good food, a warm bed, and all the worlds for nothing. Sign here. Sign quickly. If you can read what it says below, you should become a Copper. | Below it says twenty years. Recruits come mostly from the poor corners of Earth, whole families of them.
@ > battle harrow
The Conquering, part four hundred | The iron ancestors take Earth again, as they do every week. This time with more smoke. My grandfather was in it, as smoke. | The losers are played by prisoners. They are not told how it ends.
The last gate | An old war film. One Gray holds a gate against ten thousand. In the second part they notice that it was the wrong gate. | The second part was forbidden for thirty years.
Battles that were nearly won | Tonight: a very good plan, a very thick fog, and a general who is not here to defend himself. I was there. I was the fog. | Harrow lost half his face in that fog. He never says so.
@ > triumph amarant
Great Triumphs, shown again | White horses, red petals, and the crowds of long ago. Count how often the same woman faints. We counted nine times. | She was paid each time. She now owns a house {at}.
@ > ships harrow
Know your warships | How do you tell a destroyer from a torchShip? By the noise, says the old hand. After that you will not hear the difference any more. | The Academy uses this program in the first year. It is embarrassed about it.
Night watch on the bridge | Eight hours in the life of a Blue. She looks at a number. The number changes. She says that it has changed. Our most honest program. | It has the best ratings of all on ships, and none anywhere else.
Bring your ship home | A quiz for the whole crew. Question one: your engine is on fire. Do you call an Orange, a Yellow or your mother? | Every ship in the fleet has a betting list for it.
@ > base harrow
A fort of one's own | We visit a garrison far away from everything. They have painted the wall. Yesterday they painted the other wall. Morale is reported to be good. | They have had no enemy for eleven years, and no mail for two.
@ > docks harrow
The man who packs the shells | Every starShell is folded by hand, by an Orange, in eleven minutes. He has folded nine thousand. He has never asked how many came back. | He did ask, at the end. It was cut.
@ > boarding harrow
Doors, and how to open them | A leechCraft pilot explains it with an orange and a spoon. In the second half we eat the orange. A program for the whole family. | It is used for training by three Houses, and since last year by this one.
@ > ceremony harrow
Medals and how to shine them | With ash, spit and patience. I have three. One is for courage, one is for being on time, and one was in a drawer when I moved in. | The one for courage is real.
@ > rain harrow,amarant
What is an Iron Rain? | A tube, a shell, a prayer, a push. That is how one explains it to children. Then one gives them something sweet and changes the subject. | Half of the volunteers have seen this program. They were between six and ten years old.
@ > gallows harrow
Tinpots | A comedy about two Grays who guard a door. Nobody ever comes. In the last part somebody comes, and they salute, and it was the wrong man. | The real door guards have asked for a pay rise. They quote from the series.
@ > ice harrow
Winter camp | How do you sleep at the end of the world? In turns. I spent four nights with recruits in the snow, and I still say thank you to every stove. | One of the recruits was an Obsidian. The film does not say that he carried two of the others home.
@ > legions table
Whose turn is it? | Four experts look at the map and say which House will attack next. They were wrong on every evening of this season. Tonight they are very sure again. | They are told what to say. It is worth noting who tells them.
@ > legions harrow
The war in ten objects | Object four: a spoon. Object five: the other half of the spoon. A quiet program for people who were there. | It had been planned as a funny one.
A song for the march | Forty voices, eight hundred verses, one foot in front of the other. The clean version. You will notice, it is very short. | The full version lasts from Argyre to Agea.
@ > ships harrow,table
How far is far? | From Luna to the Rim, and every week of it looks the same. We counted the stars out of the window. Somebody had done it before and had scratched the number into the glass. | It was a real ship on a real run. Two of the crew were married by the end of the film.
@ > boarding harrow
What a soldier carries | A rifle, a spoon, a picture and a stone from home. Forty kilograms, and the stone is the last thing that anybody throws away. | The stores have added up the stones. For the weight of them the fleet could carry another meal for everybody.

[Circuit]
@first > gala pell
Who wears black best? | {N} great Houses in one hall, my dears, and not one wet eye. {Fav} came late, which is the only way to come. I counted more razors than wreaths. | They were not there to mourn. They were looking at each other, and at you. Your rivals are {Rivals}.
The funeral of the season | The wreaths, the veils, the glances! {N} Houses stood around the coffin, my dears, and every one of them stood nearest to the door that leads to the chair. | They were not there to mourn. They were looking at each other, and at you. Your rivals are {Rivals}.
@ > circuit flamma
Evenings in the Bleeding Place | The best cuts of the season, my darlings, and I do mean cuts! Bring a cushion, bring a friend, and do not bring anybody with a weak stomach. | The arena belongs to a bank. It earns more from the wine than from the blood.
The perfect left | We look at one single stroke for a whole hour. From above, from below, and from the point of view of the one who did not see it coming. | It is watched in every fencing hall. This House has two people who take notes.
Who is the fairest razor? | You have voted, my darlings, and how you have voted! Some of you voted nine hundred times. I have read your letters aloud to my mirror. | The vote was bought. It always is. It is only interesting who paid this time.
A cape for every wound | What does one wear to be stabbed? Dark red, darlings, always dark red. I show you nine capes and one mistake. | The tailor in the program works for three great Houses, and he hears a lot.
@ > drama pell
Hearts of the High City | Part six hundred. Lavia finds out that her maid is her sister and that her sister is a Copper. She faints upwards, because it is on Luna. | Half of the Society was late for work on the day of the wedding. The Silvers have worked out what it cost.
The heir and the harvester | He is Gold, she is a Brown, and there is a great deal of wheat between them. Of course it ends badly. We are a decent channel. | There is a second ending. It is passed around on datapads.
The laughing cellar | Three Browns, one kitchen, and a master who never comes down the stairs. You will hear laughter. It is recorded, so please do not worry. | The recording is forty years old. Most of the people who laugh on it are dead.
Knives and candles | A night at an old castle, eleven guests, ten beds. Who did it? Write to us. The first right answer wins the eleventh bed. | The writer of the series dines with the high families. Some of them have asked him for changes.
@ > gala pell
Who wore what | One staircase, two hundred capes. Somebody came in blue, my dears. In blue! I have to lie down, and then I shall tell you who it was. | The seating plan of that evening was worth more than the capes. This House has a copy.
The table of the week | Quail, figs, and a swan that is not a swan. We cook what the high families eat, and you may smell it. A small extra charge is taken. | In the low quarters they watch it during supper. Nobody can say if that helps.
A walk with the well-born | Today we walk behind {Fav}, at a respectful distance. Look how the shoulder moves! That cannot be learned. I have tried. | They knew that they were being filmed. They took the long way round, past the hospital they had paid for.
Seven kinds of bow | From the nod to the collapse. For guests who are not sure whom they have in front of them, we recommend the fourth one, with a small cough. | The Coppers in this House practice in front of it every morning.
@ > advert flamma,pell
A face like in the serials | New chin, new nose, new cheekbones. The carvers of {P} are happy to see you. Please bring a picture of whoever you would like to be. | Four people in the same street look like Lucien Pell. He has moved away.
The scent of victory | Smoke, leather and a hint of iron. One drop behind the ear, my darlings, and the whole hall steps back. By appointment only. | It was developed for horses, to keep the flies off.
Teeth like the Citadel | White, tall and closed to visitors. Brush with marble dust, as the great ladies do. Not for lowColors, who need their teeth for eating. | The dust comes from a quarry that belongs to the presenter.
@ > drama flamma
An evening at the opera | She dies in the first act, he dies in the second, and in the third everybody else gets a turn. I cried so much that I was asked to leave. | The house in Vienna was half empty. The tickets had been bought, all by the same person.
@ > gala pell
The mirror of the high families | Who sat beside whom, who did not, and who changed the place cards. I have a list, my dears, and I have hidden a copy of the list. | The copy is not hidden well. It lies in this House, in the second drawer.
@ > duel flamma
Old scars tell stories | Nine Peerless, nine faces, nine evenings that went a little wrong. I may touch one of the scars. It is the high point of my career, darlings. | One of the nine scars was put on with paste. Everybody in the studio knew, and nobody laughed.
@ > guest pell
At home with a great House | They have asked us to take off our shoes. A bedroom, a second bedroom, and a door through which we may not go. What a lovely door! | The door was painted on the wall the day before. Somebody has a sense of humor.
@ > oath pell
How to kneel at a wedding | Slowly, and never on a cape that is still being worn. Two families become one, and four lawyers become rich. Handkerchiefs will be passed around. | The bride has asked for asylum on Europa. It is not part of the program.
@ > circuit flamma
Little razors | Children with wooden blades, my darlings, and what footwork! The smallest one bit the referee. I see a very great career in front of her. | Two of the children were enrolled at the Institute after this program. One of them had been picked by us.
@ > gala flamma
Pixie or Peerless? | One has a scar and the other has a stylist. Guess who is who, and win an evening with the one you guessed wrong. | The Peerless in the program was an actor. The real ones do not go on programs like that. They watch them, in secret.
@ > drama flamma
My life in nine mirrors | The first part of my memoirs, my darlings! It ends when I am four years old, and already the jealousy, the lights, the shoes. | The memoirs were written by a Copper on the third floor. He has never met her. He says that it was easier like that.
@ > market pell
The auction of the season | A comb, my dears, one single comb, and nine families want it. By midnight two of them no longer speak to each other. The comb has a tooth missing. | It is an ordinary comb. The seller needed a reason to have nine families in one room.
@ > guest flamma
Breakfast with a champion | One egg, one razor, no conversation. I asked about love, and the egg was cut into forty slices. My darlings, I have never been so well entertained. | The hand shook a little at the thirtieth slice. This House has made a note of it.
@ > ash pell
What to wear in the ash | Gray is out, my dears, because everything is gray anyway. We walk with a veil, a lantern, and one very bright glove. The other glove stays at home. | The fashion comes from below. They wear cloth over the mouth there because they have to.

[Net]
@first > throne table
A microphone under the chair | For nine hours one hears nothing. Then a step, a cough, and somebody sits down, very quickly, and gets up again. We would give a lot to know who it was. | Everybody would like to know it. It was one of {N}, and each of them has asked who the other ones were.
The last words of a great man | The doctor has written them down, and the doctor cannot be found. Half of the holoNet knows them already. No two people know the same ones. | The doctor has left with three trunks. It is not known who paid for the ship. It was not this House.
@ > refuge pell
Things found in a walnut crate | A shoe, a map without names, and a letter to a mother. No sender. It was on the holoNet for an hour, and then there was only the walnut. | The map shows an air shaft. It has been copied and put in a drawer.
A lamp where there is no house | A pilot has filmed it from the night boat. It is somewhere {on}, it blinks, and it blinks in a rhythm. Our letterbox is open. | It is a smuggler with a loose wire. Or it is not. A man has been sent.
Overheard in a lift | Two Coppers, forty floors. One says that he only signs. The other says that he only stamps. Then nobody says anything until the ground floor. | The recording has been shared four million times. Nobody has laughed at it, and that is strange.
@ > senate_1 pell
Dogs that look like senators | You have sent them in, and we have looked away for as long as we could. Number nine has had to be removed by order. | Number nine has offered this House a bribe. The senator, not the dog.
@ > place_33 pell
The cat of Hildas Station | It sleeps on the radio mast. For three hours nobody could reach the Rim, and nobody had the heart to wake it. Look at those paws. | During those three hours two fleets passed the station without being reported.
@ > pirate table
The voice of the machine room | A comedian without a name does all the voices of the Senate. He does them from inside a boiler, one can hear it. Please do not look for him. | He is being looked for. He is a cleaner in the building of the Board.
@ > black helm
Eleven seconds | Black screen, breathing, and somebody who says good night to all those who are still on shift. Nobody knows who it was. It was kind. | The Greens have traced it as far as a laundry. There it goes down.
@hidden > pirate pell
A mask is not a crime | A picture of a helmet with spikes is going around. It is only a game among children, says the Board. It has forbidden the game. | The first ones were painted in the mines. Those children are not playing.
@known > uprising helm
Read this and forget it | How to open a door that is locked from the outside. How to stop bleeding with sugar. How to hum without moving the face. Good luck out there. | It is good advice, all of it. The guards of this House have been told what it means when somebody hums.
@known > uprising helm
Names, read slowly | No picture tonight, only names, one after the other, for an hour. If you know one of them, light a lamp. | From the citadel one could see the lamps. It took some time to count them.
@ > ash pell
The other weather | On the HC it was sunny {at}. We have looked out of the window for you. It was raining ash, and somebody had hung out the washing. | Two pictures from the same hour, side by side. The Politico has kept both.
@ > strike harrow
Recipes for the eighth day | What can you cook when there is nothing left? Soup from peel, soup from stones, soup from the memory of soup. With comments from all the worlds. | A good way to find out where the food is running short. The Politico reads the comments first.
@ > guest pell
Wanted: a room, any room | Two adults, one child, no questions. Papers are being arranged. Please answer with the picture of a flower. | There were six thousand flowers by the evening. Somebody will have to look into gardeners.
@ > place_22 harrow
Left behind on the night tram | Two umbrellas, a wooden leg, and a bag full of keys with numbers on them. The keys fit nothing up here. The bag has been collected by three different owners. | The keys fit a row of lockers in the old tunnels. The lockers are empty now.
@ > relief pell
A stranger paid for the bread | At nine bakeries {on}, on the same morning, for everybody in the line. No name was given. The Board is looking for a motive. | It was a Silver who is dying and does not want it known. This House knows it now.
@ > guest harrow
A soldier says sorry | He does not say for what. He looks into the lens for a minute, then he takes off the gloves, and then the picture stops. Seen nine million times. | He was one of ours. He was not at the roll call this morning.
@ > plague table
Which cough is it? | A Yellow without a license looks at your pictures. No papers, no price, and hardly any jokes. Queue in the comments, please. | She works on the seventeenth level and sleeps four hours. The clinic of this House could use her.
@ > market lorne
What a Sigil costs | Only for information, of course. A new pair costs a house, a bad pair costs a hand. My friends ask me to say that they never said anything. | The prices are right. That is what is worrying about it.
@ > terraform table
Is the sky painted on? | A miner asks, and thirty thousand answer. One of them says that he has seen it, and that it is too big. He has been removed. The question is still there. | He was a Red from the first township. He had been upstairs for one hour, to carry a piano.
@ > mine harrow
A lullaby from the ninth level | A mother sings, and behind her you can hear the drills. They keep the beat. Somebody has put it on the holoNet. The Board has not yet found out what is wrong with it. | It is the forbidden song, half as fast. The Politico noticed it at the third hearing and has told only you.
@ > bribe table
Guess who paid for this | A villa, a boat, a small forest. Our viewers match the pictures with the salaries. It is a game, and nobody is meant. | Three of the villas belong to people of this House. They have been spoken to.
@ > docks harrow
How many crates fit in a fog? | A camera forgot to switch itself off at a pier. Forty crates in, fifty-one crates out. A beautiful fog, by the way. | The eleven crates were blankets, bandages and flour. No weapons. It makes one think.
@ > market table
What is really in the wine | A Brown who has poured it for thirty years reads out the list. He stops at the ninth word, because he has to laugh. Then he pours himself some water. | He served in four great Houses. He can also say who sat beside whom, and that is what the Board is worried about.
@ > legions harrow
Numbers from a night watch | A voice reads numbers, very slowly, every night at two. They are not coordinates and not a code. We have checked. They are service numbers. | They belong to Grays who were reported as missing. The voice has read four thousand of them and has not said one name.
@ > ships harrow
Who turned the ship around? | For eleven minutes a whole destroyer flew the wrong way. The log says that nothing happened. Four hundred people have seen nothing, and all in the same words. | There was a lifeboat out there, and an order not to look at it. Somebody on the bridge looked.
@ > treaty pell
The party after the party | When the last guests have gone, the cooks sit down at the long table and use the good forks. Eleven seconds of it, and nobody in it looks at the camera. | They drink to each other and use the names of the hosts. The one who plays the host is very good.
@ > gallows pell
A list on a wall | It hung there for one hour and then it was painted over. Whoever comes past at noon, when the Sun stands right, can still read it through the paint. | There are forty names. The painter used very thin paint, and he has been asked why.
@ > ceremony table
Speeches with the sound off | We watch the great speeches without a word, and look only at the hands. My colleague says that he will never listen to anybody again. | The hands do say more. Our own were in the program, twice.
@ > docks_1 harrow
How to be nobody | Walk slowly, carry a ladder, and look a little annoyed. Nobody has ever stopped a person with a ladder. This was a film for my grandmother. She has a ladder now. | Two guards were asked about it. They remember the ladder.
@ > refuge flamma
The fight they never showed | No marble, no White and no names. Two people in a cellar, for bread. I should not talk about it, my darlings. I could not talk for an hour after it. | The winner gave half of the bread to the loser. That is why it was forbidden.
@ > pirate table
The wrong subtitles | Somebody writes new words under the speeches of the high families. We are not amused, my colleague says. He says it with a cushion in front of his face. | The writer is good. This House has been quoted twice, and both times it sounded more honest.
""";

    /// <summary>What is said while the screens are black. Nobody says it, it only stands there.</summary>
    static readonly string[] Dark =
    [
        "The pyramid turns. A choir hums. There is nothing to see, and it can be seen on every wall.",
        "A fault in the network. The technicians have been thanked in advance.",
        "No picture. In the streets people have begun to describe to each other what they are not seeing.",
        "Please stay calm, says the writing under the pyramid. Nobody had been worried before.",
        "The holoCans hum in the dark. Children ask where the people in them have gone.",
        "This program comes back as soon as there is something that you may know.",
        "A black square, four times on every holoCan. The bars are full, and everybody talks at once.",
        "Quiet music for quiet citizens. It is always the same piece, and it has no end.",
        "The pyramid turns to the left today. Yesterday it turned to the right. People have noticed.",
        "Nothing has happened. If something has happened, it will not have been here.",
        "The screens are being cleaned from the inside. Thank you for not touching them.",
        "Somewhere a voice is still reading the news. The room it sits in has no microphone any more.",
    ];
    /// <summary>What an anchor says when every other word about it has been used up.</summary>
    static readonly string[] Quiet =
    [
        "Our crew is on the way. Until it gets there, we show you a picture of the place at a better time.",
        "We have reported about this before. The facts have not changed, only the smile with which we read them.",
        "Those who missed it yesterday can see it today, and those who saw it yesterday may close their eyes.",
        "It is the same story, dear citizens, and it has the same ending. Please act surprised.",
        "Nobody can say that we did not say it. We are just saying it once more, with other music.",
    ];

    /// <summary>What runs between the news on the ticker.</summary>
    static readonly string[] Slogans =
    [
        "Order above, work below, peace for all", "Every Color in its place", "Your work feeds the worlds", "Report what you hear. Hear more", "A quiet street is a happy street", "Dig deep, sleep well", "Order is love", "The Society sees you",
        "Clean hands, clear Sigils", "Ask nothing twice", "Be punctual, be proud, be brief", "One pyramid, many stones", "Silence is also a service", "Your neighbor may need our help", "Sigils must be visible at all times", "Whoever asks for less has more",
    ];
    static readonly string[] Trifles =
    [
        "Lost: one white glove, left hand. No questions asked", "FauxWar tonight: the home team is said to have won", "Lift nine is working again, please do not all come", "Rain in the upper levels has been moved to Thursday", "The opera is sold out, also the seats behind the column",
        "The price of candles is rising. Nobody knows why", "A swan has escaped. Do not feed it, it belongs to somebody", "The museum of the Conquering is free today for whoever can hum the anthem backwards", "Bread queue nine now begins in street eleven",
        "Horses: Thunder before Marble Lady. Thunder is said to have had help", "Found: a scythe. The owner is asked to come in person", "The Board wishes everybody good health and will check it", "Winner of the poetry prize: a poem about the jury",
        "Moving pavement four runs backwards today. Please face the other way", "A Copper has smiled. It was a mistake in the form", "Bloodchess: White gives up. The player, not the priest", "Please do not hum in the lifts", "The daily address was one minute shorter. Experts are looking into it",
    ];
    /// <summary>What the Rising writes on the ticker while it has the signal.</summary>
    static readonly string[] Shouts = ["Who digs, and who eats?", "The sky was always there", "Count yourselves. Then count them", "They can switch this off. Not you", "Your number is not your name", "Keep the bread, leave the queue", "Look under the floor"];
}
