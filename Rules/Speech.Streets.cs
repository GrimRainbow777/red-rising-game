namespace RedRising.Rules;

public static partial class Speech
{
    /// <summary>
    /// What people in the streets say, by Color. A line that starts with @ says when the lines below it fit: every word of it must be true at once, see Speech.Around.
    /// "any" always fits, and "calm" fits wherever nobody fights, strikes or rules by rebellion.
    /// </summary>
    const string Streets = """
[Red]
@calm sky
They say it's fine weather. I say weather's manic. Water just falls on you, for free.
I swept this whole street before dawn. You're welcome, the lot of you.
@any
Red hands, black lungs, and a song nobody asked for. That's us.
Don't gawk, man. Bloodydamn rude, that.
You want to know the time? It's shift.
My gran said the mist in the Vale smells of bread. I say she was hungry.
Technically speaking, that's not my cart. Technically, I'm only leaning on it.
@calm
Seventh day pays. Eighth day we count what's gone.
Wed at sixteen, father at seventeen, tired ever since. Best years a man can get.
Sing it lower. There's a Gray at the corner and he's got ears.
New boots! From a dead man, but new to me.
My brother dances like a drill with a loose bit. Come and see tonight.
@mine
Watch your gob and watch your step. The shaft takes whoever talks and walks.
Two inches of frysuit and a prayer, that's all there is down there.
The gas pocket whistles before it goes. If you hear it, you've still time to be sorry.
Helldivers get the cheers. The rest of us get the dust.
Mind the pitvipers. They like a warm boot, same as you.
@under
They say up top it's all poison and dust. Then who keeps sending the bill?
We're the first, my da says. We dig so that others can breathe. Makes you stand straight, that.
The Laurel's ours this time. I said it last time too, aye.
Silk's in the nets again. The spiders don't know what a quota is, lucky squabs.
A bit of light, a bit of swill, and the pipes playing. What more's there to want? Don't answer.
Weigh it again! I hauled that out with my own back, and I can count.
@low
Four to a bed, and I'm the one by the wall. Coldest wall in the worlds.
Water's back on. Fill everything. Fill the boots.
The tram's for people with somewhere to be.
@port
We load it, Orange welds it shut, and some Copper says he shipped it.
Heavy? Everything's heavy, till they tell you what it's worth.
@works
That lamp's been on since I was a lad. I'm told night is lovely.
Careful, that's hot. Everything's hot. That's how you know we're working.
@fields
Ground gives back what you put in. Only thing I ever met that does.
First time I saw the sky I sat down. Just sat down, right there in the beans.
@high
Head down, broom up. Nobody sees a broom.
One of them dropped a glass and never looked. It cost more than my street.
@strike
Tools are down. Let them dig it themselves and see how prime their hands look.
No bread, no helium. That's a sum even a Gold can do.
We're not shouting. We're just sitting. You'd be amazed how that scares them.
My da never once put his drill down. Look what it got him.
@slow
I'm going as fast as I'm fed.
Drill's a bit dull today. So's yesterday's. Must be going around.
@rebel
Bit of red paint, bit of nerve. Look at that wall now!
I slept in a bed with posts last night. Hated it. Going back tonight.
Nobody told me what you do the day after. So I'm sweeping. Free sweeping.
They built the gates to keep us down. Turns out gates shut both ways.
@uprising
Get inside, get the wee ones inside, and don't run where they can see you.
I counted us this morning. I don't want to count again.
@siege
Head down! It's their war, but it's our roof.
Lion, eagle, fox. When it falls on you, it's just rock.
@brutal
There's somebody I know went down one night and never came up for air. Somewhere they don't ask your number, the wife says.
They've put the quota up again. There's no more hours in a day, I've looked.
My boy's thirteen and coughs like sixty. Quota, they say.
@merciful
Half shift and full bowl. I don't trust it, but I'll eat it.
Somebody up there remembered that we sleep. Don't say it loud, they'll fix it.
@bitter
They don't know our names. We know theirs. All of them.
Smile? I'm saving it.
@afraid
Eyes on the ground and yes to everything. That's how you get old here.
Not here. The wall's got a Gray in it.
@loyal
The House sent a doctor. A real Yellow, with a coat. I nearly fainted before he touched me.
I've had worse masters. That's as sweet as it gets, so write it down.
@rising
There's a new song. No, I won't. Not till you tell me who your clan is.
A scythe on the wall by the pump. Fresh, too. I didn't see it and neither did you.
@black
Screens are dark three days. So now we have to talk to each other. Their mistake.
@bend
Screen says the harvest's up. I'm standing in the harvest. It isn't.
@plague
Fever on level six, they say. Funny fever. It stops the day you make the quota.
They gave my cousin the cure for forty extra sacks. I never met a sickness that could count.
@vipers
Never seen that many vipers in one tunnel. Like somebody tipped out a sack.
@gas
New folk moved in across the way last night. They don't sing. Nobody's seen the old ones go.
@lykos
You'll not find a better reel in all the south. Nor a colder one.
We dance in Lykos because it's that or freeze.

[Gray]
@calm sky
If it's raining, it's training. If it's not, somebody's called for rain.
@any
Move along. I'd come with you, but they pay me to stand.
Twenty years, they said. I asked if lunch counts.
My sergeant has a saying, but there's a child present.
Nothing to see. I've been looking for six hours, so I'd know.
Boots, belt, baton, bad back. Full kit.
@calm
Quiet day. I hate those. The paperwork finds you.
I've been to four worlds. They've all got this corner.
The new officer reads poetry to us before drill. We've asked for combat instead.
My old man served twenty years and got a pension. The pension got lost. We bury it every spring.
They gave me a medal for that. I'd asked for socks.
@mine
I guard Reds from getting out and snakes from getting in. The snakes complain less.
Down here you get coffee, the dark, and a very good idea of what your sergeant had for dinner.
@under
Three years since I saw a cloud. I've got a drawing of one.
@port
Anything to declare? No? You look like a man who's about to remember something.
I count crates. Then a Copper counts them. Then there's one less crate.
@high
They walk past me like I'm a lamp. I have been told that I'm the taller one.
I opened a door for a Gold and got thanked. I've written home about it.
@palace
My back's been straight since dawn. It thinks it's a wall now.
@citadel
Purple cloak, black boots, no opinions. The purple's the hard part to clean.
We guard the chair. Who's in it changes. The chair's never been any trouble.
@barracks
Left, right, left. It's not philosophy, and that's the beauty of it.
The food's better before a battle. If you see cake, write to your mother.
Legion's a family. You don't pick it, it's loud, and somebody always owes you money.
@low
Third floor, second door, crying child. It's always the third floor.
I grew up two streets from here. Same smell. They've put in a lamp, though.
@strike
They're sitting down, we're standing up. By sunset I'll be on their side about that.
Orders are to look firm. I'm looking firm. My feet are negotiating.
@slow
Double shift for me, half pace for them. Somebody's doing well out of it, and it isn't a tinpot.
@siege
That was close. The next one's got my name spelled right.
If they give you a shovel, dig. If they give you a flag, dig faster.
Good news is we're not surrounded. Bad news is that's the only news.
@rain
I looked up and the sky was full of people. Nobody trains you for up.
@uprising
They had hammers. We had shields. I still wouldn't call it a fair day for anybody.
@rebel
Took the badge off. Neck feels cold. Don't look at me like that, I live here too.
I was off duty when it changed hands. I've decided to stay off duty.
@war
New war, same soup.
They read us the reasons. It took an hour, and the enemy's reasons are just as long.
@truce
Truce means they shoot at us with their eyes.
@empty
You're looking at the garrison. Yes. Me. I've asked for a hat.
@bitter
The pay's late, the boots leak, and the speech was on time.
Ask me again whose side I'm on after dinner. If there's dinner.
@loyal
Paid on the day. In full. The lads thought it was a trap.
I'd follow this House through a door. I'd want to know about the door first.
@afraid
Everybody's very polite in the mess hall lately. I miss the shouting.
@rising
A lass sold me a pie and called me brother. I checked it for wires. Good pie.
Hidden cells everywhere, they say. I can't even find my sergeant.
@black
No news, no weather, no gravcross scores. It's the gravcross that'll do it.
@triumph
Six hours in dress armor, and I got a petal in my eye. Glorious.
@ice
Rule one out here: when the big ones stop singing, stop walking.
Issued one coat. Wearing three. Ask me no questions.
@hildas
Three weeks out from anywhere. We've named the rocks. We've fallen out with some.
@ceres
We're guarding helium. All of it. You'd be amazed how heavy that is on the mind.

[Gold]
@any
Do keep to your side of the street. It was built for you, after all.
You are looking at me. How brave. How brief.
One should never raise one's voice. One raises an eyebrow, and someone else raises the rest.
My tutor taught me mercy, in the sense that he explained the word.
@calm
A charming city. One would almost regret having it burned.
He is not cruel. He simply forgets that they are there.
I adore the poor. They make such an effort with so little.
She wore last season's jade and this season's scandal. Guess which one suited her.
My goodman, one does not hate an enemy. One sends flowers, and then the bill.
The scar? A disagreement about poetry. He is much quieter now.
We are not above the law, dear. We are what it was written with.
@high
The view is wasted on those who have to work.
Do try the wine. The vineyard belonged to a friend, until lunch.
Bronzie manners in a prime coat. Smile, he is coming this way.
@palace
In this hall one bows twice: once to the seat, and once to whoever will have it next.
Three compliments before noon. Somebody must want me dead.
@park
The roses are fed with bone. Whose? What an odd question to ask in a garden.
@barracks
Discipline is a kindness. Ask anyone who lived without it, if you can find one.
A blunt razor is an insult. A clean one is a confession.
@strike
They have stopped working. How novel. Have we tried being disappointed in them?
Let them sit. Hunger has a splendid sense of time.
@siege
Shells, before breakfast. Whoever commands over there was raised in a stable.
Stand up straight. If we must die, we shall do it with better posture than they.
@rebel
They have hung their laundry in the opera. I may faint. I may also start a list.
Say nothing, walk slowly, and for Jove's sake hide the ring.
@uprising
It appears that the staff have opinions.
@war
War is so clarifying. One finally learns who has been overcharging for the silk.
I wish them no harm. I wish them a long life, a small room and no windows.
@truce
We are at peace. Do count the knives after dinner, all the same.
@bitter
The House forgets who carried it up the stairs. Stairs go in both directions.
@loyal
Under this House a word still weighs something. It is quite refreshing, and rather expensive.
@afraid
I said that it was a lovely speech. I said it twice, near a lamp.
@claim
Everyone who is anyone has begun to practice kneeling. One wants it to look natural.
@triumph
Petals, horses, and a cousin of mine sulking on a balcony. A perfect afternoon.
@mars
On Luna they inherit power. On Mars we still take it. So much healthier for the complexion.
@luna
Never trust a Lunese smile. It has been in the family longer than the silver.
@earth
Old stones, old gods, old debts. Earth is a museum that still sends invoices.
@venus
One comes to Venus to rest, and stays because somebody has bought one's ship.
@mercury
At noon we close the shutters and the feuds. At dusk we open both.
@raa
A guest eats first. An enemy eats last. Both eat.
You gave your word. I heard it. That is all I will say today.
In the Core they shout about honor. Here we are on time.
@jupiter
Plain bread, plain walls, plain speech. The Core calls it poverty because it cannot afford it.
Rhea does not come up in talk here. It comes up every night, over the hill.
@saturn
Luna's laws take weeks to arrive. We read them with great interest, as one reads history.
@attica
The bank on the third peak has never been robbed. The banker's heirs are another matter.
In Attica one is only as tall as one's credit. Mine has a splendid view.
@ice
They kneel when I walk by. I have stopped finding it amusing, which worries me.
@truth
They look me in the eye now. Up here. Nobody warned me that it is such a long way up.

[Silver]
@any
Everything has a price. Good manners are free, so I rarely stock them.
Is that a yes, a no, or an opening offer?
I never gamble. I own the table.
@calm
Buy when they weep, sell when they sing. Today I hear singing.
My brother went into art. We tell people that he is in prison.
I sold him his own ships back. He sent me a thank-you note.
A Gold wins a war and gets a statue. I sell the marble. Twice.
@market
Fresh prices! This morning's are for sentimental people.
Silk is up, spice is down, and nobody will tell me why. I am very excited.
@port
Time is money. That crane is standing still, so somebody is robbing me.
@high
One mustn't look rich in front of the Golds. One must only look useful.
@strike
Each hour of this costs more than the raise they want. I have shown the sum to everyone. Nobody likes sums.
@slow
The curve is flattening. I do not care for flat things.
@uprising
I have lowered the shutters. Not out of fear. Glass has gone up.
@siege
Insurance? This morning, yes. Now, no.
@rebel
New masters need shoes, soap and credit like the old ones. I open at nine.
@war
War is terrible, of course. For whom, is the only thing I ask.
@truce
A truce! Quick, sell the bandages.
@docks
The docks are shut. Every ship you see up there is somebody's heart attack.
@toll
A toll at Phobos. I respect it. I hate it, and I respect it.
@bitter
They tax the crate, the ship, and the dock. Tomorrow they will tax the sigh.
@loyal
Sound House, sound credit. I have lent them my own money. My own!
@attica
Snow outside, ice in the wine, and fire on the interest. That is Attica.
On this bridge they once settled a debt by weight. The bridge was not over anything.
@belt
Nothing grows here but prices.

[Copper]
@any
Form nine. No, the other form nine.
I am not saying no. I am saying it in triplicate.
You may complain at window four. Window four is a painting.
@calm
I have a stamp for that. I have a stamp for the stamp.
We lost a whole village once. In the files, I mean. They are still very upset.
Precedence is everything. My desk is eleven centimeters wider than his.
Death does not excuse a late filing. It is merely noted.
A small gift is not a bribe. A bribe has a receipt.
My mother wanted a judge. She got a deputy assistant recorder. She tells people "judge".
@market
Weights and measures. Yours are neither.
@port
The papers say forty crates. I see forty-one. One of us is about to be generous.
@high
I drafted the law, and he put his name on it. That is what names are for.
@palace
The proclamation is ready. Now we only need something to have happened.
@strike
Striking is permitted from the third to the fifth, with notice. This is the ninth. I am appalled.
@slow
Applications are taking a little longer. By a little I mean spring.
@siege
Kindly stand clear of the archive. It is the only thing here that cannot be replaced.
@rebel
They burned the records. Do you know what that means? Nobody owes anything. I need to sit down.
I have offered the new people my filing system. They laughed. They will be back.
@uprising
Four hundred and six reports, and every one begins with "suddenly".
@war
War means requisitions, requisitions mean forms, and forms mean me. Rise, clerks!
@rival
Taxes are paid to the other House now. The queue has not moved.
@bitter
They call us pennyheads, and then they ask us where the pennies are.
@loyal
A tidy House. The seals are straight. I nearly wept.
@afraid
My predecessor made one mistake. It is a very instructive empty chair.
@bend
I corrected the numbers for the evening news. The numbers were delighted.
@bought
All channels, one voice, paid until the end of the month. I filed it under weather.
@census
Name, Color, number of children. Living children. I am sorry, the form asks.

[Blue]
@calm sky
The sky is adequate today.
I have been outside for nine minutes. There is too much of it.
@any
You are in my path. Correct by two degrees.
Ground is an inefficient place to keep people.
I am told that this is humor. Noted.
Walking. Eleven hundred steps. Nothing to report.
@calm
My Sect sang the numbers to sleep. I still count them at night.
People say a ship is a she. A ship is a course, a mass and a duty.
He asked how I feel. I gave him my pulse. He was not content.
My neighbor laughed at dinner. We looked up the cause. It was a potato.
@port
Lift in four minutes. Your farewell is scheduled for three.
Wind from the west at six. The pilot who ignores that is a statistic.
Dockers talk with their hands. It is loud.
@high
Too many stairs. Stairs are what happens when no one can fly.
@strike
We have stopped flying. The sky has not noticed. Others will.
@siege
Incoming. Forty seconds. Forty is enough if you begin now.
I heard a crash today. On my screen it is only a light that goes out.
@rebel
They asked me to fly for freedom. I asked for its coordinates.
@war
Two fleets, one orbit. The answer is always a smaller number than the question.
@rain
Nine thousand tubes. I released them all in one breath. Mine.
@bitter
They thank the hero. They do not thank the vector.
@loyal
The House listens to its pilots. This is rare. I have marked the date.
@afraid
We fly with a guard behind the chair now. It does not improve the flying.
@space
Hull sound. Air sound. I am home.
You may feel the station turn. Do not discuss it with the station.
Control is late by one breath. Someone there has eaten lunch.
@jupiter
Jupiter has no opinion of us. I find that restful.
@belt
Rocks, eleven thousand, all named. I know them better than my cousins.
@docks
Closed docks. Ninety ships in a line, engines cold. It is almost beautiful. It is not.

[Orange]
@any
Don't touch that. It works, and nobody knows why.
Give me tape, wire and ten minutes. Actually, give me twelve.
If it hums, it's happy. If it stops humming, run.
@calm
They built this in a year. I've been fixing it for thirty.
Blue flies it, Gold owns it, and who gets called at four in the morning? Go on, guess.
My father welded that arch. Every time I walk under it, I check.
You can hear a bad bearing from two streets off. My wife says I'm no fun at weddings.
The plan says left. The pipe says right. I'm with the pipe.
@port
Bring her in slow! Slow, I said! That's my good wall!
Eight years on contract, and only four to go. Don't laugh, I did the sum twice.
That hull's got more patches than hull. Lovely ship, though.
@works
Measure twice, swear once, cut it right.
Whoever drew this has never held a wrench. Nice handwriting, mind.
@mine
A clawDrill's like a mule. Feed it, thank it, and never stand behind it.
@low
Lift's out again. I know. I'm the one who fixes the lift. I live on nine.
@strike
We've put the tools down gently. We're angry, we're not savages.
@slow
It'll be ready when it's ready. Which is later than it was.
@uprising
They want barricades. I said, let me at least make them level.
@siege
I spent a month on that tower. A month! They took a minute.
@rebel
No foreman today. Funny thing, the work got done by noon.
@war
More hulls, thinner plates, less time. You'd think they wanted them back.
@bitter
Lost two fingers for this House. Got a form about it.
@loyal
New gloves, new masks, and a proper fan. I could kiss somebody. Not you.
@phobos
Everything on this moon leans. Except the rent.
@venus
Best yards in the Core. We don't build ships here, we raise them.
@ganymede
My great-grandfather hung the first plates of this ring. My knees say he hung them on us.
@hildas
Star-shaped, they said, like it's pretty. Six long arms, and every one of them leaks.
@belt
Out here the next spare part is three weeks away. So I talk to the machines very nicely.

[Brown]
@any
Pardon me. Pardon. Just the floor, I'm only here for the floor.
They see a clean table. They never wonder.
Soup's on at six. If the worlds end, it's on at half past.
@calm
I know what everybody had for breakfast. You'd be surprised how much that is.
Thirty years I've served that family. The dog knows my name.
A spoonful for the pot, a spoonful for the cook. That's just arithmetic.
You can tell a great house by its bins.
I polished the stairs, and twelve people told me how they fell down them. That was my fault too.
@high
Smile, step back, close the door quietly. Then laugh in the pantry.
The young master cut himself on a pear. We've all been told to be brave.
@palace
Eleven courses for two people who aren't speaking. I did the fish so nicely.
@market
Onions, a bone, and whatever that is. He won't ask.
@fields
Mud on the boots, bread on the table. Never the one without the other.
Rain by evening. My knee says so, and it's never been to school.
@low
I clean nine offices by dawn. Mine's the only floor that never gets done.
@strike
Nobody's hauling the rubbish. By tomorrow the Golds will know that we exist.
@uprising
I've locked the pantry and opened the back door. Whoever's hungry can choose.
@siege
I've put the good plates in the cellar. We can sit on them.
@rebel
I sat down in the front room today. In the chair. Just to see. It's lumpy.
@bitter
I found her earring under the bed and handed it in. She said I had taken the other one.
@loyal
The mistress asked after my mother. By name! I burnt the toast.
@afraid
I hear nothing, I see nothing, and I dust.
@triumph
Petals. Tons of petals. Very pretty. Ask me tomorrow, when they're soup.
@earth
My people farmed this hill before there were Colors. Don't repeat that.

[Green]
@any
Your holo's cracked. No, the picture is cracked. Your life looks fine.
Have you tried turning it off? Have you tried it on yourself? Very restful.
Everything leaves a trace. You, for example. Four so far, on this street alone.
@calm
I fixed your gizmos. The left one was only sad.
I built a whole world last night. It had a beach. Then somebody knocked.
People lie. Logs just get lost.
Nobody reads the terms. I put a poem in there three years ago.
Sleep is just a very slow update.
@market
Three credits to repair it, five if you watch, ten if you help.
@works
It isn't broken. It's thinking about it.
@high
He wanted a wall that listens. I said they all do, dominus.
@strike
The network's down. Funny. I'm sitting right here, not touching it.
@uprising
Every camera on this street went blind at the same second. That's not a fault. That's style.
@siege
They've jammed the city. I can hear my own thoughts. Appalling reception.
@rebel
I opened the locked channels this morning. All of them. It's mostly cooking.
@rising
Somebody rides the signal under the news. Quick hands. I'd know them if I wanted to.
@black
Dark screens, and everybody comes to me. I can't mend an order.
@bend
They cut nine seconds out of the evening news. Neat work. I'd have cut ten.
@bought
Same smile on forty channels. The smile's under contract, I've seen the file.
@bitter
They have my work in every room and my name in none.
@loyal
New license, no inspector for a month. I barely know what to do with my hands.

[Yellow]
@any
Drink water, sleep more, worry less. That will be four credits.
Say "ah". No, I'm not on duty. It's a habit.
You limp on the left. An old break? You are walking around it like a bad memory.
@calm
I have cured nine kinds of cough today, and one marriage.
The body is honest. It is the patient who lies.
One wing for the high, one for the low. The blood doesn't read the sign on the door.
Laughter is healthy. I prescribe it seldom, because it cannot be sealed in a box.
@low
Half my patients need a doctor. The other half need dinner.
@mine
Dust in the lungs, young man. How old are you? No, I need the real number.
@high
He asked for a face ten years younger. I suggested a conscience. We settled on the face.
@strike
We are still open. Pain does not strike.
@siege
Walk if you can walk. Carry if you can carry. I need that door for a table.
@uprising
I bandaged one of each today. In the next bed, they don't talk. They pass the water, though.
@rebel
They brought me medicine with the House seal still on it. I did not ask. I wept, and then I sorted it.
@plague
I read the fever report for that mine. It is beautifully written. No doctor wrote it.
@war
They ordered ten thousand bandages, very calmly, on a sunny morning.
@bitter
I ask for medicine and get a speech about sacrifice. Someone should swallow it twice a day.
@loyal
A new ward, with windows. I keep finding reasons to walk through it.
@afraid
More people faint this month. Nobody says why. I write "heat".

[Violet]
@any
Stand still, the light is being kind to you. There. It's gone.
I am not late. The day was badly composed.
That gray, on that wall? Somebody should be charged.
@calm
They want a statue with less truth and more shoulders.
I've sung for a full house and for an empty one. The empty one coughed less.
Every portrait lies a little. The good ones let you hear it.
My rival has had a triumph. I am sending him my warmest illness.
I dyed the sea for a wedding once. The fish have never forgiven me.
@high
She paid for a masterpiece and hung it behind a door. The door is having a wonderful life.
@park
I asked for a hedge like a wave. He gave me a hedge like a hedge. This is what I live with.
@market
Paint, thread, a bell, and that broken doll. Don't ask yet. You'll see it on a roof.
@luna
On Luna, even the gutters have a proscenium.
@strike
A square full of people, sitting in silence. I've tried for years to stage that.
@uprising
Nobody wrote this chorus, and four thousand people know it by heart.
@siege
That smoke has nine colors. I hate that I counted.
@rebel
They asked me for a poster by nightfall. No budget, no notes, no nobles. I wept with joy.
@war
Every war wants a hymn. I keep one in a drawer and change the names.
@triumph
I did the petals. Two hundred thousand, and not two the same red. Did anybody say so? No.
@black
A city with dark screens. At last, an audience.
@bitter
They clap for the frame.
@loyal
A patron who pays, and doesn't hum along. I would carve that in marble, for free.

[White]
@any
Peace to you. You will need it later, so do not use it all at once.
Justice is blind. I have only been asked to squint.
I have forgotten my age. It has not forgotten me.
@calm
Everyone wants a blessing. Few ask what for.
I sat with a dying man. He asked whether it was raining. That was all. It was enough.
The young come to me for answers. The old bring a chair.
Order is a bridge. It is also what stands at both ends and asks for a coin.
@palace
I have crowned three and buried four. The numbers do not have to agree.
@high
They bow to the robe. The robe is quite humble about it.
@war
Both Houses asked for my blessing. I gave it to the stretcher-bearers.
@duel
I drew the circle this morning. It is always smaller than they remember.
@rain
I blessed the tubes. Thousands. My arm was tired, and I was ashamed that it was tired.
@uprising
I have lit one lamp in each window. They will know which door is not barred.
@siege
Do not ask me who is right. Ask me where the blankets are.
@rebel
They let me stay. They said that I had always been here, like weather.
@strike
Silence is the oldest form of petition.
@bitter
A law that everybody fears is only a loud voice.
@loyal
In this House, mercy still has a chair at the table. Not at the head. But a chair.

[Pink]
@any
How lovely to be asked. Most people simply point.
A smile is a door. I decide what's behind it.
Never run. Someone will think that you were chasing something.
@calm
I know nine ways to pour tea, and two of them end friendships.
They forget that I am in the room. It has been a wonderful education.
In the Garden they taught us to listen. They never asked what we do with it.
He said that I was worth a fortune. I have seen the receipt. He was rounding up.
I like the mornings. In the mornings nobody wants a song.
@high
The lady with the emeralds is ruined. She does not know yet. Do compliment the emeralds.
@palace
I arranged the seats so that no two enemies touch. It took a map, and a ruler.
@park
These roses had a matron too, you can tell. Not one of them leans.
@low
Down here they say what they mean. It is a little like cold water. I come for that.
@luna
On Luna, a kiss is a greeting, a contract or a warning. The trick is in the ear.
@strike
The house is very quiet without the kitchens. You can hear what they think of each other.
@uprising
Smile, and walk near the wall. Tonight nobody looks at us, and that is safest.
@siege
Come, take my hand. We'll walk as though it were a dance, and we won't look up.
@rebel
Somebody asked me what I would like to do today. I had to sit down on the stairs.
@bitter
One learns to put anger away folded, with a little lavender.
@loyal
In this House they knock. You wouldn't think that a knock could make one cry.
@afraid
Everybody laughs half a breath too soon these days. I notice such things.
@guest
The young guest from the other House counts the windows. I leave one of them on the latch and say nothing.

[Obsidian]
@any
You are small. You are loud. It is well. The birds are the same.
My mother named me for a cliff. I do not fall.
Hm.
I was told to stand. So the stone learned it from me.
@calm
Your winter is a tired dog. Ours has teeth.
In this place they eat with four forks. No wonder they fear a man with one axe.
A child touched my hand and did not cry. I have thought about it all day.
The masters pay for my arm. Nobody asked the price of the rest.
I sleep on the floor. The beds here want to swallow a man.
@high
They laugh when I am near. It is not a laugh. It is a fence.
@palace
Two doors. Nine windows. Forty throats. I am at peace.
@barracks
The Grays curse all morning. It keeps them warm. We have songs for that.
@siege
At last a day with an honest face.
Stand behind me, little one. The wind stops here.
@rebel
No collar. My neck is light. I keep turning my head to see who took it.
@war
A good death is a gift. But I have seen who opens it.
@ice
Forty-nine names we have for ice. This one is the friend who lies.
The gods walk where the light walks. Look at the snow, not at them.
Spring breaks the ice, and the ice breaks the slow. It is a good spring.
Smoke from nine spires. All the mothers have found their fires tonight.
Do not whistle here. The wind will think that you want something.
@ice truth
I have seen a god bleed. It was red. I went home and told my daughters.
We carved them so high on the walls. Now we need ladders to take them down.
@truth
They told us the lightning was theirs. It has a switch. Did you know? A small one.
@io
Here the ground is warm, and nobody sings to it. A poor guest, this moon.
@enceladus
Ice, and more ice. For one night I thought that I was home.
@bitter
A dog that is beaten counts. A man, too.
@loyal
This lord looked up at me when he spoke. I will stand here a while longer.
@triumph
They threw flowers. I caught one. I do not know the custom, so I kept it.

[Child]
@calm sky
My sister says that the stars are holes. I say they're lamps, and somebody has to dust them.
@any
I'm not lost. I'm exploring. Where's my mother?
I can hold my breath till that lamp. Watch. No, watch!
Is that your real face?
@calm
When I grow up I'm going to be two Blues.
I had a beetle, and now I've got a secret.
We're playing Iron Rain. You have to fall down. No, properly!
@low
Race you to the pump! Last one's a Copper!
@under
Da says there's no ceiling up there. That's silly. What would hold up the lamps?
@high
I'm allowed to have a pony when I've won something.
@strike
No lessons today! I love strikes. When do we eat?
@uprising
The big ones are all shouting. I'm being a mouse.
@siege
If I put my hands here, it's only a small noise.
@rebel
I drew on the wall and nobody shouted. So I drew more.
@triumph
A horse! A real one! It's much wetter than in the books!
@ice
I rode a goat, and I told it that it was a griffin. It believed me.
@afraid
We have a new game. Whoever talks first loses. Mother's very good at it.
""";
}
