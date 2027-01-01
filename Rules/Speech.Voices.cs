namespace RedRising.Rules;

public static partial class Speech
{
    /// <summary>
    /// What people say to the player in the windows: the three of the inner circle, the one who speaks for a Color, and the head of a rival House.
    /// Written like Streets. The tags come from Speech.OfCircle, OfColor and OfRival.
    /// </summary>
    const string Voices = """
[Circle]
@content
Ask me again tomorrow, my liege, and you will hear the same answer: yes.
I sleep well in this House. Few Golds can say so, and fewer say it aloud.
I have what I want. It makes me terribly dull company, and very useful.
@content proud
You chose the best person for the office. I say so as an expert on the subject.
@content devoted
I swore on my knees once, my liege. I have been standing on that oath ever since.
@content ruthless
Point at somebody. It has been a slow week.
@content beloved
They cheered me in the square this morning. I told them to save half of it for you.
@content patient
Haste is a disease of the young. I am recovering nicely.
@wants
A fine office, my liege. It is not mine, but it is a fine office.
Your left hand is strong. Has it ever occurred to you that you could use your right?
@wants forImperator
I read the casualty lists at night, my liege. I would have written shorter ones.
@wants forPolitico
You have a great many secrets, my liege. I know, because I keep finding them lying about.
@wants forHeir
I do not ask for much. Only for the thing that everyone is waiting for me to ask for.
@wants proud
My ancestors would not have waited this long. One of them did, and nobody remembers him.
@wants patient
I can wait. I mention it so that you know that I am waiting.
@rift
There is a draft at your table, my liege. It comes from the chair opposite.
I would forgive it all, if I were asked. I count the days on which I was not.
@rift proud
One of these two chairs has to go. I trust that you can see which.
@rift ruthless
I promised to do nothing about it, my liege. I never promised to stop thinking.
@rift patient
A quarrel is a fire. I sit beside mine, and wait until it has eaten.
@friend
We opened a bottle last night and solved everything. I have forgotten how.
I have somebody to laugh with in this House. My enemies find it unsettling.
@friend brave
If I fall, give my blade to the chair next to mine. We shook hands on it.
@low
Do ask me sometime who writes to me these days, my liege. It might interest you.
You still pour my wine, my liege. I still taste it first.
@low proud
You thanked the cook last night, by name. I sat right beside him.
@low beloved
The people ask me how you are. I find that I choose my words.
@breaking
I had a letter this morning, from another House. Such lovely paper.
We should have talked a year ago, my liege. Now we only speak.
@breaking devoted
I would sooner cut off the hand that swore. Please do not make me look at it so often.
@breaking ruthless
You taught me that loyalty has a price. I have been doing the sum.
@war Imperator
Give me a good road and a bad enemy, and I shall be home for supper.
Do not ask how many we will lose. Ask what for, and ask it now.
@war Politico
Their Politico and I trained together. I know exactly which lies are true.
@war Heir
If you throw a glove, my liege, throw it far. I like a man to have to bend for it.
@peace Imperator
Peace rusts a legion. I have them polishing things. They hate me, so they are still a legion.
@peace Politico
Nobody is plotting against us today. I find that extremely suspicious.
@peace Heir
Two hours with the blade, two with the books. The books hit harder.
@brave
I have looked into it, and I appear to be hard to kill. Put that in a letter to somebody.
@sly
Three people lied to me before breakfast. One was very good, so I hired her.
@claim
Stand where they can see you, my liege, and let me stand where they cannot.
@guest
They gave me a room with a view, and a man who admires it with me all day.
The food is excellent here. I have learned the name of every guard, and of every guard's mother.
@guest raa
They took my boots at the door and gave me bread. I have never felt so safe, or so watched.
@death
My liege, I will not say that I am not afraid. I will say that he should be.

@waiting
I had no chair in this hall last month, my liege. I can stand a little longer.
You put your hands on my head in front of all of them. Now show me where to look for trouble.
@waiting low
Every day somebody asks what I am for, my liege. I would like to have an answer.
@content sworn
They still stop talking when I come in. I have begun to enjoy it.
They ask me who my father was. I tell them who my liege is.

[Gold]
@willing
The old families approve of you, for now. We do so hate to repeat the exercise.
They will ride for you. A few of them would even do it without an audience.
@slowing
The old families are not angry, my liege. They are bored with you. It is worse.
Your Golds have begun to be ill on the days of the council. All on the same days.
@striking
Do count your friends at dinner tonight. It will not take long.
@defiant
There is a list of those who might replace you. I was asked to check the spelling.
@afraid
They smile when your name is spoken. All of them, at once. You trained them well.
@truth
You told the ice people what we are. My grandfather would have thrown you off a mountain. I merely left dinner.

[Silver]
@willing
The vaults hum, dominus. When money is happy it hardly makes a sound.
Credit is belief with a stamp on it. At the moment, we believe.
@slowing
A few ledgers have gone on holiday. Somewhere warm, I hear. With the money.
@striking
We have closed the counters. Not from anger, dominus. From arithmetic.
@defiant
Your name was read on the exchange this morning. There was laughter. We do not laugh there.
@afraid
Everyone pays on time now. It is efficient. It is also what they do right before they leave.
@docks
Closed docks! My people watch their ships float, and they weep like poets.

[Copper]
@willing
Everything is stamped, filed and where it should be. I walked past the shelves twice, dominus, for joy.
Your decrees arrive on the day they are signed. You will not know how rare that is. I do.
@slowing
Your last three orders are being checked for spelling. It is a long alphabet.
@striking
The office is closed. There is a sign. We had to vote on the sign.
@defiant
We have mislaid the province, dominus. It is probably under something.
@afraid
Nobody argues with a form any more. I admit that I miss the arguing.
@census
Every household counted. I can tell you who snores, dominus. I would rather not.

[Blue]
@willing
All helms answer. Mean delay, one breath. This is as close as we come to a song, dominus.
Give us a heading. We do not need the reason. We would like it, but we do not need it.
@slowing
The ships are a little tired. The ships are fine, dominus. It is a way of speaking. I am told it helps.
@striking
Every engine is cold. I listened to the silence for an hour. It had a pattern.
@defiant
We have plotted a course for this House. It ends.
@afraid
Pilots with cold hands make small mistakes. Space keeps all of them.

[Gray]
@willing
They're fed, they're paid and they're complaining about the soup. That's a healthy legion, dominus.
Say march and we march. Say why, and we'll do it a bit quicker.
@slowing
Lads are asking about the pay, dominus. Politely. That's what worries me.
@striking
They're in the barracks, dominus, and the door's locked. From the inside. By the sergeants.
@defiant
I'd post fewer guards at your door, dominus. Fewer of ours.
@afraid
Discipline's perfect. You could hear a pin drop. We used to drop worse than pins.
@brutal
Guarding a mine used to be cards and coffee. Now they've stopped looking at us. I liked it better when they swore.

[Red]
@willing
Lads are singing on the way down, dominus. On the way up as well, and that's the one that counts.
You've been fair with us. I'll say it to your face, so long as nobody asks me to say it twice.
@slowing
We're digging, we're digging. It's just that the rock's got very interesting all of a sudden.
@striking
It's quiet down there, isn't it? That's what a promise sounds like when it's broken.
@defiant
I used to speak for the clans. They don't send me to speak any more. You want to think about that, dominus.
@afraid
Quota's met. Nobody sang. My girl asked me why, and I'd no answer for her.
@brutal
You can have the helium or you can have the men, dominus. At this rate you'll not have both by spring.
@merciful
Full bowls and a rest day. There's old ones crying who never cried for a cave-in.

[House]
@peace
We have no quarrel, you and I. I checked this morning.
@war
You have my full attention. Few people have enjoyed that for long.
@truce
A truce is only a long breath. Do enjoy yours.
@claim
Everybody bows sooner or later. Early bowing is better for the back.
@cause
You are still thinking of that small matter between us. I had quite forgotten it. Almost.
@feud
We have cut you out of the family portraits. It took all evening. We enjoyed it.
My youngest asked who you are. Now she sleeps with a knife.
I lay a place for our dead at every dinner. It faces your chair.
@weak
You have so few candles left in your windows. I mention it as a neighbor.
@peace augustus
Mars does not need to love me. The Sun is not loved either, and look how they all turn to it.
A lion has no friends, only seasons. This is a mild one.
@war augustus
You wrote to me about honor. I have had it framed, and hung it in the kennels.
@claim augustus
I do not reach for the seat. It has simply been in the wrong house.
@peace bellona
My cousins send their regards. All two hundred of them. Most of them own swords.
@war bellona
One of mine lies on your field. I have fifty more who shared his cradle songs.
@truce bellona
I gave my word, and my mother heard me give it. You are quite safe until it ends.
@peace julii
I like you. You are worth more alive, by a margin that I review each month.
@war julii
War with me is not a battle. It is an invoice, and it arrives every day.
@claim julii
I looked at the price of the seat. Then I looked at the price of everyone in the room.
@peace lune
How well you look. My people told me that you slept badly.
@war lune
You think that this began last week. How sweet. I ordered the flowers in spring.
@claim lune
The crescent has watched over that chair for a very long time. It dislikes strangers in it.
@peace telemanus
Come and eat with us! Bring your children. Bring your knives as well, for the meat.
@war telemanus
I do not hate you. I shall weep for you, loudly, and with a very big axe in my hand.
@truce telemanus
A truce! Good. I like you much better when I need not hit you.
@peace raa
Come to my table unarmed and you will leave it alive. That is all the promise there is.
@war raa
You have chosen. So have we. There is no need for more words.
@broken raa
You gave your word, and you broke it. My children's children will be told your name.
@truce raa
Until the day we named. Not an hour less. Not an hour more.
@guest
Your kinsman eats at my table and beats me at chess. I should hate for anything to spoil our games.
@league
You have grown so tall that we can all see you from our beds. None of us sleeps well.
It took you to make the rest of us agree on something. I ought to thank you.
@league war
Nothing personal. We drew no lots for you, we simply read the map.
@betrayed
I have kept the paper on which you promised me peace. It is very useful when the children ask what ink is for.
@kept
You have kept your word to us to the last day. That is rarer than a good wine, and I have a cellar full of wine.

[Herald]
@claim
Nobody sits down on that seat while we are still standing.
That seat is not free, and your name is not on it.
@league
One House has become too large for the rest of us. We have come to trim it.
The map has one color too much of you.
@word
You once gave us your word. We have come to give it back.
@blood
Our dead have been patient. We are not.
@cause
There is an old wrong between us, and no letter has ever put it right.
You owe us satisfaction, and we shall not wait for it any longer.
@seat
You are sitting in a chair that we have had our eye on for some time.
@land
We hold the seat. Now we need the land to go with it, and yours lies so near.
@weak
You hold more than you can guard. We shall relieve you of the worry.
@greed
We need no reason. We have legions.
@both
For once you and we had the same idea on the same morning.
@broken
We did sign that. Things have changed, and so have we.
@broken augustus
A promise is a leash, and no lion was ever crowned on a leash.
@broken lune
We were so fond of that treaty. We shall have it buried with honors.
@claim augustus
There is one throne and one lion. You are not the lion.
@weak augustus
Mars taught us to take what nobody holds firmly.
@weak bellona
Your walls are low, and our young eagles are bored.
@seat bellona
The eagle nests high up. You are sitting in our nest.
@blood bellona
For every one of ours who lies in the ground we have brought a sword.
@weak julii
We have looked at your books. You are for sale, you only do not know it yet.
@land julii
We have tried to buy it. You did not answer, so we shall now pay in iron.
@league lune
We have spoken to everyone. It was a lovely evening, and the subject was you.
@weak lune
We have watched your windows for months. So few of them are lit.
@claim telemanus
Put that crown down, friend, before somebody gets hurt! It will be you.
@weak telemanus
Your people are hungry, and ours have bread. We are coming in.
@word raa
The Rim remembers. Today it also speaks.
@cause raa
There was an offence. There was silence. Now there is this.
@claim raa
We came here to end thrones, not to kneel before a new one.
""";
}
